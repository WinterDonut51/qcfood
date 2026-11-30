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
| 001-024 | Buttons, one number per page a control is used on |
| 101-105 | Segmented and unit toggles |
| 201-202 | Label chips |
| 301-310 | Round icon buttons, chevrons, tiles |
| 401-406 | Fields |
| 501-506 | Metrics, calendar marks, toast, drawables |
| 601-606 | Image assets |

Retired: 009 and 010 were reused on 2026-12-01 for the History calendar pair. 105 was merged into 104. Reuse a retired number rather than overlapping a live one. The 701-720 candidate ideas were removed from the gallery on 2026-12-01.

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
| 001-024 | Buttons | Primary 50 high r14 font 15 bold, ghost 44 high r12 font 13. Half width and right aligned since 2026-12-01 |
| 101-103 | Segmented sliders | SlidingSegments.cs, white thumb, B7C4D2 track |
| 104 | Unit toggle | 34 diameter, r17, bold. Numbered 715 |
| 201-202 | Chips | 26 and 30 high, text capped at 8 characters |
| 012 019 020 | Label manager | pencil, cross, plus. All 34 diameter |
| 601-606 | Icons | The only six assets the app loads |