# QCFood Tracker - Handover and Baseline

Written 2026-11-30. Sources: repository state on `main`, this session's verified reads, and 188 user turns recovered from the prior chat export. Where a claim comes from the code it is marked (code); where it comes from a decision in the old chat it carries the turn number, e.g. [167].

Read this before changing anything. It records what is built, what was deliberately parked, why decisions were made, and how to deploy without wasting an afternoon.

---

## 0. Rules for the next session

1. No claim without a file reference. If it cannot be cited, say "unverified".
2. Never write or rewrite a file that has not been read in full this session.
3. Distrust lossy channels: web fetches strip XML tags and generic `T<...>` arguments, so XAML and C# generics arrive damaged. Re-verify before quoting.
4. Never infer a crash cause. Name the exception from a log, or enumerate candidates and label them unproven.
5. State coverage before each task: files read, files unread, whether they affect the change.
6. Re-read edits and diff against the original before claiming success.
7. Say "I don't know" rather than filling gaps with plausible API detail.

These were the user's own rules first [178]: "do not deviate on anything without being exactly asked, do not make assumptions... ask me first".

---

## 1. Project facts

| Item | Value |
| --- | --- |
| Name | QCFood Tracker |
| Stack | C# / .NET MAUI, single target `net10.0-android` |
| App id | `com.qcfood.tracker`, version 1.0 (1) |
| Repo | github.com/WinterDonut51/qcfood (public), branch `main` |
| Local path | `C:\Users\Walter\source\repos\QCFood` |
| Test device | Samsung SM-S921B (S24), Android 17 / API 37 |
| IDE | Visual Studio 2026 |
| Database | sqlite-net-pcl, `qcfood.db3` in `FileSystem.AppDataDirectory`, schema v7, 8 tables |
| DI | none - pages `new()` their own services |
| Focus | protein and energy (kilojoules) |

Palette, hard-coded in code-behind by decision: accent `#0072CE`, ink `#15202B`, muted `#5C6B7A`, stroke `#E2E8F0`, tint `#E7F1FB`, good `#12B76A`, danger `#D32F2F`, disabled `#C3CDD8`.

---

## 2. Build and deploy - read this or lose an hour

`dotnet build` in Debug does NOT put your assemblies in the APK. MAUI uses fast deployment and pushes them to the device separately. A plain `adb install -r` therefore leaves the phone running old code while the build reports success.

Always build with assemblies embedded:

    dotnet build QCFood.csproj -c Debug -f net10.0-android -p:EmbedAssembliesIntoApk=true

Takes about 100 seconds and produces an 82.7 MB Debug APK (Release will be far smaller). If a build finishes in five seconds, it did not recompile anything.

adb is at `C:\Program Files (x86)\Android\android-sdk\platform-tools\adb.exe`. Wrap adb and git calls in `cmd /c` and set `$ErrorActionPreference='Continue'`, otherwise PowerShell 5.1 turns their stderr into terminating errors.

Clearing stale overrides after a deploy change: `adb shell run-as com.qcfood.tracker rm -rf files/.__override__`

Backups live outside the repo at `%USERPROFILE%\qcfood-backup`. Never inside the project folder: the SDK compiles every .cs it finds there and the build fails with CS0111.

---

## 3. What works, verified (code)

| Area | Detail |
| --- | --- |
| Entry | AbsoluteLayout header, two GraphicsView bars via ProgressBarDrawable, meal sections with grouped rows, toast, calendar overlay with RenderEffect blur (API 31+ only), slide-up edit sheet, FAB recolours by AI key presence |
| Library | Segmented Ingredients / Recipes, label chips, search overlay, add-ingredient sheet, ingredient form with 4-metric nutrition table, label manager, recipe detail |
| History | Four WeekBarChartDrawable charts (kJ, protein, fat, carbs), 1:1 drag, half-slot snap, continuous 7 days, calendar |
| Profile | Daily targets, week start, meal windows with validation, icon style, remove demo data |
| Recipes | Create, edit, delete, ingredient picker, log whole recipe |
| Data | Schema v7 with migration to Dinner-only meals, 9 seeded Coles products, 6 labels with Bag protected, 24 days of demo log entries and goals |

---

## 4. Deliberately parked - not defects

- Assistant and the floating action button. The voice tab was removed and moved to a floating bubble [13]. `AppShell` registers route `assistant`; `EntryPage.OnFabTapped` currently shows a placeholder alert. This is a one-line change to activate, not a feature to build.
- API key setup and live test ping. Deferred until the app works without it.
- "Modified from saved recipe" banner and Update Saved Recipe. On hold, unfinished in the Library recipes area.
- Recipes as a multi-label category. Removed in schema v3 in favour of the Ingredients / Recipes toggle.

---

## 5. Absent

Barcode scanning, Open Food Facts, thumbnail picking, ZIP backup and restore, kitchen scale (BLE), long-press instant logging, favourite and recent tiles, NIP photo parsing.

---

## 6. Architecture map

- `Models/` - FoodItem (per-100 figures plus hidden sat fat, sugar, fibre, sodium; UsesMillilitres; CookedFactor; NutritionBasis), FoodLogEntry, FoodModels (Category, FoodCategoryMap, Recipe, RecipeIngredient, DailyTarget, SchemaInfo), Nutrition (MealCategory 0/1/2, NutritionTotals, DailyTargets)
- `Data/QcDatabase.cs` - connection, PRAGMA settings, migrations, seeding
- `Services/` - LogService (range queries, most-common serving, copy/clone), LibraryService, RecipeService, TargetService (per-day goal snapshots), AppSettings (Preferences and SecureStorage), InsertContext and DateContext (tab handoff), CrashLog (unhandled exception recorder), DataStore (versioned read cache, currently unused)
- `Charts/` - ProgressBarDrawable, WeekBarChartDrawable
- `Controls/` - BlurBackdrop, CalendarBuilder
- `Pages/` - Entry, Library, History, Profile, RecipeEditor, Assistant
- `ViewModels/EntryViewModels.cs` - FilterChip, LibraryTile, LibraryGroup, LogRow, MealSection

