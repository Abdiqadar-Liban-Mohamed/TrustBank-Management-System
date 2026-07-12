@echo off
title TrustBank - Build Website Downloads
cd /d "%~dp0"
echo.
echo Building release and publishing to website\downloads...
echo.
call build-release.bat
if errorlevel 1 exit /b 1
echo.
echo Website is ready in: website\
echo Preview locally: serve-website.bat
echo.
pause
