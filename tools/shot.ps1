# Installs the latest debug APK on a device, restarts the app and saves a screenshot.
# Usage: powershell -ep bypass -f tools\shot.ps1 -Name today [-NoInstall] [-Serial emulator-5554]
param([string]$Name = 'shot', [switch]$NoInstall, [string]$Serial = 'emulator-5554', [string]$Package = 'com.qcfood.tracker', [int]$Wait = 7)
$adb = "$env:LOCALAPPDATA\Android\Sdk\platform-tools\adb.exe"
$repo = Split-Path $PSScriptRoot -Parent
$out = Join-Path $repo '_scratch\shots'
New-Item -ItemType Directory -Force $out | Out-Null
if (-not $NoInstall) {
    $apk = Get-ChildItem "$repo\bin\Debug\net10.0-android" -Filter '*-Signed.apk' -Recurse | Sort-Object LastWriteTime -Descending | Select-Object -First 1
    & $adb -s $Serial install -r $apk.FullName 2>&1 | Select-Object -Last 1
    & $adb -s $Serial shell am force-stop $Package
    & $adb -s $Serial shell am start -n "$Package/crc6432c305f17d1b41a3.MainActivity" | Out-Null
    Start-Sleep $Wait
}
cmd /s /c "`"$adb`" -s $Serial exec-out screencap -p > `"$out\$Name.png`""
"$out\$Name.png"
