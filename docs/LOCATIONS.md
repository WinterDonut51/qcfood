# Locations

Every path, URL and device location a session needs. Update this whenever something moves.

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
| Stale assemblies | files/.__override__ - delete after a change of deploy method |

Read a file: adb exec-out run-as com.qcfood.tracker cat files/<name>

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
| Backups | %USERPROFILE%\qcfood-backup\<timestamp>\ |
| Layout snapshots | %USERPROFILE%\qcfood-backup\layout\baseline.txt |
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
