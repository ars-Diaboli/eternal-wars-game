# Reusing adventure map meshes, textures and scenery

**Asset audit and implementation proposal · 21 December 2026 · Godot 4.8 .NET**

**Closed.** The [production results](asset-reuse-production.md) cover the adopted geometry,
textures, assemblies and five original maps. The controls and conditional trials below are
available for future comparisons. They carry no outstanding work under this plan.
Use the [assembly guide](../technical/geometry.md#reusable-assemblies) for new parts and
the [current guard pipeline](../technical/asset-pipeline.md#skinned-adventure-guards)
for creatures. The portrait relief pilot predates the skinned models.

The [first results](#first-results) cover guard package size and two editor stamps. The
[second comparison](asset-reuse-production.md) covers nature tiers, modular sites and fishing
equipment. The inventory and CSV files below describe the original library.

The first two trials used the [controls](#step-1-establish-reusable-controls) for the
[guard experiment](#step-2-prove-one-geometry-source-across-quality-tiers) and the
[fishing shore comparison](#step-5-replace-one-complex-cluster-with-a-measured-composition).
The [release checks](#step-7-decide-what-to-ship) describe how to evaluate another candidate.

| Goal | Best first experiment | Evidence that would justify expansion |
|---|---|---|
| Smaller download and installation | Bind full and light guard paint to the same geometry | A smaller clean game export and no unintended full texture load on Low |
| More varied maps | Assemble an existing hut, creels and driftwood in several layouts | Two recognisably different shores with clear paths and unchanged interactions |
| Easier production of related objects | Share the structure and vary identifying details on Eyes of the Magi | One edit updates all four variants while each remains identifiable in greyscale |
| Less geometry at distance | Compare a simplified creel cluster with separate baskets and the current mesh | Lower submitted work at travel and overview, with intact gaps, shadows and no extra frame cost |

## First results

The Windows Desktop pack contains **189 guard scenes instead of 378**. The table counts only
`.godot/imported/guard_*.glb-*.scn` entries in the pack index. This isolates geometry from changes
to other assets, .NET publishing and thumbnails.

| Measure | Control | Shared geometry |
|---|---:|---:|
| Imported guard scene bytes | 270,698,928 | 135,331,374 |
| Full / light world PNG imports | 189 / 189 | 189 / 189 |
| Light guard GLB imports | 189 | 0 |

The scene payload fell by **129.1 MiB**. This measures package contents only. It establishes no FPS,
startup or peak memory improvement. Check the paint imports independently since a missing texture
also shrinks a pack. Use [the pack index reader](../../tools/material-export.py) to compare both sets.

The Pikeman, Imp and Phoenix passed the pilot. With the whole catalog converted, the [guard previews](../../tools/guards/preview.gd)
matched all 116 baseline PNGs per tier byte for byte at fixed 30 FPS. All three applications verified
the main and shadow fingerprints. The [interactive sample](../../tools/geometry-baseline.ps1) includes the
Imp and Bone Dragon in both switch bands. A fresh Low game bound their 256 px world textures with
neither full paint in the resource cache. Reopening the same editor fixture after changing Model textures
confirmed 256 → 512 → 256 px on both shaders. See [guard paint](../technical/development.md#guard-paint) for reproduction.

| [Fishing landing](../../src/Core/data/stamps/landing.ewstamp.json) | [Abandoned fishery](../../src/Core/data/stamps/fishery.ewstamp.json) |
|---|---|
| ![Working beach and creels](../../src/Godot/EternalWars.Godot.Assets/textures/ui/landscapes/landing.webp) | ![Marsh hut with traps and driftwood](../../src/Godot/EternalWars.Godot.Assets/textures/ui/landscapes/fishery.webp) |
| Western approach and supply crates | Eastern approach and a lean-to |

Both stamps reuse the same hut. Their distinct shorelines, equipment and approaches require no new
model or world texture. [Placement tests](../../tests/EternalWars.Core.Tests/Data/LandscapeStampTests.cs)
cover repeated paste, undo, road access and the banks under the hut and traps. The
[creel geometry trial](asset-reuse-production.md#rendering-the-baskets) supports joined equipment.
Placement on shipped maps still needs a balance review.

## What the library already shares

The [inventory](asset-reuse-2026-12-21/inventory.csv) covers the shared `models/` directory, including authoring inputs. It contains **1,331 full GLBs, 734 light GLBs and 4,195 model PNGs**. No two full files matched across all ordered primitive position and index streams. Shape variations, different triangle order and different transforms can still hide shared parts.

| Family | Full GLBs | Light GLBs with identical binary geometry | Local Game import size of light scenes |
|---|---:|---:|---:|
| Nature | 435 | 416 | 181.72 MiB |
| Creatures | 189 | 189 | 129.08 MiB |
| Clutter sources | 185 | 107 | 14.65 MiB |
| Scenery | 234 | 22 | 9.59 MiB |
| Objects | 287 | 0 | — |
| Ground cover pack | 1 | 0 | — |
| **Total** | **1,331** | **734** | **335.05 MiB** |

Each of the 734 light GLBs matched the binary chunk of its full counterpart. Godot imports the paths as separate scenes. **335.05 MiB is the size of those local scene files**, including metadata. Actual export savings require a clean package comparison. The game normally chooses one tier, so this figure gives no estimate of frame rate or resident video memory. Git LFS may already share identical file content.

Several existing designs are worth extending.

- **Geometry and finishes.** The [material library](material-closeout.md) already binds 20 finishes to 23 surfaces on 19 meshes. [ModelTextureSets](../../src/Core/EternalWars.Core.Domain/Presentation/ModelTextureSets.cs) selects one GLB for converted art. [SceneryModels](../../src/Godot/EternalWars.Godot.Shared/Map/SceneryModels.Finishes.cs) resolves finishes by tier. The [rock and scree variants](../../src/Godot/EternalWars.Godot.Shared/Map/SceneryModels.Rocks.cs) also separate shape and appearance.
- **Object workshops.** Of 287 object GLBs, 170 declare the same quarry stone, normal and packed surface maps. Of those, 106 also declare timber grain. The other 117 are artifact reliefs that receive their icon at runtime. [Site construction](../../tools/site_art.py) already uses the [mine workshop](../../tools/mine-models.py) for beams, roofs, barrels, wagon wheels and crates. Keep extending those helpers where the shape is common.
- **Compositions.** [SceneryDressing](../../src/Core/EternalWars.Core.Domain/Presentation/SceneryDressing.cs) builds stands from local species and adds detail along their edges. [Hamlet yards](../../src/Godot/EternalWars.Godot.Shared/Map/MapObjectsView.Yards.cs) attach carts and grain around a known owner. The editor has [14 built-in landscape stamps](../../src/Core/data/stamps). Use dressing for procedural variation, yards for decoration attached to a site and stamps for placing several map objects together.

## Step 1. Establish reusable controls

- Keep an unmodified build, a fresh Game export and camera bookmarks for a single instance, a cluster, a mixed settlement and a dense map. Record source, imported and exported bytes separately. Use the same seed, light, zoom and graphics settings for each pair.
- For each candidate, record its definition ID, blocked cells, visit tile, origin, facing, grounded height, material slots, animation channels, full and light sources, and colour and shadow levels. Find consumers in the game, editor, previews, battle, generators and dynamic texture overrides.
- Choose the unit of reuse with this table. Record the expected benefit before changing the asset.

| What varies? | Reuse method | Example |
|---|---|---|
| Only paint or surface response | One mesh with compatible finish bindings or instance tint | Regional rock, tree bark, guard texture tier |
| Construction stays the same, silhouette details differ | Share authoring functions and export finished variants | Key bows, gate badges, fountain crowns |
| Small parts always move and disappear together | Assemble once and merge compatible opaque surfaces at export | Wheel, axle and load on a stationary timber wagon |
| Parts move, change state or need their own fog treatment | Keep those parts distinct | Mill wheel, mine vapour, portal field |
| A designer needs to move several objects independently | An editor stamp with ordinary object entries | Hut, shoreline obstacle and driftwood |
| A group is cosmetic and belongs to one site | Deterministic placements attached to that owner | Drying ropes and an empty basket by a hut |

[RegionBatches](../../src/Godot/EternalWars.Godot.Shared/Map/RegionBatches.cs) groups compatible looks within spatial regions. Splitting one single-surface asset into five distinct meshes can turn one batch into five even if each part is smaller. A shared wheel is valuable when many nearby wagons use the same compatible wheel. A wheel seen on only one model can remain part of that model. Count draws for colour and shadows.

## Step 2. Prove one geometry source across quality tiers

**Pilot** — Haven Pikeman, Inferno Imp and Sylvan Phoenix cover a plain body, bat motion and a flying winged figure. Each guard uses one paint surface. All 189 light guard scenes together account for 129.08 MiB of the local cache.

1. Export a geometry-only pilot from the [guard generator](../../tools/guards/generate.py). Retain vertex order, UVs, UV2 motion weights, the paint slot, bounds and shadow mapping. Remove the hard dependency on the full paint from the shared scene.
2. Resolve paint from a catalogued guard ID and the selected texture set. Update prefetch, [guard loading](../../src/Godot/EternalWars.Godot.Shared/Map/SceneryModels.Guards.cs), [texture generation](../../tools/model-textures.py) and [file tests](../../tests/EternalWars.Core.Tests/Data/ModelTextureFilesTests.cs) together. Bind the shader explicitly when removing the imported texture.
3. Exercise light → full → light in the editor and a fresh Low game. Log the actual resource paths. Preserve the 512 and 256 px guard sources and the existing [1024 / 512 / 256 px sampling caps](../../src/Core/EternalWars.Core.Domain/Presentation/SceneryDetail.cs). A mip cap alone still permits a larger texture to load.
4. Verify movement, facing, shadows and both zoom transitions. Test guards in battle and on the adventure map. Compare the clean exported payloads, startup and peak texture residency.
5. Compare the [nature results](asset-reuse-production.md#nature-geometry) and the [building, scenery and clutter results](asset-reuse-production.md#buildings-scenery-and-clutter) by family. Retain the [protected originals and finish criteria](master-material-library-plan.md#acceptance-and-reporting) for future additions.

**Stop** if Low requests the full paint, motion or LOD signatures change unexpectedly, or the export remains the same size without another measured benefit.

## Step 3. Consolidate only compatible texture uses

The [texture comparison](asset-reuse-2026-12-21/texture-pairs.csv) found **16 pairs** with matching PNG bytes, dimensions, decoded RGBA and import parameters inside the model tree. Removing one imported copy of each would account for at most **2.92 MiB** in this cache. Prioritize a correct reusable workflow over bulk removal.

- [x] [Compare Pine Scour and Bristlecone Pine](asset-reuse-production.md#shared-texture-imports) through the mip chain and in wind. Share their full albedo, normal and ORM maps and their light normal and ORM maps. Preserve separate light albedos.
- [x] Redirect the remaining matching foliage imports and share the lava stone colour. Keep emission on the three rift variants and the broken caldera. Verify the consumer audit and the exported images.
- [x] [Share stone, timber and metal finishes](asset-reuse-production.md#shared-object-finishes) across 154 site and mine models. Preserve local grain, surface relief, product colours and special effects.
- [x] [Generate both guard paint tiers from the UI portrait](asset-reuse-production.md#guard-portraits-and-world-paint). Keep independent import settings and paths for all three uses.

The [ground-cover bake](../../tools/ground-cover.py) puts 190 meshes in one GLB. Some original clutter models also supply scenery dressing and scree. Trace those paths before experimenting with export exclusions. The [Game preset](../../src/Apps/EternalWars.Game/export_presets.cfg) includes all resources. Source art can stay available to the build even where a particular export no longer needs it.

## Step 4. Share construction across related objects

The [authoring pass](asset-reuse-production.md#interactable-parts) covers 25 assembled
variants. The optional runtime comparison of separate eye inserts remains open.

The [geometry comparison](asset-reuse-2026-12-21/geometry-overlap.csv) measures triangles at matching local positions. The percentages show how much of each variant the shared triangles represent. They measure where to investigate, since the same face can have different UVs, shading or motion.

| Group | Common triangles | Share of each variant | Proposed boundary |
|---|---:|---:|---|
| Four Eyes of the Magi | 1,430 | 97.5–99.4% | Shared paving and eye housing, distinct lens inlay |
| Two fountains | 3,524 | 87.7–92.2% | Shared basin and steps, distinct crown, water colour and effects |
| Three monoliths | 1,538 | 78.0–79.0% | Shared frame, preserve direction marks and active portal |
| Four border guards | 808 | 70.1–82.1% | Shared post structure, distinct badge |
| Four Magi windows | 3,070 | 60.4–63.5% | Common cradle and instrument table, matching lens |
| Mercury mine and ruin | 3,649 | 42.3–51.8% | Common foundation, distinct damaged shell and equipment |
| Eight town exteriors | 436 | 2.4–4.4% | Keep faction silhouettes. Share selected construction details |

1. **Start with the eye family.** [The waypost generator](../../tools/site_wayposts.py) already builds all four from one function and reuses the inlay on windows. Separate the common base from the coloured insert in the authoring data. Keep the red triangle, blue square, green hexagon and black decagon. A tint-only clone loses the shape cue.
2. **Compare two exports.** In A, generate the four complete meshes from the same base. In B, instance one base and four interchangeable inserts. Benchmark a single eye, a row of one colour and a mixed row in the same region. The four existing imports total only 189,133 bytes. Keep A if extra surfaces or LOD seams outweigh the benefit.
3. **Try the same design on the fountains and monoliths.** Keep the [existing shared construction](../../tools/site_sacred.py) as the control. Preserve the entrance, exit and two-way chevrons at overview. Separate water or glow only where it needs different shading.
4. **Then evaluate mine states.** Reuse the rock shelf, timber supports, tracks and ore props in the workshop. Replace damaged and active parts as complete groups. Preserve UV2 animation, fog and the [existing airborne-surface split](../../src/Godot/EternalWars.Godot.Shared/Map/LastingEffects.cs). Verify that a remembered mine never reveals its current state.
5. **Leave distinctive buildings intact.** The [site exporter](../../tools/site-models.py) bakes occlusion into colours using surrounding geometry. Recompute the shading on each assembled variant or prove the shared part still sits convincingly. Keep faction rooflines, entrances and insignia distinct. Share barrels, steps, stalls and roof construction where useful.

The [mining and faction workshops](asset-reuse-production.md#mining-and-faction-buildings)
reproduce the 18 mine and deposit variants and 34 regional buildings as whole objects.

## Step 5. Replace one complex cluster with a measured composition

**Pilot the fishing shore.** The [original geometry counts](geometry-pairs-2026-12-21/levels.csv)
below are the control for the [equipment comparison](asset-reuse-production.md#rendering-the-baskets).

| Existing asset | Near / middle / far triangles | Preserve | Experiment |
|---|---:|---|---|
| Lobster creels | 18,040 / 14,902 / 11,828 | Two open mouths, round cages and rope coil | Reuse a basket shell with two sizes. Keep major ribs and test baked fine weave |
| Willow creels | 9,236 / 8,886 / 8,384 | Narrow mouths, woven body and reeds | Reuse the rope and post, retain the different trap silhouette |
| Driftwood jam | 9,267 / 6,093 / 5,035 | Crossing trunks and broken ends | Compose a few logs, stones and rushes, then merge fixed pieces |
| Fisher's stilt hut | 12,930 / 7,806 / 4,789 | Roof mass, ladder, landing and stakes | Keep the building whole. Vary nearby equipment |
| Timber wagon | 9,186 / 7,691 / 6,887 | Wheel profile and direction of shafts | Reuse wheel and axle construction. Swap the load at authoring time |

- [x] Measure the original lobster traps singly and in a repeated group on the existing [one-cell footprint](../../src/Core/data/scenery.csv).
- [x] Assemble open shells, rims, ribs and coil into one opaque surface using the original maps.
- [x] Compare two shell instances and a separate coil with the joined version at 7, 15 and 28 m.
- [x] Check both switch bands on the selected assemblies, including the willow traps and log jam.
- If testing cutout weave, measure fragment cost, shimmer and cutout shadows against the open geometry.
- [x] Use [shared wheels and axles with interchangeable loads](asset-reuse-production.md#modular-vehicles) on the timber wagon, covered wagon and wrecked cart.

Before generating replacement geometry, set the fitted size and cap from the [authoring limits](../technical/geometry.md#authoring-limits) at normal travel zoom, 2560 × 1440. Retain the 2 px² threshold and the extra detail allowance for interactables. Use the existing counts above only as comparison values.

## Step 6. Use the parts to improve shipped maps

Start in the editor with a copy of the [cove or riverside stamp](../../src/Core/data/stamps).
Build two shorelines from the same hut without commissioning a new building. The
[scenery rows](../../src/Core/data/scenery.csv) give the legal terrain and blocked cells.

| Placement | Working beach landing | Disused marsh landing |
|---|---|---|
| Anchor | Fisher's stilt hut on six beach cells, ladder facing the approach | Same hut on six swamp cells, partly screened on its rear edge |
| Equipment | Lobster creels on one beach cell beside the landing | Willow traps on one swamp cell near the water |
| Edge | Leave the approach open and keep the two trap mouths visible | Place a two-cell driftwood jam along the bank, clear of the route |
| Variation to test | Tight grouping with a clear working yard | Larger gaps, scattered reeds and a broken bank outline |

Keep all blocked objects within their own footprints. Make decorative equipment visually distinct from collectible loot. Compare both arrangements from the game camera at normal travel zoom before adding more props.

If small accents belong to a site, attach them through the yard system. Choose from stable map coordinates, the definition and terrain known to the viewer. Keep walkable accents cosmetic, leave visit tiles clear and remove the pieces with their owner. A new pickup, reward or blocker belongs in the map data and needs a balance review. A stamp can introduce those changes even when its art comes entirely from the library.

Before their rework, the [five shipped maps](asset-reuse-2026-12-21/shipped-maps.csv) contained 226 placed objects, including 75 explicit scenery objects. The [definition counts](asset-reuse-2026-12-21/map-objects.csv) identify repeated sites. “Composite” counts scenery entries that resolve to more than one model through `SceneryDressing.Of`. Terrain, generated ground cover, heroes and additional view effects are outside these counts.

| Order | Map | Scenery / total | Composite | First use of existing art |
|---|---|---:|---:|---|
| 1 | [Proving Grounds](asset-reuse-production.md#proving-grounds) | 0 / 27 | 0 | Dress the edges of the two training areas with timber, worn earth and gear. Keep the approach to combat open |
| 2 | [Ember March](asset-reuse-production.md#ember-march) | 34 / 67 | 13 | Contrast working mine yards on the two sides of the ridge. Keep the guarded pass visible |
| 3 | [Two Towns](asset-reuse-production.md#two-towns) | 9 / 19 | 6 | Give the three town approaches distinct road edges, gardens and material palettes |
| 4 | [Frostfang Pass](asset-reuse-production.md#frostfang-pass) | 12 / 53 | 4 | Vary the eight dwelling surroundings with sheltered snow, broken rock and deadwood |
| 5 | [Four Banners](asset-reuse-production.md#four-banners) | 20 / 60 | 12 | Give four Haven starts different landmarks while retaining equivalent paths, sight and rewards |

Check each before and after from both sides of the map where applicable. Compare route lengths, first-turn reach, visible rewards, entrances and AI access. Use [landscape previews and editor checks](../design/tools.md#editor-stamps). Preserve map IDs and save compatibility. Keep changes to playable content separate from the art comparisons.

## Step 7. Decide what to ship

| Check | Evidence to keep with each pilot |
|---|---|
| Art and gameplay | Matched game-camera images, close and overview crops, greyscale silhouettes and the [readability checks](../design/presentation.md#adventure-map-readability). Inspect wind, fog memory, contact shadows, labels and click targets |
| Geometry | [Geometry audit and imported levels](../technical/geometry.md#check-generation). Verify matching main and shadow indices. Sweep 150/160 and 45/50 effective pixels in both directions. Check colours inside the outline |
| Performance | Same machine, map, camera, preset and visibility. Compare idle and pan frame times, draws, submitted primitives, shadow work, peak memory, map opening and editor painting. Repeat after warm-up |
| Storage | Separate source bytes, imported cache, clean package and installed bytes. Trace every retired path. Keep both texture tiers reproducible from the maintained inputs |
| Lifecycle | Test Game, MapEditor and Harness2D after sequential imports. Paint, undo, redo, switch levels, revisit under fog and change the viewer. Check removal and re-entry for leaked parts |
| Decision | Record the winner, rejected alternatives, per-family exceptions and before/after evidence. Revert the candidate if it adds complexity with no demonstrated benefit |

Use the [current performance profiles](../technical/performance.md#game-timing). Report full reveal separately from normal sight. The [last dense run](map-detail-2026-12-21.md#dense-rendering) submitted fewer primitives while panning at 80.2 FPS on High. That is a reason to measure the whole frame. Track [editor painting and animated standby](../technical/performance.md#editor-timing) separately during rollout.

Useful checks include `ModelTextureFilesTests`, `LandscapeStampTests`, the [packed pair probe](../../tools/geometry-pairs.gd) for static models and the [live pilot sweep](../../tools/geometry-baseline.ps1) for animation and zoom. Start with `game-ember-march`, `game-fog-reveal`, `game-map-sites`, `game-mills` and `editor-landscape-stamps` where relevant. Add a dedicated mixed-colour or creel fixture when existing scenes do not contain the candidates.

## Measurement notes

- **Scope.** The scan used the shared asset library at `78784ba2` and the local Game import cache. It included full and 256 folders, the ground-cover source library and its bake. The totals describe files on disk. A model or texture can be present without being drawn. No new export, GPU benchmark or replacement art was produced for this paper.
- **Geometry.** Read each GLB JSON and binary chunk. Compare full/light counterparts by removing the `256/` directory and comparing binary contents. For whole-mesh matches compare ordered POSITION and index streams per primitive, treating unindexed primitives as ordered vertices. For the overlap table, expand triangles and round each local coordinate to 0.0001 model units. Intersect the multisets of ordered triangles across every listed member. Divide by the largest and smallest source counts. This preserves duplicate counts and misses reordered, rotated or translated copies. It ignores colour, normals, UVs and material identity. Rows can overlap and must not be added together.
- **Textures.** Compare model PNG dimensions, decoded RGBA, source bytes and the importer's `[params]` section. Sum the files named by the sidecar's remap paths under the Game project. The [prior material audit](material-audit.md) provides the consumer and package checks. The matching guard UI portraits are outside the model PNG count.
- **Maps.** Enumerate [SampleMaps.All](../../src/Core/EternalWars.Core.Domain/Scenarios/SampleMaps.cs), call each factory with the default catalogs and group `state.Objects` by definition ID and scenery type. For each scenery object, pass its position, footprint and orientation to `SceneryDressing.Of`. A fresh Core build reproduced the same totals and per-definition counts as the initial census.
