# Journal - why, and what worked

Purpose: the reasoning behind changes. Git records what changed; this records why, and what has been proven to work. Newest entries at the bottom. Append only. Every entry needs evidence: a log line, a measured number, or a file read.

Rules for adding an entry:

- One entry per session, or per significant change.
- Say what changed, why, and how it was proven.
- Quote the owner where the reason came from them.
- Record what cost time, including the assistant mistakes.

---

## 2026-11-30 - session one

### Library crashed on open - fixed

Why: OnLogCancelClicked took TappedEventArgs while XAML bound it to Button.Clicked, which passes EventArgs. A more-derived parameter cannot bind, so InitializeComponent threw and the page died in its constructor, before OnAppearing. That is why the try/catch never saw it.

Evidence: crash.log recorded XamlParseException, Position 381:37, No method OnLogCancelClicked with correct signature, at LibraryPage..ctor().

Success: a scripted tap and screen read returned LIBRARY OPENED, with 8 exceptions before the tap and 8 after, and it stayed clean on an unplugged run.

### The real blocker was deployment, not code

Why: dotnet build in Debug leaves assemblies out of the APK and fast-deploys them separately. adb install -r therefore shipped a 12.2 MB APK containing no new code, so a correct fix appeared to do nothing. A five second build was the warning sign.

Fix: -p:EmbedAssembliesIntoApk=true. The APK grows to about 82 MB and the build takes 70 to 100 seconds.

### Mojibake in the UI - A-circumflex where a middle dot belonged

Why: a file was written through a UTF-8 to Latin-1 round trip, re-encoding the middle dot two-byte sequence.

Evidence: uiautomator dump of the Library screen returned Jalna A-circumflex-middle-dot 85 g.

Fix: replaced the damaged sequence in EntryPage.xaml.cs and LibraryPage.xaml.cs. Confirmed by the owner on screen.

### Added a crash recorder

Why: while the phone is tethered the debugger absorbs exceptions, so the crash only happened unplugged, and asking for logs repeatedly failed.

Services/CrashLog.cs hooks AppDomain, TaskScheduler and AndroidEnvironment, appends to files/crash.log, and EntryPage shows the last entry after relaunch. This is what finally named the exception.

### Added a layout probe and a placement tool

Why: a 2 dip change needed a screenshot, an upload and a guess. About 30 earlier attempts produced results that were close but not exact.

Controls/LayoutProbe.cs walks the visual tree, including the CollectionView header and footer, and writes declared against actual bounds to files/layout.txt. tools/place.ps1 applies a position, deploys, measures and reports the delta.

Success: all eight visible header elements report declared equal to actual, to a tenth of a dip. The layout engine is exact, so a declared number is a promise. Baseline is in LAYOUT-BASELINE.md.

Limit: realised item templates cannot be reached by walking the tree, so meal rows are not traced. Elements without an x:Name appear by generated id such as Label15.

### Scope corrections from the owner

Per-line copy on past days replaced copy-meal and copy-day, so those two services are now dead code. Ingredient picture replaced thumbnail picking. Barcode, voice, ZIP backup, BLE scale, the AI provider and the API key screen are on hold by choice, not forgotten.

### What cost the most time

1. WriteAllText does not create folders, and git push exits 0 when nothing was committed, so two documentation pushes silently did nothing while reporting success.
2. A parameter named Args - a reserved automatic variable - made the adb helper print its own help page instead of running.
3. Backups written inside the project folder, which the SDK compiled, producing 76 CS0111 errors.
4. Trusting a five second build as a real build.

All four are now written as traps in SESSION-BRIEF.md.

## 2026-11-30 - session two: Entry header moved from AbsoluteLayout to Grid

### What changed

`Pages/EntryPage.xaml`: `<CollectionView.Header>` is now a `Grid HeightRequest="82"` with `RowDefinitions="36,46"` and `ColumnDefinitions="194,*"`, replacing an eight-child `AbsoluteLayout`. The day-navigation strip is a nested Grid `34,2,112,2,34` padded `8,0,0,0`. The two metric lines and bars sit in a VerticalStackLayout in column 1.

The header labels gained names for the first time: `DayTitleLabel`, `EnergyLineLabel`, `ProteinLineLabel`, `DateLineLabel`, `PrevDayTap`, `NextDayTap`. They previously had none, so every friendly name in the old baseline was hand-assigned rather than read from the probe.

