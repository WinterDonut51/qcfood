$ErrorActionPreference='Continue'
$r='C:\Users\Walter\source\repos\QCFood'
$enc=New-Object System.Text.UTF8Encoding($false)

Write-Host '[Rev111-1] measuring files' -ForegroundColor Cyan
$lx=[IO.File]::ReadAllText("$r\Pages\LibraryPage.xaml")
$gx=[IO.File]::ReadAllText("$r\Pages\IconGalleryPage.xaml")
$sc=[IO.File]::ReadAllText("$r\Controls\SlidingSegments.cs")
$ex=[IO.File]::ReadAllText("$r\Pages\EntryPage.xaml")
$bad=0
foreach($ch in $gx.ToCharArray()){ if([int][char]$ch -gt 127){ $bad++ } }
Write-Host "  FoodsToggle      : $($lx -match 'FoodsToggle')"
Write-Host "  LogCookedToggle  : $($lx -match 'LogCookedToggle')"
Write-Host "  EditMealToggle   : $($ex -match 'EditMealToggle')"
Write-Host "  AddLabelTapped   : $($lx -match 'OnAddLabelTapped')"
Write-Host "  Panel 640        : $($lx -match 'MaximumHeightRequest=.640.')"
Write-Host "  Unit 34 r17      : $($lx -match 'UnitGSeg.[^>]*34')"
Write-Host "  Track EAEFF5     : $($sc -match 'EAEFF5')"
Write-Host "  Gallery nonascii : $bad"
Write-Host "  715 in gallery   : $($gx -match '715')"

Write-Host '[Rev111-2] SCOPE' -ForegroundColor Cyan
$p="$r\docs\SCOPE.md"
$t=[IO.File]::ReadAllText($p)
if($t -notmatch 'RevNNN'){
    $add=@'

## Working practice, 2026-11-30

Scripts are named RevNNN and count upward, never reused. Backups go to
%USERPROFILE%\qcfood-backup\RevNNN\.

The repository is the single source of truth. Record the sha before editing. Commit, push,
then confirm with git show HEAD:<path>. An exit code of 0 is not evidence.

The contents API can serve a cached copy even with a ref pinned to a sha, and it gave a stale
read of LibraryPage.xaml after a successful push. Use git show HEAD:<path> for certainty.

PowerShell Get-Content and Set-Content default to Windows-1252. Thirty-five lines of the
gallery were double-encoded this way: the multiply sign and the left chevron. Write ASCII only
and use XML entities 215 216 183 8249 8250. Always pass a UTF8Encoding object to WriteAllText.

## Current controls

| Number | Control | State |
| --- | --- | --- |
| 001-008 | Buttons | 38 high, r12, font 14, squeeze on press |
| 101-103 | Segmented sliders | SlidingSegments.cs, white thumb, EAEFF5 track |
| 104 | Unit toggle | 34 diameter, r17, bold. Numbered 715 |
| 201-202 | Chips | 26 and 30 high, text capped at 8 characters |
| 012 019 020 | Label manager | pencil, cross, plus. All 34 diameter |
| 601-606 | Icons | The only six assets the app loads |
'@
    [IO.File]::WriteAllText($p,$t+$add,$enc)
    Write-Host '  appended'
}

Write-Host '[Rev111-3] JOURNAL' -ForegroundColor Cyan
$p="$r\docs\JOURNAL.md"
$t=[IO.File]::ReadAllText($p)
if($t -notmatch 'root cause'){
    $add=@'

## 2026-11-30 - Mojibake, the root cause

Thirty-five lines of IconGalleryPage.xaml carried damaged text. A codepoint dump showed 00C3
2014 where the multiply sign belonged, and 00E2 20AC 00B9 where the left chevron belonged.
That is a UTF-8 to Windows-1252 to UTF-8 round trip.

Cause: PowerShell Get-Content and Set-Content default to Windows-1252, and scripts embedded
literal symbols while writing through that default. Repair was byte substitution to XML
entities, verified by rescan: 84 non-ascii characters to 0.

Three earlier attempts failed because the search patterns were built from memory of what the
writing script had emitted, not from the file. The fix came from dumping the actual codepoints.
EntryPage.xaml was never damaged; its 2039 and 203A were correct throughout.

Also recorded: Rev111 was described as already saved when it had never been written. State what
exists after checking, not after assuming.
'@
    if(-not $t.EndsWith("`n")){ $t+="`n" }
    [IO.File]::WriteAllText($p,$t+$add+"`n",$enc)
    Write-Host '  appended'
}

Write-Host '[Rev111-4] push' -ForegroundColor Cyan
cmd /c "cd /d $r && git add -A docs && git commit -m ""Rev111: docs for Rev practice, control state, mojibake cause"" && git push"

Write-Host '[Rev111-5] confirm from HEAD' -ForegroundColor Cyan
cmd /c "cd /d $r && git show HEAD:docs/SCOPE.md | findstr /C:""RevNNN"""
cmd /c "cd /d $r && git show HEAD:docs/JOURNAL.md | findstr /C:""root cause"""
cmd /c "cd /d $r && git rev-parse --short HEAD"
cmd /c "cd /d $r && git status -sb"