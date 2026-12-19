# Decorative density and foliage overdraw · 19 December 2026

Use the [density selector](../technical/geometry.md#decorative-density) for grass, bramble
runners and daisies. Keep the original Spruce Bowl canopy. These pilots leave the
[obstacle and scenery checkpoint](geometry-rock-2026-12-19.md) at **22.40%** saved across
the three fixed travel views. Decorative cover has a separate baseline.

## Ground cover

At 6 m both paths submitted the same geometry. At travel zoom the difference was small.
The largest savings came as existing grass blades flattened in the distance.

| Camera | High 1440p triangles, full → selected | Saved | High 1080p triangles, full → selected | Saved | Low saved |
|---|---:|---:|---:|---:|---:|
| 6 m | 292,302 → 292,302 | 0% | 292,302 → 292,302 | 0% | 0% |
| 16 m travel | 450,458 → 449,432 | 0.23% | 435,272 → 429,063 | 1.43% | 1.53% |
| 20 m | 439,958 → 435,901 | 0.92% | 434,585 → 415,077 | 4.49% | 4.58% |
| 24 m | 435,151 → 301,742 | 30.66% | 425,534 → 229,969 | 45.96% | 45.17% |
| 28 m | 502,871 → 15,599 | 96.90% | 492,770 → 5,238 | 98.94% | 97.23% |
| 32 m | 491,431 → 4,389 | 99.11% | 488,280 → 1,492 | 99.69% | 99.33% |
| 40 m | 219,564 → 0 | 100% | 219,564 → 0 | 100% | 100% |
| 24 m top-down | 527,498 → 135,285 | 74.35% | 501,638 → 32,850 | 93.45% | 89.74% |

The [by-family counts](geometry-cover-2026-12-19/density.csv) cover only these three
decorative families. At 24 m on High 1440p, 9,909 submitted instances became 6,763
in the same 42 draws. At 28 m, draws fell from 56 to 11. The bramble sample was small.
High 1440p showed no bramble submission saving before range culling. At 40 m the
remaining full-density submissions were already flattened grass.

### Camera and placement checks

The [paired probe](../../tools/geometry-density.ps1) changes two strips of open grass to
forest floor in a temporary copy of the grove to exercise runners. The revealed map uses
seed 42 and keeps the original object placements. The 61 target batches held 11,471
grass patches, 92 daisies and 10 runners. Another 4,023 pieces served as controls.
The measured build included parallel changes to landscape placement. Counts can vary
between builds. Compare full and selected cover on identical buffers within one build.
The CSV uses `high` for High 2560×1440, `default` for High 1920×1080 and `low` for
Low at 75% of each 2560×1440 dimension. Low renders 3D at 1920×1080.

Each mode and view covered 30 poses. The full transform and colour buffers matched in
both modes. Each batch retained exactly the same roots on all 16 pan frames at 24 m
and on returning to each zoom. All controls stayed at full density. In a separate
High 1440p run, switching Ground clutter on for the first time at 24 m retained
7,929 of 11,573 roots without moving the camera. Switching it off, zooming and
switching it back on matched the always-enabled counts at 6, 28 and 16 m.
Inspection of the game camera, top-down view and editor showed stable routes, heroes,
obstacles and terrain boundaries. The test samples discrete zoom positions and cannot
rule out every visible change while zooming.

In the CSV, `visible` counts the retained prefix before frustum and range culling.
`submitted` counts copies in batches that actually drew. The probe isolates each batch,
checks restored frame counters, and multiplies the imported LOD path's single-copy
primitive count by the copies drawn. Procedural grass already reports all copies.
The debug full-density control sorts the same buffers as the trial, so this comparison
does not measure initial sorting cost. Threshold storage takes four bytes per allocated
slot, about 45 KiB for the measured patches.

### Ground cover timings

Godot 4.8 .NET Forward+ on a Radeon RX 7900 XT, High 2560×1440. These are median
whole-scene times across [four paired runs](geometry-cover-2026-12-19/density-times.csv)
with VSync disabled. At each distance the probe switches between full and selected counts
in the same scene, allowing 120 warmup frames and sampling the next 240 for each mode.
The first mode alternates between runs. Separate launches had variable background load
and a rebuild changed object counts, so the table uses only the paired measurements.

| Camera | GPU p50, ms | GPU p95, ms | Frame p50, ms | Frame p95, ms |
|---|---:|---:|---:|---:|
| 16 m | 3.672 → 3.690 | 3.849 → 3.875 | 3.814 → 3.844 | 4.030 → 4.065 |
| 24 m | 4.553 → 4.524 | 4.718 → 4.693 | 4.706 → 4.678 | 4.915 → 4.870 |
| 28 m | 4.994 → 4.913 | 5.164 → 5.084 | 5.140 → 5.056 | 5.340 → 5.245 |
| 32 m | 5.180 → 5.116 | 5.355 → 5.312 | 5.320 → 5.267 | 5.538 → 5.469 |

At 16 m the GPU result split evenly between faster and slower pairs. At 24–32 m
the GPU median fell in every pair, with the largest typical saving around 0.08 ms.
This is a small gain on this card despite the large reduction in distant submissions.

## Spruce Bowl

The [card experiment](../../tools/geometry-canopy.py) tapered both halves of 3,122 bent
leaf cards around the 0.38 alpha cutoff in both texture tiers, keeping a texel of padding
and the original bend. The canopy still has 12,488 triangles. Only a temporary imported
copy changed. In the [live grove](geometry-cover-2026-12-19/counts.csv) the four copies
submitted 49,952 visible triangles in two draws. Shadows added 99,904 triangles in
four draws on High and 49,952 in two draws on Low for every variant.

The [isolated GPU pass](../../tools/geometry-canopy.gd) accumulates one layer per
rasterized card sample and one per sample passing the cutoff in a linear half-float
target with depth rejection disabled. This measures potential overlap. Actual hardware
fragment invocations depend on depth rejection and the GPU. The original peaked at
93 layers. The [81 comparisons](geometry-cover-2026-12-19/canopy.csv) combine three
views, distances of 6, 16 and 40 m, yaw of −45°, 0° and 45°, and still air or synthetic
bending in either direction by up to 5% of tree height. The live material is static.

| Isolated measure, summed over all comparisons | Original | Trim |
|---|---:|---:|
| Potential card samples | 14,819,072 | 13,976,829 |
| Samples passing the cutoff | 8,210,751 | 8,194,574 |
| Pixels covered by at least one passing sample | 824,282 | 824,226 |

The trim saved **5.68%** of potential samples. Of 142 pixels with changed coverage,
three exceeded the 2 px close-up limit on High 1440p. At travel zoom two exceeded
1 px on High 1080p and one on Low. The far views had no misses beyond 1 px.

| Travel view, High 1440p | GPU p50 / p95, ms | Frame p50 / p95, ms | Draws |
|---|---:|---:|---:|
| Original | 3.589 / 3.793 | 3.953 / 4.258 | 463 |
| Trim | 3.597 / 3.843 | 3.850 / 4.136 | 463 |
| Opaque control | 3.530 / 3.712 | 3.786 / 4.069 | 463 |

These are medians of [three rotated runs](geometry-cover-2026-12-19/canopy-times.csv)
per variant with the same warmup and sample counts. The opaque control disables the
cutout and changes coverage. It only estimates the cost of the cutout path. The trim
misses the silhouette limits and shows no consistent GPU benefit. Retain the original
asset and use the [repeatable comparison](../technical/geometry-plan.md#step-8--overdraw-optimization--high)
for future foliage changes.
