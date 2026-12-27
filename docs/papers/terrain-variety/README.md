# Scenery for five underrepresented terrains

[All 22 models](models.webp) · [Overhead view](overhead.webp) · [Game camera](camera.webp) · [Fitted brief](brief.csv) · [Placement and geometry data](levels.csv)

Each new obstacle appears once on a shipped map and is available in the editor. The table counts
base definitions whose terrain list includes the named ground. It excludes mirrored copies.
The basalt colonnade fits both Lava and Coal Mine, so the five rows gain 23 choices from 22 models.
The [catalog](../../../src/Core/data/scenery.csv) has 660 base definitions.

| Terrain | Before | Now | Map | New pieces on that map |
|---|---:|---:|---|---|
| Ice | 23 | 29 | Glacier Crown | Pressure crack, frozen waterfall, overturned freight sledge, glacier cave, ice shaft and fishing shelter |
| Stone Circles | 37 | 41 | The Singing Stones | Ceremonial avenue, burial cairn, fallen monolith with an empty socket and cup-marked offering stone |
| Coal Mine | 41 | 46 | Deepdelve | Ventilation tower, terraced spoil heap, collapsed gallery and derailed coal tub |
| Lava | 49 | 53 | Cinder Caldera | Basalt columns, cooling flow, sulfur chimneys and a volcanic bomb in its impact hollow |
| Beach | 66 | 70 | Shattered Coast | Wave-cut sea stacks, wrecked stern, tidal pools and a buried capstan |

Across the 16 shipped maps, distinct placed scenery IDs rose from 820 to 842, counting
variants. Every displaced ID still appears somewhere in the collection. Glacier Crown
gained six distinct IDs, Cinder Caldera and Shattered Coast gained four each, and
Deepdelve and The Singing Stones gained three each.

## Reading the map

The [seven game views](camera.webp) are crops from High at 2560 × 1440. Numbers refer to the
rows in [levels.csv](levels.csv). Coordinates are zero-based object origins. The camera can
centre on a nearby free tile.

- On Glacier Crown the broken ice connects the waterfall to the cave. The stranded sledge
  and shelter sit off the road in a separate camp.
- On The Singing Stones the avenue and its toppled end stone form a single line. The burial
  cairn stands apart. The gap between the rows of stones is decorative and remains blocked.
- In Deepdelve the tower and broken roof timbers distinguish the abandoned workings. The
  coal tub and spoil blend into the dark ground at travel distance.
- In Cinder Caldera the broken tops of the columns stand out against the lava. The cooling
  flow and impact hollow have lower contrast under the red light.
- On Shattered Coast the stern ribs face the water. The shallow pools sit on dry beach
  cells and leave the sea route unchanged.

All 22 placements reuse blocked footprints. The recipes reserve them for authored scenes.
The seeded generator keeps its existing selection. No interactive entrances, rewards or
movement rules change.

## Geometry and materials

| Family | Models | Full triangles | Middle | Far |
|---|---:|---:|---:|---:|
| Ice | 6 | 20,246 | 15,857 | 11,072 |
| Stone Circles | 4 | 9,379 | 7,832 | 5,421 |
| Coal Mine | 4 | 15,391 | 13,615 | 10,238 |
| Lava | 4 | 11,632 | 10,014 | 6,544 |
| Beach | 4 | 10,363 | 9,438 | 6,805 |
| **Total** | **22** | **67,011** | **56,756** | **40,080** |

The [brief](brief.csv) records the estimates before fitting. The [measured values](levels.csv)
include the final intake cap and provisional volume budget. All 22 fit both limits and pass the
small-triangle check. Each keeps two distance switches. All 132 silhouette comparisons passed
at 50 and 160 pixels across three angles.

Seven models share the 1024 px Fieldwork atlas. The other fifteen use the 512 px chalk scree,
slate or basalt sets. All reuse existing colour, normal and packed material maps with 256 px
light variants. The new meshes and distance data together occupy 7,926,644 bytes before import.

## Reproducing the checks

1. Follow the [model build and geometry checks](../../technical/geometry.md#reusable-assemblies).
   Check each distance level for silhouette loss and triangles crossing atlas regions.
2. Follow the [map recipe checks](../../technical/map-composing.md#keeping-a-finished-layout).
   Rebuilding all 16 maps changed only the 22 selected scenery definitions. The overview images
   matched byte for byte. Run `SceneryArtTests` and `ShippedMapFilesTests` to check the art,
   footprints and terrain coverage.
3. Compare the [simulator](../../technical/simulator.md) on the five maps before and after the
   substitutions with `game --map <file> --seed 1 --runs 20 --days 28`. All 100 pairs had
   identical gameplay results and no refused commands. State hashes include scenery IDs.
   Only one game reached a conclusion in four weeks. The existing early guard-value warning
   for player four on Shattered Coast is unchanged.

Godot resolved existing ore and lumber mine texture references by path during the camera
checks. There were no missing texture warnings for the new obstacles.
