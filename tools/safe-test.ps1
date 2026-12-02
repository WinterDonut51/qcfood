# Runs a test on sample data without touching the owner's diary (PLAN.txt 5.5).
#   1 back up the app's data folders to the PC as one tar, SHA-256 of every file
#   2 pm clear, so the app starts fresh with its sample data
#   3 run the test
#   4 put the tar back with run-as
#   5 compare SHA-256 of every file on the device with the backup - must match
# The app is never started between steps 4 and 5, so nothing can change the files.
#
# Usage (one line each):
#   powershell -ep bypass -f tools\safe-test.ps1 -Serial RFCX80L46YA -Test tools\smoke.ps1 -TestArgs -NoBuild
#   powershell -ep bypass -f tools\safe-test.ps1 -Serial RFCX80L46YA -BackupOnly
#   powershell -ep bypass -f tools\safe-test.ps1 -Serial RFCX80L46YA -RestoreFrom <backup folder>
# Exit codes: 0 all good, 1 test failed (diary restored), 2 stopped before clearing
# (diary untouched), 3 RESTORE FAILED - run the -RestoreFrom line it prints.
param(
    [string]$Serial = 'emulator-5554',
    [string]$Test = '',
    [string[]]$TestArgs = @(),
    [string]$Package = 'com.qcfood.tracker',
    [string]$Rev = 'safe-test',
    [switch]$BackupOnly,
    [string]$RestoreFrom = ''
)

$ErrorActionPreference = 'Continue'

$adb = "$env:LOCALAPPDATA\Android\Sdk\platform-tools\adb.exe"
if (-not (Test-Path $adb)) { $adb = 'C:\Program Files (x86)\Android\android-sdk\platform-tools\adb.exe' }
if (-not (Test-Path $adb)) { $adb = (Get-Command adb -EA 0).Source }
if (-not $adb) { 'adb not found'; exit 2 }
$sqlite = "$env:LOCALAPPDATA\Android\Sdk\platform-tools\sqlite3.exe"
$wintar = "$env:SystemRoot\System32\tar.exe"
$DevTar = '/data/local/tmp/qc-safe.tar'
$Folders = @('files', 'shared_prefs', 'databases', 'no_backup')

# Text output from the device. Called directly (not through cmd) so | and quotes reach
# the device shell unchanged.
function Dev([string]$cmd) { & $adb -s $Serial shell $cmd 2>$null }
function AppSh([string]$cmd) { Dev "run-as $Package sh -c '$cmd'" }
function Stop-App { Dev "am force-stop $Package" | Out-Null; Start-Sleep -Milliseconds 800 }
function Present { @(AppSh 'ls -1' | ForEach-Object { "$_".Trim() } | Where-Object { $Folders -contains $_ }) }

# path -> sha256 of every file under the data folders, read on the device.
function Device-Hashes {
    $h = @{}
    $p = Present
    if (-not $p.Count) { return $h }
    foreach ($line in (AppSh "find $($p -join ' ') -type f -exec sha256sum {} +")) {
        if ("$line" -match '^([0-9a-f]{64})\s+(.+)$') { $h[$Matches[2].Trim()] = $Matches[1] }
    }
    $h
}

