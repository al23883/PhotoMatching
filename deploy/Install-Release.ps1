<#
.SYNOPSIS
    Installs a Veriworn release on the server: backs up the database, applies the database updates and one-off scripts,
    then swaps in the new website. Run it from the unzipped package, in PowerShell as administrator.

.DESCRIPTION
    1. Checks the website uses the same database, then shows what will change: the migrations and one-off scripts this
       database hasn't had yet.
    2. Backs up the database to C:\Backups (a full copy-only backup; the folder is created if it isn't there).
    3. Takes the website offline (IIS shows a holding page while app_offline.htm is there).
    4. Applies the migrations this database is missing, with db\efbundle.exe (each in its own transaction).
    5. Runs each one-off script in db\scripts not yet run on this database, in name order, each in a transaction,
       and records it in dbo.__VeriwornScripts so it never runs twice.
    6. Copies in the new website, keeping the server's appsettings.Local.json and App_Data.
    7. Brings the site back and checks it answers; if it doesn't, shows the error it stopped with.

    If a database step fails, the old website comes back unchanged and the database is left as the last step that
    worked; the backup from step 2 is there to go back to.

.EXAMPLE
    .\Install-Release.ps1
.EXAMPLE
    .\Install-Release.ps1 -DatabaseOnly
    Only the database steps (backup, migrations, scripts), not the website.
#>
[CmdletBinding()]
param(
    [string]$SitePath = 'C:\Sites\Veriworn',
    [string]$SqlServer = '.',
    [string]$Database = 'Veriworn',
    # Checked after the install. Use the site's web address if it has one, e.g. https://veriworn.example.com/
    [string]$Url = 'http://localhost/',
    [switch]$DatabaseOnly,
    # Not recommended: no way back if an update goes wrong.
    [switch]$SkipBackup,
    # Where the backup goes. Created if it isn't there; SQL Server is given permission to write to it.
    [string]$BackupFolder = 'C:\Backups',
    # Show what would be done, change nothing.
    [switch]$Preview
)

$ErrorActionPreference = 'Stop'
$package = $PSScriptRoot
function Write-Step($text) { Write-Host "`n== $text" -ForegroundColor Cyan }
function Write-Ok($text) { Write-Host "   $text" -ForegroundColor Green }
function Write-Note($text) { Write-Host "   $text" -ForegroundColor Yellow }

# A migration the website must apply itself, because it copies photos from disk into the database between two steps.
# Only an old database from before photos were stored in the database can still be missing it.
$LegacyFileMigration = '20261215120000_MoveFilesIntoDatabase'

# ---------------------------------------------------------------------------------------------- SQL helpers
function Open-Sql {
    $cs = "Server=$SqlServer;Database=$Database;Integrated Security=True;TrustServerCertificate=True;Application Name=Veriworn installer"
    $c = New-Object System.Data.SqlClient.SqlConnection $cs
    $c.Open()
    # Show SQL Server's PRINT messages.
    $c.add_InfoMessage({ param($s, $e) if ($e.Message) { Write-Host "   SQL: $($e.Message)" -ForegroundColor DarkGray } })
    return $c
}
function Invoke-Sql($connection, [string]$sql, $transaction = $null) {
    $cmd = $connection.CreateCommand()
    $cmd.CommandText = $sql
    $cmd.CommandTimeout = 0          # migrations and backups can take a while
    if ($transaction) { $cmd.Transaction = $transaction }
    [void]$cmd.ExecuteNonQuery()
}
function Get-SqlValues($connection, [string]$sql) {
    $cmd = $connection.CreateCommand()
    $cmd.CommandText = $sql
    $r = $cmd.ExecuteReader()
    $values = New-Object System.Collections.Generic.List[string]
    while ($r.Read()) { $values.Add([string]$r.GetValue(0)) }
    $r.Close()
    # Callers wrap the result in @(...): PowerShell hands back nothing, one value or several.
    return $values.ToArray()
}
# A script as SQL Server Management Studio runs it: split into batches at lines that say GO.
function Split-SqlBatches([string]$path) {
    $text = [IO.File]::ReadAllText($path)
    return @([regex]::Split($text, '^\s*GO\s*(?:--.*)?$', 'Multiline, IgnoreCase') | Where-Object { $_.Trim() })
}

# ---------------------------------------------------------------------------------------------- checks
$admin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
# The website steps write to the site folder; the database steps only need a SQL Server login.
if (-not $admin -and -not $DatabaseOnly -and -not $Preview) { throw 'Run this in PowerShell opened with "Run as administrator".' }
$release = Get-Content (Join-Path $package 'release.json') -Raw | ConvertFrom-Json
$bundle = Join-Path $package 'db\efbundle.exe'
if (-not (Test-Path $bundle)) { throw "db\efbundle.exe is missing: run this from the unzipped release package." }
Write-Host "Veriworn $($release.version)$(if ($Preview) { '  (preview: nothing will be changed)' })" -ForegroundColor White

# The site reads appsettings.Local.json last, so its database wins. Updating one database while the site uses another
# would leave the site broken.
$local = Join-Path $SitePath 'appsettings.Local.json'
if (-not $DatabaseOnly) {
    $siteConnection = ''
    if (Test-Path $local) {
        try { $siteConnection = [string](Get-Content $local -Raw -Encoding UTF8 | ConvertFrom-Json).ConnectionStrings.Default }
        catch { throw "$local can't be read as JSON (comments aren't supported here): fix it, then run this again. $($_.Exception.Message)" }
    }
    if (-not $siteConnection) { throw "$local has no database address. Run .\Setup-IIS.ps1 -Database $Database first, then this again. Nothing was changed." }
    $siteDatabase = if ($siteConnection -match '(?i)(?:^|;)\s*(?:Database|Initial Catalog)\s*=\s*([^;]*)') { $Matches[1].Trim() } else { '' }
    if ($siteDatabase -ne $Database) {
        throw "The website uses the database ""$siteDatabase"" ($local), but this would update ""$Database"". Run .\Setup-IIS.ps1 -Database $Database to change the website, or run this with -Database and the website's one. Nothing was changed."
    }
}

Write-Step "Database $Database on $SqlServer"
$sql = Open-Sql
try {
    $applied = @()
    if (@(Get-SqlValues $sql "SELECT 1 WHERE OBJECT_ID(N'[__EFMigrationsHistory]') IS NOT NULL").Count) {
        $applied = @(Get-SqlValues $sql 'SELECT MigrationId FROM [__EFMigrationsHistory]')
    }
    $pending = @($release.migrations | Where-Object { $applied -notcontains $_ })
    $unknown = @($applied | Where-Object { $release.migrations -notcontains $_ })
    if ($unknown) { throw "The database has migrations this release doesn't know ($($unknown -join ', ')): it is newer than this release. Install a newer release instead." }
    if ($applied.Count -and ($pending -contains $LegacyFileMigration)) {
        throw "This database is from before photos were stored in it. Start the old website once with the new files and let it update the database itself (it copies the photos in on the way), then run this again."
    }

    $ranScripts = @()
    if (@(Get-SqlValues $sql "SELECT 1 WHERE OBJECT_ID(N'dbo.__VeriwornScripts') IS NOT NULL").Count) {
        $ranScripts = @(Get-SqlValues $sql 'SELECT Name FROM dbo.__VeriwornScripts')
    }
    $scripts = @(Get-ChildItem (Join-Path $package 'db\scripts') -Filter '*.sql' -ErrorAction SilentlyContinue | Sort-Object Name | Where-Object { $ranScripts -notcontains $_.Name })

    Write-Ok "$($applied.Count) migrations already applied."
    if ($pending) { Write-Note "To apply: $($pending -join ', ')" } else { Write-Ok 'No migrations to apply.' }
    if ($scripts) { Write-Note "One-off scripts to run: $($scripts.Name -join ', ')" } else { Write-Ok 'No one-off scripts to run.' }
    if ($Preview) { Write-Host "`nPreview only: nothing was changed." -ForegroundColor Green; return }

    # ------------------------------------------------------------------------------------------ backup
    Write-Step 'Backup'
    if ($SkipBackup) { Write-Note 'Skipped (-SkipBackup).' }
    else {
        $folder = $BackupFolder
        if (-not (Test-Path $folder)) { New-Item -ItemType Directory -Force -Path $folder | Out-Null; Write-Ok "Created $folder." }
        # SQL Server writes the backup itself, as its own service account, so that account needs to be allowed in.
        $account = @(Get-SqlValues $sql "SELECT service_account FROM sys.dm_server_services WHERE servicename LIKE N'SQL Server (%'")[0]
        if ($account) {
            icacls $folder /grant "${account}:(OI)(CI)M" /Q | Out-Null
            if ($LASTEXITCODE -ne 0) { Write-Note "Couldn't give $account permission on $folder; the backup may be refused." }
        }
        $file = Join-Path $folder ("$Database-before-$($release.version)-$(Get-Date -Format 'yyyyMMdd-HHmmss').bak")
        Invoke-Sql $sql "BACKUP DATABASE [$Database] TO DISK = N'$($file.Replace("'", "''"))' WITH COPY_ONLY, INIT, CHECKSUM"
        Write-Ok "Saved to $file"
        Write-Ok "To go back: in SSMS right-click Databases > Restore Database, and pick that file."
    }

    # ------------------------------------------------------------------------------------------ offline
    $offline = Join-Path $SitePath 'app_offline.htm'
    if (-not $DatabaseOnly) {
        Write-Step 'Taking the website offline'
        if (-not (Test-Path $SitePath)) { throw "$SitePath doesn't exist: run Setup-IIS.ps1 first." }
        Set-Content -Path $offline -Encoding UTF8 -Value '<!DOCTYPE html><html><head><meta charset="utf-8"><title>Veriworn</title></head><body style="font-family:sans-serif;text-align:center;padding-top:15vh"><h1>Veriworn is being updated</h1><p>Back in a few minutes.</p></body></html>'
        Start-Sleep -Seconds 5      # lets the running site finish and release its files
        Write-Ok 'Offline (visitors see "being updated").'
    }

    try {
        # -------------------------------------------------------------------------------------- migrations
        Write-Step 'Migrations'
        if ($pending) {
            # It needs the .NET runtime, which the Hosting Bundle installs. Each migration runs in its own transaction: if
            # one fails it is undone, and the ones before it stay applied.
            # Only warnings and errors from the website's own logging, not every SQL command.
            $env:Logging__LogLevel__Default = 'Warning'
            try { $out = @(& $bundle --connection "Server=$SqlServer;Database=$Database;Integrated Security=True;TrustServerCertificate=True" 2>&1) }
            finally { Remove-Item Env:\Logging__LogLevel__Default -ErrorAction SilentlyContinue }
            $failed = $LASTEXITCODE -ne 0
            foreach ($line in $out) {
                $text = "$line"
                if ($failed -or $text -match '^(Applying migration|Done|No migrations)') { Write-Host "   $text" -ForegroundColor DarkGray }
            }
            if ($failed) { throw "Applying the migrations failed (see the messages above)." }
            $now = @(Get-SqlValues $sql 'SELECT MigrationId FROM [__EFMigrationsHistory]')
            $missing = @($release.migrations | Where-Object { $now -notcontains $_ })
            if ($missing) { throw "These migrations still aren't applied: $($missing -join ', ')" }
            Write-Ok "Applied $($pending.Count)."
        }
        else { Write-Ok 'Nothing to apply.' }

        # -------------------------------------------------------------------------------------- one-off scripts
        Write-Step 'One-off scripts'
        Invoke-Sql $sql @"
IF OBJECT_ID(N'dbo.__VeriwornScripts') IS NULL
    CREATE TABLE dbo.__VeriwornScripts (
        Name nvarchar(260) NOT NULL CONSTRAINT PK___VeriwornScripts PRIMARY KEY,
        AppliedUtc datetime2 NOT NULL CONSTRAINT DF___VeriwornScripts_AppliedUtc DEFAULT SYSUTCDATETIME(),
        Release nvarchar(100) NULL);
"@
        foreach ($s in $scripts) {
            $tx = $sql.BeginTransaction()
            try {
                foreach ($b in (Split-SqlBatches $s.FullName)) { Invoke-Sql $sql $b $tx }
                $cmd = $sql.CreateCommand(); $cmd.Transaction = $tx
                $cmd.CommandText = 'INSERT dbo.__VeriwornScripts (Name, Release) VALUES (@n, @r)'
                [void]$cmd.Parameters.AddWithValue('@n', $s.Name); [void]$cmd.Parameters.AddWithValue('@r', [string]$release.version)
                [void]$cmd.ExecuteNonQuery()
                $tx.Commit()
                Write-Ok "Ran $($s.Name)."
            }
            catch { try { $tx.Rollback() } catch { }; throw "$($s.Name) failed and was undone: $($_.Exception.Message)" }
        }
        if (-not $scripts) { Write-Ok 'Nothing to run.' }
    }
    catch {
        if (-not $DatabaseOnly) { Remove-Item $offline -Force -ErrorAction SilentlyContinue }
        Write-Host "`nThe database update failed, so the website was not changed and is back online." -ForegroundColor Red
        Write-Host "Everything up to the failed step was kept. To undo it, restore the backup above." -ForegroundColor Red
        throw
    }
}
finally { $sql.Close() }

if ($DatabaseOnly) { Write-Host "`nDone: the database is up to date (website not touched, -DatabaseOnly)." -ForegroundColor Green; return }

# ---------------------------------------------------------------------------------------------- website
Write-Step 'Website files'
# /MIR makes the folder match the package; the excluded names are neither copied nor deleted, so the server keeps
# its own settings, data and the offline page until the end.
robocopy (Join-Path $package 'site') $SitePath /MIR /R:3 /W:5 /NFL /NDL /NJH /NP /XF appsettings.Local.json appsettings.Local.json.bak app_offline.htm /XD App_Data logs | Out-Host
if ($LASTEXITCODE -ge 8) { throw "Copying the website failed (robocopy code $LASTEXITCODE). The site is still offline: fix the problem and run this again." }
Write-Ok 'Copied.'

Write-Step 'Back online'
$onlineAt = Get-Date
Remove-Item $offline -Force
Write-Ok 'Offline page removed.'
$answer = $null
foreach ($try in 1..12) {
    try { $answer = Invoke-WebRequest -Uri ($Url.TrimEnd('/') + '/api/auth/setup') -UseBasicParsing -TimeoutSec 20; break }
    catch { Start-Sleep -Seconds 5 }
}
if ($answer -and $answer.StatusCode -eq 200) { Write-Ok "The site answers at $Url." }
else {
    Write-Note "The site didn't answer at $Url. Open it in a browser; if it shows an error, check the Windows Event Viewer (Windows Logs > Application)."
    # "HTTP Error 500.30" means the site stopped while starting: Windows' log has the reason.
    $crash = Get-WinEvent -FilterHashtable @{ LogName = 'Application'; Level = 1, 2; StartTime = $onlineAt } -ErrorAction SilentlyContinue |
        Where-Object { $_.ProviderName -eq '.NET Runtime' -and $_.Message -match 'Exception Info:' } | Select-Object -First 1
    if ($crash) { Write-Note "The latest .NET error since then: $((($crash.Message -split 'Exception Info:', 2)[1] -split '\r?\n\s+at ', 2)[0].Trim())" }
    Write-Host "`nVeriworn $($release.version) is installed, but the website isn't answering yet." -ForegroundColor Yellow
    return
}

Write-Host "`nDone: Veriworn $($release.version) is installed." -ForegroundColor Green
