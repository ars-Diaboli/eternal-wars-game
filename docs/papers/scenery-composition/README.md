# Natural scenery on shipped and generated maps

[Four shipped locations](shipped.webp) · [Two generated locations](generated.webp) · [All 16 map files](maps.csv) · [All 48 generated samples](random.csv)

The largest visible change on the shipped maps is around the standing stones. On The Singing
Stones, the same combinations of models appeared near one another 83 times. With local
variation that count falls to 21. Across the 16 maps, 15 improved and The Red Canyons stayed
at 13. Rows of fruit trees, graveyards, settlements and the [54 landscapes](../frontier-landscapes/README.md)
and [22 terrain pieces](../terrain-variety/README.md) keep their arrangements.

| Measure | 16 shipped maps | 48 generated maps |
|---|---:|---:|
| Scenery placements | 18,454 | 102,352 |
| Changed definitions | 692 | 20,408 |
| Nearby repeated definitions | 1,282 → 529 | 32,224 → 11,073 |
| Nearby repeated model combinations | 776 → 540 | 19,124 → 8,878 |
| Distinct model names across the collection | 998 → 998 | 692 → 737 |
| Mesh instances before distance culling | 32,505 → 31,801 | 167,838 → 161,757 |
| Triangles at full detail | 121,953,242 → 119,244,963 | 544,201,286 → 527,287,962 |

## What to look for

The [shipped comparisons](shipped.webp) show the same road, reward and entrance positions.
In The Old Wood and The Crownlands, smaller groups of undergrowth break up the tree canopy.
At the stone circle, outcrops interrupt the line of matching capstones beside the path.
In Riverlands the small tree and lake share a bounding-box origin. Only the tree changes.
The [composer](../../technical/map-composing.md#keeping-a-finished-layout) uses the placement
index to keep their cells separate.

The [generated comparisons](generated.webp) show a cavern in Deep Roots and two guarded
piles on Mirror Duel. On Mirror Duel, seed 2, the low hedge immediately south of the two
sulfur piles is important. A canopy there obscures both rewards. Check that the piles and
guards remain visible. These are crops of 1920 × 1080 game frames on High with fog lifted.
Coordinates in the captions refer to the free cell the camera used.

## Measuring variety

Compare each scenery origin with earlier origins on the same level, in row order. Count it
once if an equal entry occurs within three tiles in both axes. The definition count uses
the object definition ID. The model count uses the sorted list of model names from
`SceneryDressing` or `SceneryVariants`, retaining duplicates within a piece and falling back
to the definition for family models. Ignore rotation, scale and brightness. Two identical
definitions can draw different trees or rocks. Model combinations are therefore a better
indicator of repetition, though they cannot measure the quality of a composition.

Resolve shared geometry and wall segments before adding the full-detail triangle counts
from the geometry audit. These totals describe the entire map before visibility or distance
selection. They do not measure frame time or video memory. All shipped maps use fewer
full-detail triangles. The largest increase on one generated map was 1.34% on Twin Vales
Small, seed 3.

## Reproducing the comparison

- Use `c13c91bd2` as the baseline. Rebuild the [shipped recipes](../../technical/map-composing.md)
  with overviews. Compare the maps by object ID and check each replacement's footprint
  and terrain. All 16 overview images match byte for byte. Only scenery definitions change.
  The ten existing fairness warnings remain.
- For each of the 12 [templates](../../design/random-maps.md#free-paths-and-obstacle-fill),
  use `EditorMapGenerator.Generate` with seeds 1–4. Use the smallest supported size and all
  players except for seed 3, which uses the largest size, and seed 4, which uses the minimum
  player count. The final number in each sample key is the seed. Compare generator versions
  40 and 41. Apart from the version in the description and scenery definitions, every map
  field matches. Generation attempts, problem counts and validation issue counts match too.
  Sixteen samples have pre-existing validator findings. None has a new generation problem.
- Use the [simulator](../../technical/simulator.md) to compare 20 AI runs per shipped map
  from seed 1 through day 28. Compare commands, armies, fights, income and results, excluding
  the state digest because it includes scenery identities. All 320 pairs matched with no
  refused commands. Only five games ended within the four weeks, so the comparison says
  little about long-term balance.
- Run the separate generated-map checks with `maps --seed 1 --maps 4 --days 14 --density 0`.
  All 48 runs across 12 templates passed generation, reachability, AI play and replay.
  The Duel and four-player AI workload snapshots retain their 567 and 529 commands
  respectively, with identical work counts. The version and state digests change.

The camera runs reported the existing texture identifier warnings on lumber and ore
mines. Godot loaded those textures by path. No new scenery resource errors appeared.
