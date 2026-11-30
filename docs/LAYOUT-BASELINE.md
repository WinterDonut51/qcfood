# Entry header - measured baseline

Captured 2026-11-30 19:58:41 from a running Debug build via Controls/LayoutProbe.cs.
Display 1080x2340 px, density 3, so 360 x 780 dip. All values are dip.

The header is a `Grid HeightRequest="82"` with `RowDefinitions="36,46"` and
`ColumnDefinitions="194,*"`. It replaced an eight-child AbsoluteLayout in session two.
Every element still reports declared equal to actual, so the layout engine is exact
and a declared number remains a reliable promise.

| Element | Content | Actual x,y,w,h |
| --- | --- | --- |
| DayTitleLabel | Today | 16,6,170,30 |
| PrevDayTap | chevron left | 8,39,34,34 |
| DateLineLabel | 30 November | 44,46,112,20 |
| NextDayTap | chevron right | hidden on today |
| EnergyLineLabel | 3,012 / 13,470 kJ | 194,0,150,18 |
| EnergyBar | graphics | 194,22,149,6 |
| ProteinLineLabel | 18 / 200 g protein | 194,31,150,18 |
| ProteinBar | graphics | 194,53,149,6 |

Page frame for context:

| Element | Actual x,y,w,h |
| --- | --- |
| Root Grid1 | 0,0,360,676 |
| PageContent | 0,34.3,360,641.7 |
| CollectionView3 | 0,0,360,641.7 |
| FAB | 284,567.7,58,58 |

## Notes

- The metric labels are 150 wide ending at x 344, not 194 wide starting at 150. Text is
  right-aligned, so nothing visible moved, but the label box no longer reaches the title.
  DayTitle ends at 186; the metrics begin at 194. The overlap recorded in the first
  baseline at x 150 to 186 is now structurally impossible.
- Column 1 children carry their own right margins: 16 for the text lines, 17 for the bars.
  The original bounds genuinely differ by 1 dip, so the margins preserve it.
- Change positions through tools/place.ps1 -Spec and trust its delta over any screenshot.
- The probe still cannot reach realised item templates, so meal rows are not traced.