# Vegetation and pickup LOD review · 20 December 2026

The [map selector](../technical/geometry.md#map-pilot-levels) covers 685 meshes with this
extension to the [obstacle and scenery catalog](geometry-catalog-2026-12-20.md).
The pickup group follows the survey. It includes resource piles, loot, chests, Pandora’s box
and four magi eyes. Artifacts, site buildings and guards retain their own rendering paths.

## Coverage

[Fixed-level counts](geometry-woodland-2026-12-20/levels.csv) count each unscaled mesh once.
The source GLBs, light copies, vertex attributes, collision and map definitions are unchanged.
All three apps verified the imported full and light geometry and the paired shadow indices.

| Family | Meshes | Full | Medium | Low |
|---|---:|---:|---:|---:|
| Trees | 53 | 334,342 | 319,967 | 311,765 |
| Dead trees | 17 | 85,894 | 83,382 | 78,926 |
| Shrubs | 12 | 47,160 | 46,877 | 45,745 |
| Pickups | 17 | 59,261 | 48,177 | 39,525 |
| Total | 99 | 526,657 | 498,403 | 475,961 |

All 99 meshes have a reduction. Sixty-nine have two. Crooked Juniper and Storm Pine keep full
geometry until the far switch. Another 28 retain the medium geometry on the far switch.
The 1024, 512 and 256 px sampling limits still follow the selected level, bounded by the
loaded texture set. Purely procedural effects such as gold reflections have no texture to reduce.
Keeping the original leaf cards and rejecting branch cuts that break the silhouette limits
vegetation savings well below the [nominal estimates](geometry-targets-2026-12-19.md).

## Game camera

Run `tools/geometry-baseline.ps1 -WoodlandSample` with a fresh output directory. The live sample
uses Scots pine, pedunculate oak, charred oak, common barberry, a chest, gold, lumber, ore and
mercury. [Matched masks](geometry-woodland-2026-12-20/pilots.csv) cover 6, 16 and 40 m,
three yaw angles and 1080p and 1440p. Small objects can already select a reduced level at 6 m.
The probe keeps the shrub visible at 40 m for comparison. All 162 views stayed within one
pixel of the full-detail outline. At 1440p and 16 m the nine models submitted 35,070 triangles
against 46,634 at full detail for the forward view.

All [1,296 transition checks](geometry-woodland-2026-12-20/transitions.csv) and
[270 saved-distance checks](geometry-woodland-2026-12-20/quality.csv) matched actual
triangle counts and shader limits. The [36 switch pairs](geometry-woodland-2026-12-20/switches.csv)
stayed within one pixel in both directions. The [18 coloured mip checks](geometry-woodland-2026-12-20/mips.csv)
verified the shared sampling function. The earlier nine-model catalog sample also passed.

## Dense editor view

At 1600 × 900 on the RX 7900 XT, the editor opened the dense 192² seed 1 map at its initial
camera. With eight identical subalpine firs and the same rendered pixels, Godot 4.8 reported
5,176 leaf triangles with imported levels and 41,408 without them. The 5,176 count is for
a single crown. Thus a change in which surfaces carry LODs can move the raw counter in the
opposite direction to actual work.

The [instance probe](../../tools/geometry-instances.gd) measured
[imported](geometry-woodland-2026-12-20/imported-baseline.csv) and
[adaptive](geometry-woodland-2026-12-20/candidate.csv) geometry. The table multiplies each
isolated single-instance draw by the submitted copy count. It compares only matching populations.

| Family | Copies | Imported | Adaptive | Reduction |
|---|---:|---:|---:|---:|
| Trees | 234 | 1,726,940 | 1,663,591 | 3.7% |
| Dead trees | 27 | 157,693 | 147,133 | 6.7% |
| Shrubs | 114 | 466,872 | 448,800 | 3.9% |
| Pickups | 39 | 205,830 | 102,406 | 50.2% |
| Total | 414 | 2,557,335 | 2,361,930 | 7.6% |

Two additional imported batches, a corpse and a wagon, fell outside the fitted view.
Including their 10,386 triangles gives an 8.0% combined reduction. In this view ore increased
from 8,520 to 8,688 triangles over eight copies. Gold decreased from 111,408 to 32,956 over eleven.
The result applies to this camera and these families.

## Performance checks

Three 1920 × 1080 normal-sight runs per GPU on the dense map passed the required game budgets.
The RX 7900 XT on High averaged 629–728 FPS panning. The integrated Zen 4 Radeon on Low
averaged 43.9–44.5 FPS panning and 31.2–33.9 FPS after handovers. Its pan p95 reached 42.1 ms.
The editor used an optimized build and the same dense fixture. One stroke on each tier met
the required budgets, with mean painting rates of 117.1 FPS on High and 124.8 FPS on Medium.
The advisory target is 120 FPS. High used 1,800 MB and Medium used 1,010 MB after painting.
These spot checks on a shared machine do not establish an FPS improvement.
