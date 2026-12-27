# Adventure map model review

**26 December 2026 · Baseline `8f2d6482` · High preset**

Use the **model key** when comparing a later build. Numbers in this paper identify the baseline
images. The [inventory](inventory.csv) records the mesh, shown variant, placement used for the
budget, triangle counts, texture sources and surfaces without an image. The [family table](families.csv)
groups the 1,078 non-interactive meshes into 49 families. The [production brief](brief.csv) isolates
the 52 meshes using the generic stone finish in this sample.

## Reworked landmarks

Follow the family links for **all 52 before and after comparisons**. Each pair uses the same
orientation and lighting. The [level counts](levels.csv) include both reductions, the two budgets
and the share of small triangles for each model.

| Family | Models | Original triangles | Revised full | Medium | Low | Below 33% |
|---|---:|---:|---:|---:|---:|---:|
| [Springs and winter plants](springs.webp) | 14 | 134,617 | 83,559 | 70,360 | 50,285 | 2 |
| [Volcanoes and vents](volcanic.webp) | 13 | 100,207 | 109,167 | 87,775 | 60,149 | 11 |
| [Ice and crystals](ice.webp) | 16 | 100,319 | 129,179 | 104,450 | 73,523 | 15 |
| [Abandoned workings](workings.webp) | 9 | 59,859 | 51,571 | 47,277 | 30,797 | 9 |
| **Total** | **52** | **395,002** | **373,476** | **309,862** | **214,754** | **37** |

![Ten comparisons from the four families, before on the left and after on the right](shortlist.webp)

Compare the same six sites beside the hero at [travel zoom](travel.webp) and [close zoom](close.webp).
The game views include unchanged neighbours 113 and 136. Check the cold spring’s uphill rim, the
colour of small fruit against snow, the gaps between ice plates and the line of the tram rails.
Heather and berries remain subdued in shadow. The warm seams should end at the vent walls.

The **High, Medium and Low** comparisons use four of the same locations at [travel zoom](presets.webp)
and [close zoom](presets-close.webp). The separate ice plates and the caldera's glowing cracks
remain easy to distinguish on Low. Heather tips and the narrow rails beside the wagons are harder
to pick out. These captures change the whole graphics preset, including terrain and shadows.

