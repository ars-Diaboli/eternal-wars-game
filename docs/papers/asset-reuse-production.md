# Shared nature geometry and reusable model parts

**Adventure map asset reuse · 21 December 2026 · Godot 4.8 .NET**

## Nature geometry

The [tier importer](../technical/development.md#nature-texture-tiers) lets one scene serve both
sets of textures. The opaque pilot used Perched Granite, Rockfall Chute and Limestone Flutes.
The second group covers 50 more obstacles, 51 trees, eight dead trees and ten shrubs. The three
reviewed pairs Cotton Hummock, Roped Lava and Sea Cobbles keep their separate files. The
material catalog retains its existing bindings.

| Windows Desktop pack entries | Scenes before → after | Before, bytes | After, bytes |
|---|---:|---:|---:|
| Opaque obstacles | 516 → 258 | 238,474,626 | 119,231,445 |
| Trees, shrubs and remaining foliage | 238 → 119 | 107,767,907 | 53,873,526 |

The imported scenes saved **165.1 MiB** before the equipment rebuild. Compare only the
`.godot/imported/<stem>.glb-*.scn` entries for the selected names with the
[pack index reader](../../tools/material-export.py). All 5,481 compressed texture entries and
2,900 nature PNG import records matched in size and checksum. This isolates package size from
runtime performance and excludes unrelated differences in the exports.

1. Compare both source GLBs before removing a duplicate. Compare the original ordered material
   properties and channel paths with the imported slots resolved against each tier. All 754
   model and tier combinations matched across 1,026 surface bindings.
2. Verify obstacle, tree, dead tree and shrub index resources in all three applications. In
   fresh Low and High games on `tools/smoke/nature.ewmap.json`, 99 distinct live nature albedos
   per run resolved to the expected folder. No opposite-tier counterpart was cached.
3. Run `tools/geometry-baseline.ps1 -WoodlandSample`. All 270 submitted counts matched the
   expected counts across High, Medium and Low. The sweep exercised 1024, 512 and 256 px
   sampling. These are sampling levels, separate from the two on-disk texture sets.
4. Review the nature, fog reveal, Ember March, mills and landscape stamp smoke views. All 96
   editor frames matched the control before the new shore artwork. Review the updated previews
   and `game-map-sites` after assembling the props.

## Interactable parts

The authoring scripts assemble parts before the final shading pass. Each map object keeps its
original placement, visibility, animation and removal behavior. The [reproduction tests](../../tools/test_model_parts.py)
compare all 25 outputs byte for byte with their shipped GLBs. This change saves authoring work.
It makes no reduction in the number of runtime site meshes.

| Generator | Variants | Reusable parts |
|---|---:|---|
| [Wayposts](../../tools/site_wayposts.py) | 18 | Four eyes and four windows share the fitted inlay. Eight border posts and two quest posts use badges, gate jambs or pikes. |
| [Sacred sites](../../tools/site_sacred.py) | 5 | Three monoliths share a frame with distinct marks. Two fountains share basins with separate crowns and jets. |
| [Mines](../../tools/mine-models.py) | 2 | The mercury hall, workbench and kiln each assemble in active and ruined states. |

Keep the coloured shape cues and directional marks. A runtime split of the eyes would need
a separate mixed-colour benchmark and a check of the baked shading at each socket.

## Fishing equipment brief

Use the existing stilt hut, placements and owner-supplied surface maps. Keep the two blocked
creel clusters at one tile each and the jam at two tiles. The small beach trap needs two open
cages with strong rims, a dark throat and a pale coil of rope. Give the swamp traps rounder
shoulders, a narrowing mouth, a tether, a post and rushes. Keep the jam's crossing trunks,
light splintered ends, stones and dark gaps. All three are background scenery. Reserve the
extra 50–100% visible detail for interactables of the same size.

At 2560 × 1440 and normal 15 m travel zoom, use the existing placement scale and about
63 pixels per world unit. The estimates below use the original bounds at zero yaw, including
the vertical span projected at the camera tilt. The equivalent sides are from the
[1440p reference](geometry-targets-2026-12-19.csv). Keep the [2 px² threshold](../technical/geometry.md#authoring-limits).
Use the stricter existing audit caps for these trials.

| Model | Fitted travel estimate | Reference side | Travel target | 1440p cap | Trial cap |
|---|---:|---:|---:|---:|---:|
| Lobster creels | 62 × 50 px | 51.17 px | 1,600 | 6,000 | 3,000 |
| Willow traps | 73 × 67 px | 59.88 px | 1,600 | 6,000 | 3,000 |
| Driftwood jam | 114 × 80 px | 88.47 px | 3,200 | 10,000 | 6,000 |

Compare the original and the assembled parts at 7, 15 and 28 m. Test the two LOD bands,
silhouette, highlights inside the cage, shadows and the readability of nearby supplies.
Keep one placement and removal operation. Keep geometry and material import controls
separate from any balance changes to shipped maps.

## Rendering the baskets

The [equipment generator](../../tools/fishing-equipment.py) uses a shell twice at two scales,
with a recessed funnel and real gaps. The beach version has a rope coil. The marsh version has
a tether and post. The jam uses three broken log shapes in five placements, plus stones and the
same rushes as the willow traps. Each assembly has one opaque surface, the original bounds and
the original texture paths. There is no new cutout pass or texture allocation.

| Cluster | Original LOD0 / LOD1 / LOD2 | Joined LOD0 / LOD1 / LOD2 |
|---|---:|---:|
| Lobster creels | 18,040 / 14,902 / 11,828 | 2,978 / 2,684 / 2,391 |
| Willow creels | 9,236 / 8,886 / 8,384 | 2,977 / 2,582 / 1,914 |
| Driftwood jam | 9,267 / 6,093 / 5,035 | 2,337 / 1,667 / 1,352 |

All three pass the [geometry audit](../../tools/geometry-audit.cs). The
[switch probe](../../tools/geometry-pairs.gd) passed 18 comparisons at 160 and 50 px with
yaws of −45°, 0° and 45°. In the landing and fishery game views at 7, 15 and 28 m, the two
openings, tied traps, crossed logs and supply approach remained distinguishable.

### Lobster trap GPU time

Use the same material, shadow-casting directional light and ground plane in a 2560 × 1440
Forward+ viewport on the RX 7900 XT. Draw one cluster, then a 16 × 8 grid with MultiMesh.
Fix the original and joined versions to LOD1 at 7 and 15 m and LOD2 at 28 m. The split
prototype uses the full shell twice with independent transforms and a separate coil group.
It has 2,978 triangles and no independent cuts. Run the three cases in both orders. Discard
13 frames and average the two 31-frame medians for each case.

| 128 clusters | Original | Joined | Split | Visible draws, joined / split | Shadow draws, joined / split |
|---|---:|---:|---:|---:|---:|
| 7 m | 2.212 ms | 0.752 ms | 0.753 ms | 2 / 3 | 7 / 10 |
| 15 m | 1.835 ms | 0.591 ms | 0.609 ms | 2 / 3 | 6 / 8 |
| 28 m | 1.370 ms | 0.523 ms | 0.533 ms | 2 / 3 | 3 / 4 |

One cluster at travel zoom measured 0.304, 0.299 and 0.298 ms respectively. The timings
include the plane and shadows. They measure the viewport as a whole, with no isolated
fragment counter or full-game FPS estimate. Keep the joined mesh for its lower draw count,
one switching boundary and lower submitted geometry at distance. The repeated grid is an
intentional stress case. A single fishing settlement should have little measurable effect.

See [regeneration and checks](../technical/geometry.md#reusable-assemblies) and the
[remaining reuse work](asset-reuse-plan.md#step-3-consolidate-only-compatible-texture-uses).
