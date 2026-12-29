# Adventure model budgets by occupied cells

**Active planning trial.** The calculator, tables and CSV use the 26 December snapshot
(`c4172b39`). For current model counts, [run the audit](../technical/geometry.md#check-generation).
The trial does not change intake checks.

## Models by budget use

Open the [interactive calculator](geometry-blocks.html) locally to compare rates, filter the
model list or export a trial profile for the audit. It uses the library snapshot below.

The [quarter-cell planning budget](../technical/geometry.md#cell-budget-trial) puts
[288 models over budget](geometry-over-budget.md) and [655 below half](geometry-below-half.md).
The [combined CSV](geometry-budget-inventory.csv) lists all 943, with the placement used for
each budget. The remaining 334 models use 50% through 100% of their allowance.

| Family | Over 100% | 50% through 100% | Below 50% | Models |
|---|---:|---:|---:|---:|
| Nature obstacles | [235](geometry-over-budget.md#nature-obstacles) | 103 | [237](geometry-below-half.md#nature-obstacles) | 575 |
| Other scenery | [9](geometry-over-budget.md#other-scenery) | 15 | [207](geometry-below-half.md#other-scenery) | 231 |
| Living trees | [25](geometry-over-budget.md#living-trees) | 25 | [3](geometry-below-half.md#living-trees) | 53 |
| Dead trees | [6](geometry-over-budget.md#dead-trees) | 8 | [3](geometry-below-half.md#dead-trees) | 17 |
| Shrubs | [8](geometry-over-budget.md#shrubs) | 4 | 0 | 12 |
| Ground cover | 0 | 172 | [18](geometry-below-half.md#ground-cover) | 190 |
| Pickups | [5](geometry-over-budget.md#pickups) | 7 | [5](geometry-below-half.md#pickups) | 17 |
| Mines and deposits | 0 | 0 | [50](geometry-below-half.md#mines-and-deposits) | 50 |
| Visitable sites | 0 | 0 | [124](geometry-below-half.md#visitable-sites) | 124 |
| Towns | 0 | 0 | [8](geometry-below-half.md#towns) | 8 |
| **Total** | **288** | **334** | **655** | **1,277** |

Nature obstacles account for 235 of 288 overages. Every mine, deposit, visitable site and
town uses less than half its allowance. Review whether the formula fits those families before
spending more triangles.

## Library comparison

The 26 December 2026 sample uses the 1,591 GLBs at `c4172b39`. The audit counts named meshes in
the ground cover pack individually, excludes eight light duplicates and separates 186 bake inputs.
The trial also sets aside 189 guards and 120 artifacts. All columns use the same remaining models.
Counts measure triangles at full detail before individual approvals or inherited allowances.
They do not measure frame cost.

Each trial uses the same occupied footprint and rounds the fitted height up to whole 0.25-unit
layers. All three profiles give baked cover the same rate as scenery. The final column uses
the [revised rates](../technical/geometry.md#cell-budget-trial). Halving the rate above layer
eight reduces the allowance for 82 meshes. Each stays on the same side of its budget as in
the uniform 1,000-triangle trial with the 50% interactable bonus.

| Family | Meshes | Above current screen limits | Above 750 per block | Above 1,000 per block | Above revised budget |
|---|---:|---:|---:|---:|---:|
| Ground cover | 190 | 137 | 146 | 0 | 0 |
| Living trees | 53 | 33 | 42 | 25 | 25 |
| Dead trees | 17 | 11 | 9 | 6 | 6 |
| Shrubs | 12 | 10 | 11 | 8 | 8 |
| Nature obstacles | 575 | 263 | 278 | 235 | 235 |
| Other scenery | 231 | 26 | 17 | 9 | 9 |
| Pickups | 17 | 4 | 12 | 9 | 5 |
| Mines, sites and towns | 182 | 0 | 0 | 0 | 0 |
| **Total** | **1,277** | **484** | **515** | **292** | **288** |

Compared with the enforced screen limits, the selected block profile brings 230 meshes within
budget and places 34 over it. In the 68 most recently delivered scenery pieces, ten exceed the
selected block budget. The trial leaves model assets and existing intake checks unchanged.

## What to tune

Compare repeated vegetation and large landmarks at travel zoom under the
[quarter-cell rates](../technical/geometry.md#cell-budget-trial). Check the cost of a cluster
as well as the detail visible on one model. Use the [current exceptions](../../tools/geometry-exceptions.json)
when reviewing pickups.

### Original tuning questions from 26 December

1. **Review small obstacles.** Across all families, 233 overages occupy one cell, 51 occupy
   two cells and four occupy four cells. Compare the
   actual travel LOD and silhouette before considering geometry changes.
2. **Check low-profile pickups.** The treasure chest, gold pile, corpse, lumber pile and
   mage's chest exceed the trial allowance. The mage's chest is just 29 triangles above 4,500.
   Keep the existing chest approval and review recognisability at travel zoom.
3. **Review large footprints.** The Necropolis exterior spans 45 occupied cells and 17 layers.
   The first 360 blocks allow 540,000 triangles and the upper 405 allow 303,750. That lowers
   the total from 1,147,500 to 843,750 against 9,992 in the model. Check visible detail and
   frame cost before increasing geometry.

To reproduce these counts, use the snapshot above with [the geometry review](../technical/geometry.md#check-generation)
and one JSON file per trial. For uniform rates, omit both upper-layer settings and use 100
for both percentages. Use 150 for interactables to isolate the effect of the second rate.
Filter to nonblank `cell_cap` values before summing `over` and `cell_over` by family.
Match rows by `model` to compare profiles.
