# Scenery variation and distance measurements

[Phase 5](master-material-library-plan.md#5-add-variation-and-distance-optimizations-only-where-measured) · ADR-588 · 17 December 2026

**Decision** — Keep the fitted scenery bounds, smaller instance buffers, zoom-dependent sun range
and subtle variation. The game passed all eight runs. The editor opening slowdown did not repeat
against the restored control. These measurements cover the 36 m trial. The
[production comparison](material-closeout.md) covers the selected 32 m range at default zoom.

## What changes in play

- Trees, dead trees and shrubs use sample 13 of the existing tile, level and slot hash for a
  0.95–1.05 linear multiplier. Facing, species, position, size, silhouettes and gameplay stay fixed.
  Each part gets the same RGB and alpha 1 in the existing 16-float instance. Vertex-tinted materials
  multiply it into their authored shading. Untinted surfaces retain their finish. The wind shader
  keeps its position-based phase. No new shader path, per-tree resource, RNG draw or save data.
- The 32 × 32 tile keys still decide which parts can draw together. On each dirty upload a scenery
  batch fits its bounds to the transformed live parts, ignoring zeroed holes. The horizontal margin
  covers maximum gust displacement at the placed height. Recheck this bound if wind presets or the
  bend formula change. Other objects and moving effects retain region bounds. Buffers grow from one
  slot by doubling. Empty batches submit zero visible instances.
- In this trial, the four strategy camera shadow cascades covered 2.25 times focus distance with a 24 m floor
  and the preset ceiling. That gives 24, 36 and 90 m at the 6, 16 and 40 m views. Reapply on zoom
  and graphics changes. Low keeps its two cascades and the editor keeps its own light.

## Measurements

Godot 4.8 .NET, Forward+ Vulkan, Radeon RX 7900 XT. Same imported copy of the working tree at
`d60faa9a` with the finish pilots and modeled pickups in both builds. Same seed 1 maps and default
probe window and settings, High in Game. Run `tools/perf-game.ps1` and `tools/perf-editor.ps1`
serially with `-NoBuild -Runs 4 -Map <file> -Out <fresh directory>`. Maps are
`.perf/materials/normal/generated-256-seed1-v34.ewmap.json` and
`.perf/materials/dense/ffa-8-192-dense-seed1-v34.ewmap.json`. Reports are under
`.perf/materials/range/{before,after}-{game,editor}-{normal,dense}`. Record run one separately.
The warm numbers are medians of runs 2–4. A first launch can still use the OS and shader caches.

| View | Idle draws | Idle primitives | Shadow draws / primitives | Idle GPU ms | Video MB | Nodes / object batches |
|---|---:|---:|---:|---:|---:|---:|
| Game normal | 535 → 425 | 1,469,337 → 960,174 | 275 / 814,167 → 155 / 370,759 | 1.5 → 1.4 | 762 → 766 | 9,986 / 27 |
| Game dense | 867 → 653 | 2,981,982 → 1,953,861 | 517 / 2,066,156 → 302 / 1,043,499 | 1.7 → 1.6 | 781 → 772 | 7,648 / 81 |
| Editor normal | 2,322 → 1,256 | 8,586,204 → 3,774,528 | off | 3.3 → 2.1 | 1,742 → 1,708 | 17,842 / 8,703 |
| Editor dense | 2,445 → 1,307 | 10,260,740 → 4,370,989 | off | 5.5 → 2.5 | 1,811 → 1,789 | 12,254 / 6,854 |

| View | First start/open ms | Warm ms | Idle fps | Pan or paint fps | Pan or paint p95 ms | Worst switch ms | Runs missing a budget |
|---|---:|---:|---:|---:|---:|---:|---:|
| Game normal | 4,020 → 4,854 | 3,936 → 4,672 | 501 → 517 | 635 → 581 | 1.7 → 2.1 | 220 → 267 | 0 → 0 |
| Game dense | 3,963 → 4,345 | 4,026 → 4,218 | 458 → 515 | 608 → 560 | 1.8 → 2.4 | 225 → 281 | 4 → 0 |
| Editor normal | 3,049 → 3,704 | 3,066 → 3,532 | 273 → 392 | 74 → 77 | 23.1 → 22.9 | 73 → 98 | 3 → 4 |
| Editor dense | 2,755 → 2,966 | 2,750 → 3,153 | 171 → 322 | 77 → 77 | 22.9 → 22.6 | 54 → 65 | 1 → 2 |

The normal and dense game pan peaks fell to 965,622 and 1,953,861 primitives respectively.
Idle and pan are the budgeted views. Video usage after switching players can still exceed 800 MB.
The editor misses were all opens over 3,000 ms. Validation copies stayed below 50 ms.
The worst paint frame medians rose from 60 to 80 ms and 63 to 71 ms. Do not treat fewer
submissions as a general speedup. No models, maps, textures, LOD levels or import settings changed.
Video figures cover the renderer as a whole. No package size or texture residency savings are claimed.

To investigate the slower starts and pans, restore the original batches, dressing and sun range
in the disposable copy, time the normal map twice, then restore the candidate and repeat.
In this second comparison (`control-*` and `repeat-*`), the editor opened in 3,118 and 3,326 ms
before and 2,859 ms both times after. Game starts were 4,040 and 4,044 ms before and 3,917 and
3,970 ms after. Pan p95 was 1.8 ms before and 1.7 ms after. The initial slowdown did not repeat.
Keep the original misses in the record and investigate opening time separately.

## Isolating the work

Run `tools/material-probe/range.ps1 -CopyRoot <imported copy> -Godot <console> -Map <file> -Out <fresh directory>`.
This instrumented run temporarily holds the performance probes at idle. Read the `RANGE` lines
only. The normal probe reports from these runs include artificial delays. For the small grove use
`tools/smoke/material-grove.ewmap.json` with `-Apps game`. Its editor paint stroke does not reliably
trigger the Problems panel, so use the generated maps for editor timing.

- The original dense game start had 81 object batches and no cutout crown batch. Suppressing
  object shadows alone removed 1,748,408 submitted primitives. With fitted scenery bounds the
  game still drew 2.61 million. At the same camera, sun ranges of 50, 40, 36 and 32 m drew
  2.10, 2.02, 1.95 and 1.86 million. Keep the longest tested range under the two-million gate.
  Even a global object LOD bias of 0.125 still drew 2.24 million at the original sun distance.
- In the dense editor, the original 355 cutout batches among 3,592 visible-tree object nodes
  contributed 366 draws and 975,868 primitives. Disabling mesh LODs raised total primitives
  from 10.26 to 38.64 million. Imported crown mesh surfaces already had one to five LODs.
- On the fixed grove, eight of 17 object batches included cutout foliage. With fitted bounds
  and the original sun, removing those shadows saved 48 shadow draws and 100,212 shadow
  primitives. GPU medians were 1.01 ms with them and 1.04 ms without. Removing the whole
  crown batches changed overdraw debug image mean RGB from 51.33 to 50.13 on a 0–255 scale.
  This proxy includes other surfaces in those meshes and cannot count fragment invocations.
  Retain existing projected-size LODs, cutouts, casters and region size. There is no measured
  case here for impostors or extra atlas residency.

## Review and rollback

Use `tools/material-probe/run.ps1 -Rendered` on an isolated imported copy to check the uploaded
colours, growth, slot reuse, hidden bounds, mirrored scale and wind margin in both apps. The same
probe checks both texture tiers and load orders. Use `tools/smoke-godot.ps1 -Seed 1 -Jobs 1 -Png`
for the camera review. Local captures are in `.shots/material-range/`. Rebuild its offline
comparison with `python tools/material-sheets.py --range before after review.html` using the
two capture directories as inputs. Use the same `game-material-grove` and
`game-material-grove-light` frame numbers in each directory.

The primary smoke run passed 17 of 18 scenarios. The additional sweep and atmosphere checks
passed. The refog script initially stayed on the setup screen. Its corrected run in `refog/`
checks that the turn controls appear, giving 20 distinct passing scenarios overall.
Both rendered and headless material probes passed all 12 tier and order checks apiece.
The short headless Game run again logged two audio objects at shutdown (`AudioStreamWAV`
and `AudioStreamPlaybackWAV`), also present in the Phase 4 log. Rendered runs were clear
of this warning. The solution passed 5,068 tests, 112 guard checks and 10 pipeline tests.
The texture sets were current. No release export was measured for this renderer-only change.

- Grove frames 10, 21, 28, 41 and 51 show the normal view, close view, both rotation limits
  and pan on High and Low. The trees at (7, 9) and (12, 11) use multipliers 0.951 and 1.042.
  The lighter and darker foliage remains within the same palette. The mine, rider, guard,
  road and chest remain distinguishable. The pine still overlaps the lower hero ring at one limit.
- `extra/game-material-range` steps from 6 to 40 m with atmosphere off. No obvious batch
  disappearance or detached shadow was visible in the reviewed frames. Check `game-atmosphere`
  for moving shadows and `refog/game-fog-memory` frames 41, 165 and 199 for remembered guards.
- Compare deadwood, the quarry and the full and light editor previews at frame 21. Pale wood,
  charred branches and living crowns remain distinct. The extreme editor scenery zoom still
  looks through some foliage. Game route and town-route frames show the selected path.
  These checks cover the sampled views and hardware only.

Restore the phase-specific changes in `SceneryDressing`, `SceneryModels`, `MapObjectsView`,
`CellBatch` and `Foliage` together. The sun adjustment can be reverted separately in
`GraphicsLevel`, `GraphicsLevels`, `StrategyCamera` and `AtmosphereView`. Rebuild both apps.
Leave the finish bindings, pickup work and generated-map pins intact.
