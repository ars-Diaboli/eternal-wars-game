# Adventure map detail and rendering, 21 December 2026

Godot 4.8 .NET, RX 7900 XT. Performance captures used native High. The small scene
comparisons used 2560 × 1440. Dense play used 1920 × 1080. The comparison build
started at `228ccace`. These are local samples on one GPU.

## Geometry

Each of the [18 models](map-detail-2026-12-21/levels.csv) now has three distinct
triangle counts. The table counts one of each model, independent of placement frequency.

| Family | Full | Previous middle | Middle | Previous far | Far |
|---|---:|---:|---:|---:|---:|
| 10 desert plants | 138,955 | 137,551 | 129,624 | 116,258 | 114,090 |
| 8 moving guards | 176,728 | 91,320 | 104,484 | 91,320 | 74,074 |
| Total | 315,683 | 228,871 | 234,108 | 207,578 | 188,164 |

The middle costs 2.3% more overall. Guard outlines needed extra geometry there,
especially on tentacles and wings. Far geometry falls 9.4% overall, including
18.9% on guards. Creosote ring, striped agave and yucca bells have heavier far meshes.
The agave originally passed the outline test while yellow margins spread into green
leaf centres. Preserving UV seams corrected the patches. At 6 and 16 m the new test
allows at most 5% of common opaque pixels to change by over 60/255 in any RGB channel.

The [camera sweep](map-detail-2026-12-21/pilots.csv) covers 324 poses at 1080p and
1440p, three angles and 6, 16 and 40 m. All [72 switch comparisons](map-detail-2026-12-21/switches.csv),
[2,592 zoom steps](map-detail-2026-12-21/transitions.csv), [540 preset samples](map-detail-2026-12-21/quality.csv)
and 18 mip checks passed. The switches still use the existing hysteresis and
1024/512/256 px caps, limited by available source resolution. Checked the colour
and shadow meshes across 350 obstacles and 189 guards in Game, MapEditor and Harness2D.
The catalog has 130 single reductions left, plus five full-geometry ground covers.

## Dense rendering

Eight kingdoms, 192 × 192, two levels, seed 1, 20,149 objects, 15 m. One run per column
with 120 idle frames, 300 panning frames and eight switches. Full reveal includes
37,193 clutter pieces. Normal sight opens with 252.

| Metric | Revealed before | Revealed after | Normal sight after |
|---|---:|---:|---:|
| Start (ms) | 29,749 | 14,533 | 4,223 |
| Idle FPS | 218.4 | 163.5 | 376.3 |
| Pan FPS | 83.9 | 80.2 | 570.7 |
| Pan frame p95 (ms) | 20.8 | 22.1 | 2.4 |
| Worst switch (ms) | 348.0 | 346.6 | 327.7 |
| Idle draws | 2,182 | 2,094 | 355 |
| Idle primitives | 4,085,165 | 3,653,899 | 1,102,379 |
| Idle shadow primitives | 2,759,998 | 2,328,732 | 596,613 |
| Peak pan draws | 2,802 | 2,787 | 355 |
| Peak pan primitives | 10,858,495 | 9,722,186 | 1,154,249 |
| Peak pan video (MB) | 2,098 | 2,115 | 916 |
| Extra nodes after switches | 2,612 | 2,574 | 784 |

Testing lone scenery copies for shadow reach removed 431,266 idle primitives in
the revealed scene. Mean pan GPU time went from 6.1 to 6.0 ms. Both FPS figures
fell under full reveal. Repeat with matched warm caches before attributing changes
in startup or frame rate to a specific optimization. Normal sight passed all budgets.
Full reveal still misses 7 s startup, 120 FPS pan, 1,000 draws, 2 million primitives
and 1,500 extra nodes. Investigate retained nodes and CPU work during camera moves.
Neither the integrated GPU nor editor painting was benchmarked in this pass.

## Foliage and shadows

