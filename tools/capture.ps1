param(
    [Parameter(Mandatory)][string]$Name,
    [string]$Serial = 'RFCX80L46YA',
    [string]$Out = ''
)

# Saves one screen of the running app: a 1080x2340 screenshot and the
# uiautomator element list (every view with its bounds). Used to build
# MasterSheet.html. Read-only: it never taps anything.

$ErrorActionPreference = 'Continue'
$Repo = Split-Path $PSScriptRoot -Parent
if (-not $Out) { $Out = Join-Path $Repo '_scratch\master' }
New-Item -ItemType Directory -Force -Path $Out | Out-Null

$adb = "$env:LOCALAPPDATA\Android\Sdk\platform-tools\adb.exe"; if (-not (Test-Path $adb)) { $adb = 'C:\Program Files (x86)\Android\android-sdk\platform-tools\adb.exe' }

# Wake the screen if it is off, so the capture is not black.
$wake = & $adb -s $Serial shell 'dumpsys power | grep mWakefulness='
if ($wake -notmatch 'Awake') {
    & $adb -s $Serial shell input keyevent KEYCODE_WAKEUP | Out-Null
    Start-Sleep -Milliseconds 800
}

$png = Join-Path $Out "$Name.png"
$xml = Join-Path $Out "$Name.xml"

# PowerShell's own > corrupts binary output, so the redirect runs in cmd.exe.
& $env:ComSpec /c "`"$adb`" -s $Serial exec-out screencap -p > `"$png`""
& $adb -s $Serial shell uiautomator dump /sdcard/qc-dump.xml | Out-Null
& $adb -s $Serial pull -q /sdcard/qc-dump.xml "$xml" 2>$null | Out-Null

$ok = (Test-Path $png) -and ((Get-Item $png).Length -gt 10000) -and (Test-Path $xml)
"{0}: png {1} KB, xml {2}" -f $Name, [math]::Round((Get-Item $png).Length / 1KB), $(if ($ok) { 'ok' } else { 'FAILED' })