# path -> sha256 of every file inside a tar on the PC.
function Tar-Hashes([string]$tarPath) {
    $h = @{}
    $dir = Join-Path $env:TEMP ("qc-safe-x-" + [guid]::NewGuid().ToString('N').Substring(0, 8))
    New-Item -ItemType Directory -Force $dir | Out-Null
    & $wintar -xf $tarPath -C $dir 2>$null
    Get-ChildItem $dir -Recurse -File -Force | ForEach-Object {
        $rel = $_.FullName.Substring($dir.Length + 1).Replace('\', '/')
        $h[$rel] = (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash.ToLower()
    }
    Remove-Item $dir -Recurse -Force -EA 0
    $h
}

function Diff-Hashes($a, $b) {
    $bad = @()
    foreach ($k in $a.Keys) { if ($b[$k] -ne $a[$k]) { $bad += $k } }
    foreach ($k in $b.Keys) { if (-not $a.ContainsKey($k)) { $bad += $k } }
    $bad
}

# Diary figures from a COPY of the backed-up database; the backup itself is never opened.
function Diary-Summary([string]$tarPath) {
    if (-not (Test-Path $sqlite)) { return 'sqlite3 not found, figures skipped' }
    $dir = Join-Path $env:TEMP ("qc-safe-q-" + [guid]::NewGuid().ToString('N').Substring(0, 8))
    New-Item -ItemType Directory -Force $dir | Out-Null
    & $wintar -xf $tarPath -C $dir 2>$null
    $db = Join-Path $dir 'files\qcfood.db3'
    if (-not (Test-Path $db)) { Remove-Item $dir -Recurse -Force -EA 0; return 'no qcfood.db3 in the backup' }
    $q = 'SELECT COUNT(*), SUM(IsDemo=0), CAST(ROUND(COALESCE(SUM(CalculatedKj),0)) AS INT) FROM FoodLogEntry; SELECT COUNT(*) FROM FoodItem; SELECT COUNT(*) FROM Recipe;'
    $r = @(& $sqlite $db $q 2>$null)
    Remove-Item $dir -Recurse -Force -EA 0
    if ($r.Count -lt 3) { return 'could not read the database copy' }
    $e = "$($r[0])".Split('|')
    "entries $($e[0]) ($($e[1]) real), $($e[2]) kJ total, foods $($r[1]), recipes $($r[2])"
}

# Push the tar and prove the app itself can read it. Returns the entry count, 0 on failure.
function Push-Check([string]$tarPath) {
    cmd /s /c "`"$adb`" -s $Serial push `"$tarPath`" $DevTar >nul 2>&1"
    Dev "chmod 644 $DevTar" | Out-Null
    $pcSha = (Get-FileHash -LiteralPath $tarPath -Algorithm SHA256).Hash.ToLower()
    $devSha = "$(Dev "sha256sum $DevTar")".Split(' ')[0]
    if ($devSha -ne $pcSha) { return 0 }
    @(AppSh "tar -tf $DevTar").Count
}

function Restore([string]$tarPath, $expect) {
    # Messages go to the host; the only thing returned is $true or $false.
    Stop-App
    $n = Push-Check $tarPath
    if ($n -lt 1) { Write-Host "    copy on the device is damaged or unreadable; nothing removed"; Dev "rm -f $DevTar" | Out-Null; return $false }
    Write-Host "    copy checked on the device ($n entries); replacing the app's data"
    AppSh "rm -rf $($Folders -join ' '); tar -xf $DevTar" | Out-Null
    Dev "rm -f $DevTar" | Out-Null
    $now = Device-Hashes
    $bad = @(Diff-Hashes $expect $now)
    if ($bad.Count) { Write-Host "    MISMATCH on $($bad.Count) file(s): $($bad -join ', ')"; return $false }
    Write-Host "    all $($expect.Count) files identical to the backup (SHA-256)"
    $true
}

# ---------------------------------------------------------------- restore only
if ($RestoreFrom) {
    $tar = Join-Path $RestoreFrom 'appdata.tar'
    if (-not (Test-Path $tar)) { "no appdata.tar in $RestoreFrom"; exit 3 }
    "[restore] from $tar"
    $ok = (Restore $tar (Tar-Hashes $tar)) -eq $true
    if ($ok) { 'RESTORE PASS'; exit 0 } else { 'RESTORE FAIL'; exit 3 }
}

# ---------------------------------------------------------------- 1 backup
if (-not $BackupOnly -and -not $Test) { 'give -Test <script>, -BackupOnly or -RestoreFrom <folder>'; exit 2 }
if ($Test -and -not (Test-Path $Test)) { "test not found: $Test"; exit 2 }
if (-not (Test-Path $wintar)) { 'Windows tar.exe not found'; exit 2 }
if ("$(Dev "run-as $Package id")" -notmatch 'uid=') { "run-as failed on $Serial (app missing or not a debug build); nothing touched"; exit 2 }

$stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
$dest = Join-Path $env:USERPROFILE "qcfood-backup\$Rev\$Serial-$stamp"
New-Item -ItemType Directory -Force $dest | Out-Null
$tar = Join-Path $dest 'appdata.tar'

"[1] backup of $Package on $Serial"
Stop-App
$present = Present
$before = Device-Hashes
cmd /s /c "`"$adb`" -s $Serial exec-out run-as $Package tar -cf - $($present -join ' ') > `"$tar`""
$bad = @(Diff-Hashes $before (Tar-Hashes $tar))
if (-not $before.Count -or $bad.Count) {
    "    backup does not match the device ($($bad.Count) differ, $($before.Count) on device); stopping, nothing cleared"
    exit 2
}
$before.GetEnumerator() | Sort-Object Name | ForEach-Object { '{0}  {1}' -f $_.Value, $_.Name } |
    Set-Content -Encoding ASCII (Join-Path $dest 'sha256.txt')
"    $($before.Count) files, $([math]::Round((Get-Item $tar).Length / 1KB)) KB, every SHA-256 matches the device"
"    saved to $dest"
$summary = Diary-Summary $tar
"    diary: $summary"

# Dry run of the restore path before anything is cleared.
$n = Push-Check $tar
Dev "rm -f $DevTar" | Out-Null
if ($n -lt 1) { '    the app cannot read a pushed copy, so a restore would fail; stopping, nothing cleared'; exit 2 }
"    restore path checked: the app can read the copy ($n entries)"
"    to put it back by hand: powershell -ep bypass -f tools\safe-test.ps1 -Serial $Serial -RestoreFrom `"$dest`""

if ($BackupOnly) { 'BACKUP PASS (nothing cleared)'; exit 0 }

# ---------------------------------------------------------------- 2 clear, 3 test, 4 restore
$testOk = $false
$restored = $false
try {
    '[2] clearing app data'
    "    $(Dev "pm clear $Package")"
    "[3] running $Test $($TestArgs -join ' ')"
    $out = @(& powershell -NoProfile -ExecutionPolicy Bypass -File $Test -Serial $Serial @TestArgs 2>&1)
    $code = $LASTEXITCODE
    $out | ForEach-Object { "    | $_" }
    $fails = @($out | Where-Object { "$_" -match '^\s*FAIL|CONTENT CHECK FAILED|\d+ pass, [1-9]\d* fail' })
    $testOk = ($code -eq 0) -and ($fails.Count -eq 0)
    '    test ' + $(if ($testOk) { 'passed' } else { "FAILED (exit $code, $($fails.Count) fail line(s))" })
}
finally {
    '[4] putting the diary back'
    $restored = (Restore $tar $before) -eq $true
}

''
if (-not $restored) {
    "RESTORE FAILED. The backup is safe at $dest"
    "Run: powershell -ep bypass -f tools\safe-test.ps1 -Serial $Serial -RestoreFrom `"$dest`""
    exit 3
}
"diary restored and identical: $summary"
if ($testOk) { 'SAFE-TEST PASS'; exit 0 } else { 'SAFE-TEST: TEST FAILED, diary restored'; exit 1 }
