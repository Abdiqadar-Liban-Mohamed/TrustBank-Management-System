@echo off
setlocal
cd /d "%~dp0"

echo.
echo  TrustBank - Build and Run
echo  =========================
echo.

echo  Closing any running TrustBank instance...
taskkill /IM Bank_Managemenrt_System.exe /F >nul 2>&1
ping -n 2 127.0.0.1 >nul

dotnet build "Bank_Managemenrt_System.sln" -c Debug
if errorlevel 1 (
    echo.
    echo  Build FAILED. Fix errors above and try again.
    echo.
    pause
    exit /b 1
)

echo.
echo  Starting app...
echo.

"%~dp0Bank_Managemenrt_System\bin\Debug\Bank_Managemenrt_System.exe"

endlocal
