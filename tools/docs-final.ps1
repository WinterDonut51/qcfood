$ErrorActionPreference='Continue'
$r='C:\Users\Walter\source\repos\QCFood'
$u=New-Object System.Text.UTF8Encoding($false)

Write-Host '[1] SCOPE rewritten' -ForegroundColor Cyan
$scope = @'
# Project scope

Status as at 2026-11-30.

## Done and signed off

| Area | Detail |
| --- | --- |
| Data | Schema v7, 8 tables, Snacks to Dinner migration, 9 seeded Coles products, 6 labels with Bag protected, 24 demo days |
| Entry | Grid header, kJ and protein bars, meal sections, grouped rows with count badge, detached ingredients greyed, day nav and swipe, calendar with blur, edit sheet, toast |
| Entry header | Converted from AbsoluteLayout to a Grid on 2026-11-30 and measured against the LayoutProbe baseline: six of eight elements identical to a tenth of a dip |
| Per-line copy | A plus on any row of a past day copies that entry to today |
| Library | Ingredients and Recipes toggle, label chips, search, add sheet, ingredient form with four metric table, label manager, recipe detail, log whole recipe |
| History | Four charts, 1:1 drag with half slot snap, continuous seven days, calendar, month cache |
| Profile | Daily targets, week start, meal windows, remove demo data, link to the icon gallery |
| Recipes | Create, edit, delete, ingredient picker |
| Icon gallery | Pages/IconGalleryPage.xaml, route icon-gallery, linked from Profile. Every control and icon with a number, size and where-used line, plus press effects and 20 candidate ideas |
| Fixed 2026-11-30 | Library crash on open, mojibake middle dots, deploy method, meal windows card was hidden not missing, magenta selected tab icon |

## Control numbering

Every control and icon carries a three digit number, used in the gallery and in conversation.

| Range | Meaning |
| --- | --- |
| 001-018 | Buttons |
| 101-105 | Segmented and unit toggles |
| 201-202 | Label chips |
| 301-310 | Round icon buttons, chevrons, tiles |
| 401-406 | Fields |
| 501-506 | Metrics, calendar marks, toast, drawables |
| 601-606 | Image assets |
| 701-720 | Candidate ideas, not in the app |

Retired: 009 and 010 are superseded by the 012 pencil chip and an unnumbered red cross.
105 was merged into 104. Reuse a retired number rather than overlapping a live one.

Which pages and controls are validated, with the real figures, is in MANIFEST-CONTROLS.md.

## Next, in order

1. Verify the unified toggles on the phone, then delete the one-off g*.ps1 scripts from tools.
2. Icon styling. AppSettings.IconStyle has five options and pencil1 to pencil5 exist on disk,
   but nothing loads them. Either wire the picker to the assets or remove the picker.
3. Recipes - revisit and extend.

## On hold

| Item | Reason |
| --- | --- |
| AI provider and default model | Not yet discussed, pros and cons not laid out |
| API key screen and test ping | Blocked by the above |
| Assistant and FAB activation | Blocked by the above |
| Barcode to Open Food Facts | Not started |
| Voice logging | Not started |
| ZIP backup and restore | Not started |
| Ingredient picture | A picture attached while adding an ingredient, not thumbnail picking |
| BLE kitchen scale | Not started, hardware dependent |
| Modified from saved recipe banner | Needs recipe provenance first |

## Cleanup

| Item | Note |
| --- | --- |
| tools\g*.ps1 and docs-*.ps1 | One-off scripts from 2026-11-30. Safe to delete once committed |
| scratch\ | Untracked inside the project folder. The SDK compiles every .cs it finds there |
| LogService.CopyMealAsync and CopyDayAsync | Unused. Per-line copy is the shipped feature |
| Services\DataStore.cs | Versioned read cache with no callers |
| FoodItem.Barcode | Column waiting for the scanner |
| FoodItem.IsEatingOutOneOff | Unused |
| Image assets | pencil1-5, pencil_a, pencil_b, tab_assistant and dotnet_bot are referenced nowhere |
| WAL size | Main db 4 KB against a 3.9 MB log. A checkpoint on close would tidy it |
'@
[IO.File]::WriteAllText("$r\docs\SCOPE.md",$scope,$u)

