param(
    [switch]$NoBuild,
    [string]$Package = 'com.qcfood.tracker',
    [int]$Wait = 4,
    [string]$Serial = ''
)

$ErrorActionPreference = 'Continue'
$Repo = Split-Path $PSScriptRoot -Parent

$adb = "$env:LOCALAPPDATA\Android\Sdk\platform-tools\adb.exe"; if (-not (Test-Path $adb)) { $adb = 'C:\Program Files (x86)\Android\android-sdk\platform-tools\adb.exe' }
if (-not (Test-Path $adb)) { $adb = (Get-Command adb -EA 0).Source }
if (-not $adb) { 'adb not found'; exit 2 }

function Adb { param([string]$Cmd, [string]$Dest)
    # $Args is reserved in PowerShell, so the parameter is $Cmd. -Serial targets one device.
    $sel = if ($Serial) { "-s $Serial " } else { '' }
    if ($Dest) { cmd /s /c "`"$adb`" $sel$Cmd > `"$Dest`" 2>&1" } else { cmd /s /c "`"$adb`" $sel$Cmd >nul 2>&1" }
}

function CrashCount {
    $p = Join-Path $env:TEMP 'smoke-crash.log'
    if (Test-Path $p) { Remove-Item $p -Force }
    Adb "exec-out run-as $Package cat files/crash.log" $p
    if (-not (Test-Path $p)) { return 0 }
    $t = Get-Content $p -Raw
    if (-not $t) { return 0 }
    return ([regex]::Matches($t, 'Exception:')).Count
}

if (-not $NoBuild) {
    "[1] building"
    $out = cmd /c "dotnet build `"$Repo\QCFood.csproj`" -c Debug -f net10.0-android -p:EmbedAssembliesIntoApk=true 2>&1"
    $errs = @($out | Select-String ': error ' | ForEach-Object { $_.Line.Trim() } | Select-Object -Unique)
    if ($errs.Count) { "    BUILD FAILED"; $errs | Select-Object -First 8; exit 1 }
    "    clean"
}

$apk = Get-ChildItem "$Repo\bin\Debug\net10.0-android" -Filter '*-Signed.apk' -Recurse -EA 0 |
       Sort-Object LastWriteTime -Descending | Select-Object -First 1
if (-not $apk) { 'no apk'; exit 1 }
"[2] apk $([math]::Round($apk.Length/1MB,1)) MB"

"[3] installing"
Adb "install -r `"$($apk.FullName)`"" "$env:TEMP\smoke-install.txt"
$inst = Get-Content "$env:TEMP\smoke-install.txt" -Raw
if ($inst -notmatch 'Success') { "    install failed: $inst"; exit 1 }
"    installed"

$before = CrashCount
"[4] crash entries before: $before"

Adb "shell am force-stop $Package"
Adb "logcat -c"
Adb "shell am start -n $Package/crc6432c305f17d1b41a3.MainActivity"
Start-Sleep -Seconds $Wait

# Rev165 (Steps.txt Step 2.4): the app's own tab bar is found by its test labels
# (T.entry, T.library, T.history, T.profile) from the "QCFOOD at" log lines, and each
# page is confirmed by its "QCFOOD page <name>" line. uiautomator is not used any more:
# it fails while the + animates.
$sel = if ($Serial) { @('-s', $Serial) } else { @() }
function LogLines { @((& $adb @sel logcat -d -s DOTNET:I 2>$null) | Where-Object { $_ -match 'QCFOOD ' } | ForEach-Object { ($_ -split 'QCFOOD ', 2)[1].Trim() }) }
function TabAt([string]$id) {
    $hit = LogLines | Where-Object { $_ -match "^at $([regex]::Escape($id)) (\d+) (\d+)$" } | Select-Object -Last 1
    if ($hit -and $hit -match ' (\d+) (\d+)$') { return @([int]$Matches[1], [int]$Matches[2]) }
    $null
}
function WaitLine([string]$pattern, [int]$seconds) {
    for ($k = 0; $k -lt $seconds * 2; $k++) { if (LogLines | Where-Object { $_ -match $pattern }) { return $true }; Start-Sleep -Milliseconds 500 }
    $false
}

$tabs = @(
    @{ Name = 'Library'; Id = 'T.library'; Page = 'library' }
    @{ Name = 'History'; Id = 'T.history'; Page = 'history' }
    @{ Name = 'Profile'; Id = 'T.profile'; Page = 'profile' }
    @{ Name = 'Today';   Id = 'T.entry';   Page = 'entry' }
)

$results = @()
$ok = WaitLine '^positions end' 30
$results += ("    {0,-8} {1}" -f 'start', $(if ($ok) { 'ok' } else { 'CONTENT CHECK FAILED (Today never drew)' }))

foreach ($tab in $tabs) {
    $c = TabAt $tab.Id
    if (-not $c) { $results += "    $($tab.Name): CONTENT CHECK FAILED (tab $($tab.Id) not on screen)"; continue }
    & $adb @sel logcat -c 2>$null
    Adb "shell input tap $($c[0]) $($c[1])"
    $seen = WaitLine "^page $($tab.Page)`$" ($Wait + 6)
    $null = WaitLine '^positions end' 4
    $verdict = if ($seen) { 'ok' } else { 'CONTENT CHECK FAILED' }
    $results += ("    {0,-8} {1}" -f $tab.Name, $verdict)
}

"[5] walks"
$results | ForEach-Object { $_ }

$now = CrashCount
"[6] crash entries after : $now"

''
if ($now -gt $before) {
    "FAIL - $($now - $before) new exception(s) recorded"
    exit 1
}

'PASS - no new exceptions'
exit 0
