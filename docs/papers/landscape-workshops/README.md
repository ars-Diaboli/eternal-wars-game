# Landscapes and faction workshops

[Selected comparisons](selection.webp) · [Travel zoom](travel.webp) · [Closer view](close.webp) · [All 92 measurements](levels.csv)

The [visual inventory](../scenery-review-2026-12-26/README.md) numbers identify each model.
The left image in each pair is the earlier mesh and the right image is the rework. The studio
views fit each model independently. Use the game views to judge its size against a nearby hero.
These 92 decorative models occur in 1,969 placements across the 16 shipped map files. They keep
their existing catalogue entries, occupied cells and texture bindings.

## Model galleries

| Open comparison | Models | Original triangles | Full | Middle | Far | Visible changes |
|---|---:|---:|---:|---:|---:|---|
| [Volcanic scenery](volcanic.webp) | 12 | 28,622 | 29,108 | 23,823 | 17,592 | Split root casts, broken vent throats, fractured obsidian and soot around the furnace opening |
| [Underground equipment and formations](underground.webp) | 20 | 58,449 | 59,244 | 49,755 | 35,625 | Wound rope, braced machinery, worn troughs, calcite folds and stepped pools |
| [Snow and ice](winter.webp) | 12 | 25,854 | 27,027 | 19,972 | 14,002 | Wind-shaped drifts, splintered ice flowers, cornices, strapped cargo and a breached tower |
| [Wetlands and docks](wetlands.webp) | 16 | 41,885 | 47,842 | 41,874 | 32,634 | Planked ribs, supported rails, woven hurdles, pitted lotus heads and bowed grain |
| [Forest floor and canopy](forest.webp) | 16 | 52,884 | 51,347 | 45,421 | 36,665 | Staggered fruit clusters, torn roots, woven nests, depressed hoofprints and interlocked branches |
| [Faction workshops](workshops.webp) | 8 | 23,044 | 33,103 | 32,319 | 27,774 | A different trade in each bay, including the Academy instrument, Stronghold wheel and Necropolis hoist |
| [Faction villages](villages.webp) | 8 | 56,068 | 60,898 | 56,825 | 41,321 | Two houses and a trade building per yard, with distinct roof skins, shutters and supports |
| **Total** | **92** | **286,806** | **308,569** | **269,989** | **205,613** | **7.6% more triangles at full detail** |

## In play

The [travel](travel.webp) and [closer](close.webp) sheets show seven paired scenes in Godot 4.8
on High with seed 42. Each pair uses the same placements and camera input. The crops retain the
original pixels at 1920 × 1080, or 1280 × 720 for the underground pair. The closer view uses
four wheel steps. These are isolated test scenes. No shipped placements changed.

- On lava, look for the open tube and the sharper obsidian edge to the right of the hero.
  Dark basalt merges with the red ground in shadow. At close range the shared basalt finish
  still gives some ironwork a stony grain.
- The winding house and chute rely on their frames against the blue cave floor. Rope turns
  and small fasteners are more apparent in the studio gallery than during travel.
- The white cap over the icefall separates the vertical ice from the stepped base. In the
  marsh the curved ribs distinguish the hull from the square smokehouse and landing.
- The mushroom ring has a clearer opening on the forest floor. Individual morel pits and the
  deer tracks remain small. The split trunks and irregular nest heights carry the rookery.
- Compare the stepped chimneys and stonework on wasteland with the pitched and leaf roofs
  on grass. The yards keep a clear gap around the hero. All eight workshop and village
  pairs appear in the galleries. Four factions appear in the paired game views.

## Geometry and texture checks

Each mesh has two useful reductions. All **552** rendered comparisons passed at 160 and
50 pixels from −45°, 0° and 45°. No coverage fell outside the two-pixel tolerance at 160
or the one-pixel tolerance at 50. The four-region materials also passed a separate check
of every triangle at all three levels. A silhouette can match while a face samples the wrong
part of an atlas. The [build procedure](../../technical/asset-pipeline.md#landscapes-and-faction-workshops)
protects those seams. The game, map editor and 2D harness verified the full group of 570
obstacle resources.

All 92 pass the current intake and projected area checks. The morel patch has the highest
share below 2 px² at travel zoom, 88.48% at 2560 × 1440. Clinker, sulfur, the ochre drain
and the ground nest now fit the provisional volume budgets. Of the 57 below 33%, 12 have an
intake cap below that mark. Open areas in frames, roofs and raised docks count towards the
volume estimate. The lower bound remains a review aid. Nine of the original 1,078 meshes
remain over the trial limits, six dryland pieces, two tundra pieces and one cursed landscape.

## Performance checks

Godot 4.8, Direct3D 12, RX 7900 XT, High. The game used normal sight at 1920 × 1080
and 15 m. The editor used 1600 × 900 with a temporary Direct3D resource descriptor
limit of 1,000,000, as in the [ground cover review](../ground-cover-geometry/README.md).
The project setting is unchanged.

The standard dense map, Eight kingdoms seed 1 at 192 × 192, has no direct placements
of these 92 entries. It provides a general regression check. World’s Edge uses 80 entries
in 493 placements across its two levels. Its day-one dialogue prevented the automated game
test from ending the first turn. The game runs below used a scratch copy with just that
event disabled. The editor used the shipped file.

| High preset | Eight kingdoms | World’s Edge |
|---|---:|---:|
| Game panning, FPS in run order | 601.9 / 512.6 / 603.7 / 604.9 | 543.7 / 559.7 / 546.8 / 553.9 |
| Slowest handover per run, ms | **668.9** / 399.7 / 357.4 / 366.9 | **946.7** / 284.7 / 300.9 / 255.7 |
| Editor painting, FPS | 80.9 / 85.1 | 55.4 / 57.5 |
| Editor idle, FPS | 554.6 / 542.4 | 431.7 / 435.2 |
| Editor at end, video MB | 4,051 / 4,051 | 3,739 / 3,743 |

Both first game runs exceeded the 400 ms handover limit. On the slowest switch the map
object view spent 419.6 ms and 802.9 ms respectively responding to the change of player.
All three subsequent runs on each map met the required budgets. The measurements do not
isolate the cause of the initial stalls. The editor passed its required checks and exceeded
the advisory 30 FPS painting target. Idle measurements do not establish animated standby
performance. World’s Edge also logged texture identifier warnings on unrelated ore and
lumber mines. Godot resolved those textures by path.