Write-Host '[2] LOCATIONS appended' -ForegroundColor Cyan
$p="$r\docs\LOCATIONS.md"
$t=[IO.File]::ReadAllText($p)
if($t -notmatch 'scrcpy'){
  $add = @'

## Live screen on the PC

| | |
| --- | --- |
| scrcpy | 5.0.1 at %LOCALAPPDATA%\scrcpy\scrcpy.exe |
| Asset | scrcpy-win64-v5.0.1.zip, SHA-256 starts b12a2c4e |
| Launcher | tools\screen.ps1, defaults max-size 1200, window-width 444 |
| Installer | tools\install-scrcpy.ps1, verifies the hash before extracting |

Hardware decoding confirmed in the log as d3d11va. Avoid Alt+O on Android 17; there is an
open glitch report against 5.0.1.

## tools folder

Real tooling: smoke.ps1, place.ps1, measure.ps1, screen.ps1, install-scrcpy.ps1, audit3.ps1.
Everything matching g*.ps1, docs-*.ps1 or gallery*.ps1 is a one-off from 2026-11-30 and safe
to delete once its change is committed.

## Hazard: scratch\

scratch\ sits untracked inside the project folder, and the SDK compiles every .cs it finds
there. This produced 76 CS0111 errors earlier in the project. Check it before any build.
'@
  [IO.File]::WriteAllText($p,$t+$add,$u)
  '    done'
}

Write-Host '[3] SESSION-BRIEF appended' -ForegroundColor Cyan
$p="$r\docs\SESSION-BRIEF.md"
$t=[IO.File]::ReadAllText($p)
if($t -notmatch 'Environment traps'){
  $add = @'

## 12. Environment traps

- PSReadLine 2.1.0 crashes on a large paste: SetCursorPosition buffer size, value was -112.
  For the session, Remove-Module PSReadLine -Force. The real fix is not to paste at all.
- A wildcard is not expanded for a native exe. adb install -r *Signed.apk fails. Resolve the
  full path in PowerShell first.
- adb through cmd /c loses the surrounding quotes. Call the exe directly: & $adb install -r $apk
- Never delete a named XAML element to change how it looks. Set properties on it. Removing
  EditCookedGroup and LogCookedGroup broke the build with CS0103, twice.
- A backup taken at the start of a re-run may already contain the first run's damage. Check
  that it holds the strings you expect before restoring from it.
- The icon gallery references assets in order to display them. Exclude it from any audit, or
  every orphan will appear to be in use.
'@
  [IO.File]::WriteAllText($p,$t+$add,$u)
  '    done'
}

Write-Host '[4] HANDOVER decision row' -ForegroundColor Cyan
$p="$r\docs\HANDOVER.md"
$t=[IO.File]::ReadAllText($p)
if($t -notmatch '38 high'){
  $row='| One control geometry per family: buttons 38 high r12 font 14; toggles 1 dip border r9 | The owner asked for consistency, then chose the outlined toggle look |'
  $t=$t.Replace('| Code blocks always minimised | Detail in SESSION-BRIEF section 10 |',
                '| Code blocks always minimised | Detail in SESSION-BRIEF section 10 |'+"`n"+$row)
  [IO.File]::WriteAllText($p,$t,$u)
  $ok=($t -match '38 high')
  "    added: $ok"
}

Write-Host '[5] JOURNAL closing entry' -ForegroundColor Cyan
$p="$r\docs\JOURNAL.md"
$t=[IO.File]::ReadAllText($p)
if($t -notmatch 'Closing the session'){
  $add = @'

## 2026-11-30 - Closing the session

### State at close, verified by run

Entry header is a Grid, measured against the LayoutProbe baseline and signed off. Meal
windows unhidden. Icon gallery exists, reachable from Profile, showing every control with a
number, size and where-used line.

Control surfaces unified. Buttons 001 to 008 are now full width, 38 high, radius 12, font 14,
with squeeze-and-settle on press. Toggles 101, 102 and 103 share one look: 1 dip QC_CardBorder,
r9, Padding 0,8, font 12. Unit toggle is one set at diameter 34, radius 17, bold 13, replacing
the merged 104 and 105. Evidence: build exit 0 in 73 seconds, install Success.

### The mistake worth remembering

Changing how a control looks by deleting it. EditCookedGroup and LogCookedGroup were named
Borders wrapping the toggles; removing them to drop the grey track broke the build with
CS0103 twice, because the code-behind toggles those names. The fix was to set them
transparent instead. Two further rounds were lost because a backup taken at the start of a
re-run already held the damaged files.

### What the session learned about itself

The reading method, the GitHub contents API returning base64, was available from the start
and was found only after a full session of workarounds. Three faults had been blamed on the
sandbox and were all bookkeeping: uncommitted files, a cached branch URL, and a limitation
that had never been tested against a second channel.

The second lesson is about delivery, not code. Every failed step was a long paste into a
console, either continuation mode or a PSReadLine crash. The fix is structural: one short
line that opens Notepad, and code never goes into PowerShell directly.
'@
  if(-not $t.EndsWith("`n")){ $t+="`n" }
  [IO.File]::WriteAllText($p,$t+$add,$u)
  '    done'
}

Write-Host '[6] committing, 5 seconds' -ForegroundColor Cyan
cmd /c "cd /d $r && git add -A docs && git commit -m ""docs: scope rewrite, numbering, environment traps, closing journal"" && git push && git status -sb"