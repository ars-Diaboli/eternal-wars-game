# Asset pipeline

[Guide index](development.md)

## Adventure terrain arrays

With the Godot .NET editor binary, set `$env:EW_BAKE_TERRAIN = '1'` in PowerShell, run
`./tools/smoke-godot.ps1 -Godot <console exe> -Only game-map-budget` and clear the flag with
`Remove-Item Env:EW_BAKE_TERRAIN`. Inspect the frames and include all three Git LFS resources under
`src/Godot/EternalWars.Godot.Assets/textures/terrain/adventure/` when changing terrain art or packing.
The layout check detects renamed, added or removed inputs. Replacing a picture in place requires a rebake.
The battlefield still reads the source textures.

## Nature models

Preserve UV2 (glTF `TEXCOORD_1`) on both texture tiers of the post windmill and brook mill.
Fixed vertices carry zero. Each moving triangle carries its axle in local XY (sails) or YZ (wheel) on all
three vertices. Keep the axle more than half a unit from the origin so `mill.gdshader` can distinguish it
from compressed zeroes. After re-export, run `ModelTextureFilesTests` with LFS files and inspect `game-mills` in motion.
Record the [screen-space limit](geometry.md#authoring-limits) in the brief at the shared 1440p reference.
Include the [provisional cell budget](geometry.md#cell-budget-trial) for families in the trial.
Run the role-specific intake check on the finished GLBs and baked pack, then measure the imported LOD.
This applies to every model family, including guards, sites and pickups.

For original procedural packs use Python 3.11+ with NumPy. The landmark generator also needs SciPy for rock fractures and Pillow to sample the terrain textures. Generate in staging first.

```powershell
python tools/landscapes.py .shots/landscapes
python tools/landmarks.py .shots/landmarks
python tools/mine-models.py .shots/mines/objects
python tools/site-models.py .shots/sites/objects
python tools/ground-scatter.py .shots/scatter
```

### Roadside services and town exteriors

For playable adventure towns (ADR-858), import the game first and run the following
from the repository root in PowerShell.

```powershell
& $env:GODOT --headless --path src/Apps/EternalWars.Game --script "$pwd/tools/map-towns/bake.gd"
dotnet run --file tools/geometry-audit.cs
```

Append `-- --check` to the Godot command to verify the saved meshes and placements without writing files.
The bake writes 32 wall meshes with cloth and placements under `models/map-towns/`.
`homes.gd` builds three house variants per faction directly into each settlement.
Keep the six plots fixed through upgrades. Fit the main staff against the solid hall roof
and check its full length against horns, flames and neighbouring towers. The paving
narrows across the visit tile. On a clear, explored exit the road shader carries
the wheel tracks and local road surface over the last courses. Check both roads
that reach the visit tile and roads that start one tile ahead on grass, snow and lava.

The `map-towns/detail/` folder holds shared reduced props with the original vertex attributes and
remaining distance levels. The game binds their materials from the source art. Review
the [assembly counts](geometry.md#adventure-town-assemblies) and check the four stages
in play at 2560 × 1440. Compare with the same view using the original props, especially
the snow ledges and tree line. Check both player and neutral flags on the editor map.

The map view filters the four workshop textures once for all eight factions. Timber
relief follows the grain. Keep the larger tile and masonry courses in the building
shader's `miniature` branch so the full town screen retains its own scale. Wall
facets project their own texture axes. Courtyards use the terrain arrays for dirt
and rocky ground. Check paving, cloth trim and slate in motion at travel zoom and
inspect the diagonal foundation faces at close range.

Use `tools/site-models.py` with `--group roadside` for the [shared tavern and marketplace](../../tools/site_roadside.py),
`--group towns` for [ten fallback exteriors](../../tools/site_towns.py) and `--group lodges` for ten faction lodges.
Use `--group dwellings` for the [103 base creature sites](../../tools/site_dwellings.py).
Limit generation to one faction with `--faction haven` or to independent creatures with `--faction neutral`.
Exclude upgrade targets, including those whose tier differs from their base. Keep base lines with no upgrade.
Fit the yard to the [recruit's layout](../design/adventure-map.md#creature-dwellings). Check raised
geometry occupies the gate through the full turn and leaves the adjacent visitor clear. Retain the
fallback lodges for town streets and custom lines. Match the names to `RegionalArchitecture.VariantsOf`,
bind the [shared finishes](#shared-object-finishes) and regenerate the [site levels](geometry.md#regenerate-the-catalog-buffers).
Compare each skyline with [the faction paintings](../content/faction-art.md). Keep the 7 × 7 town
corners open and the recessed gate clear of courtyard additions. Check both the current adjacent
approach and the older walk-in entrance on roadside services. Keep gate lights and smoke aligned
with the turned model in `SiteLighting`. The runtime finish uses the shared `sepulchre` textures.
`RegionalArchitecture.NeutralTownArt()` supplies Conflux and Dragon Utopia to the fit checks
and geometry audit without adding faction choices (ADR-804).

Copy the generated GLBs into `models/objects/`
beside the mine pack's shared textures. Import all three apps and check `game-map-sites`,
`game-object-services`, `game-placeholders`, `game-siege-citadel` and `editor-towns`. The guard checks the fitted approach
and material slots for each variant. `RegionalArchitectureTests` checks style selection and viewer changes.

### Site entrances

Design against the current mask in the [site planner](#site-footprint-planner). A blocked
interaction cell (`A`) belongs to the model. Put the point of service in that cell and keep the
approaching hero on neighbouring ground visible. A walk-on cell (`V`) needs space for a rider.
Keep outer corners marked `.` empty, including eaves, sails and stock. See the
[81-site comparison](../papers/site-entrances/README.md) for examples and the review inventory.

[BuildingLayout](../../src/Core/EternalWars.Core.Domain/Presentation/BuildingLayout.cs)
fits the same art to both generations of a site (ADR-803). For a multi-cell walk-in predecessor
of an adjacent site, fit the model on the back row or west column, without a decorative turn.
Check the result after orientation and reflection. A one-cell walk-in guard needs a clear centre
in the mesh itself. Permanent gates keep a through lane. Mines and deposits use their own yard fit.

Run `BuildingLayoutTests` and `ModelTextureFilesTests` on the fitted models. Check both extremes
of the decorative turn and the straight view. Inspect the door from above and from the game
camera, the hero on the old visit, and the mirrored assembly in the editor. Verify lights, motion
and ownership flags at the installed position. Compare both [geometry levels](geometry.md).

### Site footprint planner

Use the [offline planner](../../tools/site-footprints.cs) to compare persistent and removable
adventure objects with their current models. Creature dwellings and neutral armies are outside
this review. Filter by persistence, proposed entrance, family or review status. Search by
object name, ID or model variant. The planner links deposits and abandoned mines to the mine
they become. Portal destinations, Magi eyes and combat places use their cells for special purposes.

1. Import the game after model changes. From the repository root run
   `dotnet run --file tools/site-footprints.cs -- --godot "<Godot .NET console path>"`.
   With `GODOT` set or `godot` on the path, omit the arguments after the filename.
   Open `.shots/site-footprints/index.html` in a desktop browser. It works offline and
   includes four views of each regional variant and named artifact. Use `--pack` only for page edits
   with an unchanged catalog and unchanged models.
2. Select a site, then choose **Top** for a north-up plan. Each variant shares its
   definition's rows, including all artifacts of the same tier. The model stays at its reference size over the proposed grid.
   Use **Mirror** to preview an asymmetric site or **Vertical** for a permanent border or quest gate.
   The model and grid turn together. Clicking the preview edits the matching cell in the original plan.
   Views use level ground, the authored building orientation and a 15° mine yard.
   Resource piles use a representative 37.5° turn, reversed for lumber.
   The 3×2 yard includes the adjacent interaction cell in its front row.
   Static previews omit animation and terrain effects.
3. Choose **Walk on** (**V**) or **Adjacent** (**A**) to change the entrance in place.
   Heroes stand on **V** or pay the final step cost from beside a blocked **A** (ADR-802).
   **Move entrance** (**E**) relocates it on either grid and frees its previous cell.
   Each site has exactly one **V** or **A**. **B** blocks movement. **F** or **.** frees
   a cell. Dimensions range from 1 to 16 per side in this tool. Hold Shift to resize
   from the left or top. Visit coordinates count from column 1, row 1 in the upper left.
   Undo and redo apply to the selected site's grid.
4. Add notes, mark reviewed and export JSON for handoff. Browser storage depends on
   the profile and file location. Import a saved plan to resume elsewhere. Version 3 plans
   keep one combat place. Earlier drafts import against their original catalog, dropping the
   retired vertical combat place and trimming the approved empty row on the ore mine and Sphinx.
   Missing removable entries in version 1 take their catalog defaults. Run
   `dotnet run --file tools/site-footprints.cs -- --check "<plan.json>"` to check the
   IDs and original rows against the current catalog and validate proposed rows with
   [Footprint](../../src/Core/EternalWars.Core.Domain/Objects/Footprint.cs). Differences
   between conversion stages are flagged for review.

The planner writes no game data. Before adopting a proposal check rider clearance at
the permitted turns (ADR-627), route access and existing map placements separately.
Run `node --test tools/site-footprints/layout.test.js` for the planner's row and projection tests.

### Shared object finishes

The site and mine workshops use [one recipe source](../../tools/object_finishes.py) for Weathered
stone, Timber and Alloy (ADR-743). The GLBs retain their original material descriptions. Godot
binds each structural slot to a shared `models/objects/finishes/*.tres` through the GLB import
settings. Keep site and mine normal strength separate. Preserve vertex colour, the original UVs,
the packed occlusion, roughness and metallic channels and each effect or product slot.

1. After adding a workshop GLB, import it once for the sidecar. From the repository root run
   `python tools/object_finishes.py --write`, inspect the changed bindings, then import all three apps.
   The command checks the source recipes and refuses unrelated material overrides. Keep custom
   finishes in their own named slots.
2. Run `python tools/object_finishes.py` to check the generated resources and bindings without writing.
   Run `python tools/test_model_parts.py` for assembly and rejection tests. Both need LFS content,
   and the second needs NumPy.
3. Use [geometry verification](geometry.md) for `site`, `town`, `mine` and `pickup`. The last group
   includes the Eyes of the Magi. The check compares the actual imported material with the shared
   resource. Check the [camera comparisons](../papers/asset-reuse-production.md#shared-object-finishes)
   before expanding the set.

### Enchanted sites, water and deposits

Preserve the current blocked interaction cell and keep the earlier walk-on approach
clear for the rider. Check both placements with `ModelTextureFilesTests`. The book,
arch, pot and working equipment should still identify the site at travel zoom.

| Family | Generator | Runtime surfaces |
|---|---|---|
| Forest Glen, Clover Field, Faerie Ring, Rainbow, Mystical Garden, Garden of Revelation and Tree of Knowledge | `site-models.py` groups `banks`, `relics`, `providers`, `schools` | `understory` on organic parts. Project bark, leaf, fungus and earth before combining them into the Earth surface. Keep workshop metal and stone separate. |
| Mineral spring, magic well, fountains of youth and magic, mana vortex | `site-models.py` groups `sacred`, `relics` using [site_waters.py](../../tools/site_waters.py) | `sepulchre` on stone, damp ground, timber and metal. Water, Cascade and Mana use the site water shader. |
| Six deposits and working and abandoned crystal and sulfur mines | `mine-models.py` | `strata` for geology and `timber_relic` for the wood pile. Preserve the mineral, motion and airborne effect channels. |

Use the existing colour, normal and packed maps at 1024 px on High and Medium and 256 px
on Low. Keep [ObjectMaterials](../../src/Godot/EternalWars.Godot.Shared/Map/ObjectMaterials.cs)
in sync with `site_uv` and `deposit_uv`. The rainbow uses distance along the arc and across
the spectrum as its UVs. Keep it separate from the opaque shadow mesh and apply the level's
fog mask to both the source and background (ADR-639). Preserve water and light surfaces in
both geometry reductions. Rebuild `site` and `mine` using the [catalogue procedure](geometry.md)
and run `tools/test_model_parts.py` to check reproducibility and texture seams.

### Creature banks and training courts

Stage both families with `python tools/site-models.py .shots/courts --group banks --group schools`.
Select the twelve banks other than Forest Glen, plus Arena and Colosseum of the Magi from
the schools group. Forest Glen uses the organic surfaces above. The other fourteen use the
`sepulchre` colour, normal and packed maps at 1024 px on High and Medium and 256 px on Low.
Map Weathered, Earth, Timber and Alloy to the four quadrants in reading order. Route bark
to Timber and leaves to Earth before projection. Keep lights and the court crystal on Glow.

Bring the threshold into the southern interaction cell. Older maps use a central walk-on cell for banks,
including Dragon City and Imp Cache, and a southeast walk-on cell for both training courts.
Check the entrances against both sets of footprints with `ModelTextureFilesTests`.
Run `test_banks_and_training_courts` in [test_model_parts.py](../../tools/test_model_parts.py)
to check the rebuilt models and atlas gutters before preparing the two reduced levels.

### Shrines, training and service landmarks

Stage the `sacred`, `schools`, `relics`, `village` and `wayposts` groups with
`site-models.py`. Select the 29 names in [LANDMARKS](../../tools/object_finishes.py).
The 30th landmark, the Obelisk, comes from `mine-models.py`. All use the banks'
`sepulchre` quadrants. Keep the two workshops and `ObjectMaterials.Atlas` in sync.
Run `test_service_and_training_landmarks` to check the meshes and texture coordinates.

Run `site-models.py .shots/sites --group shrines` for the [24 shrine models](../../tools/site_shrines.py).
Use the school icons for the six raised emblems and a question mark for an unresolved school.
The three warcry sites use the same fitting rules. Centre each model on its complete footprint.
Keep raised geometry over the blocked cells and only flush paving on the walk-in tile.
The middle tier leaves the two front corners free. The upper tier fills both corners.
Run `test_shrine_footprints`, rebuild the `site` geometry levels and inspect the book lights
and paired fire bowls from the game camera.

Use the [paired site views](../papers/interactable-realism/implemented.html) for travel and close checks.
Shadow III carries its crescent inside a pointed recess between two hooded lights. Keep the book visible
from the approach. At the Town Gate, preserve the blue rim against the stone crown. Check the obelisk cap
and prison lock against dark ground. The arena needs room for its 1.1× visual scale after fitting.

Test the Sphinx paws
at both extremes of building rotation on the current layout and check the legacy approach.
Frame the single-cell markers around their bases at travel zoom.

### Warehouses, mills and mines

Build the six warehouses, windmill and water wheel from [site_providers.py](../../tools/site_providers.py).
Use the banks’ `sepulchre` quadrants for the buildings and yards. Leave the Sails, Paddles,
Water and Glow surfaces on their own shaders. Build all three rear bays of a warehouse
and stop the loading platform short of the free corner. Keep the southeast approach clear
on the legacy footprint. Check the stock and the door from above in both mirrored orientations.

Build the gold mines, alchemist’s labs, ore pits and sawmills with
[mine-models.py](../../tools/mine-models.py). Each state has one gold mine and one lab,
plus a common design and eight faction designs for both ore and lumber. Use the wagon
atlas for timber (upper left), iron (upper right) and masonry (lower right), including
matching stock surfaces. Apply the projection before adding the faction suffix. Keep
the saw, winding gear, mine carts and airborne effects independent of the building finish.
The sulfur and crystal mines use the mineral atlas described above.

Run `test_stores_and_mills`, `test_mine_workshops` and `test_district_mines` in
[test_model_parts.py](../../tools/test_model_parts.py). Verify both reductions in the
`site` and `mine` families and check the entrances with `ModelTextureFilesTests`.

### Loose resources and treasure

Run `python tools/pickup-models.py .shots/pickups/objects` to stage the 16 pickups.
The [six resource piles and treasure chest](../papers/pickup-rework/README.md) keep their
original material descriptions for compatibility with the mine workshops. On the prepared
map mesh, `ObjectMaterials` selects the following finishes by filename and surface.

| Parts | Shared maps or effect |
|---|---|
| Ore, sulfur and the crystal base | Fractures, granular crust and iron seams from `strata` |
| Logs and flask stopper | Bark and end grain from `timber_relic` |
| Both chests, Pandora’s Box, campfire, crates, wagon and fallen adventurer | Wood, cloth and weathered surfaces from `rural_timber_wagon_fields` |
| Gold, red shards, flask glass and liquid, chest contents, crate crystals and Pandora’s eye | Separate highlights, transparency and reflection shaders |

Use the nature colour, normal and packed surface maps at 1024 px on High and Medium and
256 px on Low. Keep the UVs in [pickup_surfaces.py](../../tools/pickup_surfaces.py) inside
their quadrants with a 0.02 gutter. The flask's metal slot also carries the brass bands.
Only the cool silver vertices follow the liquid surface. Apply slope alignment to the loose
gold spill and fallen adventurer to keep coins, cloak and limbs against the terrain.
Keep the centre of the visit on the original tile.

Use `LOOT_YAW` for pickup orientation and texture projection. Preserve the four layers of
flame during simplification. Only the red stone in Pandora’s Box uses the `sealed_eye`
branch of the jewel shader. Keep the fallen adventurer inside the ordinary pickup cap.
Check the folds under the shoulder and contact with the ground at travel zoom.

Run `python tools/test_model_parts.py` to check regeneration and atlas seams. Rebuild both
[geometry levels](geometry.md) for each changed pickup, check `pickup` in all three apps,
and inspect `game-pickups`, `editor-pickups` and `game-pickup-arrival`.

### Guards and prisons

Run `python tools/site-models.py .shots/sites --group wayposts --group schools`.
The [tower generator](../../tools/site_ironwork.py) fits each removable guard to one cell.
Check the shield or open book from above and keep the doorway facing the approach.
The [prison](../../tools/site_prison.py) fits a single blocked interaction cell. Face the lock and
short landing outwards. The legacy layout seats the cage west of the walk-on visit.

The six models in `object_finishes.IRONWORK` use the shared site imports. On the prepared
map mesh, `ObjectMaterials` selects `rural_timber_wagon_fields` for Timber (upper left),
Alloy (upper right) and Weathered (lower right). Keep the glow shader on lantern glass and
the scribe’s windows. Rebuild both geometry reductions
in the `site` family and check the [camera comparison](../papers/gothic-guards/README.md)
with `test_model_parts.py` and the rendered `editor-generated-connections` scene (ADR-800, ADR-823).

### Permanent gates and magical markers

Stage the `wayposts`, `relics` and `sacred` groups with `site-models.py`. Select the
25 models in [PASSAGES](../../tools/object_finishes.py) and check `test_interactables`.
They share the banks' `sepulchre` quadrants. Keep Glow and the animated Portal separate.
The [portal shader](../../src/Godot/EternalWars.Godot.Assets/shaders/site_portal.gdshader)
uses the local aperture centre and radii from `portal_frame` for monoliths. Keep the gold
chevrons readable against the centre even with animation disabled.

The Town Gate has a blue vortex between two watchtowers. Match its shader coordinates
and light to the aperture in `town_gate`. The towers and rim fill the three blocked cells.
Only the low path extends onto the central visit tile. Leave the two front corners free.
Check the full span and the older single-column fit with `ModelTextureFilesTests`.

Permanent border and quest gates use paired shields and writs. Use one model per
gate for both axes. Its piers stand on the outer blocked tiles with a clear lane between
them. Keep the single-cell source passable on old maps. Garrisons have separate meshes
for each axis. Check current and legacy layouts with `ModelTextureFilesTests`.

Match each gate to its keymaster and each Window to its Eyes by colour and shape.
Keep the Eye inlays flush with the road. The geometry catalogue lists the four Eyes
under `pickup` and the remaining 21 under `site`. Rebuild both reduced levels and
verify both groups in all three apps.

### Named artifacts

Run `python tools/artifact-models.py .shots/artifacts/objects` to stage all 117
[named map models](../papers/artifact-depth/README.md). The three unresolved tier
markers use the metal and gem finishes in `tools/pickup-models.py`. Regenerate those
with the pickups and check them with `ModelPartsTests.test_pickups`.

The [workshop registry](../../tools/artifact_solids.py) selects parts for each ID. Measure
their profiles on a 182-unit square over the icon with depth towards the viewer. Join
closed sections along the length of the part or around the inside of a loop. The generator
fits and tilts the finished assembly. Project the sides just inside the painted contour.
Use a local patch of paint for a repeated fitting such as the claws on the globe stand.
Keep one surface named `Artifact_<id>` per model. The game and editor supply the existing
512 px colour icon, mipmaps, hover motion and rarity colour (ADR-592, ADR-799).

Run `python tools/test_model_parts.py ModelPartsTests.test_solid_artifacts` to check closed
edges, geometry and regeneration. Rebuild the [index levels](geometry.md) for the changed
stems in the `artifact` family. Verify both transitions, including thin bowstrings and
sword guards, at both camera turns. Leave the geometry intake bands unchanged.

### Landscape and landmark models

Copy the landscape and landmark GLBs and their shared textures into `models/scenery/`. Concatenate
`terrain.csv` followed by the headerless `landmarks.csv` to make `src/Core/data/scenery-variants.csv`.
Keep variant keys even when several rows use the same GLB. `WallArt` places one wall segment on each
blocked cell. `TerrainArt` selects a mesh, finish and orientation for shared landmarks. The landmark
generator reads those bindings into the staging file `landmark-materials.csv` for the preview.
`ScreeArt` fits shared meshes to different original bounds, including the tor, cypress and gravel pairs.
Keep their separate texture sets in both resolutions. Generate both procedural packs together.
The landmark generator calls `habitats.py` for compact natural formations, mushroom colonies and wells.
These meshes share a normal and roughness map per family, with separate albedos per variant.
All three maps use 1024 × 1024 pixels with mipmaps. Run `tools/model-textures.py` to refresh their 256 px light copies.
Their four atlas regions hold ground, structure, secondary material and accents. Use the per-family budgets in
`habitats.py` (5,186–8,710 triangles). The generator refines exposed edges and bakes sky visibility into vertex colours.
The terrain and clutter families use the same generator and atlas layout. Keep the models covered by `ReviewedOriginalsUseTheirOwnMeshes` as standalone GLBs when regenerating packs. Some families have a single remaining variant after review. `conifers.py` generates species-specific needle albedos for three retained conifer meshes. Keep the original bark, cutout coverage and wind shader. The canopy overrides live with the scenery textures in both resolutions.
The outcrop and adit textures store ground, rock, mineral inclusions and wood in four quadrants.
The broken caldera uses the top 24 rows of its texture for the hot channel.
The cypress uses backwater, bark and foliage
surfaces in that order and retains the waterline origin.
After Game import run Godot with `--path src/Apps/EternalWars.Game --script "$PWD/tools/landmark-preview.gd" --resolution 1200x1200 -- "$PWD/.shots/landmarks"`
to verify imported bounds and triangle counts and render the contact sheets.
The mine pack goes in `models/objects/`. The scatter GLBs go
in `models/clutter/` and its six rows belong in `scenery-models.csv` once. Preserve existing sidecars.
Use compressed mipmapped textures with normal-map import for normals. The 256 px sets need no smaller
copy. Run the per-app imports, the scenery tests and both `*-landmarks` smoke scenarios. Check entrance
clearance, wall gaps, rotations and the light graphics setting. The editor offers named models directly.
The generator chooses the base rows only, preserving their weights. See ADR-571.

#### Woodland, treeline and wetland obstacles

Run `python tools/habitat_obstacles.py .shots/habitat` with NumPy and Pillow. Use
`--family woodland`, `treeline`, `marsh`, `backwater` or `tidal` for one group.
The [fit sheet](../../tools/obstacle-fit.csv) records the source dimensions in cells at catalogue
scale, base elevation, blocked cells, travel size and authoring limits. Keep the more restrictive
intake cap when the fitted silhouette changes size bands. Apply the single-cell growth width
limit at placement. The planning column remains advisory. Run the
[geometry audit](geometry.md#authoring-limits) against the actual placement after fitting.

- Shape fruiting bodies at different stages, break wood along its grain and anchor roots and
  ferns in the bed. Set the lean, branch spacing and exposed rock separately for each grove.
- Keep land plants seated on the terrain. For waterline placements, fit the submerged and
  exposed parts independently about zero. Leave gaps between reeds, roots, broken masonry
  and eroded banks for the map water. The four wetland plantings built by `terrain_edges.py`
  use these same recipes.
- Copy GLBs and textures to `models/nature/`, preserving the existing import sidecars. Keep the
  three Bald Cypress surfaces in backwater, bark and foliage order for Moss Matriarch.
  Keep the separate [timber finish](#tree-rock-and-timber-finishes) on Chopping Block, Leaf Fence and Timber Stack.
  Run `tools/model-textures.py` for the light maps and the Cotton Grass Hummock light mesh.
- Keep the `copse`, `agaric` and `estuary` sheets aligned across colour, normal and packed
  occlusion, roughness and metallic maps. Preserve the 0.38 leaf cutoff and at least five
  texels of margin per quadrant at 256 px. Run `python tools/test_habitat_obstacles.py` and
  `python tools/test_model_parts.py`, rebuild [both geometry switches](geometry.md), then
  compare the [86 examples and six camera sites](../papers/woodland-wetlands/README.md)
  (ADR-783).

#### Dry vegetation, animal remains and outcrops

Use the [fitted obstacle build](#woodland-treeline-and-wetland-obstacles) with
`--family scrub`, `cactus`, `bones`, `sapling`, `outcrop` or `tor` (ADR-787).
The [125 comparisons](../papers/scrub-remains-rocks/README.md) include all six families.
Use the lower of the original intake limit on the fit sheet and the current audited cap.

- Give dry plants a wind direction, vary shoot ages and seat their root collars. Keep the
  grooves, wax and scars on `dryland_plants` and the cutout sprays on `scrub_sprays`.
- Keep the nine animal remains in the terrain-selected bones pool. Offset ribs and horns
  against the ground. The deer scrape uses solid folded leaves so the woodland assembly
  remains a single surface. The bones and sapling bank use `copse`.
- Project fractures, gravel, bedding and mineral faces into separate quadrants on `strata`.
  Granite Erratic, Fallen Basalt, Moss Basin and Mossy Twins keep their declared stone slot
  and catalogue textures. Keep Obsidian Scree and Riven Tor opaque for their alternate
  finishes. Preserve both mesh files for Roped Lava and Sea Cobbles.
- Keep the original basalt pipes, tilted slate, chalk scree and ochre hoodoos images for
  the whole-image stone bindings in `stone_scenery.py`. Landscape Remnants uses the light
  sandstone steps albedo. Check live references before retiring any image.
- Rebuild [obstacle levels](geometry.md) with an explicit list including Trapped Tumbleweeds.
  Hold cutout foliage fixed and check both reductions against all three headings at each
  switch. Run the habitat, material pipeline and model parts tests before publishing.

#### Blighted scenery, burial grounds and trees

The [147 comparisons](../papers/blight-graves-groves/README.md) cover six non-interactive families
(ADR-788). Keep the catalogue keys, occupied cells, terrain choices and placement scales. Check the
intake cap again after fitting. The quarter-cell comparison remains advisory.

- Use the [fitted obstacle build](#woodland-treeline-and-wetland-obstacles) with `--family blight`,
  `graves` or `fallen`. Keep the `blight` and `sepulchre` relief sheets separate. The latter uses
  the metallic channel for corroded fittings. Fallen timber uses the woodland sheets. The last
  quadrant of `blight_sprays` holds silk and torn shrouds. Preserve its 0.38 cutout and the separate
  Stillwater and Ghostfire surfaces on Drowned Font and Watchfire Fence.
- For the [82 fitted trees and shrubs](../../tools/grove-fit.csv), set `MESHOPTIMIZER` to the same
  library as the [level builder](geometry.md). Run nature intake on the original packs with NumPy,
  SciPy and Pillow. Stage changes to catalogue-bound models with `material-build.py`. The fitted
  dimensions in cells include placement scale. Keep the trunk foot fixed and bend wood and leaf
  bases together. Keep the 0.39 foliage threshold. Dead trees use the broken trunk and root
  recipes in `snag_trees.py` with their existing bark slots. Check exposed tips against the
  [dead tree edge collapses](geometry.md#regenerate-the-catalog-buffers) after shape edits.
- Rebuild the texture sets and import each app. Bake obstacle, tree, shrub and dead tree levels
  by model key. Follow the [reviewed canopy profiles](geometry.md#regenerate-the-catalog-buffers)
  for living trees and shrubs. Check the three conifers and their alternate finishes in wind.
  Retain the three-heading checks at both switches.
  Run `test_grove_models.py`, `test_habitat_obstacles.py` and the material tests.

#### Relics, shorelines and village scenery

The [93 fitted props](../../tools/weathering-fit.csv) include relics, shore debris, rural equipment,
rocks, mineral beds, buttes, large remains, houses and mills (ADR-789). Use the same Python packages
and `MESHOPTIMIZER` as for trees. The fit table records the input SHA-256, local bounds, dimensions
in cells at placement scale, projected size and the budgets used for authoring. The cell budget
guides reduction only. Recheck the intake cap after fitting, as the projected silhouette can change.
See the [camera comparisons and final measurements](../papers/relics-shores-hamlets/README.md).

1. Prepare a flat source folder of the listed GLBs from a Git LFS checkout of `04030321`.
   Take the eleven `scenery_` files from `models/scenery` and the others from `models/nature`.
   For `obstacle_caravan_cart` and `obstacle_dry_well` use the converted GLBs from that revision's
   `python tools/material-build.py --packs <packs> --stage <new-directory>` with the original packs.
   The converted geometry matches that revision but its source hashes reflect the pack inputs.
2. In the current checkout run `python tools/weathered_props.py <source> <output>`. To limit the
   build, repeat `--family` with `relic`, `shore`, `rural`, `rock`, `butte`, `beast` or `house`.
   The [masonry and boat recipes](../../tools/tidal_relics.py) use the existing sepulchre and
   estuary sheets. Keep the ivy and reed masks, stagnant water and shed carapace silk separate.
   Other models keep their own material slots. The loom groups adjacent threads of matching dye.
   Keep mineral inclusions seated in their host rocks and leave whole blades on the river stones.
3. Use the existing vehicle and fishing assemblies for interchangeable parts. They apply the
   same finish after fitting. Apply road dust in chassis coordinates so swapping cargo leaves
   the gear unchanged. Stage the two catalogue conversions through the material build. Do not
   run the finish twice on an installed model.
4. Install each mesh in its original folder. Check the texture sets and import each app. Follow
   the [catalogue geometry workflow](geometry.md#regenerate-the-catalog-buffers) for the obstacle
   and scenery groups. Iron Nodules and Salt Ridge use the obstacle group despite their scenery
   paths. Include Rust Arch and the large boulder explicitly. Check both switches at all three
   headings. Run `test_weathered_props.py`, the model parts and material tests and the geometry audit.

#### Hamlet scale

Compare domestic roofs with town walls and nearby mature trees at travel zoom (ADR-811, ADR-812).
Use the [catalogue](../../src/Core/data/scenery-models.csv) for the individual fits and update the
[fitted source records](../../tools/weathering-fit.csv) for weathered models. Use the pack outline rule
for blocked cells. Eaves may overhang the base. Keep the hamlet turn within 15° even on a one-cell hut.

Apply the living tree multiplier of 1.10 to all three dimensions after the shared fit and growth.
SceneryArtModel.TreeGrowth covers the tree role and separately authored tree obstacles, including
orchard trees. Leave deadwood, shrubs and mixed rock or building scenes at their own fit. Check
trunks, roots and fences at maximum variation. Crowns may overhang. Compare the
[game camera views](../papers/scenery-generation-review/index.html) with the geometry audit.

The eight workshops at 0.97458 use up to 6° of turn and 4% size variation to keep the yard inside
two by two cells. The Sylvan village uses 0.92575 and the normal hamlet variation in three by
three cells. Check their swept bounds with `test_model_parts.py` and compare the
[in-game views](../papers/scenery-scale/maps.html) before changing masks. A mask change affects
existing maps and can change which random placement pass takes the piece.

#### Landscapes and faction workshops

The [92 decorative models](../papers/landscape-workshops/levels.csv) use the existing catalogue
entries, texture sets, occupancy and rotation clearance (ADR-791). Read the fitted dimensions
and limits before editing. Check both the generator's assembly limit and the projected intake
band. Use an empty staging directory for the following commands.

```text
python tools/terrain_edges.py <stage>
python tools/landscape_details.py <stage> --family delve
python tools/landscape_details.py <stage> --family woodlot
python tools/industrial_parts.py <stage>
python tools/faction_villages.py <stage>
```

Keep flood roots and submerged supports below the waterline. The four plantings and the deer
scrape use the fitted habitat exporter. Underground supports and forest floor habitats include
their own ground contact. Keep the workshop and village equipment local to those assemblies.
The common faction profile and canopy are also used by interactive sites.

Copy the GLBs to `models/nature/` and preserve their import sidecars. Reimport and regenerate
the obstacle levels with the [geometry tools](geometry.md). Fieldwork and Understory have
four texture regions. Pin shared boundaries and reject any reduced face that crosses regions,
including on a silhouette retry. Leave the continuous basalt and chalk projections free to tile.
Check the full and reduced surfaces and review both switches from three headings.
Run `python -m unittest test_model_parts test_habitat_obstacles test_geometry_levels test_geometry_locality`
from `tools/` with `MESHOPTIMIZER` set. See the [camera comparisons](../papers/landscape-workshops/README.md).

#### Springs, vents, ice and abandoned workings

Run `python tools/landmarks.py .shots/weathered --weathered` with NumPy, Pillow and SciPy.
The [52 model keys and occupied cells](../papers/scenery-review-2026-12-26/brief.csv) include
the large Ember caldera. Its regular `landscapes.py` build uses the same recipe. Copy the GLBs
and their textures into `models/scenery/`. Keep the existing catalogue rows and import sidecars.
Use `res://shared/models/nature_tiers.gd` for the shared geometry import and regenerate the
256 px copies with `tools/model-textures.py` (ADR-782).

- Fit the banks of Cold Spring, Frost Hollow and Sealed Spring with the [level water](#ponds-lakes-and-mires)
  rules. Keep the flowers, foliage and fruit on curved, double-sided cutouts with a 0.34 threshold.
- Separate ash, fractured stone, charred wood and melt. Only the five active volcanic models
  use the 256 px emission mask. Its glow stays within the lower right atlas quadrant.
- Use separate ice and quartz colours with shared normal and roughness detail. Leave gaps
  between plates and vary the tilt and exposed faces of crystal clusters.
- Align wood grain to the beams and sleepers and leave wheel flanges, rope and rails legible.
  Keep the abandoned workings separate from mines the player can visit.

Each family shares 1024 px colour, normal and packed occlusion, roughness and metallic maps.
Run `python tools/test_weathered_landmarks.py`, then rebuild the [catalogue levels](geometry.md#regenerate-the-catalog-buffers)
with the explicit model list. Keep each triangle inside its atlas quadrant at both reductions
and protect the cutouts. Compare [travel and close views](../papers/scenery-review-2026-12-26/README.md#reworked-landmarks)
on uneven ground as well as the three silhouettes at 160 and 50 px.

#### Eroded landforms and standing stones

Keep the blocked cells, saved keys, rotations and reflected placements of these 133 scenery
choices (ADR-781). Build into separate staging folders and keep the existing import sidecars.

- Run `python tools/landscapes.py .shots/drifts --drifts` for 62 rows sharing ten fissures, two crater
  basins, two dune ridges and ten mounds. Keep enough rock under the fissure bed and soil under
  the basin and dune saddles for rolling terrain. `SceneryFit.Bed` adjusts their elevation to the
  local slope while preserving horizontal coordinates. Each half of a diagonal fissure stays in its own cell.
- Run `python tools/landmarks.py .shots/megaliths --megaliths` for 24 boulder, henge, arch and
  related stone meshes serving 71 placements. Keep splits, leaning stones, chipped lintels and apron
  rubble distinct at travel zoom. Check regional material swaps in `TerrainArt` and `ScreeArt`.

The `drift_*` atlas holds soil, rock, surface deposits and a recessed channel. Only the three
volcanic fissures use `TerrainArt.FissureEmission`, a 256 px mask for the lower right quadrant.
Keep the caldera's separate mask. Share normal and occlusion/roughness maps within each atlas
family. Refresh the 256 px copies of the 1024 px maps with `tools/model-textures.py`.
Run `python tools/test_crag_landscapes.py` and check both [distance switches](geometry.md#regenerate-the-catalog-buffers).
Keep triangles within a single atlas quadrant at every level. Compare the same placements on
lava, grass, snow and sand from the game camera.

#### Mountains and ruins

Run `python tools/landscapes.py .shots/crags --crags` to build 19 mountain ranges, 12 cave
formations, two ice ridges, seven ruins and one repeatable wall (ADR-779). Compare the 171 rows
in the staging CSV with the existing catalogue. Keep the saved keys, footprints and the rotations
and reflections in `TerrainArt`. The separate named landmarks have their own generators.

- Break mountain slopes into folded rock, gullies and talus. Vary the strike and spacing of
  cave pillars and ice fractures. At travel zoom the mountain peaks retain 52% of their authored
  height, including on snow. Keep the lower foothills and shrubs visible at the edges.
- Offset masonry courses, chip exposed edges and leave collapsed rafters and rubble in the breaches.
  The wall uses one segment per occupied cell. Extend its local length to √2 cells on diagonals.
- Copy the GLBs and `textures/crag_*.png` into `models/scenery/`. The upper atlas quadrants
  hold loose ground and rock, the lower two weathering and timber. Ten albedos cover eight
  regions and two crystal finishes. All share normal and ORM maps. Keep one opaque surface,
  mipmaps and the `nature_tiers.gd` import script. Run `tools/model-textures.py` for the
  256 px copies of the 1024 px maps.
- Import the apps and [rebuild the scenery LODs](geometry.md#regenerate-the-catalog-buffers).
  Retain material boundaries through both switches. Inspect the ridge line on snow, cave openings,
  fallen towers and the joins along both wall diagonals from the game camera.

#### Ponds, lakes and mires

Run `python tools/landscapes.py .shots/pools --pools` to stage the 28 models, twelve shared 1024 px
maps and 48 matching catalogue rows (ADR-778, ADR-785). Copy the GLBs and textures into `models/scenery/`.
Keep the existing variant rows, including the mirrored and rotated finishes in `TerrainArt`.
The partial CSV is for comparison only. Preserve the [tier importer](#nature-texture-tiers)
and run `python tools/model-textures.py` for the light set.

- Use one opaque surface per mesh. The top quarter of the atlas tints stones and plants, the next
  quarter covers the gravel bank and the lower half carries the water or ice. Align the eight biome
  albedos with the `pool` normal and ORM strips. Use the `pool_ice` pair for frozen surfaces, including
  the medium lake that shares its geometry with open water. Preserve 16 px gutters at full size and
  four at 256 px. Generate mipmaps.
- `pool_landscapes.py` clips both sides of the shoreline from the same field inside the blocked cells.
  The water extends under the bank. Local Y = 0 marks the ground on a level map. The lower bank
  reaches 0.38 cells below it. `SceneryModel.Place` samples the terrain across the occupied cells
  and keeps the lower edge buried when the ground rises.
- Import each app and [rebuild the scenery LODs](geometry.md#regenerate-the-catalog-buffers).
  Retain the water plane and bank contact vertices. Check the texture seams and both switches
  from three angles. Inspect a grass lake, a swamp mire and a snow pond in the game camera.

#### Tree, rock and timber finishes

Stage these [55 scenery finishes](../papers/scenery-materials/README.md) outside `src` with NumPy,
Pillow and SciPy (ADR-785). Keep the original UVs, local origins and surface order on every mesh.

- `python tools/tree_finishes.py --stage .shots/trees` produces 13 sets of 1024 px bark maps and
  512 px crowns. Keep the source leaf and needle images for their exact cutout masks. Install the
  textures and eleven staged GLBs under `models/nature/`. Norway maple and pedunculate oak use
  `material-finishes.csv` and the generated materials in both tiers. Preserve the 0.39 cutoff.
- `python tools/landmark_finishes.py .shots/landmarks` paints 20 albedos and six pairs of normal
  and ORM maps for `models/scenery/textures/`. Of 34 placements on eleven meshes, 29 use these
  finishes and five keep the crag maps. `TerrainArt.ReliefFor` selects the matching pair for
  each colour. Prefetch both maps and bind them together on the placement's material, including
  when the source mesh would otherwise supply a different relief.
- `python tools/timber_finishes.py .shots/timber` stages three GLBs under a shared `timber_relic`
  finish for `models/nature/`. Keep the bark, end grain, leaves and litter in the four original
  quadrants. Keep vertex tint and the same slot order in the full and light sets.

Run `python tools/model-textures.py` and import all three apps. Check foliage coverage with
`tools/leaf-mips.gd` and verify the existing distance buffers. Compare the High and Low finishes
from the game camera. Check the ice fractures, canopy edges and wood grain at both zooms.

#### Forest and fungal landmarks

Run `python tools/landmarks.py .shots/woodland --woodland` to stage the 24 forest and nine fungal
landmarks together (ADR-777). Keep the existing catalogue rows, blocked cells and origin. Each file
contains one mesh. The three variants bound to the shared fungus ring still use `habitats.py`.

- `forest_landmarks.py` places birches, willows, pines, firs and spruces around the existing landmark cues.
  `landmark_broadleaves.py` and `landmark_firs.py` share the tree shapes between stands. The opaque atlas
  combines terrain grain and bark with vertex tint and sky visibility. A second surface uses cutouts from
  the tree library. Preserve the cutout threshold of 0.39 in the source material and mipmap import settings.
- `fungal_landmarks.py` builds attached fruiting bodies and shelves, using one opaque surface and a shared
  colour, normal and roughness atlas set. Use the same light direction on caps and stems as on the substrate.

Copy the GLBs and eight maps into `models/scenery/` and its `textures/` folder. Preserve the
[tier importer](#nature-texture-tiers) and run `python tools/model-textures.py` to produce the 256 px maps.
Import each app, then [regenerate the scenery LODs](geometry.md#regenerate-the-catalog-buffers).
Keep leaf and needle silhouettes at both switches. Check `game-regional-landmarks` and
`editor-regional-landmarks` alongside the landmark preview above.

### Imported nature packs

Set up the [tree fitting dependencies](#blighted-scenery-burial-grounds-and-trees) before importing the full collection.
`python tools/nature-models.py <folder> [--check]` (Python 3.10+) takes the supplied Godot packs, unzipped each into a folder of its own
under `<folder>`, into `models/nature/` (trees, dead trees, shrubs, obstacles, remains, buildings, farmyard props) and `models/clutter/` (walkable
clutter), under this project's names (`tree_<species>`, `deadtree_<name>`, `shrub_<species>`, `obstacle_<name>`, `building_<name>`,
`rural_<name>`, `clutter_<name>`; its `PACKS` table maps a pack's folder to its prefix, `RENAMED` tells apart a name two packs share). It leaves out the
packs' collision hulls, takes the embedded pictures out into the folder's `textures/` (a picture with the same bytes written once) and
gives each a `.import`; it also keeps each pack's notes (its footprint and bounds JSON, its index CSV, its readme) in
`tools/model-packs/<pack>/` (ADR-565). Then list each model in `src/Core/data/scenery-models.csv` (its role, the grounds it suits, two or more, what it
stands for, its facing and weight; an obstacle its own row in `scenery.csv`, a large one its `scale` and its outline as the footprint, a
model made for shallow water its `seat` `waterline`, one a pack made at another size than the rest its own `scale`; stony clutter dresses
`pebbles`, and each ground a clutter piece lists must draw its kind, `GroundClutter.Look`). A pack's ground or theme in a name (`clutter_tundra_`,
`obstacle_cursed-lands_`, `clutter_shallows_`, `obstacle_wasteland_`, `obstacle_blight_`…) is dropped: the catalog lists the grounds, and a `clutter_<terrain>_` file it does not list
is that ground's earlier stony piece. A name an earlier pack's model already has is refused: add the new one to `RENAMED` (`--replace` lets
a changed pack replace its own file). `python tools/scenery-rows.py <spec.csv> [--check]` writes those rows from a spec (`model,kind,name,terrains,facing,scale,seat,dresses,footprint`,
one line a model): an obstacle's footprint is worked out from its pack's outline at its scale (the cells the outline covers two fifths
of, drawn at the scale times `SceneryModels.LargeGrowth`), or given; it refuses a model already listed, one without its GLB, a row id in
use and fewer than two grounds. `--footprints <pack> --scale 0.2` prints a pack's footprints at a scale, to choose one: about 0.32 for
pieces of 2–5 m, 0.2 for 8–14 m; a piece of six cells or more joins the large pieces the filler draws first (ADR-416), so a kind of
big set pieces may need a rarer kind of its own (the butte, ADR-564). Then run `tools/simplify-models.py`, `tools/model-textures.py`
and import the apps (ADR-554). Running it again changes nothing (a model the simplifier made from the pack's file counts as the pack's own); `--check` writes nothing and exits 1
when a model or picture would change.

### Walkable ground cover

The game and editor use the same named meshes for scatter and flower beds at all presets (ADR-623, ADR-786).
Each of the 190 meshes has one opaque surface. On the 160 pieces with source textures, keep UVs and
tints together on surviving corners. New faces use the same material and atlas. The baker samples
the albedo when choosing which small parts to keep. For the other 30, `tools/cover_materials.py` adds texture coordinates after
simplification and balances the vertex tint against nine shared 256 px albedos (ADR-781). Preserve
the grain direction on wood, radial shell ribs and the different roughness of frost, flint and soil.

Use the [cover fitting table](../../tools/cover-fit.csv) for the fitted dimensions, 1440p travel
projection and intake limit of each piece (ADR-790). The `keep` rows use the original bake.
`base` simplifies that bake further. `source` starts with all the source islands to retain small
teeth, leaves or stems. `rings` resamples the profiles from `ground-scatter.py`, while `whorl`,
`blades`, `flowers` and `pads` rebuild specific forms. Keep the original bounds and ground contact.
The target controls the reduction before adding any basal leaves. Measure the finished mesh
with `dotnet run --file tools/geometry-audit.cs -- --review .shots/cover.csv` and check both
`over` and `flag_2` for the cover group. Inspect [the scale comparisons](../papers/ground-cover-geometry/README.md)
when deciding which secondary fragments can merge or disappear.

The pack records the original Low albedo for each surface. On import `models/cover_tiers.gd`
stores that path on the material and clears the image reference. `ClutterModels` loads just the
requested set on private meshes when a map opens. `CoverFinish.For` chooses relief per model so
plants with narrow blades can share a sheet with broad leaves without paying for normal sampling.
Keep the vertex tint, tangents, sway and roughness when binding either set.

| Preset | Colour | Normal maps |
|---|---|---|
| High | 512 px | 512 px on selected surfaces |
| Medium | 256 px | 256 px on the same surfaces |
| Low | Original 256 px | None |

After changing a clutter source, its albedo or a shared gravel binding in `ScreeArt`, refresh the
[texture sets](#model-texture-sets) and run `python tools/ground-cover.py` with NumPy, Pillow and
`MESHOPTIMIZER` set to the same meshoptimizer 1.1 shared library used for the geometry catalog.
Then run `python tools/cover_tiers.py`. This step reuses the native 512 px regional images, reduces
larger alpine and gravel maps and repaints the meadow, woodland and scatter sheets. Store only
additional maps under `models/cover/`. Preserve unique texture import IDs, mipmaps, normal-map
compression and the pack's import script. Verify with `python tools/cover_tiers.py --check`,
`tools/test_cover_*.py` and `ModelTextureFilesTests`. The [preset comparison](../papers/ground-cover-tiers/README.md)
lists the bound images for every mesh.

Run `python tools/ground-cover.py --check --report` to verify the catalogue, the limit of fewer than 1,000
triangles per mesh and the exact bytes of `models/ground_cover.glb` and its nine generated textures. Run `python tools/test_ground_cover.py`
to check image sharing, texture coordinates and tint. Import the pack in both apps and
[rebuild and verify the affected LOD buffers](geometry.md#regenerate-the-catalog-buffers) whenever mesh
attributes change, even if the triangle count stays the same. Check the silhouettes at both switches and
inspect `game-nature` and `editor-nature` at play distance. Check in the pack and its changed buffers together.

## Model simplification
The simplifier's goals guide the first pass. The [geometry check](geometry.md) enforces the final intake
limits independently. Rework the source or author LODs if the error limit prevents a safe reduction.

`python tools/simplify-models.py [--check] [--report] [model…]` (Python 3.10+, gltfpack on the PATH) simplifies, in place, each nature,
clutter and map-object model with more triangles than its size on the map calls for (ADR-563): a goal by what it is (`target`: an
obstacle 8,000 triangles on one cell, 10,000 on two, 12,000 up to four, 16,000 up to nine, 20,000 beyond; a dead tree 8,000, a tree
10,000, a shrub 6,000, a catalog clutter piece 2,000, a map object 8,000), with gltfpack's simplifier held to an error of half a percent
of the model's size (normals, colours and texture coordinates weighed too), so a model whose shape would suffer stops short of its goal
and keeps more. A mesh whose triangles share almost no vertices is tried again across its seams, at the same limit, unless it is clutter.
Left alone: a model with a cut-out (alpha) material, whose leaf cards make a coarser crown when fewer, and the models in `KEPT`. The
limits were set by rendering each model beside its original; check a new pack's models the same way before trusting them: run it with
`--keep .compare/originals` from the repository root (each model it changes is copied there first), then `python tools/compare-models.py --godot <Godot .NET
console exe> [model…]`, which renders each original (left) beside its model (right) close up, in a bare Godot project copied from
`tools/model-compare/`, to `.compare/shots/` and eight to a page to `.compare/sheets/` with their triangle counts. Play-distance smoke
shots hide the losses; thin grass blades, leaf cards, cactus spines, roof tufts and seed heads are the first to go. The goals are soft:
a model whose look suffers keeps its triangles (the owner, ADR-563). A simplified
model keeps in its `asset.extras.simplifiedFrom` the hash of the file it was made from: running it again changes nothing, and
`nature-models.py` takes it for its pack's own. Run it after the intake and before `model-textures.py`; `--check` exits 1 when a model would
change, `--report` also names the models it kept.

## Model texture sets
`python tools/model-textures.py [--check]` (Python 3.10+ with Pillow) builds the two model texture sets (ADR-552).
Full images are at most 1024 px per side. The light set uses at most 256 px under `256/textures/`.
Guards, catalog finishes and [tiered nature imports](asset-pipeline.md#nature-texture-tiers) select images separately.
Other models with at least one large image still need a second GLB in `256/`. It has the same bytes
for external pictures, or embeds the reduced images for a self-contained model.
Normal maps are scaled as vectors and made unit length again, colour with alpha
premultiplied, and a picture a material cuts out by alpha keeps its share of texels over the cut-off. A new light file usually gets its full
file's `.import` settings. [Guard paint](asset-pipeline.md#guard-paint) has separate settings for each use. The full run removes unused light files. Run it after adding or changing a
model, then import the apps; `--check` writes nothing and exits 1 when a set is out of date, and the guard test `ModelTextureFilesTests`
fails then too. Which set is drawn: `ModelTextureSets` (full on High, Medium and both editor presets, light on Low); the ground clutter
uses its [own preset selection](#walkable-ground-cover) (ADR-786).

### Nature texture tiers

For a single-mesh model with external maps in `nature/`, `scenery/` or `clutter/`, set `import_script/path` in the full
`.glb.import` to `res://shared/models/nature_tiers.gd` (ADR-740). Keep the original material
and PNG references in the GLB. The [importer](../../src/Godot/EternalWars.Godot.Assets/models/nature_tiers.gd)
records each surface's texture slots in order as `nature_maps` on the root and clears the imported
texture references. Keep unpainted Stillwater and Ghostfire surfaces in the same order.
The [map loader](../../src/Godot/EternalWars.Godot.Shared/Map/SceneryModels.Nature.cs) reads these
names during prefetch, binds the selected textures on private materials and then applies wind and
other effects. Resolve each slot relative to its GLB's folder, under `textures/` or
`256/textures/`. Preserve both PNG sets, including small images shared by both resolutions.
Keep vertex tint on nature and clutter. Geological scenery keeps its fitted finishes.
Keep the UV2 axle coordinates on both mills and the separate baked ground-cover pack.

The [foliage table](../../src/Godot/EternalWars.Godot.Assets/models/nature_foliage.json)
maps each original obstacle filename to its full and light filenames, in that order (ADR-742).
Keep the full URI in the GLB. The importer stores a pair only when the two filenames differ.
Moss Matriarch shares the alpine larch leaf normal and packed map. Trees use their own names.
Keep distinct 256 px albedos for the 0.38 obstacle and 0.39 tree cutoffs. Reimport affected
GLBs after a table change.
Check the source paths with `tools/model-textures.py --check` and regenerate leaf coverage
with `tools/leaf-mips.gd`. Compare the [texture audit](../papers/asset-reuse-production.md#shared-texture-imports)
before removing any original.

Leave catalog finishes on their own bindings. Keep the paired GLBs for the
[reviewed originals](../../tests/EternalWars.Core.Tests/Domain/SceneryArtTests.cs) Cotton Hummock,
Roped Lava, Sea Cobbles, Clay Scales, Frost Rosette, Halite Crust, Rubble Heath and Split Shale.
Before retiring a duplicate, compare the two GLBs and all imported
material slots, reimport each app and verify both texture sets and every packed LOD.
See the [package and residency checks](../papers/asset-reuse-production.md#nature-geometry).

### Skinned adventure guards

The game and map editor use [189 travel meshes](../../tools/haven/README.md) with the same
rigs as combat. Every creature has a dedicated battle mesh and 2K material sheet.
The map prefetches each remembered creature's GLB and [reviewed index buffers](geometry.md#map-pilot-levels).
Both graphics presets use the same skinned mesh and vertex paint. A missing model keeps the procedural fallback.

[GuardSkin](../../src/Godot/EternalWars.Godot.Shared/Map/GuardSkin.cs) samples the
[idle poses](../../src/Core/EternalWars.Core.Domain/Presentation/CreatureRest.cs) at each creature’s own tempo into 80 frames of
bone transforms per creature type. Keep rest axes aligned and use at most two influences per
vertex. The [map shader](../../src/Godot/EternalWars.Godot.Assets/shaders/map_guard.gdshader)
interpolates the loop with a phase based on position. Guards share region batches, with no
per-tile animation player. Compare silhouettes, glow and foot contact in
`game-adventure-guards-high`, `game-adventure-guards-low` and `editor-adventure-guards`.

### Guard paint

These instructions apply to the retained portrait relief assets. For the live roster use
the [skinned guard workflow](#skinned-adventure-guards).

[Guard generation](../../tools/guards/generate.py) writes one geometry-only `models/creatures/guard_<id>.glb`
per creature, replacing dots with underscores in the mesh name. Keep the single `Paint` slot, the original
UVs and the UV2 motion weights. Edit only the 512 × 512 RGBA portrait under `textures/ui/creatures/`
(ADR-744). [ModelTextureSets.Guard](../../src/Core/EternalWars.Core.Domain/Presentation/ModelTextureSets.cs)
uses the original dotted catalog ID for both world files. Each path keeps its own Godot UID.

| Imp texture under the shared asset root | Pixels | Compression | Mipmaps |
|---|---:|---|---|
| `textures/ui/creatures/icon_creature_inferno.imp.png` | 512 | Lossless | Off |
| `models/creatures/textures/icon_creature_inferno.imp.png` | 512 | High quality VRAM | On |
| `models/creatures/256/textures/icon_creature_inferno.imp.png` | 256 | Lossless | On |

For paint-only edits run `python tools/model-textures.py --guards-only` from the repository root.
The [texture tool](../../tools/model-textures.py) reads the creature catalog, copies the source
bytes to Full and downsamples the portrait with premultiplied alpha for Light. It seeds missing
world import files and preserves existing ones. Keep both generated PNGs and their sidecars in
version control so a fresh clone can import without Python. If the outline or pose changes,
follow the [depth and geometry workflow](../../tools/guards/README.md#regenerate) as well.

Run `python tools/model-textures.py --guards-only --check` for a read-only comparison and
`python tools/test_guard_paint.py` for regeneration tests. Import all three apps. With each app as the Godot project,
run [geometry-index.gd](../../tools/geometry-index.gd) with `-- verify <absolute models/lods directory> guard`.
This checks the portrait, both paints and the shared visible and shadow indices. Run [preview.gd](../../tools/guards/preview.gd)
twice with the Game project and `-- <output directory> idle full` or `idle light`. Use separate output folders.
Check the exported pack for both sets of PNG imports and a single imported scene per creature.

### Deadwood finish

The [deadwood models](../papers/material-closeout.md) each have one geometry-only GLB (ADR-584, ADR-585).
`src/Core/data/material-bindings.csv` lists art variant, resolved mesh, ordered source material,
slot and finish. The imported name is `ew_<slot>`. A variant can change the finish while keeping the
source layout. `material-finishes.csv` lists the map stems, including any used only by overrides.
Use one static opaque part with UV0, normals and vertex colours. Keep green roughness, blue metallic,
normal strength 0.84 and vertex tint. The original does not use red for ambient occlusion.
The converter checks accessor ranges and actual UV coordinates. Each surface needs at least one
triangle with UV area. Inspect grain direction and local stretches in the rendered model as well.

Use Python 3.10+ with the [tree fitting dependencies](#blighted-scenery-burial-grounds-and-trees)
and gltfpack on PATH for over-budget inputs. Use fresh staging directories.
Keep proposed table edits in a separate directory and pass `--catalog <directory>` to stage and apply
so the backup captures the previous tables. Omit it to reproduce the checked-in catalog.

```powershell
python tools/material-build.py --packs $packs --stage .perf/review
python tools/material-build.py --packs $packs --stage .perf/publish --apply .perf/prior
python tools/material-build.py --packs $packs --stage .perf/repeat --check
python tools/nature-models.py $packs --check
python tools/model-textures.py --check
python tools/test_material_pipeline.py
```

Intake normalizes embedded PNGs, applies the usual simplification budget and checks the ordered
surfaces before conversion. GLB extras retain the normalized SHA-1 and the SHA-256 of the input to
conversion. Keep the simplifier's source SHA-1 when present. Generate both finishes and light images
in staging before publication. Review any stale paired GLB separately. The second build must report
zero differences. Restore with `python tools/material-build.py --restore .perf/prior`, then rebuild
and reimport. Restoration refuses to overwrite subsequent edits.

Build and import Game and MapEditor sequentially. In a separate linked and imported copy, run
`./tools/material-probe/run.ps1 -CopyRoot $copy -Godot $godot` to exercise both orders, wind,
preview reuse and light/full/light transitions. The probe also checks mirrored scenery, including
double reflections, shadow meshes and levels of detail. The game exits through its audio director
so the mixer can release playback even with the Dummy driver. ObjectDB and RID leak warnings
fail the probe. It temporarily instruments the copy. Rebuild before
exporting. Launch the standalone release from its output directory with `--verbose --log-file <file>`
at High and Low on each fixture below. Use a fresh process for each. Check the pack against the
current audit with `python tools/material-export.py $pack --audit $audit` and the log flags below.
Each declared finish must load in its own tier, at most once per process. Cover new variants in a fixture.

For the [paired environment trials](../papers/material-waves.md) use the same commands with all converted packs.
Each recipe in `material-finishes.csv` defines the source layout. A dash in both detail columns means
albedo only. Bark keeps its original uncoloured vertices. Canopy and understory require two-sided
masked cards and a 0.39 cutoff in both tiers. The converter works from original packs each time.
Keep the editor closed on the publication tree so it cannot recreate invalid sidecars between writes.
An identical light pair for a newly enrolled model is included in rollback. Verify removal of both
the light GLB and its sidecar. A divergent light model stops publication.

After both imports, rerun `python tools/test_material_pipeline.py` and the texture check.
Compare any changed import settings with the reviewed sidecars, especially normal compression,
mipmaps and UIDs. An incremental scan may still reference retired textures. Reimport affected
scenes in the disposable copy and require clean scans and resource logs before release.

Run `*-materials*,*-material-grove*,*-material-quarry*,*-material-deadwood*` at seed 1. The optional
`hold:Q,6,camera` event keeps the camera key down without opening the quest log. For each of
`materials`, `material-grove`, `material-quarry` and `material-deadwood`, append one
`--full-log $high --light-log $low` pair to the export check. Generate the paired review with
`python tools/material-sheets.py $before $after .shots/review.html` using the two smoke directories.
Add `--deadwood` for the six production trees or `--range` for the five grove camera positions.

After reimport, run the `*-materials*` smoke cases at seed 1 and compare frames 10 and 21. For a slot-only
intake test, generate `python tools/deadwood-stump.py .shots/stump.glb`. In a disposable copy replace
the split ash GLB with this file, reimport both apps sequentially and repeat the cases. Keep staging files
out of the shipping folders. See the [pilot comparison](../papers/master-material-library-plan.md#2-prove-the-binding-path-with-deadwood).
