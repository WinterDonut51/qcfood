# Locations

Every path, URL and device location a session needs. Update whenever something moves.

## Repository

| | |
| --- | --- |
| Local | C:\Users\Walter\source\repos\QCFood |
| Remote | https://github.com/WinterDonut51/qcfood (public) |
| Branch | main |
| Project | QCFood.csproj and QCFood.slnx |

Documentation, fetchable directly:

    https://raw.githubusercontent.com/WinterDonut51/qcfood/main/docs/HANDOVER.md
    https://raw.githubusercontent.com/WinterDonut51/qcfood/main/docs/SCOPE.md
    https://raw.githubusercontent.com/WinterDonut51/qcfood/main/docs/SESSION-BRIEF.md
    https://raw.githubusercontent.com/WinterDonut51/qcfood/main/docs/JOURNAL.md
    https://raw.githubusercontent.com/WinterDonut51/qcfood/main/docs/LOCATIONS.md
    https://raw.githubusercontent.com/WinterDonut51/qcfood/main/docs/LAYOUT-BASELINE.md

## Build and deploy

| | |
| --- | --- |
| adb | C:\Program Files (x86)\Android\android-sdk\platform-tools\adb.exe |
| APK output | bin\Debug\net10.0-android, use the Signed apk |
| Package id | com.qcfood.tracker |
| Device | Samsung SM-S921B, 1080x2340 px, density 3, so 360x780 dip |

## On the device

| | |
| --- | --- |
| App data | /data/data/com.qcfood.tracker/files/ |
| Crash log | files/crash.log |
| Layout trace | files/layout.txt |
| Database | files/qcfood.db3 plus the wal and shm files |
| Stale assemblies | files/.__override__ |

Read a file: adb exec-out run-as com.qcfood.tracker cat files/NAME

Screen text: adb shell uiautomator dump /sdcard/d.xml then adb pull /sdcard/d.xml

## Tools in the repo

| File | Purpose |
| --- | --- |
| tools\place.ps1 | Apply bounds, deploy, measure, report the delta |
| tools\smoke.ps1 | Build, install, walk all four tabs, report new exceptions |
| tools\measure.ps1 | Capture and diff geometry, superseded by place.ps1 |
| Controls\LayoutProbe.cs | The geometry tracer, Debug only |
| Services\CrashLog.cs | Unhandled exception recorder |

## Backups and archives

| | |
| --- | --- |
| Backups | %USERPROFILE%\qcfood-backup\TIMESTAMP\ |
| Layout baseline | %USERPROFILE%\qcfood-backup\layout\baseline.txt |
| Chat turns | %USERPROFILE%\qcfood-handover\turns-full.txt, 188 turns, redacted |
| Turn index | %USERPROFILE%\qcfood-handover\turns-index.txt |
| Chat export | C:\Users\Walter\Desktop\App-QCFood\OpenRouter Chat Mon Nov 30 2026 (1).json - contains API keys, never push |

## Source map

| File | Contains |
| --- | --- |
| Pages\EntryPage.xaml and .cs | Header, meal sections, edit sheet, calendar, toast, FAB |
| Pages\LibraryPage.xaml and .cs | Ingredients, recipes, labels, add and edit sheets |
| Pages\HistoryPage.xaml and .cs | Four charts, drag and snap, calendar |
| Pages\ProfilePage.xaml and .cs | Targets, week start, meal windows, icon style |
| Pages\RecipeEditorPage.xaml and .cs | Recipe name, method, ingredient lines |
| Data\QcDatabase.cs | Schema v7, migrations, seed data |
| Services\LogService.cs | Logging, range queries, most common serving, copy |
| Services\AppSettings.cs | Preferences and SecureStorage |
| ViewModels\EntryViewModels.cs | LogRow, MealSection, LibraryTile, FilterChip |

Never read in any session yet: ProfilePage.xaml, HistoryPage.xaml, RecipeEditorPage.xaml, App.xaml, AppShell.xaml, and the three style dictionaries.
## Reading repository files

Direct raw.githubusercontent.com URLs do not work for this repo. The fetch channel strips
every XML attribute, every attribute value and all element text, and damages C# generics.
A .xaml file arrives as bare tag names such as <Border.GestureRecognizers> with nothing
inside. A .cs file arrives with Task<int> reduced to Task and Db.Table<Foo>() to Db.Table ().

Use the GitHub contents API instead. It returns the file as base64, and the base64 alphabet
contains no angle brackets, so nothing can be stripped.

 https://api.github.com/repos/WinterDonut51/qcfood/contents/Pages/EntryPage.xaml

The response is JSON with a "content" field holding the whole file, base64. Decoding is
byte-exact. Directory listings work the same way and come back as JSON arrays, which is how
Resources/Images and Pages were enumerated.

Caveats, all observed:

- A file that has never been committed returns no content from any URL. This is not a
  channel fault. Check git ls-tree before blaming the reader: CrashLog.cs, LayoutProbe.cs
  and tools/place.ps1 were reported unreachable for a whole session and had simply never
  been pushed.
- raw.githubusercontent.com serves a cached copy at a branch name. Pin the commit SHA to see
  the current content: .../a125744/docs/SESSION-BRIEF.md
- jsdelivr and statically mirror the same stripped output. The API is the only working route.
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