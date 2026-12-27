# Walkable ground cover at three presets

The counts and images here describe the texture review. See the [geometry review](../ground-cover-geometry/README.md)
for current triangle counts, fitted shapes and distance switches.

The [surface review](../scenery-materials/README.md) found the same 190 pieces in both
the 256 px and missing-normal groups. They now use 512 px colour at High. Medium uses
256 px colour with the same relief selection. Low keeps the original 256 px colour and
vertex shading. These are map-load choices. The two geometry switches remain independent.

![Wood, leaves, fungi and stone at Low, Medium and High](sample.webp)

## All 190 models

Each row links to comparisons ordered Low, Medium, High. The [inventory](finishes.csv)
uses the original review IDs, actual map paths relative to `models/`, normal strength,
triangle count and projected size at travel zoom. The images use Godot preview lighting
and fit each model separately. Use the [game and editor views](camera.webp) to judge scale.

| Comparison | Models | With normal maps on High and Medium |
|---|---:|---:|
| [Wood, roots and forest litter](wood.webp) | 24 | 19 |
| [Broad leaves, ivy and leaf litter](leaves.webp) | 24 | 22 |
| [Mushrooms and fungi](fungi.webp) | 8 | 8 |
| [Exposed stone and lichen](stone.webp) | 24 | 24 |
| [Gravel, chips and soil](scatter.webp) | 21 | 19 |
| [Shores, reeds and wet ground](coast.webp) | 22 | 6 |
| [Remains, ice and volcanic fragments](remnants.webp) | 16 | 9 |
| [Grasses, rushes and ferns](grass.webp) | 17 | 0 |
| [Flowers](flowers.webp) | 16 | 1 |
| [Scrub, berries and rosettes](scrub.webp) | 18 | 2 |
| **Total** | **190** | **110** |

Bark, growth rings, cap folds and leaf veins are clearest close up. At travel zoom the
biggest difference is on the broader pieces. Thin grass, small petals and fine grit cover
very few pixels. The 80 colour-only selections spare a texture sample on those shapes.
Hard corners on split firewood and the outlines of the leaf fans remain visible in close-ups.

## Assets and checks

Each preset uses 92 colour maps. High and Medium each use 51 normal maps, shared across
110 models. The [pipeline](../../technical/asset-pipeline.md#walkable-ground-cover) adds 71
PNGs totalling 25.6 MB, including 12 repainted sheets with matching normals at two sizes.
The rest use existing regional images or reductions from larger alpine and geological sources.
The game loads one set at a time for scatter and flower beds.

All 570 combinations rendered in Godot with the expected colour size. The selected surfaces
have tangents and matching normal dimensions. The unchanged pack contains 156,797 triangles
at full detail, with a maximum of 940 on one piece. Both reductions verified for all 190 meshes
in Game, MapEditor and Harness2D. The nature scene was checked on all three game presets
and in the editor. See ADR-786.

## Dense map measurements

The same 192 × 192 two-level Eight kingdoms map, seed 1, ran on the RX 7900 XT with
20,149 objects. The game used normal visibility and 252 visible-area clutter pieces at
1920 × 1080. The editor built 37,093 pieces at 1600 × 900. Each cell below shows the
first and second High runs in order. The baseline includes the preceding 55-model pass.

| Metric | Original | Adaptive |
|---|---:|---:|
| Game panning, FPS | 593.4 / 582.2 | 598.9 / 590.7 |
| Game panning, peak video MB | 982 / 982 | 1,017 / 1,014 |
| Game worst handover, ms | 505.3 / 302.3 | 634.0 / 315.7 |
| Editor painting, FPS | 80.3 / 76.8 | 81.3 / 78.6 |
| Editor idle, video MB | 1,809 / 1,810 | 1,841 / 1,841 |

Both editor runs met the required budgets. The change in FPS is small compared with the
variation between runs. Both first game runs exceeded 400 ms on the fourth player switch.
During the 634 ms handover the map object view took 381.1 ms handling the viewer change
and the ground cover view took 4.3 ms. These measurements do not establish the cause of the
spike. Both second runs passed. The dense maps also reproduced the existing interactive mine
texture ID warnings. Godot loaded those textures by path.

Two additional game runs on the original map file passed every budget. Their slowest handovers
were 327.1 and 313.0 ms. One Medium editor run met the required budgets at 85.7 FPS painting
and 1,814 MB idle. The timing runs used the RX 7900 XT. Low was checked visually only.