---

## 7. Decisions and their reasons

| Decision | Reason | Turn |
| --- | --- | --- |
| Provider-agnostic AI: the key points at whichever provider is chosen | "I want the option to use any AI and when I enter the API key it points to that" | [3] |
| Voice transport also selectable; a second API key is acceptable | Gemini app voice works well; wants choice | [3] |
| Image search means thumbnails only | "just want a way to add a chosen thumbnail to the food" | [3] |
| Assistant idle timeout about 5 minutes | [3] | [3] |
| Tab order Entry, Library, History, Profile; no voice tab | Confirmed "this is right" | [13] |
| Nutrition table shows exactly four metrics, labels identical in History | Energy (kJ), Protein (g), Fat - total (g), Carbohydrate (g) | [44] |
| History pan is strictly 1:1, snaps at half a slot, continuous 7 days | Rejected acceleration | [44] |
| Deleted ingredient opens a greyed edit sheet with delete only | Back button removes it | [44] |
| Calendar hit area enlarged | Hard to open | [44] |
| Library icon is a magnifying glass in the existing theme | [24] | [24] |
| "Today" shortcut removed from the Entry header | [30] | [30] |
| AbsoluteLayout for the Entry header | After roughly 30 failed attempts, "we need a step change" | [167] |
| Installer scripts only, never manual file edits | "I always want the script alternative please" | [49] |
| Code blocks always minimised | [32][35][47] | [32] |
| A quality-control step before submitting work | "so you don't keep making the same mistake" | [51] |

---

## 8. Known defects and technical debt

1. The AI key can never exist. `AppSettings.SetAiKeyAsync` has no caller, so `HasAiKeyAsync` is always false, the FAB is permanently painted `#C3CDD8`, and AssistantPage's "Open Profile" leads to a Profile screen with no key field.
2. Nothing records that an entry came from a recipe. `LogFoodAsync` never sets `RecipeId` and never sets `IsModifiedRecipe`, so logging a recipe writes N unrelated rows and the parked banner has no basis.
3. `FoodItem.Barcode` and `FoodItem.IsEatingOutOneOff` are declared and never read or written.
4. `AppSettings.IconStyle` is written by Profile and read only by `PencilIcon`, which returns a constant. LibraryPage hard-codes `pencil.png` twice, so the five icon options do nothing.
5. `Services/DataStore.cs` implements a versioned read cache that no page uses.
6. The WAL file was 3.9 MB against a 4 KB main database, so checkpoints are not flushing. Worth a `PRAGMA wal_checkpoint(TRUNCATE)` on startup or a review of the connection lifetime.
7. Fixed this session: Library crashed on open because `OnLogCancelClicked` took `TappedEventArgs` while XAML bound it to a button Clicked. Also repaired mojibake middle dots (`Â·` to `·`) in EntryPage and LibraryPage code-behind.

---

## 9. Roadmap, in order

1. API key screen and live test ping, provider-agnostic per [3]. Unblocks the FAB and fixes defect 1.
2. Copy meal and copy day. `LogService.CopyMealAsync` and `CopyDayAsync` already exist and are never called; the brief asked for "copy yesterday's breakfast".
3. Barcode to Open Food Facts. Self-contained, no AI cost, and it is the first thing to write `FoodItem.Barcode`.
4. Voice logging. On-device speech to text, transcript parsed by the chosen AI, results shown on a confirmation card before logging. Depends on 1.
5. Recipe logging that writes `RecipeId`, then reinstate the modified-recipe banner.
6. Long-press instant logging, recent and favourite tiles. Needs a schema bump for favourites and a decision on CommunityToolkit.Maui.
7. ZIP backup and restore of database plus thumbnails.
8. Thumbnail picking.
9. Kitchen scale over BLE. Last, because it needs hardware and a vendor GATT protocol.

---

## 10. Open questions

1. Is `CommunityToolkit.Maui` allowed? MAUI has no built-in long-press, and hand-rolling it inside a BindableLayout of forty rows is fragile.
2. Which provider is the default for the ping, and which model id?
3. Voice: Android SpeechRecognizer (free, fast, text only) or record and upload to Gemini (better at messy descriptions, costs tokens)?
4. Entry header: AbsoluteLayout for exact placement [167], or designer-friendly layout so it can be nudged in Visual Studio [150]? These conflict.
5. Where should the API key live, Profile or the Assistant screen?

---

## 11. Verification status at handover

Read in full: App.xaml.cs, AppShell.xaml.cs, MauiProgram.cs, QcDatabase.cs, both model files plus Nutrition.cs, all seven services, EntryPage both files, LibraryPage both files, HistoryPage.xaml.cs, ProfilePage.xaml.cs, RecipeEditorPage.xaml.cs, AssistantPage both files, both drawables, BlurBackdrop, CalendarBuilder, MainActivity.cs.

Not read: App.xaml, AppShell.xaml, Colors.xaml, QcTheme.xaml, Styles.xaml, QCFood.csproj, HistoryPage.xaml, ProfilePage.xaml, RecipeEditorPage.xaml, AndroidManifest.xml, and the macOS, iOS and Windows platform folders.

That list matters: the next session should read ProfilePage.xaml before touching settings, and App.xaml plus the style dictionaries before changing theming.