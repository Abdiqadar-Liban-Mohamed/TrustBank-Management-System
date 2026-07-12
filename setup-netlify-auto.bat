@echo off
title TrustBank - One-time Netlify auto-deploy setup
cd /d "%~dp0"
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0setup-netlify-auto.ps1"
echo.
pause
