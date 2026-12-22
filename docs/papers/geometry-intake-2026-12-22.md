# Geometry intake at travel zoom, 22 December 2026

**Keep the intake caps and the 2 px² review threshold.** The extra frame budget makes a
case for keeping detail where it helps the image. It gives little reason to raise almost
every scenery allowance or to reduce every model with many small triangles. Use close
and travel views to review individual exceptions. Retain the dated limits on legacy
overages and the existing 1.5–2× planning target for interactables (ADR-643, ADR-648).

## What the camera changes

Run the [travel audit](../technical/geometry.md#reading-the-csv) on the same assets as the
intake audit. Each row uses the same fitted placement and three headings. Intake uses
16 m and role-specific output sizes. The alternative uses the 15 m game camera on level
ground at native 2560 × 1440 for both roles. Retain the group ceilings in both columns.
Exclude 186 unbaked source meshes. Area flags count models with at least 90% of all
LOD0 triangles strictly below the threshold, including hidden faces.

| Runtime group | Meshes | Over cap now | Over cap at 15 m | Flagged at 2 px² | Flagged at 1 px² |
|---|---:|---:|---:|---:|---:|
| Obstacles and scenery | 752 | 289 | 158 | 56 | 14 |
| Trees, dead trees and shrubs | 82 | 54 | 27 | 13 | 4 |
| Baked cover | 190 | 137 | 46 | 146 | 99 |
| Guards and artifacts | 309 | 309 | 309 | 309 | 307 |
| Sites, mines, towns and pickups | 199 | 4 | 4 | 1 | 0 |
| Total | 1,532 | 793 | 544 | 525 | 424 |

Moving the bands would raise 917 allowances and clear 249 overages. All 249 are decorative
models. The same change clears no guards or artifacts. At native 720p, 817 full meshes
meet the 2 px² review condition. The 1 px² alternative at 1440p drops 101 flags, including
47 ground covers and 41 obstacles. Neither threshold measures the cost of the live
index buffers. For guards and artifacts, the flag alone distinguishes almost nothing.
Prioritize repeated submissions, silhouette loss and readability in a matched scene.

## Rendered comparisons

Changing the audit alone produces identical game geometry. To test the tradeoff, use
the [second pass](integrated-map-detail-2026-12-22.md) as the control and substitute
existing reviewed index buffers in memory. Keep the vertex streams, textures, materials,
placements and native shadows. No new models or replacement LODs were authored.

- **Cap fit** uses the most detailed existing cut that meets today's cap for meshes
  that would pass the alternative band. Preserve any farther cut. If none fits, leave
  the model alone. This approximates a smaller source and can exaggerate its visual loss.
- **Middle** starts at the middle cut on models flagged at 2 px² but clear at 1 px².
  The far cut remains available. This tests the effect of simplifying those examples.
- **Full** holds LOD0 on the union of those two candidate groups with available cuts.
  This tests the cost of additional geometry even at travel zoom.

Godot 4.8 .NET Debug, Forward+ Vulkan, working tree during cf1c5407 through 5f8112fd.
The map assemblies predate the first capture and remained unchanged across comparisons.
Use day 4, seed 42, player 1, hidden labels, Auto at native scale, VSync off, fixed
simulation at 24 Hz, 24 settling frames after substitution and 48 measured frames.
Report wall-clock FPS separately from GPU time. Alternative buffers coexist with the
originals in this test, so their memory readings cannot estimate production savings.

### High at 2560 × 1440

RX 7900 XT, Vulkan 1.4.359. Use the sparse `geometry-grove` fixture with object IDs
below 20. Assign scenery IDs 11–19 in order to Ivy Shell, Dune Rose, Stegosaurus,
Branch Tangle, Silver Hedge, Root Sail, Holly Chalk, Caprock Twins and Rust Window.
Keep the chest and guard. Reveal the map. Run control, cap fit, middle, full, cap fit,
control. Ranges cover two runs. Other rows have one sample per zoom.

| Variant | Batches changed | 15 m GPU median, ms | 7 m GPU median, ms | 15 m FPS | 7 m FPS |
|---|---:|---:|---:|---:|---:|
| Control | 0 | 3.53–3.64 | 3.34–3.40 | 257–262 | 274–280 |
| Cap fit | 5 | 3.59–3.66 | 3.40–3.43 | 260–264 | 277–281 |
| Middle | 5 | 3.65 | 3.47 | 260 | 273 |
| Full | 10 | 3.63 | 3.39 | 253 | 269 |

The cap fit timing overlaps control variation. At 7 m, lowering Caprock Twins from
13,451 to 6,724 triangles changes the shading on the pillar stems. Root Sail loses
small changes in its outline and bark where the roots join the trunk. At 15 m the
silhouettes still read clearly. Across a 1920 × 1000 map crop starting at (240, 100),
the first cap fit changed 1.119% of pixels at 7 m and 0.047% at 15 m by more than
16/255 in any RGB channel. Control repeats changed 0.031% and 0.012% respectively.
The middle variant left the submitted counts unchanged at both zooms. Its pixel
differences fell within control variation. It provides no evidence for a new threshold.

### Low at 1280 × 720

Ryzen 7 7700X integrated Radeon, Vulkan 1.4.315, 15 m, one run per variant.
Use the normal-sight Eight kingdoms 256-square seed 1 start, the revealed grove above
and the [revealed forest fixture](../technical/performance.md#game-timing). These are
stationary camera samples. They do not measure panning or handovers.

| Scene | Full batches | Control FPS | Full FPS | Control → full GPU p95, ms | Pixels changed |
|---|---:|---:|---:|---:|---:|
| Normal sight | 6 | 34.7 | 34.3 | 29.2 → 29.9 | 0.030% |
| Grove | 10 | 25.4 | 24.8 | 39.5 → 40.4 | 0.233% |
| Forest | 31 | 11.4 | 11.2 | 88.5 → 90.8 | 0.018% |

Halve the crop coordinates and size for 720p. The hero, town entrance and paths
remain clear. Forest changes are hard to see at travel zoom. Only one forest batch
had a qualifying within-cap cut, the blue jacaranda. That substitution ran at 11.5 FPS.
The small timing differences do not establish a speedup. Both integrated targets
have headroom in these views. A static sample cannot establish wind shimmer or
the cost of applying larger source budgets across future maps.

Local comparison files are in `.shots/detail3/`. Open `review.html` for the sliders.
Each run contains `times.csv`, `models.csv`, the Godot log and matched PNGs. The
temporary probe is `test.gd` and the audit input is `.shots/detail3-review.csv`.
