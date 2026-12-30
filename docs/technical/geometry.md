# Geometry budgets

For new adventure art, put a **number of triangles for the whole fitted model** in the brief, including
all material surfaces, backs and undersides. Keep a high-resolution source outside the runtime pack.
Use the [target review](../papers/geometry-targets-2026-12-19.md) and [implementation plan](geometry-plan.md)
to prioritize nature obstacles and scenery.

## Authoring limits

Every adventure creature has a **10,000 triangle** ceiling across all sizes and presets.
For [mounted heroes](#mounted-heroes) the travel mesh has the same ceiling. Intermediate,
close and battle meshes each have a separate budget.
The retained portrait relief library is separate from the live map roster and follows
the static intake checks. For dedicated battle meshes use the
[combat caps by size](../../tools/haven/roster/README.md#fitted-size-and-limits).
Count the complete actor with equipment in either view. Keep the 2 px² travel review.

For adventure models other than guards and artifacts, include the [quarter-cell planning budget](#cell-budget-trial) alongside the
enforced LOD0 limit in the brief. Use the screen-space limit below for pass/fail during tuning.

Use **2560 × 1440 (1440p) for all adventure models** in future briefs and visual comparisons.
At the adventure camera's default 15 m (75° vertical field of view, High, native 3D resolution),
a world unit across screen centre spans about 63 px. Players can zoom from 7 to 28 m.
The geometry audit and fixed comparison views retain their 16 m reference (about 59 px).
The reference scenes, grove, canopy, density and ordering probes use `--geometry-reference-camera` in debug builds
to reproduce the reference tilt and 6–40 m zoom range without the terrain clearance lift.

For [map readability](../design/presentation.md#adventure-map-readability), aim for **50–100% more
geometry and visible detail** on interactables than on scenery of similar projected size at the
same LOD. Use a tree, shrub, rock or other decoration as the 1× reference. Give a town, mine,
visitable site, artifact, pickup or creature roughly 1.5–2× that triangle budget. Spend the extra
detail on features players recognize from above, such as entrances, chest lids and creature outlines.
Keep the surrounding scenery quieter when the interactive model already reaches its cap.

The ratio is a planning target. **Current automated intake** still measures scenery at 1920 × 1080
and interactables at 2560 × 1440. Plan each mesh within its ordinary cap. The ratio grants no
increase. [Reviewed interactable exceptions](#reviewed-interactable-exceptions) apply to individual assets. The [dated inventory](../papers/geometry-2026-12-19.csv) uses the audit
resolutions, so compare both roles in a matched 1440p view when judging readability.

Record the role, reference resolution, fitted pixel dimensions, travel target and hard cap in the
generation brief. Use the smallest nominal placement of a shared mesh. For an estimate, take the square root
of the product of the projected width and height in pixels. A 40 × 20 px shape therefore uses the
20–32 px band. The [auditor](../../tools/geometry-audit.cs) measures the projected vertex bounds
at −45°, 0° and +45° yaw and averages these three equivalent side lengths before choosing a band.
Use the unrounded length. A long narrow prop has less room for detail than a square with the same width.

| Equivalent side | First travel LOD target | Hard LOD0 maximum |
|---|---:|---:|
| Below 12 px | 48 | 256 |
| 12 to below 20 px | 128 | 640 |
| 20 to below 32 px | 320 | 1,500 |
| 32 to below 48 px | 720 | 3,000 |
| 48 to below 72 px | 1,600 | 6,000 |
| 72 to below 110 px | 3,200 | 10,000 |
| 110 to below 160 px | 6,400 | 14,000 |
| 160 px and up | 10,000 | 20,000 |

These project limits reserve more geometry for close inspection. The travel targets start near
one triangle per 2 px² of a representative filled rectangle in the smaller bands, rounded down for
repeated props. Occupancy, overlapping surfaces and close-up silhouette complexity vary. Spend less
on perforated shapes and repeated filler. Treat a travel LOD with **90% or more of triangles below
2 px²** as a review flag. Thin silhouettes can warrant small triangles. Check the actual image.

- Use the lower of the size limit and **999** per named mesh in `ground_cover.glb`, **10,000**
  for a resource site or **12,000** for a visitable building other than a town. Keep the existing
  mine minimum, material and UV rules. Ground cover inputs have no runtime cap until baked.
- For generated primitives in other scenes use the same size bands at the normal camera of that scene.
  Set segment counts explicitly. For repeated small decoration start with 6–10 sides and 0–4 rings.
  For a large round silhouette start at 12–16 sides and 4–8 rings. A town layout's curved resources
  must specify at most 16 radial segments and 8 rings, or 16 segments and 24 rings for a torus
  (`TownLayoutTests`). Review code-built pieces in the frame probe. Apply budgets to a whole logical
  prop, never to an entire batch or to each material individually.
- For continuous terrain, paths, water, VFX and crowds, check in-view totals, draw calls, overdraw and
  [whole-frame limits](development.md#town-scene-budget). Keep terrain seams, picking, shoreline,
  wind clearance and viewer knowledge intact.

Example briefs for two props that each project to 32 × 28 px at 1440p travel zoom

- “Non-interactive shrub. Aim for 160 travel triangles and keep the full mesh within 1,500.
  Preserve the crown outline, ground contact and wind anchors.”
- “Interactive reward. Aim for 240–320 travel triangles and keep the full mesh within 1,500.
  Preserve the lid silhouette and lock. Bake engraved detail into the finish.”

For either brief, count projected triangle **area strictly below 2 px²** at travel zoom. Include this
check in review and inspect the silhouette from above and from both turn limits.

### Adventure town assemblies

The eight playable 7 × 7 towns use [four assemblies each](asset-pipeline.md#roadside-services-and-town-exteriors)
(ADR-858). Count the walls, ground, all five flags and every placed mesh instance at its
highest available detail. The limit for each assembly is 75% of the corresponding study
in [the bake tool](../../tools/map-towns/bake.gd). For example, Haven Castle has 493,626
triangles available. The bake also checks each model against its own tighter production
count in `LIMITS`, including 48 courtyard triangles and two for a possible road connection.
This exception applies only to the 32 complete assemblies.
Keep the GLB intake limits for the source models, including single-piece town fallbacks.
At travel zoom inspect the projected area below 2 px², the gateway and the skyline.
Count the 45 occupied cells for the separate planning estimate. Runtime effects and shadow
passes belong in the frame measurement.

### Town screen models

Allow **4,000,000 source triangles per town** for the building models in `models/towns/`
(ADR-829). The audit sums the most expensive full mesh for each plot across its levels,
including optional plots, and sets aside 96,000 of that total for [two future buildings](content-authoring.md#town-layouts).
For town screen buildings only, use these full mesh caps in the three largest bands.
Smaller buildings follow the table above.

| Equivalent side in the town camera | Maximum triangles per model |
|---|---:|
| 72 to below 110 px | 24,000 |
| 110 to below 160 px | 36,000 |
| 160 px and up | 48,000 |

Use the `town-screen` rows of `dotnet run --file tools/geometry-audit.cs`. They project
each plot at its layout transform through the town camera at 2560 × 1440, at centre
and both 25° turn limits. Review the share below 2 px² and check the close view too.
Single-piece adventure town exteriors have their own `town` rows. The cell trial applies only to the map.

Ground, streets, scenery and people also cost time in play. Measure the complete scene
with [the frame probe](development.md#town-scene-budget), including depth and shadows.
Each town frame has a separate limit of 4,000,000 submitted triangles and 2,000 draw calls. Choose
visible detail and LODs accordingly, even when the source meshes have room to grow.

### Cell budget trial

The [block settings](../../tools/geometry-budgets.json) guide planning only. Use the
screen-space rules above for pass/fail. Keep the existing models, distance levels, triangle-area
flags and reviewed exceptions while tuning. Guards and artifacts remain outside the trial.

One block measures **1 × 1 × 0.25 map units**. Round fitted height up to the nearest quarter
cell, counting at least one layer. Each occupied cell contributes one block per layer.
Apply the following rates **independently in each occupied cell**. The first eight layers
cover up to two map units of height. The 50% interactable bonus applies to both rates.

| Model | Layers 1–8 | Layer 9 and above |
|---|---:|---:|
| Scenery and baked ground cover | 1,000 per block | 500 per block |
| Pickups, sites, mines and towns | 1,500 per block | 750 per block |

For `L` layers, the base allowance per occupied cell is
`1,000 × min(L, 8) + 500 × max(L − 8, 0)`. Multiply by the occupied cell count and apply the
role multiplier once. A 2.5-unit tree has ten layers, so its cell receives 8,000 triangles for
the first eight and 1,000 for the last two.

| Example | Occupied cells | Height | Layers | Blocks | LOD0 planning budget |
|---|---:|---:|---:|---:|---:|
| Grass patch | 1 | 0.20 | 1 | 1 | 1,000 |
| Pickup | 1 | 0.50 | 2 | 2 | 3,000 |
| Tree | 1 | 2.50 | 10 | 10 | 9,000 |
| Two-cell obstacle | 2 | 2.50 | 10 | 20 | 18,000 |
| Two-cell visitable site | 2 | 2.50 | 10 | 20 | 27,000 |
| Rock formation | 6 | 1.50 | 6 | 36 | 36,000 |
| Visitable site | 6 | 1.50 | 6 | 36 | 54,000 |

- Count blocked and visit cells, skipping free corners and gaps. Count one cell for a wall
  segment or a plant with no dedicated footprint. Mines share a yard between seven-cell
  and six-cell placements.
- Use the local Y extent after nominal scale, excluding lift, animation and placement jitter.
  An exact layer boundary stays in that layer. For example, 0.25 uses one and 0.26 uses two.
- Evaluate each use of a shared mesh and take the lowest allowance. Review projected detail
  and frame cost before increasing geometry, especially for large footprints.

Run [the review](#check-generation) with the default profile, or supply a copy of the JSON as
the last argument to try different settings. Percentages are totals, so 150 means +50%.
Block profiles use `BlockHeight` and `TrianglesPerBlock`. Set `FullRateLayers` and
`TrianglesPerUpperBlock` together for a second rate, or omit both to compare a uniform rate.
The earlier `TrianglesPerCell`, `TallHeight` and `TallPercent` profiles still work for flat-cell comparisons.

```powershell
Copy-Item tools/geometry-budgets.json .shots/geometry/trial.json
# Edit the copy, then compare the results with travel.csv.
dotnet run --file tools/geometry-audit.cs -- --review .shots/geometry/trial.csv .shots/geometry/trial.json
```

### Reading the CSV

In the [travel review](#check-generation), each row identifies a model and its fitted placement.
Skip blank trial fields for guards, artifacts and bake inputs.
Compare `cap` and `over` against `cell_cap` and `cell_over`. Both report raw overages before
exceptions. The trial's `cell_group`, `cell_placement`, `cells`, `fitted_height`, `layers` and
`blocks` explain which placement supplied its budget. The `tall` flag applies only to
flat-cell profiles.

For a current inventory, [generate the review CSV](#check-generation) and keep rows with a
nonblank `cell_cap`. Compare each whole model's LOD0 count with its quarter-cell allowance
before exceptions. Select `triangles > cell_cap` or `2 × triangles < cell_cap` before rounding.
Exactly 50% and 100% stay in the middle group. Inspect the results at the game camera.
A wide or tall model can have a large allowance even when its silhouette reads well.

The [original trial](../papers/geometry-cell-trial.md#models-by-budget-use) preserves the
26 December lists [over budget](../papers/geometry-over-budget.md) and
[below half](../papers/geometry-below-half.md) for comparison.

## LOD targets for future models

These are targets for generation briefs and visual review. The [map pilot](#map-pilot-levels)
approximates the bands. Intake still uses the [shared reference resolution and hard LOD0 caps](#authoring-limits)
above. Use the projected equivalent side at the current view to estimate detail. A small shrub and
a large landmark can need different levels at the same camera distance.

| Detail level | Equivalent side | Share of LOD0 triangles | Example with 10,000 at LOD0 |
|---|---:|---:|---:|
| LOD0 | Above 150 px | 100% | 10,000 |
| LOD1 | 45–160 px | 60% | 6,000 |
| LOD2 | Below 50 px | 36% | 3,600 |
| Cull decorative objects only | Below 3 px | 0% | 0 |

Use both overlaps as hysteresis to prevent repeated switches. On first appearance in either
overlap, choose the more detailed level. After that, keep the current level within the overlap.

- Zooming out, switch from LOD0 to LOD1 at 150 px and from LOD1 to LOD2 below 45 px.
- Zooming in, switch from LOD2 to LOD1 at 50 px and from LOD1 to LOD0 above 160 px.

These are selection bands. Static models can share geometry between bands (ADR-752).
For the static catalog retry pass, count triangles across the model, including protected surfaces.
Keep a screened step if it saves at least 5% or 64 triangles against the last retained level.
If the middle step is skipped, compare the far cut with full geometry and keep its original
switch distance. Preserve an intermediate cut when the direct switch would lose silhouette
coverage. Keep the same indices for colour and depth after vertex remapping. Motion and canopy
profiles retain their own checks.

Cull only purely decorative objects below 3 px. Keep blockers, interactables and navigation cues
visible at every zoom. Use the travel targets in the authoring table to guide the starting mesh
budget while respecting the hard LOD0 caps.

### Model quality targets

| Metric | Target |
|---|---|
| Reference resolution | 2560 × 1440 for both roles |
| Interactable geometry and detail | About 1.5–2× comparable scenery at the same projected size and LOD |
| Silhouette deviation | ≤1 pixel at travel zoom |
| Close-up deviation | ≤2 pixels |
| Triangle coverage | Aim for ≥2 px² per triangle |
| LOD transitions | No noticeable popping |
| Materials per prop | Ideally 1–2 |
| LOD reduction per step | 40% fewer triangles than the preceding level, for a 64% reduction from LOD0 to LOD2 (ADR-836) |

Compare silhouettes against the original at the same camera pose and reference resolution.
Preserve branch tips, canopy density and gaps, entrances, UVs and shading. Check slow zooms in
both directions for rapid switching.

For **nature obstacles and scenery**, keep **50–70% fewer submitted triangles** as the combined
stretch goal at 2560 × 1440 and 16 m. Use **30%** as the first pilot checkpoint. Compare the
same visible-pass draws across matched scenes. Check the game at its default 1920 × 1080 size
as well. The [validation](../papers/geometry-targets-2026-12-19.md) explains the estimate and
the [plan](geometry-plan.md) defines the visual, timing and rollout checks.

### Optimization priorities

| Technique | Purpose | Priority |
|---|---|---|
| Screen-space adaptive LOD | Select detail from projected size as the camera moves. | Critical |
| Spatial instancing | Batch nearby copies so distant groups can be culled independently. | Critical |
| Normal-map baking | Capture fine surface relief in textures while preserving silhouettes. | High |
| Shadow LOD | Use simpler shadow casters that preserve the visible shadow outline. | High |
| Density scaling | Gradually thin distant grass, flowers and small debris. | High |
| LOD hysteresis | Use the overlapping thresholds above to prevent rapid switching. | High |
| Overdraw optimization | Reduce overlapping transparent foliage surfaces while preserving canopy density. | High |
| Mesh optimization | Improve vertex sharing, cache locality and index ordering. | Medium |

## Check generation

Run from the root with .NET 10 and Git LFS geometry present. Use the existing generators and refresh
the [ground cover bake](development.md#walkable-ground-cover) and [texture sets](development.md#model-texture-sets)
before checking. The audit reads the project assets and catalogs. It never writes a model.

```powershell
dotnet run --file tools/geometry-audit.cs -- --self-test
dotnet run --file tools/geometry-audit.cs
New-Item -ItemType Directory -Force .shots/geometry | Out-Null
dotnet run --file tools/geometry-audit.cs -- --report .shots/geometry/source.csv
dotnet run --file tools/geometry-audit.cs -- --review .shots/geometry/travel.csv
```

The second command enforces intake. The third and fourth prepare a diagnostic report even for a
failed budget. [Geometry CI](../../.github/workflows/geometry.yml) fetches only the GLBs on relevant
pull requests and geometry pushes to main. It checks the full catalog, including light-copy equality. A new model must meet the
cap unless it has an approved exception. An existing overage can stay at or below its [dated count](../papers/geometry-2026-12-19.csv)
in the same or a larger band. A tighter band requires compliance. This allowance is keyed to the
relative path and the plant name within the pack. Keep the dated survey immutable.
Never change scale or add invisible geometry to enter a larger band.

Use `--review` to compare both roles at the same 15 m travel camera on level ground.
It also runs the regular intake check. Keep `--report` for the imported-level probe.
The [intake comparison](../papers/geometry-intake-2026-12-22.md) shows why close-up
detail and a travel view both matter when reviewing an overage.

The reader supports the shipped GLB 2.0 profile with flat static nodes, float VEC3 positions and
indexed or sequential triangles. Flatten transforms before intake. Add a placement and a probe for
a new family or file layout. Keep the camera and fitting code in sync with `MapCamera`, `StrategyCamera`,
`SceneryModels`, `GroundClutterView`, `MapObjectsView` and `guard_idle.gdshader`. The catalog supplies
footprints, building fits, role, scale overrides, shared bindings and creature sizes.

## Reviewed interactable exceptions

Use a [model-specific exception](../../tools/geometry-exceptions.json) only for visible
features that help players identify a pickup, artifact, guard, site, mine or town (ADR-763).
Scenery and ground cover remain subject to their ordinary limits. Keep the 2 px² review,
all family-specific checks and the original size-band calculation.

1. Record fitted dimensions, role, normal cap, travel target and proposed total before
   modeling. Compare with a version inside the cap at the same scale, camera and lighting.
   Inspect readability beside competing objects, close detail, silhouettes and LOD switches.
2. Measure the effect on frame time, draw calls, memory and repeated placements. Record
   the evidence in a paper under `docs/papers`, including why the extra geometry is worth
   keeping. See the [pickup and garden comparisons](../papers/interactables-2026-12-26.md).
3. Add one entry with the exact model key and group from the audit, normal `Cap`, approved
   whole-model `Maximum`, lowercase SHA-256 of the shipped GLB, reason and evidence filename.
   Use `(Get-FileHash <model.glb> -Algorithm SHA256).Hash.ToLowerInvariant()` in PowerShell.
   Run the audit and `--review`. A changed GLB, different budget band, missing evidence,
   duplicate entry or absent model fails intake. Remove the entry when the model fits the
   ordinary cap. Reassess a replacement before updating its entry.

## Ground terrain

Each tile has 3 × 3 squares. Start each square with four triangles meeting at its
centre. On gentle dry ground the visible mesh can use two triangles instead (ADR-849).
Keep all boundary vertices. Prefer the diagonal with the smaller worst fraction of
the two error limits at the centre, 10 mm of height and 0.075 in normal vector
distance. Both limits must hold. All five vertex normals and the old and new face
normals must have an upward component of at least 0.955.

Keep the fan on roads, rivers, rock, water and shallow water, or where any sample
has a coastal profile or lies within 0.125 m of the water surface or below it.
Build cliff ledges and steep shadow casters from the original mesh. The apron, height
samples, picking and placement stay on the original surface. Recheck tile eligibility
on paint and undo even if heights are unchanged.

## Impassable rock

The [terrain surface](../design/presentation/art-direction.md) supplies the heights for both
the renderer and picking. On steep impassable rock, build each projecting ledge with five
radial segments, each with a cap triangle and two pairs of side triangles (ADR-847).
Other ledges and offshore stacks retain six segments. The terrain and its steep shadow
caster share the generated profile.

## Outer cliffs

[MapCliffs](../../src/Godot/EternalWars.Godot.Shared/Map/MapCliffs.cs) builds a continuous
wall, cap and rock outcrops (ADR-843). Assign each triangle to a 16 × 16 tile section
by its centre. Retain the shared strip normals, vertex order within each triangle and
the terrain cap's second UV channel. Each section uses a half-metre culling margin
and casts no shadow. The renderer can skip distant sections even when the centre
of the map is visible.

Rebuild the sections when the apron changes. The ornamental frame hides the whole
rim together. Check the corners and the transitions in `game-map-cliffs`, `game-map-edge`
and `game-map-frame`. Compare dense interior views separately from the visible edge.

## Mounted heroes

The [36 mounted figures](../design/presentation/art-direction.md#mounted-heroes) share a
[model brief](../../tools/haven/heroes/README.md) (ADR-852, ADR-855). Count the rider, mount, tack
and standard together. Fit each figure to one map cell, 1.86 m high to the finial.

| View | Mesh | Maximum triangles |
|---|---|---:|
| Normal and distant map | LOD2 (travel) | 10,000 |
| Intermediate map | LOD1 | 35,000 |
| Close map | LOD0 | 100,000 |
| 3D battle | Combat | 250,000 |

The [map rider](../../src/Godot/EternalWars.Godot.Shared/Map/RiderFigure.cs) uses a 1.5 m
body span so a tall staff cannot trigger a close mesh. Measure projected size at the nearest
point of the bounds. Scale it by 0.75 on Low and 1 on Medium and High to keep the 15 m
travel view at 1440p on LOD2.

| Previous mesh | Choose LOD2 | Choose LOD0 |
|---|---:|---:|
| Initial view | Below 110 px | Above 150 px |
| LOD2 | Below 115 px | Above 160 px |
| LOD1 | Below 110 px | Above 160 px |
| LOD0 | Below 110 px | Above 150 px |

Use LOD1 between those thresholds. Load the two closer meshes on demand and fall back
to the next coarser mesh if one is missing. Switch surfaces on the active skeleton so the
[stride](../design/presentation/controls-and-navigation.md#speed-settings) continues across both boundaries.
A missing travel mesh uses the generic warrior or mage with its [own levels](#map-pilot-levels).

The [shared loader](../../src/Godot/EternalWars.Godot.Shared/Art/MountedHero.cs) uses the hero's
progression town, then the portrait's town, the owner's starting town and finally Haven.
Use the roster figure, defaulting to male when unspecified. All riders share grain and normal
maps. Keep the flag cloth separate from the emblem so each instance can show its owner's colour.

## Map pilot levels

The [obstacle and scenery catalog](../papers/geometry-catalog-2026-12-20.md) includes the
[eight pilot meshes](../papers/geometry-outlines-2026-12-20.md). The same selector covers
[trees, dead trees, shrubs and pickups](../papers/geometry-woodland-2026-12-20.md) and
[guards, artifacts, sites, mines, town exteriors and ground cover](../papers/geometry-interactive-2026-12-20.md).
The [loader](../../src/Godot/EternalWars.Godot.Shared/Map/SceneryLod.cs)
uses reviewed index buffers from [models/lods](../../src/Godot/EternalWars.Godot.Assets/models/lods).
Keep these binary Godot resources in Git LFS. They carry up to two reduced triangle lists per eligible
surface and the corresponding shadow indices. Both reuse the imported vertex streams. A changed
vertex or index fingerprint triggers a warning and leaves that import on its original levels.

The 189 [skinned adventure guards](asset-pipeline.md#skinned-adventure-guards) and two fallback
riders use [actor index buffers](../../src/Godot/EternalWars.Godot.Assets/models/actor_lods) on both
presets (ADR-842). They follow the [same bands and overlap rules](#lod-targets-for-future-models)
as scenery. Guards share a fitted region including the idle motion envelope. Each rider updates
its own selection when it moves or turns, using the last camera sample. The renderer applies
the rider's node scale, while a batch includes the largest instance scale in its fitted bias.

The map applies the cuts on private meshes. Guard fingerprints include the skin stream.
Rider fingerprints cover geometry and index order so every player colour can share the cuts.
Missing or stale cuts leave the original mesh in use. Battle meshes keep their own levels.
The static guard audit covers the portrait relief library. Check the skinned files with
the [roster preview](../../tools/haven/README.md#rebuild-and-review) and both adventure guard fixtures.

The [actor tool](../../tools/actor-lod.gd) checks every imported guard and the pinned rider
signatures. A stale guard warning can mean the app still has an older skinned scene from
`shared/scenes/battle/<faction>/<creature>.glb`. Refresh that app's imports before rebuilding
any packs. The similarly named `models/creatures/guard_*.glb` files are static meshes.
Run these from the repository root in PowerShell, substituting the affected app if needed.
To check regenerated riders too, append `res://shared/models/actor_lods` and the directory
containing `hero_mage.res` and `hero_warrior.res` to the verify command.

```powershell
& $env:GODOT --headless --audio-driver Dummy --path src/Apps/EternalWars.Game --import
& $env:GODOT --headless --audio-driver Dummy --path src/Apps/EternalWars.Game --script "$PWD/tools/test_actor_lod.gd"
& $env:GODOT --headless --audio-driver Dummy --path src/Apps/EternalWars.Game --script "$PWD/tools/actor-lod.gd" -- verify
```

The reviewed resources are the source. Use `-- export <levels>` to unpack the triangle lists
for editing and `-- pack <levels> <output>` to rebuild them in a fresh directory. Pass absolute
paths. Check the result with `-- verify <output>` and review it in play before replacing the originals.

The game and map editor load each copy before applying wind, snow or reversed winding. Each
[scenery batch](../../src/Godot/EternalWars.Godot.Shared/Map/SceneryBatch.cs) remembers its current
level across camera moves, viewport resizes, graphics changes and overlapping refits at the same scale.
A disjoint refit, scale change, re-entry or visibility change restarts the
[overlap rule](#lod-targets-for-future-models). Leaving the camera frustum
clears the history while keeping a bias for shadow casters. There is no new size cull.

The estimate uses the model's calibrated side times the largest live scale, half the internal
render width and the horizontal projection coefficient. In perspective divide by the distance
from the eye to the nearest point of the fitted bounds. In the top-down editor use the orthographic
projection directly. A large group can hold more detail than one copy near the edge would need.

Visible partitions of a close grove each use their own fitted bounds. Living trees and shrubs with a
[reviewed canopy](#regenerate-the-catalog-buffers) can simplify both wood and leaf cards.
Other grove foliage keeps its original cutout triangles. Tree shadow meshes retain their
independent imported wood cuts, including on mirrored instances. The selector includes the
pickup motion margin in the distance calculation, matching Forward+. Glass and glowing inlays
keep their original materials. Procedural glints, facets and fire need no mip selection.
Mineral paint and relief use the same native filtering as textured timber and stone.

Portrait relief meshes use the projected area after the camera-facing tilt. For skinned guards
and riders use the same projected area calculation as a static model at rest. Check idle
poses, weapon tips and pennants at both transitions. For animated buildings, retain the vertices that encode
machinery motion, portals and glow. Keep mine smoke and heat in separate fog-masked draws with
broad bounds. The solid model retains matching depth cuts. Fit each ground-cover chunk before
thinning so changing the visible prefix cannot change its mesh level. The baked cover pack uses
vertex colours. Procedural grass, particles and fallback shapes retain their own render paths.

The [selector](../../src/Core/EternalWars.Core.Domain/Presentation/SceneryDetail.cs) runs once per
shown batch after coalescing changes to the view. Each viewport indexes these batches by
stable slot (ADR-862). Hiding a batch clears its bit and resets its detail history. Showing
it restores the bit and queues selection even when the camera is stationary. Keep off-screen
casters in this walk whenever their nodes are shown.

A local bias steers the two Godot cuts, whose edge
lengths differ by a factor of 3.5. Both bias settings draw the same medium level around 100 px.
This keeps the selected index buffer through each overlap without an extra draw, a transform
upload or a global threshold change. See the [rendered checks](../papers/geometry-hysteresis-2026-12-19.md).

Static scenery retains the imported linear mipmap filter. The alpha threshold and filter
together determine coverage on conifer cards. Wind-animated materials retain anisotropic filtering.
The renderer chooses mips from the projected texture footprint at every geometry level (ADR-750).
Albedo, normal, roughness and emission maps retain native filtering. Preserve the emission mask on
lava rocks and rifts. Scenery detail distance scales projected geometry size before selection.
High retains detail farther away (1.35×), Medium uses 1× and Low switches sooner (0.75×).
The graphics preset determines which model textures load with the next game.

### Spatial groups

Map objects normally use the [spatial pilot's](../papers/geometry-regions-2026-12-19.md) 32 × 32 tile
regions. Curtain willow, bald cypress, willow stool and red mangrove (ADR-846) and all
scenery ruins and craters (ADR-850) use 8 × 8 tile regions in the game and editor at every
zoom. This limits how many distant copies share the nearest copy's detail level.
Each fitted mesh and material uses its own batch. Bounds include wind sway and ignore removed
copies. A dirty batch with holes uploads a packed prefix of live transforms and colours. The logical
slots stay stable for undo and later changes. Empty batches remain available for reuse with rendering
disabled.

Draw roads and rivers in 16 × 16 tile sections at every game zoom (ADR-854).
Each 32 × 32 terrain chunk updates its four sections together, clipped at map edges.
The editor keeps its 8 × 8 terrain and strip grid. Grouping changes neither the
curves nor the spacing of samples along a bank or a crossing.

Ground cover keeps 16 × 16 tile chunks for placement, model selection and edits. Below
12 m in play, draw grass and other ground cover in 8 × 8 tile groups within each chunk
(ADR-853). A model confined to one quadrant can share its original draw. Both sizes use
the same roots, colours, density ranks and parent height for grass flattening. Keep
meadow flight anchors on their original sight grid. Travel, overview, cinematic and
editor views use the original chunks.

During play, test scenery copies against the camera and sweep their bounds along
the sun rays down to the lowest possible receiver on the current level. Include wind, soft
edges and off-screen casters. Skip the test for unbounded motion. Refresh on camera, viewport,
level, light or membership changes. Use only the viewer's known copies and keep their logical
slots. The authored LOD pilot retains its full fitted bounds.

Below 12 m in play, group living and dead trees by the 8 × 8 tile square containing the original
placement of each tree (ADR-848, ADR-857). Use a separate fitted box and LOD bias for each occupied square. A group
entirely in one square keeps its existing draw. At 12 m and above, return to the 32 × 32 regions.
Both sizes share logical slots. Living trees also share wind roots. Dead trees retain their
native shadows. The editor keeps its original groups.

On High and Medium, a close group with at least six retained living trees can draw up to four groups
around their midpoint. Each has its own bounds so a nearby tree need not carry the rest
through every shadow cascade. The shadow maps, mesh assets and sun settings stay the same
(ADR-703). For a matched debug control use
`--geometry-full-batches` to submit the unsplit groups without camera filtering.

In play, group fitted sites and artifacts in 16 × 16 tile regions at every zoom
(ADR-856). Deposits and town gates are sites. Mines and town exteriors keep 32 × 32
regions. Resource piles and treasure chests use 8 × 8 regions (ADR-851). Retain the
live bounds, motion margins and projected-size thresholds of ADR-720. Detached effects
keep their own bounds.

The editor sees through fog. It groups guards, static sites and pickups separately in
8 × 8 tile regions with conservative motion bounds. Machinery, flames and flags keep
their own bounds. Editor start-zone plates use 32 × 32 tile groups. In the default
Forward+ editor view, opaque dock interiors write depth to avoid shading the hidden map.
The editor also skips fitted scenery copies outside the screen or fully inside one opaque
interior, allowing for wind. Camera and layout changes refresh the submitted copies.
The full group still sets the mesh detail. The camera, screen positions and
picking remain unchanged. Atmosphere previews and whole-map picture exports disable both
optimizations (ADR-682, ADR-693).

The [comparison runner](geometry-plan.md#step-3--spatial-instancing--critical) overrides the default region
size only for the listed meshes in a debug build. It checks editor paint, undo, redo, erase, layer visibility
and mirrored orientation as well as a walk through fog. The fixed camera uses the baseline height even
when terrain clearance lifts the normal game camera. Compare captures at the same camera pose.

### Low forest rendering

On the Low game preset, test each two-surface tree against the camera as well as
the sun (ADR-729). Use the original wind-expanded box with 10 cm of extra camera
margin. Draw opaque trunks and cutout crowns front to back within each MultiMesh,
with logical order breaking ties. Keep the original bounds for LOD. Off-screen
trees that can shade the view stay in the shadow list, including full-detail
casters at close zoom. An empty camera list can still have a live shadow draw.

On the four-cascade presets, use the same camera test and ordering at travel and overview
zoom (ADR-733). Keep the close split, cinematic path and FSR2 exclusions. For a single
bounded scenery copy, hide its node only if neither the object nor its shadow can reach
the view. Preserve the instance buffer and logical slot.

For ordinary wind-driven trees on Low, assign one GPU texel to each retained tree.
The colour and shadow instances use the same address even when sorted differently.
Upload root positions and scaled inverse basis vectors when membership changes.
Each frame, evaluate the gust and the rider's displacement in a small HDR viewport.
Apply the original per-vertex height curve and material sway in both passes. Fall
back to vertex evaluation outside the 16,384-slot capacity, for unusual stem rates
and for floating plants. FSR2 keeps the original tree order and wind calculations
so motion vectors can use both frame times.

The Low fog pass caches star and cloud cell parameters in a shared 768 × 1280
RGBA16F texture. Recompute near the star density cutoff and outside the cached
domain. Clip cloud work where both density and shade must be zero, retaining all
21 integration steps, the live wind and the rock depth limit. The cache holds
no map visibility. Masking and reveals use the current viewer on every frame.

The editor, other presets and cinematic views keep their ordinary paths.
Use `--legacy-tree-submission`, `--legacy-tree-wind` and `--legacy-edge-fog`
in debug builds for [matched forest checks](../papers/low-forest-2026-12-20.md).

### Opaque scenery surfaces

Static scenery with transparency disabled skips the alpha discard (ADR-861).
Two-sided surfaces also skip the face test. For one-sided surfaces keep the
fragment test against `FRONT_FACING` in both the camera and sun passes, including
mirrored batches. Compare the gaps between branches at low sun when changing it.

Cutouts and front-culled surfaces keep the general scenery shader. All three
variants share the same texture, regional finish, object accent and snow code.
Keep moving foliage, rider openings and mill blades on their own paths.

### Adventure shadow coverage

High and Medium use four blended sun cascades in play (ADR-860). Set their
range to twice the focus distance, clamped to 24–48 m. Keep the third split at
50% through 20 m, then ease it to 33% at 28 m with a cubic smoothstep. The first
two splits stay at 10% and 20%. At the widest zoom, fading starts at 39.36 m of
camera depth, beyond the lowest visible ground at the standard tilt and field of view.

On cinematic and reference cameras, keep the 50% split and allow twice the
focus distance up to the preset limit, with the same 24 m minimum. Low keeps
two cascades and a 60 m range. Battle coverage follows the far rank. Restore
the current camera's settings when returning to the map. These settings leave
the [scenery visibility tests](#spatial-groups) unchanged.

### Object shadow detail

In the game, fitted nature obstacles, buildings, sites and selected dead trees can
cast with the next coarser authored level (ADR-859). The [band rules](../../src/Core/EternalWars.Core.Domain/Presentation/SceneryShadowBands.cs)
screen the two transitions separately. The visible batch keeps its normal level.
When the two levels differ, switch casting to a shadow-only child that shares the
live MultiMesh, instance colours, fitted bounds and materials. Keep one caster
per batch. The editor, cinematic views, cached shadow tests and unreviewed
branches retain ordinary casting. Living trees use their own controls below.

Use two thirds of the normal quality-adjusted pixel size for the shadow history.
On zooming out, the middle cut starts at 225 px and the far cut below 67.5 px.
On return, move back to middle at 75 px and to full above 240 px.
For a matched comparison, pass `--geometry-full-object-shadows` to a debug game.
Record the raw shadow counter and shadow draw calls separately from the camera
triangle estimate. Check contact, moving foliage and low sun in play.

When adding or changing these meshes, run [geometry-pairs.gd](../../tools/geometry-pairs.gd)
with `-- <resource directory> <levels.csv> <output directory> --sun`. Supply
`family,model` columns as in the camera check. Review `sun.csv` for both bands.
The five model-local sun directions use a fitted side of 240 px for full to
middle and 75 px for middle to far. Count pixels missing or added beyond two
pixels and one pixel respectively. Allow an earlier transition only when every
view stays within 1% of the finer silhouette's area. Keep the camera level for
any transition that fails. Confirm placements, cutouts and mirrored instances
with their final materials as well.

### Tree shadows

During play, two-surface nature trees can use a separate mesh for the sun (ADR-706, ADR-711).
The shadow pass shares the source vertex streams, wind and leaf alpha texture.
The visible mesh keeps its usual detail and seasonal finish.
Each retained tree casts once per applicable cascade. Each level shares the generated meshes across regions.
When a near or far draw switches shadow meshes, clear its instance count before the switch
and refill from the current caster slots in the same update. Preserve the fitted bounds,
wind slots and shadow ordering independently of the visible camera list.

Zooming out selects the first imported wood reduction at 13 m and the second at 24 m.
Zooming back in selects the first below 23 m and restores ordinary casting below 12 m.
Use the first reduction if no second one exists. Cinematic views, the editor, unfamiliar
materials and trees without suitable indices keep ordinary casting.

At travel and overview zoom, a four-triangle leaf card can cast as two triangles connecting
its four outer corners. Keep their UVs and the original winding. Compare both ends of
the bend and its crossing with the new diagonal, including the maximum difference in wind
displacement. Keep unrecognized cards and materials with varying vertex alpha intact.
Each shadow draw uses the tightest allowance among its trees. The estimate uses the
output resolution, perspective, nearest wind-expanded depth, model scale and sun angle
on level ground. Select a shared reduction below 0.45 px and restore finer detail at
0.5 px. Close and cinematic views use the ordinary tree mesh throughout.

Measure card errors from the leaf vertices already read for the first wind fit.
Keep one source surface snapshot per fitted model on that map level. Build shadow
variants on demand from private copies so changing one index buffer or wood LOD
cannot affect later variants. Release the snapshot and card data with the level.
The wide-bounds comparison skips fitting and measures leaves on first use.

Use `--geometry-full-leaf-shadows` to [compare leaf detail](../papers/geometry-shadow-culling-2026-12-20.md#screen-space-leaf-shadows)
with the same wood and batches. For ordinary tree casting use `--geometry-full-tree-shadows`
with the same map, camera and sun. This keeps per-copy culling and the close tree groups active.
Check trunk contact, canopy shadows and transitions in both zoom directions.
Include the shadow-only instances when counting shadow triangles and exclude them when
counting visible copies.

Fit shadow-only bounds to the occupied cells of a 4 × 4 × 4 grid over each tree model
(ADR-715). Include all wood and leaf vertices. Expand each transformed cell along world X
and Z for its greatest height-dependent sway, including a peak gust and rider impulse
together. Cache the cells per model and refit only when uploading changed instances.
Keep the original bounds for visibility, native detail selection in the visible pass,
close groups and cinematic views.

On High and Medium, split a tree shadow batch only when sunlight travels away from the
camera in depth and the batch crosses the last cascade boundary (ADR-709, ADR-715).
In slot order, grow a distant group whose combined wind-expanded box clears that boundary
by 10 cm. Existing members can stay until the clearance drops to 2 cm. Keep every other
eligible tree in the first group. A split never removes a tree or changes the visible draw.

Estimate the triangles saved in one cascade from the unsplit shadow mesh's wood and
leaf index counts times the distant copy count. Native detail selection may reduce the
actual savings. Require 8,000 triangles per extra draw to split and 6,000 to stay split.
Each extra group adds two draws in the last cascade, one for wood and one for leaves.
Use `--geometry-unsplit-tree-shadows` to disable splitting. For [matched measurements](../papers/geometry-shadow-culling-2026-12-20.md#tree-shadow-cost-and-wind-bounds),
`--geometry-fixed-tree-batches` uses eight copies to enter and six to stay, and
`--geometry-wide-tree-bounds` uses the original boxes.

### Shadow shaders and clouds

Only the separate tree shadow draws use depth materials (ADR-716). Both surfaces share
the visible mesh's gust and rider calculation. Two-sided opaque wood needs no texture
sample. Leaves keep UV transforms, colour alpha, face tests, texture filtering, mip
limits and the original alpha threshold. Keep the original material for wood with face
tests. Use `--geometry-full-shadow-materials` for the matched control.

Ground and water share one 256 × 256 RG16F cloud texture (256 KiB). Red stores the
noise lattice. Green marks points where rounding could push the hash across an integer.
If a marked point contributes to a layer, the shader evaluates that layer procedurally.
The three layers keep their independent scales, cubic interpolation and continuous drift.
Atmosphere still sets the strength. Use `--geometry-procedural-clouds` for comparison.

At travel and overview zoom, an off-screen caster can be omitted if its shadow first
enters the view entirely below opaque ground and stays buried. Check the lowest terrain
across the whole remaining sweep with room for smoothing, surface displacement, cuts and
soft edges. Use only the viewer's explored dry tiles. Unknown or wet ground in the
footprint, map edges, an uncertain camera height and views without a player keep the
full sweep. Use `--geometry-full-shadow-reach` to skip this test.

### Map lighting and occlusion

On High with atmosphere enabled, the adventure camera uses ground-truth ambient
occlusion (GTAO) and short screen-space sun contact shadows (ADR-719). Forward+
integrates two perpendicular horizon slices within 0.8 m at half resolution and
upsamples by depth before the colour grade and fog of war. Native SSAO takes over
if the camera cannot run the compute passes. Use `--native-ssao` or
`--no-contact-shadows` to isolate the two effects.

Reproject one frame of occluded light into the current view. An accepted sample
supplies one slice and its rotation, so only the perpendicular slice needs new
horizon samples. Pack 16 rotation bins and the ten-bit normal in a half float.
Include the current and previous subpixel projection offsets. With jitter, allow
one normal bin per axis and 12% brightness variation, retaining the depth test.
Check depth, normal and brightness before reuse. Recompute both slices for newly
exposed surfaces, cuts, changes of lens, size, player, level or day. GTAO stores
no scene colour. Use `--no-light-history` to evaluate both slices every
frame or `--show-light-history` in a debug build to darken reused samples.

The map uses Godot's volumetric fog history with weight 0.9 at rest, 0.65 in
motion and zero after a cut or viewer change. Cap the grid size at 56 and retain
all depth slices. Restore the project grid outside the map, in cinematic views
or with `--full-mist-grid`.

Godot's hierarchical depth buffer rejects hidden draws while the viewport has
visible map occluders. Use steep terrain faces on explored tiles and opaque,
two-sided, stationary building faces shared by every model detail level. Batch
buildings by 32 × 32 tile region and update changed regions on upload. Keep
gaps open and remove occluders with their displayed objects. This test is
independent of shadow caster selection. Use `--geometry-no-map-occlusion` for
the [rendered comparison](../papers/geometry-shadow-culling-2026-12-20.md#map-lighting-and-occlusion).

### Adventure map antialiasing

On High with Atmosphere on and the preset scale, the Forward+ game camera uses native-resolution
temporal antialiasing (ADR-723). Keep wind displacement in the vertex shader so
the renderer can evaluate it at both frame times for motion vectors. Reset history
on a player or level change and camera cuts. Restore the viewport setting when the
map hides. A bounded local contrast pass draws after accumulation and before the
HUD. The terrain, models and screen effects retain the same resolution and LODs.

The GTAO resolve sees combined opaque lighting. Fade its effect on bright surfaces
using the strongest linear colour channel and preserve hue. Limit the darkening
to 26% and at most 0.06 per channel. This protects highlights without requiring
separate light buffers. On High and Medium the map increases the existing normal
variance filter to at least 0.36 while retaining the project limit. Filter the
painted glint in water separately by its pixel footprint.

Leaves and needles with the measured 0.39 alpha cutoff use the same mip coverage
scales in visible and depth passes. Keep mip zero intact and interpolate the
correction at the sampled mip. Unknown
textures and cutoffs use their authored alpha. Regenerate the table after leaf
imports change, using the imported game's renderer and the absolute paths below.

```powershell
& $Godot --path "$PWD/src/Apps/EternalWars.Game" --audio-driver Dummy --script "$PWD/tools/leaf-mips.gd" -- "$PWD/src/Core/EternalWars.Core.Domain/Presentation/LeafMipCoverage.cs"
```

In a debug build, isolate the changes with `--no-map-taa`, `--legacy-specular`,
`--legacy-leaf-mips` and `--legacy-gtao`. See the [camera checks](../papers/map-antialiasing-2026-12-20.md).

### Map lighting and adaptive rendering

The adventure map reuses the terrain chunk samples to pack world height and linear
terrain colour at half-tile spacing (ADR-725). Opaque scenery and foundation fragments
using the shared foliage or scenery shader blend over the first 0.14 m of ground contact.
The map and editor share this field. Its second page carries [moss, sediment, dampness
and snow](../papers/landcare/README.md) for scenery near the ground or waterline (ADR-797).
The red channel of the viewer's fog reach classifies the blur. Foundations require
uniformly clear or uniformly veiled terrain. The green channel checks the current tile
and its eight neighbours for scenery contact. A single hidden contributor, including a partial
fade, prevents that sample. Cutout cards, pickups, figures and models using plain
materials keep their own finish. Contact shading adds no geometry or depth passes.

On High with Atmosphere, a probe every two tiles gathers diffuse return and sky
occlusion in eight directions out to two tiles. The lookup estimates one bounce from
terrain colour and relief. It excludes unexplored sources. Viewer or level changes
replace the grid before drawing. New reveals update the affected area. The week's
sun, sky and local weather change the incident light without rebuilding the grid.

The Forward+ game camera measures GPU time on the active map. Auto on integrated graphics
uses the [normal play target](performance.md#game-timing) for adaptation (ADR-752). The
dense forest target is a separate acceptance check. Other modes use 30 fps on integrated
graphics or Low and 60 otherwise. Respect a lower user cap in all modes. Sustained
pressure reduces ambient emission to 80% then 60%, simulation from 30 to 24 then
15 Hz with interpolation, and the outer weather radius from 11 to 9 then 7 m.
Leave two seconds of headroom per recovery step. Limit weather and firefly
preprocessing to 0.4 seconds. Low omits these effects.

[Map resolution](../design/presentation.md) applies to 3D only. Integrated Auto starts
at native resolution and can step down to 75% per axis. Explicit Dynamic starts at the
preset. FSR2 starts at 75% and replaces native temporal AA while active. Both explicit
options allow two thirds on High and half on Medium or Low. Keep at least 540 internal
rows where the ceiling permits. Discard delayed samples after
each change, require sustained pressure to lower the scale and reserve time for
the additional pixels before increasing it. Refresh scenery detail when scale changes.
The editor and `--budget` retain control of their own scale.

See the [comparison and reproduction steps](../papers/map-adaptive-2026-12-20.md).

### Static shadow cache

Native casting is the default at all zooms (ADR-750). To compare cached shadows in Forward+,
pass `--cached-shadows` after the game's `--` separator. At travel and overview zoom with four sun
cascades, replay requires opaque, two-sided scenery with one stationary surface, 3–32 visible
copies, at least 12,000 full-detail triangles each and 44,000 in total. `--native-shadows` overrides both cache switches.
For comparisons, `--static-shadows` widens eligibility to 2–32 copies and 2,000
triangles per copy. See the [settlement results](../papers/map-surfaces-2026-12-20.md),
[in-game comparison](../../tools/static-shadow-game.gd) and
[isolated depth probe](../../tools/static-shadow-cache.gd).

Wait 50 ms for the batch to settle before copying the mesh and starting work.
Within a batch, translations with identical rotation, scale and mirroring share
one row of R16F depth tiles, one tile per native mesh level. A worker rasterizes
each tile from the sun, at 256² up to 2 m projected extent and 512² up to 8 m.
Skip larger objects and keep the total within 64 MiB. The game keeps drawing
the original casters during preparation. A shadow-only quad per copy then writes
the cached depth to the native cascades. Keep bounds, LOD bias and switch distances
in sync with the original batch. The depth test combines static and moving
casters before soft filtering, including where their shadows overlap.

Clamp each of the four replay samples to the chosen atlas tile. Require half of the
bilinear weight to be covered. Blend depths within 6 cm of the reference sample
to follow roof slopes without interpolating across a drop to a wall (ADR-733).

Reuse tiles across camera moves while membership, transforms and sun direction
hold. On a change, discard stale work and restore native casts immediately.
Wait for the day transition to finish before baking. Retry a batch that exceeded
the texture budget only when enough space is available for its tiles.
Close and cinematic cameras, moving foliage, cutouts, heroes and terrain use
native casting. The [in-game measurements](../papers/geometry-shadow-culling-2026-12-20.md#static-depth-replay-in-game)
include the sampling differences at roof edges.

### Terrain and water

Bake four adjacent terrain IDs and a 3 × 3 water mask into one RGBA8 texel per
tile (ADR-731). The red channel remains the editor ghost's terrain ID. Painting
refreshes the surrounding nine texels, clamping neighbours at map edges.
The shader still blends materials, relief and lighting live. Keep the
[full material bake](../papers/map-detail-2026-12-21.md#terrain-materials) offline
because of its memory cost and dependence on changing map conditions (ADR-734).

Cover deep and shallow water and their one-tile margins with sea-level rectangles.
Merge equal horizontal runs vertically within each 32 × 32 tile chunk. Rebuild
affected chunks on shoreline edits and remove empty ones. The map apron can hide
independently. Reuse the projected ray across the bank reflection samples.
See the [terrain and water measurements](../papers/map-surfaces-2026-12-20.md).

### Decorative density

The ground-clutter layer thins grass patches, bramble runners, daisies and the six
[regional plants](../content/environment-gaps.md). It keeps all
placements, contact shading and the existing visibility ranges. Roads, vines, trails, blocking
scenery and flower beds are outside this selection.

The [density rule](../../src/Core/EternalWars.Core.Domain/Presentation/CoverDensity.cs) assigns
each root a threshold from 3 to 16 projected pixels using its sub-tile coordinates, level and
model index. Larger patches persist longer. The estimate uses the model's fitted equivalent
side or the horizontal extent of a grass patch or regional plant. Grass also accounts for its 17–25 m shader fade
using height above the highest root in the batch as a lower bound on distance.

The [view](../../src/Godot/EternalWars.Godot.Shared/Map/GroundClutterView.Density.cs) sorts whole
transforms and colours when a chunk is built. It uses render pixels per world unit at the
level plane, or the orthographic projection directly. Panning at fixed height and pitch
preserves the selection. Only the visible count changes on zoom. Hide empty batches to avoid
zero-triangle draws. The [comparison](geometry-plan.md#step-7--density-scaling--high) uses
`--geometry-full-cover` in a debug build to retain every root for the control.

### Regenerate the catalog buffers

Use the [pilot prerequisites](#regenerate-the-pilot-buffers) and fresh output directories.
The [catalog tool](../../tools/geometry-catalog.py) derives the model-space side from the square
root of projected silhouette area averaged over three travel views. Outline locks preserve holes
and exposed tips. Check each cut against full geometry and the preceding level at the upper end
of each overlap. A failed cut triggers a tighter trial or retains the finer geometry. Alpha cards
and protected surfaces use native texture filtering.

For [moving guards and protected scenery](../papers/geometry-refinements-2026-12-20.md), use a fresh
export with UV2. The reducer weights guard motion channels, locks animation boundaries and
tests three idle phases at three compensated angles alongside the nine rest projections.
When a thin part fails, pin triangles whose projected bounds touch the failed region and retry.
For the [desert plants and heavy guards](../papers/map-detail-2026-12-21.md), keep a passing
middle mesh while retrying the far reduction. Compare the far silhouette against both earlier
levels. Preserve UV seams on striped agave and check interior leaf colour as well as the outline
at close and travel distances (ADR-732).
On the protected scenery meshes, lock positions shared by different UV islands. Retry a cut
if a triangle spans more than 0.13 in either texture coordinate and exceeds the original maximum.
Inspect water and shoreline colours inside the silhouette at both switches.

For [paired static models](../papers/geometry-pairs-2026-12-21.md) without a dedicated
profile, the [recipe](../../tools/geometry-pairs.json) selects meshes for additional passes (ADR-735).
An empty list requests independent middle and far reductions. Each nonempty entry
also records the projected size, yaw and pixel centres to protect relative to the
mesh bounds. Triangle counts must never increase at a switch. Follow the
[retention thresholds](#lod-targets-for-future-models) when adjacent bands share a mesh.
Keep moving parts, light markers and cutouts outside the reviewed tree, shrub and obstacle recipes intact. Where multiple disconnected
parts share a mesh, a middle cut can restore a whole part of a passing far mesh.

For non-interactive scenery, aim for the [whole-model targets](#lod-targets-for-future-models)
across all surfaces (ADR-840). Count protected geometry against both budgets. Keep a cheaper
existing level and preserve useful switches. Leave extra triangles where a reduction would
damage the silhouette, texture boundaries, water line or ground contact.

- The four [shared rocks](../../tools/rock-lod.json) use separate footprint, outline and
  seam constraints. Medium and huge rocks keep their cheaper catalog far cuts.
- [Screened scenery](../../tools/scenery-lod.json) records the source signature, three
  counts, a recipe per surface and a digest of the accepted index lists. An empty list
  keeps the original surface. A single cut serves both lower bands. In a pair, `full`
  reserves LOD0 for the middle band and `catalog` reuses that band's original catalog
  reduction, including its [camera constraints](../../tools/geometry-pairs.json).
  Otherwise supply the triangle target and a vertex lock mask, optionally followed by
  `"fine"` for the tighter geometric error limit. These cuts start from LOD0.
    Use [encode_locks](../../tools/scenery_lod.py) on one flag per imported vertex.
    An optional `refine` pair per surface reduces each retained band independently.
    A zero keeps that band. A positive integer sets a triangle target with outline
    locks computed from the full surface at 384 pixels across eight headings and
    overhead. A named recipe supplies its own locks, attribute weights and error
    limit for that band.
    Apply `repairs` after building both cuts and before refinement. Each entry gives
    the surface, the band (0 for middle, 1 for far) and a vertex mask. Restore whole
    disconnected components from the preceding band, including seam copies. Replay
    entries in order so the far cut can reuse a repaired middle component.
    Review changed indices even if the counts match. Recheck the affected surfaces and
  update the digest with `index_digest` only after screening.
- For obstacles with foliage, a named recipe can vary the normal and UV weights and
  error limit. `edits` replace individual index entries with coincident vertices at UV
  seams. A card recipe groups `width` consecutive triangles, checks the number of unique
  vertices against `grid` and applies a pattern from `groups` to those vertices in sorted
  index order. Each `choice` follows the output `order` of the cards, by default the source order.
  When foliage shares a surface with wood, `retain` selects triangles to set aside
  and optionally retriangulate with `cards`. Use `restore` for complete silhouette components.
  Both masks use one bit per input triangle. Only `from_medium` uses LOD1 as input to LOD2.
  Check cutout coverage at 150 and 160 px within two pixels and at 45 and 50 px within one.
- For [fitted walkable cover](asset-pipeline.md#walkable-ground-cover), the
  [cover recipes](../../tools/cover-lod.json) use the dead tree collapse format below.
  Keep coincident corners together, preserve ground contact and check both closer
  bands after a far cut. With `far_from_source`, replay the far collapse sequence
  from the original surface so it can retain different stems from the middle band.
  Unlisted cover uses the catalog checks (ADR-790).

For [static interactables](../../tools/object-lod.json), count all surfaces of each town
exterior, mine, site, pickup and artifact against the [same targets](#lod-targets-for-future-models)
(ADR-841). Unlisted models retain the catalog recipe. Keep the gate keys, tablet markings,
chest hardware and other identifying details visible across switches. Check these with
the bound materials as well as the silhouette masks.

The [object reducer](../../tools/object_lod.py) checks the imported signature, triangle
counts and digest of the final indices. As for scenery, an empty list keeps a surface
intact and a single cut serves both lower bands. A cut can select `full`, `catalog1` or
`catalog2`. The `complete` flag preserves a catalog retry even without recorded misses.
For a new reduction, supply the triangle target, vertex lock mask, normal weight, UV
weight and geometric error limit in that order. A `parts` list combines selected
triangles from several cuts. Each entry pairs a cut with a mask in that cut's triangle
order. Use [encode_locks](../../tools/scenery_lod.py) for either type of mask. Review
parts and regenerate masks if the source order changes.

For a small outline repair, a `parts` recipe can include `corners`. Each pair gives
a zero-based offset into the assembled index buffer and a replacement vertex index
on the same surface. Apply these edits before collapses or visibility masks.
Check the winding, texture seams and silhouette of the repaired triangles.

The optional `visible` list supplies one entry per surface. A null entry keeps
the surface's cuts. Otherwise supply one or two masks in the triangle order of
the corresponding reduced bands. A null mask keeps that band. A single mask
serves both bands. Replay both reductions before removing hidden faces so
corner offsets stay valid. Check the silhouette from oblique views and the
map's five sun directions, including low dawn and dusk light.

For a `collapses` recipe, `from_full` starts the sequence at the original surface
when the reviewed far level is independent of the middle cut.

The gold pile uses `parts` masks on `full` to retain the stamped faces and visible
edges of the stacks in source order. Apply its edge collapses to the assembled
faces. Check the sides from several map headings.
The chest uses `collapses` in the signed corner format described below for dead trees.
Its far cut continues from the surviving middle triangles. At a shared position, choose
the destination vertex with the smallest sum of Manhattan UV distance and three times
one minus the normal dot product. Break ties in import order to preserve hard highlights.

Run [geometry-pairs.gd](../../tools/geometry-pairs.gd) on the packed results. At
160 px allow two pixels of silhouette movement and at 50 px allow one. Use the
three rendered views alongside the nine offline projections. After a source shape
change, review its stored points against the new bounds and rerun the comparison.
Buttercups, horsetail, soft rush, trailing ivy and wood chips keep full geometry
at all distances.

For living trees, [tree-lod.json](../../tools/tree-lod.json) selects the reviewed meshes and
pins vulnerable branch vertices and leaf cards (ADR-837). The [reducer](../../tools/tree_lod.py)
counts frontmost opaque samples from eight travel directions and overhead. It can flatten a
two-strip card to its outer corners or drop a lightly exposed card as a unit. Stop at 60% and
36% of the full model or when the remaining cuts would remove protected detail. Keep LOD0,
cutout materials and the original cards for the independent
[shadow calculation](../../src/Core/EternalWars.Core.Domain/Presentation/LeafShadowLod.cs).

The African oil palm reduces the trunk separately to keep the 23 stems that support
the fronds. The first wood component is the trunk. Number the stems from one in
component order, retain the listed stems and details, and taper the remaining stems
through four rings at LOD1 and three at LOD2. Keep the UV seam and original tip.
Its two foliage cuts use the shrub card lists below, including strips with the
opposite diagonal. Review stem continuity under the crown as well as the outline.

Scots pine, betel nut palm and Chinese fan palm use the same branch and leaf card
controls as shrubs. In [tree-lod.json](../../tools/tree-lod.json), the optional
`restore` lists identify whole wood and leaf components to keep from the preceding
level. The optional `order` lists move restored components to the end of the
draw order. Use `"source"` to group triangles in the original component order.
The optional `branch` recipe rebuilds one exposed wood component with its own
vertex pins, triangle target and error limit before restoring other components.
A `collapse` pair maps a stem vertex to its surviving vertex after
the branch reduction. Check exposed stems and the outer bends of fronds at both switches.

For shrubs, [shrub-lod.json](../../tools/shrub-lod.json) specifies two independent cuts
from LOD0 (ADR-838). Each level sets a wood triangle target, simplification error limit
and protected wood vertices. The `flatten` and `drop` lists identify each connected leaf card
by its first triangle. Keep unlisted cards intact. Check sparse tips and gaps from both
zoom directions before accepting a cut, even when it meets the whole-model target.

Keep the exported `.leaves.png` next to each mesh JSON while baking. Tree and shrub profiles
take precedence over the generic paired-model recipe. Their signatures identify the imported
vertex and index order. After a shape change, review the pins and card edits before updating
the signature. Wood entries are zero-based bark vertex indices. Leaf entries are zero-based
triangle indices. A tree leaf pin protects its entire connected card.
Check both switches with the bound finishes and
run `tools/geometry-baseline.ps1 -WoodlandSample` and `-RefinementSample` for live travel views,
both zoom directions and the three conifers in still air and opposing gusts.

For dead trees, [deadtree-lod.json](../../tools/deadtree-lod.json) records the approved
edge collapses for all 17 meshes (ADR-839). The [reducer](../../tools/deadtree_lod.py)
starts LOD1 from the imported triangles and LOD2 from the surviving LOD1 triangles.
Each pass uses one-based offsets into the flat index list at the start of that pass.
A positive entry moves a corner to the next corner of its triangle. A negative entry
moves it to the previous one. Move coincident vertices together, matching the closest
UV at the destination, and discard collapsed faces. Preserve the separate branches.
If the import signature changes or a new silhouette check fails, review the affected
passes against the new mesh. Recheck the charred oak with `-WoodlandSample`.

```powershell
foreach ($family in 'obstacle','scenery','tree','deadtree','shrub','pickup','artifact','guard','mine','site','town','cover','fossil') {
    $dir = (New-Item -ItemType Directory ".shots/$family-$(Get-Date -Format yyyyMMdd-HHmmss)").FullName
    $app = 'src/Apps/EternalWars.Game'
    $script = "$PWD/tools/geometry-index.gd"
    & $env:GODOT --headless --path $app --script $script -- export $dir $family
    if ($LASTEXITCODE) { throw 'Export failed' }
    python -B tools/geometry-catalog.py $dir --library $env:MESHOPTIMIZER
    if ($LASTEXITCODE) { throw 'Reduction failed' }
    & $env:GODOT --headless --path $app --script $script -- pack $dir $family
    if ($LASTEXITCODE) { throw 'Packing or verification failed' }
}
```

The families come from the [survey](../papers/geometry-targets-2026-12-19.csv), excluding the eight
pilots. The `cover` group reads named meshes in `ground_cover.glb`. The `fossil` group adds
the shared fossil model outside the survey. Inspect `levels.csv` and the [family checks](geometry-plan.md#step-10--verify-and-roll-out-by-family)
before accepting the resources. Use `verify` in place of `pack` with the installed directory to
check the full and light fingerprints and every main/shadow index pair. In debug builds,
`--geometry-pilot-lods` restores the eight-mesh selection for the fixed pilot comparisons.
For a partial rebuild append the same comma-separated model stems after the family on
both `export` and `pack`. Always verify the entire family.
  Explicit lists also accept pilots. Use this route for Heather Court, Sootthorn Brake, Pine Gate,
  Spruce Bowl, Stormfall and Trapped Tumbleweeds so the [landmark](asset-pipeline.md#springs-vents-ice-and-abandoned-workings),
  [treeline](asset-pipeline.md#woodland-treeline-and-wetland-obstacles) and
  [scrub](asset-pipeline.md#dry-vegetation-animal-remains-and-outcrops) atlases retain their quadrant
boundaries. Keep the original pilot ordering experiment separate from these shipped levels.
  Include `obstacle_rust_window` in the obstacle list and `scenery_rock_large_rock` in the
  scenery list for the [fitted relics and rocks](asset-pipeline.md#relics-shorelines-and-village-scenery).
  Verify both explicitly as well as running the family checks.

For woody surfaces without a dedicated profile the generator also tries a small geometry error limit. If a silhouette fails,
it pins vertices near the mismatched pixels and retries up to three times. It keeps the cheaper
passing result at the first cut, breaking ties on the second. Run `tools/geometry-baseline.ps1
-WoodlandSample` for the live tree, shrub and pickup comparisons. The sample holds the shrub
visible at 40 m to isolate its mesh beyond the normal range fade.

For [fitted trees and shrubs](asset-pipeline.md#blighted-scenery-burial-grounds-and-trees)
without a reviewed canopy, include fixed leaves in both savings calculations. If ordinary
reductions miss a useful step, pin local tips along the bark texture and retry the rings below
them. Leave the burial ground water and fire surfaces at
full geometry at every distance (ADR-788).

Use `tools/geometry-baseline.ps1 -InteractiveSample` to check two towns, two mines, two
sites, two guards and a pendant. The close camera is 10 m from each town centre to keep
the entire roof in view, and 6 m from the other objects. All use 16 m and 40 m for travel
and overview. Check both zoom directions and all three saved distances.

For repeated models, Godot 4.8 can count surfaces with native LODs only once per MultiMesh.
Run [geometry-instances.gd](../../tools/geometry-instances.gd) in the editor on a dense map
with `--map`, an isolated `--settings` file and an existing `--geometry-dir`. Repeat in another
directory with `--geometry-imported-lods`. The probe holds the rendered bounds and camera fixed,
isolates one batch at a time and multiplies its single-instance count by the live prefix length.
Compare matching populations separately from changes in culling. Keep the standard frame
budget checks and measure GPU time independently.

### Regenerate the pilot buffers

Use the imported game assets, Godot 4.8 .NET, Python 3.10+ with SciPy, NumPy and Pillow, and a meshoptimizer shared library
with the [v1.1 simplifier API](https://github.com/zeux/meshoptimizer/blob/v1.1/src/meshoptimizer.h#L473).
The measured run used Blender 5.3's Windows library. Set `$env:MESHOPTIMIZER` to the library file.

```powershell
$out = ".shots/indices-$(Get-Date -Format yyyyMMdd-HHmmss)"
python -B tools/test_geometry_locality.py -v
if ($LASTEXITCODE) { throw 'Mesh tests failed' }
./tools/geometry-order.ps1 -Godot $env:GODOT -Library $env:MESHOPTIMIZER -Out $out -Runs 6
```

The [runner](../../tools/geometry-order.ps1) uses the [imported order](../../tools/geometry-index.gd)
to [simplify](../../tools/geometry-simplify.py) each level from LOD0 into `original/`.
On reviewed opaque surfaces, lock the outlines and holes from overhead and a ring of
oblique projections before simplifying. Keep cutout cards and exposed twigs. Use the
[outline comparison](../papers/geometry-outlines-2026-12-20.md) to review both switch
directions and the interior of each reduced mesh. To reuse an existing
unoptimized baseline, pass its directory as `-Source`. The [buffer audit](../../tools/geometry-buffers.gd)
checks both texture tiers. The [ordering pass](../../tools/geometry-order.py) writes trial
permutations for opaque reduced levels only. Keep the shared imported vertex layout and
review the main and shadow passes independently. See the [selection tests and results](../papers/geometry-order-2026-12-19.md).

Review `candidate/locality.csv`, `sizes.csv`, `counts.csv`, `pixels.csv`, the paired images and
`timings.csv`. Identical index streams can have different compressed resource hashes.
Copy only the reviewed, changed `.res` files from `candidate/` to
`src/Godot/EternalWars.Godot.Assets/models/lods/`. Import the affected apps
and run the [paired checks](geometry-plan.md#step-2--screen-space-adaptive-lod--critical).
Recheck both texture sets after any reimport. A new Godot version requires reviewing the serialized
surface layout, vertex order and renderer counters.

### Reusable assemblies

Keep the [interactable parts](../papers/asset-reuse-production.md#interactable-parts) together
through shading and export. Run `python tools/test_model_parts.py` with NumPy and the LFS models
to compare the assembled outputs with the shipped variants. Use
`python tools/fishing-equipment.py <staging-directory>` to regenerate the two creel clusters,
the jam and the fisher's stilt hut. Their source GLBs supply the material tables and local bounds. Check
[the travel sizes and limits](../papers/asset-reuse-production.md#fishing-equipment-brief)
before changing the parts. Reimport the assembled meshes, try both reductions with
`geometry-catalog.py --complete-pairs` and check the [retained levels](#lod-targets-for-future-models)
with `geometry-pairs.gd`. Include `full`, `medium` and `low` alongside `family,model` in the
review CSV to check exact triangle counts in addition to silhouette coverage.
Recompute any silhouette constraints when the outline changes. Inspect both shore stamps
in play and refresh their editor thumbnails.

Use a separate staging directory for each family. Run the following from the repository root.

```powershell
python tools/rural_vehicles.py .shots/vehicles
python tools/rural_vehicles.py .shots/alternate --vehicle timber_wagon --load canvas
python tools/farm_scenery.py .shots/fields
python tools/cropland.py .shots/cropland
python tools/faction_villages.py .shots/villages
python tools/stone_scenery.py .shots/remnants
python tools/terrain_formations.py .shots/formations
python tools/terrain_edges.py .shots/edges
python tools/landscape_details.py .shots/landscape
python tools/organic_surface.py .shots/understory/textures
python tools/frontier_scenery.py .shots/frontiers
python tools/industrial_parts.py .shots/workshops
python tools/mine-models.py .shots/mines
python tools/mine-models.py .shots/districts --districts
python tools/site-models.py .shots/sites --group towns --group roadside --group lodges
python tools/site-models.py .shots/haven --faction haven
```

For [seasonal plots](../papers/landcare/README.md), fit each orchard tree to 2 × 2 cells
and each field to 3 × 2. Check both adaptive reductions against the Fieldwork atlas regions.
Keep the lowest furrows in contact with slopes and the cut heads above the surface.

For [fields and hamlets](../papers/asset-reuse-production.md#cultivated-land-and-regional-hamlets),
keep the timber wagon texture bindings and rebuild the obstacle levels. The index tool
includes the new meshes from the scenery model catalog alongside the dated survey.
The assembly tests check the swept footprint through the placement angle range.

For [carvings, masonry and landforms](../papers/asset-reuse-production.md#forest-idols-fallen-castles-and-landforms),
use the obstacle passes for both staging folders. Keep the mountain front fixed
to the placement orientation. The assembly test checks that the slope stays clear
of the open corner at the largest size, including intermediate turns.

For [road margins, mining scenery and woodland](../papers/asset-reuse-production.md#roads-working-caves-and-forest-edges),
use the obstacle pass. Add `--family verge`, `--family delve` or `--family woodlot` to
the landscape assembly command to build a single group. Run `python tools/test_model_parts.py`
to check byte reproduction, swept footprints and the atlas margin on every triangle.
Verify retained levels before import into the other apps.

For [desert, cursed and northern scenery](../papers/asset-reuse-production.md#desert-cursed-and-northern-landscapes),
use the obstacle pass. Select `--family dryland`, `--family forsaken` or `--family fell`
to isolate a group. Keep the same nature tier import settings as `woodlot_arch.glb`.
The shared organic texture command requires NumPy and Pillow. Compare the three
full maps with `nature/textures/understory_*.png`. After changing the full set,
run `python tools/model-textures.py` to refresh the light set. Rebuild both the
woodland and frontier families after changing their shared geometry. For the
[54 regional models](../papers/frontier-landscapes/README.md), retain both switches.
Check the Fieldwork and Understory atlas boundaries on every triangle at all three
levels. Weathered stone tiles across the full texture. Use the map recipes for
[exact scenery replacements](map-composing.md#keeping-a-finished-layout).

For the [22 terrain-specific obstacles](../papers/terrain-variety/README.md), use
`python tools/regional_scenery.py <stage>` and the obstacle pass. Add `--family ice`,
`moot`, `coal`, `lava` or `shore` to build a single set. Check the
[fitted brief](../papers/terrain-variety/brief.csv) and audit the result. The Fieldwork
atlas has four regions. Chalk scree, tilted slate and basalt use tiled surfaces.
All five sets stand on dry ground, including the beach pools. Their water is local
to the mesh and the rim shares its edge.

For the [39 natural details](../papers/wild-scenery/README.md), run
`python tools/wild_<family>.py <stage>` for each of `ice`, `lava`, `fungi`, `rift`,
`mound`, `pine`, `under` and `curse`. Use the obstacle pass. Keep the tiled stone
surfaces separate from the four-region organic atlases during simplification.
The conifers retain their masked needle surface at both switches. Check the
[fitted brief](../papers/wild-scenery/brief.csv) and [paired results](../papers/wild-scenery/levels.csv).

For [industrial districts and terrain edges](../papers/asset-reuse-production.md#industrial-districts-and-terrain-edges),
use the obstacle pass for edges and workshops and the mine pass for districts.
Use `--family tidal`, `--family cinder` or `--family winter` on the terrain edge
command to isolate one group. Check submerged supports and the floating raft
against shallow water before accepting shoreline changes.
Keep the matching neutral mine's structural material bindings. Check the original
motion channels and reimport all three apps before verifying the level resources.
After a canopy profile change, regenerate both the workshops and all regional mine
variants. The auxiliary shed also follows that profile. Check the workshop atlas
and dry footprints with the [assembly tests](../../tools/test_model_parts.py).

The [vehicle recipes](../papers/asset-reuse-production.md#modular-vehicles) accept logs,
ale or canvas. A swap uses the chassis filename. Keep alternate exports separate, review
the fit and rebuild the LOD pairs before adoption. Refresh the affected landscape stamp
previews from the game camera. For mine and faction parts, compare complete outputs
including baked shading, material slots and animation data with the reproduction tests.

### Boulder bake

The [large boulder](../papers/geometry-rock-2026-12-19.md) shares its geometry across six
finishes. Keep its baked normal map separate. The huge crag still uses the original normal,
and the five alternate boulder finishes supply their own texture sets.

Use the same library as above plus NumPy and Pillow. The [baker](../../tools/geometry-bake.py)
reads the original mesh from Git LFS at `348386be` and verifies its hash. For a shallow clone,
pass `--source` with the original GLB beside its `textures/` and matching `256/` tree.
Start with two unused directories.

```powershell
python tools/geometry-bake.py .shots/rock-stage --library $env:MESHOPTIMIZER
if ($LASTEXITCODE) { throw 'Bake failed' }
./tools/geometry-rock.ps1 -Stage .shots/rock-stage -Godot $env:GODOT -Library $env:MESHOPTIMIZER -Out .shots/rock-test
```

The stage includes an `originals/scenery/` backup. The [comparison](../../tools/geometry-rock.gd)
renders strips in original, reduced and rebaked order. Inspect the edges, ground contact and
shading at both texture sizes. The numeric checks cover triangle reductions, silhouette distance
and mean lighting error. The comparison uses two GLBs to inspect the textures independently.
The bake supplies the source for the [fitted large boulder](asset-pipeline.md#relics-shorelines-and-village-scenery).
Review the input hash and fit before replacing it. Copy `textures/scenery_rock_large_baked_normal.png`
from each staged tier into its matching scenery folder. Install the fitted GLB and regenerate its
catalogue levels from that mesh. Keep the live tier import script and existing UIDs. Reimport game and editor sequentially, then run
the [intake checks](#check-generation) and the [pilot plan](geometry-plan.md).

## Measure imported levels

After [building and importing](development.md#running-the-apps), use the Godot 4.8 .NET console
with a renderer. Keep `$env:GODOT` set for both probes.

```powershell
& $env:GODOT --path src/Apps/EternalWars.Game --script "$PWD/tools/geometry-lod.gd" --audio-driver Dummy --disable-vsync -- "$PWD/.shots/geometry/source.csv" "$PWD/.shots/geometry/ranked.csv"
```

The [probe](../../tools/geometry-lod.gd) bypasses the map loader and measures the original imported
levels. It draws one instance in a MultiMesh with a tight box, one
unshaded pass and no shadows, at zero yaw. It sets an isolated viewport to each target in turn and
checks the render size, native scale, LOD threshold and a 12-triangle calibration box. At 6, 16 and
40 m it records the viewport's submitted primitives. It matches each travel count to the imported
surface index buffers, then projects those triangles. For multi-surface assets it verifies the sum
of separate draws against an intact draw at every distance. Check exit status, loaded asset count
and log. Revalidate the serialized `_surfaces` and `lods` layout after an engine upgrade.

### Reading the CSV

The travel review uses the same smallest placement as intake. In its CSV, `play_side_px`
is the equivalent side at 2560 × 1440 and `play_band_cap` shows what that side would allow
under the size table. The `cap` and `over` columns always show the ordinary band and raw
overage. The `exception_limit` column gives the reviewed maximum or zero. The `play_under_2_pct`
and `play_under_1_pct` columns count full-mesh triangles strictly below each area. Flags
use the unrounded 90% boundary. `flag_2` is the review signal, while `flag_1` measures
sensitivity to a smaller threshold. `play_720_under_2_pct` projects the same geometry
at native 1280 × 720. Check live LOD selection before attributing a frame cost to these counts.

For the source and imported-level reports

- `model` is relative to the models directory. `placement` identifies the sampled variant. `group=source`
  denotes bake inputs, with cap 0 and blank renderer columns. Each `#` entry is one baked plant.
- `triangles`, `cap`, `over` and `side_px` refer to LOD0. `under_2_count` and the percentages before
  `surfaces` describe the full mesh averaged over three camera angles. `low_under_2_pct` scales the
  internal resolution to 75% per axis. The pose columns and reference `width` and `height` feed the imported probe.
- `lod_surfaces` counts surfaces with simpler indices. `coarsest` sums the smallest available levels.
  `close`, `travel` and `far` are actual isolated submissions. Sort `travel_under_2` descending for the
  largest absolute counts. `travel_under_1` is the stricter subset. `dense=1` applies the 90% flag.
  `over=1` marks the size cap independently. A dense 50-triangle plant may matter only in a large patch.

## Check an actual scene

The [frame probe](../../tools/geometry-frame.gd) accepts the same maps and input sequences as
[smoke tests](development.md#godot-smoke-tests). Use ascending frame numbers. Keep the rendered PNGs,
log and per-node CSVs under a fresh directory in `.shots`. Pass `--geometry-size=2560x1440` after
`--` to compare both roles in the same scene. Use `--geometry-size=1920x1080` to reproduce the
scenery survey. The probe checks the pixel dimensions and 3D scale even on a smaller desktop.

```powershell
$out = (New-Item -ItemType Directory ".shots/geometry-$(Get-Date -Format yyyyMMdd-HHmmss)").FullName
& $env:GODOT --path src/Apps/EternalWars.Game --script "$PWD/tools/geometry-frame.gd" --fixed-fps 10 --audio-driver Dummy --log-file "$out/godot.log" -- "--map=$PWD/tools/smoke/nature.ewmap.json" --geometry-size=2560x1440 "--geometry-dir=$out" "--geometry-frames=28,42,60" "--settings=$out/settings.json" "--saves=$out/saves" --seed=42 "--autoinput=3:key:Enter;32:wheel:up,7,1280,640;47:wheel:down,24,1280,640" --new-game --geometry-reference-camera
```

The log reports renderer totals. Node rows locate hot geometry using full-detail MeshInstance3D
and MultiMeshInstance3D triangles whose centres project into the root camera, ignoring near-plane
crossings, shadow-only nodes, particles, UI and subviewports. `instances` is batch capacity in use
before clipping. `lod0` is per copy. `in_view`, `under_2` and `below_1` sum across copies. They include
both windings, overlap, areas behind fog and ground, and omit vertex shader motion. Screen-space
shader quads and zero-scale batch slots can give misleading results. Use the frame and counters
together. Run [timing probes](development.md#game-timing) separately from this readback-heavy script.
