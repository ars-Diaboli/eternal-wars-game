# Dry vegetation, animal remains and fractured outcrops

**27 December 2026 · 125 non-interactive models · High preset**

The left side of each pair shows the [original model](../scenery-review-2026-12-26/README.md).
The right shows the replacement with the same lighting and orientation. The studio camera fits
each object to its frame. Use the [map views](#in-the-game-camera) to judge relative size and contrast.

![Twelve comparisons with original and replacement triangle counts](shortlist.webp)

## All comparisons

The [geometry table](levels.csv) identifies each mesh, its full, middle and far triangle counts,
the current intake limit, the advisory quarter-cell budget and the share of small triangles.
The [fit sheet](../../../tools/obstacle-fit.csv) gives the dimensions and limits used to author each piece.

| Family | Models | Original | Full | Middle | Far | Detail to inspect |
|---|---:|---:|---:|---:|---:|---|
| [Dry scrub](scrub.webp) | 37 | 459,121 | 151,194 | 136,985 | 111,283 | Wind direction, gaps in tangled stems, grass seed heads and branch tips |
| [Cacti and desert obstacles](cactus.webp) | 10 | 81,319 | 33,919 | 31,313 | 26,915 | Ribbed stems, ageing pads, folded agaves and the termite mound opening |
| [Small animal remains](bones.webp) | 9 | 81,669 | 15,523 | 13,776 | 11,682 | Eye sockets, horn curvature, broken shells and points of ground contact |
| [Deer scrape and saplings](bones.webp) | 1 | 2,115 | 2,676 | 2,206 | 1,708 | Unequal crowns, rub on the trunk, roots and split hoofprints |
| [Rock outcrops](outcrop.webp) | 56 | 376,781 | 214,584 | 188,219 | 137,364 | Eroded strata, jointed basalt, fossils, exposed crystals and sheltered vegetation |
| [Stone tors](tor.webp) | 12 | 121,988 | 69,613 | 58,546 | 38,226 | Fractured erratics, snow, ice, talus and the open stone window |
| **Total** | **125** | **1,122,993** | **487,509** | **431,045** | **327,178** | |

Full-detail geometry falls by 56.6% counting each mesh once. Eight large outcrops remain below
33% of the provisional budget. Basalt Organ, Fluted Limestone and Perched Granite cannot reach
33% within their intake caps. Gneiss Fold, Lichen Erratic, Rockfall Chute, Alpine Rose Ledges
and Violet Schist retain open gaps and exposed faces. All other models lie in the 33–100% band.

## In the game camera

Compare the six [travel](travel.webp) and [close](close.webp) views on the same small test maps,
with seed 42, at 1920 × 1080 on High. The rider gives a consistent size reference.

- In sand, check the open outline of the tumbleweeds and the forks of the saguaro. The finest
  spines and flower textures are visible mainly at close range.
- The remains use terrain-selected dressing. The larger skeleton in the lower left gives an
  unchanged reference. On the forest floor the lighter roots and bank separate the two young
  trees from surrounding plants. Hoofprints are best seen in the studio view.
- In rocky ground the volcanic teeth stay dark beside the pale arch. On tundra the fracture
  in the capstone and the moraine's spread distinguish the two lower shapes.

## Production checks

All 125 clear the intake caps and the 2 px² screen at 2560 × 1440 and normal travel zoom.
Each has two distinct reductions. All 750 comparisons passed at 160 and 50 pixels across three
headings. The checks include UV quadrant boundaries and unchanged cutout geometry.
Game, MapEditor and Harness2D verified the installed levels. The [build procedure](../../technical/asset-pipeline.md#dry-vegetation-animal-remains-and-outcrops)
preserves the separate catalogue finishes, light mesh pairs and shared whole-image materials.

Retiring 692 unused full and light PNGs and adding 14 saves about 220 MiB of source images.
The changed GLBs including paired copies occupy 40.9 MiB instead of 89.8 MiB. Their packed
level resources occupy 5.9 MiB instead of 14.4 MiB. These are file sizes. Resident memory
and frame times depend on the scene and preset. See ADR-787.

## Dense map timings

The RX 7900 XT ran High on the same 192 × 192, two-level map with 20,149 objects,
including 17,429 scenery objects. Game used normal sight at 1920 × 1080. The editor
showed the full map at 1600 × 900. These runs measure the whole scene.

| Run | Start or open | Idle FPS | Pan FPS | Paint FPS | Slowest handover |
|---|---:|---:|---:|---:|---:|
| Game 1 | 7,341 ms | 376.2 | 648.1 | — | 763.2 ms |
| Game 2 | 4,495 ms | 374.3 | 635.0 | — | 301.6 ms |
| Game 3 | 6,312 ms | 361.1 | 647.1 | — | 452.3 ms |
| Game 4 | 4,908 ms | 374.8 | 655.1 | — | 407.2 ms |
| Editor 1 | 983 ms | 410.5 | — | 123.9 | — |
| Editor 2 | 934 ms | 426.2 | — | 137.0 | — |

Both editor runs met the required budgets. The first game start exceeded 7 seconds.
Five of 32 player handovers exceeded 400 ms, including the fourth switch in three runs.
On the slowest switch the map object view spent 459 ms handling the viewer change.
The [previous ground cover measurements](../ground-cover-tiers/README.md) also showed
fourth-switch delays. The runs do not isolate their cause. The existing quarry texture
ID warnings recurred on this map. Godot loaded the textures by path.
