param(
    [switch]$Capture,
    [string]$Serial = 'RFCX80L46YA'
)

# Builds MasterSheet.html in the repo root: every screen of the app as it really
# renders on the phone, with a toggle that outlines and numbers each button and
# area. The page list and the hotspots live in tools\mastersheet.json.
#
#   powershell -ep bypass -f tools\mastersheet.ps1            rebuild from saved captures
#   powershell -ep bypass -f tools\mastersheet.ps1 -Capture   drive the phone, recapture, rebuild
#
# -Capture only taps and reads the screen. It never saves, adds or deletes data.

$ErrorActionPreference = 'Stop'
$Repo  = Split-Path $PSScriptRoot -Parent
$Shots = Join-Path $PSScriptRoot 'mastersheet-shots'
$Spec  = Get-Content (Join-Path $PSScriptRoot 'mastersheet.json') -Raw | ConvertFrom-Json
$adb = "$env:LOCALAPPDATA\Android\Sdk\platform-tools\adb.exe"; if (-not (Test-Path $adb)) { $adb = 'C:\Program Files (x86)\Android\android-sdk\platform-tools\adb.exe' }

if ($Capture) {
    $ErrorActionPreference = 'Continue'
    $tmp = Join-Path $env:TEMP 'ms-nav.xml'
    function Tap($x, $y) { & $adb -s $Serial shell input tap $x $y | Out-Null; Start-Sleep -Milliseconds 1500 }
    function TapText($label) {
        & $adb -s $Serial shell uiautomator dump /sdcard/ms-nav.xml | Out-Null
        & $adb -s $Serial pull -q /sdcard/ms-nav.xml $tmp 2>$null | Out-Null
        $n = ([xml](Get-Content $tmp -Raw)).SelectNodes('//node') |
             Where-Object { $_.text -eq $label -or $_.'content-desc' -eq $label } | Select-Object -First 1
        if (-not $n) { "    '$label' not on screen"; return }
        $null = $n.bounds -match '\[(\d+),(\d+)\]\[(\d+),(\d+)\]'
        Tap ([int](([int]$Matches[1] + [int]$Matches[3]) / 2)) ([int](([int]$Matches[2] + [int]$Matches[4]) / 2))
    }
    foreach ($s in $Spec.screens) {
        foreach ($step in ($s.steps -split ';')) {
            $k, $v = $step -split ':', 2
            switch ($k) {
                'restart' {
                    & $adb -s $Serial shell input keyevent KEYCODE_WAKEUP | Out-Null
                    & $adb -s $Serial shell am force-stop com.qcfood.tracker | Out-Null
                    & $adb -s $Serial shell am start -n com.qcfood.tracker/crc6432c305f17d1b41a3.MainActivity | Out-Null
                    Start-Sleep -Seconds 4
                }
                'tap'   { $p = $v -split ','; Tap $p[0] $p[1] }
                'text'  { TapText $v }
                'swipe' { $p = $v -split ','; & $adb -s $Serial shell input swipe $p[0] $p[1] $p[2] $p[3] 400 | Out-Null; Start-Sleep -Milliseconds 1200 }
                'wait'  { Start-Sleep -Milliseconds ([int]$v) }
            }
        }
        & powershell -ep bypass -f (Join-Path $PSScriptRoot 'capture.ps1') -Name $s.file -Serial $Serial -Out $Shots 2>$null
    }
    & $adb -s $Serial shell am force-stop com.qcfood.tracker | Out-Null
    $ErrorActionPreference = 'Stop'
}

# ---------- build ----------
Add-Type -AssemblyName System.Drawing
$cards = New-Object System.Text.StringBuilder
$nav   = New-Object System.Text.StringBuilder
$missing = @()
$section = ''
$jpeg = [System.Drawing.Imaging.ImageCodecInfo]::GetImageEncoders() | Where-Object { $_.MimeType -eq 'image/jpeg' }

function Esc([string]$s) { [System.Net.WebUtility]::HtmlEncode($s) }

