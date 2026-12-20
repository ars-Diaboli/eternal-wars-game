# Outline protection and editor culling · 20 December 2026

**Triangle checkpoint passed. Keep the pilot limited.** Godot 4.8 .NET, Forward+ Vulkan.
The [fixed travel cameras](geometry-grove-2026-12-19.md) use 2560 × 1440 High, seed 42.
Both local GPUs submitted the same geometry. The editor still needs lower-end performance work.

## Submitted triangles

| Family | Original | Previous pilot | Revised pilot | Saved vs original |
| --- | ---: | ---: | ---: | ---: |
| Nature obstacles | 794,886 | 665,821 | 595,167 | 25.13% |
| Scenery | 357,308 | 228,294 | 210,150 | 41.19% |
| Combined | 1,152,194 | 894,115 | 805,317 | 30.11% |

The [six scored rows](geometry-outlines-2026-12-20/checkpoint.csv) clear the 806,535 limit
by 1,218 triangles. The [RX 7900 XT surface counts](geometry-outlines-2026-12-20/batches.csv)
and [integrated Radeon counts](geometry-outlines-2026-12-20/integrated.csv) match on the three
fixed views, including the chest and guard. The two families still take 72 visible draws.
Shadow submissions total 1,610,634. Depth, shadows and decorative cover are excluded from
the score. The live imported control already uses the reduced boulder and therefore differs
from the original reference. See the [family totals](geometry-outlines-2026-12-20/families.csv).

## Image review

1. Isolate the material change on the previous geometry. Removing the mip limit alone left
   50 pose and 12 switch records different on Pine Gate, Spruce Bowl and Stormfall.
   Matching the imported linear mipmap sampler restored every original record with the
   limit enabled. The original 0.38 alpha threshold and leaf cards remain intact.
2. Reduce opaque surfaces only. The first trial failed all five obstacles. The second still
   lost single pixels beyond tolerance on three. The accepted trial protects silhouette and
   hole boundaries from overhead and eight or twelve azimuths at 26.5° from vertical.
   Five obstacle and two stone landmark resources changed. LOD0, bark, cutouts, boulder
   and Scarlet Hollow are unchanged. Some small interior details disappear at distance.
   The sampled outlines offer no guarantee at every possible orientation.
3. Check all [162 poses](geometry-outlines-2026-12-20/pilots.csv) against original full
   coverage and review [32 switch pairs](geometry-outlines-2026-12-20/switches.csv).
   No close-up mask changed, no travel sample exceeded 1 px, and the near and far switches
   met 2 px and 1 px respectively. Inspected full and reduced pairs, the arch and branches,
   conifer gaps, flowers, the crowded grove, light textures and fog. Both trial and installed
   resources reproduced the same measurements. The rollout script requires a complete
   reviewed pair of reports and the original full-detail coverage at every camera.
4. The selective ordering pass changed 14 main or shadow buffers across five models. Both
   texture tiers passed the import checks. At 6, 16 and 40 m, the [ordering comparison](geometry-outlines-2026-12-20/order-pixels.csv)
   found no scene pixel differing by more than two channel units outside the FPS readout.

## Timing

Three alternating warm pairs on the RX 7900 XT, 240 frames per run. Median of run
percentiles in milliseconds. Other sessions used this computer during verification.
Treat the small differences as inconclusive. The [raw samples](geometry-outlines-2026-12-20/timings.csv)
and [summary](geometry-outlines-2026-12-20/performance.csv) include CPU, GPU and memory.

| View | Imported frame p50 / p95 | Pilot frame p50 / p95 | Imported GPU p95 | Pilot GPU p95 |
| --- | ---: | ---: | ---: | ---: |
| Sparse | 3.453 / 3.734 | 3.431 / 3.679 | 3.485 | 3.459 |
| Crowded | 3.837 / 4.091 | 3.833 / 4.039 | 3.903 | 3.848 |

