# Adaptive scenery LOD · 19 December 2026

[Step 2](../technical/geometry-plan.md#step-2--screen-space-adaptive-lod--critical) reduced visible
submissions by **20.68%** across the [three fixed views](geometry-grove-2026-12-19.md).
The game and map editor apply the same policy to eight source meshes. Scarlet Hollow, the chest and the imp
kept their original levels. No change to region size, map rules, GLBs or intake allowances.

## Matched 1440p High views

| View | Original | Adaptive | Reduction | Adaptive shadow triangles | Visible draws |
| --- | ---: | ---: | ---: | ---: | ---: |
| Sparse | 177,408 | 137,141 | 22.70% | 274,282 | 16 |
| Crowded | 709,632 | 573,224 | 19.22% | 1,146,448 | 32 |
| Partial fog | 265,154 | 203,518 | 23.25% | 407,036 | 24 |
| **Total** | **1,152,194** | **913,883** | **20.68%** | **1,827,766** | **72** |

Nature obstacles fell from 794,886 to 665,023 (16.34%). Scenery fell from 357,308 to 248,860
(30.35%). Both groups together still need 107,348 fewer submissions to reach the 30% checkpoint
after spatial grouping. The 72 visible and 144 shadow draws did not change. Depth remains inferred
and excluded. Inspect [family totals](geometry-lod-2026-12-19/families.csv) and
[per-surface draws](geometry-lod-2026-12-19/batches.csv) for the controls and individual batches.

In the crowded cross-checks, native 1080p High fell from 703,292 to 548,564. Medium at 1440p
fell from 709,632 to 573,224. Low with 1080p internal resolution fell from 709,632 to 548,564.
Neither reduced texture set required separate index buffers.

## Decisions per mesh

First and second reduced counts include surfaces that retain full detail. The savings column
weights actual submissions across the three fixed views, including all full-detail copies.

| Mesh | Full | First | Second | Savings | Constraint |
| --- | ---: | ---: | ---: | ---: | --- |
| Pine Gate | 30,316 | 21,659 | 17,549 | 28.56% | Preserve cutout needles |
| Spruce Bowl | 32,905 | 25,693 | 22,146 | 10.96% | Three crowded copies share a full-detail batch |
| Stormfall | 26,757 | 20,675 | 18,143 | 22.73% | Preserve the exposed broken branches and foliage |
| Tumble Snare | 17,993 | 17,703 | 16,905 | 1.61% | Thin stems disappear under stronger simplification |
| Rust Window | 11,999 | 10,991 | 10,384 | 4.20% | The import had no LOD. Retain the arch and small openings |
| Sootthorn Brake | 13,837 | 8,463 | 5,863 | 38.84% | Keep the flower clusters |
| Heather Court | 14,032 | 8,728 | 6,354 | 37.80% | Keep the small leaf surface |
| Large rock | 12,680 | 6,340 | 3,170 | 50.00% | Opaque reference, shared by several finishes |
| Scarlet Hollow | 16,889 | — | — | 0% | Full-detail landmark control at travel |

All nine remain above their [catalog travel goals](geometry-targets-2026-12-19.csv) at 1440p.
Flag them for the source pass in step 5. Prioritize Tumble Snare and the tree groups. Tumble
Snare alone costs 305,255 bytes of additional index data for little travel benefit. The eight
compressed resources together occupy 1,444,764 bytes. Reconsider them against loading and memory
costs before wider adoption.

## Visual checks

A trial with only local bias cut holes in crowns. For example, Pine Gate at 16 m in the centered
1440p view dropped to 13,072 triangles but left 592 mask pixels beyond one pixel of the other
outline. The reviewed buffers retained 21,659 triangles there with no such pixels. The
[authoring and selection rules](../technical/geometry.md#map-pilot-levels) explain how the
renderer retains the original geometry for close inspection.

[162 simultaneous comparisons](geometry-lod-2026-12-19/pilots.csv) used one live copy per model,
yaw offsets −45°, 0° and +45°, at 6, 16 and 40 m, at both native resolutions. The reference
viewport forced LOD0. Both used the same batch, transform, materials, animation time and fitted
bounds. The check compares both directions of the alpha mask at 0.5, including holes, against
the same pixel and its four direct neighbours. All 54 close cases matched full triangles and
coverage exactly. No travel or overview mask pixel exceeded one pixel of deviation. This test
does not measure lighting differences or temporal popping.

Across these centered views, compared with forced full detail, travel and overview totals fell
18.63% and 23.15% at 1440p and 22.70% and 33.82% at 1080p. These totals use a different camera
for each asset. The first checkpoint uses only the fixed grove table above. At 154.2 px the
centered Spruce Bowl kept full detail, while the sparse grove selected its first reduction.
The screen bands are approximate. The 32 × 32 group bounds still determine when a batch can
switch. Test grouping in step 3 and transition stability in step 4.

Reviewed the full grove, fog edge, chest, guard, silhouettes and editor placement alongside the
[six reference cameras](geometry-lod-2026-12-19/references.csv). The controls were readable
throughout the grove checks. The gameplay and editor reference cameras serve as visual checks only.

## Frame cost

Use the [paired command](../technical/geometry-plan.md#step-2--screen-space-adaptive-lod--critical)
with a debug build. A foliage shader refactor since step 1 changed an input hash. Each paired
launch used the same current shader, machine and settings. Godot 4.8 .NET ran Forward+ on a Radeon RX 7900 XT and Ryzen 7 7700X. The control runs used
`--geometry-imported-lods` and reproduced every original surface count in the three scoring
views. See [input fingerprints](geometry-lod-2026-12-19/inputs.csv) and
[27 timing runs](geometry-lod-2026-12-19/timings.csv).

Each row summarizes three launches. We alternated which configuration ran first in successive
rounds. After the camera settled, each launch warmed for 120 frames and timed 240 frames without
readbacks. CPU, GPU and frame cells give the medians of the runs' p50 / p95 in milliseconds.
Ranges show the observed p95 spread. Memory is the highest sampled video allocation. First map
is median engine time in milliseconds to a drawn map with camera and objects.

| View | Levels | Frame | Frame p95 range | Render CPU | GPU | GPU p95 range | Peak MiB | First map |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Sparse | Original | 3.54 / 3.77 | 3.69–4.28 | 0.64 / 0.86 | 3.36 / 3.50 | 3.46–3.60 | 607.8 | 2191 |
| Sparse | Adaptive | 3.51 / 3.78 | 3.66–3.91 | 0.53 / 0.69 | 3.32 / 3.47 | 3.46–3.49 | 615.2 | 1985 |
| Crowded | Original | 3.89 / 4.03 | 4.01–4.23 | 0.69 / 1.10 | 3.70 / 3.86 | 3.81–3.89 | 608.7 | 1994 |
| Crowded | Adaptive | 3.77 / 4.42 | 3.92–5.53 | 0.56 / 0.82 | 3.61 / 4.19 | 3.75–5.10 | 612.2 | 1999 |
| Fog | Original | 3.48 / 3.61 | 3.59–3.72 | 0.47 / 0.66 | 3.32 / 3.44 | 3.43–3.48 | 613.7 | 1960 |
| Fog | Adaptive | 3.44 / 3.60 | 3.54–3.96 | 0.46 / 0.60 | 3.29 / 3.39 | 3.38–3.39 | 605.2 | 1981 |
| Default | Adaptive | 2.65 / 2.79 | 2.78–2.88 | 0.48 / 0.68 | 2.50 / 2.62 | 2.62–2.65 | 511.6 | 1930 |
| Medium | Adaptive | 3.14 / 3.30 | 3.28–3.45 | 0.47 / 0.68 | 2.99 / 3.12 | 3.12–3.16 | 533.2 | 1932 |
| Low | Adaptive | 1.89 / 2.06 | 2.02–2.09 | 0.38 / 0.46 | 1.76 / 1.89 | 1.89–1.91 | 445.8 | 2011 |

The first three crowded runs had a higher median p95 frame time with adaptive LOD, including
one 5.53 ms result. The [three additional pairs](geometry-lod-2026-12-19/crowded-repeat.csv)
reversed that result (4.02 → 3.93 ms). Across all six crowded pairs, the median frame interval
went from 3.86 to 3.76 ms, the median GPU time from 3.70 to 3.60 ms and the median of frame p95
from 4.03 to 3.93 ms. The two configurations drew 517 calls in the median crowded frame.
Treat the frame-time benefit as small and hardware-specific. The reduction in triangle submissions
was consistent across captures. Test a lower-end GPU and larger maps before expanding coverage.
