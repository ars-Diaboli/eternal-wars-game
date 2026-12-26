# Woodland, treeline and wetland obstacles

**27 December 2026 · 86 scenery models · High preset**

Compare the old model on the left with its replacement on the right. Numbers match the
[visual inventory](../scenery-review-2026-12-26/inventory.csv). The [geometry table](levels.csv)
lists the original and new triangle counts, both reductions and the limits for each model.
All placements keep their saved keys, footprints and movement rules. Interactables are outside this review.

![Twelve examples showing fungal growth, broken wood, treeline shapes and wetland plants](shortlist.webp)

## All 86 comparisons

| Family | Models | Original | Full | Middle | Far | Detail to inspect |
|---|---:|---:|---:|---:|---:|---|
| [Woodland and fungi](woodland.webp) | 20 | 100,829 | 30,080 | 27,631 | 23,880 | Splits along wood grain, shelf fungi, curled fern edges and irregular caps |
| [Treeline](treeline.webp) | 20 | 407,023 | 149,177 | 137,676 | 117,119 | Leaning pines, trailing juniper, exposed roots and fractured ledges |
| [Marsh plants](marsh.webp) | 15 | 96,099 | 36,673 | 32,766 | 27,394 | Flowering rushes, broken stems, lily pads and willow branches |
| [Backwaters](backwater.webp) | 27 | 256,205 | 163,547 | 136,104 | 116,476 | Mangrove roots, cypress buttresses, washed timber and drowned stone |
| [Wetland transitions](tidal.webp) | 4 | 9,254 | 19,031 | 16,527 | 14,790 | Arrowhead leaves, lotus seed heads, groups of rice stalks and a reed-bound silt wedge |
| **Total** | **86** | **869,410** | **398,508** | **350,704** | **299,659** | |

The four transition models use more geometry to separate stalks, eroded banks and seed heads.
Across the set, full detail uses 54.2% fewer triangles when each model is counted once.
The [surface recipes](../../technical/asset-pipeline.md#woodland-treeline-and-wetland-obstacles)
share ten new images in two sizes. Retiring 463 unused PNGs and adding 20 saves about
108 MiB of source images on disk. Neither measurement predicts frame rate or GPU memory.

## In the game camera

Compare the same six sites at [travel zoom](travel.webp) and [close zoom](close.webp). The
captures use the same map, seed, camera and hero on each side. The individual model plates
use a neutral background so that the parts below the waterline are visible too.

- On the woodland floor, check the contrast of the birch and the muted caps against autumn grass.
  At the treeline, look for the open gap between the pines and the lighter edges of the needles.
- On the floodplain, inspect the gaps in the rice rows. Small arrowhead plants blend into
  dense ground cover at travel zoom. Use the close view to distinguish them from the grass.
- At the backwater and cypress bank, follow the water between timber, stone and exposed roots.
  The marsh plants sit on land, while the partially submerged models keep their water surface at zero.

## Checks

All 86 pass the current intake limits and the 2 px² triangle screen. The largest share of
triangles below 2 px² was 83.5% at the 2560 × 1440 travel camera. The provisional 33–100%
planning window includes 84. Amber Larch uses 8,643 of 40,000 planned triangles and Rowan
Cleft uses 8,879 of 32,000. Their 10,000-triangle intake caps put 33% out of reach.

All 86 have two distinct geometry reductions. Three views at 160 and 50 pixels passed all
516 silhouette comparisons. Cutout surfaces retain their geometry and opaque faces stay
inside their texture quadrants. Bald Cypress keeps three separate material slots for Moss
Matriarch. The installed models passed distance-level verification in Game, Map Editor and
Harness2D. See the [fit sheet](../../../tools/obstacle-fit.csv) and [rebuild procedure](../../technical/geometry.md).