The four families now use separate [materials and construction methods](../../technical/asset-pipeline.md#springs-vents-ice-and-abandoned-workings).
All 52 meet the current intake cap and projected-area check. Of the 37 below the advisory floor,
22 cannot reach it within the intake cap. Fifteen fall inside the window and none exceed it.
The three views at each of the two geometry switches passed all 312 silhouette comparisons.
The 5.4% reduction in full-detail triangles measures this set once each. It does not predict
frame rate or texture memory on a populated map.

## What stood out in the baseline

All counts and plates below refer to the original review. Use the table above for the revised set.

The cold spring and heather court are inside the geometry window. The winterberries exceed it.
All three look artificial for the same reasons. The flowers and berries repeat like beads, the
waterline has straight sides, and bare winter branches share their fine grain with rock.
Fix the outlines and the material assigned to each part before adding small triangles.

![Sixteen examples with model numbers and full-detail triangles against the quarter-cell allowance](priorities.jpg)

| Order | Family | Meshes in the brief | What to change | Examples |
|---|---|---:|---|---|
| 1 | Springs, heather and winter plants | 14 | Break up the basin wall, stain wet margins, bend stems, leave gaps through sprays and gather snow unevenly. | 58, 79, 95 |
| 2 | Volcanoes, vents and scorched wood | 13 | Break the repeated pipes and radial cone. Recess hot seams under cooled crust. Split charred trunks along the grain. | 38, 73, 228 |
| 3 | Glaciers and cave minerals | 16 | Tip and fracture ice slabs. Vary crystal habit, inclusions, snow cover and the contacts between fragments. | 44, 94, 106 |
| 4 | Abandoned mine equipment | 9 | Separate rust, timber, spoil and coal. Expose flanged wheels, rope, broken sleepers and joints at travel zoom. | 82, 91, 124 |

These are **52 unique meshes**, selected by the actual High albedo binding. The family names cover
more models than that filter. For example, Brimstone Spring (137) and Collapse at the Adit (136)
also merit attention, but use other images. Salt Ridge (888) receives a terrain override. Working
mines and other interactables are deferred.

## What the camera shows

Nine diagnostic maps on the High preset at 1920 × 1080 compare the same placements at
[travel](scenes14.jpg) and [close zoom](scenes25.jpg). Each panel is a crop. Use these to judge
relative prominence beside the rider and the surrounding terrain. The studio plates below enlarge
small props and expose buried banks.

![Nine travel-zoom samples on ice, coal, lava, snow, underground, moorland, forest, water and shore](scenes14.jpg)

## Baseline geometry

| Population | Below 33% | 33–100% inclusive | Above 100% | Total |
|---|---:|---:|---:|---:|
| Scenery, quarter-cell allowance | 335 | 460 | 283 | 1,078 |
| Scenery and interactables, quarter-cell allowance | 519 | 470 | 288 | 1,277 |
| Scenery, current intake cap | 56 | 555 | 467 | 1,078 |
| All runtime meshes, current intake cap | 131 | 675 | 780 | 1,586 |

The 618 scenery outliers include **160 below 33% whose intake cap prevents reaching that floor**.
The [quarter-cell trial](../../technical/geometry.md#cell-budget-trial) guides comparison. Keep
the [intake limits and 2 px² check](../../technical/geometry.md#authoring-limits). The fitted
sizes in the brief use occupied cells and the 15 m travel camera at 2560 × 1440. Each LOD0 cap
covers all surfaces together. Keep the blocked footprint, height, pivot and absence of an entrance.
The target for the first travel level is a guide. Do not spend a large allowance merely to fill it.

| Example | LOD0 / quarter-cell | Use | Reading |
|---|---:|---:|---|
| 228 Ember caldera | 10,153 / 189,000 | 5.4% | At 302 px the smooth slopes and bright pool stand out. Intake allows 20,000. |
| 765 Drowned basalt pinnacles | 3,644 / 64,000 | 5.7% | Keep the broken crest as a reference. |
| 330 Post windmill | 10,207 / 144,000 | 7.1% | Sailcloth, timber and masonry already separate well. |
| 506 Crocodile skeleton | 9,999 / 1,000 | 999.9% | At 47 px, 98.69% of triangles fall below 2 px². Preserve the skull and tail. |
| 670 Sea holly | 14,240 / 2,000 | 712.0% | At 41 px the flower heads matter more than crowded interior leaves. |
| 579 Kelp basin | 13,141 / 2,000 | 657.1% | Compare the waterline and outline before cutting submerged geometry. |

Stormfall (696), Old Root Crag (619) and Pine Gate (626) have the largest absolute scenery
overages at 16,757, 16,654 and 16,316 triangles. They outrank the small skeleton for potential
savings per instance. The inventory does not weight placement frequency or measure frame cost.

## Baseline texture coverage

All 1,078 scenery meshes have at least one base-colour image. The 52 using
`setpiece_stone_albedo.png` include 36 below, 13 inside and three above the window.
The scan found 281 with no image larger than 256 px and 227 without a detected normal map.
These counts overlap. A small texture can be appropriate for a tiny object.

Fifteen scenery meshes have 16 surfaces without a base image. Six are leaf surfaces (39, 47, 58,
60, 79, 83). The rest are water, magma or ghostfire. Check effects in context. All 190 in-game
ground covers have images. The 30 untextured source meshes feed the ground-cover bake. A shader
draws the gold pile. Neither case indicates a missing runtime asset.

## Following passes

The [surface detail review](../scenery-materials/README.md) follows 55 models through both texture
sets and measures which texture findings remain across the 1,078 non-interactive previews.

See the [woodland, treeline and wetland comparison](../woodland-wetlands/README.md) for all 86
reworked models, including Scarlet Toadstools (667), Fungal Colony (543), Fern Nurse Log (613),
Snapped Birch (683), rice beds (805) and arrowhead leaves (792).

The [dry vegetation, animal remains and rock comparison](../scrub-remains-rocks/README.md)
follows 125 models through both geometry switches. The camera pairs include the deer scrape
and saplings (878) against the forest floor.

The [blight, burial grounds and tree comparison](../blight-graves-groves/README.md) covers
147 meshes including Hollow Elder (463), Graveyard Gate (552), White Willow (282), Gnarled
Oak (303) and Uprooted Giant (648). It includes eight travel and close views.

The [relics, shorelines and village scenery review](../relics-shores-hamlets/README.md)
compares 93 models, including Drowned Arch (538), Kelp Basin (579), Warp-weighted Loom (790),
Iron Nodules (887), Ribbed Wash (641) and Turf-roof Longhouse (334). See its seven camera pairs
and geometry table for the current model counts.

## Baseline plates

Each plate shows one representative finish per unique mesh in Godot, with the highest geometry
level fitted to the frame. Blue means below 33%, green within the window and orange above.
Unrated entries include guards (1278–1466), artifacts (1467–1586) and raw bake inputs (1587–1772).
Scenery ends at 1078. Interactables occupy 1079–1277. Each record appears once.

[1–96](models-0001.webp) · [97–192](models-0097.webp) · [193–288](models-0193.webp) · [289–384](models-0289.webp)

[385–480](models-0385.webp) · [481–576](models-0481.webp) · [577–672](models-0577.webp) · [673–768](models-0673.webp)

[769–864](models-0769.webp) · [865–960](models-0865.webp) · [961–1056](models-0961.webp) · [1057–1152](models-1057.webp)

[1153–1248](models-1153.webp) · [1249–1344](models-1249.webp) · [1345–1440](models-1345.webp) · [1441–1536](models-1441.webp)

[1537–1632](models-1537.webp) · [1633–1728](models-1633.webp) · [1729–1772](models-1729.webp)

For a repeat audit, run `dotnet run --file tools/geometry-audit.cs -- --review .shots/scenery.csv`.
Join by mesh path. Compare `100 × triangles` against `33 × cell_cap` and `100 × cell_cap` before
rounding. Leave rows without a cell cap unrated. Inspect the material assigned after the terrain,
shared-finish and texture-tier lookups, including vertex tint and cutouts. A raw GLB reference can
give the wrong answer. Compare unchanged lighting, placement and camera before ranking later work.
