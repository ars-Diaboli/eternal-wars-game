# Loose resources and treasure

[Before and after, including a 45° turn](comparison.webp) · [Travel and overview on three quality presets](distance.webp)

The six piles and ordinary treasure chest use **14,676 triangles at full detail**, down
from **32,370** for one of each at `13dd6f8e0`. The largest savings came from removing
buried coin faces, overlapping timber strips and hidden chest parts. Ore, sulfur and
crystal gained geometry where it changes the silhouette. No model needs an intake exception.

## What to look for

| Pickup | Near the object | At travel distance |
|---|---|---|
| Ore | The [iron seam](ore-detail.webp) crosses the crown with a weathered edge and continuous highlights. | A silver streak breaks up the dark heap. |
| Sulfur | Yellow crust breaks into pale chalk and ochre fragments. | The uneven yellow mass reads differently from stacked gold. |
| Mercury | A dark liquid line separates the silver from the glass shoulder. | The cork and brass bands outline the flask on snow. |
| Crystal | Cloudy fractures run through uneven ruby shards on a dark base. | One tall, leaning point carries the red silhouette. |
| Gold | Worn coins have recessed fields and raised suns. | The spill follows the slope so uphill coins remain visible. |
| Lumber | Short branch stubs and staggered cuts interrupt the bark. | Six cut ends with dark growth rings identify the unbound stack. |
| Treasure chest | The arched oak lid shades the coins and small cut jewels. | The teal crest and brass rim distinguish the open chest. |

The darkest low-resolution pairing is lumber or ore on lava. At 720p the cut ends and
the silver seam carry most of the contrast. Check both beside dark ground cover before
reducing either silhouette further. The small black shape beside the ore on snow is
also present in the original camera frame.

## Geometry review

Counts are triangles per model. The last column gives the share of full-detail triangles
projecting below 2 px² at 15 m and 2560 × 1440, averaged over the reference yaws.
The [quarter-cell allowance](../../technical/geometry.md#cell-budget-trial) remains advisory.

| Model | Original | Full | Middle | Far | Intake cap | Cell allowance | Below 2 px² |
|---|---:|---:|---:|---:|---:|---:|---:|
| Ore | 1,104 | 1,440 | 1,356 | 1,150 | 3,000 | 3,000 | 54.17% |
| Sulfur | 1,092 | 1,428 | 1,246 | 1,064 | 3,000 | 4,500 | 45.68% |
| Mercury | 2,844 | 1,946 | 1,834 | 1,722 | 3,000 | 4,500 | 61.75% |
| Crystal | 700 | 1,256 | 1,156 | 1,084 | 3,000 | 4,500 | 44.69% |
| Gold | 10,128 | 2,928 | 2,514 | 2,102 | 6,000 | 3,000 | 68.88% |
| Lumber | 5,880 | 2,730 | 1,880 | 1,032 | 3,000 | 3,000 | 70.44% |
| Treasure chest | 10,622 | 2,948 | 2,696 | 2,450 | 3,000 | 4,500 | 81.90% |
| Total | 32,370 | 14,676 | 12,682 | 10,604 | | | |

All seven pass the intake and small-triangle checks. Mercury and lumber exceed their
initial 1,440-triangle travel aims at full detail. The flask keeps an uninterrupted
glass silhouette and the logs keep the growth rings that disappear in the texture alone.
The [previous chest comparison](../interactables-2026-12-26.md) documents the features
that justified the earlier exception. The replacement retains them under 3,000 triangles.

## Camera and rebuild checks

- The sheets use native-size crops from the game camera on the same tiles, with the
  same light and seed. The close views use 7 m, travel uses 15 m and overview uses
  28 m. High and Medium use 2560 × 1440. Low uses 1280 × 720.
- The [shared finishes](../../technical/asset-pipeline.md#loose-resources-and-treasure)
  bound 1024 px maps on High and Medium and 256 px on Low. Coin reflections, the glass
  skin and crystal interiors use shaders. The mine workshops keep their original recipes.
- At 160 px and 50 px, each adjacent pair was checked at −45°, 0° and 45°. Across
  42 comparisons, one changed pixel on crystal fell outside the one-pixel margin.
  None fell outside two pixels.
- Regeneration matched all 16 pickup GLBs byte for byte. The game, editor and harness
  each verified all 17 entries in the pickup geometry group. The editor view and
  collection sequence were checked separately. Geometry counts measure mesh work.
  Frame time and memory were outside this comparison.
