@echo off
title TrustBank Website Preview
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0serve-website.ps1"
pause
