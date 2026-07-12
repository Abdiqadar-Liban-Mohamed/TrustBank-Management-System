@echo off
title TrustBank - Build Release + Deploy to Netlify
cd /d "%~dp0"
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0package-release.ps1" -Deploy
if errorlevel 1 (
  echo.
  echo Build or deploy failed.
  pause
  exit /b 1
)
echo.
pause