The names differ from the bound properties on purpose. `DayTitle`, `DateLine`, `EnergyLine` and `ProteinLine` are public properties on EntryPage; naming a label `x:Name="DayTitle"` generates a field of the same name and fails with CS0102.

### Why

SCOPE.md put layout first: "Settle AbsoluteLayout against a designer-editable header, then change positions by number." HANDOVER.md open question 4 recorded the conflict - AbsoluteLayout for exact placement [167] against a designer-friendly layout [150]. LAYOUT-BASELINE.md resolves it: every element reported declared equal to actual, so the engine is exact either way. A Grid with explicit definitions is equally exact and is editable in the Visual Studio designer, so both turn decisions are satisfied instead of one beating the other.

### Evidence

LayoutProbe, 2026-11-30 19:58:41, against the 18:51 baseline. All values dip.

| Element | Baseline | Now | Note |
| --- | --- | --- | --- |
| DayTitle | 16,6,170,30 | 16,6,170,30 | identical |
| PrevDay | 8,39,34,34 | 8,39,34,34 | identical |
| DateLine | 44,46,112,20 | 44,46,112,20 | identical |
| NextDay | 158,39,34,34 hidden | hidden 0,0,-1,-1 | still hidden |
| EnergyLine | 150,0,194,18 | 194,0,150,18 | right edge 344 unmoved |
| EnergyBar | 194,22,149,6 | 194,22,149,6 | identical |
| ProteinLine | 150,31,194,18 | 194,31,150,18 | right edge 344 unmoved |
| ProteinBar | 194,53,149,6 | 194,53,149,6 | identical |

Six of eight identical to a tenth of a dip. The two that moved were meant to: each label narrowed from 194 to 150 wide with its left edge pushed from 150 to 194, right edge unchanged, so right-aligned text does not shift on screen.

Build exit 0, APK `com.qcfood.tracker-Signed.apk` 82.4 MB, install Success. `AbsoluteLayout` occurrences in EntryPage.xaml: 10 to 0.

Owner confirmed the screen in their own words: "yes the app looks good."

### The latent overlap is gone

DayTitle spanned x 16 to 186 and EnergyLine spanned x 150 to 344, overlapping 150 to 186 and y 6 to 18. Invisible while the day name was short, visible the moment a long day name met a long kJ figure. The metric boxes now begin at 194, leaving 8 dip of clearance, so the collision is structurally impossible rather than merely not happening today.

### What cost time

1. A `-gest` typo where `-gt` belonged. PowerShell failed at parse time and nothing ran, but it still cost a round trip. A 200-line script turns one wrong character into a lost cycle; shorter scripts with less in them would have survived.
2. `crash.log` was read with `Select -Last 6`, which returned six stack frames and no exception name. The exception is at the head of an entry, not the tail.
3. The assistant predicted the build would fail because ProfilePage.xaml lacked `IconOpt1..5`. It built cleanly, so the pasted file was stale. The claim was stated as fact and was wrong; it should have been labelled unverified.
4. Fetching the repository from the session sandbox is impossible - no egress to github.com, no dotnet, no adb, and no route to the test phone. Every change has to round-trip through the owner. That is a property of the environment, not of the code, and it is why the scripts carry so much validation.

## 2026-11-30 - session two continued: repo unblocked, chat rules written

The push rejection was a stale remote-tracking ref, not divergence. After git fetch,
status reported ahead 1, behind 0, and a plain push fast-forwarded.

Three files the assistant called unreachable - Services/CrashLog.cs,
Controls/LayoutProbe.cs, tools/place.ps1 - had never been committed, so they do not exist
on the remote. That, not the sandbox, is why they returned no content. The sandbox has no
egress, no dotnet and no adb, but it was not the cause here.

Pages/LibraryPage.xaml.cs is modified in the working tree, so the OnLogCancelClicked fix
exists locally and was never pushed. The remote still holds the broken signature, which
is why the assistant wrongly called it a regression.

Chat formatting rules written to SESSION-BRIEF section 10 and the HANDOVER decision
table. The rule already existed as [32][35][47] and was ignored; the false diagnosis that
followed is the part worth remembering.
