# Automatic tester (Steps.txt Step 2, PLAN.txt 5). Runs every check in tools\uitest.json on
# one device and writes TestReport.html (repo root) with a screenshot beside every failure.
# The app writes "QCFOOD ..." lines to the Android log (Controls\TestTrace.cs and friends);
# this script taps controls where the app says they are, never at fixed points.
#
# Usage (one line each):
#   powershell -ep bypass -f tools\uitest.ps1                         emulator, newest APK
#   powershell -ep bypass -f tools\uitest.ps1 -Device phone           the Galaxy S24
#   powershell -ep bypass -f tools\uitest.ps1 -Build                  build first
#   powershell -ep bypass -f tools\uitest.ps1 -Only D3,C1             only checks whose id starts so
#   powershell -ep bypass -f tools\safe-test.ps1 -Serial RFCX80L46YA -Test tools\uitest.ps1 -TestArgs -NoInstall
# Checks may add and delete food, so run the phone through safe-test (backup, clear, restore).
# Exit 0 = every check passed (pending ones are skipped), 1 = a check failed, 2 = setup failed.
param(
    [ValidateSet('emulator', 'phone')][string]$Device = 'emulator',
    [string]$Serial = '',
    [switch]$Build,
    [switch]$NoInstall,
    [string[]]$Only = @(),
    [string]$Package = 'com.qcfood.tracker'
)
$ErrorActionPreference = 'Continue'
$repo = Split-Path $PSScriptRoot -Parent
if (-not $Serial) { $Serial = if ($Device -eq 'phone') { 'RFCX80L46YA' } else { 'emulator-5554' } }
$adb = "$env:LOCALAPPDATA\Android\Sdk\platform-tools\adb.exe"
if (-not (Test-Path $adb)) { $adb = 'C:\Program Files (x86)\Android\android-sdk\platform-tools\adb.exe' }
$stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
$shots = Join-Path $repo "_scratch\uitest\$Serial-$stamp"
New-Item -ItemType Directory -Force $shots | Out-Null
$Activity = "$Package/crc6432c305f17d1b41a3.MainActivity"

