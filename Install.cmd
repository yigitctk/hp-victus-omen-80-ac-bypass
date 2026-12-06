@echo off
chcp 65001 >nul
set "DIR=%~dp0"
set "EXE=%DIR%dist\VictusBatteryService.exe"
set "REPORT=%DIR%logs\verify-report.json"

if not exist "%EXE%" (
    echo Binaries not found in dist\. Building from source first...
    powershell -NoProfile -ExecutionPolicy Bypass -File "%DIR%build.ps1"
    if errorlevel 1 (
        echo Build failed.
        pause
        exit /b 1
    )
)

echo Installing HP Victus Battery Charge Limiter and running live hardware verification...
echo Please click "Yes" on the Administrator (UAC) prompt.
echo.

powershell -NoProfile -Command "Start-Process -FilePath '%EXE%' -ArgumentList @('install-and-verify','--report','%REPORT%') -Verb RunAs -Wait"

echo.
if exist "%REPORT%" (
    echo === Hardware Verification Report ===
    type "%REPORT%"
    echo.
    echo.
    reg add "HKCU\Software\Microsoft\Windows\CurrentVersion\Run" /v VictusBatteryControl /t REG_SZ /d "\"C:\Program Files\VictusPilLimiter\VictusBatteryControl.exe\" --minimized" /f >nul
    reg delete "HKCU\Software\Microsoft\Windows\CurrentVersion\Run" /v VictusPilKontrol /f >nul 2>&1
    if exist "C:\Program Files\VictusPilLimiter\VictusBatteryControl.exe" (
        start "" "C:\Program Files\VictusPilLimiter\VictusBatteryControl.exe"
    )
    echo Installation complete! You can monitor live status in the control panel and system tray.
) else (
    echo WARNING: Verification report was not generated - UAC prompt may have been canceled.
)
echo.
pause
