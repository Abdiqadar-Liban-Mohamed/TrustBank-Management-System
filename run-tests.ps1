# TrustBank — run all automated tests
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$solution = Join-Path $root "Bank_Managemenrt_System.sln"

Write-Host ""
Write-Host "TrustBank Test Suite" -ForegroundColor Cyan
Write-Host "====================" -ForegroundColor Cyan
Write-Host ""

# Ensure LocalDB is available
try {
    $master = New-Object System.Data.SqlClient.SqlConnection "Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=master;Integrated Security=True"
    $master.Open()
    $master.Close()
    Write-Host "SQL LocalDB: OK" -ForegroundColor Green
}
catch {
    Write-Host "SQL LocalDB is required for integration tests." -ForegroundColor Red
    Write-Host $_.Exception.Message
    exit 1
}

Write-Host ""
Write-Host "Running tests..."
dotnet test $solution -c Release --verbosity normal
exit $LASTEXITCODE
