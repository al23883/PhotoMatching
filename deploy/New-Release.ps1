<#
.SYNOPSIS
    Builds a release package of Veriworn: the website, the database update script and the installer, in one zip.
    Run it on your PC, from anywhere: .\deploy\New-Release.ps1

.DESCRIPTION
    1. Builds the web app (Vue) into the API's wwwroot.
    2. Runs every test (skip with -SkipTests).
    3. Publishes the API in Release (without your appsettings.Local.json: the server keeps its own).
    4. Builds the database updater (db\efbundle.exe, EF's "migration bundle"): it applies exactly the migrations a
       database is missing, in order, the same way the website does when it starts.
    5. Adds the one-off SQL scripts in deploy\sql (each runs once per database; the installer remembers which ran).
    6. Adds Install-Release.ps1 and Setup-IIS.ps1, and zips it all into release\Veriworn-<version>.zip.

    On the server: unzip it, then run Install-Release.ps1 in PowerShell as administrator.

.EXAMPLE
    .\deploy\New-Release.ps1
.EXAMPLE
    .\deploy\New-Release.ps1 -SkipTests
#>
[CmdletBinding()]
param(
    [switch]$SkipTests,
    # Where packages are made. Default: the release folder next to deploy (git-ignored).
    [string]$OutputRoot = ''
)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
if (-not $OutputRoot) { $OutputRoot = Join-Path $root 'release' }
function Write-Step($text) { Write-Host "`n== $text" -ForegroundColor Cyan }
function Write-Ok($text) { Write-Host "   $text" -ForegroundColor Green }
function Write-Note($text) { Write-Host "   $text" -ForegroundColor Yellow }
# Runs a program and stops the script if it fails.
function Invoke-Checked([string]$what, [scriptblock]$command) {
    & $command
    if ($LASTEXITCODE -ne 0) { throw "$what failed (exit code $LASTEXITCODE): see the messages above." }
}

Push-Location $root
try {
    # ------------------------------------------------------------------------------------------ version
    Write-Step 'Version'
    $commit = (git rev-parse --short HEAD 2>$null)
    if (-not $commit) { $commit = 'nogit' }
    $dirty = [bool](git status --porcelain 2>$null)
    $version = (Get-Date -Format 'yyyyMMdd-HHmm') + "-$commit" + $(if ($dirty) { '-dirty' } else { '' })
    if ($dirty) { Write-Note 'There are changes not committed to git: the package includes them, and its name ends in "-dirty".' }
    Write-Ok "Veriworn $version"

    $package = Join-Path $OutputRoot "Veriworn-$version"
    if (Test-Path $package) { Remove-Item -Recurse -Force $package }
    New-Item -ItemType Directory -Force -Path (Join-Path $package 'db\scripts') | Out-Null

    # ------------------------------------------------------------------------------------------ web app
    Write-Step 'Web app'
    Push-Location (Join-Path $root 'Veriworn.App')
    try {
        Invoke-Checked 'npm install' { npm install --no-audit --no-fund --loglevel=error }
        Invoke-Checked 'The web app build' { npm run build }
    }
    finally { Pop-Location }
    if (-not (Test-Path (Join-Path $root 'Veriworn.API\wwwroot\index.html'))) { throw 'The web app build did not produce wwwroot\index.html.' }
    Write-Ok 'Built.'

    # ------------------------------------------------------------------------------------------ tests
    if ($SkipTests) { Write-Step 'Tests'; Write-Note 'Skipped (-SkipTests).' }
    else {
        Write-Step 'Tests'
        Invoke-Checked 'The tests' { dotnet test Veriworn.Tests --configuration Release --nologo --verbosity quiet }
        Push-Location (Join-Path $root 'Veriworn.App')
        try { Invoke-Checked 'The web app tests' { npm test } }
        finally { Pop-Location }
        Write-Ok 'All passed.'
    }

    # ------------------------------------------------------------------------------------------ website
    Write-Step 'Website'
    $site = Join-Path $package 'site'
    # For 64-bit Windows only (the server): otherwise it carries the photo library for Mac, Linux and ARM too.
    Invoke-Checked 'dotnet publish' { dotnet publish Veriworn.API --configuration Release --runtime win-x64 --self-contained false --output $site --nologo --verbosity quiet }
    # Debugging symbols of the libraries it uses (the photo library's alone is about 100 MB) are no use on the server;
    # Veriworn's own are kept, so an error on the server names the line it came from.
    Get-ChildItem $site -Filter '*.pdb' -Recurse | Where-Object { $_.Name -notlike 'Veriworn.*' } | Remove-Item -Force
    # The server has its own settings (its database address); never ship this PC's.
    Get-ChildItem $site -Filter 'appsettings.Local.json' -Recurse | Remove-Item -Force
    if (-not (Test-Path (Join-Path $site 'wwwroot\index.html'))) { throw 'The published website has no wwwroot\index.html.' }
    if (-not (Test-Path (Join-Path $site 'web.config'))) { throw 'The published website has no web.config.' }
    Write-Ok "Published ($([math]::Round(((Get-ChildItem $site -Recurse -File | Measure-Object Length -Sum).Sum / 1MB), 1)) MB)."

    # ------------------------------------------------------------------------------------------ database
    Write-Step 'Database update script'
    Invoke-Checked 'Restoring the EF tool' { dotnet tool restore }
    # The EF tool reads the migrations from a normal Release build (also there after the tests, but not with -SkipTests).
    Invoke-Checked 'Building for the EF tool' { dotnet build Veriworn.API --configuration Release --nologo --verbosity quiet }
    $ef = @('--no-build', '--configuration', 'Release', '--project', 'Veriworn.Data', '--startup-project', 'Veriworn.API')
    # EF's migration bundle: a small program that applies the migrations a database is missing, exactly as EF does
    # when the website starts (one command at a time, each migration in its own transaction). A SQL script can't be
    # used: SQL Server checks a whole batch before running it, and several migrations add a column and then fill it.
    Invoke-Checked 'Building the migration bundle' { dotnet tool run dotnet-ef migrations bundle @ef --target-runtime win-x64 --output (Join-Path $package 'db\efbundle.exe') --force }
    $json = (dotnet tool run dotnet-ef migrations list @ef --no-connect --json 2>$null) -join "`n"
    if ($LASTEXITCODE -ne 0) { throw 'Listing the migrations failed.' }
    # The JSON is the last thing printed; anything before it is build chatter.
    $migrations = @(($json.Substring($json.IndexOf('['))) | ConvertFrom-Json | ForEach-Object { $_.id })
    Write-Ok "$($migrations.Count) migrations, the latest $($migrations[-1])."

    $scripts = @(Get-ChildItem (Join-Path $PSScriptRoot 'sql') -Filter '*.sql' -ErrorAction SilentlyContinue | Sort-Object Name)
    foreach ($s in $scripts) { Copy-Item $s.FullName (Join-Path $package 'db\scripts') }
    Write-Ok $(if ($scripts) { "$($scripts.Count) one-off script(s): $($scripts.Name -join ', ')." } else { 'No one-off scripts in deploy\sql.' })

    # ------------------------------------------------------------------------------------------ installer
    Write-Step 'Installer'
    Copy-Item (Join-Path $PSScriptRoot 'Install-Release.ps1') $package
    Copy-Item (Join-Path $PSScriptRoot 'Setup-IIS.ps1') $package
    [ordered]@{
        version     = $version
        commit      = $commit
        uncommitted = $dirty
        createdUtc  = (Get-Date).ToUniversalTime().ToString('o')
        migrations  = $migrations
        scripts     = @($scripts | ForEach-Object Name)
    } | ConvertTo-Json -Depth 3 | Set-Content -Encoding UTF8 (Join-Path $package 'release.json')
    Write-Ok 'Install-Release.ps1, Setup-IIS.ps1 and release.json added.'

    # ------------------------------------------------------------------------------------------ zip
    Write-Step 'Zip'
    $zip = "$package.zip"
    if (Test-Path $zip) { Remove-Item -Force $zip }
    Compress-Archive -Path (Join-Path $package '*') -DestinationPath $zip
    Write-Ok "$zip ($([math]::Round((Get-Item $zip).Length / 1MB, 1)) MB)"

    Write-Host "`nDone. Copy $(Split-Path $zip -Leaf) to the server, unzip it, and run Install-Release.ps1 there (PowerShell as administrator)." -ForegroundColor Green
}
finally { Pop-Location }
