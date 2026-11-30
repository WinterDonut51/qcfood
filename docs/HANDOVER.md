# QCFood Tracker - Handover

As at 2026-11-30. Read SCOPE.md for status, JOURNAL.md for why things are the way they are, LOCATIONS.md for every path, and SESSION-BRIEF.md before doing any work.

## 1. Project

| | |
| --- | --- |
| Stack | C# / .NET MAUI, net10.0-android only |
| App | com.qcfood.tracker, 1.0 (1) |
| Repo | github.com/WinterDonut51/qcfood, branch main |
| Device | Samsung SM-S921B, Android 17 / API 37, 1080x2340 px, density 3 = 360x780 dip |
| Data | sqlite-net-pcl, qcfood.db3, schema v7, 8 tables |
| Focus | protein and energy (kilojoules) |

Palette hard-coded in code-behind by choice: accent #0072CE, ink #15202B, muted #5C6B7A, stroke #E2E8F0, tint #E7F1FB, good #12B76A, danger #D32F2F, disabled #C3CDD8.

No dependency injection; pages construct their own services. Static InsertContext and DateContext carry state across tab switches.

## 2. Deploy - the single biggest time sink

dotnet build in Debug does NOT embed assemblies. MAUI fast-deploys them separately, so adb install -r leaves the phone running old code while reporting success.

    dotnet build QCFood.csproj -c Debug -f net10.0-android -p:EmbedAssembliesIntoApk=true

About 70 to 100 seconds, 82 MB APK. A five second build did nothing. Full trap list in SESSION-BRIEF.md.

## 3. Decisions that still bind

| Decision | Reason |
| --- | --- |
| Any AI provider; the key points at whichever is chosen | Owner: "the option to use any AI and when I enter the API key it points to that" |
| Voice transport also selectable; a second API key is acceptable | Gemini app voice works well, wants choice |
| Ingredient picture, not thumbnail picking | Changed: a picture attached while adding an ingredient |
| Assistant idles out after about 5 minutes | |
| Nutrition table shows exactly four metrics; labels identical in History | Energy (kJ), Protein (g), Fat - total (g), Carbohydrate (g) |
| History panning strictly 1:1, snaps at half a slot, continuous seven days | Rejected acceleration |
| Deleted ingredient opens a greyed sheet, delete only, no save | |
| Entry header is a Grid, not AbsoluteLayout | Converted 2026-11-30: measured equally exact, and editable in the designer |
| Scripts only, never manual file edits | "I always want the script alternative please" |
| PowerShell by default; one action per step; answers short | From [49][32][35][47]; detail in SESSION-BRIEF section 10 |
| Code blocks always minimised | Detail in SESSION-BRIEF section 10 |
| One control geometry per family: buttons 38 high r12 font 14; toggles 1 dip border r9 | The owner asked for consistency, then chose the outlined toggle look. Corrected 2026-12-01: the real styles are QC_ButtonPrimary 50 high r14 font 15 bold and QC_ButtonGhost 44 high r12 font 13. Only buttons that set HeightRequest 38 locally are 38. |
| Check your own work before submitting | "so you don't keep making the same mistake" |
| Foods are ingredients, categories are labels | Settled earlier; code follows it |

## 4. Layout

The old problem was that a 2 dip change needed a screenshot, an upload and a guess. That loop is closed.

Controls/LayoutProbe.cs is Debug only. Shortly after EntryPage appears it walks the visual tree, including the CollectionView header and footer, and writes declared against actual bounds to files/layout.txt.

tools/place.ps1 -Spec "EnergyBar=194,20,149,6" applies a position, deploys, measures, and prints off by 0 or off by 1.5 per element.

Proven: every visible header element reports declared equal to actual, to a tenth of a dip, so the layout engine is exact. Baseline in LAYOUT-BASELINE.md.

Limits: realised item templates cannot be reached by walking the tree, so meal rows are not traced. Elements without an x:Name appear by generated id such as Label15.

## 5. Defects

1. The AI key can never exist: AppSettings.SetAiKeyAsync has no caller, so HasAiKeyAsync is always false, the FAB stays #C3CDD8, and AssistantPage's Open Profile leads to a Profile with no key field.
2. Recipe provenance is lost: LogFoodAsync never sets RecipeId or IsModifiedRecipe, so logging a recipe writes unrelated rows and the parked banner has no basis.
3. Icon gallery: Pages/IconGalleryPage.xaml, linked from Profile. Rebuilt 2026-12-01: the Ideas section is gone, every button in the app appears once per page it is used on, numbered 001 to 024 in order of appearance, and tapping a sample navigates to the page and opens the sheet that holds the control. Still missing from the gallery: SearchBar, Editor, the History 22pt chevrons, ProgressBar and chart drawables.
4. Orphaned assets:  exist on disk and are referenced nowhere. The five pencil variants are the icon-style options, so AppSettings.IconStyle points at files the app never loads.
5. AppSettings.IconStyle is read only by PencilIcon, which returns a constant; LibraryPage hard-codes pencil.png, so the five icon options do nothing.
4. FoodItem.Barcode waits for the scanner; FoodItem.IsEatingOutOneOff is never written.
5. Services/DataStore.cs is a versioned read cache with no callers.
6. WAL was 3.9 MB against a 4 KB database, so nothing has been folded into the main file yet.
7. LogService.CopyMealAsync and CopyDayAsync are dead code.

## 6. Open questions

1. CommunityToolkit.Maui allowed? MAUI has no built-in long-press, and hand-rolling it inside a BindableLayout of forty rows is fragile.
2. Resolved 2026-11-30: header is a Grid, exact and designer-editable.
3. AI provider and default model: not discussed, pros and cons not laid out.
4. Voice: Android SpeechRecognizer, or record and upload to Gemini?
5. API key in Profile, or on the Assistant screen?

## 7. Coverage

Every file in the repository has been read in full. That was not possible through raw URLs:
they strip XAML attributes and damage C# generics. The contents API returns base64 and is
byte-exact, see LOCATIONS.md.

Read this session: all six page XAML files and code-behinds, AppShell.xaml and .cs, App.xaml
and .cs, QcTheme.xaml, Styles.xaml, Colors.xaml, QCFood.csproj, AndroidManifest.xml,
Resources/Images (enumerated), every .cs in Models, Services, Charts, Controls, Data and
ViewModels, and tools/smoke.ps1.

Previously listed as never read, now read: ProfilePage.xaml, HistoryPage.xaml,
RecipeEditorPage.xaml, App.xaml, AppShell.xaml, the three style dictionaries, QCFood.csproj
and AndroidManifest.xml.

One thing was learned that the documents had wrong: Services/DateContext.cs does not exist
as a file. The DateContext class is declared at the bottom of InsertContext.cs.