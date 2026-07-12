# TrustBank - build and run (safe one-command launcher)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

Set-Location $PSScriptRoot

Write-Host ""
Write-Host " TrustBank - Build and Run" -ForegroundColor Cyan
Write-Host " =========================" -ForegroundColor Cyan
Write-Host ""

Write-Host " Closing any running TrustBank instance..." -ForegroundColor Yellow
Get-Process -Name "Bank_Managemenrt_System" -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 500

dotnet build "Bank_Managemenrt_System.sln" -c Debug
if ($LASTEXITCODE -ne 0) {
    Write-Host ""
    Write-Host " Build FAILED. Fix errors above and try again." -ForegroundColor Red
    Write-Host ""
    exit $LASTEXITCODE
}

$exe = Join-Path $PSScriptRoot "Bank_Managemenrt_System\bin\Debug\Bank_Managemenrt_System.exe"
Write-Host ""
Write-Host " Starting app..." -ForegroundColor Green
Write-Host ""

& $exe
