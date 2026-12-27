# Regional scenery on three adventure maps

[All 54 models](catalog.webp) · [Ten mesh comparisons](changes.webp) · [Game camera](camera.webp) · [Placements and triangle counts](levels.csv)

The desert, cursed and northern families now have one placement per model. The placements
tell a short story in each region. They fill existing blocked ground and leave the open paths,
quest entrances and items in place. All 54 remain available to map authors.

| Shipped map | Pieces | Distinct scenery IDs before → after | Scenery share of free ground | Locations |
|---|---:|---:|---:|---|
| [The Red Canyons](../../../tools/EternalWars.Tools.Maps/Maps/RedCanyons.cs) | 20 | 202 → 219 | 58% | The southern irrigation works, the farms at Dry Fork, the buried citadel and the Broken Shelf |
| [Barrowlands](../../../tools/EternalWars.Tools.Maps/Maps/Barrowlands.cs) | 16 | 233 → 247 | 61% | The banqueting hall and dead orchard on Hangman's Heath, the funeral approach to Lychgate and the lime kilns |
| [The Singing Stones](../../../tools/EternalWars.Tools.Maps/Maps/TundraStones.cs) | 18 | 198 → 215 | 57% | Food storage and hide racks in the east, the abandoned western fort, survey work near the moot and frost sorting in the north |

The gain in distinct scenery on each map is smaller than the number of placements because some
replacements took the last local example of a piece. Every displaced scenery ID still appears
in the shipped collection. The coordinates in the table download are zero-based object origins
on the surface. The camera may move a requested view to the nearest free tile.

## Reviewing the models

The nine over the provisional budget were the fan, gourd, melon plot, qanat shaft, salt mound,
wash, marl gully, crowberry and lichen. Broad gravel deposits, exposed rock beds and low
vegetation now carry their own ground contact. The ridges of the gourds follow the rind.
A tenth change gives the iron-stained spring a continuous water surface with a rusty margin
and a higher back bank. The remaining 44 keep their source meshes.

| Family | Original full | Full | Middle | Far | Below 33% of provisional budget |
|---|---:|---:|---:|---:|---:|
| Desert and wasteland | 64,528 | 58,157 | 49,109 | 33,333 | 10 |
| Cursed lands | 51,947 | 51,067 | 42,100 | 29,915 | 7 |
| Tundra and Stone Circles | 63,403 | 62,255 | 53,678 | 36,893 | 6 |
| Total | 179,878 | 171,479 | 144,887 | 100,141 | 23 |

All 54 pass intake and the 2 px² review. They also fit the [provisional volume budgets](../../technical/geometry.md#cell-budget-trial).
The 23 below 33% include structures with open spans, such as the roof of the oasis court and
the raised cache. Use the camera view to judge those gaps before adding more geometry.
The totals count one of each model. They do not measure simultaneous on-screen load.

Each model retains two reductions. Compare the full and reduced silhouettes at 160 and 50 px,
at −45°, 0° and +45°. All 324 comparisons passed. The 20 Fieldwork and 13 Understory meshes
keep every triangle within one texture region at all three levels. The other 21 use tiled
Weathered stone. The existing texture sets and preset selection stay in place.

## What reads from the game camera

The [paired frames](camera.webp) show High at the same camera positions before and after placement.
Eleven views covered the three maps. The three paired locations were also inspected on Low.

- In the canyons the gate and melon rows sit below the road, clear of the red crystals. The
  planted rows read more clearly at travel distance than the individual gourds.
- On the heath the hall and fountain sit below the cliff. The red crystals and the bend in
  the road remain distinct. The dark masonry is easiest to see against open ground. The
  pool by the kilns has a continuous surface in the close view.
- In the eastern camp the food store and drying racks leave the road and the two piles of
  gold visible. The western fort sits below the approach. At the moot, the survey site
  leaves the route between the stones open.

Godot reported texture identifier warnings on existing ore and lumber mines in both sets of
maps. It resolved the textures by path. One Low capture of The Red Canyons stalled on exit
after writing all 45 frames. An isolated repeat completed normally.

## Reproducing the map checks

1. Rebuild the [regional models and obstacle levels](../../technical/geometry.md#reusable-assemblies).
   Run the geometry audit, check the atlas regions and rerun the six views per model.
2. Follow the [map recipe checks](../../technical/map-composing.md#keeping-a-finished-layout).
   Rebuilding all 16 maps reproduces the shipped files. Against the maps before integration,
   only 54 scenery definitions change. The overview images, relief, terrain, roads, object IDs,
   entrances, non-scenery objects and per-seat fairness measurements match.
3. Run `ShippedMapFilesTests`. The regional cases check distinct pieces, passable approaches
   through the existing reachability checks and suitable ground under every occupied cell.
4. Compare the [simulator](../../technical/simulator.md) on both versions of each map with
   `game --map <file> --seed 1 --runs 20 --days 28`. The 60 paired runs had the same command
   counts, fights, standing armies, resources, survivors and results, with no refused commands.
   Ignore the state digest when comparing reports because it includes scenery identities.
   Only one of the 60 games ended by week four. The existing seat differences remain, including
   nine early losses for Green on The Singing Stones. These runs check for changes in play
   and do not establish long-term balance.