The 38 × 32 forest at 15 m went from [2,455,197](map-detail-2026-12-21/forest-full.csv)
to [2,284,141](map-detail-2026-12-21/forest-ordered.csv) submitted primitives with
303 draws. The tree camera list excludes off-screen casters and sorts front to back.
Median GPU time was 8.353 vs 8.375 ms. At 28 m both paths drew 2,356,174 primitives
and took 10.199 vs 10.141 ms. Close counts matched. These are geometry counters.
They establish neither a pixel overdraw count nor a reliable GPU speedup.
Checked canopy gaps, hero visibility and shadows from the game camera.

On the settlement, 40 buildings used 46 MiB across three cached batches. After
leaving close zoom the first batch returned in 204.3 ms (previously 291.4), the
last in 458.5 ms (previously 546.9). Comparing native and cached images over
3,097,600 pixels, excluding 100 top and 130 bottom rows, gives the following counts.
A pixel qualifies if any channel differs by more than 16/255.

| Zoom | Previous replay | New replay | Native GPU ms | New replay GPU ms |
|---|---:|---:|---:|---:|
| 15 m | 15,561 | 15,466 | 4.716 | 4.535 |
| 28 m | 4,470 | 4,386 | 6.473 | 6.423 |

GPU figures average the two medians in the [new run](map-detail-2026-12-21/shadow-slope.csv).
See also the [previous run](map-detail-2026-12-21/shadow-before.csv). The roof comparison
showed a small improvement. Temporal variation contributes to the differences.
Fine eaves still differ from native shadows.

## Terrain materials

[The probe](../../tools/terrain-materials.gd) captures base colour, bent normal,
specular/roughness/occlusion and emission in four mipmapped RGBA8 images. Lighting
and map irradiance stay live. The comparison pauses simulation, waits 55 frames
and samples 100 frames per mode. At 15 m, median GPU times in milliseconds were

| Scene | Live | 32 texels/tile | 64 texels/tile | Bake at 64 (ms) |
|---|---:|---:|---:|---:|
| [Shores](map-detail-2026-12-21/bake-shores.csv) | 5.128 | 3.810 | 3.935 | 252 |
| [Settlement](map-detail-2026-12-21/bake-village.csv) | 4.767 | 3.983 | 4.098 | 222 |
| [Mill](map-detail-2026-12-21/bake-mill.csv) | 6.828 | 5.859 | 5.932 | 260 |

The 64-texel bake saves 0.67–1.19 ms at 15 m and 0.30–0.57 ms at 28 m. Bake times
include transfers. Zero cost at other zooms means reuse. Beach grain softened at
7 m. The textures capture cloud and weather effects, gusts and lava at one instant.
Changes to tracks, terrain or viewer knowledge would require invalidation.

At 256 × 256 tiles, four RGBA8 textures with mips require approximately
`(256 × 64)² × 16 × 4/3` bytes, or 5.33 GiB per level before the apron. That exceeds
the game's 3,700 MB High budget and two levels exceed the editor's 5,500 MB.
Even 32 texels per tile costs 1.33 GiB per level. Keep the existing live shader.
Any follow-up should bound residency by visible chunks and separate time-varying inputs.

## Reproduction

Build with `dotnet build EternalWars.sln -p:Optimize=true`. Set `$env:GODOT` to the
console executable, choose the correct device index and set `$dense` to the dense
eight-player seed 1 map. Use separate output folders for each build.

```powershell
./tools/geometry-baseline.ps1 -DesertSample -NoBuild -GpuIndex 0 -Out .shots/desert
./tools/perf-game.ps1 -NoBuild -Profile Rx7900XtHigh -GpuIndex 0 -Map $dense -Runs 1 -Out .perf/sight
./tools/perf-game.ps1 -NoBuild -Profile Rx7900XtHigh -GpuIndex 0 -Map $dense -Runs 1 -Reveal -Out .perf/revealed
```

Use the [surface comparison command](map-surfaces-2026-12-20.md#reproduction)
and generate both forest and settlement. For forest run `terrain-water.gd` with
`--native-shadows` twice, adding `--legacy-tree-submission` to the control.
For settlement use `static-shadow-game.gd` with `--cache-first` and read the
shadow re-entry log. For each of the three terrain scenes use `terrain-materials.gd`
with `--native-shadows`. The probe accepts fully revealed fixtures up to 64 × 64.
Inspect the saved game-camera frames alongside the timings.