Use the [regeneration procedure](../technical/geometry.md#regenerate-the-pilot-buffers)
and [paired rollout checks](../technical/geometry-plan.md#step-10--verify-and-roll-out-by-family).
The trial used Python 3.13, NumPy 2.3.4, Pillow 13.0.0, SciPy 1.18.1 and Blender 5.3's
`meshoptimizer.dll`. Repeat timing on idle representative hardware before expansion.

## Editor

The editor uses 8 × 8 tile regions for eligible interactables, 32 × 32 for start-zone
plates, and conservative bounds for animation. Opaque dock interiors write depth in
Forward+ without moving the editor camera or reducing resolution. Atmosphere previews
skip the mask. The [dock probe](../../tools/geometry-docks.gd) compares exact pixels
with the mesh present, removed and restored. Check the submission counters as well as
the image so a missing mask cannot yield a false pass.

```powershell
$out = (New-Item .shots/dock-check -ItemType Directory).FullName
& $env:GODOT --path src/Apps/EternalWars.MapEditor --script "$PWD/tools/geometry-docks.gd" --audio-driver Dummy --fixed-fps 10 --disable-vsync --quit-after 80 -- "--map=$PWD/tools/smoke/shores.ewmap.json" "--geometry-dir=$out" "--settings=$out/settings.json"
```

Use a fresh output directory for each map. Add `--geometry-preview` for the atmosphere
map. For timing use `tools/perf-editor.ps1 -GpuIndex 1` after confirming the adapter
index in the log. Keep the standard 3 s opening, 60 fps paint and 50 ms validation budgets.

## Editor measurements

Both adapters ran the shipped two-level, seed 1 v40 maps with full textures and 300
paint frames per run. Use the same profile when comparing. The integrated comparison
uses one run per map and the [earlier controls](geometry-followup-2026-12-20.md).
It includes the ground cache as well as the new culling. Timings are diagnostic.

| Integrated Radeon | Normal 256², earlier → current | Dense 192², earlier → current |
| --- | ---: | ---: |
| Open, seconds | 2.478 → 1.304 | 2.938 → 1.321 |
| Idle draw calls | 2,233 → 1,737 | 2,336 → 1,844 |
| Idle primitives | 4,209,500 → 1,738,791 | 5,472,959 → 3,084,696 |
| Idle video memory, MB | 1,675 → 1,679 | 1,804 → 1,814 |
| Paint, fps | 8.9 → 13.2 | 5.2 → 6.2 |
| Paint GPU mean, ms | 111.0 → 74.4 | 192.6 → 160.5 |
| Paint frame p95, ms | 132.8 → 100.6 | 214.5 → 189.5 |
| Worst validation frame, ms | 115.9 → 80.1 | 192.3 → 163.2 |

The integrated GPU still misses both painting and validation budgets. CPU render
submission averaged 3.3 and 3.5 ms. The reduced submissions trade more live batches
for fewer rendered objects. Next isolate terrain shading and dense scenery separately
on this adapter. A faster open or smaller primitive count alone cannot clear the gate.

The mask produced identical frames when enabled, removed and restored across nature,
shores and panel layouts. Atmosphere preview correctly skipped the mask. Rechecked
nature, shores and atmosphere after extracting the same shader into a shared resource.
Inspected the side bars, 150% layout, shore, nature and atmosphere smoke frames.

The RX 7900 XT initially painted at 51.6 and 55.3 fps. Three more runs per map on
the rebuilt editor gave the results below. This machine had other development work
in progress. The earlier series passed all six checks. Recheck painting on an idle
machine before attributing the difference to an individual change.

| RX 7900 XT | Open, seconds | Paint, fps | Paint p95, ms | Worst validation frame, ms |
| --- | --- | --- | --- | ---: |
| Normal 256² | 2.658 / 1.124 / 2.397 | 62.5 / 46.1 / 45.2 | 27.4 / 37.8 / 38.4 | 45.2 |
| Dense 192² | 1.012 / 1.059 / 0.985 | 56.5 / 60.7 / 56.6 | 30.3 / 29.4 / 32.2 | 29.6 |

Keep the pilot limited. Interactive editing still misses 60 fps in repeated tests.
