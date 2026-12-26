# Integrated map detail, 22 December 2026

The [second pass](../../memory-bank/decisions/presentation-rendering.md#adr-752-integrated-map-resolution-and-optional-geometry-reductions-2026-12-22)
keeps native resolution when the integrated GPU has room. At travel zoom the rider, flag,
roof edges and paths separate more clearly. Forest flowers, grass and cutout leaves are sharper
but also look grainier on Low. The HUD stays at output resolution. The change in resolution
accounts for nearly all the visible difference in these two views.

## Integrated measurements

Godot 4.8 .NET Debug, Forward+ Vulkan 1.4.315 on the Ryzen 7 7700X integrated Radeon, adapter 1.
Local changes on e66c3863 including the [first pass](native-map-detail-2026-12-22.md) and
concurrent asset work. Low, Auto, native shadows, 15 m, VSync off. Compare the original
controller, the revised controller with original meshes, then both changes. Values are FPS
from mean wall time. One pass per column except the repeated forest control.

| Scene | Before | Resolution only | Both | Target |
|---|---:|---:|---:|---:|
| 720p idle, normal sight | 106.2 | 73.4 | 75.3 | 6 |
| 720p pan, normal sight | 63.7 | 43.0 | 42.6 | 6 |
| 720p forest, revealed | 13.7–13.9 | 11.6 | 11.3 | 4 |
| 1080p forest, revealed | 13.6 | 7.9 | 7.9 | diagnostic |

Use the [normal probe](../technical/performance.md#game-timing) with the same 256-square
Eight kingdoms seed 1 save. The 120 idle and 300 pan frames held 75% scale before and
100% after. Pan p95 rose from 29.6 to 49.8 ms. No final frame exceeded 166.7 ms.
Start took 5.23 s and the slowest of eight handovers took 322 ms. The final report's
largest scene reading was 690 MB against Low's 1,900 MB. Timing differences between
the two native runs are too small to establish a separate geometry cost.

For captures use the forest fixture from the same checks and the revealed Eight kingdoms
map with `map-adaptive.gd`, day 4, seed 42, player 1, hidden labels, fixed simulation at
24 Hz and 48 measured frames after settling. For 1080p omit `--output-720p`. The old buffer
was 960 × 540 at both output sizes. Native 720p forest GPU median went from 71.5 to
87.3 ms and p95 from 73.2 to 90.9 ms. With only geometry changed, Fixed Low at the
original 75% produced 13.84 FPS, inside baseline variation. Native 1080p took 126.2 ms
per frame on average. Neither final view needed a fallback. Sustained pressure and
recovery were exercised with synthetic GPU times in MapResolutionTests.

Compare RGB pixels in the 935 × 492 map area at (115, 55) on the 720p captures.
Changing resolution moved at least one channel by more than 16/255 in 21.53% of forest
pixels and 2.85% around the town. Changing geometry at native size affected 0.003%
and less than 0.001% respectively. The forest repeat matched exactly in this region.
Still frames cannot establish how fine foliage shimmers during motion.

## Static geometry

Start with the [130 paired models](geometry-pairs-2026-12-21.md). Reuse their reviewed
index buffers and surface fingerprints. Apply the [retention rule](../technical/geometry.md#lod-targets-for-future-models)
across each mesh, dropping the same edges from colour and depth. Review the
[38 candidates and final counts](integrated-map-detail-2026-12-22.csv) with `geometry-pairs.gd`
on the RX 7900 XT. At 50 px, yaw 0, the direct juniper mat switch lost a tip outside
the one-pixel tolerance, so it keeps both cuts. All 228 final size and yaw checks passed.

Of the 37 changed models, 13 keep full detail, 14 switch only at the far threshold
and 10 keep the middle mesh at distance. For one copy of each, middle triangles rose
from 70,207 to 70,710 and far triangles from 68,527 to 69,185. Compressed resource
bytes fell from 1,050,021 to 341,351. This measures file size. The native 720p forest
submitted 3,957 more visible primitives with the new geometry and unchanged shadow counts.

Verified 624 packs across all six affected families. In `material-deadwood.ewmap.json`,
the hanging crown, winter elm and twin birch cover the three outcomes. All 432 live
selector samples matched expected counts. The 12 switch captures in both directions
showed no coverage changes beyond one pixel. Keep the existing distance bands, hysteresis,
intake limits and silhouette checks. Review additional families before extending the change.

Local raw runs use `.perf/detail2-{base,scale,final}/game-run1/report.txt` and
`.shots/detail2-{base,repeat,scale,final,geometry}-{forest,normal}-{720,1080}/`
for the sampled conditions. The captures, counts and transition checks are in
`.shots/detail2-review.html`, `.shots/detail2-lods/` and `.shots/detail2-live/`.
