# Step 1 (Steps.txt) check on one device: taps through Today and reads the app's own
# "QCFOOD ..." log lines (adb logcat) to decide pass or fail. Screenshots go to
# _scratch\shots\<prefix>-NN.png. The app must already be installed (tools\shot.ps1).
# Copies made by the test are undone by the test (Undo), so the diary ends as it began.
# Usage: powershell -ep bypass -f tools\step1-check.ps1 -Serial RFCX80L46YA -Prefix p1
param([string]$Serial = 'emulator-5554', [string]$Prefix = 's1', [string]$Package = 'com.qcfood.tracker')
$ErrorActionPreference = 'Continue'
$adb = "$env:LOCALAPPDATA\Android\Sdk\platform-tools\adb.exe"
$repo = Split-Path $PSScriptRoot -Parent
$shots = Join-Path $repo '_scratch\shots'
New-Item -ItemType Directory -Force $shots | Out-Null
$script:n = 0; $script:pass = 0; $script:fail = 0

function A { & $adb -s $Serial @args 2>$null }
function Tap($x, $y) { A shell input tap $x $y; Start-Sleep -Milliseconds 1100 }
function Swipe($x1, $y1, $x2, $y2) { A shell input swipe $x1 $y1 $x2 $y2 200; Start-Sleep -Milliseconds 1400 }
function Back { A shell input keyevent 4; Start-Sleep -Milliseconds 1100 }
function Shot { $script:n++; $f = Join-Path $shots ('{0}-{1:D2}.png' -f $Prefix, $script:n); cmd /s /c "`"$adb`" -s $Serial exec-out screencap -p > `"$f`"" }
function ClearLog { A logcat -c }
function Log { (A logcat -d -s DOTNET:I) | Where-Object { $_ -match 'QCFOOD' } | ForEach-Object { ($_ -split 'QCFOOD ', 2)[1] } }
function Last($pattern) { Log | Where-Object { $_ -match $pattern } | Select-Object -Last 1 }
function Check([string]$name, [bool]$ok, [string]$seen) {
    Shot
    if ($ok) { $script:pass++; '  PASS  {0,-44} {1}' -f $name, $seen } else { $script:fail++; '  FAIL  {0,-44} {1}' -f $name, $seen }
}
function Crashes { $t = A exec-out run-as $Package cat files/crash.log; if (-not $t) { 0 } else { ([regex]::Matches(($t -join "`n"), 'Exception:')).Count } }
function Launch { A shell am start -n "$Package/crc6432c305f17d1b41a3.MainActivity" | Out-Null }

# Where a labelled control is right now, from the app's last "QCFOOD at <id> x y" block
# (Controls/TestTrace.cs). Read it BEFORE ClearLog. -Nth picks the 1st, 2nd ... match.
function Pos([string]$id, [int]$Nth = 1) {
    $lines = @(Log)
    $start = [array]::LastIndexOf($lines, 'positions begin')
    if ($start -lt 0) { return $null }
    $hits = @($lines[$start..($lines.Count - 1)] | Where-Object { $_ -match "^at $([regex]::Escape($id)) (\d+) (\d+)$" })
    if ($hits.Count -lt $Nth) { return $null }
    $null = $hits[$Nth - 1] -match ' (\d+) (\d+)$'
    return @([int]$Matches[1], [int]$Matches[2])
}
function TapId([string]$id, [int]$Nth = 1) {
    $p = Pos $id $Nth
    if (-not $p) { "        (no position for $id)"; return }
    ClearLog; Tap $p[0] $p[1]
}

"Step 1 check on $Serial"
$before = Crashes
A shell am force-stop $Package
Launch
Start-Sleep 6

# 1 day swipe and the back icon
ClearLog; Swipe 200 1300 900 1300; $l = Last 'today title'
Check 'swipe right -> Yesterday' ($l -match 'title=Yesterday') $l
ClearLog; Swipe 900 1300 200 1300; $l = Last 'today title'
Check 'swipe left -> Today' ($l -match 'title=Today') $l
ClearLog; Swipe 900 1300 200 1300; $l = Last 'today title'
Check 'swipe left -> Tomorrow' ($l -match 'title=Tomorrow') $l
TapId 'D1.back'; $l = Last 'today title'
Check 'back icon after title -> Today' ($l -match 'title=Today') $l

# 2 sort (on yesterday, which has food). Icons: 642 energy, 643 protein, 644 fat, 645 carbs.
Swipe 200 1300 900 1300
TapId 'D1.n642'; $l = Last 'today title'
Check 'energy icon -> sorted, one card' ($l -match 'sort=Energy' -and $l -match 'cards=1') $l
TapId 'D1.n642'; $l = Last 'today title'
Check 'same icon again -> sort off' ($l -match 'sort=None' -and $l -match 'cards=4') $l
TapId 'D1.n643'; $l = Last 'today title'
Check 'protein icon -> sorted by protein' ($l -match 'sort=Protein') $l
TapId 'D1.n644'; $l = Last 'today title'
Check 'fat icon -> switches to fat' ($l -match 'sort=Fat') $l
TapId 'D1.n645'; $l = Last 'today title'
Check 'carbs icon -> switches to carbs' ($l -match 'sort=Carbs') $l
TapId 'D1.sort.X'; $l = Last 'today title'
Check 'sort X -> sort off' ($l -match 'sort=None') $l

# 3 Back rules and the background pause
TapId 'D1.n642'
ClearLog; Back; $l = Last 'today title'
Check 'Back while sorted -> sort off, same day' ($l -match 'sort=None' -and $l -match 'title=Yesterday') $l
ClearLog; Back; $l = Last 'today title'
Check 'Back on another day -> Today' ($l -match 'title=Today') $l
ClearLog; Back; Start-Sleep 1
$top = "$((A shell dumpsys activity activities) | Select-String 'topResumedActivity' | Select-Object -First 1)".Trim()
Check 'Back on Today -> leaves the app' ($top -notmatch $Package) $top
Launch; Start-Sleep 3
$fade = (Log | Where-Object { $_ -match 'create-fade' }) -join ', '
Check '+ paused in background, resumes' ($fade -match 'app-running=False' -and $fade -match 'app-running=True') $fade

# 4 copy a past row to today, then Undo (Mayonnaise row on yesterday's breakfast)
Swipe 200 1300 900 1300
TapId 'D1.row.copy'; $u = Last 'undo-bar'
Check 'past day + -> "Copied to today" bar' ($u -match 'Copied to today' -and $u -match 'undo=True') $u
ClearLog; Tap 925 1893; $l = Last 'today title'
Check 'Undo -> copy removed again' ($null -ne $l) $l
TapId 'D1.back'

# 5 copy yesterday's lunch, then Undo
TapId 'D1.20.copy'; $u = Last 'undo-bar'
Check 'Copy yesterday''s lunch -> bar with Undo' ($u -match 'Copied' -and $u -match 'undo=True') $u
ClearLog; Tap 925 1893; $l = Last 'today title'
Check 'Undo -> lunch removed again' ($null -ne $l) $l

# 6 Create sheet closes four ways
foreach ($way in 'X', 'dim', 'swipe', 'Back') {
    Tap 540 2100; ClearLog
    switch ($way) { 'X' { Tap 980 1488 } 'dim' { Tap 540 600 } 'swipe' { Swipe 540 1395 540 2150 } 'Back' { Back } }
    $s = Last 'sheet closed'
    Check "Create sheet closes by $way" ($s -match 'C1') $s
}

# 7 calendar closes by dim, swipe, Back
foreach ($way in 'dim', 'swipe', 'Back') {
    Tap 200 262; Start-Sleep -Milliseconds 400; ClearLog
    switch ($way) { 'dim' { Tap 540 300 } 'swipe' { Swipe 540 652 540 1900 } 'Back' { Back } }
    $s = Last 'sheet (closed|closed-now)'
    Check "Calendar closes by $way" ($null -ne $s) $s
}

# 8 the + fades through colours (sampled from screenshots)
Add-Type -AssemblyName System.Drawing
$cols = @()
for ($i = 0; $i -lt 4; $i++) {
    $f = Join-Path $env:TEMP "fade-$Serial-$i.png"
    cmd /s /c "`"$adb`" -s $Serial exec-out screencap -p > `"$f`""
    $b = [Drawing.Bitmap]::FromFile($f); $c = $b.GetPixel(505, 2060); $b.Dispose()
    $cols += ('#{0:X2}{1:X2}{2:X2}' -f $c.R, $c.G, $c.B)
    Start-Sleep -Milliseconds 1800
}
Check '+ fades through colours' (($cols | Select-Object -Unique).Count -ge 3) ($cols -join ' ')

$after = Crashes
Check 'no new crash entries' ($after -le $before) "before $before, after $after"
''
"RESULT $Serial : $script:pass passed, $script:fail failed"
if ($script:fail) { exit 1 } else { exit 0 }

