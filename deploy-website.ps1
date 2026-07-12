# Deploy website\ to Netlify using API + token (no flaky npx login).
# Reads .netlify-token or NETLIFY_AUTH_TOKEN.
# Zip entries use forward slashes so Netlify accepts all files.

param(
    [string]$SiteName = "trusstbank"
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$website = Join-Path $root "website"
$tokenFile = Join-Path $root ".netlify-token"

if (-not $env:NETLIFY_AUTH_TOKEN -and (Test-Path $tokenFile)) {
    $env:NETLIFY_AUTH_TOKEN = (Get-Content $tokenFile -Raw).Trim()
}
$token = $env:NETLIFY_AUTH_TOKEN
if ([string]::IsNullOrWhiteSpace($token)) {
    Write-Host "No token. Run setup-netlify-auto.bat first." -ForegroundColor Red
    exit 1
}

$headers = @{
    Authorization = "Bearer $token"
    "User-Agent"  = "TrustBank-Deploy"
}

Write-Host "Looking up site '$SiteName'..." -ForegroundColor Cyan
$sites = Invoke-RestMethod -Uri "https://api.netlify.com/api/v1/sites" -Headers $headers
$site = $sites | Where-Object {
    $_.name -eq $SiteName -or
    $_.default_domain -eq "$SiteName.netlify.app" -or
    ($_.ssl_url -and $_.ssl_url -match [regex]::Escape($SiteName))
} | Select-Object -First 1

if (-not $site) {
    Write-Host "Site not found. Your sites:" -ForegroundColor Yellow
    $sites | ForEach-Object { Write-Host ("  - " + $_.name + " (" + $_.default_domain + ")") }
    exit 1
}

$siteId = $site.id
Write-Host ("Site: " + $site.name + " / " + $site.ssl_url + " / id=" + $siteId) -ForegroundColor Green

function New-NetlifyZip {
    param([string]$SourceDir, [string]$ZipPath)
    Add-Type -AssemblyName System.IO.Compression
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    if (Test-Path $ZipPath) { Remove-Item $ZipPath -Force }
    $zip = [System.IO.Compression.ZipFile]::Open($ZipPath, [System.IO.Compression.ZipArchiveMode]::Create)
    try {
        $rootFull = (Resolve-Path $SourceDir).Path.TrimEnd('\')
        Get-ChildItem -Path $SourceDir -Recurse -File | ForEach-Object {
            $full = $_.FullName
            $rel = $full.Substring($rootFull.Length).TrimStart('\').Replace('\', '/')
            [void][System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile(
                $zip, $full, $rel, [System.IO.Compression.CompressionLevel]::Optimal)
        }
    } finally {
        $zip.Dispose()
    }
}

$zipPath = Join-Path $env:TEMP ("trustbank-web-" + [guid]::NewGuid().ToString("N") + ".zip")
Write-Host "Zipping website folder (forward-slash paths)..." -ForegroundColor Cyan
New-NetlifyZip -SourceDir $website -ZipPath $zipPath

$zipBytes = [System.IO.File]::ReadAllBytes($zipPath)
$sizeMb = [math]::Round($zipBytes.Length / 1MB, 2)
Write-Host ("Uploading deploy zip (" + $sizeMb + " MB)...") -ForegroundColor Cyan

try {
    $response = Invoke-RestMethod -Method Post -Uri "https://api.netlify.com/api/v1/sites/$siteId/deploys" -Headers @{
        Authorization  = "Bearer $token"
        "User-Agent"   = "TrustBank-Deploy"
        "Content-Type" = "application/zip"
    } -Body $zipBytes
} finally {
    Remove-Item $zipPath -Force -ErrorAction SilentlyContinue
}

Write-Host "Waiting for deploy to become ready..." -ForegroundColor Cyan
$deployId = $response.id
for ($i = 0; $i -lt 60; $i++) {
    Start-Sleep -Seconds 3
    $d = Invoke-RestMethod -Uri "https://api.netlify.com/api/v1/deploys/$deployId" -Headers $headers
    if ($d.state -eq "ready" -or $d.state -eq "current") { break }
    if ($d.state -eq "error") {
        Write-Host ("Deploy error: " + $d.error_message) -ForegroundColor Red
        exit 1
    }
    Write-Host ("  state=" + $d.state)
}

Write-Host ""
Write-Host "Deploy ready." -ForegroundColor Green
Write-Host ("Deploy id: " + $deployId)
Write-Host ("URL:       https://trusstbank.netlify.app/")
Write-Host ""
