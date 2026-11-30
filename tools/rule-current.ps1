$ErrorActionPreference='Continue'
$r='C:\Users\Walter\source\repos\QCFood'
$enc=New-Object System.Text.UTF8Encoding($false)

Write-Host '[1] SESSION-BRIEF section 13' -ForegroundColor Cyan
$p="$r\docs\SESSION-BRIEF.md"
$t=[IO.File]::ReadAllText($p)
if($t -notmatch 'Single source of truth'){
  $t += @'

## 13. Single source of truth

The repository is the only copy that counts. A local file, a browser cache and an assumption
are all stale by default.

- Before editing any file, fetch it through the contents API and record its sha. Read what
  you actually got, not what you remember writing.
- After editing, commit, push, then fetch again and confirm the sha has changed. A push that
  exits 0 is not evidence; the changed sha is.
- Report the short sha with any claim about a file, so the owner can match it.
- Never edit a file from memory, and never assume a script you wrote earlier was applied.
  Several gallery rewrites in this project failed at the console and left the file untouched,
  and were reported as done.

Owner's words: "always check that you have the latest file, once you modify it replace it in
github - never not do this that way its always current."
'@
  [IO.File]::WriteAllText($p,$t,$enc)
  '    added'
}

Write-Host '[2] JOURNAL entry' -ForegroundColor Cyan
$p="$r\docs\JOURNAL.md"
$t=[IO.File]::ReadAllText($p)
if($t -notmatch 'Source of truth'){
  if(-not $t.EndsWith("`n")){ $t+="`n" }
  $t += @'

## 2026-11-30 - The repository is the only current copy

### What went wrong

The icon gallery was rewritten around nine times. The owner's screenshots showed the original
version still on the phone, with mojibake in every caption. Cause: the rewrite scripts were
pasted into the console, failed at parse time or in continuation mode, and never wrote the
file. Each time the file was reported as updated without re-reading it.

The pattern is the same one that earlier produced "these files are unreadable" for three files
that had simply never been committed. In both cases the mistake was treating an assumption as
a fact about the repository.

### The rule

The repository is the single source of truth. Fetch and record the sha before editing, commit
and push after, fetch again to confirm the sha changed, and quote the short sha whenever
reporting. An exit code of 0 is not evidence.

### Cost

Roughly half a session, and a gallery that had to be rebuilt from scratch rather than patched.
'@
  [IO.File]::WriteAllText($p,$t,$enc)
  '    added'
}

Write-Host '[3] committing, 5 seconds' -ForegroundColor Cyan
cmd /c "cd /d $r && git add docs && git commit -m ""docs: repository is the single source of truth"" && git push && git status -sb"