# Natural scenery in repeated terrain

The [map sample](comparison.csv) contains the same 16 scenarios and 48 template runs as
the [composition review](../scenery-composition/README.md). Every new model and all
eight previously absent pieces appear on at least one shipped map. Across the collection
all 631 obstacles with their own rows in [scenery-models.csv](../../../src/Core/data/scenery-models.csv)
appear. The [generator](../../design/random-maps.md#free-paths-and-obstacle-fill) records
the new scenery definitions in version 42 (ADR-796).

| Sample | Scenery placements | Changed definitions | Distinct models | Nearby repeats | Triangles at maximum detail |
|---|---:|---:|---:|---:|---:|
| Shipped | 18,454 | 592 | 998 → 1,045 | 540 → 356 | 119,244,963 → 118,674,420 |
| Generated | 102,352 | 4,305 | 737 → 773 | 8,878 → 5,976 | 527,287,962 → 524,033,388 |

No map gained nearby repeats. The largest increase in total geometry was 0.082% on
The Singing Stones. These counts describe the full maps. They do not measure frame
time, visibility, foliage overdraw or memory use.

Of the 592 changes on shipped maps, 555 use the new models and eight introduce
the missing pieces. The remaining 29 are other natural scenery choices around
the revised scenes. All 4,305 changes in the generated sample use the new models.

## Model sheets

| Family | Models | Shipped placements | Generated placements | Example on a shipped map |
|---|---:|---:|---:|---|
| Ice and snow | 5 | 5 | 635 | Glacier Crown, broken shelf and glacier table |
| Volcanic ground | 5 | 6 | 461 | Cinder Caldera, snag and ash bank |
| Fungi | 5 | 66 | 1,299 | Deepdelve, shelf fungi below Shaft Two |
| Fissures | 6 | 60 | 24 | World’s Edge, split bedrock on the lower level |
| Mounds | 4 | 7 | 241 | The Crownlands, warren and exposed roots |
| Conifers | 4 | 401 | 1,023 | World’s Edge, mixed pine stands |
| Understory | 5 | 5 | 283 | The Old Wood, brash and regrowth by the woodcutters |
| Cursed vegetation | 5 | 5 | 339 | The Dragon’s Graveyard, a dying grove |

[Ice, volcanic ground, fungi and fissures](models-1.webp) · [Overhead view](overhead-1.webp)

[Mounds, conifers, understory and blight](models-2.webp) · [Overhead view](overhead-2.webp)

All 39 are non-visitable obstacles. The three long faults occupy a line of three
cells. The other three leave two opposite corners open. The remaining 33 occupy
one cell each. The pine crowns can overhang the cell while the base stays inside.
The [authoring brief](brief.csv) gives estimates at 2560 × 1440. The [audit and
level counts](levels.csv) give measured values.

The 39 full meshes total 67,706 triangles, dropping to 57,409 and 45,720 at the
two adaptive levels. Each retains both cuts. The paired silhouette checks cover
three angles at 50 and 160 pixels per model. The travel views stay within one
pixel and the larger views within two. All fit both the intake and provisional
budgets. The highest share below 2 px² at travel zoom is 74.66%.

The scenery reuses existing textures. Tiled chalk, slate and basalt use 512 px
sources. The organic atlases use 1024 px sources. Both have 256 px light versions.
The masked pine needles remain intact as bark and branches simplify.
See [rebuild instructions](../../technical/geometry.md) and the [scenery catalog](../../../src/Core/data/scenery.csv).

## Eight pieces returned to the shipped maps

| Map | Origin on the surface | Scenery |
|---|---|---|
| Saltfen Causeway | (37, 24), (38, 25) | Papyrus bar, hollow stumps |
| Riverlands | (72, 98) | Sunken logjam |
| The Drowned Kingdom | (33, 41), (34, 42) | Mossy shoal, rockbound mangrove |
| Barrowlands | (44, 8), (46, 12) | Silent belfry, rose window |
| World’s Edge | (36, 40) | Ridge and talus |

[Five game-camera views](restored.webp) show these placements. Coordinates are zero-based
origins. The camera centres on a nearby free tile when the target cell is blocked.
The [terrain views](landscapes.webp) and [generated examples](generated.webp) use
the same High preset at 2560 × 1440. The images use crops from the game with fog lifted.
Broken shelves and weathered trees interrupt the rows of pale quartz on ice. Pale caps
and dark trumpets separate the fungi from the blue cave floor. Charred wood has lower
contrast against the volcanic ground. The last generated pair checks that the sulphur
and artefact remain visible behind low plants beside a sealed treasure pocket.

## Repeating the comparison

1. Use `8ac1e8783` as the baseline. Compose all [shipped scenarios](../../technical/map-composing.md)
   with overview pictures. Compare by object ID. All 16 overview images match byte for byte.
2. Run `EditorMapGenerator.Generate` on all 12 templates with seeds 1 through 4.
   Use the smallest supported size and all players, except the largest size for seed 3
   and the minimum player count for seed 4. Attempt numbers and counts of problems
   and validation issues match the baseline.
3. Compare every map field. Only scenery definitions and the generated version in
   the description change. Occupied offsets, orientations, positions, IDs, terrain,
   interactables, routes and starts match. The two AI workload checks retain their
   command and work counts. The saved scenery IDs change the map digests.
4. Resolve the visible model names with `SceneryDressing.Of` and `SceneryVariants.Select`.
   Use the base ID for the family fallback. Sort each placement’s names, preserving
   duplicates. Visit origins by level, row and column. Count a placement once if an
   earlier identical combination is within three tiles in both axes on the same level.
   This ignores differences in scale, rotation, finish and lighting. Include deliberate
   repetitions such as planted orchards. Expand shared meshes and wall segments for
   the geometry totals, as in the composition review.
5. Run the simulator with `maps --maps 4 --days 14 --density 0`. This is a separate
   sample using the simulator's size rotation. All 48 runs passed generation, connectivity,
   validation, play and replay checks. Import and verify the obstacle resources in each
   app, then run the game and editor landmark scenes. Camera logs on both revisions
   show the same fallback to file paths for two quarry textures.
