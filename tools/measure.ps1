param(
    [switch]$Baseline,
    [switch]$Deploy,
    [string]$Package = 'com.qcfood.tracker'
)

$ErrorActionPreference = 'Continue'
$Repo = Split-Path $PSScriptRoot -Parent
$store = Join-Path $env:USERPROFILE 'qcfood-backup\layout'
New-Item -ItemType Directory -Force $store | Out-Null
$current = Join-Path $store 'current.txt'
$base = Join-Path $store 'baseline.txt'

$adb = "$env:LOCALAPPDATA\Android\Sdk\platform-tools\adb.exe"; if (-not (Test-Path $adb)) { $adb = 'C:\Program Files (x86)\Android\android-sdk\platform-tools\adb.exe' }
if (-not (Test-Path $adb)) { $adb = (Get-Command adb -EA 0).Source }
if (-not $adb) { 'adb not found'; exit 2 }

function Adb { param([string]$A, [string]$Dest)
    if ($Dest) { cmd /c "`"$adb`" $A > `"$Dest`" 2>&1" } else { cmd /c "`"$adb`" $A >nul 2>&1" }
}

if ($Deploy) {
    '[deploy]'
    $out = cmd /c "dotnet build `"$Repo\QCFood.csproj`" -c Debug -f net10.0-android -p:EmbedAssembliesIntoApk=true 2>&1"
    if ($out | Select-String ': error ') { '    build failed'; exit 1 }
    $apk = Get-ChildItem "$Repo\bin\Debug\net10.0-android" -Filter '*-Signed.apk' -Recurse |
           Sort-Object LastWriteTime -Descending | Select-Object -First 1
    Adb "install -r `"$($apk.FullName)`"" "$env:TEMP\m-inst.txt"
    if ((Get-Content "$env:TEMP\m-inst.txt" -Raw) -notmatch 'Success') { '    install failed'; exit 1 }
    '    installed'
}

Adb "shell am force-stop $Package"
Adb "shell monkey -p $Package -c android.intent.category.LAUNCHER 1"
Start-Sleep -Seconds 6

if (Test-Path $current) { Remove-Item $current -Force }
Adb "exec-out run-as $Package cat files/layout.txt" $current

if (-not (Test-Path $current) -or (Get-Item $current).Length -eq 0) {
    'no layout.txt - is this a Debug build, and did Entry appear?'
    exit 1
}

Copy-Item $current (Join-Path $store ("snapshot-" + (Get-Date -Format 'HHmmss') + ".txt")) -Force
$text = Get-Content $current -Raw
($text -split "`n" | Select-Object -First 40) | ForEach-Object { $_.TrimEnd() }

if ($Baseline) {
    Copy-Item $current $base -Force
    ''
    'BASELINE SAVED'
    exit 0
}

if (-not (Test-Path $base)) {
    ''
    'no baseline yet - run with -Baseline first'
    exit 0
}

function Rows($path) {
    $h = @{}
    foreach ($line in (Get-Content $path)) {
        if ($line -notmatch '^(\S+)\s+(\S+)\s+(\S+)\s+(\S+)?') { continue }
        if ($line -match 'hidden') { continue }
        if ($line.TrimStart().StartsWith('#')) { continue }
        $h[$Matches[1]] = $Matches[3]
    }
    $h
}

$b = Rows $base
$c = Rows $current

''
'--- diff vs baseline (actual x,y,w,h) ---'
$worst = 0
foreach ($k in ($b.Keys | Sort-Object)) {
    if (-not $c.ContainsKey($k)) { "  $k  MISSING NOW"; continue }
    if ($b[$k] -eq '-' -or $c[$k] -eq '-') { continue }

    $bv = $b[$k] -split ',' | ForEach-Object { [double]$_ }
    $cv = $c[$k] -split ',' | ForEach-Object { [double]$_ }
    if ($bv.Count -ne 4 -or $cv.Count -ne 4) { continue }

    $delta = 0..3 | ForEach-Object { [math]::Abs($bv[$_] - $cv[$_]) }
    $max = ($delta | Measure-Object -Maximum).Maximum
    if ($max -gt $worst) { $worst = $max }

    if ($max -ge 0.5) {
        "  {0,-24} was {1,-20} now {2,-20} max delta {3:0.##}" -f $k, $b[$k], $c[$k], $max
    }
}
$worstText = '{0:0.##}' -f $worst
"  worst delta: $worstText dip"
''
if ($worst -lt 0.5) { 'PASS - placement identical within 0.5 dip' } else { 'FAIL - placement differs' }