foreach ($s in $Spec.screens) {
    $png = Join-Path $Shots "$($s.file).png"
    if (-not (Test-Path $png)) { $missing += $s.file; continue }

    # Full resolution, re-encoded as JPEG so one self-contained file stays small.
    $img = [System.Drawing.Image]::FromFile($png)
    $ms  = New-Object System.IO.MemoryStream
    $ep  = New-Object System.Drawing.Imaging.EncoderParameters 1
    $ep.Param[0] = New-Object System.Drawing.Imaging.EncoderParameter ([System.Drawing.Imaging.Encoder]::Quality), ([long]86)
    $img.Save($ms, $jpeg, $ep); $img.Dispose()
    $b64 = [Convert]::ToBase64String($ms.ToArray()); $ms.Dispose()

    if ($s.section -ne $section) {
        $section = $s.section
        [void]$nav.Append("<div class='navsec'>$(Esc $section)</div>")
    }
    [void]$nav.Append("<a href='#$($s.id)'><b>$($s.id)</b> $(Esc ($s.title -replace '^[^-]+- ',''))</a>")

    $spots = @($s.spots)
    if ($s.tabs) { $spots += @($Spec.tabs) }

    $boxes = New-Object System.Text.StringBuilder
    $rows  = New-Object System.Text.StringBuilder
    foreach ($p in $spots) {
        $num = if ("$($p[0])" -like 'T*') { "$($p[0])" } else { "$($s.id).$($p[0])" }
        # Percent of the 1080 x 2340 screen, so outlines scale with the picture.
        $l = [math]::Round($p[2] / 10.8, 3); $t = [math]::Round($p[3] / 23.4, 3)
        $w = [math]::Round(($p[4] - $p[2]) / 10.8, 3); $h = [math]::Round(($p[5] - $p[3]) / 23.4, 3)
        $go = "$($p[8])"
        $goAttr = if ($go) { " data-go='$go'" } else { '' }
        $tip = "$(Esc $p[6]): $(Esc $p[7])"
        [void]$boxes.Append("<div class='hs k-$($p[1])' data-n='$num'$goAttr style='left:$l%;top:$t%;width:$w%;height:$h%' title='$tip'><span>$num</span></div>")
        $goCell = if ($go) { "<a href='#$go'>$go</a>" } else { '' }
        [void]$rows.Append("<tr data-n='$num' class='k-$($p[1])'><td class='num'>$num</td><td><i class='dot'></i>$(Esc $p[1])</td><td><b>$(Esc $p[6])</b><br>$(Esc $p[7])</td><td>$goCell</td></tr>")
    }

    [void]$cards.Append("<section class='card' id='$($s.id)'><h2><span class='sid'>$($s.id)</span> $(Esc $s.title)</h2>")
    [void]$cards.Append("<p class='how'>How to get here: $(Esc $s.how)</p><div class='pair'>")
    [void]$cards.Append("<div class='phone'><img src='data:image/jpeg;base64,$b64' alt='$(Esc $s.title)'>$boxes</div>")
    [void]$cards.Append("<table><thead><tr><th>#</th><th>Kind</th><th>What it is</th><th>Goes to</th></tr></thead><tbody>$rows</tbody></table></div></section>`n")
}

$built = Get-Date -Format 'yyyy-MM-dd HH:mm'
$sha = (& git -C $Repo rev-parse --short HEAD 2>$null)
$template = Get-Content (Join-Path $PSScriptRoot 'mastersheet.template.html') -Raw
$html = $template.Replace('{{NAV}}', $nav.ToString()).Replace('{{CARDS}}', $cards.ToString()).Replace('{{BUILT}}', "$built, commit $sha").Replace('{{COUNT}}', "$($Spec.screens.Count - $missing.Count)")

$out = Join-Path $Repo 'MasterSheet.html'
[IO.File]::WriteAllText($out, $html, (New-Object System.Text.UTF8Encoding($false)))

"MasterSheet.html: $([math]::Round((Get-Item $out).Length / 1MB, 1)) MB, $($Spec.screens.Count - $missing.Count) screens"
if ($missing.Count) { "missing captures (run with -Capture): $($missing -join ', ')" }
