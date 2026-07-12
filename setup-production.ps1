# Switch TrustBank to Production database mode
$ErrorActionPreference = "Stop"
$projectDir = Join-Path $PSScriptRoot "Bank_Managemenrt_System"
$config = Join-Path $projectDir "database.config"
$example = Join-Path $projectDir "database.config.example"

if (-not (Test-Path $config)) {
    if (Test-Path $example) {
        Copy-Item $example $config
        Write-Host "Created database.config from template. Edit server credentials before deploying." -ForegroundColor Yellow
    } else {
        Write-Host "database.config.example not found." -ForegroundColor Red
        exit 1
    }
}

Write-Host "Production mode is set in App.config." -ForegroundColor Green
Write-Host "database.config: $config"
Write-Host ""
Write-Host "Edit database.config with your live SQL Server when ready:"
Write-Host "  Data Source=YOUR_SERVER"
Write-Host "  User ID=YOUR_USER"
Write-Host "  Password=YOUR_PASSWORD"
Write-Host ""
Write-Host "Then rebuild: dotnet build -c Release"
