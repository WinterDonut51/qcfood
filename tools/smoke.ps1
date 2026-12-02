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

function Dump { param([string]$Path)
    Adb "shell uiautomator dump /sdcard/d.xml"
    Adb "pull /sdcard/d.xml `"$Path`""
    if (Test-Path $Path) {
        try { [xml](Get-Content $Path -Raw) } catch { $null }
    } else { $null }
}

function Center { param($Node)
    if ($Node.bounds -match '\[(\d+),(\d+)\]\[(\d+),(\d+)\]') {
        return @([int]( ([int]$Matches[1] + [int]$Matches[3]) / 2 ), [int]( ([int]$Matches[2] + [int]$Matches[4]) / 2 ))
    }
    return $null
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
Adb "shell am start -n $Package/crc6432c305f17d1b41a3.MainActivity"
Start-Sleep -Seconds $Wait

$tabs = @(
    @{ Name='Today';    Expect='Breakfast|Lunch|Dinner|Nutrient Summary' }
    @{ Name='Library';  Expect='Ingredients|Recipes' }
    @{ Name='History';  Expect='kJ|Latest|protein|Protein' }
    @{ Name='Profile';  Expect='Target|Energy|Protein' }
)

$results = @()
$i = 0

foreach ($tab in $tabs) {
    $i++
    $doc = Dump (Join-Path $env:TEMP "smoke-$i.xml")
    if (-not $doc) { $results += "    $($tab.Name): could not dump screen"; continue }

    $node = $null
    foreach ($n in $doc.SelectNodes('//node')) {
        $label = "$($n.text) $($n.'content-desc')"
        if ($label -match "\b$($tab.Name)\b") { $node = $n; break }
    }

    if (-not $node) { $results += "    $($tab.Name): tab not found on screen"; continue }

    $c = Center $node
    if (-not $c) { $results += "    $($tab.Name): no bounds"; continue }

    Adb "shell input tap $($c[0]) $($c[1])"
    Start-Sleep -Seconds $Wait

    $after = Dump (Join-Path $env:TEMP "smoke-$i-after.xml")
    $texts = @()
    if ($after) {
        $texts = $after.SelectNodes('//node') |
                 ForEach-Object { if ($_.text) { $_.text } } |
                 Where-Object { $_ -match '\S' }
    }

    $hit = ($texts -match $tab.Expect).Count -gt 0
    $verdict = if ($hit) { 'ok' } else { 'CONTENT CHECK FAILED' }
    $sample = ($texts | Select-Object -First 5) -join ' | '

    $results += ("    {0,-8} {1,-20} {2}" -f $tab.Name, $verdict, $sample)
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
