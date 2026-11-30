# Project scope

Status as at 2026-11-30.

## Done and signed off

| Area | Detail |
| --- | --- |
| Data | Schema v7, 8 tables, Snacks to Dinner migration, 9 seeded Coles products, 6 labels with Bag protected, 24 demo days |
| Entry | AbsoluteLayout header, kJ and protein bars, meal sections, grouped rows with count badge, detached ingredients greyed, day nav and swipe, calendar with blur, edit sheet, toast |
| Per-line copy | A plus on any row of a past day copies that entry to today. Replaced copy-meal and copy-day, which are not needed |
| Library | Ingredients and Recipes toggle, label chips, search, add sheet, ingredient form with four metric table, label manager, recipe detail, log whole recipe |
| History | Four charts, 1:1 drag with half slot snap, continuous seven days, calendar, month cache |
| Profile | Daily targets, week start, meal windows with validation, remove demo data |
| Recipes | Create, edit, delete, ingredient picker |
| Fixed 2026-11-30 | Library crash on open, mojibake middle dots, deploy method |

## Next, in order

1. Layout - tracer installed and baseline captured. Settle AbsoluteLayout against a designer-editable header, then change positions by number.
2. Icon styling - AppSettings.IconStyle has five options but nothing reads it, and LibraryPage hard-codes pencil.png in two places.
3. Recipes - revisit and extend once layout is settled.

## On hold

| Item | Reason |
| --- | --- |
| AI provider and default model | Not yet discussed, pros and cons not laid out |
| API key screen and test ping | Blocked by the above |
| Assistant and FAB activation | Blocked by the above |
| Barcode to Open Food Facts | Not started |
| Voice logging | Not started |
| ZIP backup and restore | Not started |
| Ingredient picture | Changed: a picture attached while adding an ingredient, not thumbnail picking |
| BLE kitchen scale | Not started, hardware dependent |
| Modified from saved recipe banner | Unfinished by choice, needs recipe provenance first |

## Cleanup

| Item | Note |
| --- | --- |
| LogService.CopyMealAsync and CopyDayAsync | Unused. Per-line copy is the shipped feature |
| Services\DataStore.cs | Versioned read cache with no callers, pages keep private caches instead |
| FoodItem.Barcode | Column waiting for the scanner |
| FoodItem.IsEatingOutOneOff | Intended to keep one-off restaurant items out of Pantry and Fridge, unused |
| WAL size | Main db 4 KB against a 3.9 MB log. Harmless, a checkpoint on close would tidy it |