# Close adventure shadows · 20 December 2026

At 7 m a tree group can span all four sun cascades. Filtering individual copies helps,
but several dozen trees can still follow one crown into a near cascade. The
[game renderer](../technical/geometry.md#spatial-groups) partitions those crowded draws
while the camera is close. It retains the same meshes, materials, shadow range, resolution
and filtering. Forcing the lowest mesh level for shadows visibly lightened the canopy.

For comparisons through **Tree shadow cost and wind bounds**, add
`--geometry-full-shadow-reach --geometry-full-shadow-materials --geometry-procedural-clouds`
to both runs to hold the later receiver, material and cloud changes constant.

## Close view at 2560 × 1440 High

Each pair starts with the debug control `--geometry-full-batches` and ends with normal play.
The times are median GPU milliseconds for the whole viewport on the RX 7900 XT.

| Scene | Shadow triangles | Saved | Shadow draws | GPU ms |
|---|---:|---:|---:|---:|
| Willow Ford | 8,364,948 → 5,096,660 | 39.1% | 269 → 365 | 4.96 → 4.51 |
| Dense forest | 13,171,233 → 7,122,181 | 45.9% | 230 → 352 | 6.68 → 5.78 |
| The Blue Seam | 5,572,736 → 4,161,080 | 25.3% | 264 → 334 | 4.49 → 4.15 |

At 15 m, the forest saved 45,250 of 6,877,358 shadow triangles. The other two scenes
had identical counts. At 28 m all three matched. Shadow draws stayed unchanged at both
distances. The extra draws at 7 m increase the raw engine counter even as fewer triangles
go to the GPU.

On the integrated Radeon, the same 7 m forest view fell from 306.46 to 259.42 ms
median GPU time and from 315.99 to 269.63 ms at p95. This remains well above 16.7 ms.
The [wider rollout checks](../technical/geometry-plan.md#step-10--verify-and-roll-out-by-family)
remain open.

The separate Ember March map-budget smoke check exceeded 16.7 ms on the CPU in its
first two samples with both paths. The control recorded 131.6 and 39.8 ms, and the
optimized run recorded 113.9 and 30.7 ms. All five later samples were at or below
9.4 ms in both runs.

## Trunk and branch shadows at 2560 × 1440 High

For the wood, adaptive batching and leaf comparisons below, keep
`--geometry-wide-tree-bounds --geometry-fixed-tree-batches` on both sides.

These pairs isolate [wood detail](../technical/geometry.md#tree-shadows) with the same
scenery culling in both runs. The first count uses `--geometry-full-tree-shadows`.
The second uses `--geometry-unsplit-tree-shadows --geometry-full-leaf-shadows`.
Both include all shadow casters across all cascades.

| Scene | Shadow triangles at 15 m | Saved | Shadow triangles at 28 m | Saved |
|---|---:|---:|---:|---:|
| Willow Ford | 4,813,564 → 4,140,436 | 14.0% | 4,762,276 → 3,726,744 | 21.7% |
| Dense forest | 6,832,108 → 5,350,650 | 21.7% | 6,929,182 → 4,640,576 | 33.0% |
| The Blue Seam | 3,539,251 → 3,178,701 | 10.2% | 2,888,050 → 2,430,898 | 15.8% |

At 7 m both runs cast full-detail shadows and the counts matched. Visible triangles
and draw counts in both passes matched at all three distances. The canopy retained
its leaf geometry. Fine branch shadows can shift slightly. The percentages measure
geometry savings only.

## Adaptive tree shadow batches

Use `--geometry-full-leaf-shadows` for both runs and add `--geometry-unsplit-tree-shadows`
for the first. Both use the same wood detail, leaf cards and visible draws at 2560 × 1440 High.

| Scene | Zoom | Shadow triangles | Saved | Shadow draws |
|---|---:|---:|---:|---:|
| Dense forest | 15 m | 5,350,650 → 4,791,082 | 10.5% | 142 → 158 |
| Dense forest | 28 m | 4,640,576 → 4,421,700 | 4.7% | 146 → 154 |
| Willow Ford | 15 m | 4,140,436 → 4,078,132 | 1.5% | 197 → 199 |
| Willow Ford | 28 m | 3,726,744 → 3,726,744 | 0% | 185 → 185 |
| The Blue Seam | 15 m | 3,178,701 → 3,178,701 | 0% | 196 → 196 |
| The Blue Seam | 28 m | 2,430,898 → 2,430,898 | 0% | 162 → 162 |

At 7 m all three scenes kept their close groups and counts. At 15 m, splitting every
forest group into individual trees saved 14.6% but took 1,850 shadow draws. The adaptive
split kept most of those savings with 16 extra draws. During turns and pans we checked
that the two shadow buffers together contained the same transforms and colours as the
visible trees, including on return from close zoom.

On the RX 7900 XT, the two forest runs in each mode alternated in control, adaptive,
adaptive, control order. At 15 m, median viewport GPU times were 7.93 and 9.03 ms for
the controls and 7.40 and 7.60 ms with batching. At 28 m, the ranges overlapped
(9.64–10.43 and 9.38–9.65 ms). Background load varied, so the timings give no reliable
estimate of the frame time gain.

## Screen-space leaf shadows

These pairs compare `--geometry-full-leaf-shadows` with the [half-pixel limit](../technical/geometry.md#tree-shadows)
at 2560 × 1440 High. Both use adaptive batching and the same wood detail.

| Scene | Shadow triangles at 15 m | Saved | Shadow triangles at 28 m | Saved |
|---|---:|---:|---:|---:|
| Dense forest | 4,791,082 → 4,787,722 | 0.07% | 4,421,700 → 4,399,108 | 0.51% |
| Willow Ford | 4,078,132 → 4,076,820 | 0.03% | 3,726,744 → 3,721,240 | 0.15% |
| The Blue Seam | 3,178,701 → 3,174,941 | 0.12% | 2,430,898 → 2,363,114 | 2.79% |

At 7 m all shadow counts matched. Visible triangles and draw counts in both passes
matched at all three distances. At 28 m in the winter pass, the same trees retained
more shadow detail at 4K than at 1440p or 1080p. Returning to 1440p restored the
original counts. The forest and winter pass retained the original meshes at close
zoom and in cinematic framing after zooming, panning and turning. No loss of
canopy detail was apparent in the paired views. The limit estimates displacement on
level ground. Shadow filtering and moving particles can still change individual pixels.

On The Blue Seam, the RX 7900 XT ran the control, two reduced runs and the control
again. Median viewport GPU times at 15 m were 4.94 and 5.21 ms for the controls and
5.11 and 5.27 ms with leaf reductions. At 28 m they were 6.67 and 6.99 ms for the
controls and 6.66 and 6.96 ms with reductions. There was no consistent speedup.
With the extra mesh variants cached, Godot reported about 2.8 MB more video memory
at 15 m and 7.8 MB more after zooming to 28 m.

## Tree shadow cost and wind bounds

Compare `--geometry-wide-tree-bounds --geometry-fixed-tree-batches` with the
[cost and wind rules](../technical/geometry.md#tree-shadows) at 2560 × 1440 High.
The control requires eight distant trees. The cost rule asks for 16,000 estimated
triangles saved across two added draws, roughly four trees at 4,000 triangles each.

| Scene | Zoom | Shadow triangles | Saved | Shadow draws |
|---|---:|---:|---:|---:|
| Dense forest | 15 m | 4,787,722 → 4,610,226 | 3.71% | 158 → 166 |
| Dense forest | 28 m | 4,399,108 → 4,259,334 | 3.18% | 154 → 164 |
| Willow Ford | 15 m | 4,076,820 → 3,920,108 | 3.84% | 199 → 211 |
| Willow Ford | 28 m | 3,721,240 → 3,721,240 | 0% | 185 → 185 |
| The Blue Seam | 15 m | 3,174,941 → 3,108,749 | 2.08% | 196 → 194 |
| The Blue Seam | 28 m | 2,363,114 → 2,363,114 | 0% | 162 → 162 |

With just the cost rule, the forest submitted 4,705,190 and 4,308,078 shadow triangles
at 15 m and 28 m. With just the tighter bounds it submitted 4,688,242 and 4,309,916.
The two effects overlap because a smaller box changes which trees clear a cascade.

Visible triangles and draws matched at all nine poses. All shadow counts matched at 7 m.
During zooms, pans and turns, the shadow groups contained the same transforms and colours
as the visible trees. We checked the transformed vertices of 546 forest and 112 winter
trees against the shadow boxes with maximum gust and rider movement combined. Close and
cinematic views returned to ordinary casting. No missing canopy or trunk shadows were
apparent in the matched frames.

In the forest on the RX 7900 XT, the control ran first and last with two optimized runs
between them. At 15 m, median viewport GPU times were 7.60 and 7.84 ms for the controls
and 7.66 and 7.44 ms with both changes. At 28 m the corresponding medians were 9.75 and
9.81 ms versus 9.67 and 9.47 ms. These small differences under varying background load
do not establish a reliable frame time gain.

## Receiver-aware culling

The small landscape maps fit almost entirely in view at overview zoom. To exercise
off-screen casters, use an 84 × 84 grass map with the camera centred on (42, 42).
Place 3,485 small scenery trees on alternating tiles with equal X and Y parity,
leaving a 7 × 7 clearing at the centre and the last 6 × 6 corner empty. Compare
`--geometry-full-shadow-reach` against the known-ground test with both runs using
the same tree materials and batches.

| Distance | Shadow triangles | Shadow draws |
|---|---:|---:|
| 7 m | 8,765,924 → 8,765,924 | 731 → 731 |
| 15 m | 9,506,529 → 8,508,037 | 400 → 391 |
| 28 m | 16,004,830 → 15,396,830 | 599 → 559 |

These are results for a dense, completely explored stress map. Removing off-screen
copies from the shared batch can also lower its submitted visible-pass count.

## Tree depth materials and cloud sampling

With all five runtime changes enabled, dense forest shadow triangles fell from
4,787,722 to 4,586,730 at 15 m (4.20%) and from 4,399,108 to 4,259,334 at 28 m
(3.18%). Shadow draws rose from 158 to 166 and from 154 to 164 respectively.
The 7 m counts held steady. Matched forest, coast and pass views showed no
missing tree shadows.

To isolate the last three changes, keep the cost and wind rules enabled and run
the three control flags above first and last, with two normal runs in between.
On the RX 7900 XT at 2560 × 1440 High, median viewport GPU times at 15 m were
7.265 and 7.295 ms for the controls and 7.246 and 7.251 ms in normal play.
At 28 m they were 9.248 and 9.295 ms versus 9.266 and 9.298 ms. Under varying
background load these differences show no consistent speedup.

The shared texture marks 1,070 of 65,536 lattice points for procedural evaluation
to avoid large hash differences near integers. Across 65,536 GPU samples at each
of 5, 300, 1,800 and 3,599 seconds, the mean absolute difference from procedural
clouds stayed below 0.00090 at each time. The largest difference was 0.01714
on the 0–1 cloud factor.

## Static shadow cache prototype

Run [the isolated probe](../../tools/static-shadow-cache.gd) in the imported game
project with Forward+, `--audio-driver Dummy --fixed-fps 30` and an existing
output directory passed after `--` as `--geometry-dir=<path>`. It writes a CSV and
eight frames. A 1024² orthographic depth layer holds an opaque house, chapel and rock.
A second layer draws a moving iron golem. Merge the nearer depth at each of the nine
filter taps. A third, full redraw provides the independent control.

At 1280 × 720 and 2560 × 1415, all eight poses at each resolution matched the control
pixel for pixel. Moving just the golem reused the static layer twice per run, avoiding
43,798 of 49,422 depth triangles on each hit. The first frame, moving the house, hiding
and showing it, rotating the sun and panning the camera rebuilt the cache.
The probe also checks that each layer contributes to the ground shadow. It excludes
animated foliage, cutouts, native game cascades and the cost of production integration.

## Static depth replay in game

Run the [game comparison](../../tools/static-shadow-game.gd) in the imported game
project with `--disable-vsync --fixed-fps 24 --audio-driver Dummy`. Pass
`--static-shadows --geometry-dir=<existing directory>` after `--` with the map,
a separate settings file (High graphics, labels off), saves directory and
`--light-day=4 --player=1 --reveal --others=ai --seed=42 --autoinput=7:key:Enter`.
Use the forest and settlement from `check-landscapes.ps1`. The play camera starts
at 15 m, then goes to 28 m. Both paths use the same scene and keep the cache
resident. Switching restores the original batch or draws its cached depths.
This isolates the cost of replay after preparation. It excludes the first bake,
uploads and rebuilds after a change of sun or of the selected scenery.

At native 2560 × 1440 High on the RX 7900 XT, warm up for 360 frames at 15 m
and 150 at 28 m. Take 150 frames per sample after another 40 settling frames.
Measure full, cached, cached, full and repeat in reverse order with `--cache-first`.
Each number below averages four sample medians. Frame time includes CPU work.
Other applications were open.

| Map | Zoom | Cached copies | Tiles (MiB) | GPU ms, full → cached | Frame ms, full → cached |
|---|---:|---:|---:|---:|---:|
| Forest | 15 m | 53 | 19.875 | 7.239 → 7.201 | 7.778 → 7.747 |
| Forest | 28 m | 56 | 21 | 9.319 → 9.272 | 9.997 → 9.923 |
| Settlement | 15 m | 42 | 49 | 4.033 → 3.803 | 4.409 → 4.254 |
| Settlement | 28 m | 42 | 49 | 5.814 → 5.707 | 6.491 → 6.295 |

Settlement GPU time fell by 5.7% at travel and 1.8% at overview. The forest's
0.5% differences are within run variation. Animated trees still cast every frame.
Shadow draw counts held at 166 and 164 in the forest and 26 and 18 in the
settlement. Godot counts some repeated meshes once in the raw shadow counter.
The CSV records it for diagnosis only.

On the integrated Radeon use `--gpu-index 1` on this machine and add
`--short-samples` after the separator. Warm up 80 and 45 frames respectively,
then settle for 15 before each 60-frame sample. One full, cached, cached, full
sequence gave the following mean of two medians per path.

| Map | Zoom | GPU ms, full → cached | Frame ms, full → cached |
|---|---:|---:|---:|
| Forest | 15 m | 294.17 → 295.95 | 295.21 → 297.08 |
| Forest | 28 m | 352.40 → 351.42 | 353.42 → 352.65 |
| Settlement | 15 m | 212.13 → 205.85 | 213.29 → 206.82 |
| Settlement | 28 m | 292.96 → 290.05 | 293.95 → 291.41 |

Settlement GPU time fell by 3.0% and 1.0%. The smaller forest differences
changed sign. Both maps remained well over a 16.67 ms frame on this adapter.

Inspect the paired images with the simulation frozen. Full redraw and replay
showed the same shadow shapes at play size. Fine roof details differ at native
scale. Excluding the top 100 rows with the live frame rate, 3,063 settlement pixels
at 15 m and 1,196 at 28 m changed by more than 16 of 255 in any RGB channel on
the RX. In the forest the counts were one and zero. The test also checks that
close zoom drops the cached casters, moving back to 28 m restores them and
cinematic framing returns to native casting. Leave replay opt-in given the
edge differences, memory cost and scene-dependent gains.

## Map lighting and occlusion

[Map lighting](../../tools/map-lighting.gd) runs the High game camera at
2560 × 1440 on the RX 7900 XT with VSync off, day 4, seed 42, full reveal and
a fixed simulation step of 1/24 s. Give the script an existing `--geometry-dir`
and use `--autoinput=7:key:Enter`. The control uses `--native-ssao`,
`--no-contact-shadows`, `--full-mist-grid` and `--geometry-no-map-occlusion`.
Both runs use the shared cloud texture. Each pose has 80 warm-up frames and
150 measured frames. Times are medians, from control to enabled, in a single
pair of runs on the same build. Draws include the shadow pass.

| Scene | Distance | GPU ms | Frame ms | Draws |
|---|---:|---:|---:|---:|
| Pass | 15 m | 4.86 → 4.95 | 5.41 → 5.44 | 381 → 381 |
| Pass | 28 m | 6.60 → 6.60 | 7.17 → 7.15 | 372 → 372 |
| Settlement | 15 m | 3.98 → 4.13 | 4.44 → 4.62 | 160 → 160 |
| Settlement | 28 m | 5.94 → 5.92 | 6.50 → 6.49 | 136 → 136 |
| Forest | 15 m | 7.15 → 7.26 | 7.69 → 7.80 | 469 → 469 |
| Forest | 28 m | 9.13 → 9.16 | 9.69 → 9.85 | 473 → 473 |

High spent another 0.09–0.15 ms of GPU time at travel zoom. At overview zoom
the largest absolute difference was 0.03 ms. These poses show no consistent
frame-time saving. The smaller mist grid reduces the nominal cell count by
23% at the same depth resolution. That is a workload estimate for the volume
alone. The cinematic view retains the full grid.

The [occlusion probe](../../tools/map-occlusion.gd) places 96 temporary boxes
behind real faces at travel zoom. Hi-Z removed 34 draws in the pass and 87 in
the settlement. Bypassing the test restored the boxes. Shadow draws stayed
constant. The regular camera poses above had no whole draws to reject.

Use `--show-light-history` on the pass to check reuse at rest and during a pan
against a changing lens. This diagnostic darkens accepted samples. The regular
run checks the moving and settled fog weights and switches atmosphere off and
back on before cinematic framing. The [cloud probe](../../tools/cloud-shadows.gd)
found the same texture on terrain and water at High and Low on the coast.
Across its two samples the mean absolute cloud factor error against procedural
noise was below 0.00092 with a peak of 0.01514. Mean change over 24 frames was
0.00933, confirming drift.

## Measurement

Use the [landscape fixtures](../../tools/check-landscapes.ps1) `mill`, `forest` and `pass`
with day 4, seed 42, player 1 and full reveal. Start at the hero facing the default
direction. Sample 15 m, zoom to the near stop and then to the far stop. Use the play
camera throughout. Godot 4.8 Forward+ rendered at native scale and a fixed simulation
step of 1/24 s.

For geometry, pause at each pose. Group repeated MultiMeshes with imported levels by
submitted copy count. Measure both passes with those groups hidden, then restore one
count at a time. Multiply each difference by its copy count and add the background
once, following the [grove counter check](geometry-grove-2026-12-19.md). The unscaled
differences added back to the original counters and restoring everything reproduced
both passes at every pose.

For timing, leave the scene running with vsync disabled. Allow 80 warm-up frames per
pose and sample 150 more without readbacks. Other applications were open. These paired
samples show the scale of the tradeoff and do not establish an idle-hardware rollout
pass. Camera checks included turns in both directions, panning, zooming out and back,
morning at the ford, dusk in the forest and daylight in the pass. Moving particles
varied between runs. No missing cast shadow was apparent in the matched views.
