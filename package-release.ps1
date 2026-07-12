# TrustBank - Release build, package, and installer
# Creates dist\TrustBank, optional ZIP, TrustBank_Setup.exe (Inno), and website update feed.
# Optional: -Deploy uploads website\ to Netlify automatically.

param(
    [switch]$Deploy,
    [string]$NetlifySite = "trusstbank"
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$solution = Join-Path $root "Bank_Managemenrt_System.sln"
$projectDir = Join-Path $root "Bank_Managemenrt_System"
$releaseDir = Join-Path $projectDir "bin\Release"
$distRoot = Join-Path $root "dist"
$distApp = Join-Path $distRoot "TrustBank"
$installerDir = Join-Path $root "installer"
$redistDir = Join-Path $installerDir "redist"
$websiteDownloads = Join-Path $root "website\downloads"
$websiteUpdates = Join-Path $root "website\updates"
$websiteAssets = Join-Path $root "website\assets"
$desktopZip = Join-Path ([Environment]::GetFolderPath("Desktop")) "TrustBank_Setup.zip"
$appVersion = "1.4.0"
$updateBaseUrl = "https://trusstbank.netlify.app"

Write-Host ""
Write-Host "TrustBank - Release Package Builder" -ForegroundColor Cyan
Write-Host "==================================" -ForegroundColor Cyan
Write-Host ""

# Close running instance
Get-Process -Name "Bank_Managemenrt_System" -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue

Write-Host "Building Release configuration..."
dotnet build (Join-Path $projectDir "Bank_Managemenrt_System.csproj") -c Release
if ($LASTEXITCODE -ne 0) {
    Write-Host "Build FAILED." -ForegroundColor Red
    exit 1
}

if (-not (Test-Path (Join-Path $releaseDir "Bank_Managemenrt_System.exe"))) {
    Write-Host "Release executable not found at $releaseDir" -ForegroundColor Red
    exit 1
}

# Ensure public config defaults in the shipped .exe.config
$exeConfig = Join-Path $releaseDir "Bank_Managemenrt_System.exe.config"
if (Test-Path $exeConfig) {
    [xml]$cfg = Get-Content $exeConfig
    $settings = $cfg.configuration.appSettings.add
    foreach ($node in $settings) {
        if ($node.key -eq "DatabaseProfile") { $node.value = "Development" }
        if ($node.key -eq "SeedSampleData") { $node.value = "true" }
        if ($node.key -eq "UpdateFeedUrl") { $node.value = "$updateBaseUrl/updates/latest.json" }
        if ($node.key -eq "CloudSyncEnabled") { $node.value = "true" }
        if ($node.key -eq "CloudSyncUrl") { $node.value = "https://jsonblob.com/api/jsonBlob/019f50f9-85c4-70c9-b2c5-65c508543f5a" }
        if ($node.key -eq "CloudSyncKey") { $node.value = "" }
    }
    $required = @{
        UpdateFeedUrl = "$updateBaseUrl/updates/latest.json"
        CloudSyncEnabled = "true"
        CloudSyncUrl = "https://jsonblob.com/api/jsonBlob/019f50f9-85c4-70c9-b2c5-65c508543f5a"
        CloudSyncKey = ""
    }
    foreach ($key in $required.Keys) {
        $found = $false
        foreach ($node in $cfg.configuration.appSettings.add) {
            if ($node.key -eq $key) { $found = $true; break }
        }
        if (-not $found) {
            $add = $cfg.CreateElement("add")
            $add.SetAttribute("key", $key)
            $add.SetAttribute("value", $required[$key])
            $cfg.configuration.appSettings.AppendChild($add) | Out-Null
        }
    }
    $cfg.Save($exeConfig)
    Write-Host "Shipped config: Development + CloudSync enabled" -ForegroundColor Green
}

Write-Host "Preparing distribution folder..."
if (Test-Path $distRoot) { Remove-Item $distRoot -Recurse -Force }
New-Item -ItemType Directory -Path $distApp -Force | Out-Null

$includePatterns = @("*.exe", "*.exe.config", "*.dll", "*.xml")
foreach ($pattern in $includePatterns) {
    Get-ChildItem -Path $releaseDir -Filter $pattern -File | ForEach-Object {
        Copy-Item $_.FullName -Destination $distApp -Force
    }
}

$assetsSource = Join-Path $releaseDir "Assets"
if (Test-Path $assetsSource) {
    Copy-Item $assetsSource -Destination (Join-Path $distApp "Assets") -Recurse -Force
}

$sqlSource = Join-Path $releaseDir "sql"
if (-not (Test-Path $sqlSource)) {
    $sqlSource = Join-Path $projectDir "sql"
}
if (Test-Path $sqlSource) {
    Copy-Item $sqlSource -Destination (Join-Path $distApp "sql") -Recurse -Force
}

# Example only â€” NEVER ship live database.config
$exampleConfig = Join-Path $projectDir "database.config.example"
if (Test-Path $exampleConfig) {
    Copy-Item $exampleConfig -Destination (Join-Path $distApp "database.config.example") -Force
}
$accidentalConfig = Join-Path $distApp "database.config"
if (Test-Path $accidentalConfig) {
    Remove-Item $accidentalConfig -Force
    Write-Host "Removed database.config from package (must not ship)." -ForegroundColor Yellow
}

# Simple launcher (SQLite — no SQL Server / LocalDB)
$launcherSrc = Join-Path $installerDir "Launch_TrustBank.bat"
if (Test-Path $launcherSrc) {
    Copy-Item $launcherSrc -Destination (Join-Path $distApp "Launch_TrustBank.bat") -Force
} else {
    @"
@echo off
title TrustBank
cd /d "%~dp0"
start "" "%~dp0Bank_Managemenrt_System.exe"
"@ | Set-Content -Path (Join-Path $distApp "Launch_TrustBank.bat") -Encoding ASCII
}

@"
TrustBank Management System - Installation Guide
==============================================

RECOMMENDED
-----------
Download and run TrustBank_Setup.exe from https://trusstbank.netlify.app/
The installer places the app in %LOCALAPPDATA%\TrustBank and creates a
Start Menu / desktop shortcut. No SQL Server or LocalDB is required.

PORTABLE (this folder)
----------------------
1. Double-click Launch_TrustBank.bat (or Bank_Managemenrt_System.exe)
2. Sign in with a demo account below

DATABASE
--------
TrustBank uses a built-in SQLite file:
  %LOCALAPPDATA%\TrustBank\TrustBank.db

The file is created automatically on first launch. No database.config needed.

DEFAULT LOGINS
--------------
Admin:    admin / admin123
Employee: employee / employee123
Client:   client / client123
"@ | Set-Content -Path (Join-Path $distApp "INSTALL.txt") -Encoding UTF8

# Optional ZIP (portable fallback — no database.config)
Write-Host "Creating ZIP package..."
if (-not (Test-Path $websiteDownloads)) { New-Item -ItemType Directory -Path $websiteDownloads -Force | Out-Null }
$websiteZip = Join-Path $websiteDownloads "TrustBank_Portable.zip"
if (Test-Path $websiteZip) { Remove-Item $websiteZip -Force }
if (Test-Path $desktopZip) { Remove-Item $desktopZip -Force }
Add-Type -AssemblyName System.IO.Compression.FileSystem
[System.IO.Compression.ZipFile]::CreateFromDirectory($distApp, $websiteZip)
Copy-Item $websiteZip -Destination $desktopZip -Force

function Find-ISCC {
    $candidates = @(
        "${env:LocalAppData}\Programs\Inno Setup 6\ISCC.exe",
        "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
        "${env:ProgramFiles}\Inno Setup 6\ISCC.exe",
        "C:\Program Files (x86)\Inno Setup 6\ISCC.exe",
        "C:\Program Files\Inno Setup 6\ISCC.exe"
    )
    foreach ($c in $candidates) {
        if (Test-Path $c) { return $c }
    }
    $cmd = Get-Command ISCC.exe -ErrorAction SilentlyContinue
    if ($cmd) { return $cmd.Source }
    return $null
}

$iscc = Find-ISCC
$setupExe = Join-Path $websiteDownloads "TrustBank_Setup.exe"
$iss = Join-Path $installerDir "TrustBank.iss"

if ($iscc) {
    Write-Host "Compiling Inno Setup installer with $iscc ..."
    & $iscc $iss
    if ($LASTEXITCODE -ne 0) {
        Write-Host "Inno Setup compile FAILED." -ForegroundColor Red
        exit 1
    }
    if (-not (Test-Path $setupExe)) {
        Write-Host "Expected setup not found: $setupExe" -ForegroundColor Red
        exit 1
    }
    Write-Host "Installer: $setupExe" -ForegroundColor Green
} else {
    Write-Host ""
    Write-Host "Inno Setup (ISCC.exe) not found." -ForegroundColor Yellow
    Write-Host "Install from https://jrsoftware.org/isinfo.php then re-run this script." -ForegroundColor Yellow
    Write-Host "Portable ZIP was still created." -ForegroundColor Yellow
    Write-Host ""
}

# Update feed for auto-updater
if (-not (Test-Path $websiteUpdates)) { New-Item -ItemType Directory -Path $websiteUpdates -Force | Out-Null }
$latest = @{
    version   = $appVersion
    setupUrl  = "$updateBaseUrl/downloads/TrustBank_Setup.exe"
    notes     = "v1.4.0 - shared PC sync, loan management, fixed symbols, deposit/withdraw source+destination."
    published = (Get-Date).ToUniversalTime().ToString("o")
} | ConvertTo-Json
Set-Content -Path (Join-Path $websiteUpdates "latest.json") -Value $latest -Encoding UTF8

if (-not (Test-Path $websiteAssets)) { New-Item -ItemType Directory -Path $websiteAssets -Force | Out-Null }
$logoSource = Join-Path $projectDir "Assets\logo.png"
if (Test-Path $logoSource) {
    Copy-Item $logoSource -Destination (Join-Path $websiteAssets "logo.png") -Force
}

$exePath = Join-Path $distApp "Bank_Managemenrt_System.exe"
Copy-Item $exePath -Destination (Join-Path $websiteDownloads "Bank_Managemenrt_System.exe") -Force

$exeSizeMb = [math]::Round((Get-Item $exePath).Length / 1048576, 2)
$zipSizeMb = [math]::Round((Get-Item $websiteZip).Length / 1048576, 2)

Write-Host ""
Write-Host "SUCCESS" -ForegroundColor Green
Write-Host "  App folder:     $distApp"
Write-Host ("  Main EXE:       " + $exePath + " (" + $exeSizeMb + " MB)")
Write-Host ("  Portable ZIP:   " + $websiteZip + " (" + $zipSizeMb + " MB)")
Write-Host "  Desktop ZIP:    $desktopZip"
if (Test-Path $setupExe) {
    $setupSizeMb = [math]::Round((Get-Item $setupExe).Length / 1048576, 2)
    Write-Host ("  Setup EXE:      " + $setupExe + " (" + $setupSizeMb + " MB)")
}
Write-Host ("  Update feed:    " + (Join-Path $websiteUpdates "latest.json"))
Write-Host ""

if ($Deploy) {
    Write-Host "Deploying website to Netlify ($NetlifySite)..." -ForegroundColor Cyan
    & (Join-Path $root "deploy-website.ps1") -SiteName $NetlifySite
    if ($LASTEXITCODE -ne 0) {
        Write-Host "Package built, but Netlify deploy failed. Run .\deploy-netlify.bat to retry." -ForegroundColor Yellow
        exit 1
    }
} else {
    Write-Host "To publish automatically next time:" -ForegroundColor Yellow
    Write-Host "  .\package-release.ps1 -Deploy"
    Write-Host "Or deploy only:" -ForegroundColor Yellow
    Write-Host "  .\deploy-netlify.bat"
    Write-Host ""
}

