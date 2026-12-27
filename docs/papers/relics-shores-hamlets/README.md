# Relics, shorelines and village scenery

[Ten examples](shortlist.webp) · [Travel view](travel.webp) · [Close view](close.webp) · [All 93 geometry records](levels.csv)

The [visual inventory](../scenery-review-2026-12-26/README.md) numbers identify the models.
Each pair shows the earlier mesh on the left and the revised one on the right. The studio views
use full detail. The game views use the normal distance switches. Map keys, terrain choices,
occupied cells and placement scales are unchanged. This review covers scenery only.

![Ten pairs including the arch, boats, pool, loom, minerals, bones and roofs](shortlist.webp)

## All comparisons

The totals count one copy of each mesh. They describe the asset library. The number drawn in
a frame depends on placement, visibility and camera distance.

| Family | Models | Original | Full | Middle | Far | Detail to inspect |
|---|---:|---:|---:|---:|---:|---|
| [Ruined relics](relic.webp) | 19 | 83,295 | 51,055 | 45,832 | 37,804 | Individual stones around the arch, stems hanging over the lintel and overlapping hull planks |
| [Shoreline obstacles](shore.webp) | 7 | 60,018 | 29,870 | 26,611 | 20,099 | The exposed pool, kelp ribbons and salt along wet timber |
| [Rural equipment](rural.webp) | 12 | 101,064 | 65,235 | 55,227 | 43,267 | A sagging net, four woven diamonds and road dust on the wheels |
| [Common rocks and mineral beds](rock.webp) | 11 | 78,152 | 44,990 | 34,074 | 23,077 | Blades between river stones, embedded iron and fractures across the larger boulders |
| [Desert buttes](butte.webp) | 8 | 93,890 | 76,750 | 55,161 | 35,309 | Uneven capstones, displaced strata and worn ledges |
| [Large remains](beast.webp) | 12 | 141,582 | 128,189 | 109,829 | 75,534 | Uneven rib lines, stained bone near the ground, pale exposed edges and preserved silk |
| [Houses and mills](house.webp) | 24 | 358,985 | 337,685 | 260,246 | 180,645 | Slight sag between gables, moss, soot and damp at the foot of the walls |
| **Total** | **93** | **916,986** | **733,774** | **586,980** | **415,735** | **20% fewer triangles at full detail** |

## In play

Compare the seven sites at [travel zoom](travel.webp) and [four wheel steps closer](close.webp).
Each pair uses the same scene, lighting and camera at seed 42. The crops retain the original
pixel scale from 1920 × 1080 frames. Look for the following details.

- The ivy-covered ruins read as separate blocks of stone on grass. In shadow the ivy blends
  into the grass. The broken column and stair outline carry most of the distinction at travel zoom.
- The clear patch of water distinguishes the kelp basin from the stranded hull. In the field,
  the kiln and thatch are darker against the soil. The cloth pattern is easiest to see up close.
- On dry ground the cluster of iron follows the rocks underneath it. The desert arch retains its
  opening. Space between the ribs keeps the largest skeleton legible against similar coloured earth.
- The holes in the croft roof remain visible. The turf and straw roofs have more subdued colour
  than the originals. Changes to intact buildings are subtler than those to the ruins.

## Geometry and materials

The [geometry table](levels.csv) records the current intake cap, provisional block budget and
percentage of triangles smaller than 2 px² at travel zoom at 2560 × 1440. All 93 pass the intake
and projected area checks. The highest small-triangle share is 87.68% on Broken Jetty (478).
All have two useful reductions. The installed meshes passed **558 comparisons** at 160 and
50 pixels from three headings. The game, editor and 2D harness verified the model indices and
the complete obstacle and scenery groups.

Of these meshes, 34 previously exceeded the block budget and none now do. **24 are below 33%**.
For 20 of them the intake cap itself is below that mark. Raised Granary, Communal Bakehouse,
Whale Skeleton and Stranded Whale Ribs retain their open spaces. The lower bound remains a
review aid. Across the original 1,078 non-interactive meshes, 13 remain above the provisional
budget and 345 are below 33%.

The [build instructions](../../technical/asset-pipeline.md#relics-shorelines-and-village-scenery)
cover seven new assemblies and 86 fitted meshes. Seven sets of unused private textures were
retired in favour of existing shared sheets. The other meshes keep their material assignments.
All 93 rebuilt byte-for-byte, including the two catalogue models. The staged material build
matched all 19 catalogue GLBs. The texture check and the vehicle and fishing assembly tests passed.

## Render and performance checks

All six Direct3D 12 smoke scenes passed sequentially on an RX 7900 XT. They covered game and
editor landmarks, Medium and Low scenery, editor nature and the battle harness. Three parallel
Direct3D runs stalled. Vulkan saved the camera images but reported a display surface error on
this machine. The switch comparisons also passed independently on Direct3D 12.

The dense High test used the 192 × 192 eight-player map at seed 1 with 20,149 objects.
The game ran at 1920 × 1080 on Direct3D 12.

| Run | Idle FPS | Pan FPS | Start | Slowest viewer switch |
|---|---:|---:|---:|---:|
| First | 456.8 | 627.0 | 10.57 s | 1,774 ms |
| Second | 442.6 | 616.8 | 4.13 s | 319 ms |

The first run missed the 7 s start and 400 ms switch budgets. The second passed. These
whole-map measurements cannot isolate the cost of the 93 models.

The dense editor at 1600 × 900 encountered the same Vulkan surface error. Two Direct3D 12
runs exhausted the default resource descriptor heap. A diagnostic run with
`rendering/rendering_device/d3d12/max_resource_descriptors` temporarily set to 1,000,000
completed without rendering errors. It averaged 94.8 FPS painting and 553.4 FPS idle, using
4,069 MB of video memory at the end. The override was removed. Dense editor performance
with the standard settings remains unverified on this machine.
