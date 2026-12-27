# Chests and roadside loot

The six one-tile pickups use the existing visit positions and rewards. The fallen adventurer
remains after the search. All other objects in this comparison disappear when collected.
See the [workshop](../technical/asset-pipeline.md#loose-resources-and-treasure) for regeneration.

![Before and after, both camera angles and three terrain types](loot-rework/comparison.webp)

## What to check from the camera

The original models are from `d1932d10b`. The comparison places the six pickups beside
the [six resource piles and treasure chest](pickup-rework/README.md) at the same positions
under daylight. Each view is a crop of a game frame. Close views use 7 m and travel uses
15 m. The third column shows the camera turned 45°. Flames, reflected light and sparks move.

| Pickup | Cue at travel distance | Detail at close range |
|---|---|---|
| Mage’s chest | Blue stone above an open lid | Silver edging, parchment rolls and book clasp |
| Pandora’s Box | Red eye on a closed black vessel | A dark pupil and fine iris inside the bezel, ribs framing a mask |
| Campfire | Flame rising above a broken ring of stones | Charred split wood, ash and glowing coals |
| Supply crates | Three distinct loads under one loose lid | Corner straps, quarried ore, sulfur and shards of crystal |
| Traveler’s wagon | Curved canvas with an open end and paired shafts | Torn cloth between hoops, bound bedrolls and a small barrel |
| Fallen adventurer | Pale skull and bent leg against a dark cloak | One surviving greave and a hand resting on the breastplate |

![Travel and overview on three quality presets](loot-rework/distance.webp)

High and Medium use 2560 × 1440 at native scale. Low uses 1280 × 720 with 0.75 internal
scale. The 28 m overview uses High. At 720p on lava, the cloak blends into the red ground.
The skull and exposed shin carry most of the contrast there. Snow reveals the change of
pose most clearly. The cloak follows the slope and part of the hem disappears into the snow.

## Geometry and materials

One of each takes **19,627 triangles at full detail**, down from **21,783**.
The six GLBs and six sets of reduced indices together grew from 2,050,233 to 2,163,715
bytes. The sizes on disk include vertex attributes and index data. They do not measure
graphics memory. No new texture files are needed.

| Model | Original | Full | Middle | Far | Ordinary cap | Cell allowance | Below 2 px² |
|---|---:|---:|---:|---:|---:|---:|---:|
| Mage’s chest | 4,529 | 2,732 | 2,502 | 2,274 | 3,000 | 4,500 | 77.35% |
| Pandora’s Box | 2,880 | 2,592 | 2,243 | 1,898 | 6,000 | 6,000 | 66.44% |
| Campfire | 2,340 | 1,954 | 1,804 | 1,656 | 6,000 | 6,000 | 60.15% |
| Supply crates | 1,648 | 2,706 | 2,560 | 2,107 | 6,000 | 3,000 | 61.38% |
| Traveler’s wagon | 3,856 | 4,084 | 3,595 | 3,113 | 6,000 | 4,500 | 66.10% |
| Fallen adventurer | 6,530 | 5,559 | 3,935 | 2,316 | 3,000 | 1,500 | 98.76% |

The three levels describe the stored geometry. The engine selects a level by projected
size independently of the texture preset. The last column measures full geometry at
15 m and 1440p. The [quarter-cell allowance](../technical/geometry.md#cell-budget-trial)
is advisory. The fallen adventurer still triggers the small-triangle review. At 47 px,
individual finger joints and armour ridges merge. Their benefit is in closer views.
The 2,316-triangle far model preserves the asymmetric outline below the ordinary cap.

All 36 silhouette comparisons at −45°, 0° and 45° stayed within tolerance. Five pixels
fell outside the first pixel of margin at 160 px and none outside two. At 50 px every
change stayed within one pixel. The game, editor and harness verified the 17 entries
in the pickup family. The game bound colour, normal and packed surface maps on 17
surfaces across the six models at 1024 px on High and Medium and 256 px on Low.

## Fallen adventurer

The brief specified a single pickup about 0.71 × 0.85 tiles across and 0.17–0.22 tall at
1× scale. Its long diagonal projects to about 48 px at 15 m on a 2560 × 1440 display.
The ordinary limit is 3,000 triangles, with 1,500 in the advisory volume comparison.
We tested a 2,600–2,990 triangle design and a 4,500–6,000 triangle alternative with the
same underlying pose, cloak and fit. The final model measures 0.71 × 0.85 × 0.16 tiles
after fitting. Both retain the 2 px² review.

![Fallen adventurer at the original, regular and exceptional budgets](loot-rework/knight.webp)

The old 6,530-triangle adventurer lay stiffly with parallel arms and a flat skull.
The 2,825-triangle alternative turns the head, draws one hand onto the breastplate,
drops one shoulder and bends a knee. Its exposed limbs still read as straight sticks.
On the 5,559-triangle version a surviving greave anchors one leg against the ground.
The torn sleeve and breeches vary the widths of the limbs. The other knee and forearm
stay bare so the skeletal figure is recognisable. Close views show a recessed face,
an uneven collar, a ridged breastplate and a curled hand.

The [exception](../../tools/geometry-exceptions.json) applies to that exact model at 5,559
triangles (185.3% of the ordinary limit). Retest the comparison if its geometry changes.
The [existing intake rules](../technical/geometry.md#reviewed-interactable-exceptions)
apply to every other pickup.

### Cost of repeated placements

Stage the regular comparison with `python tools/pickup-models.py .shots/capped/objects --capped-corpse`.
Its levels are 2,825 / 2,102 / 1,384. Rebuild the indices for each variant before comparing.
Use a revealed map with 54 placements of the same model, seed 42, no opponents and
the same stationary camera for each run. Some placements fall outside the close view.

The measurements below are from Godot 4.8 .NET Debug, Forward+ D3D12 on a Radeon
RX 7900 XT at native 2560 × 1440, High. VSync was off and the simulation step was
fixed at 1/24 s. Each measurement used 48 frames after 60 frames of warm-up at that
zoom. Each pair is **regular → reworked**. Draws count the visible pass, and video
memory covers the whole renderer.

| Camera | Mean frame (ms) | GPU median (ms) | GPU 95th (ms) | Draws | Video (MiB) |
|---|---:|---:|---:|---:|---:|
| Travel, 15 m | 4.752 → 4.698 | 4.574 → 4.511 | 4.928 → 4.721 | 57 → 57 | 684.45 → 684.77 |
| Close, 7 m | 3.821 → 3.923 | 3.639 → 3.737 | 3.881 → 4.000 | 52 → 52 | 684.83 → 685.14 |
| Overview, 28 m | 3.558 → 3.546 | 3.375 → 3.401 | 3.710 → 3.556 | 49 → 49 | 684.45 → 684.77 |

Close views cost about 0.10 ms more per frame in this run. The renderer reported
320 KiB more video memory at each distance and the same number of visible draw calls.
One short comparison cannot establish a speedup at travel distance or predict the cost
on integrated graphics.
