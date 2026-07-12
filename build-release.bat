@echo off
title TrustBank - Build Release Package
cd /d "%~dp0"

echo.
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0package-release.ps1"
if errorlevel 1 (
    echo.
    echo Package build failed.
    pause
    exit /b 1
)

echo.
pause
