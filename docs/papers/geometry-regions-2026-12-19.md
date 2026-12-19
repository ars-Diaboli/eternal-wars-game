# Spatial instancing for the grove · 19 December 2026

The [fixed grove](geometry-grove-2026-12-19.md) already batches repeated meshes. A nearby
copy can keep the whole group on a more detailed level. Splitting all nine pilot meshes into
16 × 16 tile groups saved **15,432 visible triangles** over [adaptive LOD alone](geometry-lod-2026-12-19.md).
All of that gain came from the crowded view. The extra groups added 15 visible and 25 shadow draws.

**Keep 32 × 32 for play and editing.** The smaller grid increased whole-frame draws from 517 to
557 in the crowded grove. GPU time moved by less than 0.02 ms. A second test splitting just the
spruces saved most of the same triangles with fewer draws, but frame times rose in five of six pairs.
The retained configuration saves 20.68% over the original imports. The 30% checkpoint remains open
by 107,348 triangles. Use the source pass for larger gains.

The runtime improvement applies to edited or partly emptied batches. Keep object references stable,
skip uploads to empty scenery batches and submit only live instances after removals. The static
comparison has no empty slots and measures the grid choice separately.

## First checkpoint

The table sums the same three 2560 × 1440 High travel views. Scarlet Hollow counts as scenery.
The guard and chest are separate controls. Each drawn copy counts once per surface in the visible
pass and once for each shadow cascade that draws it in the shadow pass.

| Tile side | Levels | Nature obstacles | Scenery | Visible triangles | Saved | Visible draws | Shadow triangles | Shadow draws |
| ---: | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 32 | Imported | 794,886 | 357,308 | 1,152,194 | — | 72 | 2,304,388 | 144 |
| 16 | Imported | 794,886 | 357,308 | 1,152,194 | 0% | 87 | 2,242,242 | 169 |
| 32 | Adaptive | 665,023 | 248,860 | 913,883 | 20.68% | 72 | 1,827,766 | 144 |
| 16 | Adaptive | 649,591 | 248,860 | 898,451 | 22.02% | 87 | 1,749,077 | 169 |

With the broad split, nature obstacles saved 18.28% and scenery saved 30.35%. The combined
30% checkpoint requires at most 806,535 triangles. Even the smaller groups left a gap of 91,916.
Keep the original baseline for the next comparisons.

## Where grouping helps

In the sparse and fog views, each batch already contains one live pilot copy. Neither the levels
nor the draw counts changed with the smaller grid. The crowded view changed as follows.

| Adaptive groups | Visible triangles | Visible draws | Shadow triangles | Shadow draws | Batches | Initial buffer bytes |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 32 × 32 | 573,224 | 32 | 1,146,448 | 64 | 18 | 2,560 |
| 16 × 16 | 557,792 | 47 | 1,067,759 | 89 | 26 | 2,304 |

Two farther Spruce Bowl copies switched from 32,905 to 25,693 triangles each when separated
from the nearest tree. One Rust Window switched from 11,999 to 10,991. Every other visible
surface retained the same level. Smaller bounds also kept several surfaces out of a shadow cascade.

Initial buffer bytes count allocated slots times 16 floats times four bytes. Splitting three-copy
groups can avoid a spare fourth slot. Each additional batch still needs its own node, buffer and
upload. These estimates exclude driver overhead and later edits. See the [family totals](geometry-regions-2026-12-19/families.csv)
and [individual surfaces](geometry-regions-2026-12-19/batches.csv).

## Targeted splits

Only Rust Window still had two copies sharing full detail at 16 tiles. Testing 8 tiles for that
mesh separated the pair. We checked two captures for each of the following adaptive alternatives.
The comparisons each change one mesh in the crowded view. All other meshes use 32 tiles.

| Split | Visible triangles | Visible draws | Shadow triangles | Shadow draws | Batches | Initial buffer bytes |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Spruce Bowl at 16 | 558,800 | 35 | 1,117,600 | 70 | 19 | 2,496 |
| Rust Window at 8 | 570,200 | 34 | 1,140,400 | 68 | 20 | 2,496 |

