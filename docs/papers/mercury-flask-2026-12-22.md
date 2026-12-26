# A geometry exception for the mercury pickup, 22 December 2026

## Brief

Keep the loose mercury flask on its original visit cell. It occupies 0.57 × 0.57 tiles
and stands 0.67 tiles high. At 15 m, 2560 × 1440 and nominal pile rotation the original
projects to 36 × 36 px. Retain the 3,000-triangle intake band, the 2 px² check and
the 1.5–2× planning allowance relative to similar-sized scenery. The normal travel
target is 1,080–1,440 triangles. The original middle and far cuts use 2,460 and 2,374.

Try a whole-model ceiling of 3,400 triangles for this pickup only. Give the
silver bulb two open brass handles that are visible from above. Keep the cork,
glass, liquid motion and existing footprint. Reuse the metal surface and avoid
extra draws. Compare against the 2,844-triangle flask alongside ore, sulfur,
gold and crystal. Check the gaps around the handles at close and travel zoom
and the outline at the far switch before accepting the exception.

## Result

Keep the handles. The [approved GLB](../../tools/geometry-exceptions.json) uses 3,228
triangles, 228 above the ordinary cap. Its outer bounds and three material surfaces
are unchanged. The open loops break the round outline of the silver bulb. At 15 m
the brass arcs and cork remain distinct beside ore and sulfur. The openings read best
on High. At 720p and at overview zoom they narrow to small highlights.

The [generator](../../tools/pickup-models.py) adds 384 triangles on the existing metal
surface. The reviewed middle and far levels retain the previous body cuts and all
handle triangles, giving 2,844 and 2,758 triangles. The GLB grew from 215,652 to
259,428 bytes and the packed levels from 34,890 to 41,518 bytes. The travel audit
measured a 40.65 px equivalent side and 77.32% below 2 px² at native 1440p,
up from 35.43 px and 75.97%. The 720p fraction is 96.96%. Check the small triangles
again before adding further detail.

All six 160/50 px silhouette comparisons passed. The live selector matched all 144
expected counts. The four switch captures showed no change in covered pixels. The
isolated 16 m view selected 2,758 triangles at both 1080p and 1440p. Game and editor
pickup checks also passed. The silver surface keeps its animated reflection.

## Measurements

Godot 4.8 .NET Debug, Forward+ Vulkan. Compare the original in revision 66e15c17 with
the new model. Use the pickups fixture with the first hero at (12, 7), player 1, all
revealed, day 4, seed 42, labels hidden, Auto at native scale and VSync off. Repeat
with just mercury on the even columns 4–20 and even rows 2–12. Measure 48 frames
after settling, fixed simulation at 24 Hz, wall time for FPS. The table gives medians
of run results. GPU times are medians of the per-run GPU medians.

| 15 m view | Runs before / after | FPS before → after | GPU ms before → after | Visible draws both |
|---|---:|---:|---:|---:|
| 720p Low, integrated Radeon | 1 / 1 | 30.8 → 31.0 | 31.42 → 31.22 | 88 |
| 1440p High, RX 7900 XT | 2 / 3 | 236.2 → 225.8 | 4.06 → 4.03 | 91 |
| 1440p High, 54 flasks | 2 / 4 | 237.0 → 226.1 | 4.06 → 4.18 | 61 |

The revised 15 m scenes used about 241 MB on Low and 543 MB on High, both within
1 MB of their respective original readings after rounding. High at 7 m and 28 m
measured 3.06 and 3.24 ms on the GPU, against 3.08 and 3.25 ms originally. These
are stationary pickup views, separate from the large-map timing profiles.

To check the desktop FPS difference, alternate the handle indices on and off in
the same process, keeping both sets in memory. Use six pairs per scene, reversing
order between pairs. Allow 24 frames to settle, then measure 120. The median
paired change in mean frame time was −0.038 ms for the mixed scene and +0.002 ms
for 54 flasks. Both ranges crossed zero. The first mixed control had a slow
9.90 ms mean. The separate-launch slowdown did not repeat consistently in this
test. Avoid inferring a general performance allowance from this one model.

Local captures and logs are under `.shots/mercury/{old,new,paired}`. Open
`.shots/mercury/comparison.html` to compare the original and revised game views.
