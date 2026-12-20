# Editor painting and scenery texture checks · 20 December 2026

The [combined rollout](geometry-rollout-2026-12-19.md) remains on hold. The editor runs
below clear the local budgets. The 30% geometry checkpoint, foliage reference review
and lower-end hardware checks remain open.

## Large-map editor

Windows, Godot 4.8 .NET, Forward+ Vulkan, Radeon RX 7900 XT. Use
[`perf-editor.ps1`](../../tools/perf-editor.ps1) with the same two-level seed 1 v40 maps,
the same profile and three runs per map. Each run paints for 300 frames. Other development
work was active. Treat the single control as diagnostic and repeat on idle hardware before
attributing a speedup. The control includes the opening work from ADR-670.

| Map | Control paint | Open, seconds | Paint, fps | Paint p95, ms | Worst validation frame, ms |
| --- | ---: | --- | --- | --- | ---: |
| Normal 256² | 67.2 | 2.556 / 0.898 / 2.650 | 69.0 / 69.7 / 69.2 | 23.9 / 23.8 / 23.5 | 33.9 |
| Dense 192² | 58.1 | 1.117 / 2.507 / 1.462 | 63.9 / 61.3 / 63.7 | 27.7 / 28.1 / 28.1 | 21.6 |

The terrain cache retains world heights including road and river cuts. Ground and paths
share the affected chunk list, and path strips away from the edit keep their meshes.
Object levelling scans occupied cells without constructing a sequence for each footprint.
All six reports passed their existing budgets. Paint p95 still exceeds 16.7 ms. The
worst deferred steps were 123 ms normal and 216 ms dense. Both separate `-OpeningInput`
runs passed pan, zoom, level switching, deferred painting, terrain texel and undo checks.

Earlier integrated Radeon runs on this machine measured only 9.1 / 5.2 fps idle and
8.9 / 5.2 fps painting on the normal / dense maps. Idle GPU time alone was 108.6 / 192.8 ms.
Those are pre-change observations. Profile the renderer and repeat on lower-end hardware
before treating the editor budgets as portable.

## Scenery LOD and texture sampling

The [pilot probe](../../tools/geometry-pilots.gd) uses the sparse grove and the High
graphics preset. Run it through [the geometry procedure](../technical/geometry-plan.md#step-11--texture-resolution-by-mesh-lod).

- High originally drew the wrong index buffer in 40 of 80 checks while the requested
  texture cap was correct. With the projection multiplier also applied to Godot's mesh
  bias, all 240 game-viewport checks passed across High, Medium and Low on each
  adapter, the RX 7900 XT and integrated Radeon. These are selection checks.
  Only the discrete GPU ran the remaining comparisons below.
- All 1,152 perspective, scaled and orthographic transition samples matched both the
  expected triangle count and per-batch texture limit. The switch images hold the
  previous bias and its texture limit together.
- All 18 colour-coded albedo checks passed on the production static scenery shader.
  Three simultaneous draws share one material. A magnified 1024 px source sampled
  mips 0 / 1 / 2, a 512 px source sampled 0 / 0 / 1 and a 256 px source sampled 0 / 0 / 0.
  At a native footprint of mip 4, every draw retained mip 4. This test measures
  sampling only. It provides no evidence of reduced residency or a net GPU saving.
- All 162 poses and 32 switch pairs passed silhouette tolerances. The exact
  [frozen pose](geometry-rock-2026-12-19/pilots.csv) and
  [switch](geometry-rock-2026-12-19/switches.csv) records differ in 50 and 12 rows
  respectively, confined to Pine Gate, Spruce Bowl and Stormfall. Two consecutive
  comparisons reproduced the same masks. Keep the original references and investigate
  foliage coverage before expanding the pilot.
- Reviewed the game nature and full/light grove cameras, editor nature and shores,
  and isolated transition pairs. Dedicated winter coverage, moving transitions and
  GPU costs across hardware still need review.
