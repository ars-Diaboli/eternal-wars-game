# Adventure map models and ground cover · 20 December 2026

The [map selector](../technical/geometry.md#map-pilot-levels) now covers the remaining
649 meshes in the [survey](geometry-targets-2026-12-19.md) and the shared fossil model.
Together with [earlier families](geometry-woodland-2026-12-20.md) that gives 1,335 entries.
The selection applies to the adventure map in play and in the editor.

## Coverage

The [fixed-level table](geometry-interactive-2026-12-20/levels.csv) counts triangles once per
mesh. The medium and low columns are 28.5% and 36.7% smaller than the full column respectively.
The cost of a rendered frame also depends on placement, visibility, repeated instances and shadows.

| Family | Meshes | Full | Medium | Low |
|---|---:|---:|---:|---:|
| Mines and deposits | 18 | 150,154 | 136,282 | 109,458 |
| Sites | 124 | 483,922 | 433,679 | 359,020 |
| Town exteriors | 8 | 108,006 | 94,134 | 70,748 |
| Artifacts | 120 | 1,274,808 | 654,194 | 389,086 |
| Guards | 189 | 3,991,312 | 2,943,904 | 2,848,742 |
| Ground cover | 190 | 156,797 | 144,630 | 130,588 |
| Fossil | 1 | 5,850 | 2,924 | 1,462 |
| Total | 650 | 6,170,849 | 4,409,747 | 3,909,104 |

601 meshes have two reductions and 39 have one. Ten ground-cover meshes keep their original
geometry because neither cut passed the shape checks. Guard reductions preserve the outline
seen from the front. Mine smoke and heat retain room to move independently of the solid mesh.
The game, editor and harness verified the geometry fingerprints and matching depth indices
for both texture sets.

The sampling limits are 1024, 512 and 256 px on the longest side. A smaller source stays at
its native size until the cap drops below it. Guard paint starts at 512 px on the full set
and 256 px on the light set. The full set uses high-quality BC7 compression. The original
PNGs are unchanged. The 117 distinct artifact icons start at 512 px. The 256 px building
atlases already fit every band. Baked cover uses vertex colours, and procedural grass and
effects keep their existing rendering paths.

## Camera checks

The [camera sample](geometry-interactive-2026-12-20/pilots.csv) covers Haven and Inferno,
gold and ore mines, the university, the sphinx, an imp, a bone dragon and the Pendant of
Courage. The 162 views combine three distances, three headings and two output heights.
The close camera uses 10 m for towns and 6 m elsewhere. Travel and overview use 16 and 40 m.
At 1440p and 16 m straight on, the nine draws submitted 93,146 triangles against 109,742 at
full detail.

The [switch pairs](geometry-interactive-2026-12-20/switches.csv) compare adjacent levels at
the same projection. [Zoom sequences](geometry-interactive-2026-12-20/transitions.csv) check
both directions through the 150–160 px and 45–50 px overlaps. A batch keeps its current level
inside each overlap to prevent flicker. [Quality checks](geometry-interactive-2026-12-20/quality.csv)
exercise all three saved distance settings. [Colour-coded mips](geometry-interactive-2026-12-20/mips.csv)
check the texture limit and native minification separately.

All 1,296 zoom steps and 270 quality checks submitted the expected counts. The 162 views
and 36 switch pairs had no silhouette changes beyond one pixel. The 18 mip samples matched
the expected colour. These measurements cover the nine examples. The catalog checks cover
the remaining meshes without claiming the same image comparison for each.

Game and editor frame review covered nature, shore cover, pickups, guards, buildings, mines
and fog. The lava crag in `game-scenery-models` exposed a lost emission mask during material
conversion. With the mask restored, both full and light views show a dark rock with glowing
cracks. The mask uses the same sampling limit as the other painted channels.

## Timing checks

The optimized editor on the RX 7900 XT at 1600 × 900 painted one stroke per preset on the
dense 192² map. Both passed the required [editor budgets](../technical/development.md#editor-timing)
at the time of measurement and remain within the current 5,500 MB allowance (ADR-724).
The 120 FPS painting target remains advisory. The probe reports 1,024² bytes per MB.

| Preset | Idle MB | After stroke MB | Limit at measurement MB | Painting FPS |
|---|---:|---:|---:|---:|
| High | 1,781 | 1,786 | 3,500 | 89.4 |
| Medium | 1,037 | 1,041 | 3,500 | 118.0 |

The editor probes used an isolated build with lighting from `f0dc7a14`. The final game
checks below used the shared working tree including ongoing antialiasing work. Both game
profiles used 1920 × 1080 output, normal sight, the same dense map and eight handovers.
All four recorded pan peaks fit the current [game limits](../technical/development.md#game-timing)
of 900 MB on Low and 3,700 MB on High (ADR-724). The timing misses still apply.

| Game profile | Run | Idle FPS | Pan FPS | Pan peak MB | Worst handover ms |
|---|---|---:|---:|---:|---:|
| Zen 4 Low | 1 | 27.6 | 39.3 | 500 | 483.0 |
| Zen 4 Low | 2 | 27.2 | 39.6 | 496 | 340.3 |
| RX 7900 XT High | 1 | 351.0 | 340.8 | 919 | 3,777.4 |
| RX 7900 XT High | 2 | 358.6 | 436.2 | 916 | 377.7 |

Both first runs exceeded 400 ms on a handover. On the first High run the game reported
1.2 GB free at startup and Godot reported an array reference error in `PathStrips.Finish`
during the new-game check. Neither the error nor the long stall recurred on the repeat.
Both Low runs missed 30 FPS idle. In an isolated comparison with the same lighting,
the original eight-mesh selection gave 27.3 FPS idle against 27.6 with catalog selection.
The normal 256² map measured 29.2 FPS idle on Low and 426.5 on High in that build.
These are shared-machine spot checks. They do not establish a performance improvement.

Both High runs exceeded the former 800 MB limit during the pan. Restoring the eight-mesh
selection with `--geometry-pilot-lods` still raised memory from 691 to 899 MB and had a
1,557 ms handover. The separate antialiasing build provided a `--no-map-taa` diagnostic.
On that build, keeping the full catalog and disabling temporal AA held memory at 647 MB
through the pan, with a worst handover of 284 ms and all game budgets met.
