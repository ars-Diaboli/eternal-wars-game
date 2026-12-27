# Walkable ground cover at travel zoom

The [inventory](inventory.csv) covers all 190 walkable models. Of the 137 above their historical
intake cap and the 146 flagged for small triangles, 121 appeared in both groups. We reduced the
162 distinct meshes and kept the other 28 intact. The geometry audit now reports **zero**
in both columns for cover. Intake limits, camera settings and the 2 px² threshold stayed fixed.

![Before and after for the shell, gravel, stone and bone models](sample.webp)

## What changes on screen

The [game and editor views](camera.webp) show the nature scene at travel zoom, closer to the
hero, at the edge of the grass and on the remains field. The patches stay at the same scale
and still leave the route, adjacent scenery and hero readable. The studio comparisons below
enlarge each piece separately to make the trade-offs visible. High appears on both sides.

The whelk spans about seven pixels at travel zoom. Its new aperture, lip and spire use 82
triangles together. The shell fans retain the hinge and radial grain. The long bones keep
the wider ends, and the jaw retains two rows of teeth. Gravel uses fewer bevels and several
wider pieces. Some fragments disappear. The enlarged views show more angular pebbles,
coarser frost and salt clusters, fewer flower petals and wider blades. Use the camera views
to judge whether a detail needs restoring. Each family links to all its before and after pairs.

| Family | Changed / total | Before | After | Saved |
|---|---:|---:|---:|---:|
| [Gravel, chips and soil](scatter.webp) | 18 / 21 | 18,917 | 10,061 | 46.8% |
| [Shores, reeds and wet ground](coast.webp) | 21 / 22 | 18,923 | 7,828 | 58.6% |
| [Remains, ice and volcanic fragments](remnants.webp) | 16 / 16 | 13,292 | 4,022 | 69.7% |
| [Exposed stone and lichen](stone.webp) | 14 / 24 | 20,414 | 13,866 | 32.1% |
| [Wood, roots and forest litter](wood.webp) | 18 / 24 | 18,414 | 9,343 | 49.3% |
| [Broad leaves, ivy and leaf litter](leaves.webp) | 20 / 24 | 17,460 | 8,153 | 53.3% |
| [Mushrooms and fungi](fungi.webp) | 7 / 8 | 7,464 | 3,807 | 49.0% |
| [Grasses, rushes and ferns](grass.webp) | 16 / 17 | 12,680 | 6,299 | 50.3% |
| [Flowers](flowers.webp) | 16 / 16 | 12,613 | 5,654 | 55.2% |
| [Scrub, berries and rosettes](scrub.webp) | 16 / 18 | 16,620 | 8,437 | 49.2% |
| **All cover** | **162 / 190** | **156,797** | **77,470** | **50.6%** |

## Geometry and materials

Counts below include one copy of each mesh. The pack and its 190 distance resources total
7,042,655 bytes, down from 14,244,951 bytes. These are file sizes. The on-screen cost depends on
the number and distribution of instances.

| Detail | Previous triangles | Current triangles |
|---|---:|---:|
| Full | 156,797 | 77,470 |
| Middle | 144,011 | 75,733 |
| Far | 129,562 | 67,273 |

With the [existing switch rules](../../technical/geometry.md#lod-targets-for-future-models),
44 meshes retain two reductions, 95 retain one and 51 share one mesh at all distances.
All 162 changed pieces use fewer triangles at the far distance than their previous far mesh.
The 28 untouched meshes keep their original buffers. After the [bake](../../technical/asset-pipeline.md#walkable-ground-cover),
a clean catalog rebuild reproduced all 162 sets of indices. Game, MapEditor and Harness2D
verified all 190 packed resources, including the depth buffers.

The rendered test compared adjacent bands at 160 and 50 pixels at three headings.
All 1,140 comparisons passed. No changed silhouette pixel exceeded the two-pixel tolerance
at 160 or the one-pixel tolerance at 50. This test measures distance transitions within
the current pack. The galleries compare the old pack with the new one.

Godot rendered all 570 model and preset combinations. High used 512 px colour and Medium
and Low used 256 px. The [same 110 models](../ground-cover-tiers/finishes.csv) used normal
maps on High and Medium. Low used none. No texture assets, placement rules or map files changed.

## Dense map checks

Godot 4.8, Direct3D 12, RX 7900 XT, High, Eight kingdoms seed 1, 192 × 192 on two levels.
The game used normal sight at 1920 × 1080 and 15 m. The 1600 × 900 editor built 37,093
cover instances. As in the previous scenery measurement, the editor test temporarily used
a Direct3D resource descriptor limit of 1,000,000. The project keeps its original setting.

| Measurement | Previous scenery run | Repeat 1 | Repeat 2 |
|---|---:|---:|---:|
| Game panning, FPS | 616.8 | 617.1 | 585.7 |
| Editor painting, FPS | 94.8 | 86.9 | 80.3 |
| Editor at end, video MB | 4,069 | 4,051 | 4,051 |
| Editor at end, primitives | 1,833,890 | 1,828,199 | 1,828,199 |

Both repeat runs met the required budgets in both apps. The first game attempt had a 705.5 ms
player handover against 400 ms and reported an increase of 615 nodes outside the scene tree.
The next run passed. The two repeat runs peaked at 334.8 and 363.9 ms with no further increase
in that count. The first editor attempt took 81.3 ms on a validation frame against 50 ms.
The repeats took 19.6 and 20.4 ms. These timings do not establish the cause of the initial
stalls. The smaller geometry pack has no demonstrated whole-map FPS gain.