Spruce Bowl captured 93.5% of the broad grid's visible savings. Rust Window saved only 3,024
triangles across its four copies. See [targeted totals](geometry-regions-2026-12-19/targeted-families.csv)
and [surfaces](geometry-regions-2026-12-19/targeted-batches.csv). In these files `tiles16` applies
to Spruce Bowl alone and `tiles8` to Rust Window alone.

## Performance

Godot 4.8 .NET, Forward+, Ryzen 7 7700X, Radeon RX 7900 XT. The [four configurations](geometry-regions-2026-12-19/timings.csv)
rotated launch order over four rounds in each view. The [Spruce Bowl comparison](geometry-regions-2026-12-19/targeted-timings.csv)
alternated order over six additional crowded pairs. All 60 launches used 120 warm-up frames and
240 samples each. Cells show the median of run p50 / p95 in milliseconds. Draws cover the entire
frame. Peak video memory and first map times are available in the linked tables.

| Crowded | Frame | Render CPU | GPU | Draws |
| --- | ---: | ---: | ---: | ---: |
| Imported 32 | 3.908 / 4.123 | 0.798 / 1.314 | 3.710 / 3.883 | 517 |
| Imported 16 | 3.960 / 4.387 | 1.176 / 1.741 | 3.725 / 3.922 | 557 |
| Adaptive 32 | 3.939 / 4.507 | 0.860 / 1.397 | 3.617 / 3.848 | 517 |
| Adaptive 16 | 3.789 / 4.013 | 0.809 / 1.221 | 3.600 / 3.820 | 557 |
| Adaptive 32, repeat | 3.835 / 4.707 | 0.729 / 1.139 | 3.616 / 4.267 | 517 |
| Adaptive 16, Spruce Bowl only | 3.908 / 4.770 | 0.961 / 1.322 | 3.610 / 4.478 | 526 |

Timings varied even between identical batches. For example, the sparse view retained the same
geometry and draws at both sizes. Its adaptive GPU medians differed by 0.018 ms, about the same
as the difference with the broad split in the crowded view. Other work was active on this machine.
Treat these small differences as inconclusive. The extra draws and submission counts repeated
exactly. Test a busier map and a slower GPU before shrinking the default grid.

## Live instances

[CellBatch](../../src/Godot/EternalWars.Godot.Shared/Map/CellBatch.cs) retains the handles used by
the view. When slots are free, the existing bounds pass writes live transforms and colours into a
pooled buffer for that upload. The draw count of instances follows that prefix. An empty fitted
batch is hidden until reused. The initial static groups need no packing. The timing runs above
predate this removal change and make no speed claim for it.

Checked both 32 and 16 tiles in the game and editor. Painting a Pine Gate, undoing, redoing and
undoing again gave 36 → 37 → 36 → 37 → 36 live pilots. Erasing a Spruce Bowl took the count to
35, and undo restored 36. Hiding scenery left zero, then restoring the layer brought back all 36.
Mirroring Rust Window yielded one reversed transform. Undo restored the original transforms,
bounds and biases. The probe checks the wind margin and rejects any zero-scale slot inside the
submitted prefix. The fog walk revealed 13 → 16 → 19 → 22 pilots with no duplicates or lost
remembered objects. The chest and guard remained distinct in the fixed frames.

## Checks

The [comparison command](../technical/geometry-plan.md#step-3--spatial-instancing--critical)
uses seed 42, the same placements, camera, graphics and resolution across all four configurations.
The two 32 × 32 controls reproduced the frozen surface submissions. All 24 fixed captures matched
their repeats, including transforms, group membership, bounds and surface counts. The probe checked
the expected grid against every group and each isolated pass against the complete scene.
The [input set](geometry-regions-2026-12-19/inputs.csv) included the two project settings files and the foliage shaders. Concurrent changes
to those files triggered a fresh comparison with the test binaries and shaders held fixed.
After the live-slot change, all six adaptive captures with the current game build reproduced
the same pilot surfaces, transforms, capacities and bounds. The measurement camera fixes the
original height for those views. The moving fog check uses the normal game camera.
