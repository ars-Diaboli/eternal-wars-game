# Nature and scenery baseline · 19 December 2026

[Step 1](../technical/geometry-plan.md#step-1--establish-the-comparison-set) fixes a comparison for
future changes to the nine pilot meshes. All three 1440p High views selected LOD0 on **every pilot
surface**, including the farther copies. The three tree lines alone cost 89,978 triangles per set.
Check those first in step 2. No gain in frame time or geometry is claimed here.

## Travel submissions

[Counts](geometry-grove-2026-12-19/families.csv) cover the pilot families only. A copy counts whenever its batch draws, even where another
surface or fog hides some pixels. Each shadow cascade counts separately.

| View | Copies | Nature obstacles | Scenery | Visible triangles | Visible draws | Shadow triangles | Shadow draws |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Sparse | 9 | 119,970 | 57,438 | 177,408 | 16 | 354,816 | 32 |
| Crowded | 36 | 479,880 | 229,752 | 709,632 | 32 | 1,419,264 | 64 |
| Partial fog | 13 | 195,036 | 70,118 | 265,154 | 24 | 530,308 | 48 |
| **1440p High total** | **58** | **794,886** | **357,308** | **1,152,194** | **72** | **2,304,388** | **144** |
| Crowded, default 1080p High | 36 | 479,880 | 223,412 | 703,292 | 32 | 1,406,584 | 64 |
| Crowded, 1440p Medium | 36 | 479,880 | 229,752 | 709,632 | 32 | 1,419,264 | 64 |
| Crowded, 1440p Low | 36 | 479,880 | 229,752 | 709,632 | 32 | 709,632 | 32 |

The last three rows are cross-checks. Medium and Low request light textures where available. Low
renders 3D at 1920 × 1080 inside a 2560 × 1440 viewport. In native 1080p High, one large rock
selected 6,340 triangles instead of 12,680. Low kept that rock at full detail. A matching internal
pixel count alone does not guarantee matching LOD selection.

The imp and chest stayed visible beside the hero in the reviewed frames. These two controls add
30,646 visible triangles and six draws per view. Scarlet Hollow stays **inside** the scenery total
as the full-detail landmark. Rust Window has no imported reduction. The [isolated check](geometry-grove-2026-12-19/levels.csv) at 6, 16
and 40 metres is diagnostic. For example, the isolated imp used 5,054 triangles at travel while
the grove drew 20,216. Use the actual scene for decisions.

## What was measured

- [Fixture](../../tools/smoke/geometry-grove.ewmap.json) on a 64 × 36 map, seed 42, player 1,
  travel distance 16 m, vertical field of view 75°, camera at (31, 14.43074, 22.91041).
  All nine models have copies either side of x = 32. The sparse view keeps the same terrain,
  two controls and scenery IDs 11–19. The crowded view reveals all four sets. Partial fog uses
  the crowded map with ordinary player vision. Check both the picture and the submitted instances.
- [Runner](../../tools/geometry-baseline.ps1), Godot 4.8 .NET `6b1d9928d`, Vulkan 1.4.359 Forward+,
  Radeon RX 7900 XT, Ryzen 7 7700X, Windows, windowed, audio disabled. The
  [input hashes](geometry-grove-2026-12-19/inputs.csv) cover the maps, app settings, selected shaders,
  pilot and control GLBs, available light versions, import settings and game scene imports.
  The runner checks them again after timing. Imported binaries can differ across machines.
- [Surface measurements](geometry-grove-2026-12-19/batches.csv) include both controls. In each
  capture the [probe](../../tools/geometry-grove.gd) saves the intact frame, pauses simulation,
  hides the measured batches and restores one surface at a time with the same bounds, materials
  and transforms. The sum of the raw deltas must equal the intact scene minus its background
  for visible and shadow primitives and draws. Restoration must reproduce the intact counters.
  Batch numbers index the transform groups in each run's `view.json`, starting at one.
- [Godot's Forward+ counting code](https://github.com/godotengine/godot/blob/6b1d9928d/servers/rendering/renderer_rd/forward_clustered/render_forward_clustered.cpp#L1019-L1043)
  counts one copy on the imported LOD path and all copies on the other path. For each visible
  triangle list the probe matches the counter to an index-buffer length, then records
  `indices / 3 × instances`. In the crowded High view the uncorrected 378,814 would miss 330,818
  triangles. For shadows the correction applies to the sum over cascades. Revalidate this logic
  on any engine upgrade. These are renderer submissions derived from counter deltas.
- **Depth is inferred.** GPU profiles confirm the prepass. The opaque and alpha-scissor pilots use
  the [same render list for depth](https://github.com/godotengine/godot/blob/6b1d9928d/servers/rendering/renderer_rd/forward_clustered/render_forward_clustered.cpp#L1997).
  The inferred depth counts equal visible counts here. Godot supplies no independent depth triangle
  counter. A direct GPU draw capture is still needed for a depth-specific claim, a changed pass
  structure or unfamiliar materials. Do not combine passes for the visible target.

## Repeatability

The [six existing camera checks](geometry-targets-2026-12-19.md#whole-scene-checks) serve as visual
and source-geometry references. Their LOD0 projections and sub-2 px² counts matched the review.
The runner compares [camera transforms, projected counts and separate 3D counters](geometry-grove-2026-12-19/references.csv) on repeat.
Whole-frame totals include the interface and can vary. Editor nature drew 622 calls versus 602 in the review, with the terrain palette visible. These views have no pilot-specific timing
or reduction claims.

## Whole-game timings

Each cell gives the median of three independent launch results unless marked as a range or peak.
Frame, CPU and GPU columns show p50 / p95 in milliseconds. Ranges give the three runs' lowest
and highest p95. Draws cover the entire game frame. Memory is the highest observed video
allocation over the samples. First map measures milliseconds from Godot's clock start until
the first drawn frame with the map objects and camera. Imports and the shader cache were warm.

| View | Frame | Frame p95 range | Render CPU | GPU | GPU p95 range | Draws | Peak MiB | First map |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Sparse | 3.49 / 4.65 | 4.62–4.65 | 0.53 / 0.74 | 3.34 / 4.15 | 4.15–4.18 | 482 | 608.7 | 1927 |
| Crowded | 3.84 / 5.25 | 4.95–5.33 | 0.55 / 0.74 | 3.69 / 4.51 | 4.50–4.80 | 517 | 607.7 | 1918 |
| Fog | 3.45 / 4.56 | 4.54–4.58 | 0.47 / 0.63 | 3.30 / 4.12 | 4.11–4.12 | 387 | 609.7 | 1922 |
| Default | 2.72 / 3.84 | 3.81–3.85 | 0.51 / 0.67 | 2.58 / 3.37 | 3.02–3.41 | 517 | 518.1 | 1947 |
| Medium | 3.17 / 4.30 | 4.29–4.32 | 0.48 / 0.67 | 3.02 / 3.81 | 3.80–3.85 | 516 | 532.5 | 1922 |
| Low | 1.93 / 2.62 | 2.62–2.97 | 0.36 / 0.46 | 1.80 / 2.15 | 2.01–2.18 | 442 | 442.3 | 1936 |

[All 18 runs](geometry-grove-2026-12-19/timings.csv) used vsync off, without fixed FPS, image
readbacks or batch isolation. Wait for the travel pose, warm up for 120 more frames and record
240 frame intervals per launch. Percentiles use nearest rank. CPU includes viewport rendering
and frame setup. GPU uses the viewport timer. These stages overlap and their times cannot be
added to obtain the frame interval. Treat differences within run-to-run variation as inconclusive.
This desktop measurement establishes a comparison for the grove only.

## Repeating the comparison

Follow the [run command](../technical/geometry-plan.md#step-1--establish-the-comparison-set) in a
fresh directory for each candidate. Keep the two captures per view. Compare `inputs.csv`,
`levels.csv`, `references-a.csv`, `families.csv`, `batches.csv` and `timings.csv`. Inspect the PNGs
for camera motion, overlays, blocked controls and changes at the fog edge. The detailed frame
samples, logs and images stay in the ignored output directory. Review before comparing times.
Source asset edits require regenerating the audit input before measuring new index counts.
