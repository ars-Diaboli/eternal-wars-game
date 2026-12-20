# Close adventure shadows · 20 December 2026

At 7 m a tree group can span all four sun cascades. Filtering individual copies helps,
but several dozen trees can still follow one crown into a near cascade. The
[game renderer](../technical/geometry.md#spatial-groups) partitions those crowded draws
while the camera is close. It retains the same meshes, materials, shadow range, resolution
and filtering. Forcing the lowest mesh level for shadows visibly lightened the canopy.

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
