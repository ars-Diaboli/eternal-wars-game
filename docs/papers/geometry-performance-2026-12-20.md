# Geometry pilot performance review · 20 December 2026

**Historical benchmark.** The original measurements and rollout decision follow. Use the
[current game profiles](../technical/performance.md#game-timing) for normal sight and dense stress runs.
[Editor painting and animated standby](../technical/performance.md#editor-timing) now have separate
advisory targets (ADR-713, ADR-748, ADR-776).

The [hardware targets](#hardware-targets) below reflect ADR-705. For the later editor FPS decision
and family measurements see the [catalog review](geometry-catalog-2026-12-20.md) (ADR-713). Earlier measurements
use a common 60 FPS threshold and include unsupported editor hardware. Keep the artwork,
object groups, texture residency and import limits (ADR-649, ADR-673, ADR-682).

## What was measured

Godot 4.8 .NET `6b1d9928d`, Windows, Forward+, Ryzen 7 7700X. Adapter 0 is the RX 7900 XT
(Vulkan 1.4.359). Adapter 1 is the integrated Radeon (1.4.315) on the same host. This tests
a much slower GPU with the same CPU. It does not establish a minimum hardware specification.
The probes ran serially on an isolated build from `3ab37fe0` with the timing and editor changes
under review. Other development work was active on the host. Repeat borderline timings on
an idle system before approval. No assets, generation rules or budgets changed.

## Fixed grove

The [combined check](../technical/geometry-plan.md#step-10--verify-and-roll-out-by-family)
on adapter 0 passed `-RequireCheckpoint`, including the two capture passes, reviewed masks,
unchanged chest and guard, and all timing pairs. The [frozen score](geometry-performance-2026-12-20/checkpoint.csv)
uses the original boulder. The live imported control uses the current boulder with imported
levels and full cover. Its total is 1,119,434. The [inputs](geometry-performance-2026-12-20/inputs.csv)
and [per-view counts](geometry-performance-2026-12-20/families.csv) distinguish these baselines.

| High 1440p, three views | Original visible | Pilot visible | Inferred depth | Shadow triangles | Visible / shadow draws |
| --- | ---: | ---: | ---: | ---: | ---: |
| Obstacles | 794,886 | 595,167 | 595,167 | 1,190,334 | 51 / 102 |
| Scenery | 357,308 | 210,150 | 210,150 | 420,300 | 21 / 42 |
| Total | 1,152,194 | 805,317 | 805,317 | 1,610,634 | 72 / 144 |

These are separate passes. The visible reduction is 30.11%. The [three alternating pairs](geometry-performance-2026-12-20/timings.csv)
per view used 240 warmed frames each. The table gives [medians of run percentiles](geometry-performance-2026-12-20/performance.csv)
in milliseconds, imported → pilot.

| View | Frame p50 / p95 | Renderer CPU p50 / p95 | GPU p50 / p95 |
| --- | --- | --- | --- |
| Sparse | 3.478 / 3.761 → 3.489 / 3.756 | 0.749 / 1.239 → 0.845 / 1.435 | 3.306 / 3.472 → 3.298 / 3.460 |
| Crowded | 3.858 / 4.098 → 3.854 / 4.099 | 0.699 / 0.939 → 0.652 / 0.900 | 3.688 / 3.855 → 3.675 / 3.843 |

Frame-time ranges overlap. The lower triangle count produced no clear speedup here.
Whole-frame draw counts stayed at 445 and 482. Peak video memory grew by 9.3 MiB in both
views. Median time to first map moved from 1,779 to 1,928 ms and from 1,784 to 1,917 ms.
An independent [repeat on the final build](geometry-performance-2026-12-20/confirmation.csv)
passed the same check. Input hashes, all family counts and the checkpoint file matched
exactly. Median frame p95 moved from 3.856 to 3.850 ms sparse and 4.143 to 4.211 ms crowded.
The crowded runs overlapped again.

## Graphics presets

The [preset comparison](geometry-performance-2026-12-20/presets.csv) used three runs per tier
and adapter in rotating order. All rendered the same crowded grove at 2560 × 1440 output.
Low rendered the 3D scene at 1920 × 1080. Each timed launch discarded 120 frames before
sampling 240. These are medians of the run percentiles in ms. Compare within this series
because the other timing sessions had different background load.

| Adapter | Graphics | Frame p50 / p95 | Renderer CPU p50 / p95 | GPU p50 / p95 | Peak video, MiB |
| --- | --- | ---: | ---: | ---: | ---: |
| RX | High | 5.96 / 6.95 | 1.05 / 1.34 | 5.57 / 6.12 | 460 |
| RX | Medium | 5.08 / 5.77 | 0.74 / 1.05 | 4.37 / 5.23 | 396 |
| RX | Low | 2.25 / 3.79 | 0.61 / 0.90 | 1.58 / 3.52 | 306 |
| Integrated | High | 200.12 / 213.80 | 1.21 / 1.74 | 198.78 / 211.75 | 461 |
| Integrated | Medium | 158.59 / 162.07 | 1.15 / 1.53 | 157.33 / 160.91 | 396 |
| Integrated | Low | 75.13 / 76.65 | 0.90 / 1.16 | 74.10 / 76.16 | 306 |

Both adapters agreed on all family counts. High and Medium submitted 513,714 visible and
1,027,428 shadow triangles for the two families. Low submitted 471,180 in each pass.
Low also changes lighting, effects, textures and shadow splits, so this comparison cannot
assign its savings to geometry alone. The six camera captures kept the chest and guard
visible. Even Low exceeded 16.67 ms on the integrated GPU.

## Large maps

Both apps opened the same two-level `ffa-8` seed 1 files from generator v40. Normal is
256² with 19,390 objects, dense is 192² with 20,149. The game used normal sight, High
at 1920 × 1080 and Keep less. The editor used 1600 × 900 with 1024 px model textures.
Each run measured 120 idle frames, 300 panning or painting frames and eight hot-seat
handovers or a validation and two level switches. Frame p50 uses nearest rank. Renderer
CPU time covers submission and setup. It excludes much of the main-thread work of editing.

The [individual reports](geometry-performance-2026-12-20/budgets.csv) distinguish the initial
pilot series below from controls and repeats. Game warm-ups on adapter 1 are listed separately.
Other runs followed earlier game and editor probes on the same adapters. All FPS ranges below
use the mean for each run. The final column is the worst individual switch or validation frame
across the series. A pass requires **all** the existing budgets in that run.

| Adapter | Map | App | Passes | Start / open, s | Pan / paint, fps | Frame p95, ms | Worst, ms |
| --- | --- | --- | ---: | ---: | ---: | ---: | ---: |
| RX | Normal | Game | 3/3 | 4.48–5.24 | 373–420 | 2.9–3.3 | 297.9 |
| RX | Dense | Game | 2/3 | 4.36–4.86 | 342–411 | 2.9–3.8 | 408.3 |
| RX | Normal | Editor | 4/4 | 0.98–1.11 | 64.0–75.8 | 22.6–26.4 | 45.1 |
| RX | Dense | Editor | 2/4 | 0.80–1.72 | 56.5–71.5 | 23.5–33.2 | 34.3 |
| Integrated | Normal | Game | 0/3 | 4.99–6.29 | 7.5–7.6 | 163.0–169.1 | 436.0 |
| Integrated | Dense | Game | 0/3 | 4.20–5.24 | 5.6–7.2 | 163.6–212.9 | 684.2 |
| Integrated | Normal | Editor | 0/3 | 1.08–3.13 | 14.7–15.2 | 82.0–89.6 | 74.1 |
| Integrated | Dense | Editor | 0/3 | 1.10–1.41 | 6.0–6.4 | 178.2–195.4 | 265.1 |

In the slowest initial RX handover, switch three drew 49 objects again. The map object
view spent 299.1 ms handling the viewer change. Keep less limits town layouts. The map
still prepares scenery for upcoming viewers.
On the integrated adapter even standing still fell below 60 fps in all 12 runs. All six
editor validation snapshots rounded to 0.0 ms while individual validation frames exceeded
50 ms. Optimizing the copy cannot recover that time.

In the CSV, `active` means pan for the game and stroke for the editor. Resource counts
are the game pan peak or the settled editor frame after the edit. The game also records
the shadow share. End-of-round game memory is reported separately from the capped idle
and pan samples. Whole-frame primitive counters include passes outside the scored families.

### Control and repeat runs

On the RX the same build with `--geometry-imported-lods` and `--geometry-full-cover` passed
all six game runs. The editor passed two of three normal runs and none of three dense runs.
One normal run contained a 3,638 ms frame, reducing mean FPS to 34.6 despite a 15.8 ms
median. Its cause is unknown. All three dense controls missed painting at 51.5–59.9 fps.
Three further dense pilot runs in each app passed. Painting reached 65.5–72.1 fps,
with p95 still 23.6–27.2 ms. The worst handover was 274.0 ms.

The pilot lowered normal post-stroke primitives from 1,780,285 to 1,767,576. Dense
post-stroke primitives **increased** from 3,448,364 to 3,460,107 at the same 1,982 draws,
and video memory rose from 1,729 to 1,737 MiB. Dense stroke GPU p95 ranges overlapped
at 8.2–8.4 ms for the control and 8.1–8.4 ms for the initial pilot series. These controls
were run in blocks. The spread and the repeated passes preclude attributing the intermittent
misses to mesh selection. Only the RX ran the large-map imported control. The integrated
runs test absolute budgets. No mesh was added or removed on this evidence.

## Editor diagnosis

The normal stroke spent about 878 ms rebuilding ground and 840 ms regrounding paths
in separate passes over 169 edits in a diagnostic run. The editor now prepares affected
road and river geometry alongside the ground. Material access and mesh replacement stay
on the main thread. A change of river outlet still refreshes the full course. Soil updates
check only layers touched by the rebuilt squares, including shared edges and diagonal borders.
An 8 × 8 object grouping trial increased draw calls and live nodes. It was discarded.
Both `-OpeningInput` runs passed immediate pan, zoom, level switching, painting during deferred
construction and the settled, undone and surface terrain texel checks.

The [layer probe](../../tools/geometry-editor-layers.gd) used the integrated GPU and the
settled editor camera on each map. It skipped 3D drawing during untimed deferred construction,
warmed the restored viewport for 48 frames, paused the world, then discarded 12 frames after
each visibility change. These [60-frame samples](geometry-performance-2026-12-20/editor-layers.csv)
measure the static viewport. Image readback followed each sample. Times below are GPU medians in ms.

| Map | Full | Hide terrain | Hide clutter | Hide named nature | Terrain group only | Hide all three groups | Restored |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Normal | 61.31 | 47.90 | 58.10 | 29.72 | 21.88 | 5.40 | 63.63 |
| Dense | 154.90 | 149.51 | 154.89 | 30.00 | 21.54 | 5.18 | 155.63 |

The nature filter covers named obstacle, scenery, tree, shrub, dead tree, rural and building
MultiMeshes, including mirrored instances. It removes many more models than the pilot.
The terrain group includes paths. The docks and overlays remain visible throughout.
Inspected the normal junction and snowy dense clearing with groups hidden and restored.
Visible 3D draws and primitive counts returned exactly to their full values on both maps.
These baseline samples predate per-copy culling. The current probe also measures the
`export` stage with both dock optimizations off, before checking restoration.
These costs interact through depth and occlusion. Do not add the differences together.

Run after building the editor and generating the two maps. Repeat with a fresh folder and
the dense file. Confirm `restored` exists and check the log for errors.

```powershell
$out = (New-Item -ItemType Directory .shots/editor-layers).FullName
$map = (Resolve-Path .perf/generated-256-seed1-v40.ewmap.json).Path
$probe = (Resolve-Path tools/geometry-editor-layers.gd).Path
& $env:GODOT --path src/Apps/EternalWars.MapEditor --script $probe --gpu-index 1 --audio-driver Dummy --disable-vsync --quit-after 3800 -- "--map=$map" "--geometry-dir=$out" "--settings=$out/settings.json"
```

Prioritize the cost of the dense winter scenery and profile terrain shading separately.
Even hiding all object batches and clutter leaves a frame above 16.67 ms on this device.
Keep the interaction and fog checks when testing any change to the editor view.

## Images and scene limits

All 17 selected [smoke scenarios](../technical/development.md#godot-smoke-tests) passed
on adapter 0. The graphics scenario initially failed to reach the preset below the preview.
After scrolling to the graphics row, the menu showed High, Medium and Low in sequence,
while scenery detail distance stayed Medium. The saved settings confirmed both final values.
The table shows independent maxima from the 1440p budget logs. Movie Maker
logged frames above 16.7 ms during recording. Use the real-time probes for pacing.

| Scenario | Triangles | Draws | Video, MiB | Slowest town open, ms |
| --- | ---: | ---: | ---: | ---: |
| Map | 717,615 | 453 | 529 | — |
| Towns, Keep less | 865,722 | 1,443 | 809 | 311.1 |
| Towns, Auto | 865,722 | 1,443 | 921 | 60.4 |
| Siege | 166,607 | 226 | 439 | — |

Inspected the imported and pilot grove, 1440p and 1080p travel views, partial fog and
reveal, game and editor nature, scenery, shores, roads and both texture variants of the
grove and quarry. The blue rider, guard and chest stayed distinct from the opening.
Rock shading differed between the controls. Both routes and entrances stayed legible.
Moving away from the sawmill left its remembered caption in fog. Undo removed the village
stamp and Redo restored the river, crossing and road junctions. The visual review sampled
frames and relied on the [existing winter and motion checks](geometry-residency-2026-12-20.md#foliage-and-movement).

## Painting and handover follow-up

The editor uses 8 × 8 terrain chunks (ADR-693). A stroke rebuilds fewer ground triangles
and shorter path sections. Cover and scenery still use their original groups. The smaller
terrain chunks raise the settled node counts to 19,348 dense and 29,504 normal on the RX.
The editor also packs only the scenery copies potentially visible between opaque docks.
The full group still determines detail. Compared the tilted and top-down cameras with and
without dock rejection on the snowy clearing and normal junction. Both kept the visible
trees, buildings and roads. The export path restores copies across the entire level.

The third dense handover spent about 19–29 ms on each of seven conifer variants in a
diagnostic run. The mesh was ready but each variant loaded its needle albedo synchronously.
Include those separate textures in the existing batches of at most twelve file requests
(ADR-628), using the selected full or light texture path. With instrumentation the switch
fell from 310.5 to 138.0 ms. No other viewer’s objects are attached during preparation.

The [repeat runs](geometry-performance-2026-12-20/follow-up.csv) used the same maps,
adapters, app settings and budgets as the initial pilot series. All six RX editor runs and
all six RX game runs passed. The slowest of 48 switches took 225.1 ms. The two editor maps
opened in 0.81–2.59 seconds. Individual paint frames still exceeded 50 ms. The paint
budget applies to mean FPS and the 50 ms frame limit applies to validation. A separate
build and Godot process overlapped part of the series. These passes cannot certify an
idle machine.

The [fixed grove repeat](geometry-performance-2026-12-20/follow-up-grove.csv) passed
`-RequireCheckpoint`. Input hashes, per-family counts and the checkpoint matched the
original files exactly. The median of the frame p95 samples moved from 3.744 to 3.730 ms
sparse and 4.107 to 4.078 ms crowded. Checked the game camera against the imported grove,
including the guard, chest and route, and inspected the editor placement and undo frames.

On the integrated adapter the editor opened in 0.76–1.07 seconds. Five-second process
samples showed one Godot player throughout the timed sections and no concurrent render.
These are the ranges across three warmed runs per map. The two FPS columns use the mean
rate of each complete stroke. The last two columns show the new render times.

| Map | Initial fps | Repeat fps | GPU p50, ms | CPU p50, ms |
| --- | ---: | ---: | ---: | ---: |
| Normal | 14.7–15.2 | 22.5–22.6 | 43.3–43.5 | 2.2 |
| Dense | 6.0–6.4 | 12.0–12.4 | 79.5–82.0 | 2.4–2.5 |

All six still missed 60 fps. Five also missed the validation frame limit. The earlier
layer timings show why reducing only the number of submitted trees is insufficient.
Even the terrain group on its own exceeded the entire 16.67 ms frame budget.

The integrated game ran at 8.6 fps idle and 7.7–7.8 fps panning on High. The worst
of 48 handovers took 307.0 ms. Both game maps started in under 4.2 seconds.

With the editor's export mode on, visible 3D counts on the RX went from 870 draws and
2,444,595 primitives to 966 and 2,960,735 on dense, and from 783 and 1,423,709 to 843
and 1,640,536 on normal. Both returned exactly to their starting counts. The paused normal
captures matched byte for byte. Six pixels in the dense view differed by one channel
step at most. Both `-OpeningInput` probes passed the immediate pan and zoom, underground
edit, level switch, settled terrain, undo and surface checks.

The [quieter RX repeat](geometry-performance-2026-12-20/rx-repeat.csv) passed all 12
large-map runs again. Normal painting reached 87.1–88.5 fps and dense 81.9–85.1 fps.
The worst switch was 191.5 ms. Another build overlapped part of the game series.
The [grove comparison](geometry-performance-2026-12-20/rx-repeat-grove.csv) flagged
crowded renderer CPU p50 for a repeat. The medians were 0.427 and 0.430 ms and the
gap between the ranges was 0.002 ms. Both frame percentiles were lower on the pilot.

## Final terrain and rollout checks

The terrain material now reads the same fading reach texture as the fog pass (ADR-530).
Only a completely hidden neighbourhood skips terrain shading. The mesh still writes
depth. Mixed and remembered land shade normally. In a separate paused starting view on
the integrated GPU, removing the reach texture from the terrain material forced full
shading. Restoring it brought the GPU time back down. These are medians of 48 frames
after 42 settling frames per stage at 1920 × 1080 output.

| Dense start | Shared reach, ms | Full shading, ms | Restored, ms | Visible 3D draws / primitives |
| --- | ---: | ---: | ---: | ---: |
| High | 91.71 | 117.15 | 92.22 | 101 / 575,601 |
| Low | 33.98 | 41.61 | 33.79 | 100 / 574,781 |

Inspected the necropolis, road junction and fog boundary on both presets. Outside
the FPS counter (upper left 120 × 85 pixels) the paused Low captures with and without
the terrain shortcut matched exactly. On High, the maximum difference was one channel
step, also seen between the initial and restored frames. In the grove
reveal sequence the chest, guard, rocks and trees remained distinct as the rider moved
and zoom changed. The 300-frame timed pan loops around the middle of the map, much of
which is still unexplored. Avoid extrapolating its savings to fully explored maps.

The [final grove](geometry-performance-2026-12-20/final-grove.csv) passed
`-RequireCheckpoint` with identical input hashes, family counts and triangle score.
The [three timing pairs per view](geometry-performance-2026-12-20/final-pairs.csv)
overlapped for crowded CPU p50 (medians 0.432 and 0.435 ms). The earlier separation
did not reproduce. Frame p95 moved from 3.759 to 3.776 ms sparse and 4.166 to
4.132 ms crowded. Both ranges overlapped.

The [final large-map reports](geometry-performance-2026-12-20/final-budgets.csv)
use the original settings and limits, three launches per map, app and GPU. All 12 RX
runs passed. Painting reached 86.3–87.1 fps dense and 92.8–95.8 fps normal. The worst
of 48 handovers took 178.4 ms. The longest validation frame was 30.9 ms. The isolated
build finished before launching Godot. Separate five-second samples tracked concurrent
Godot players and CPU time used by builds and tests.

On the integrated GPU all 48 final handovers met 400 ms. The worst was 388.8 ms dense
and 244.0 ms normal. The game still missed the frame budgets in all six runs. High
reached 10.6–10.8 fps idle and 14.5–15.3 fps panning. GPU p50 during the pan was
59.1–59.6 ms and renderer CPU p50 was 0.7 ms. The GPU alone used more than three
times the 16.67 ms available for a frame.

The integrated editor painted at 12.3 fps dense and 22.4–22.6 fps normal. Four
validation runs exceeded 50 ms, including all three dense runs. Dense stroke GPU
p50 was 79.7–80.0 ms against 2.4 ms for renderer CPU. No concurrent Godot player
appeared in samples of the final timings. A .NET process was still active during
initial capture setup. No setting, frame limit or quality threshold was relaxed.

All 26 final smoke scenarios passed on the RX. Inspected dark sky, cloud and parchment
fog, the remembered sawmill, rediscovery, the shore and map edge, roads, camera changes,
dock layout, the village stamp, both material sets and the budget scenes. Terrain appeared
with the opening wave and remained visible under the remembered-land tint. The separate
dock test matched pixels on the shores and in atmosphere preview. The layer check
restored the original submission counts on both maps. Dense matched exactly. On
normal, 45 pixels changed in a 10 × 9 area beside a glowing pickup during export
and matched again on restoration. A repeat matched during export and changed 39
pixels by the same pickup after restoration. The difference did not consistently
follow the dock setting.

Those results held up expansion under the original budgets. A largely hidden pan can
overstate performance on an explored map.

## Hardware targets

For a new rollout, apply the [current editor checks](../technical/performance.md#editor-timing).
The 120 FPS brush threshold below applied to the pilot.

**Pilot decision before ADR-713.** The game passes at normal sight
and the fixed views meet the 30% checkpoint. [Editor painting](#editor-brush-and-first-press)
still misses 120 FPS on dense High and normal Medium. This delayed expansion under ADR-705.
The texture limits stay at 1024/512/256 px.

The [game](../technical/development.md#game-timing) and
[editor](../technical/development.md#editor-timing) profiles measure mean FPS on the same
seed 1, two-level `ffa-8` files, normal 256² and dense 192². The [run table](geometry-performance-2026-12-20/hardware.csv)
includes cold starts, tuning runs and misses. Adapter 1 is the integrated Radeon of the 7700X.
Adapter 0 is the RX 7900 XT. These are uncapped real-time measurements in Godot 4.8 .NET
on Windows with Forward+. The isolated game build includes the camera and culling from ADR-703
and predates the independent tree shadow work in ADR-706.

### Game at normal sight

Each cell gives the range over three warmed runs, with 1920 × 1080 output. Low renders 3D at
1440 × 810. High renders at full resolution. The named checks fix the output size even when
the desktop shrinks the window. All twelve runs passed, including startup, handovers and resources.

| GPU and preset | Map | Target FPS | Idle FPS | Pan FPS | Slowest handover |
| --- | --- | ---: | ---: | ---: | ---: |
| Integrated Low | Normal | 30 | 33.5–33.6 | 40.8–40.9 | 173.3 ms |
| Integrated Low | Dense | 30 | 33.6–33.9 | 44.8–45.0 | 282.0 ms |
| RX High | Normal | 120 | 436.1–485.3 | 657.5–712.3 | 187.7 ms |
| RX High | Dense | 120 | 399.7–456.0 | 661.5–673.6 | 176.5 ms |

With the earlier Low ground shader, idle averaged 28.2 FPS normal and 29.0 dense. On the
paused dense opening, hiding terrain cut frame time from 34.4 to 13.3 ms. Changing just the
terrain sampling pattern brought it from 34.0 to 29.4 ms and restoring the original gave
34.0 ms. Low now offsets the coordinates continuously and samples each contributing material
once, retaining the height blend. Medium, High and the editor retain the full pattern.

The integrated GPU still had 32–51 of 300 pan frames over 33.3 ms per run. Pan p95 was
50.0–51.7 ms normal and 41.2–42.3 ms dense. These means describe ordinary sight with fog.
Fully revealed maps remain a separate stress test.

### Fixed views and repeated comparisons

The [family counts](geometry-performance-2026-12-20/hardware-counts.csv) at the reference
camera give 794,886 → 595,167 obstacle triangles and 357,308 → 210,150 scenery triangles,
or 1,152,194 → 805,317 combined (30.11% saved). The reviewed masks matched.
At near, travel and far zoom I checked the paths, trees, shore, guard and chest in the
sparse, crowded and fog views. Dressed rocks still looked slightly darker in the pilot.
The [prior outline review](geometry-outlines-2026-12-20.md) applies to these assets only.

The first three RX pairs had disjoint ranges for sparse frame p95 and CPU median by
0.015 and 0.005 ms. Retaining those and adding five more 240-frame pairs per map passed
`geometry-rollout.ps1 -ExpectedRuns 8 -RequireCheckpoint`. The [individual samples](geometry-performance-2026-12-20/hardware-pairs.csv)
give median frame p95 of 4.363 → 4.301 ms sparse and 4.863 → 4.689 ms crowded, imported
to pilot. Background builds and a second Godot player overlapped parts of the extension.
Treat this as a check for repeatable regressions. It cannot establish a small speed gain.

### Editor brush and first press

The editor supports Medium (256 px models) and High (1024 px models) on the RX for this
check. Both draw the full map with the same ground shader at 1600 × 900. The target is
120 FPS averaged over the 300 brush frames, including the first press. Opening still has a
3 s limit and validation a 50 ms stall limit. Opening measures the first visible frame.
Construction outside that view continues afterward.

The original unoptimized C# build painted at 56.9–70.0 FPS dense and 79.4–85.7 normal.
The editor now indexes sites requiring level ground, places affected objects once after
the brush has finished updating heights, and retains the canopy for trees that stay on
the same tiles. A chunk with unchanged height samples can keep its mesh unless it has
or had a cliff shore. Paint still updates the ground texture, water, paths and clutter.

In an instrumented normal-map run, 1,187 ms of one 1,243 ms frame passed inside the
parallel terrain rebuild. On dense, the first 18 workers reached the height lookup
within 0.3 ms and all finished around 510 ms. The shared cache scheduled parallel
corner passes while holding the lock those workers needed. One thread now finishes
those passes before the mesh workers start. This removed the long first-press wait.

The RX probe rebuilds with C# optimization enabled. The improvement includes compiler
optimization. The `tuning` rows include intermediate changes and two rejected experiments.
Disabling tiered compilation increased first-press time. A separate rendering thread
reported synchronization warnings and errors at shutdown. Both settings remain at their
defaults. The `busy` and `retry` series include other Godot workloads and tests on the host.
Some brush runs dropped below 100 FPS under contention.

For the final series, check for other running players and test processes before each
launch and sample their presence every second until exit. Exclude the two existing
idle Godot development windows. Repeat any overlapping launch regardless of FPS,
retaining it as `overlap` in the run table. The `measured` rows use the first three
uncontested runs per map and tier. Other desktop activity is still possible.

| Preset | Map | Three brush means (FPS) | Brush p95 (ms) | Longest open | Worst validation frame |
| --- | --- | --- | ---: | ---: | ---: |
| High | Normal | 123.6, 135.3, 134.6 | 12.3–13.8 | 1,014 ms | 15.0 ms |
| High | Dense | 133.9, **106.1**, 131.8 | 13.0–14.3 | 858 ms | 17.4 ms |
| Medium | Normal | **114.8**, **112.1**, 148.0 | 11.6–14.9 | 1,117 ms | 14.3 ms |
| Medium | Dense | 139.5, 147.6, 132.3 | 11.0–12.9 | 779 ms | 16.5 ms |

Repeating both mixed results on the same build gave 121.5, 118.1 and 118.1 FPS for
dense High and 131.2, 141.7 and 97.3 FPS for normal Medium. The `repeat` rows retain
all six results. All opening, validation and resource checks passed in both sets.
Deferred work continued for 7.2–21.4 s after opening. The slowest brush frame was
60.6 ms. On dense High the render CPU median rose from 2.0 ms at 133.9 FPS to 3.0 ms
at 106.1 FPS. The GPU median rose from 3.0 to 3.3 ms.

A separate experiment compared the previous and current instance buffers before uploading
an edited batch. Only one dense High run was free of other players (104.5 FPS). Three
overlapped and further sampling timed out waiting for an idle GPU. That is insufficient
evidence to keep the extra memory and copying. The `cache` row records the experiment.
The next comparison should time the render CPU cost of rebuilding the affected batches
and terrain meshes separately on an otherwise idle machine.

Both large maps passed the opening-input probe. It moved the camera, switched levels,
painted a deferred chunk and checked the terrain texture after construction, after undo
and on returning to the surface. I inspected the game and editor frames for tree cover,
rocky shores, terrain boundaries, roads, raised and lowered ground, layers and the village
stamp. The game retained its terrain when changing presets. The editor preferences check
at 1080p saved and reopened Medium at 150% UI scale. The earlier 900p test window
offered only 100%, so its scale selection could never succeed.