# ------------------------------------------------------------------ device helpers
function A { & $adb -s $Serial @args 2>$null }
function ClearLog { A logcat -c }
function Log { @((A logcat -d -s DOTNET:I) | Where-Object { $_ -match 'QCFOOD ' } | ForEach-Object { ($_ -split 'QCFOOD ', 2)[1].Trim() }) }
function Shot([string]$name) { $f = Join-Path $shots "$name.png"; cmd /s /c "`"$adb`" -s $Serial exec-out screencap -p > `"$f`""; $f }
function Crashes { $t = A exec-out run-as $Package cat files/crash.log; if (-not $t) { 0 } else { ([regex]::Matches(($t -join "`n"), 'Exception:')).Count } }
function Top { "$((A shell dumpsys activity activities) | Select-String 'topResumedActivity' | Select-Object -First 1)".Trim() }
function Screen { $s = "$(A shell wm size)"; if ($s -match '(\d+)x(\d+)\s*$') { @([int]$Matches[1], [int]$Matches[2]) } else { @(1080, 2340) } }

# Where labelled controls are: id -> list of "x y". Each "positions begin ... end" block
# lists what one part of the screen holds (a page, a sheet, the Undo bar), so blocks are
# merged and a later block replaces an id's earlier entries. The log is cleared before
# every tap, so only positions from the current screen are seen. A sheet that closes
# logs the page again, so ids inside it fall away.
$script:Known = @{}
function Positions {
    $lines = Log
    # Start from what was known before the last log clear (a tap that changes nothing
    # on screen logs no new positions); 'launch' and every new page reset it.
    $map = @{}; foreach ($k in $script:Known.Keys) { $map[$k] = $script:Known[$k] }
    if (-not $lines -or $lines.Count -eq 0) { return $map }
    $block = $null
    foreach ($l in $lines) {
        # A new page: anything logged before it (e.g. while the page was still sliding in) is stale.
        if ($l -match '^page ') { $map = @{}; continue }
        if ($l -eq 'positions begin') { $block = @{}; continue }
        if ($l -eq 'positions end') {
            if ($block) { foreach ($k in $block.Keys) { $map[$k] = $block[$k] } }
            $block = $null; continue
        }
        if ($l -match '^sheet (closed|closed-now) (\S+)') { foreach ($k in @($map.Keys)) { if ($k -like "$($Matches[2]).*") { $map.Remove($k) } } }
        if ($null -ne $block -and $l -match '^at (\S+) (-?\d+) (-?\d+)$') {
            # Kept as a list of "x y" strings: nested arrays flatten in PowerShell.
            if (-not $block.ContainsKey($Matches[1])) { $block[$Matches[1]] = New-Object System.Collections.ArrayList }
            [void]$block[$Matches[1]].Add("$($Matches[2]) $($Matches[3])")
        }
    }
    $script:Known = $map
    $map
}

# Waits until a log line matches (regex), up to $ms. Returns the line or $null.
function WaitFor([string]$pattern, [int]$ms = 6000) {
    $end = (Get-Date).AddMilliseconds($ms)
    do {
        $hit = Log | Where-Object { $_ -match $pattern } | Select-Object -Last 1
        if ($hit) { return $hit }
        Start-Sleep -Milliseconds 250
    } while ((Get-Date) -lt $end)
    $null
}

# ------------------------------------------------------------------ one step
# Returns $null when the step worked, or a short reason when it did not.
$script:W = 1080; $script:H = 2340
function Step([string]$s) {
    $parts = $s -split ' ', 2
    $verb = $parts[0]; $arg = if ($parts.Count -gt 1) { $parts[1] } else { '' }
    switch ($verb) {
        'launch' { A shell am force-stop $Package; ClearLog; $script:Known = @{}; A shell am start -n $Activity | Out-Null
                   if (-not (WaitFor '^page entry' 40000)) { return 'Today did not appear' }; $null = WaitFor '^positions end' 8000; Start-Sleep -Milliseconds 800; Start-Sleep -Milliseconds 900; return $null }
        'resume' { A shell am start -n $Activity | Out-Null; Start-Sleep 2; return $null }
        'home'   { ClearLog; A shell input keyevent 3; Start-Sleep 1; return $null }
        'back'   { ClearLog; A shell input keyevent 4; Start-Sleep -Milliseconds 1200; return $null }
        'wait'   { Start-Sleep -Milliseconds ([int]$arg); return $null }
        'clear'  { ClearLog; return $null }
        'hidekb' { A shell input keyevent 111; Start-Sleep -Milliseconds 500; return $null }
        'type'   { A shell input text ($arg -replace ' ', '%s'); Start-Sleep -Milliseconds 900; return $null }
        'tapxy'  { $xy = $arg -split ' '; ClearLog; A shell input tap $xy[0] $xy[1]; Start-Sleep -Milliseconds 1200; return $null }
        'dim'    { ClearLog; A shell input tap ([int]($script:W / 2)) ([int]($script:H * 0.045)); Start-Sleep -Milliseconds 1200; return $null }
        'tap'    {
            # "tap <id> [nth] [dx]": dx moves the tap left/right of the centre, in pixels.
            $a = $arg -split ' '; $id = $a[0]; $nth = if ($a.Count -gt 1) { [int]$a[1] } else { 1 }
            $dx = if ($a.Count -gt 2) { [int]$a[2] } else { 0 }
            $p = $null
            for ($try = 0; $try -lt 12 -and -not $p; $try++) {
                $m = Positions
                if ($m.ContainsKey($id) -and $m[$id].Count -ge $nth) { $p = $m[$id][$nth - 1] } else { Start-Sleep -Milliseconds 300 }
            }
            if (-not $p) { return "no position for $id" }
            $xy = $p -split ' '; ClearLog; A shell input tap ([int]$xy[0] + $dx) $xy[1]; Start-Sleep -Milliseconds 1300; return $null
        }
        'swipe'  {
            $a = $arg -split ' '; $dir = $a[0]; $y = [int]($script:H * 0.55); $x = [int]($script:W / 2)
            if ($a.Count -gt 1) { $m = Positions; if (-not $m.ContainsKey($a[1])) { return "no position for $($a[1])" }; $xy = $m[$a[1]][0] -split ' '; $x = [int]$xy[0]; $y = [int]$xy[1] }
            ClearLog
            switch ($dir) {
                'right' { A shell input swipe ([int]($script:W * 0.18)) $y ([int]($script:W * 0.83)) $y 200 }
                'left'  { A shell input swipe ([int]($script:W * 0.83)) $y ([int]($script:W * 0.18)) $y 200 }
                'down'  { A shell input swipe $x $y $x ([int]($script:H * 0.92)) 250 }
                'up'    { A shell input swipe $x ([int]($script:H * 0.75)) $x ([int]($script:H * 0.30)) 300 }
            }
            Start-Sleep -Milliseconds 1400; return $null
        }
        'expect' {
            if (-not (WaitFor $arg)) { return "no log line /$arg/" }
            # Then wait (up to 2.5 s) for a position block written AFTER that line.
            $end = (Get-Date).AddMilliseconds(2500)
            do {
                $l = Log; $at = -1
                for ($i = $l.Count - 1; $i -ge 0; $i--) { if ($l[$i] -match $arg) { $at = $i; break } }
                if ($at -ge 0 -and @($l[$at..($l.Count - 1)] | Where-Object { $_ -eq 'positions end' }).Count) { break }
                Start-Sleep -Milliseconds 250
            } while ((Get-Date) -lt $end)
            return $null
        }
        'absent' { Start-Sleep -Milliseconds 600; if (Log | Where-Object { $_ -match $arg }) { return "unexpected /$arg/" } else { return $null } }
        'seen'   { for ($i = 0; $i -lt 10; $i++) { if ((Positions).ContainsKey($arg)) { return $null }; Start-Sleep -Milliseconds 300 }; return "$arg not on screen" }
        'gone'   { Start-Sleep -Milliseconds 500; if ((Positions).ContainsKey($arg)) { return "$arg still on screen" } else { return $null } }
        'nowide' { Start-Sleep -Milliseconds 700; $w = @(Log | Where-Object { $_ -match '^wide ' }); if ($w.Count) { return ('wider than the screen: ' + (($w | Select-Object -Unique -First 3) -join '; ')) } else { return $null } }
        'top'    { $t = Top; $ok = if ($arg -eq 'app') { $t -match $Package } else { $t -notmatch $Package }; if ($ok) { return $null } else { return "top activity: $t" } }
        default  { return "unknown step '$s'" }
    }
}

# The + colour, sampled from screenshots, for the "fades through colours" check.
function PlusColours {
    Add-Type -AssemblyName System.Drawing
    $m = Positions; if (-not $m.ContainsKey('T.C')) { return @() }
    $xy = $m['T.C'][0] -split ' '; $x = [int]$xy[0] - 30; $y = [int]$xy[1] - 30
    $cols = @()
    for ($i = 0; $i -lt 4; $i++) {
        $f = Join-Path $env:TEMP "uitest-fade-$i.png"
        cmd /s /c "`"$adb`" -s $Serial exec-out screencap -p > `"$f`""
        $b = [Drawing.Bitmap]::FromFile($f); $c = $b.GetPixel($x, $y); $b.Dispose()
        $cols += ('#{0:X2}{1:X2}{2:X2}' -f $c.R, $c.G, $c.B)
        Start-Sleep -Milliseconds 1800
    }
    $cols
}

# ------------------------------------------------------------------ setup
"uitest on $Serial ($Device)"
if ("$(A get-state)".Trim() -ne 'device') { "device $Serial is not connected"; exit 2 }
$size = Screen; $script:W = $size[0]; $script:H = $size[1]
if ($Build) {
    '[build]'
    $out = cmd /c "dotnet build `"$repo\QCFood.csproj`" -c Debug -f net10.0-android -p:EmbedAssembliesIntoApk=true 2>&1"
    if ($out | Select-String ': error ') { 'BUILD FAILED'; exit 2 }
}
if (-not $NoInstall) {
    $apk = Get-ChildItem "$repo\bin\Debug\net10.0-android" -Filter '*-Signed.apk' -Recurse -EA 0 | Sort-Object LastWriteTime -Descending | Select-Object -First 1
    if (-not $apk) { 'no APK - run with -Build'; exit 2 }
    $r = "$(A install -r $apk.FullName)"
    if ($r -notmatch 'Success') { "install failed: $r"; exit 2 }
    "[install] $($apk.Name)"
}
$json = Get-Content (Join-Path $PSScriptRoot 'uitest.json') -Raw | ConvertFrom-Json
$checks = @($json.checks)
$Only = @($Only | ForEach-Object { $_ -split ',' } | Where-Object { $_ })
if ($Only.Count) { $checks = @($json.checks | Where-Object { $id = $_.id; @($Only | Where-Object { $id.StartsWith($_) }).Count -gt 0 }) }
$crashBefore = Crashes
"[checks] $($checks.Count), crash entries before: $crashBefore"

# ------------------------------------------------------------------ run
$results = @()
$pass = 0; $fail = 0; $pend = 0
foreach ($c in $checks) {
    if ($c.pending) { $pend++; $results += [pscustomobject]@{ Id = $c.id; Area = $c.area; Name = $c.name; State = 'PENDING'; Why = $c.pending; Shot = '' }; ('  ----  {0,-10} {1}  (pending: {2})' -f $c.id, $c.name, $c.pending); continue }
    # A failing check runs once more from its start; only a second failure counts. A pass
    # on the retry is reported as "PASS (retry: <first reason>)" so flaky spots stay visible.
    $first = $null
    for ($attempt = 1; $attempt -le 2; $attempt++) {
        $why = $null
        if ($c.from) { foreach ($s in @($json.starts.($c.from))) { $why = Step $s; if ($why) { $why = "start '$($c.from)': $why"; break } } }
        if (-not $why) { foreach ($s in @($c.steps)) { $why = Step $s; if ($why) { break } } }
        if (-not $why -and $c.special -eq 'plusfade') { $cols = @(PlusColours); if (($cols | Select-Object -Unique).Count -lt 3) { $why = 'colours: ' + ($cols -join ' ') } }
        if (-not $why) { break }
        if ($attempt -eq 1) { $first = $why; $null = Shot "$($c.id)-try1"; if ($c.after) { foreach ($s in @($c.after)) { $null = Step $s } } }
    }
    if (-not $why -and $first) { $why = $null; $c | Add-Member -Force NoteProperty retried "retry: $first" }
    $shot = ''
    if ($why) { $fail++; $shot = Shot $c.id; $state = 'FAIL' } else { $pass++; $state = 'PASS' }
    $note = if ($why) { "$why" } elseif ($c.retried) { $c.retried } else { '' }
    $results += [pscustomobject]@{ Id = $c.id; Area = $c.area; Name = $c.name; State = $state; Why = $note; Shot = $shot }
    ('  {0}  {1,-10} {2}{3}' -f $state, $c.id, $c.name, $(if ($note) { "  <- $note" } else { '' }))
    if ($why -and $c.after) { foreach ($s in @($c.after)) { $null = Step $s } }
}
$crashAfter = Crashes
if ($crashAfter -gt $crashBefore) { $fail++; $results += [pscustomobject]@{ Id = 'X.crash'; Area = 'App'; Name = 'no new crash entries'; State = 'FAIL'; Why = "before $crashBefore, after $crashAfter"; Shot = '' }; "  FAIL  X.crash     new crash entries: $crashBefore -> $crashAfter" }
else { $pass++; $results += [pscustomobject]@{ Id = 'X.crash'; Area = 'App'; Name = 'no new crash entries'; State = 'PASS'; Why = "before $crashBefore, after $crashAfter"; Shot = '' }; "  PASS  X.crash     no new crash entries ($crashBefore)" }

# ------------------------------------------------------------------ report
function Esc([string]$s) { [Net.WebUtility]::HtmlEncode($s) }
$rows = foreach ($r in $results) {
    $img = ''
    if ($r.Shot -and (Test-Path $r.Shot)) {
        $b64 = [Convert]::ToBase64String([IO.File]::ReadAllBytes($r.Shot))
        $img = "<img src='data:image/png;base64,$b64'>"
    }
    "<tr class='$($r.State.ToLower())'><td>$(Esc $r.Id)</td><td>$(Esc $r.Area)</td><td>$(Esc $r.Name)</td><td><b>$($r.State)</b></td><td>$(Esc $r.Why)</td><td>$img</td></tr>"
}
$head = "QCFood test report - $Serial ($Device) - $(Get-Date -Format 'yyyy-MM-dd HH:mm')"
$html = @"
<!doctype html><html><head><meta charset='utf-8'><title>$head</title><style>
body{font-family:Segoe UI,Arial,sans-serif;margin:20px;color:#1C1C1E}
h1{font-size:20px} .sum{font-size:16px;margin-bottom:12px}
table{border-collapse:collapse;width:100%} td,th{border-bottom:1px solid #E6E6E6;padding:6px 8px;text-align:left;vertical-align:top;font-size:13px}
tr.pass b{color:#12B76A} tr.fail b{color:#E5484D} tr.pending b{color:#9AA7B4} tr.fail{background:#FDF1F1}
img{width:240px;border:1px solid #DDD;border-radius:8px}
</style></head><body><h1>$head</h1>
<div class='sum'>$pass passed, $fail failed, $pend pending (not built yet). Screenshots: $shots</div>
<table><tr><th>Id</th><th>Area</th><th>Check</th><th>Result</th><th>Why</th><th>Screen</th></tr>
$($rows -join "`n")
</table></body></html>
"@
$report = Join-Path $repo 'TestReport.html'
[IO.File]::WriteAllText($report, $html, (New-Object Text.UTF8Encoding $false))
''
"report: $report"
"RESULT $Serial : $pass passed, $fail failed, $pend pending"
if ($fail) { exit 1 } else { exit 0 }
