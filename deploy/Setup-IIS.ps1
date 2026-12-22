<#
.SYNOPSIS
    Creates (or updates) the Veriworn website in IIS. Run it on the server, in PowerShell as administrator.

.DESCRIPTION
    Safe to run again: anything already there is updated, not duplicated. It
      - checks IIS and the .NET Hosting Bundle are installed (and installs IIS if it isn't),
      - creates the site folder, the "Veriworn" application pool and the "Veriworn" site,
      - keeps the site running all the time, so background shirt analyses are never stopped by IIS going idle,
      - gives the site permission on its folder,
      - makes sure appsettings.Local.json has the database address (the site reads that file last, so it wins over every
        other setting). Anything else in the file is kept, and a copy is saved as appsettings.Local.json.bak first,
      - optionally (-GrantSql) lets the site sign in to SQL Server, once the database has been restored,
      - optionally (-CreateDatabase) creates an empty database first, for a new install with nothing to restore.

.EXAMPLE
    .\Setup-IIS.ps1
    The site on port 80, reached by the server's IP address.

.EXAMPLE
    .\Setup-IIS.ps1 -HostName veriworn.example.com -GrantSql
    The site for a web address, and SQL Server access for it (run after restoring the database).

.EXAMPLE
    .\Setup-IIS.ps1 -CreateDatabase
    A new install with no backup to restore: creates an empty database and gives the site access. The site creates its
    tables when it starts.
#>
[CmdletBinding()]
param(
    [string]$SiteName = 'Veriworn',
    [string]$SitePath = 'C:\Sites\Veriworn',
    [int]$Port = 80,
    # The web address the site answers to. Blank: any address, including the server's IP.
    [string]$HostName = '',
    [string]$SqlServer = '.',
    [string]$Database = 'Veriworn',
    [switch]$GrantSql,
    # Creates the database, empty, if it isn't there. Includes -GrantSql. Don't use it if you have a backup to restore.
    [switch]$CreateDatabase
)

$ErrorActionPreference = 'Stop'
if ($CreateDatabase) { $GrantSql = $true }
function Write-Step($text) { Write-Host "`n== $text" -ForegroundColor Cyan }
function Write-Ok($text) { Write-Host "   $text" -ForegroundColor Green }
function Write-Note($text) { Write-Host "   $text" -ForegroundColor Yellow }

# ---------------------------------------------------------------------------------------------- checks
$admin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $admin) { throw 'Run this in PowerShell opened with "Run as administrator".' }
# IIS can only be managed from 64-bit PowerShell: the "(x86)" one fails with "Class not registered".
if (-not [Environment]::Is64BitProcess) { throw 'This is the 32-bit "Windows PowerShell (x86)". Open the plain "Windows PowerShell" (as administrator) and run this again.' }

Write-Step 'IIS'
# Application Initialization lets "preload" start the site without waiting for a visitor; the scripting tools are what
# PowerShell manages IIS with (without them it fails with "Class not registered").
$features = 'IIS-WebServerRole', 'IIS-WebSockets', 'IIS-ManagementConsole', 'IIS-ApplicationInit', 'IIS-ManagementScriptingTools'
if (-not (Get-Service W3SVC -ErrorAction SilentlyContinue)) {
    Write-Note 'IIS is not installed: installing it (a few minutes)...'
    $result = Enable-WindowsOptionalFeature -Online -All -NoRestart -FeatureName $features
    if ($result.RestartNeeded) { Write-Note 'Windows needs a restart to finish installing IIS. Restart the server, then run this script again.'; return }
}
else {
    $missing = @($features | Where-Object { (Get-WindowsOptionalFeature -Online -FeatureName $_).State -ne 'Enabled' })
    if ($missing) {
        Write-Note "Adding the parts of IIS that are missing: $($missing -join ', ')..."
        $result = Enable-WindowsOptionalFeature -Online -All -NoRestart -FeatureName $missing
        if ($result.RestartNeeded) { Write-Note 'Windows needs a restart to finish. Restart the server, then run this script again.'; return }
    }
}
Write-Ok 'IIS is installed.'

Write-Step '.NET Hosting Bundle'
$ancm = Join-Path $env:ProgramFiles 'IIS\Asp.Net Core Module\V2\aspnetcorev2.dll'
if (-not (Test-Path $ancm)) {
    throw ('The .NET 10 Hosting Bundle is not installed. In a browser go to dotnet.microsoft.com/download/dotnet/10.0, ' +
        'download "Hosting Bundle" under ASP.NET Core Runtime, install it, run "net stop was /y; net start w3svc", then run this script again.')
}
Write-Ok 'Installed.'

