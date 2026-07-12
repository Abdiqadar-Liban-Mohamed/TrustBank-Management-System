# One-time setup: save a Netlify token, then every deploy is automatic (no browser, no Drop).
# 1) Browser opens token page — click "New access token", copy it
# 2) Paste it here when asked
# 3) Script saves .netlify-token (gitignored) and deploys website\

$ErrorActionPreference = "Continue"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$tokenFile = Join-Path $root ".netlify-token"
$siteName = "trusstbank"

Write-Host ""
Write-Host "TrustBank - Automatic Netlify Setup" -ForegroundColor Cyan
Write-Host "===================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "A browser tab should open: Netlify Personal Access Tokens"
Write-Host "  1. Click  New access token"
Write-Host "  2. Name it  TrustBank-PC"
Write-Host "  3. Create and COPY the token"
Write-Host ""

Start-Process "https://app.netlify.com/user/applications#personal-access-tokens"

$token = Read-Host "Paste your Netlify token here (it will not be committed to git)"
$token = $token.Trim()
if ([string]::IsNullOrWhiteSpace($token)) {
    Write-Host "No token entered. Cancelled." -ForegroundColor Red
    exit 1
}

Set-Content -Path $tokenFile -Value $token -Encoding ASCII -NoNewline
Write-Host "Saved token to .netlify-token (gitignored)." -ForegroundColor Green
Write-Host ""

$env:NETLIFY_AUTH_TOKEN = $token
& (Join-Path $root "deploy-website.ps1") -SiteName $siteName -SkipLogin
if ($LASTEXITCODE -ne 0) {
    Write-Host "Deploy failed. Check the token and site name (trusstbank)." -ForegroundColor Red
    exit $LASTEXITCODE
}

Write-Host ""
Write-Host "Setup complete. From now on, just run:" -ForegroundColor Green
Write-Host "  .\deploy-netlify.bat"
Write-Host "  or  .\build-and-deploy.bat"
Write-Host "No browser login and no drag-and-drop needed."
Write-Host ""
