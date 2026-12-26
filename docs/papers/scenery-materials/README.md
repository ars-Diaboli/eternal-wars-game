# Scenery surface detail

The [original review](../scenery-review-2026-12-26/README.md) assigns a number to each model.
This comparison keeps those numbers and uses the assets at `faf20f9a` as its immediate baseline.
It covers the 55 non-interactive models outside the walkable ground-cover bake that still had
only small colour images or lacked a normal map. The [measurements](materials.csv) identify
each file and the placement used for its preview.

![Ten comparisons with the original on the left of each pair](shortlist.webp)

## All 55 models

| Before and after | Models | What to look for |
|---|---:|---|
| [Lakes, ponds and mires](pools.webp) | 28 | Ice fractures and frost on Rime, gravel at the bank, floating debris and broken reflections on Fen. Open water and ice now catch light differently. |
| [Living trees](trees.webp) and [bark samples](bark.webp) | 13 | Flaking birch, ridged oak and plated pine bark. More muted leaves and needles retain the original cutout masks. |
| [Geological and industrial landmarks](landmarks.webp) | 11 | Mineral staining around Brimstone spring, darker seams at the adit, irregular ice and cooled lava. The relief follows the placed variant. |
| [Wooden props](timber.webp) | 3 | Weathered bark, pale cut ends, split fibres and leaf litter on the chopping block, fence and timber stack. |

The bark samples show the middle quarter of each colour image at the same scale. The model
comparisons show the materials under preview lighting. Shared meshes can have other placements
with different finishes. A preview counts once per model.

## In the game

Compare seven locations at [travel zoom](travel.webp) and [closer in](close.webp). The columns
use High at 1920 × 1080 with the same map, seed and framing. The [High and Low comparison](light.webp)
shows four of the updated locations. Preset changes also affect the terrain, shadows and lighting.

The fracture lines on Rime lake survive at travel zoom. Bark grooves and end grain are easier
to see close up. The dark mire blends into the wetland at a distance. Brimstone deposits still
have angular outlines and adjacent logs can repeat the same grain. Changing those shapes or
remapping the logs would require a separate mesh pass.

## Material checks

The [ground-cover follow-up](../ground-cover-tiers/README.md) covers the 190 pieces listed below
and compares their three presets. The measurements here describe the preceding scenery pass.

The scanner read the bound materials on 1,078 previews in Godot. It also checked the light set
for all 55 targets. A zero in a map column means the scanner detected no such map. The other
1,023 previews retained the same surface records. Counts can overlap.

| Finding | Before | After | Remaining |
|---|---:|---:|---|
| Generic setpiece stone on the reviewed placement | 0 | 0 | Already cleared in the earlier pass |
| No colour image above 256 px | 229 | 190 | Walkable ground cover |
| No detected normal map | 206 | 190 | The same 190 ground covers |
| Only some surfaces have colour images | 2 | 2 | Stillwater in Drowned font (686) and Ghostfire in Watchfire fence (732) use vertex colour |

The 39 water and landmark models now use 1024 px colour on the main surface. The 13 tree
trunks and three timber props gained normals and roughness. All 55 now bind 1024 px colour,
normal and roughness on their main surface and 256 px equivalents on Low. Foliage keeps
512 px colour and alpha at full size and 256 px on Low.

The [asset pipeline](../../technical/asset-pipeline.md#ponds-lakes-and-mires) produces 99 shared
or species-specific images per set. The source PNGs grew by about 156 MB across both sets
after replacing 30 images and retiring 30 others. This is a disk figure. Runtime memory and
frame rate were not measured in this comparison.

All 55 GLB binary buffers matched their originals, with 287,888 triangles at full detail.
The geometry audit matched the baseline. Both distance reductions verified in Game, MapEditor
and Harness2D. The six rendered checks covered game materials on both presets, editor atmosphere,
shared scenery and landmark scenes in both apps. The latter repeated the baseline warnings for
four interactive Haven mines. Godot resolved their quarry textures by path. Those objects were
outside this pass. See ADR-785.