Import-Module WebAdministration
# Opening IIS's settings once here gives a clear message if PowerShell still can't reach them.
try { Get-ChildItem IIS:\AppPools | Out-Null }
catch { throw "PowerShell can't reach IIS's settings ($($_.Exception.Message)). Restart the server, then run this script again." }

# ---------------------------------------------------------------------------------------------- folder
Write-Step "Folder $SitePath"
New-Item -ItemType Directory -Force -Path $SitePath | Out-Null
Write-Ok 'Ready.'

# ---------------------------------------------------------------------------------------------- application pool
Write-Step "Application pool $SiteName"
$pool = "IIS:\AppPools\$SiteName"
if (-not (Test-Path $pool)) { New-WebAppPool -Name $SiteName | Out-Null; Write-Ok 'Created.' } else { Write-Ok 'Already there: updating its settings.' }
Set-ItemProperty $pool -Name managedRuntimeVersion -Value ''                 # No Managed Code: .NET runs the site itself
Set-ItemProperty $pool -Name startMode -Value 'AlwaysRunning'                # starts with the server
Set-ItemProperty $pool -Name processModel.idleTimeout -Value ([TimeSpan]::Zero)        # never shut down for being idle
Set-ItemProperty $pool -Name processModel.loadUserProfile -Value $true       # keeps its encryption keys between restarts
Set-ItemProperty $pool -Name recycling.periodicRestart.time -Value ([TimeSpan]::Zero)  # no restart every 29 hours
Write-Ok 'Always running, never idles out, no scheduled restarts.'

