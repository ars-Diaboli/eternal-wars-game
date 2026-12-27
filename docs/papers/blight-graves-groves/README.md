# Blighted scenery, burial grounds and trees

[Compare ten examples](shortlist.webp) · [Travel view](travel.webp) · [Close view](close.webp) · [All 147 geometry records](levels.csv)

The comparisons use the [visual inventory](../scenery-review-2026-12-26/README.md) numbers.
Each pair shows the previous model on the left and the replacement on the right, with full
triangle counts. The 13 [previously repainted trees](../scenery-materials/README.md) use the
repainted version as their starting point. The examples below include the change in the
silhouette of the eastern hemlock and the more subtle change to the white willow.

![Before and after studio views for ten models from all six groups](shortlist.webp)

## All comparisons

| Family | Models | Original | Full | Middle | Far | Detail to inspect |
|---|---:|---:|---:|---:|---:|---|
| [Blighted scenery](blight.webp) | 29 | 362,815 | 135,351 | 122,559 | 100,532 | Torn bark, shelf fungi, the weight of tangled branches, hanging silk |
| [Graveyards and tombs](graves.webp) | 31 | 356,803 | 157,432 | 134,567 | 105,603 | Offset masonry, softened stone edges, bent bars, corroded fittings and torn cloth |
| [Living trees](trees.webp) | 53 | 334,342 | 247,978 | 240,056 | 231,192 | Uneven crown openings, drooping sprays and colour changes along shoots |
| [Shrubs](shrubs.webp) | 12 | 47,160 | 22,041 | 20,943 | 19,613 | Curved canes, leaf density and the outline of each flowering shrub |
| [Dead trees](snags.webp) | 17 | 85,894 | 44,893 | 42,830 | 40,568 | Root collars, splintered ends and branch loss on each species |
| [Fallen timber](fallen.webp) | 5 | 61,713 | 40,734 | 30,736 | 19,699 | Exposed root plates, broken grain, petrified wood and snow loading |
| **Total** | **147** | **1,248,727** | **648,429** | **591,691** | **517,207** | |

The count includes each mesh once. Three conifer meshes also serve six alternate looks.
The full-detail total falls by 48.1%. The stored model files shrink from 80.0 to 37.8 MiB.
Replacing 220 unused pairs of source images with seven new pairs saves another 156.3 MiB.
The new sheets have 1024 px and 256 px sources. Existing tree finishes keep their own sizes.
The [build procedure](../../technical/asset-pipeline.md#blighted-scenery-burial-grounds-and-trees)
links the fit sheets and describes the material and geometry checks.

## In the game camera

The [travel](travel.webp) and [close](close.webp) plates show the same eight test sites at
two zooms. These are crops of 1920 × 1080 game frames with seed 42. The blue rider provides
a size reference. Shipped layouts and interactive objects are unchanged.

- On cursed soil, Bloodbriar Arch has an open centre and Widow Oak has an uneven crown.
  Fine silk and individual twigs lose contrast against dark ground at travel zoom. The light
  egg sacs and the overall spread of the lower branches are easier to distinguish.
- In the burial ground, follow the roof outline and the gap in the gate. The bars, joints and
  weathering are clearer up close. The Drowned Font pool and Watchfire Fence flame keep
  their distinct colours at both distances.
- On the forest floor, compare the tips of the small trees with the canopy of the grove.
  The low shrubs blend into grass at travel zoom. Check their branches and blossoms up close.
- Broken branches stand out against dry ground. On snow, look for the exposed wood below
  the white top of the log jam and the upright broken trunk beside it.

## Geometry and materials

The [per-model table](levels.csv) gives the intake cap, advisory block budget, percentage
used and share of triangles under 2 px² at normal travel zoom at 2560 × 1440. All 147 pass
the intake and projected area checks. The highest small-triangle share is 88.51% on Joshua
Tree. All models have two useful reductions. All 882 comparisons passed at 160 and 50 pixels
across three headings. The game, editor and 2D harness verified the installed levels.

Of the 147 meshes, 92 previously exceeded the planning budget. None now exceed it. Six
remain under 33%. The intake caps prevent Lace Willow (28.68%), Italian Cypress (21.43%)
and Lightning Snag (23.49%) from reaching 33%. Hollow Elder (19.05%), Hanging Cache
(25.81%) and Betel Nut Palm (29.61%) retain open spaces and fine tips. The 33% mark is a
review aid. Across the 1,078 non-interactive meshes in the original review, 47 still exceed
their planning budget and 341 use less than 33%.

The obstacle and grove recipes reproduced the 147 meshes. All 13 catalogue-bound models
in this review matched the staged material build. The separate caravan cart and dry well
still differ in source hashes only when restaged from the available packs. The previous
importer gives the same differences. Their installed files are unchanged.

## Dense map measurements

The RX 7900 XT ran High on the [same map as the previous review](../scrub-remains-rocks/README.md#dense-map-timings).
The two-level 192 × 192 map has 20,149 objects including 17,429 scenery objects. The game
used normal sight at 1920 × 1080. The editor showed the whole map at 1600 × 900.

| Run | Start or open | Idle FPS | Pan FPS | Paint FPS | Slowest handover |
|---|---:|---:|---:|---:|---:|
| Game 1 | 7,914 ms | 295.6 | 434.9 | — | 739.8 ms |
| Game 2 | 4,488 ms | 281.9 | 446.1 | — | 348.6 ms |
| Game 3 | 4,499 ms | 272.4 | 432.8 | — | 325.5 ms |
| Game 4 | 4,663 ms | 274.0 | 442.1 | — | 353.2 ms |
| Editor 1 | 896 ms | 364.6 | — | 88.6 | — |
| Editor 2 | 848 ms | 364.8 | — | 91.7 | — |

The first start exceeded 7 seconds. Five of 32 player handovers exceeded 400 ms, all in
the first run. On the slowest switch the map object view took 456 ms to change viewers.
The remaining three game runs and both editor runs passed. Six of 480 idle game frames
exceeded 8.33 ms. All 1,200 pan frames stayed within it.

The previous session measured 361–376 FPS at idle, 635–655 panning and 124–137 painting.
This session drew about 1.02 million primitives at idle compared with 1.22 million previously,
with 369 draw calls compared with 363. Average rates were lower in this session. These are
whole-scene measurements across different sessions and cannot isolate a cause. The existing
quarry texture ID warnings recurred. Godot loaded those images by path.
