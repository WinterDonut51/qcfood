# Scrcpy\watch.ps1 - start the phone mirror when the phone is plugged in,
# and close it when the phone is unplugged.
#
#   powershell -NoProfile -ExecutionPolicy Bypass -File Scrcpy\watch.ps1
#
# Polls adb every two seconds. Edge triggered: it starts scrcpy on the
# transition from absent to present, so closing the window by hand while the
# phone is still attached does not reopen it. The emulator is ignored; only a
# cabled phone counts. The window size lives in screen.ps1, not here.

param(
    [int]$PollSeconds = 1,
    [string]$AdbPath = 'C:\Program Files (x86)\Android\android-sdk\platform-tools\adb.exe'
)

$ErrorActionPreference = 'Continue'

$screen = Join-Path $PSScriptRoot 'screen.ps1'
$exe = Join-Path $env:LOCALAPPDATA 'scrcpy\scrcpy.exe'

if (-not (Test-Path $AdbPath)) {
    $found = (Get-Command adb -ErrorAction SilentlyContinue).Source
    if ($found) { $AdbPath = $found }
}

if (-not (Test-Path $AdbPath)) {
    Write-Host 'adb not found. Set -AdbPath or install the Android SDK.' -ForegroundColor Red
    exit 2
}

if (-not (Test-Path $exe)) {
    Write-Host "scrcpy not found at $exe." -ForegroundColor Red
    exit 2
}

if (-not (Test-Path $screen)) {
    Write-Host "screen.ps1 not found at $screen." -ForegroundColor Red
    exit 2
}

# One watcher only. The Startup shortcut and the VS Code task can both fire,
# and two pollers could race between the scrcpy check and the launch.
$mutex = New-Object System.Threading.Mutex($false, 'Global\QCFoodScrcpyWatch')

try {
    $owned = $mutex.WaitOne(0)
}
catch [System.Threading.AbandonedMutexException] {
    $owned = $true
}

if (-not $owned) {
    Write-Host 'another watcher is already running; exiting.'
    exit 0
}

# The wrapper that runs screen.ps1. Kept so a failed launch can be retried and
# so the wrapper is not left behind when the phone goes away.
$script:mirrorPid = 0

# True once scrcpy has actually been seen running for the current launch. A
# window that appears and is then closed by hand is a deliberate close, not a
# failed launch, so it is not reopened until the next plug event.
$script:mirrorSeen = $false

# A cabled phone is a serial with no colon and no emulator- prefix, in the
# "device" state. Unauthorized and offline devices do not count.
function Get-PhoneSerial {
    $out = & $AdbPath devices 2>$null

    foreach ($line in $out) {
        if ($line -match '^(\S+)\s+device\s*$') {
            $serial = $Matches[1]
            if ($serial -like 'emulator-*') { continue }
            if ($serial -like '*:*') { continue }
            return $serial
        }
    }

    return $null
}

function Test-WrapperAlive {
    if ($script:mirrorPid -le 0) { return $false }
    return [bool](Get-Process -Id $script:mirrorPid -ErrorAction SilentlyContinue)
}

function Start-Mirror {
    if (Get-Process -Name scrcpy -ErrorAction SilentlyContinue) {
        Write-Host 'scrcpy is already open; not starting a second window.'
        return
    }

    # A wrapper that is still starting has not produced scrcpy yet. Launching
    # again here is what produced duplicate windows during testing.
    if (Test-WrapperAlive) { return }

    $p = Start-Process -FilePath 'powershell' `
        -ArgumentList @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', "`"$screen`"") `
        -PassThru -WindowStyle Hidden

    $script:mirrorPid = $p.Id
    $script:mirrorSeen = $false
    Write-Host "phone attached - started scrcpy (wrapper pid $($p.Id))" -ForegroundColor Green
}

function Stop-Mirror {
    $procs = Get-Process -Name scrcpy -ErrorAction SilentlyContinue

    if ($procs) {
        foreach ($p in $procs) { Stop-Process -Id $p.Id -Force -ErrorAction SilentlyContinue }
        Write-Host 'phone detached - closed scrcpy' -ForegroundColor Yellow
    }

    if (Test-WrapperAlive) {
        Stop-Process -Id $script:mirrorPid -Force -ErrorAction SilentlyContinue
    }

    $script:mirrorPid = 0
    $script:mirrorSeen = $false
}

Write-Host "watching for the phone every $PollSeconds s. Ctrl+C to stop." -ForegroundColor Cyan

$present = [bool](Get-PhoneSerial)

if ($present) { Start-Mirror }

while ($true) {
    Start-Sleep -Seconds $PollSeconds

    $now = [bool](Get-PhoneSerial)

    if ($now -and -not $present) {
        Start-Mirror
    }
    elseif (-not $now -and $present) {
        Stop-Mirror
    }
    elseif ($now -and $present) {
        $running = [bool](Get-Process -Name scrcpy -ErrorAction SilentlyContinue)

        if ($running) {
            $script:mirrorSeen = $true
        }
        elseif (-not $script:mirrorSeen -and -not (Test-WrapperAlive)) {
            # The launch never produced a window and its wrapper has gone, so
            # it failed. Retry. A window that was seen and then closed by hand
            # is left closed until the next plug event.
            Write-Host 'launch produced no window - retrying' -ForegroundColor Yellow
            Start-Mirror
        }
    }

    $present = $now
}
