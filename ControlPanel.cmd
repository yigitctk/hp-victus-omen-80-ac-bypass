@echo off
set "DIR=%~dp0"
if exist "%DIR%dist\VictusBatteryControl.exe" (
    start "" "%DIR%dist\VictusBatteryControl.exe"
) else if exist "C:\Program Files\VictusPilLimiter\VictusBatteryControl.exe" (
    start "" "C:\Program Files\VictusPilLimiter\VictusBatteryControl.exe"
) else (
    echo VictusBatteryControl.exe not found. Please run build.ps1 or Install.cmd first.
    pause
)
