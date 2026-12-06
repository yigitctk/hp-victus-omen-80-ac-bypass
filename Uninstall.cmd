@echo off
chcp 65001 >nul
set "DIR=%~dp0"
set "EXE=%DIR%dist\VictusBatteryService.exe"
if not exist "%EXE%" set "EXE=C:\Program Files\VictusPilLimiter\VictusBatteryService.exe"

echo Uninstalling HP Victus Battery Charge Limiter and restoring normal charging (Auto)...
powershell -NoProfile -Command "Start-Process -FilePath '%EXE%' -ArgumentList 'uninstall' -Verb RunAs -Wait"
echo.
echo Uninstall completed and battery charge mode has been restored to Auto.
pause
