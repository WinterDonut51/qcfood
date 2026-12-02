# Checks the automatic food icon on a running device: Library rows show icons, a new
# ingredient picks an icon from its name, the picker opens with the guess, a manual pick
# sticks, Back closes the picker. Writes screenshots to $env:TEMP\icontest.
# Usage: powershell -ep bypass -f tools\icon-test.ps1 -Serial emulator-5554
param([string]$Serial = 'emulator-5554', [string]$Package = 'com.qcfood.tracker')

$adb = "$env:LOCALAPPDATA\Android\Sdk\platform-tools\adb.exe"; if (-not (Test-Path $adb)) { $adb = 'C:\Program Files (x86)\Android\android-sdk\platform-tools\adb.exe' }
$out = Join-Path $env:TEMP 'icontest'
New-Item -ItemType Directory -Force $out | Out-Null
$pass = 0; $fail = 0

function A([string]$c) { cmd /s /c "`"$adb`" -s $Serial $c >nul 2>&1" }
function Shot([string]$name) { cmd /s /c "`"$adb`" -s $Serial exec-out screencap -p > `"$out\$name.png`"" }
function Dump {
    A 'shell uiautomator dump /sdcard/i.xml'
    A "pull /sdcard/i.xml `"$out\i.xml`""
    try { [xml](Get-Content "$out\i.xml" -Raw) } catch { $null }
}
function Find($doc, [string]$pattern) {
    foreach ($n in $doc.SelectNodes('//node')) {
        if ("$($n.text)|$($n.'content-desc')|$($n.'resource-id')" -match $pattern) { return $n }
    }
    $null
}
function Tap($node) {
    if ($node.bounds -match '\[(\d+),(\d+)\]\[(\d+),(\d+)\]') {
        A "shell input tap $([int](([int]$Matches[1]+[int]$Matches[3])/2)) $([int](([int]$Matches[2]+[int]$Matches[4])/2))"
        Start-Sleep -Milliseconds 1200; return $true
    }
    $false
}
function Check([bool]$ok, [string]$what) {
    if ($ok) { $script:pass++; "PASS $what" } else { $script:fail++; "FAIL $what" }
}
function TapText([string]$pattern) { $d = Dump; $n = Find $d $pattern; if ($n) { Tap $n | Out-Null; $true } else { $false } }

A "shell am force-stop $Package"
A "shell am start -n $Package/crc6432c305f17d1b41a3.MainActivity"
Start-Sleep 4

Check (TapText '^Library\|') 'Library tab opens'
Start-Sleep 1
Shot '1-library'

# New ingredient: the + button next to the pencil, found by its text.
Check (TapText '^\+\|') 'New ingredient opens'
$d = Dump
Check ($null -ne (Find $d 'No icon yet')) 'empty name shows "No icon yet"'

$name = Find $d 'Sourdough Vienna'   # the Name field placeholder
Check ($null -ne $name) 'name field found'
if ($name) { Tap $name | Out-Null; A 'shell input text "Hass%sAvocado"'; Start-Sleep 1; A 'shell input keyevent 111' }
Start-Sleep 1
$d = Dump
Check ($null -ne (Find $d 'Avocado\s+\(710\)')) 'typing "Hass Avocado" picks icon 710 Avocado'
Check ($null -ne (Find $d 'Picked from the name')) 'hint says it was picked from the name'
Shot '2-guess'

# Open the picker and choose something else.
Check (TapText 'Change') 'picker opens from the icon row'
Start-Sleep 1
$d = Dump
Check ($null -ne (Find $d 'Best guess from the name: Avocado')) 'picker shows the best guess'
Check ($null -ne (Find $d 'Automatic: best guess')) 'picker offers Automatic'
Shot '3-picker'
# Tap the picker's own search box first, or the text lands in the Name field.
Check (TapText 'Search icons') 'picker search box found'
A 'shell input text "mango"'
Start-Sleep 1.5
A 'shell input keyevent 111'
Start-Sleep 1
$d = Dump
# Case-sensitive: the search box itself reads 'mango' in lower case.
$mango = $d.SelectNodes('//node') | Where-Object { $_.text -ceq 'Mango' } | Select-Object -First 1
Check ($null -ne $mango) 'searching "mango" finds the Mango icon'
if ($mango) { Tap $mango | Out-Null }
Start-Sleep 1
$d = Dump
Check ($null -ne (Find $d 'Mango\s+\(708\)')) 'manual pick shows Mango (708)'
Check ($null -ne (Find $d '^Hass Avocado\|')) 'the Name field still reads "Hass Avocado"'
Check ($null -ne (Find $d 'Your choice')) 'hint says it is your choice'
Shot '4-picked'

# Back closes the picker without closing the form.
Check (TapText 'Change') 'picker reopens'
A 'shell input keyevent 4'
Start-Sleep 1
$d = Dump
Check (($null -eq (Find $d 'Choose an icon')) -and ($null -ne (Find $d 'Mango\s+\(708\)'))) 'Back closes only the picker'

# Leave without saving, so the emulator library is unchanged.
A 'shell input keyevent 4'
Start-Sleep 1

"RESULT $pass pass, $fail fail"
