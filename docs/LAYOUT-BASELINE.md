# Entry header - measured baseline

Captured 2026-11-30 18:51 from a running Debug build via Controls/LayoutProbe.cs.
Display 1080x2340 px, density 3, so 360 x 780 dip. All values are dip.

Declared is AbsoluteLayout.LayoutBounds. Actual is the rendered rectangle. Every visible element reports the two as equal, so the layout engine is exact and a declared number is a reliable promise.

| Element | Content | Declared x,y,w,h |
| --- | --- | --- |
| DayTitle | Today | 16,6,170,30 |
| EnergyLine | 1716 / 13470 kJ | 150,0,194,18 |
| EnergyBar | graphics | 194,22,149,6 |
| ProteinLine | 14 / 200 g protein | 150,31,194,18 |
| ProteinBar | graphics | 194,53,149,6 |
| PrevDay | chevron left | 8,39,34,34 |
| DateLine | 30 November | 44,46,112,20 |
| NextDay | chevron right | 158,39,34,34, hidden on today |

The header container is an AbsoluteLayout spanning 0,0,360,82.

Page frame for context:

| Element | Actual x,y,w,h |
| --- | --- |
| Root grid | 0,0,360,676 |
| PageContent | 0,34.3,360,641.7 |
| CollectionView | 0,0,360,641.7 |
| FAB | 284,567.7,58,58 |

## Notes

- DayTitle spans x 16 to 186 and the energy line spans x 150 to 344, so they overlap in x 150 to 186 and in y 6 to 18. Today is short enough not to collide, but a long day name against a long kJ figure would visibly clash. Latent, not visible today.
- The FAB at x 284 with width 58 ends at 342, leaving the intended 18 dip right margin.
- Change these numbers with tools/place.ps1 -Spec, and trust the delta it prints over any screenshot.