# ---------------------------------------------------------------------------------------------- site
Write-Step "Website $SiteName"
$binding = "*:${Port}:$HostName"
# Another site on the same port and address would stop this one starting (IIS's sample site does, on port 80).
foreach ($other in Get-Website | Where-Object { $_.Name -ne $SiteName }) {
    if ($other.Bindings.Collection | Where-Object { $_.protocol -eq 'http' -and $_.bindingInformation -eq $binding }) {
        if ($other.State -eq 'Started') { Stop-Website -Name $other.Name }
        Set-ItemProperty "IIS:\Sites\$($other.Name)" -Name serverAutoStart -Value $false
        Write-Note "Stopped ""$($other.Name)"", which used the same address (port $Port)."
    }
}
$site = "IIS:\Sites\$SiteName"
if (-not (Test-Path $site)) {
    New-Website -Name $SiteName -PhysicalPath $SitePath -ApplicationPool $SiteName -Port $Port -HostHeader $HostName | Out-Null
    Write-Ok 'Created.'
}
else {
    Set-ItemProperty $site -Name physicalPath -Value $SitePath
    Set-ItemProperty $site -Name applicationPool -Value $SiteName
    Set-WebBinding -Name $SiteName -BindingInformation (Get-WebBinding -Name $SiteName -Protocol http | Select-Object -First 1).bindingInformation `
        -PropertyName bindingInformation -Value $binding -ErrorAction SilentlyContinue
    Write-Ok 'Already there: updated.'
}
Set-ItemProperty $site -Name applicationDefaults.preloadEnabled -Value $true
Set-ItemProperty $site -Name serverAutoStart -Value $true

# ---------------------------------------------------------------------------------------------- permissions
Write-Step 'Folder permission for the site'
icacls $SitePath /grant "IIS APPPOOL\${SiteName}:(OI)(CI)M" /Q | Out-Null
Write-Ok "IIS APPPOOL\$SiteName can read and write $SitePath."

# ---------------------------------------------------------------------------------------------- settings
Write-Step 'appsettings.Local.json'
$local = Join-Path $SitePath 'appsettings.Local.json'
$settings = [pscustomobject]@{}
if (Test-Path $local) {
    try { $settings = Get-Content $local -Raw -Encoding UTF8 | ConvertFrom-Json }
    catch { throw "$local can't be read as JSON (comments aren't supported here): fix it, then run this again. $($_.Exception.Message)" }
    if (-not $settings) { $settings = [pscustomobject]@{} }
}
$current = [string]$settings.ConnectionStrings.Default
$databasePart = '(?i)((?:^|;)\s*(?:Database|Initial Catalog)\s*=\s*)([^;]*)'
$currentDatabase = if ($current -match $databasePart) { $Matches[2].Trim() } else { '' }
$connectionString = $current
if (-not $current) { $connectionString = "Server=$SqlServer;Database=$Database;Trusted_Connection=True;TrustServerCertificate=True" }
elseif ($currentDatabase -ne $Database) {
    # Wornprint is the development database's name, never the server's. Any other name was chosen by someone, so it only
    # changes when -Database asks for it.
    if (-not $currentDatabase) { $connectionString = $current.TrimEnd(';', ' ') + ";Database=$Database" }
    elseif ($currentDatabase -eq 'Wornprint' -or $PSBoundParameters.ContainsKey('Database')) {
        $connectionString = [regex]::Replace($current, $databasePart, { param($m) $m.Groups[1].Value + $Database })
    }
    else { throw "$local uses the database $currentDatabase, not $Database. Run this again with -Database and the one the site should use." }
}
$settingsChanged = $connectionString -ne $current
if ($settingsChanged) {
    if (Test-Path $local) { Copy-Item $local "$local.bak" -Force }
    if (-not $settings.ConnectionStrings) { $settings | Add-Member -NotePropertyName ConnectionStrings -NotePropertyValue ([pscustomobject]@{}) -Force }
    $settings.ConnectionStrings | Add-Member -NotePropertyName Default -NotePropertyValue $connectionString -Force
    # Without a byte-order mark, as .NET and every editor expect.
    [IO.File]::WriteAllText($local, ($settings | ConvertTo-Json -Depth 20), (New-Object Text.UTF8Encoding $false))
    Write-Ok "Written: the site uses the database $Database."
}
else { Write-Ok "Already uses the database ${Database}: left as it is." }

# ---------------------------------------------------------------------------------------------- SQL Server
if ($GrantSql) {
    Write-Step "SQL Server access to $Database"
    $login = "IIS APPPOOL\$SiteName"
    $sql = @"
SET NOCOUNT ON;
IF DB_ID(N'$Database') IS NULL THROW 50000, 'The $Database database is not there yet: restore it first, or use -CreateDatabase for an empty one.', 1;
IF SUSER_ID(N'$login') IS NULL CREATE LOGIN [$login] FROM WINDOWS;
USE [$Database];
IF USER_ID(N'$login') IS NULL CREATE USER [$login] FOR LOGIN [$login];
ELSE ALTER USER [$login] WITH LOGIN = [$login]; -- a database restored from another server has that server's user
ALTER ROLE db_owner ADD MEMBER [$login];
"@
    # Windows' own SQL client, so it works whether or not sqlcmd is installed.
    $connection = New-Object System.Data.SqlClient.SqlConnection "Server=$SqlServer;Database=master;Integrated Security=True;TrustServerCertificate=True"
    try {
        $connection.Open()
        $cmd = $connection.CreateCommand()
        if ($CreateDatabase) {
            $cmd.CommandText = "IF DB_ID(N'$Database') IS NULL CREATE DATABASE [$Database];"
            [void]$cmd.ExecuteNonQuery()
            Write-Ok "The database $Database is there."
        }
        $cmd.CommandText = $sql
        [void]$cmd.ExecuteNonQuery()
    }
    catch { throw "Giving the site access to SQL Server failed: $($_.Exception.GetBaseException().Message)" }
    finally { $connection.Close() }
    Write-Ok "The site can use $Database."
}
else { Write-Note "SQL Server access not set up yet. After restoring the database, run this again with -GrantSql (or -CreateDatabase for a new, empty one)." }

# ---------------------------------------------------------------------------------------------- start
Write-Step 'Starting'
# A running site only picks up a new database address or SQL Server access when it restarts.
if (($settingsChanged -or $GrantSql) -and (Get-WebAppPoolState -Name $SiteName).Value -eq 'Started') { Restart-WebAppPool -Name $SiteName }
else { Start-WebAppPool -Name $SiteName -ErrorAction SilentlyContinue }
Start-Website -Name $SiteName -ErrorAction SilentlyContinue
$state = (Get-Website -Name $SiteName).State
Write-Ok "Site is $state."
$where = if ($HostName) { $HostName } else { 'this server''s IP address' }
Write-Host "`nDone. Put the website files in $SitePath; it then answers on http://$where$(if ($Port -ne 80) { ":$Port" })." -ForegroundColor Green
