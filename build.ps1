param()

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $root

$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) {
    Write-Error "C# compiler not found at $csc"
    exit 1
}

$dist = Join-Path $root "dist"
$logs = Join-Path $root "logs"
if (-not (Test-Path $dist)) { New-Item -ItemType Directory -Path $dist | Out-Null }
if (-not (Test-Path $logs)) { New-Item -ItemType Directory -Path $logs | Out-Null }

$coreFiles = @(Get-ChildItem (Join-Path $root "src\Core\*.cs") | Select-Object -ExpandProperty FullName)
$serviceFiles = @(Get-ChildItem (Join-Path $root "src\Service\*.cs") | Select-Object -ExpandProperty FullName)
$trayFiles = @(Get-ChildItem (Join-Path $root "src\TrayApp\*.cs") | Select-Object -ExpandProperty FullName)
$testFiles = @(Get-ChildItem (Join-Path $root "src\Tests\*.cs") | Select-Object -ExpandProperty FullName)

Write-Host "Compiling VictusBattery.Core.dll..."
& $csc /nologo /optimize+ /utf8output /target:library /out:"$dist\VictusBattery.Core.dll" /r:"System.Management.dll" /r:"System.Runtime.Serialization.dll" /r:"System.ServiceProcess.dll" @coreFiles
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

Write-Host "Compiling VictusBatteryService.exe..."
& $csc /nologo /optimize+ /utf8output /target:exe /out:"$dist\VictusBatteryService.exe" /r:"$dist\VictusBattery.Core.dll" /r:"System.ServiceProcess.dll" /r:"System.Management.dll" /r:"System.Runtime.Serialization.dll" @serviceFiles
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

Write-Host "Compiling VictusBatteryControl.exe..."
& $csc /nologo /optimize+ /utf8output /target:winexe /out:"$dist\VictusBatteryControl.exe" /r:"$dist\VictusBattery.Core.dll" /r:"System.Windows.Forms.dll" /r:"System.Drawing.dll" /r:"System.Runtime.Serialization.dll" @trayFiles
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

Write-Host "Compiling VictusBattery.Tests.exe..."
& $csc /nologo /optimize+ /utf8output /target:exe /out:"$dist\VictusBattery.Tests.exe" /r:"$dist\VictusBattery.Core.dll" /r:"System.Runtime.Serialization.dll" @testFiles
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

Write-Host "All build steps completed successfully!" -ForegroundColor Green
