# Shared nature geometry and reusable model parts

**Adventure map asset reuse · 21 December 2026 · Godot 4.8 .NET**

**Implemented.** This report preserves the [reuse plan](asset-reuse-plan.md) experiments,
including rejected alternatives and measurements from the original five maps. For later work,
use the [asset pipeline](../technical/asset-pipeline.md), the [16-map composition review](scenery-composition/README.md)
and the [map composer](../technical/map-composing.md). The guard import results describe
the earlier portrait meshes. See [creature guards](../design/presentation/adventure-map.md#creature-guards)
for the live roster.

## Nature geometry

The [tier importer](../technical/asset-pipeline.md#nature-texture-tiers) lets one scene serve both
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

## Buildings, scenery and clutter

The same importer serves **160 additional models**. Compare the selected imported scene
entries in two Windows Desktop packs as above. The saving is **40,000,730 bytes (38.15 MiB)**.
These numbers measure packaged scenes. They do not measure frame rate or video memory.

| Family | Scenes before → after | Before, bytes | After, bytes |
|---|---:|---:|---:|
| Static buildings | 44 → 22 | 21,951,628 | 10,978,044 |
| Brook mill and post windmill | 4 → 2 | 1,848,766 | 925,143 |
| Rural props | 24 → 12 | 8,675,179 | 4,336,756 |
| Geological scenery | 44 → 22 | 20,113,727 | 10,061,641 |
| Ground clutter sources | 204 → 102 | 27,424,967 | 13,711,953 |

1. Compare both GLBs byte for byte. In Game, MapEditor and Harness2D, compare the imported
   main and shadow arrays, material properties and resolved slots at both resolutions.
   All 320 combinations matched the original Game scenes in each app. Keep the
   [eight protected pairs](../technical/asset-pipeline.md#nature-texture-tiers) separate.
2. Verify the obstacle, scenery, fossil and cover groups with `tools/geometry-index.gd`.
   The 190 baked ground-cover meshes remain independent of the source GLBs. For the large
   rock pilot, compare both signatures and the oriented triangles at each cut. The
   [shadow index order](geometry-order-2026-12-19.md) differs from the visible order.
   Both passes retained 3,402 and 1,600 triangles at the two cuts.
3. Check live cache paths in fresh Low and High games. Mills, village, scenery models and
   nature loaded 6, 6, 3 and 9 distinct maps from the converted set respectively at each
   preset. None of their opposite-tier maps were cached. Check clutter bindings at import
   because normal ground cover draws from the bake.
4. Compare the editor landscape stamps, mills, nature, both scenery model views and both
   material quarry views. The largest frame mean absolute RGB differences on a 0–255
   scale were 0.62 for 96 editor frames and 1.10 for 230 game frames. Refresh stale
   object imports if the editor or quarry logs report invalid quarry texture UIDs.
5. Compare the texture entries separately. All 3,750 packaged PNG import records in the
   three folders matched. Six of 5,465 compressed textures differed after Godot reimported
   the full small and medium rock maps. The source PNGs and compressed sizes were unchanged.
   Mean absolute RGB differences on the decoded top mip ranged from 0.59 to 2.86 out of 255.

## Shared texture imports

The [source comparison](asset-reuse-2026-12-21/texture-pairs.csv) identifies 16 pairs with
matching image bytes and import settings. The [tier table](../technical/development.md#nature-texture-tiers)
retains a different light path where the two reductions diverge. The packs use 0.38 for
obstacle cutouts and 0.39 for tree leaves.

| Materials | Shared imports | Kept separate |
|---|---:|---|
| Pine Scour and Bristlecone Pine | 5 | Light colour |
| Curtain Willow and Mountain Birch | 4 | Light colour and full normal |
| Moss Matriarch and Alpine Larch | 4 | Both colours |
| Larch Hollow and Alpine Larch | 1 | Light colour |
| Spruce Bowl and Mountain Hemlock | 1 | Light colour |
| Wall stone and lava fissures | 1 | Rift emission mask |

1. Follow existing references first. Old Root, Pine Gate and Stormfall also consume the pine
   images. Across all five foliage groups, 20 obstacles use maps from eight trees. Only image
   URIs changed in the GLBs. Compare the binary mesh chunks and the imported slots independently.
   All 754 model and tier combinations matched the original material settings and image bytes.
2. Rebuild the light textures with the [texture tool](../../tools/model-textures.py). The light
   willow and birch normals must still agree. Check the [leaf coverage generator](../../tools/leaf-mips.gd)
   against the imported resources. Its 127 images and 800 mip samples reproduced the existing
   table exactly.
3. Generate fresh bindings with `dotnet run --file tools/material-usage.cs` and pass the TSV
   to [the audit](../../tools/material-audit.py). All 16 original paths had zero remaining
   consumers. The reduced library passed the dependency check across 1,141 models. All three
   fissures and the broken caldera keep the crack mask. Walls and mountains use the same
   stone colour without that mask.
4. Inspect the pine obstacles beside lava fissures and a mountain at 7, 15 and 28 m. Compare a
   second wind phase at 7 m. The four Low images matched pixel for pixel. On High, the largest
   mean absolute difference was below 0.025 on a 0–255 channel scale. Repeating the new
   High capture without changing any assets produced a difference of up to 0.027. The
   silhouettes and glowing fissures remained readable. The live resource log showed a
   single pine albedo on High and both distinct light albedos on Low.
5. Compare model PNG remaps and compressed texture checksums in the Windows Desktop packs.
   Model PNG imports fell from 4,195 to 4,179 and compressed textures from 5,481 to 5,465.
   The retired payloads totalled **3,061,008 bytes (2.92 MiB)**, including 1,005,252 bytes for
   the pine group. Every retained model image matched its original payload. The control pack
   lacked the app-local C# solution and served only as a texture index. The final export used
   the release workflow's temporary solution and completed without warnings.

## Guard portraits and world paint

The [paint command](../technical/development.md#guard-paint) uses one editable portrait per
catalog creature. A clean rebuild from 189 portraits reproduced all **378 world PNGs**
byte for byte, including the 256 px alpha edges. The 11 additional UI images outside the
creature roster produce no guard paint. A second run requested no edits. A fresh Godot project
using the same `res://shared/` layout reproduced all 567 import parameter sets and all 567
imported texture payloads byte for byte against the Game cache.

The [regeneration tests](../../tools/test_guard_paint.py) exercise a missing output tree, a changed
portrait and an incorrect UI import on world paint. The [file checks](../../tests/EternalWars.Core.Tests/Data/ModelTextureFilesTests.cs)
compare full paint with portrait bytes and check the source paths, distinct UIDs, compression
and mip policy. The three apps verified the imported mip settings and LODs for the entire roster.
Both paint previews covered 189 guards. Review recruitment portraits, the Imp under fog and
the guard battle alongside the previews.

The deliverable is a single editing and regeneration path. The two 512 px files already share
their payload in Git LFS. Godot retains three different imports per creature, so this change
does not reduce the exported texture count.

## Shared object finishes

The [workshop recipes](../technical/development.md#shared-object-finishes) cover **394 structural
surfaces on 154 models**. Loading all of them together in Godot now gives six distinct structural
material resources, down from 394. The source GLBs and four quarry images are unchanged.

| Workshop | Models | Weathered stone | Timber | Alloy | Normal scale |
|---|---:|---:|---:|---:|---:|
| Sites, including towns and the Eyes of the Magi | 135 | 135 | 85 | 129 | 0.48 |
| Mines, deposits and obelisk | 19 | 19 | 13 | 13 | 0.51 |

The site workshop keeps its planar projection. Mine beams retain the grain along their edges.
The same texture can serve both meshes because the layout travels with the vertices. Alloy keeps
its own metallic and roughness factors. Cut stone, timber and metal retain baked shading and
weathering. The bindings exclude the saw, effects, mineral stock, glass and pickup materials.

1. **Control.** Capture Ember March on High and Low at 2560 × 1440, with revealed ground, day 4
   lighting and seed 42. Inspect the ore cart, timber frame and stone cut at 7 m near (10, 11).
   Inspect the road, roofs and mine yards from (8, 9) at 15 and 28 m. Check the single ore mine
   before applying the same bindings to the remaining sites.
2. **Appearance.** The three Low comparisons matched pixel for pixel. On High, the greatest
   mean absolute difference per colour channel was below 0.013 on a 0–255 scale. The entrance,
   rails, roof edges and nearby resource colours remained distinct. Review `editor-towns`,
   `game-map-sites`, `game-object-services`, `game-placeholders`, `game-mills`, `game-fog-reveal`
   and `game-fog-memory` together.
3. **Imports.** Compare surface arrays and stored material values in filename and surface order,
   resolving texture resources by path. The original Game digest matched Game, MapEditor and
   Harness2D after conversion. All three passed the main and shadow LOD checks. A separate clean
   project imported the 154 objects and six resources without changing quarry texture settings.
4. **Cost.** Game's 154 imported scene files totalled 30,205,138 bytes before and 30,151,420
   after. The six external source resources add 5,086 bytes. This is a local cache comparison.
   The gain is maintaining six finishes and reusing their material instances. No export size,
   draw count, video memory or frame rate improvement is inferred.

## Interactable parts

The authoring scripts assemble parts before the final shading pass. Each map object keeps its
original placement, visibility, animation and removal behavior. The [reproduction tests](../../tools/test_model_parts.py)
compare the 63 outputs below byte for byte with their shipped GLBs.

| Generator | Variants | Reusable parts |
|---|---:|---|
| [Wayposts](../../tools/site_wayposts.py) | 18 | Four eyes and four windows share the fitted inlay. Eight border posts and two quest posts use badges, gate jambs or pikes. |
| [Sacred sites](../../tools/site_sacred.py) | 5 | Three monoliths share a frame with distinct marks. Two fountains share basins with separate crowns and jets. |
| [Mining workshops](../../tools/mine-models.py) | 18 | Six yards share equipment across operating and abandoned states. Each resource has a separate deposit. |
| [Faction architecture](../../tools/site_architecture.py) | 20 | Ten towns and ten dwellings use shared building parts and regional finishes. |
| [Roadside services](../../tools/site_roadside.py) | 2 | One tavern and one market share carpentry and masonry across regions. |

Keep the coloured shape cues and directional marks. A runtime split of the eyes would need
a separate mixed-colour benchmark and a check of the baked shading at each socket.

## Fishing equipment brief

Keep the stilt hut's placement and the owner-supplied surface maps. Keep the two blocked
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
| Fisher's stilt hut | 150 × 223 px | 148.21 px at intake | 6,400 | 14,000 | 14,000 |

Keep the hut's two-by-three blocked footprint, original bounds, forward-facing
stairs and unflagged silhouette. Reuse its common surface maps. Show an uneven
timber platform, cross-braced piles, a worn roof, a drying net and a small creel.
Mark the splash line on the piles. Use the same basket construction on shore and
on the landing. The hut estimate uses the projected bounding box at 0.3776 scale.

Compare the original and the assembled parts at 7, 15 and 28 m. Test the two LOD bands,
silhouette, highlights inside the cage, shadows and the readability of nearby supplies.
Keep one placement and removal operation. Keep geometry and material import controls
separate from any balance changes to shipped maps.

## Rendering the baskets

The [equipment generator](../../tools/fishing-equipment.py) bends the stakes and weave
together around an open funnel. A coiled line and float sit beside the beach traps.
The marsh traps share a tether post. The jam uses three broken log shapes in five
placements, with forked branches, stones and the same rushes as the willow traps.
Both basket types appear on the stepped landing beneath the hut's shingled gable.
Each assembly keeps one opaque surface, the original bounds and the original texture paths.

| Cluster | Original LOD0 / LOD1 / LOD2 | Joined LOD0 / LOD1 / LOD2 |
|---|---:|---:|
| Lobster creels | 18,040 / 14,902 / 11,828 | 2,984 / 2,712 / 2,628 |
| Willow creels | 9,236 / 8,886 / 8,384 | 2,601 / 2,537 / 1,843 |
| Driftwood jam | 9,267 / 6,093 / 5,035 | 4,424 / 3,792 / 2,472 |
| Fisher's stilt hut | 12,930 / 7,806 / 4,789 | 11,174 / 8,049 / 4,137 |

All four fit the [geometry audit](../../tools/geometry-audit.cs) caps. The
[switch probe](../../tools/geometry-pairs.gd) passed 24 comparisons at 160 and 50 px with
yaws of −45°, 0° and 45°. In the landing and fishery game views at 7, 15 and 28 m, the two
openings, tied traps, crossed logs and supply approach remained distinguishable.

### Lobster trap GPU time

These timings apply to the assembly trial with a 2,978 / 2,684 / 2,391 triangle
joined mesh. The current woven model needs a separate timing run for a direct comparison.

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
[shipped map plan](asset-reuse-plan.md#step-6-use-the-parts-to-improve-shipped-maps).

## Vehicle and building assembly brief

Use the existing two-cell rural footprints, axes, pivots, full and light farm maps and
vertex colours. At 2560 × 1440, 15 m travel zoom, 0.3776 scale and a broadside view,
budget the complete joined mesh including its load. Keep the 2 px² review threshold.

| Scenery | Approximate fit in pixels | Travel target | Hard near cap |
|---|---:|---:|---:|
| Timber wagon | 139 × 78 | 3,200 | 10,000 |
| Hoop wagon | 127 × 78 | 3,200 | 10,000 |
| Wrecked ale cart | 102 × 89 | 1,600 | 6,000 |

Keep the timber ropes, striped cloth, sprung wheel and spilled keg readable. Preserve
the shafts pointing along +X. Swap cargo during authoring and export one opaque surface.
Keep axle and wheel placement independent of the load. Drape the canvas between
the hoops, lash the logs under tension and break the rim beside the missing spokes.
For mines and regional buildings retain the [existing fit and caps](geometry-2026-12-19.csv)
and require byte-identical output. Keep entrances, animation channels and faction silhouettes.

### Modular vehicles

The [vehicle workshop](../../tools/rural_vehicles.py) fits a wheel, axle, bed and shafts to
each chassis. A load supplies its fittings, such as ropes and stakes for logs or hoops for
cloth. The wreck tips the assembled body, then places the loose wheel and debris on the
ground. The [scenery exporter](../../tools/scenery_parts.py) fits every load relative to the
default vehicle so the wheels and pivot stay fixed. All nine combinations are authoring
options. The three shipped recipes keep their catalogue entries and one surface each.

| Model | Original near | Joined near | Travel | Far |
|---|---:|---:|---:|---:|
| Timber wagon | 9,186 | 6,640 | 4,675 | 3,131 |
| Hoop wagon | 11,464 | 6,266 | 5,200 | 3,456 |
| Wrecked ale cart | 6,240 | 3,834 | 3,220 | 1,561 |

The [switch probe](../../tools/geometry-pairs.gd) checks three angles per vehicle at
160 and 50 px. All 18 comparisons stayed within two pixels at the first switch
and one pixel at the second.
At 7, 15 and 28 m check the load shapes, the detached wheel and the drawbars against the
ground. The quarry, expedition and battlefield stamps use these vehicles.

### Mining and faction buildings

Each resource has an ordered recipe in `WORKS`. Preserve its order for seeded wear and
shading. The ore track selects cart travel and wheel rotation independently of what the
crate holds. A parked cart and the abandoned yard carry no rolling animation. The rock
faces share a ledge builder, with separate mineral palettes and profiles. Check the
whole model including UV2 when changing any moving part.

Build a regional set from the same fabric, hall shells, hipped roofs, towers, canopies,
walls, bridges and ornaments. Keep the entrance, landmarks and layout in each site's
recipe. Haven's sunburst, Sylvan bridges and swamp shells can recur at different sites.
Conflux and Dragon Utopia supply dwellings and non-playable town exteriors. [Rebuild the assembled models](../technical/geometry.md#reusable-assemblies)
before replacing any shipped mesh.

## Cultivated land and regional hamlets

### Generation brief

These are decorative obstacles. Fit the entire clump or yard to its blocked rectangle,
including the outer leaves, shafts and eaves. Use a single opaque surface with the
farm grain, baked vertex tints and a shared geometry source for both texture sets.
At 2560 × 1440 and 15 m, one world unit is about 63 px. Use these approximate
broadside fits at nominal scale, the 2 px² threshold and the lower of the listed
cap and the [intake audit](../technical/geometry.md#authoring-limits).

| Family | Cells | Fit in pixels | Travel target | Near cap |
|---|---|---:|---:|---:|
| Grafted apple and flowering cherry | 2 × 2 | 88 × 95 | 3,200 | 6,000 |
| Orchard group | 3 × 2 | 152 × 108 | 6,400 | 10,000 |
| Wattle kitchen garden | 2 × 2 | 104 × 105 | 3,200 | 6,000 |
| Standing and harvested wheat | 3 × 2 | 157 × 104 | 6,400 | 10,000 |
| Sunflower border | 2 × 1 | 96 × 56 | 3,200 | 3,000 |
| Plough, harrow, hay tools and stooks | 2 × 1 | 92 × 42 | 1,600 | 3,000 |
| Eight regional settlements | 3 × 3 | 150 × 157 | 6,400 | 10,000 |

### Using the pieces

The editor lists eleven **Farmyard** pieces. Line the road with the grafted apple,
flowering cherry or sunflower border. Set the fenced orchard and wattle garden back
from the road. Alternate standing wheat with cut stubble and place the plough,
peg harrow, hayfork rack or bound sheaves at a field edge. The two individual trees,
standing wheat and sunflowers respond to wind. The orchard stays rigid with its fence.

Each **Hamlet** occupies nine blocked cells. Three buildings share a working yard.
Keep the road outside the yard and leave flags, bright lights and entrances to
interactive sites. Choose the builder explicitly when two factions share a terrain.

| Faction | Settlement | Identifying detail |
|---|---|---|
| Haven | Cider village | Slate and clay gables around apple crates |
| Inferno | Furnace village | Stepped vents and a coal hearth |
| Academy | Survey village | Copper domes and a tripod telescope |
| Stronghold | Herders’ camp | Stitched hide tents and a pen |
| Sylvan | Coppice village | Layered green roofs and cut timber |
| Swamp Bestiary | Fishing village | Reed huts on piles and a plank landing |
| Dungeon | Lapidary village | Purple spires and a crystal yard |
| Necropolis | Masons’ village | Stepped stone roofs and dressed slabs |

Use the editor palette or its terrain-aware scatter brush. The random map generator
keeps the `scenery.farmyard.harvest-` and `scenery.hamlet.faction-` rows out of its
version 40 pool to preserve shared seeds. Shipped scenarios need explicit placements.

### Reproduction

The [two assembly tools](../technical/geometry.md#reusable-assemblies) share the wagon
grain maps and bake local colours into one opaque surface per piece. The faction
recipes read the existing architecture styles. Each faction has a separate yard layout.
Buttresses and a belfry identify Necropolis, soot-darkened hoods mark Inferno and
pole braces support Stronghold hides. The fieldwork atlas separates grain, soil and
fine fibres. The wheat field uses 8,112 → 7,948 → 5,394 triangles. The apple tree
preserves its open crown at both switches (5,738 → 5,738 → 5,573).
Check both switches from three headings per model with `geometry-pairs.gd`.

## Forest idols, fallen castles and landforms

### Generation brief

All are decorative obstacles. At normal travel zoom (15 m at 2560 × 1440)
fit the whole silhouette inside the blocked area through the size and turn range.
Use the 2 px² threshold, the tighter of these caps and the
[intake audit](../technical/geometry.md#authoring-limits), one opaque surface and
the existing neutral rock maps. Keep the brow and antlers legible from above.
Break the masonry in steps, bury detached stones in the blocked area and fill
arches with rubble so a player can see that the route is closed.

| Family | Cells | Approximate fit in pixels | First travel LOD target | Full mesh cap |
|---|---|---:|---:|---:|
| Forest idols | 2 × 2 | 91 × 86 | 3,200 | 6,000 |
| Fallen keep, gate and hall | 3 × 3 | 148 × 147 | 6,400 | 10,000 |
| Broken curtain and leaning wall | 3 × 1 | 154 × 55 | 3,200 | 6,000 |
| Corner bastion | 2 × 2 | 92 × 98 | 3,200 | 6,000 |
| Outcrops | 2 × 2 | 87 × 78 | 3,200 | 6,000 |
| Peaks and ridges | 3 × 3 with one corner free | 147 × 139 | 6,400 | 10,000 |

### Placing the pieces

Search the editor for **Antlered forest idol**, **Owl of the old wood** or
**Grove of carved ancestors**. Face the carvings towards a clearing. A split round
keep, buried castle gate and roofless castle hall form three different centres for
a ruined castle. Extend them with the breached curtain wall, leaning rampart or
crumbling wall corner. The corner sits under Ruins because it occupies a square.
The barred gate blocks all nine cells. Give the road a visible route around it.

Each terrain below has a small and a large formation. The
[scenery table](../../src/Core/data/scenery.csv) lists additional compatible grounds.
Use the larger piece to frame an approach. Its unturned footprint is `BBB/BBB/BB.`.
Turning or mirroring it moves the free corner with the slope. The fen, chalk and
reef pieces have submerged bases for shallow water. Impassable Rock and deep Water
use [cliff faces and sea stacks](../design/presentation/art-direction.md) instead of
placed objects.

| Primary terrain | Outcrop | Mountain |
|---|---|---|
| Grass | Lichen-covered pasture boulders | Green limestone knoll |
| Dirt | Gully clay shelves | Rain-cut ochre butte |
| Rough | Tilted sandstone fins | Folded hogback ridge |
| Highlands | Jointed granite blocks | Twin granite horns |
| Forest Floor | Root-bound forest rocks | Mossy split crag |
| Wasteland | Balanced capstones | Wind-cut chimney rocks |
| Snow | Snow-capped erratics | Snow cornice arête |
| Lava | Fractured lava pillows | Breached cinder cone |
| Subterranean | Flowstone fans | Dripstone cathedral |
| Sand | Wind-faceted desert stones | Layered desert mesa |
| Swamp | Peat-covered skerries | Fen limestone towers |
| Beach | Wave-cut chalk ledges | Sea arch and stacks |
| Ice | Rafted ice slabs | Glacial seracs |
| Shallow Water | Tidepool rim | Drowned basalt pinnacles |
| Cursed Lands | Bone-white rock spurs | Splintered black crown |
| Rocky Ground | Shattered scree apron | Shattered ridge and talus |
| Tundra | Moraine boulder train | Rust-streaked nunatak |
| Stone Circles | Frost-sorted boulder rings | Frost-shattered tor |
| Coal Mine | Exposed coal seams | Banded shale escarpment |

These are blocking decorations for hand placement and editor scatter. Rows with
the `.authored-` marker stay outside the version 40 random map pool. The
[assembly tools](../technical/geometry.md#reusable-assemblies) reuse four existing
sets of stone maps across 47 models. Check all three headings at both LOD switches.

## Industrial districts and terrain edges

### Generation brief

Use the [2 px² threshold and intake limits](../technical/geometry.md#authoring-limits)
at 2560 × 1440 and normal 15 m travel zoom. Take the smaller of the audit cap and
the cap below. Keep the entrance row empty for working and abandoned sites. Match
the regional roofline while preserving the original cart, saw, resource stock and
lantern positions. A decorative workshop has no banner or entrance.

| Family | Footprint | Approximate fit in pixels | First travel LOD target | Full mesh cap |
|---|---|---:|---:|---:|
| Ore galleries, working and abandoned | 3 × 2 plus approach | 169 × 148 | 6,400 | 10,000 |
| Sawmills, working and abandoned | 3 × 2 plus approach | 184 × 151 | 10,000 | 10,000 |
| Faction workshops | 2 × 2 | 93 × 94 | 3,200 | 6,000 |
| Ice, shore and volcanic fragments | 1 × 1 | 43 × 39 | 720 | 1,500 |
| Banks, weirs and drifts | 2 × 1 | 93 × 48 | 1,600 | 3,000 |
| Seasonal work sites, islets and collapses | 2 × 2 | 92 × 89 | 3,200 | 6,000 |
| Ruined towers and larger works | 3 × 2 | 145 × 98 | 6,400 | 10,000 |

### Placing the pieces

1. Place an ore mine or sawmill as usual. The [regional style](../design/presentation/art-direction.md)
   follows each viewer's known gates and entrance terrain. Reopening retains the local roofline.
   The sixteen working and sixteen abandoned versions share the neutral models' quarry textures,
   animated components and footprint. Other resource sites keep their existing art.
2. Leave the approach clear. Pick a matching workshop by name for the yard beside it.
   Each of the eight workshops occupies four blocked cells and has no interaction.
3. Break ice sheets with rafted slabs and pressure ridges. Use snow fences on slopes,
   the stranded sledge along a winter road and the cutters' yard beside a crossing.
4. Put the wicker weir, broken pier and reed ferry at the waterline. Use lotus and
   arrowhead in the shallows and the peat stage, rice beds and smoking house beside them.
5. Frame volcanic roads with clinker, vent chimneys and obsidian. Ash picks out the
   upper edges under red light. Group brick racks and casting channels near the foundry.

The 48 decorative rows are available for explicit placement and editor scatter. They stay
out of seeded map generation. Existing maps acquire the regional industrial variants
without recording a new faction, changing an object ID or moving an entrance.

### Geometry checks

| Models | Count | Full triangles | Middle band | Far band |
|---|---:|---:|---:|---:|
| Ore mines and sawmills | 32 | 264,964 | 238,061 | 159,166 |
| Workshops | 8 | 23,044 | 22,322 | 19,043 |
| Ice and snow | 12 | 25,854 | 20,050 | 14,546 |
| Shores and wetlands | 16 | 32,108 | 31,066 | 23,540 |
| Volcanic ground | 12 | 28,622 | 22,844 | 15,839 |
| Total | 80 | 374,592 | 334,343 | 232,134 |

These are sums over one copy of each mesh, independent of placement frequency. Check both
switches from three angles per model. The [assembly tests](../../tools/test_model_parts.py)
compare the saw, cart and air effects with the neutral models and sweep the scenery through
its permitted rotations at maximum scale. The models use existing texture sets.

## Roads, working caves and forest edges

### Generation brief

At 2560 × 1440 and normal 15 m travel zoom, use the [2 px² threshold and intake limits](../technical/geometry.md#authoring-limits).
Take the smaller of the audit cap and the full mesh cap below. Keep all scenery within its blocked
footprint through rotation and size variation. These pieces have no visit tile. Place outlets beside
the road, leaving the route itself clear. Keep mine machinery unflagged and shafts barred.
Use low regrowth and exposed soil to distinguish animal burrows from cave entrances.

| Decorative role | Footprint | Estimated fit in pixels | Travel target | Full mesh cap |
|---|---|---:|---:|---:|
| Markers, cave deposits and forest details | 1 × 1 | 42 × 38 | 720 | 1,500 |
| Banks, troughs, galleries and fallen wood | 2 × 1 | 93 × 47 | 1,600 | 3,000 |
| Plots, machinery and forest groups | 2 × 2 | 93 × 89 | 3,200 | 6,000 |
| Larger work sites and woodland openings | 3 × 2 | 145 × 98 | 6,400 | 10,000 |

Use the wagon atlas by material. Orient grain along timber, reserve the cracked surface
for mineral deposits and keep smooth fabric and irregular soil clear of timber grain.
Work within the caps above. Prioritise broken silhouettes, branching stems, undercut
banks, moss and iron staining, recessed joints and believable contact with the ground.
Keep muted olive, peat, bone, weathered oak and cold grey-blue in the shade. Check the
forms without scene grading as well as against the rider at travel zoom.
Reuse wagon parts from the farm plots and cut stone and rock profiles from the castle
and terrain kits. The catalog already has a fern nurse log,
a torn root plate, a rockfall chute and a dripstone cathedral. Add the surrounding processes,
such as regrowth, drainage, mineral deposition and material sorting, at smaller scales.

### Placing the pieces

- **Roads and fields.** Place the ditch beside a field and the arched culvert on the
  downhill side of the road. Turn the outlet towards open ground. End the furrows at a hedge
  or a cut terrace. Group the threshing circle and winnowing stand near the wheat.
- **Underground and mining.** Use the calcite terraces, collecting funnel and pearl basin
  in a wet cave. Lead from the broken rails to the grading chute, washing jig and settling
  pit. Leave the mine's approach visible between the machinery and the road.
- **Forest edges.** Give the rookery sky behind its upper branches. Place the coppice and
  root arch beside mature trees. Keep low details such as ground nests and the badger sett
  on the open side of a clearing where the canopy will not hide them.

Use the editor's object browser or terrain-aware scatter brush. The 52 authored rows keep
the current generator's random draws unchanged. Ditches, dams and flumes occupy their own
blocked cells. They have no effect on water simulation or road connectivity.

### Geometry and reuse

The [landscape assembly tool](../../tools/landscape_details.py) reads fitted footprints from the
catalog. Each piece uses one surface with the timber wagon atlas or the
[organic atlas](#organic-surface-brief). The
[finish pass](../../tools/landscape_finish.py) separates grain, fine texture and cracked
mineral regions, shades recesses from upper-hemisphere samples and varies wear by height.
The images, object identifiers, footprints and placement rules stay shared across tiers.
The [level selection rules](../technical/geometry.md#lod-targets-for-future-models) retain
two reductions for 46 pieces and one for six.

| Family | Models | Full triangles | Middle band | Far band |
|---|---:|---:|---:|---:|
| Roads and agriculture | 16 | 40,143 | 36,847 | 24,531 |
| Caves and mining | 20 | 58,449 | 47,582 | 31,304 |
| Forest ecosystems | 16 | 52,323 | 44,800 | 35,077 |
| Total | 52 | 150,915 | 129,229 | 90,912 |

These are totals for one instance of each model. All 52 meet the intake caps. The 312
silhouette comparisons cover both switch sizes from three headings. The meshes take
12,173,128 bytes and the level resources 1,829,853 bytes on disk, excluding import caches.

### Visual review priorities

#### Natural forms and weathering

Use the fitted sizes and near caps in [cultivated land](#cultivated-land-and-regional-hamlets),
[landforms](#forest-idols-fallen-castles-and-landforms) and [terrain edges](#industrial-districts-and-terrain-edges)
at 15 m, 2560 × 1440. Apply the 2 px² threshold and the lower audit cap where applicable.
Keep the 11 farms, 16 tidal pieces, 12 volcanic pieces, 38 landforms and eight hamlets
decorative with their existing blocked cells and no approach. Preserve tidal skirts below
the waterline, the walkable corner of peaks, crop wind and settlement orientation.
Reuse the fieldwork atlas and the rock finishes, the open foliage and crevice shading
from the landscape kit, and the existing faction roof and yard recipes. Spend geometry
on irregular branch silhouettes, split shorelines, fractured rock and working eaves.

The [rock finish](../../tools/rock_weathering.py) follows bedding planes and shades
recesses. Apply snow and ash according to exposure and slope. Cluster broken stone
along the downhill edge. The [landscape finish](../../tools/landscape_finish.py)
keeps wood grain off the leaves and darkens the splash line on partially submerged posts.

| Fitted scenery | Count | Full triangles | Middle band | Far band |
|---|---:|---:|---:|---:|
| Fields and orchards | 11 | 46,222 | 45,071 | 36,373 |
| Shores and wetlands | 16 | 32,108 | 31,066 | 23,540 |
| Volcanic ground | 12 | 28,622 | 22,844 | 15,839 |
| Outcrops | 19 | 51,786 | 40,056 | 27,103 |
| Peaks | 19 | 74,741 | 60,105 | 41,795 |
| Faction hamlets | 8 | 56,068 | 52,508 | 37,310 |
| Total | 85 | 289,547 | 251,650 | 181,960 |

These are sums for one of each piece. All 85 meet their geometry caps and pass the
510 silhouette checks. Of those, 69 have two reductions and 14 have one. The hayfork rack
and arrowhead clump retain full geometry throughout under the [optional cut rules](../technical/geometry.md#lod-targets-for-future-models).
The meshes occupy 29,956,104 bytes and their level resources 3,503,710 bytes before import.
Against the earlier 133,304 full and 96,473 far triangles, these counts increase by
117% and 89% respectively. Measure dense maps with repeated plantings and landforms
before drawing conclusions about frame time from those totals.

#### Winter, industry and ruins

Use the [winter and industry brief](#industrial-districts-and-terrain-edges) and
[masonry brief](#forest-idols-fallen-castles-and-landforms) at 15 m, 2560 × 1440.
Retain the 2 px² threshold, fitted dimensions and lower audit limits. Reuse chalk
scree for snow, tilted slate for carvings and masonry, and the existing yard and
mine finishes for industrial sites. Vary ice thickness and exposed ground, slope
the snow around supports and leave sheltered cracks visible. Preserve the mine
approach, working machinery and abandoned silhouettes. Keep fallen gates impassable.

The [winter pieces](../../tools/terrain_edges.py) use the same sky exposure calculation
as the farm and forest kits. Snow settles on the upper faces while deep joints keep
the blue of the ice. Keep birch tips and rush heads thin against snow. Place shattered
slabs in uneven runs with clear gaps at crossings.

The [workshop canopy](../../tools/industrial_parts.py) and the [secondary roof](../../tools/mine-models.py)
use the same faction profile. Shape the second roof after choosing the shingles so
the pattern of missing tiles and the moving equipment stay aligned with the neutral
yard. Keep the anvil, bench tools and stock visible at the front. Under dense cover,
give the [carvings](../../tools/stone_scenery.py) a clearing to show the antler tips,
split crowns and shadowed brows. A continuous sill carries each pointed window over
the missing courses of the hall. Preserve the buried approach to the barred gate.

| Fitted models | Count | Full triangles | Middle band | Far band |
|---|---:|---:|---:|---:|
| Winter, workshops and industrial districts | 52 | 313,862 | 280,433 | 192,755 |
| Forest idols and castle remnants | 9 | 38,692 | 32,551 | 23,766 |
| Total | 61 | 352,554 | 312,984 | 216,521 |

These are sums for one of each. The earlier totals were 300,623 up close and
186,451 at distance. All 61 meet their intake caps and pass 366 comparisons at
the two switch sizes. The brine flowers and the Dungeon, Inferno and Bestiary
workshops retain the near mesh through the middle band. The other 57 have two
reductions. The mesh files use 36,444,360 bytes and the level resources use
4,227,490 bytes before import. Shared textures are excluded.

#### Carts and fishing settlements

Compare neutral renders at the same angle, then check the silhouette and material response
on the intended terrain at 7 m and 15 m. The [art direction](../design/presentation/art-direction.md)
calls for worn, physically convincing materials and restrained colour. A darker exposure
can hide the same problems as a bright one, particularly in caves.

Check the [three vehicles](#modular-vehicles) in Proving Grounds and the
[four shoreline assemblies](#rendering-the-baskets) on the beach and in the swamp.
The wagon canvas sags between hoops. A shattered rim, loose rail and snapped shaft
set the wreck apart from the intact wagons. The raised hut has a drying net and
a splash line on its piles. Keep the open basket weave and the steps clear of the net.
Together the seven revised meshes use 37,923 / 30,185 / 19,228 triangles across
the three levels, up from 29,718 / 21,893 / 16,650 before the weathering pass.
The middle levels exceed the travel targets. Check the cost
of repeated placements before filling a dense map with them.

#### Organic surface brief

Use the roads and woodland limits above at 2560 × 1440, 15 m and 2 px².
Fit morels to 42 × 38 px (1,500 triangles), the root arch and split trunk to
93 × 47 px (3,000 each), the mushroom ring, threadcap beds and flax to 93 × 89 px
(6,000 each), and the glade to 145 × 98 px (10,000). Preserve the occupied cells,
facing and lack of an entrance. Give roots fluted cross sections, wood fractures
and moss. Vary the shape of the caps, fray the flax and follow fibre direction
with the grain. Test one shared bark, leaf, fibre and litter surface on High and Low.

The [surface generator](../../tools/organic_surface.py) builds colour, normal and
occlusion/roughness/metallic maps from the same relief. The upper quadrants hold
fissured bark and leaf veins. The lower quadrants hold parallel fibres and forest
litter. [Woodland parts](../../tools/woodland_parts.py) run the bark along curved
branches and follow the folds of a flax bundle. Keep all triangles inside one
quadrant, including on the 256 px sheet.

Seven existing pieces and thirteen dryland, cursed and northern pieces share this
set. The three 1024 px sources occupy 3,556,723 bytes and the 256 px copies
276,149 bytes before import. Medium samples the 512 px mip. Check the fine
weave and leaf edges on Low before extending it to a new family.

## Desert, cursed and northern landscapes

### Generation brief

Author decorative obstacles for normal 15 m travel at 2560 × 1440. Use the
[2 px² threshold and intake limits](../technical/geometry.md#authoring-limits).
Take the smaller of the audit cap and each full mesh cap below. Keep all geometry within
the rotated footprint at maximum placement scale. Provide no visit tiles. Close gates,
cover wells and keep survey instruments, funerary stone and seasonal camps unflagged.

| Decorative role | Footprint | Estimated fit in pixels | Travel target | Full mesh cap |
|---|---|---:|---:|---:|
| Plants, grave fragments and frost patterns | 1 × 1 | 42 × 38 | 720 | 1,500 |
| Roadside works, buried walls and turf strips | 2 × 1 | 93 × 47 | 1,600 | 3,000 |
| Courtyards, camps and eroded ground | 2 × 2 | 93 × 89 | 3,200 | 6,000 |
| Citadel, hall and larger settlement remains | 3 × 2 | 145 × 98 | 6,400 | 10,000 |

Use the fieldwork grain, stone finishes and shared organic surface. Reuse the irrigation channel,
arches, tree and rock profiles and the fieldwork footprint fitter. The library already
contains date palms, a mesa, leaning graves, a survey village and a frost-shattered tor.
Give the new groups distinct silhouettes through water collection and shifting sand,
subsiding foundations, seasonal shelter and frost sorting.

### Placement and checks

The [54 scenery recipes](../../tools/frontier_scenery.py) appear in the editor,
terrain-aware scatter brush and [three shipped maps](frontier-landscapes/README.md).
Their `.authored-` IDs leave the seeded pool unchanged. Use the
[assembly and verification steps](../technical/geometry.md#reusable-assemblies).

| Family | Models | Full triangles | Middle band | Far band |
|---|---:|---:|---:|---:|
| Desert and wasteland | 20 | 58,157 | 49,109 | 33,333 |
| Cursed lands | 16 | 51,067 | 42,100 | 29,915 |
| Tundra and Stone Circles | 18 | 62,255 | 53,678 | 36,893 |
| Total | 54 | 171,479 | 144,887 | 100,141 |

- In sand, lead from the covered qanat and lifting wheel to irrigated plots.
  Leave open ground between the garden and the abandoned colonnade. Place the
  gravel fan below a dry channel and align the yardangs with the wind.
- On cursed ground, use broken paving and the pear avenue to lead to the
  cemetery. Keep the choked drain and the masonry below the arch visible.
  Set small mourning stones against lighter soil where mist hides them on Low.
- Across tundra and Stone Circles, leave the patterned ground visible between
  the survey station and the incomplete polygon. Group hide hoops and the raised
  food cache with the winter camp. Keep the barred turf fort off the travel lane.

All 54 meet their intake caps and retain both reductions. The meshes occupy
14,869,440 bytes and their level resources 2,144,560 bytes before import. The
seven shared organic pieces belong to the roads, caves and woodland counts.

## Proving Grounds

The [35 × 18 arena](../../src/Core/EternalWars.Core.Domain/Scenarios/ProvingGroundsScenario.cs)
has 14 scenery placements per side, bringing the map to 55 objects. Append the scenery
after both sets of objectives to preserve the 27 original IDs. Both towns have timber
wagons, stacked logs and hay racks along the outer flank. Groves shelter the northern
edge and frame the southern guard. On each pond, creels and yellow irises occupy two
shallow cells that were deep water. The remaining five water cells stay open to view.

The west wagon occupies (0–1, 8) on the surface. Its earlier position at (7–8, 11)
increased the eastern hero's seed 1 route cost to the arena from 884 to 946. Moving both
wagons out of that lane restored the original costs. The [arena tests](../../tests/EternalWars.Core.Tests/Scenarios/ArenaMapsTests.cs)
check the reflected footprints, opening routes, sight, map round-trip and day-two battle.

| Seed 1, normal fog | Start | Town gate cost | Temple cost | Training arena cost |
|---|---|---:|---:|---:|
| West | (4, 8) | 125 | 890 | 1,291 |
| East | (30, 8) | 118 | 638 | 884 |

Compare each hero with the same seat and faction in the original map. For seeds 1, 7
and 23, the initial path costs, turns and sight at every visit tile matched. The
[simulator](../technical/simulator.md#headless-simulator) runs with `game --map <file> --days 3 --seed <seed> --targets <trace>`
produced identical target traces before and after the edit. All three reached the day-two
battle with 57 commands and zero refusals. Red won seeds 1 and 7, Blue won seed 23.
Review both starts at 15 m under fog, the ponds at 10 m and the sealed glade at 28 m.

## Ember March

The [36 × 30 map](../../src/Core/EternalWars.Core.Domain/Scenarios/EmberMarchScenario.cs) holds 114 objects,
67 of them scenery. The ground breaks up from Haven's fields through dirt and rough foothills to the
ridge and turns to slag, rock and lava behind it. Pale wasteland lies around the old bones and along the eastern edge.

- **Mine yards.** Haven's ore yard has a smithy at (9, 9), stacked goods and a cart track. Inferno's has a
  foundry at (23, 8), a grading chute at (19, 10) and broken rails at (19, 13). The approach from the road
  stays open in both.
- **Water and lava.** A clear brook runs west from the ridge, a lava stream towards it from the east. Each
  side's gravel lane crosses its stream on the way to the southern mines. The bridge stands at (7, 21). Lava
  never gets a bridge.
- **New sites.** Haven's side has a water wheel at (8, 22) and a mineral spring at (3, 21). Inferno's has a
  windmill at (29, 24) and a rally flag at (24, 20). Each side also has a robbers' hideout, crates, a wagon,
  a lean-to and a signpost.

| Way to an own site | Haven before | Haven now | Inferno before | Inferno now |
|---|---:|---:|---:|---:|
| Southern crystal mine (Haven), lumber mine (Inferno) | 1,822 | 1,481 | 1,464 | 1,050 |
| Sulfur mine (Haven), northern crystal mine (Inferno) | 1,986 | 1,861 | 1,226 | 1,176 |
| Chest | 1,422 | 1,142 | 1,273 | 1,355 |

## Two Towns

The [32 × 22 map](../../src/Core/EternalWars.Core.Domain/Scenarios/TownsScenario.cs) holds 78 objects, 48 of
them scenery. Hedged fields and an orchard surround the Haven town. A river comes down from the northern hill
and ends in a marsh beside Grimhollow, the dead town, where the road surface breaks up among graves. Slag
heaps and a casting yard lead to the Inferno town.

The long road runs on row 10 and crosses the river on a bridge at (16, 10). A dirt track on each side leads to
the mines. The wolves in the middle guard an artifact at (16, 5), and a warriors' tomb stands at (15, 20).
Each side has a guarded rare mine (crystal at (2, 18), mercury at (27, 18)), a weekly provider, a learning
stone, a chest, a campfire, crates, a wagon, a lean-to and a signpost.

## Frostfang Pass

The [24 × 31 arena](../../src/Core/EternalWars.Core.Domain/Scenarios/FrostfangPassScenario.cs) keeps its 41
sites and holds 56 pieces of scenery. Spruces shelter the northern dwellings in the west, boulders and fallen
birches lie by those in the east. A glacier comes down from the ridge, and ice cutters work at (22, 9). In the
south, graves and a vault lie on the western side, blighted trees and small ruins on the eastern one. Mesas and
a crater stand under the ridge. Three mountains fill two closed hollows inside it.

The rock mirrors top to bottom. The ground and the scenery belong to each side. Red's way to its western
dwellings is open: 998 instead of 1,686 to the nearer one, 1,598 instead of 1,686 to the farther one. All other
ways from a hero's start to its own sites cost what they did before, once the guards are beaten. Some ways between
two sites are longer, which matters little with the nearly unlimited movement of the preparation day.

## Four Banners

The [41 × 24 arena](../../src/Core/EternalWars.Core.Domain/Scenarios/FourBannersScenario.cs) keeps its 40 sites
and holds 59 pieces of scenery. Each start has a landmark of its own at the same scale: a broken keep in the
north-west, a fallen hall in the north-east, ancestor stones and a dyers' yard in the south-west, an owl stone
and a reed farm in the south-east. The pieces stand on mirrored tiles. Buttresses and three closed hollows with
peaks break up the wall in the middle.

## Checking a shipped map

The [layout tests](../../tests/EternalWars.Core.Tests/Scenarios/ShippedMapLayoutTests.cs) compare the arenas with
and without their scenery: every way from a hero's start to a site has to cost the same. On Ember March and Two Towns each side needs
a matching set of sites, about as far from its hero as the other side's. The editor's fairness numbers have to be
equal for every start. They tell little on these two maps, where a hero reaches everything within three days.

After a layout change, also let the computer play both sides over many seeds with the
[simulator](../technical/simulator.md#headless-simulator): `game --map ember --seed 1 --runs 40 --days 80`. The
arenas run from an exported map file. Twelve games are too few to show a lean. The counts below use seeds from 1 up.

| Map | Games | First side | Second side | Undecided |
|---|---:|---:|---:|---:|
| Ember March before | 40 | 22 | 18 | 0 |
| Ember March now | 160 | 86 | 71 | 3 |
| Two Towns before | 40 | 6 | 26 | 8 |
| Two Towns now | 100 | 42 | 57 | 1 |
| Frostfang Pass before | 40 | 40 | 0 | 0 |
| Frostfang Pass now | 80 | 80 | 0 | 0 |
| Four Banners before | 40 | 29 | 11 | 0 |
| Four Banners now | 80 | 57 | 23 | 0 |

The first side is Haven on the first three maps and the west on Four Banners.
