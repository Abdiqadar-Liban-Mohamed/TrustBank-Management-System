# TrustBank Download Website — local preview server
# Opens http://localhost:8080 in your default browser.

$ErrorActionPreference = "Stop"
$websiteRoot = Join-Path (Split-Path -Parent $MyInvocation.MyCommand.Path) "website"
$port = 8080
foreach ($candidate in 8080, 8081, 8082, 8083) {
    $inUse = Get-NetTCPConnection -LocalPort $candidate -State Listen -ErrorAction SilentlyContinue
    if (-not $inUse) { $port = $candidate; break }
}

if (-not (Test-Path (Join-Path $websiteRoot "index.html"))) {
    Write-Host "Website not found at $websiteRoot" -ForegroundColor Red
    exit 1
}

$zipPath = Join-Path $websiteRoot "downloads\TrustBank_Setup.zip"
if (-not (Test-Path $zipPath)) {
    Write-Host "Note: downloads\TrustBank_Setup.zip is missing." -ForegroundColor Yellow
    Write-Host "Run build-release.bat first to generate the installer package." -ForegroundColor Yellow
    Write-Host ""
}

Write-Host "TrustBank website preview" -ForegroundColor Cyan
Write-Host "  Folder: $websiteRoot"
Write-Host "  URL:    http://localhost:$port"
Write-Host ""
Write-Host "Press Ctrl+C to stop the server."
Write-Host ""

Start-Process "http://localhost:$port"

# Simple static file server using .NET HttpListener
$listener = New-Object System.Net.HttpListener
$listener.Prefixes.Add("http://localhost:$port/")
$listener.Start()

$mime = @{
    ".html" = "text/html; charset=utf-8"
    ".css"  = "text/css; charset=utf-8"
    ".png"  = "image/png"
    ".jpg"  = "image/jpeg"
    ".zip"  = "application/zip"
    ".ico"  = "image/x-icon"
}

try {
    while ($listener.IsListening) {
        $context = $listener.GetContext()
        $path = $context.Request.Url.LocalPath
        if ($path -eq "/") { $path = "/index.html" }

        $filePath = Join-Path $websiteRoot ($path.TrimStart("/") -replace "/", [IO.Path]::DirectorySeparatorChar)
        $response = $context.Response

        if (Test-Path $filePath -PathType Leaf) {
            $bytes = [IO.File]::ReadAllBytes($filePath)
            $ext = [IO.Path]::GetExtension($filePath).ToLower()
            $response.ContentType = if ($mime.ContainsKey($ext)) { $mime[$ext] } else { "application/octet-stream" }
            $response.ContentLength64 = $bytes.Length
            $response.OutputStream.Write($bytes, 0, $bytes.Length)
        }
        else {
            $response.StatusCode = 404
            $msg = [Text.Encoding]::UTF8.GetBytes("404 Not Found")
            $response.OutputStream.Write($msg, 0, $msg.Length)
        }

        $response.Close()
    }
}
finally {
    $listener.Stop()
}
