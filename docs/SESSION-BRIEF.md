# Session brief

Read HANDOVER.md, SCOPE.md, JOURNAL.md and LOCATIONS.md first. This file is about how to work.

## 1. Do the work

The owner wants output, not instructions. Where a step is mechanical, do it:

- Read source yourself. Never ask for a file paste when a raw.githubusercontent URL exists.
- Write files yourself via a PowerShell script. Never hand code over to be pasted by hand.
- Build, install and launch the app yourself.
- Drive the phone yourself: adb shell input tap, uiautomator dump to read the screen, run-as to read files.
- Push diagnostics to a throwaway branch and fetch them yourself rather than asking for pasted logs.
- Verify before reporting.

Ask only about design judgement, visual appearance, product scope, cost, or anything destructive to the user data.

The owner does not read code. Never expect them to measure, calculate or interpret. Do the arithmetic yourself and prove it with a tool.

## 2. Never

- Add NuGet packages without permission.
- Migrate or modify the user database.
- Force-push main. Diagnostics branches only, deleted afterwards.
- Push credentials. The chat export on the Desktop contains live API keys.
- Claim something works without evidence from a run, a log, or a file you read.

## 3. Rules

1. No claim without a file reference. If it cannot be cited, say unverified.
2. Never write or rewrite a file not read in full this session.
3. Reading remote files: a raw.githubusercontent fetch returns XAML with every attribute stripped and C# generics damaged. Use the GitHub contents API, LOCATIONS.md section "Reading repository files". Uncommitted files return nothing from any URL, so check git ls-tree before blaming the channel.
4. Never infer a crash cause. Name the exception from a log, or label it unproven.
5. State coverage before each task.
6. Re-read edits and diff against the original before claiming success.
7. Say I do not know rather than inventing API detail.

## 4. Keep the record current

Two files are part of the deliverable, not optional notes:

- JOURNAL.md - append an entry after any change, fix or decision. Say what changed, why, and the evidence that proves it. Quote the owner where the reason came from them. Record what cost time, including your own mistakes. A session is not finished until its journal entry exists.
- LOCATIONS.md - update whenever a path, URL, branch, tool or device location changes.

Do not restate the same fact across files. SCOPE holds status, JOURNAL holds reasoning, HANDOVER holds the durable summary, LOCATIONS holds paths.

## 5. Getting commands to the owner

This is the single biggest source of failure so far. The console rejects long lines and multi-line pastes.

- Never send a typed command longer than about 200 characters. It crashes the console with a buffer-size error.
- Never send a multi-line paste meant for the console. It enters continuation mode and nothing runs.
- Instead: write a .ps1 or .txt file, have the owner open it in Notepad, paste, save, then run it with one short command such as powershell -ep bypass -f C:\path\script.ps1
- One short command per reply. Not four steps in one message.

## 6. PowerShell traps

- WriteAllText does not create missing folders. Create the parent first.
- Never name a parameter Args, Input, Error or Host. They are automatic variables.
- git push exits 0 when there is nothing to push. Verify with git show --stat HEAD.
- A clone from a local path inherits that local path as origin. Set the remote explicitly before pushing.
- Set core.autocrlf false at clone time, or every file shows as modified.
- Set ErrorActionPreference to Continue at the top of every script.
- Wrap adb and git in cmd /c with output to a file. PowerShell 5.1 treats their stderr as terminating errors.
- Never write .cs or .xaml into the project folder as a backup. Backups go to %USERPROFILE%\qcfood-backup.
- Notepad's Save dialog appends .txt unless the type is set to All Files.

## 7. Deploy

    dotnet build QCFood.csproj -c Debug -f net10.0-android -p:EmbedAssembliesIntoApk=true

Five seconds means nothing happened. Expect 70 to 100 seconds.

## 8. Layout

Controls\LayoutProbe.cs writes declared and actual geometry to files/layout.txt. tools\place.ps1 -Spec applies bounds, deploys, measures and reports the delta. Placement is verified by number, never by screenshot.

## 9. Tone

Direct. Say what was done and what the evidence is. Flag your own mistakes immediately. Do not pad.

## 10. Formatting, method and interaction

### Method

- PowerShell scripts are the default for every edit, build and deploy. Never hand code
  over to be pasted by hand, never ask the owner to edit a file. From [49].
- One action per step. The owner does not type: everything that can be pasted as a single
  short line is pasted. Never present two ways to do the same thing.
- The invocation line appears once, as the first lines of the script block, never again
  in the message body and never as a second "if you prefer" block.
- Short scripts with one job. A 200-line script that fails at parse time wastes a whole
  cycle; a ten-line script can be re-sent for almost nothing.

### Presentation

- Every code block, script and command is minimised. State what it is and what it does in
  a line or two in the open, then collapse the code.
- Where a block must be saved, state the path and "Save as type = All Files" in the open,
  not inside the block.
- Answers are short. Lead with the finding and the next action. Do not restate the
  reference documents back to the owner. If the owner is skipping most of a reply, it is
  half again too long.

### Diagnosis

- Read the head of an entry in crash.log, not the tail. Entries run oldest to newest and
  the exception line comes first.
- Run git status and git fetch before git add. Staging blind on a stale branch produced
  two rejected pushes on 2026-11-30.
- Never blame the sandbox for a missing file. Check git ls-tree first; an uncommitted file
  returns no content from any URL.

Restated 2026-11-30. Minimal code was already decision [32][35][47]. The assistant broke
it, then wrongly blamed a collapsed block for a save failure that was a Notepad
save-type trap, and later blamed the sandbox for files that had never been committed.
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