# Decisions: Presentation · world

**Covers**: Presentation decisions for world.

**Current rules**: [docs/design/presentation.md](../../docs/design/presentation.md), [docs/content/prompts/](../../docs/content/prompts/). The design and technical docs state the rules as they are now; the ADRs below are the reasons and the history. A later ADR can change an earlier one: check the status and the [index](README.md) before relying on one.

| ADR | Title | Status |
|---|---|---|
| [008](#adr-008-homm-inspired-not-a-clone-dark-fantasy-realistic-presentation) | HoMM-inspired, not a clone; dark-fantasy realistic presentation | accepted |
| [022](#adr-022-strategy-camera) | Strategy camera | accepted |
| [095](#adr-095-speed-settings-and-hero-walking-implementation-2026-10-29) | Speed settings and hero walking (implementation, 2026-10-29) | implemented |
| [176](#adr-176-fog-of-war-looks-a-starry-void-or-clouds-opening-as-the-hero-walks-2026-11-11) | Fog of war looks: a starry void or clouds, opening as the hero walks (2026-11-11) | accepted |
| [179](#adr-179-a-rounder-smoother-fog-edge-half-the-stars-coloured-like-real-ones-adr-176-2026-11-11) | A rounder, smoother fog edge; half the stars, coloured like real ones (ADR-176, 2026-11-11) | accepted |
| [183](#adr-183-the-ground-is-one-splat-shaded-mesh-the-tile-grid-is-an-overlay-and-a-setting-adr-011-adr-182-2026-11-13) | The ground is one splat-shaded mesh; the tile grid is an overlay and a setting (ADR-011, ADR-182, 2026-11-13) | implemented |
| [200](#adr-200-terrains-blend-by-height-on-the-adventure-map-adr-183-2026-11-17) | Terrains blend by height on the adventure map (ADR-183, 2026-11-17) | implemented |
| [207](#adr-207-the-ground-is-drawn-in-chunks-editor-strokes-redraw-only-what-they-reach-adr-183-adr-197-2026-11-17) | The ground is drawn in chunks; editor strokes redraw only what they reach (ADR-183, ADR-197, 2026-11-17) | implemented |
| [209](#adr-209-the-ground-is-shown-as-a-smooth-surface-each-tile-drawn-as-2--2-squares-adr-182-adr-207-2026-11-18) | The ground is shown as a smooth surface, each tile drawn as 2 × 2 squares (ADR-182, ADR-207, 2026-11-18) | implemented |
| [210](#adr-210-the-adventure-maps-action-buttons-are-a-3--3-grid-in-a-corner-of-their-own-with-a-spell-book-adr-156-adr-191-adr-204-owner-notes-2026-11-18) | The adventure map's action buttons are a 3 × 3 grid in a corner of their own, with a spell book (ADR-156, ADR-191, ADR-204, owner notes, 2026-11-18) | implemented; partly superseded |
| [212](#adr-212-terrain-borders-blend-over-two-thirds-of-a-tile-a-picture-repeats-every-16-tiles-with-the-repeat-hidden-owner-2026-11-18) | Terrain borders blend over two thirds of a tile; a picture repeats every 16 tiles with the repeat hidden (owner, 2026-11-18) | partly superseded by ADR-415 |
| [240](#adr-240-the-splat-reads-adventure-only-pictures-and-normal-roughness-and-occlusion-maps-owner-adr-183-2026-11-19) | The splat reads adventure-only pictures and normal, roughness and occlusion maps (owner, ADR-183, 2026-11-19) | implemented; strengths superseded by ADR-473 |
| [244](#adr-244-ground-textures-each-terrain-its-own-saturated-colour-and-structure-at-a-30-m-scale-the-mood-comes-from-light-and-grading-owner-adr-183-2026-11-20) | Ground textures: each terrain its own saturated colour and structure, at a 30 m scale; the mood comes from light and grading (owner, ADR-183, 2026-11-20) | accepted; partly superseded by ADR-415, ADR-458 |
| [415](#adr-415-a-terrain-picture-repeats-every-8-tiles-on-the-adventure-map-owner-adr-212-adr-244-2026-11-29) | A terrain picture repeats every 8 tiles on the adventure map (owner, ADR-212, ADR-244, 2026-11-29) | implemented; prompt scale superseded by ADR-458 |
| [426](#adr-426-road-river-and-environment-prompts-as-one-ready-block-a-strip-a-model-or-a-material-owner-adr-249-2026-11-29) | Road, river and environment prompts as one ready block a strip, a model or a material (owner, ADR-249, 2026-11-29) | accepted |
| [428](#adr-428-roads-and-rivers-as-textured-strips-along-their-links-with-an-optional-round-joint-over-bends-forks-and-ends-owner-adr-245-adr-426-2026-11-29) | Roads and rivers as textured strips along their links, with an optional round joint over bends, forks and ends (owner, ADR-245, ADR-426, 2026-11-29) | implemented, superseded in part by ADR-854 |
| [430](#adr-430-each-ground-tile-is-drawn-as-3--3-squares-owner-adr-209-2026-11-29) | Each ground tile is drawn as 3 × 3 squares (owner, ADR-209, 2026-11-29) | implemented, superseded in part by ADR-849 |
| [458](#adr-458-ground-textures-painted-as-120-m-of-ground-the-surface-only-no-scattered-flowers-leaves-or-stones-owner-adr-244-adr-415-adr-441-2026-11-30) | Ground textures painted as 120 m of ground, the surface only: no scattered flowers, leaves or stones (owner, ADR-244, ADR-415, ADR-441, 2026-11-30) | accepted; battlefield scale superseded by ADR-473 |
| [473](#adr-473-the-owners-v2-terrain-textures-on-the-map-and-the-battlefield-1024-px-shown-as-painted-tundra-stone-circles-and-coal-mine-owner-adr-240-adr-458-2026-12-03) | The owner's v2 terrain textures on the map and the battlefield, 1024 px, shown as painted; tundra, stone circles and coal mine (owner, ADR-240, ADR-458, 2026-12-03) | implemented |
| [482](#adr-482-roads-as-smooth-curves-round-turns-a-slight-twist-on-straight-stretches-owner-adr-428-2026-12-05) | Roads as smooth curves: round turns, a slight twist on straight stretches (owner, ADR-428, 2026-12-05) | implemented |
| [485](#adr-485-eased-hero-walking-and-a-gliding-camera-owner-adr-022-adr-095-2026-12-05) | Eased hero walking and a gliding camera (owner, ADR-022, ADR-095, 2026-12-05) | implemented |
| [486](#adr-486-event-driven-audio-effects-music-by-screen-ambient-beds-by-the-ground-five-volumes-stand-in-sounds-made-in-code-owner-2026-12-05) | Event-driven audio: effects, music by screen, ambient beds by the ground, five volumes; stand-in sounds made in code (owner, 2026-12-05) | implemented |
| [487](#adr-487-visual-effects-spell-bursts-by-school-pickup-sparkles-walking-dust-chimney-smoke-dusk-fireflies-owner-adr-484-2026-12-05) | Visual effects: spell bursts by school, pickup sparkles, walking dust, chimney smoke, dusk fireflies (owner, ADR-484, 2026-12-05) | implemented |
| [488](#adr-488-the-maps-atmosphere-ambient-occlusion-valley-mist-a-colour-grade-by-the-ground-bloom-for-glows-cloud-shadows-an-atmosphere-setting-owner-2026-12-05) | The map's atmosphere: ambient occlusion, valley mist, a colour grade by the ground, bloom for glows, cloud shadows; an Atmosphere setting (owner, 2026-12-05) | implemented |
| [489](#adr-489-a-living-world-and-the-weeks-light-wind-sway-lapping-water-circling-birds-flapping-banners-dawn-on-day-1-dusk-on-day-7-owner-2026-12-05) | A living world and the week's light: wind sway, lapping water, circling birds, flapping banners; dawn on day 1, dusk on day 7 (owner, 2026-12-05) | implemented |
| [572](#adr-572-road-surfaces-and-map-startup-2026-12-14) | Road surfaces and map startup (2026-12-14) | implemented |
| [573](#adr-573-rolling-ground-and-shorelines-2026-12-14) | Rolling ground and shorelines (2026-12-14) | implemented |
| [574](#adr-574-zone-atmospheres-2026-12-14) | Zone atmospheres (2026-12-14) | implemented |
| [580](#adr-580-water-by-shoreline-2026-12-15) | Water by shoreline (2026-12-15) | implemented |
| [581](#adr-581-hero-route-wisps-and-floating-signs-2026-12-16) | Hero route wisps and floating signs (2026-12-16) | implemented |
| [582](#adr-582-adventure-map-readability-2026-12-16) | Adventure map readability (2026-12-16) | accepted |
| [583](#adr-583-adventure-map-contrast-and-silhouettes-2026-12-17) | Adventure map contrast and silhouettes (2026-12-17) | implemented |
| [589](#adr-589-land-colour-patches-2026-12-17) | Land colour patches (2026-12-17) | implemented |
| [591](#adr-591-land-patterns-2026-12-17) | Land patterns (2026-12-17) | implemented |
| [595](#adr-595-hero-selection-by-faction-2026-12-17) | Hero selection by faction (2026-12-17) | implemented |
| [598](#adr-598-curved-rivers-and-visible-currents-2026-12-17) | Curved rivers and visible currents (2026-12-17) | implemented |
| [600](#adr-600-shaped-roadbeds-and-regional-wear-2026-12-17) | Shaped roadbeds and regional wear (2026-12-17) | implemented |
| [609](#adr-609-terrain-relief-and-rock-formations-2026-12-18) | Terrain relief and rock formations (2026-12-18) | implemented |
| [610](#adr-610-selectable-map-edges-2026-12-18) | Selectable map edges (2026-12-18) | implemented |
| [612](#adr-612-meshed-map-cliffs-2026-12-18) | Meshed map cliffs (2026-12-18) | implemented |
| [613](#adr-613-single-cliff-face-2026-12-18) | Single cliff face (2026-12-18) | implemented |
| [614](#adr-614-water-detail-and-sparse-bridges-2026-12-18) | Water detail and sparse bridges (2026-12-18) | implemented |
| [616](#adr-616-volumetric-edge-mist-2026-12-18) | Volumetric edge mist (2026-12-18) | implemented |
| [617](#adr-617-rolling-clouds-and-fractured-cliffs-2026-12-18) | Rolling clouds and fractured cliffs (2026-12-18) | implemented |
| [619](#adr-619-cloud-heights-and-edge-falloff-2026-12-18) | Cloud heights and edge falloff (2026-12-18) | implemented |
| [620](#adr-620-foreground-cliff-wisps-2026-12-18) | Foreground cliff wisps (2026-12-18) | implemented |
| [621](#adr-621-skylight-and-aerial-perspective-2026-12-18) | Skylight and aerial perspective (2026-12-18) | implemented |
| [622](#adr-622-weathered-cliff-faces-2026-12-18) | Weathered cliff faces (2026-12-18) | implemented |
| [623](#adr-623-walkable-ground-cover-2026-12-18) | Walkable ground cover (2026-12-18) | implemented, albedo bake for textured meshes superseded by ADR-775 |
| [624](#adr-624-forest-edges-and-foothills-2026-12-18) | Forest edges and foothills (2026-12-18) | implemented |
| [625](#adr-625-plant-communities-and-terrain-detail-2026-12-18) | Plant communities and terrain detail (2026-12-18) | implemented |
| [626](#adr-626-flat-beaches-and-outer-banks-2026-12-18) | Flat beaches and outer banks (2026-12-18) | implemented |
| [629](#adr-629-matte-ground-and-peat-channels-2026-12-18) | Matte ground and peat channels (2026-12-18) | implemented |
| [630](#adr-630-terrain-at-the-cliff-rim-2026-12-18) | Terrain at the cliff rim (2026-12-18) | implemented |
| [632](#adr-632-roadside-details-and-entrance-paths-2026-12-18) | Roadside details and entrance paths (2026-12-18) | implemented |
| [634](#adr-634-river-drops-and-sheltered-water-2026-12-18) | River drops and sheltered water (2026-12-18) | implemented |
| [636](#adr-636-parchment-clouds-and-remembered-land-2026-12-18) | Parchment, clouds and remembered land (2026-12-18) | implemented; the hover card's day superseded by ADR-755 |
| [641](#adr-641-spatial-environmental-audio-2026-12-18) | Spatial environmental audio (2026-12-18) | implemented |
| [646](#adr-646-connected-river-flow-2026-12-19) | Connected river flow (2026-12-19) | implemented |
| [659](#adr-659-local-weather-and-water-reflections-2026-12-19) | Local weather and water reflections (2026-12-19) | implemented |
| [662](#adr-662-geology-occlusion-and-landscape-checks-2026-12-19) | Geology, occlusion and landscape checks (2026-12-19) | implemented |
| [667](#adr-667-landscape-history-and-site-motion-2026-12-19) | Landscape history and site motion (2026-12-19) | implemented |
| [669](#adr-669-road-crossings-and-known-settlements-2026-12-19) | Road crossings and known settlements (2026-12-19) | implemented |
| [775](#adr-775-shared-textures-for-walkable-ground-cover-2026-12-26) | Shared textures for walkable ground cover (2026-12-26) | implemented, fixed texture size superseded by ADR-786 |
| [777](#adr-777-natural-forest-and-fungal-landmarks-2026-12-26) | Natural forest and fungal landmarks (2026-12-26) | implemented |
| [778](#adr-778-natural-shorelines-on-ponds-lakes-and-mires-2026-12-26) | Natural shorelines on ponds, lakes and mires (2026-12-26) | implemented |
| [779](#adr-779-geological-ridges-and-weathered-ruins-2026-12-26) | Geological ridges and weathered ruins (2026-12-26) | implemented |
| [781](#adr-781-eroded-landforms-megaliths-and-ground-cover-finishes-2026-12-26) | Eroded landforms, megaliths and ground cover finishes (2026-12-26) | implemented |
| [782](#adr-782-distinct-materials-for-springs-volcanic-vents-ice-and-abandoned-workings-2026-12-26) | Distinct materials for springs, volcanic vents, ice and abandoned workings (2026-12-26) | implemented |
| [783](#adr-783-natural-woodland-treeline-and-wetland-obstacles-2026-12-27) | Natural woodland, treeline and wetland obstacles (2026-12-27) | implemented |
| [785](#adr-785-surface-detail-for-pools-trees-rock-and-timber-2026-12-27) | Surface detail for pools, trees, rock and timber (2026-12-27) | implemented |
| [786](#adr-786-adaptive-textures-for-walkable-ground-cover-2026-12-27) | Adaptive textures for walkable ground cover (2026-12-27) | implemented |
| [787](#adr-787-fitted-dry-vegetation-animal-remains-and-fractured-outcrops-2026-12-27) | Fitted dry vegetation, animal remains and fractured outcrops (2026-12-27) | implemented |
| [788](#adr-788-blighted-landscapes-burial-grounds-and-fitted-tree-crowns-2026-12-27) | Blighted landscapes, burial grounds and fitted tree crowns (2026-12-27) | implemented |
| [789](#adr-789-weathered-relics-shorelines-settlements-and-large-remains-2026-12-27) | Weathered relics, shorelines, settlements and large remains (2026-12-27) | implemented |
| [790](#adr-790-travel-geometry-for-walkable-ground-cover-2026-12-27) | Travel geometry for walkable ground cover (2026-12-27) | implemented |
| [791](#adr-791-landscape-details-and-faction-trades-at-travel-zoom-2026-12-27) | Landscape details and faction trades at travel zoom (2026-12-27) | implemented |
| [792](#adr-792-regional-scenery-on-existing-adventure-map-footprints-2026-12-27) | Regional scenery on existing adventure map footprints (2026-12-27) | implemented |
| [793](#adr-793-distinct-scenery-on-ice-stone-circles-coal-lava-and-beaches-2026-12-27) | Distinct scenery on ice, stone circles, coal, lava and beaches (2026-12-27) | implemented |
| [797](#adr-797-terrain-deposits-and-seasonal-farm-plots-2026-12-27) | Terrain deposits and seasonal farm plots (2026-12-27) | implemented |
| [798](#adr-798-materials-and-ground-contact-for-loose-resources-and-treasure-2026-12-27) | Materials and ground contact for loose resources and treasure (2026-12-27) | implemented |
| [800](#adr-800-gothic-ironwork-for-removable-guards-and-prisons-2026-12-27) | Gothic ironwork for removable guards and prisons (2026-12-27) | implemented; guard silhouettes superseded by ADR-823 |
| [819](#adr-819-skinned-adventure-guards-with-shared-idle-motion-2026-12-28) | Skinned adventure guards with shared idle motion (2026-12-28) | implemented, shared battle and travel mesh superseded by ADR-824 |
| [823](#adr-823-one-cell-towers-for-removable-guards-2026-12-28) | One-cell towers for removable guards (2026-12-28) | implemented |
| [852](#adr-852-mounted-faction-heroes-on-the-map-and-in-battle-2026-12-30) | Mounted faction heroes on the map and in battle (2026-12-30) | implemented, superseded in part by ADR-855 |
| [855](#adr-855-animate-mounted-heroes-and-add-intermediate-map-detail-2026-12-30) | Animate mounted heroes and add intermediate map detail (2026-12-30) | implemented |

### ADR-008: HoMM-inspired, not a clone; dark-fantasy realistic presentation
**Status**: accepted (2026-10-15)
We keep HoMM3's loop and structure but take deliberate departures, logged in [departures.md](../../docs/design/departures.md).
Art: realistic lighting and PBR materials, dark and grim atmosphere, recognisable nods to the
original. Modes in priority order: single-player vs AI, hot-seat, story campaign. Online multiplayer is
out of scope (LAN multiplayer added by ADR-088, ADR-098).

### ADR-022: Strategy camera
**Status**: accepted (2026-10-15)
Tilt 15–30° from vertical, coupled to zoom (zoomed in = 30°, zoomed out = 15°); rotation limited to ±45°
around the vertical axis, so the map never appears upside down and art can assume a "south-ish"
viewing direction; zoom and pan. Implemented in `StrategyCamera` (Godot.Shared), verified in Godot by the Phase 0 spike (ADR-043).

### ADR-095: Speed settings and hero walking (implementation, 2026-10-29)
**Status**: implemented (2026-10-29). Carries out ADR-090's speed settings (UI-1). Choices made here are marked *(choice)*.

- **Settings**: `SpeedSettings` (core, `Settings`): own heroes, computer heroes, "show computer heroes" and battle animations, each **slow,
  normal, fast or instant** (`AnimationSpeed`; 0.5×, 1×, 2×, no animation *(choice)*). "Own heroes" means every human player's heroes (hot-seat
  included); "don't show" is the computer heroes' fifth choice. Defaults: normal everywhere, computer heroes shown *(choice)*.
- **The file**: `SettingsFile` (Core.Data) keeps them in `settings.json` in the user data folder (`{"speed": {...}}`, room for later settings);
  a missing or broken file, or a missing value, gives the default. `--settings=<file>` uses another file (the smoke scenarios start from the
  defaults). Not in saves; no rule reads them.
- **Screen**: three rows under the save list and auto combat in the game menu (F10); a change applies at once and is written to the file.
- **Hero walking**: a step is 0.15 s at normal speed, as before, now with a small hop of the placeholder capsule. A computer hero's step is
  shown only when computer heroes are shown and the viewer sees one end of the step; otherwise it happens at once.
- **Computer turns**: the AI still plays a whole turn in one go. The hero views play the steps back one hero after another on one clock
  (`MapViewContext.Schedule`, advanced by the world view's frame time, so Movie Maker runs keep step). While computer steps are shown, the game
  app holds the AI, the next human turn, the input and the turn clock, and the camera follows each computer hero the viewer can see when it
  starts to walk; the map turns to the next human player when the playback ends.
- **Battles**: `BattleView3D.Speed` scales the animation queue; instant applies each step at once, like quick combat.
- Tests: `SettingsFileTests` (round trip, broken and missing files, partial files, step lengths). Smoke: `game-speed-settings` (the menu sets
  "Your heroes" to Slow, then the hero walks a route); the `game-auto-combat` clicks moved with the taller menu; `smoke-godot.ps1 -Only`
  runs some scenarios.

### ADR-176: Fog of war looks: a starry void or clouds, opening as the hero walks (2026-11-11)
**Status**: accepted and implemented (2026-11-11), the owner's request with reference shots of a starry fog; builds ADR-099's smooth fog. Outer boundary superseded by ADR-610.
- **Two looks, a setting on this computer** (`InterfaceSettings.Fog`, menu "Settings" → "Fog of war"; the settings file's `interface.fog`):
  **Dark** (the default *(owner's choice)*), a starry void: the map floats in space; **Clouds**, thick drifting clouds. Both hide exactly
  what the rules hide; **Clouds are opaque** like the void *(owner's choice: not see-through)*. Explored tiles out of sight (refog mode)
  are veiled: dimmed under the void, a thin haze under the clouds. The editor shows no fog.
- **Technique: a full-screen pass, not a mesh over the tiles** (`FogView`, `shaders/fog_of_war.gdshader`). Each pixel reads the depth
  buffer, finds where it stands on the map and reads a fog mask there (one texel a tile, with a hidden border). So an object at the edge
  shows the part that stands on explored ground and the rest dissolves (ADR-099); pixels with nothing behind them use the ground plane.
  The mask is blurred and read through a slowly moving noise warp of about a tile, so the edge wanders and never shows the grid; an edge
  between an explored and an unexplored tile fades over about 1.3 tiles in both looks *(owner's choice)*. The map's own edge melts into
  the void the same way.
- **The animation is real 3D parallax, not a scrolling picture**: three star layers and a nebula lie on planes 40 to 160 units below the
  map, so they shift against the land as the camera pans, turns and zooms; the nebula drifts, the stars twinkle. The void is mostly
  truly black: sparse stars, about one in eight big and bright, and small faint violet-blue nebula wisps *(owner's choice)*. The clouds lie on two
  planes above the ground and drift with the wind. Edge of the land under the void: a wide dark rim first, then the stars.
- **Procedural by default; textures optional**: `textures/fog/nebula.png` replaces the procedural nebula and `textures/fog/clouds.png`
  adds detail to the clouds when present (prompts for an image model were given with this ADR; the shots in the request are the target).
- **Smooth reveal**: the core reveals at once; the view fades each tile over 0.9 s, starting when the step that revealed it starts to play
  (`MapViewContext.LastStepStart`), so the fog rolls back as the hero walks. A reveal of 30 tiles or more (a captured town, a Crypt, a
  spell) opens as a wave from its middle. Entering or leaving sight fades in 0.5 s. A new viewer (hot-seat) or level snaps without fading.
- Rendering only: rules, saves and the AI are unchanged.

### ADR-179: A rounder, smoother fog edge; half the stars, coloured like real ones (ADR-176, 2026-11-11)
**Status**: accepted and implemented (2026-11-11), the owner's request: the revealed area looked rugged, not round.
- **A round clearing with a soft edge**: the fog mask (one texel a tile) is blurred with a 5×5 binomial filter (close to a Gaussian of about
  a tile) instead of a 3×3 tent, so a revealed circle of tiles loses its staircase; the edge fades over about two tiles. The noise warp that
  sways the edge is broad and slow (two octaves, under a tile) instead of four octaves over almost two tiles, so the line stays smooth. Under
  the void the dark rim starts a little later, so the clearing keeps its size; under the clouds the puffs move the edge less.
- **Half the stars**: each of the three star layers has half the stars it had; their size, brightness and twinkle are unchanged.
- **Star colours by temperature, like real stars** *(owner's choice)*: most are near white, pale yellow to pale blue; a few are accents from
  deep orange to blue. A star's halo carries its colour, its core is a little whiter. A bright star is dimmed as a whole rather than clipped,
  so a hot star stays blue instead of burning out to white.
- Rendering only (`shaders/fog_of_war.gdshader`): rules, saves and the AI are unchanged.

### ADR-183: The ground is one splat-shaded mesh; the tile grid is an overlay and a setting (ADR-011, ADR-182, 2026-11-13)
**Status**: implemented. Rendering only: no rule, save or map format changes.

- **One mesh a level** (`AdventureMapView`): a vertex per tile corner, shared by the tiles around it, and one per tile centre, at the
  relief's heights (ADR-182), so the surface is unchanged and `MapSpace.ToGround` and picking still meet it. One draw call whatever the map
  size. Only a change of heights rebuilds it.
- **Splat shader** (`shaders/terrain_splat.gdshader`, `TerrainSplat`): the terrains' textures are the layers of one texture array (1024 px,
  built once from `textures/terrain/`, shared by every level; a texture borrowed by several terrains is one layer with a tint per terrain;
  a terrain without a texture is its palette colour). Which terrain a tile has is a map-sized texture, one texel a tile, so painting
  terrain changes texels, not the mesh.
- **Blended biomes, not following the grid**: a terrain's influence at a pixel is the tile picture blurred over the 3 × 3 tiles around it
  with a round kernel that reaches 1.5 tiles, so a single tile of another terrain is a round patch (not a square) and a diagonal staircase
  of tiles a slanted line; the place the picture is read at is pushed about by a slow noise (up to about a third of a tile), so borders
  wander. Where influences are close the terrains mix, the brighter texels of each ground first, so one ground creeps into the other
  rather than cross-fading. Broad lighter and darker patches break up wide plains. Steep ground (cliffs) is also textured from the sides.
- **The grid is an overlay** of the same shader: thin anti-aliased lines on the tile edges that fade out when zoomed far away. It is a
  setting: in the game "Show the tile grid on the map" (the F10 menu's "Settings" tab, `InterfaceSettings.ShowGrid`, kept in
  `settings.json`, **off by default**); in the map editor a "Grid" box beside "Level", on by default and not saved. Views read it from
  `MapViewContext.ShowGrid`.
- **Not changed**: the battlefield keeps its single-terrain material (`AdventureMapView.TerrainMaterial`); roads and rivers stay plates on
  the ground; the textures are still the placeholders (no normal or roughness maps yet: the look-dev spike and the PBR art).

### ADR-200: Terrains blend by height on the adventure map (ADR-183, 2026-11-17)
**Status**: implemented. Rendering only: no rule, save or map format changes.

- **Height-based splat blending** (`shaders/terrain_splat.gdshader`), after the method of "height-based texture blending"
  (habr.com/ru/articles/442924): each layer of the terrain texture array carries its ground's height in alpha (bright = raised). A terrain
  stands at its influence (ADR-183's blurred, noise-pushed tile picture, 0 to 1) plus `height_relief` × its height there; the terrains
  within `blend_depth` of the highest show, each weighted by how far it rises above that line. Defaults are the article's: relief 1,
  depth 0.2. So at a border the stones of one ground stand out of the other's sand and the sand fills the gaps between them, instead
  of a cross-fade or ADR-183's brightness-scaled mix. A terrain that cannot come within `blend_depth` even at its highest is not read.
- **Where the height comes from** (`TerrainSplat`): `textures/terrain/<terrain>_height.png` when it exists (the name the texture prompts
  already ask for), else the albedo's brightness (the article's "alpha from greyscale"); either is stretched to the full 0–255 range
  (2 % clipped at each end) so every ground's relief counts alike. Layers are RGBA8; the plain white layer is at mid height.
- **Not changed**: the battlefield's single-terrain material; terrain textures, the influence kernel and the edge noise.

### ADR-207: The ground is drawn in chunks; editor strokes redraw only what they reach (ADR-183, ADR-197, 2026-11-17)
**Status**: implemented. Rendering only: no rule, save or map format changes. Replaces ADR-183's "one mesh a level".

- **Why**: on a 256 × 256 map a height dab in the editor took about 250 ms: the whole ground mesh was built again (about 80 ms), and the
  start zones' plates (about 160 ms) were all laid again on every change of heights. Terrain painting rebuilt the whole terrain map
  texture from the map on every dab.
- **Chunks** (`AdventureMapView`): the ground of a level is meshes of `ChunkTiles` (32) × 32 tiles, built like the one mesh was (a vertex per
  corner, one per tile centre); a corner on a chunk's edge is worked out the same in both chunks, so they meet without a seam. A change of
  heights rebuilds the chunks with a tile that has a corner within one of a changed corner (a corner's normal comes from its neighbours),
  the apron only when that reaches the map's edge, and the roads and rivers of the tiles it touches. A few draw calls more; the camera skips
  the chunks out of view.
- **Painting** changes only the painted tiles' bytes of the terrain map, then uploads the texture (Godot has no partial update).
- **Start zones** (`StartZonesView`): a change of heights lays again only the plates on the tiles it touches; painting zones and a change of
  level still redraw them all.
- **Effect** (the editor on a generated 256 × 256 two-level map, Debug build, 20 height strokes / 20 terrain strokes): a height dab
  250 → 12 ms, a terrain dab 78 → 5 ms. The editor smoke frames are the same as before.

### ADR-209: The ground is shown as a smooth surface, each tile drawn as 2 × 2 squares (ADR-182, ADR-207, 2026-11-18)
**Status**: implemented (the owner: "more detailed terrain, geometry ×4", smoothed hills, the apron alike); its mesh is 3 × 3 squares a tile since ADR-430. Rendering only: no rule, save or
map format changes. Changes ADR-183's and ADR-207's mesh (a vertex per corner and per tile centre, at the relief's bilinear heights).

- **Why**: four flat triangles a tile made hills faceted, with a crease along every tile edge.
- **The surface** (`ReliefSurface`, Core): monotone bicubic through the relief's corners: a cubic along x through four rows of corners,
  then one along y, with Catmull-Rom tangents limited after Fritsch and Carlson. It passes through every corner and is smooth across tile
  edges; over a tile it stays between that tile's own corners, so there is no ripple at a cliff's foot, flat ground stays flat and a
  level's height range is still its corners' range. Past the map's edge it takes the nearest edge corners, as before. Rules keep the
  bilinear `AdventureMap.GroundHeightAt` (the editor's "height where the stroke starts", levelling at entrances).
- **The view follows it**: `MapSpace.ToGround`, `GroundY` (heroes walking, picking) and `GroundNormal` (plates on slopes) read
  `ReliefSurface`, so what stands on the ground meets the mesh. A tile's shown ground reads one corner past its own on every side, so a
  change of heights re-places what stands on tiles touching `ReliefSurface.Reach(area)` (the area grown by one).
- **The mesh** (`AdventureMapView.Ground`): every tile is `Subdivisions` (2) × 2 squares of four triangles to the square's centre, 16
  triangles a tile (4 before); the chunks and the apron (as four strips) are built alike. Heights come from `ReliefSurface.Grid`, which works
  each corner row's cubic out once a column; normals come from the surface a quarter tile either way.
- **Cost** (the editor, Debug build, generated maps): building a level's ground 75 → 200 ms at 256 × 256, 32 → 75 ms at 144 × 144; a height
  dab's ground rebuild 1–2 → 4–9 ms.

### ADR-210: The adventure map's action buttons are a 3 × 3 grid in a corner of their own, with a spell book (ADR-156, ADR-191, ADR-204, owner notes, 2026-11-18)
**Status**: implemented; superseded in part by ADR-309 (a 2 × 5 grid with Move). No rule, save or map format change; the settings file's layout loses `actionPanel` (a side) for `actionButtons` (a corner).

- **The grid** (`AdventureHud.BuildActions`): nine square 48 px icon buttons, three to a row: hero screen (H), spell book (C), kingdom
  (K); quests (Q), puzzle map (P), dig (G); marketplace, switch level (L), menu (F10). It takes in the level switch that stood under the
  minimap, the hero list's per-hero "Info" button (now one button for the selected hero) and the menu button that stood on the status
  bar's right end (on the map; in battle it stays there).
- **Disabled, not hidden**: the hero screen, spell book and dig act on the selected hero (`AdventureHud.ShowSelected`) and are greyed
  without one, the spell book also for a hero without a book; the marketplace without a town marketplace; the level switch on a one-level
  map. The tooltip (shown on the status bar) says why. In the replay viewer the hero, spell book, dig and marketplace buttons are greyed.
- **The spell book** (`SpellBookPanel`): a window over the map with the hero's mana, its adventure spells to cast (the same buttons as the
  hero screen's, `AdventureSpellButtons`; an aimed one closes the book and waits for its cell) and its battle spells by school with their
  costs; a right click opens a spell's information window. C or Escape closes it, and so does the next turn.
- **Where** (`LayoutSettings.ActionButtons`, `HudArrangement`): any corner, chosen in the "Layout" tab like the minimap, after the minimap
  and the lists when they share it; default top right. With the side panel on the grid stands in the panel under the lists, as before.
  End turn no longer moves among the actions with the panel on: it stays with the calendar, at the panel's bottom.
- **Menu icon**: a stone gear from the owner (`menu.png`).

### ADR-212: Terrain borders blend over two thirds of a tile; a picture repeats every 16 tiles with the repeat hidden (owner, 2026-11-18)

- **Border**: a terrain's influence at a pixel (ADR-183) is the share of its tiles in a small square round the pixel, not a round blur, so
  it rises from 0 to 1 over a band a third of a tile to each side of a tile edge (`blend_width`): a border blends over about two thirds of
  a tile and the rest of a tile is its terrain alone. The edge noise still bends the borders; a lone tile of another terrain is a square
  with rounded, wandering edges. The height blend (ADR-200) is unchanged.
- **Scale** *(superseded by ADR-415: 8 × 8 tiles)*: one repeat of a terrain's picture covers 16 × 16 tiles (32 × 32 squares of the
  ground mesh), was 3 × 3.
- **Repeat hidden**: the ground is cut into cells 7 tiles wide (`variation_cell`, along the same wandering lines, off the tile edges);
  each cell shows each terrain's picture shifted by a random amount of its own, and neighbouring cells meet with the same height blend over
  the same band. A pixel inside a cell reads each terrain once, near a cell border twice, at a corner four times.

### ADR-240: The splat reads adventure-only pictures and normal, roughness and occlusion maps (owner, ADR-183, 2026-11-19)
**Status**: implemented; the strengths (normals 2.5, occlusion power 2) superseded by ADR-473. View only: no rule, save, map format or
LAN change.

- **Adventure-only pictures**: a picture in `textures/terrain/adventure/` is the adventure map's in place of the shared one of the same
  name; the battlefield keeps the shared one. No picture uses it yet: the owner tried a 1024 px PBR grass set (albedo, height, normal,
  roughness, occlusion) and dropped it; the support stays for the next set.
- **Detail maps**: beside a picture, `<name>_normal.png`, `_roughness.png` and `_ao.png` (any of them) give it a layer of a second texture
  array (`detail_layers`: normal XY, roughness, occlusion; `detail_of` per terrain, 0 for none). The splat mixes the detail with the same
  height-blend shares as the colour. The normal map is read from above only (OpenGL convention, green up the picture) and added to the
  mesh's normal; steep sides stay flat. A terrain without maps is flat, roughness 0.95 (as before) and unoccluded.
- **Strength** (owner: the first cut looked flat): the map is lit almost only by the sun, and Godot's `AO` darkens only ambient light, so
  the occlusion also darkens direct light (`occlusion_light_affect` 1) and is deepened (`occlusion_power` 2); the normal map is bent
  harder (`normal_strength` 2.5), because a high sun shows little of a gentle one. *(placeholders, tune by eye)*
- A metallic map is not read: ground is not metal, and the shader's default is 0.

### ADR-244: Ground textures: each terrain its own saturated colour and structure, at a 30 m scale; the mood comes from light and grading (owner, ADR-183, 2026-11-20)
**Status**: accepted; the adventure map's scale superseded by ADR-415, the painted scale (30 m) by ADR-458. Art direction for the terrain textures; no code, rule or format change. The prompts are in
[terrain-texture-prompts.md](../../docs/content/prompts/terrain-texture-prompts.md).

- **Why** (owner): the first generated set (made from the "desaturated, grim, 6 m patch" prompts) came out faded, grey-brown and nearly
  alike, with plants as large as a hero on the map.
- **Distinct grounds**: every terrain owns a signature colour and a signature surface structure that no other terrain shares (the
  prompts' "Tell them apart" table); stones only on the stony grounds. Grass is dense and green, dirt is wet churned mud, highlands are
  blue-green with flowering heather, and so on.
- **Saturated textures, mood in the game**: the textures are rich in colour and fairly bright; the dim, cold world comes from the
  light, fog, the splat's patches and the post grading, which can take colour away. *(choice: a faded texture cannot be made to read
  again; a vivid one can be toned down.)* This narrows presentation.md's "desaturated earth tones" to the final image, not the
  textures.
- **Scale**: one texture shows about **30 × 30 m** on the adventure map (it repeats every 16 tiles, so a tile is about 2 m, a hero's
  height) and about **12 × 12 m** on the battlefield (8 cells). The prompts size plants and stones to that.
- If the new set looks too loud on the map, a saturation and brightness control in the grading or the splat comes next; it is not
  built.

### ADR-415: A terrain picture repeats every 8 tiles on the adventure map (owner, ADR-212, ADR-244, 2026-11-29)
**Status**: implemented (2026-11-29); the prompts' 30 m scale superseded by ADR-458. View only: no rule, save, map format or LAN change.

- **Owner**: one terrain picture over 16 × 16 tiles looked too coarse; it should look smaller and more detailed.
- **Scale**: on the adventure map one repeat of a terrain's picture covers 8 × 8 tiles (16 × 16 squares of the ground mesh), was 16 ×
  16 (`TilesPerTextureRepeat`, the splat's `uv_scale` 0.125). Each tile shows about 128 px of the 1024 px layer.
- **The pictures**: stay as they are: painted as about 30 × 30 m of ground (ADR-244), they now show over about 16 m, so plants and
  stones look half as large next to heroes and objects. The prompts keep the 30 m scale.
- **Unchanged**: the repeat stays hidden by the variation cells 7 tiles wide (ADR-212), now a little smaller than one repeat; the
  borders' blend and the battlefield's ground (one repeat over 4 units).

### ADR-426: Road, river and environment prompts as one ready block a strip, a model or a material (owner, ADR-249, 2026-11-29)
**Status**: accepted (2026-11-29); supersedes in part ADR-249 (a lead and an item for scenery per ground family). Built:
road-river-prompts.md and environment-prompts.md rewritten to it.

- **Owner**: the road, river and scenery prompts took too many steps to put together; they should read like the other prompt files.
- **One block a file**: every road and river strip, bridge, scenery model (one per scenery row and ground family), battle obstacle (one
  per kind and family), debris piece and material has one complete prompt block under its file name: the old lead and item joined word
  for word. One negative for each kind of prompt (`PATH-NEG`, `BRIDGE-NEG`, `ENV-NEG`, `MAT-NEG`).
- **Families** stay: a table gives each family's grounds and the look words its blocks carry; each scenery heading gives the footprint.
- **Ground clutter** (`tufts`, `pebbles`, `flowers`, `reeds`, `bones`): the blocks also ask for light neutral colours, since the game
  tints each piece to its ground (ADR-425).
- **Cost**: the environment file holds 220 prompt blocks; a change to the style sentences or a family's look is made in every block that
  has it. The terrain and town-model files keep their lead and item (ADR-249).

### ADR-428: Roads and rivers as textured strips along their links, with an optional round joint over bends, forks and ends (owner, ADR-245, ADR-426, 2026-11-29)
**Status**: implemented (2026-11-29), superseded in part by ADR-854 (strip section size in play). The owner's seven strips and seven joints (three roads, four rivers) in `textures/paths/`; the
bridges are prompts only.

- **Owner**: apply the generated road and river textures; add prompts for whatever turns and twists need.
- **Links** (`PathLinks`, Core): a tile with a road links to every orthogonal neighbour with one, and to a diagonal neighbour only when
  neither tile between them has one: a staircase of diagonal steps is drawn diagonal, a corner of three tiles as an L, never a triangle.
  Any two kinds link. Rivers alike. Drawing only.
- **Strips** (`PathStrips`, replacing the flat plates): from each tile's centre a piece of the kind's strip runs to the edge or corner
  toward each link, lying on the ground's surface. The picture runs along a line fixed in the world for each of the four directions, so a
  straight stretch shows it unbroken; at a bend, a fork, an end or a lone tile the pieces reach half a strip past the centre to close the
  corner. A road is 0.65 of a tile wide, a river a whole tile; the picture repeats along the path at its own proportions (each strip cut
  to its visible width and scaled to 512 px wide). Alpha-blended, rivers under roads (a road over a river reads as a bridge), both before
  the fog and the overlays; the lava glows from its own picture. Meshes per 32-tile square; a painted or reshaped tile rebuilds only the
  squares it and its neighbours are in. A kind without its file keeps its flat colour.
- **Joints** (prompts, `<strip>_joint.png`): a round patch with no direction, drawn as wide as the strip over the centre of every tile
  that is not a straight stretch, used as soon as its file exists; until then the pieces overlap and an end is cut square. No turn or
  fork textures are needed beyond that.

### ADR-430: Each ground tile is drawn as 3 × 3 squares (owner, ADR-209, 2026-11-29)
**Status**: implemented (2026-11-29), superseded in part by ADR-849 for gentle ground. Rendering only: no rule, save, map format or LAN change. Changes ADR-209's mesh.

- **Owner**: smoother terrain; the textures' size stays as it is.
- **The mesh** (`AdventureMapView.Subdivisions` 3): every tile is 3 × 3 squares of four triangles to the square's centre, 36 triangles a
  tile (16 before), on the same smooth surface (`ReliefSurface`); the chunks and the apron alike. The tile's centre is still a vertex (the
  middle square's centre), so what `MapSpace.ToGround` stands on the ground meets the mesh exactly there.
- **Textures**: unchanged. The splat shader reads world space (one repeat every 8 tiles, ADR-415), not the mesh, so a denser mesh shows
  the same picture at the same size.
- **Cost** (the editor, the dense 192 × 192 map, 2 × 2 → 3 × 3): opening 2.4–2.8 → 2.7–3.1 s (budget 3 s; about +250 ms of ground),
  painting 73–81 → 67–72 fps, idle 134–143 → 126–134 fps.

### ADR-458: Ground textures painted as 120 m of ground, the surface only: no scattered flowers, leaves or stones (owner, ADR-244, ADR-415, ADR-441, 2026-11-30)
**Status**: accepted (2026-11-30); supersedes ADR-244's 30 m scale and ADR-415's "the prompts keep the 30 m scale"; the battlefield's
12 m superseded by ADR-473 (one texture for both). Art direction for the
terrain textures only; no code, rule or format change. The prompts are in
[terrain-texture-prompts.md](../../docs/content/prompts/terrain-texture-prompts.md).

- **Owner**: a grass texture generated as 120 × 120 m looked more fitting than the 30 m one, which showed flowers, pebbles and leaves
  as distinct specks; the textures should lose that clutter.
- **Scale**: one adventure-map texture is painted as about **120 × 120 m** of ground (`MAP-LEAD`). It still repeats every 8 tiles
  (ADR-415), so the ground reads as a fine, even grain next to heroes and objects; its structure is in patches and drifts several
  metres wide. The battlefield keeps about 12 × 12 m.
- **The surface only**: no scattered flowers, loose leaves, single stones, twigs, shells, bones, logs or bubbles in any terrain's
  block; `TERRAIN-NEG` names them. Such details are the ground clutter models' job (ADR-441). On the stony grounds (rough, rocky
  ground, rock, beach, highlands) the stones are the surface itself, packed into one material.
- **Even** (owner, on the first 120 m takes: wave-like bands on the grass, large orange streaks on the wasteland, big blotches on the
  forest floor): a texture has the same density and tone everywhere, its variation in small soft patches spread evenly; `MAP-LEAD`
  says so and `TERRAIN-NEG` names waves, streaks, swirls and large blotches (left out for sand and snow, whose ripples are their
  signature). Large-scale variation is the splat's job (ADR-212).
- **Forest floor in decayed-leaf brown** (owner: too red): tawny, umber and warm hazel with a little muted copper, not russet, orange
  and dark red; the bright moss keeps it apart from dirt's chocolate mud.
- **Dirt as fertile soil** (owner: the wet take read as red mud): generic dark fertile loam in deep coffee brown, only just moist
  and matte, crumbly and even; no mud, puddles, ruts or red clay. Forest floor's lighter tawny leaves and bright moss keep the two
  apart. Its ground clutter follows (clods dry and crumbly, a molehill in place of the puddle). This changes ADR-244's "dirt is wet
  churned mud".
- **Cursed lands in Necropolis' grey** (owner: drop the purple, follow the town's art, near black to grey with cyan only as magic):
  charcoal-black dead soil under pale grey ash with mats of withered black-grey grass, nearly colourless, neutral not blue; no purple,
  lilac or green mould (the art's "no green-and-purple Halloween colours"), no glow or cyan on the ground. The one exception to the
  saturated-colour rule; `TERRAIN-NEG`'s "dull, desaturated, greyish cast" is left out for it. Its ground clutter and the `dead`
  scenery family (18 blocks) follow: charcoal-black stone and wood, pale grey ash, dead grey lichen, bone splinters.
- **Highlands as deep moorland turf** (owner: far too purple, uneven, details too large; then a reference picture of even dark turf):
  an even, dense turf in cool bottle and pine green with a slight blue cast (the reference averages `#285830`, hue about 130°,
  saturation about 38 %; a take at hue 98° read too yellow) with small lighter moss cushions spread evenly; heather and grey
  stone only as a rare trace of tiny specks, no heather patches or slabs. Darker and cooler than grass, which keeps them apart.
- **Lava: obsidian, no sulphur, quieter glow** (owner): an even black basalt crust in plates with a clear network of thin glowing
  cracks (about a tenth of the area, was a fifth; a twentieth came out too faint) and a few small flat obsidian streaks flush with the
  crust, only a slight sheen (raised glossy patches read as plastic); no yellow sulphur, which also kept it
  from competing with the sulfur resource's yellow. Its ground clutter (`sulphur` now `obsidian`) and the `fire` scenery family (20
  blocks) follow.
- **Sand finer and natural** (owner: too orange, ripples too large): natural golden beige, light tan and soft honey, not orange;
  soft wind ripples a few metres apart (30 to 50 across the picture; well under a metre came out as a flat crinkled grain), evenly
  over the whole picture, no dunes or broad waves.
- **Beach as pebbles and gravel** (owner: grass-like wrack and a wavy look): an even, dry bed of small rounded pebbles and fine gravel
  in pale grey, beige and white with darker slate pebbles mixed through; no seaweed wrack, wet sand bands or curves. Wrack, driftwood
  and shells stay as its ground clutter.
- **Swamp dimmer, olive and teal** (owner: too bright, uneven): an even fine mix of dark teal-black water, olive mud and muted olive
  duckweed with a slight teal cast, small dull reed tufts; no bright lime, large mats, pools or big grass clumps. The teal follows
  Swamp Bestiary's pine green with cyan accents.
- **Rocky ground without its scorch** (owner): the one scorched patch read as a stray dark spot; the slabs are even all over.
- **Rough as limestone** (owner: the ochre take read as orange-rust): broken limestone in pale cream, buff and warm light grey, finely
  pitted by rain, chalky grit in the joints, faint grey-green lichen; value medium-bright. Angular packed pieces keep it apart from
  wasteland's flat cracked hardpan and beach's rounded shingle. Its ground clutter stones and gravel follow; the `dry` scenery family
  keeps its ochre look.
- **Regenerate**: the existing terrain set was made at 30 m and is to be regenerated from the new prompts.

### ADR-473: The owner's v2 terrain textures on the map and the battlefield, 1024 px, shown as painted; tundra, stone circles and coal mine (owner, ADR-240, ADR-458, 2026-12-03)
**Status**: implemented (2026-12-03); supersedes ADR-458's "the battlefield keeps about 12 × 12 m" and ADR-240's strengths (normals
bent 2.5 times, occlusion squared). Map format v46 (three terrain codes); no other rule, save or LAN change.

- **Owner**: use the v2 texture sets on the adventure map and the battlefield; add terrains for the sets that are new; downsize the
  textures to 1024 px; the shader seemed to shift the colours.
- **One texture for both**: every terrain's picture and maps (`textures/terrain/<id>.png` with `_normal`, `_roughness`, `_ao`,
  `_height`, lava's `_emissive`) are the owner's v2 sets, painted as 120 m (ADR-458); lava's is the owner's later folded lava with
  continuous fissures (2026-12-04). They are the final terrain pictures (owner): they replace the pictures generated meanwhile on
  `main` for snow, ice, water, shallow water, swamp, sand, beach, cursed lands and rocky ground. The battlefield shows the same picture, one
  repeat over 8 × 8 cells (4 units, as before), and now reads the normal, roughness, occlusion and glow maps as well
  (`AdventureMapView.TerrainMaterial`), with the splat's strengths (`TerrainSplat.NormalStrength`, `OcclusionLightAffect`,
  `EmissionEnergy`). The prompts' `BATTLE-LEAD` (12 m) is gone; one prompt makes the texture for both.
- **1024 px files**: the sets came at 2048 px and the splat's layers are 1024 px, so the files are downsized: the edges wrapped (still
  seamless), the normal maps renormalised, the 16-bit height cut to 8 bits.
- **Shown as painted** (the colour shift): (a) the tints made for the placeholder pictures were still multiplied into the terrains'
  own pictures: lava by (0.75, 0.35, 0.25), water by (0.35, 0.55, 0.95), rock by 0.55, cursed lands by a violet (0.60, 0.50, 0.65). A
  tint now applies only to a borrowed picture (a terrain whose own is missing), and none is borrowed. (b) The splat's strengths, made
  for the faint first maps (ADR-240), bent the normals 2.5 times and squared the occlusion over the sun's light; the v2 maps are at
  full strength, so both are 1. (c) The broad lighter and darker patches are 6 % either way (`patch_strength`, was 14 %): the
  textures carry their own even variation (ADR-458).
- **Glow**: lava's `_emissive` map is a layer of a third texture array (`glow_layers`, `glow_of`), mixed by the height blend like the
  detail maps; the battlefield's material emits it (the map multiplied by white, not added to it).
- **Three new terrains**, appended to `TerrainType` (`Tundra`, `StoneCircles`, `CoalMine`; codes `t`, `o`, `m`; map format v46):
  passable, cost 150, no native town *(placeholders for the owner: a native town would also put the terrain into that town's start
  zones on random maps)*. Tundra and stone circles are of the `cold` scenery family, coal mine of `rock`; heights 12, 18 and 14
  eighths; ground clutter tufts (rust red on tundra) and pebbles, rocks drawn more often among the scenery of stone circles and coal
  mine; palette colours dark red, grey-brown and charcoal. They are not in the generator's default pools, so random maps stay as they
  were; the editor's terrain brush offers them. A tournament's neutral ground (a terrain no town is native to) may now be one of them.
- **Not done**: prompt sections for the three new terrains in
  [terrain-texture-prompts.md](../../docs/content/prompts/terrain-texture-prompts.md) (their sets came without them).

### ADR-482: Roads as smooth curves: round turns, a slight twist on straight stretches (owner, ADR-428, 2026-12-05)
**Status**: implemented (2026-12-05). Drawing only: no rule, save or LAN change; no new pictures.

- **Owner**: make the roads' turns much smoother and bring them closer to HoMM3's slightly twisted roads.
- **Centre line** (`PathCurves`, Core): each link between two road tiles (`PathLinks`) is a span of a uniform cubic B-spline through the
  tiles' centres, so a turn is a curve inside its corner tile, not two straight pieces meeting at the centre under a patch. A node (an
  end, a fork, a lone tile) keeps its centre, and the curves end there heading straight for their neighbours. On a straight stretch
  whose neighbours run straight on too, the tile's point is pushed up to 0.12 of a tile sideways by a fixed number from its place and
  level, so a long road wavers; bends are left round.
- **Strip**: the road's strip (`PathStrips`) is laid along the line, square to it at every sample, its picture along the chain's length
  (node to node, or round a loop), so it runs on unbroken through turns; the round joint covers forks, ends and lone tiles only. Each
  curve is cut at its middle, each half drawn with its own tile's kind in its tile's square; a road change rebuilds every square whose
  curves changed.
- **Rivers keep ADR-428's straight pieces**: a river is a tile wide, wider than a curve that turns inside a tile can carry.
- **Pictures**: the owner's straight strips bend as they are; no new pictures. Smoke scenarios `game-roads` and `editor-roads` show a map
  of bends, forks, a diagonal, a loop and the three kinds.

### ADR-485: Eased hero walking and a gliding camera (owner, ADR-022, ADR-095, 2026-12-05)
**Status**: implemented (2026-12-05). Drawing only: no rule, save, LAN or map format change; the speed settings keep their step times.

- **Owner**: eased hero movement along the path (acceleration, a slight bob, turning toward the next step); the camera eases to the next
  hero on a new turn and pans briefly to an AI hero when one becomes visible.
- **Walk** (`StepEasing`, Core; `HeroView`): a route's first step sets off from rest and its last slows to a stop (`StepEasing.Along`:
  smoothstep for a one-step route, an ease-in or ease-out curve with the full speed where steps meet, linear in between), so the walk
  runs on without a pause at each tile. A bob of `sin(πt)` per step in place of the hop, a 6° lean into the walk, and a turn towards the
  next tile over 0.14 s the short way round (`StepEasing.Turn`). The step's duration is the speed setting's (ADR-095).
- **Camera** (`MapCamera.GlideTo`, `StepEasing.Glide`): the camera glides to a point, eased in and out over 0.35 s plus 0.012 s a unit of
  distance, at most 0.9 s. Selecting a hero glides (Tab, the hero list, a new turn's first hero: `AdventureInputController.Select`), as
  does following what the shown events point at (`WorldComposer.Look`: a computer hero walking into sight, a battle's place). A change
  of level jumps; panning by hand or `FocusOn` stops a glide.
- **Tests**: `PresentationTests` (a step goes from 0 to 1 and never back, the walk starts and ends still and keeps its pace where steps
  meet, the glide lands still without overshooting, a turn takes the short way round). Smoke `game-day` (a walk, then Tab).

### ADR-486: Event-driven audio: effects, music by screen, ambient beds by the ground, five volumes; stand-in sounds made in code (owner, 2026-12-05)
**Status**: implemented (2026-12-05). No rule, save, LAN or map format change. Settings: a new `audio` section in `settings.json`.

- **Owner**: the event-driven audio system, with placeholder sounds until real ones are produced.
- **Cues** (`SoundCues`, Core/Presentation): an event and the game state → the cue a screen plays, or none: steps, gold and pickups,
  chests, artifacts, flagging, building, recruiting, level ups, learning, digging, teleports, adventure spells, visits, hiring, the
  day, week and turn starts; in battle the start, strikes, shots, deaths, healing, morale, each school's spells, a resisted spell and
  the victory or defeat of the side played here (`GameChronicle.OwnerOf`); the game won or lost; the screens' click, open, close and
  refusal. Engine-free and tested.
- **What is heard** (`AudioComposer`, the game app): the app follows the session's events. A step sounds only in sight and within 14
  tiles of the camera, fainter further off; the person's own actions in the turn shown; day, week and turn starts; nothing the fog hides.
  Battle cues come from `BattleView3D.Played`, raised as each event's animation starts, so they keep time with it (not in quick combat
  or at instant speed).
- **Music** (`MusicMood`): menu, adventure, underground, town, battle, victory, defeat, from the screen shown, crossfading over 2.2 s; a mood with
  several pieces plays them in turn.
- **Ambience** (`Ambience`, Core): beds mixed by the terrains round the camera (`TerrainMix`): meadow, forest, wind, surf, marsh,
  embers, cave; the birds give way to crickets with the week's dusk (ADR-489).
- **The director** (`AudioDirector`, Godot.Shared/Audio): one node for the app's life with the buses Music, Effects, Ambience and
  Interface (made when missing), 14 effect voices with repeats limited, the music's crossfade and the beds' loops; a click on every
  button (`ListenToButtons`). `SoundLibrary` loads `audio/sfx|music|ambience/<name>.ogg|wav|mp3` and else wraps a stand-in that
  `Synth` makes in code (chimes, thuds, noise bursts, chord pads, 8 s seamless loops); `audio/README.md` lists the names.
- **Settings** (`AudioSettings`, `SettingsFile`): master, music, effects, ambience and interface volumes (0–100 in 5 % steps) and Mute,
  in the F10 menu's new "Sound" tab, applied at once and kept.
- **Tests**: `PresentationTests` (events sound their cues, a battle sounds victory or defeat for who plays here, the ambience follows the
  ground, files in kebab-case), `SettingsFileTests` (the audio section, its defaults, volumes within 0–100).
- **Not done**: real recordings and music (the owner's to produce), positional 3D sound, faction town themes.

### ADR-487: Visual effects: spell bursts by school, pickup sparkles, walking dust, chimney smoke, dusk fireflies (owner, ADR-484, 2026-12-05)
**Status**: implemented (2026-12-05). Pickup sparkle colours superseded by ADR-583. Drawing only *(placeholder particles)*.

- **Owner**: particle bursts for spell schools, pickup sparkles (on top of the new glow), dust under moving heroes, smoke from town
  chimneys, fireflies and mist at dusk.
- **Builders** (`Effects/Vfx`, Godot.Shared): GPU particles made in code, with shared soft and glowing materials: `Dust`, `Sparkles`,
  `Smoke`, `Burst` (a school's colour: fire orange, water blue, air pale cyan, earth ochre, others violet; `ElementColour`), `Aura`,
  `Fireflies`. A one-shot effect frees itself when done.
- **Where**: a puff of dust in the ground's colour as a hero sets off each step (`HeroView`); golden sparkles rising over every pickup
  (`MapObjectsView`, with ADR-484's glow); two plumes of smoke from each town; fireflies over grass, forest and marsh in the evening
  (`AtmosphereView`, ADR-489; the mist is ADR-488's). In battle (`BattleView3D.SpellEffects`): a burst on a spell's target, at an area
  spell's centre and on each stack a spell hurts; a glow rising round a stack for a lasting spell, healing (green) and a revival (gold),
  played as the event's animation starts.
- Smoke `game-day`, `game-dusk`, `game-pickups`.

### ADR-488: The map's atmosphere: ambient occlusion, valley mist, a colour grade by the ground, bloom for glows, cloud shadows; an Atmosphere setting (owner, 2026-12-05)
**Status**: implemented (2026-12-05). Drawing only. Settings: `interface.atmosphere` (on by default).

- **Owner**: SSAO; subtle volumetric fog in valleys; a colour-grading LUT per terrain or faction; bloom tuned for the pickup glow and
  spells; scrolling noise for cloud shadows across the map.
- **Where** (`AtmosphereView`, Godot.Shared/Map): the map's `Environment` is the strategy camera's (`Camera3D.Environment`), not a
  `WorldEnvironment`, because the town scene shares the world and has its own; the battle camera has its own
  (`AtmosphereView.BattleEnvironment`). *(choice: the camera's environment over a second WorldEnvironment, which Godot allows one of.)*
- **SSAO**: radius 0.8 tile, intensity 1.8, light affect 0.15.
- **Mist**: volumetric fog of density 0 everywhere but a `FogVolume` box over the map 1.6 high, thickest at the bottom (height falloff
  2.2), its density 0.035 plus 0.18 × the week light's mist (dawn and dusk thicker).
- **Grade** (`ColourGrade`, `TerrainMix`, Core): a small grade per terrain (warmth, tint, saturation, contrast, lift), mixed by the
  terrains within 8 tiles of the point the camera looks at, moved 0.6 towards a muted grade underground, eased as the camera moves and
  baked into a 17³ adjustment LUT when it changes. *(choice: per terrain, not per faction: the ground under the camera is what the eye
  reads; a faction's town screen has its own picture.)*
- **Bloom**: glow over the HDR threshold of 1 only (levels 1–3, additive), so it lifts the pickups' glow, lava and spells, not the
  ground; the battle's camera has the same.
- **Cloud shadows**: three octaves of value noise drifting slowly in the terrain and water shaders, darkening by the `cloud_shadow`
  shader global (0.2 on the surface with the setting, 0 otherwise; declared in each app's `project.godot`).
- **Setting**: "Atmosphere" in the F10 menu's Settings tab; off removes the occlusion, the mist, the grade, the cloud shadows, the wind
  (ADR-489) and the birds. *(choice: one switch for the costly parts, for slow machines.)*
- **Tests**: `PresentationTests` (the neutral grade changes no colour and a desert grade warms, the terrain mix weighs the tiles round a
  point and leaves out the map's outside). Smoke `game-day`, `game-dusk`.

### ADR-489: A living world and the week's light: wind sway, lapping water, circling birds, flapping banners; dawn on day 1, dusk on day 7 (owner, 2026-12-05)
**Status**: implemented (2026-12-05). Drawing only: no rule reads the light. A launch argument `--light-day=1..7` for the smoke runs.

- **Owner**: a vertex shader that sways vegetation in the wind, water lapping on the new beaches, birds circling, banners flapping on
  owned structures; a "week tint" (dawn on day 1, dusk on day 7).
- **Week light** (`WeekLight`, Core): the sun's height, direction, colour and strength and the sky's light by the day of the week:
  day 1 dawn (32°, from the east, rose, mist 0.7), day 2 morning, days 3–5 the plain day the map had, day 6 a golden afternoon, day 7
  dusk (24°, from the west, orange, a violet sky, dusk 1, mist 0.6). `AtmosphereView` eases a new day's light in over 3 s; the
  underground keeps the plain day. Fireflies come with the evening's dusk.
- **Wind** (`shaders/foliage.gdshader`, `Foliage.Swaying`): trees, forests and ground clutter sway by their height above their base,
  each in its own phase, by the `wind_strength` shader global (1 with the atmosphere, 0 without); stiff clutter (pebbles, bones,
  shingle, slabs, clods, molehills) does not.
- **Water** (`water.gdshader`): bands of foam run up the beach and back where the water is shallow, with a swash on its edge.
- **Birds** (`shaders/bird.gdshader`): three small flocks circle near the point the camera looks at, high over the ground, their wings
  beating, casting no shadow; surface only.
- **Banners** (`shaders/banner.gdshader`, `MapObjectsView`): an owned (or neutral) mine, dwelling, town or provider flies a banner in its
  owner's colour on a pole, rippling from the pole out, in place of the flag box.
- **Tests**: `PresentationTests` (the week dawns on day 1 and dusks on day 7). Smoke `game-day` (`--light-day=4`), `game-dusk` (`--light-day=7`).

### ADR-572: Road surfaces and map startup (2026-12-14)

**Status**: implemented

The three road materials supersede the painted road strips in ADR-428. Dirt has worn tracks, gravel has
fine aggregate and cobblestone uses small irregular fieldstones. The shader samples in world space so the
same pattern runs across forks and chunk boundaries. Bend the ribbon and joint vertices together before
sampling ground height. The links, movement costs, river art and saved maps are unchanged.

Parallel Godot 4.8 editor runs stalled while setting the terrain shader and collecting threaded strip loads.
Load path resources on demand and defer scenery loading until after terrain setup. This trades startup
parallelism for predictable ordering. Later bulk scenery redraws can still prefetch (ADR-531).

### ADR-573: Rolling ground and shorelines (2026-12-14)

**Status**: implemented

Keep authored heights, movement rules and existing cliff materials. Apply deterministic low swells to the
render surface, limited to 0.28 tile above or below the base to keep roads and model bases close to the
ground. Fade them out at low elevations to preserve the waterline. Mesh updates use the same coordinates
as point samples for picking and placement, including the moving selection ring.

Vary grass colour using the grass layer's contribution. Soften boundaries between terrains while retaining
the narrower blend for shifted copies of one texture. Low banks near water receive granular sand with a
darker, smoother wet edge. Limit the extra tile reads to low, gently sloping ground. Use the existing
water surface and atmosphere.

### ADR-574: Zone atmospheres (2026-12-14)

**Status**: implemented

Use an optional, independent map layer so a designer can give two regions of the same terrain different
looks without repurposing start zones. Template v14 can choose a preset on a separate seeded stream. Map
v51 stores the resolved cells as horizontal runs. Both fields are optional. Older maps get automatic
biome selection. Explicit Weekly keeps the traditional light on a region. Gameplay ignores the layer.

Keep one sun direction for consistent shadows. The ground samples a filtered tint and wetness map while
the camera blends light, mist, wind, particles and ambience over explored tiles. Do not mix the previous
viewer's environment into a new player's. Use the same presentation code for an editor preview without
enabling the editor's sun shadows. See [presentation](../../docs/design/presentation.md) for the controls.

### ADR-580: Water by shoreline (2026-12-15)

**Status**: implemented

Derive one of eight approved water surfaces for each connected body from its banks and scenery. This keeps
the editor, generated maps and saved scenarios consistent without storing a second terrain layer or drawing
random numbers. Upload the choices in a separate single-channel texture so repainting a shore can change
an entire lake without rebuilding its geometry. See [presentation](../../docs/design/presentation.md).

Generator v34 admits ponds and lakes on more terrain. Limit new flooded footprints by the zone's remaining
scenery density margin because flooding removes each tile from both scenery and fillable land. Keep frozen
snow models and the existing rules for movement and coast heights.

### ADR-581: Hero route wisps and floating signs (2026-12-16)

**Status**: implemented

The owner selected D1 rising wisps and V2 floating signs. This supersedes the route colours and map labels in ADR-309.
The selected style keeps the map clear of text while the status bar retains arrival information. Use the existing
viewer-aware route action to avoid revealing changes under fog. Keep markers on their actual cells and rotate
the arcs in the terrain plane so camera angle and relief preserve the sense of depth.

### ADR-582: Adventure map readability (2026-12-16)

**Status**: accepted

Use the [readability guidelines](../../docs/design/presentation.md#adventure-map-readability) from the art brief
through rendered review. A model can fit its tile and still hide a reward one tile behind it. The game camera
(ADR-022), neighbouring objects, weekly lighting and graphics settings determine what the player sees.
Judge the result in context. The proposed size, saturation, timing and recognition targets lack measurements
in our game. Keep them out of acceptance criteria. Retain the route language of ADR-581 and evaluate new
overlays, fading or visual profile data separately if a recurring problem warrants them.

### ADR-583: Adventure map contrast and silhouettes (2026-12-17)

**Status**: implemented. Pickup treatment superseded by ADR-587. Hero ring superseded by ADR-595.

The ADR-582 review showed a rider under the town name, small guards resembling props, blocking grass
resembling scatter, pickups sharing a gold finish and roads disappearing into similar ground. At far zoom
the selection also blended into the roofs. Keep the fixes local to the shared renderer. Anchor names clear
of figures regardless of occupancy, so a moving or unseen hero cannot change a town caption. Use the existing
instance colours for pickup accents and pair them with shape cues. This supersedes the shared gold treatment
in ADR-484 and ADR-487. Preserve map footprints, viewer knowledge, route signs and generation.

### ADR-589: Land colour patches (2026-12-17)

**Status**: implemented

Reuse the meadow noise from ADR-573 once per fragment so patches keep the same scale across biomes.
TerrainSplat selects a palette by terrain. Tint each land sample before the height blend to avoid
colour jumps at tile borders. Grass keeps its green-sensitive treatment. The approved desert variant
reduces darkening by 60% while preserving the highlights and the underlying dune pattern.

### ADR-591: Land patterns (2026-12-17)

**Status**: implemented

Keep the palettes of ADR-589 and give the 18 non-grass land surfaces distinct patterns.
Use tile coordinates so shapes stay anchored as the camera moves. Directional noise follows
wind and strata. Distances to irregular cell centres and edges form clusters, rings and plates.
Evaluate each contributing terrain separately so a pattern never jumps at a biome boundary.
Keep meadow variation on grass and leave the water beds, cliff material and emission maps alone.

### ADR-595: Hero selection by faction (2026-12-17)

**Status**: implemented

The [selection effects](../../docs/design/presentation.md#camera-and-ui) pair the six arch-rivals,
the two Wild towns and the two Primordial towns. Shape conveys the pair while colour stays available
for ownership when players recruit outside their faction. Use the same town lookup as progression.
The hero view carries one mesh on the ground tangent through each step. Its shader animates the
ground and expands light sprites in camera space so they remain visible over slopes.

### ADR-598 Curved rivers and visible currents (2026-12-17)

**Implemented.** Repeated joints exposed the grid at each bend. Use the road spline layout with
broader lateral drift for rivers, keeping endpoints and forks anchored. Reserve joint patches for
those nodes and isolated tiles. Accumulated distance along each chain carries the moving highlights
across tile boundaries while the irregular shoreline stays still. A shared distance field cuts the
displayed terrain and drops road surfaces below the water at crossings. The river layer owns regional
bank geometry, springs, pools and the positions of rocks that drive local foam. Flow follows chain
traversal. The cut affects rendering only and leaves movement, ground picking and saved heights intact.

### ADR-600 Shaped roadbeds and regional wear (2026-12-17)

**Implemented.** Use the displaced centreline for both terrain excavation and road surfaces.
At crossings take the deeper cut and lower the paving beneath the current. Adjacent materials
share one height at their seam. Actual road links orient wheel marks on widened junctions.
Interpolate terrain weights across the mesh for deposits and batch verge scenery per chunk.
Keep these details in the road layer so they leave movement, picking and map data unchanged.

### ADR-609: Terrain relief and rock formations (2026-12-18)
**Status**: implemented (owner, refines ADR-573)

Keep the broad roll under a terrain-specific profile. Use 30% strength for meadow hills, 50% for
wind-shaped sand and 70% for snowdrifts. These weights apply to the added forms. Keep corner heights,
the waterline and gameplay unchanged. Blend between tile centres on the shared display surface so
partial mesh redraws, picking, paths and objects agree. Refit nearby scenery after painting.

Draw shelves and loose stone with the known obstacle's regional instances. This keeps them together
through fog changes, edits and layer toggles. Keep the centre of a stone arch open. Use the visible
road's coverage to show gravel under the water at fords.

### ADR-610: Selectable map edges (2026-12-18)
**Status**: implemented. Supersedes the outer boundary treatment of ADR-176. Cliff rendering superseded by ADR-612.

The owner chose cliffs and mist as the default and an ornamental frame as the alternative.
Keep the permanent boundary distinct from unexplored land. Store the choice locally in
`InterfaceSettings.MapEdge` and apply it through the fog pass on the existing terrain apron.
This keeps both styles under the viewer's mask and leaves map files, movement and visibility unchanged.

### ADR-612: Meshed map cliffs (2026-12-18)
**Status**: implemented. Supersedes the painted cliffs in ADR-610. Outer ridge superseded by ADR-613. Mist layers superseded by ADR-616.

The owner wanted a visible drop as the camera turns. Join a strip of stepped rock faces to the
outer terrain vertices, carry the terrain material to a broken lip and vary the height of the
outer ridge. The opaque mesh supplies real depth to the fog pass. Sample two drifting layers
where the view ray passes below sea level, fading them against the rock and the exploration mask.
Keep the mesh out of picking and shadow casting. Only build it for a viewer using this style.

### ADR-613: Single cliff face (2026-12-18)
**Status**: implemented. Supersedes the outer ridge in ADR-612.

The second ridge looked like a duplicate map boundary from the rotated camera. Keep each
section descending from the brink. Vary the width of local rock shelves along the face
and lower the drifting mist so the upper rock stays visible.

### ADR-614: Water detail and sparse bridges (2026-12-18)
**Status**: implemented (owner, refines ADR-598 and ADR-609).

Keep most river crossings open so a bridge can serve as an occasional landmark. A location hash
admits about a quarter of straight, perpendicular crossings. The lowest score within four tiles
wins, subject to the actual curve angles and bank slopes. This local choice survives camera moves,
loads and editor redraws without storing bridge objects or drawing simulation randomness.
Fit one low deck about a tile long to the road in its existing scenery mesh. Traversal stays unchanged.

Bake wakes into the river strip using the same stones that appear in the channel. Animate foam
and shallow light in the water materials so the banks and flow remain legible at map scale
without individual effect nodes.

### ADR-616: Volumetric edge mist (2026-12-18)
**Status**: implemented. Supersedes the two mist layers of ADR-612. Sample limit superseded by ADR-619.

Give the gray mist depth by sampling a drifting three-dimensional density field along each
camera ray, stopping at solid rock. Accumulate light and opacity front to back so nearby wisps
shade the folds behind them. Limit this work to the explored cliff boundary and stop after
twelve samples or when the mist is nearly opaque.

### ADR-617: Rolling clouds and fractured cliffs (2026-12-18)
**Status**: implemented. Builds on ADR-613 and ADR-616.

To soften streaks at rotated views, blend overlapping round lobes at two scales in the mist volume.
Vary their centres and heights as the bank drifts. Recess the upper rock beds and embed bevelled
blocks along the brink and shelves of the single face. Keep those blocks in one mesh surface so
their count adds no scene nodes. Check the lit caps and rusty seams against the darker fractures
from both ends of the camera sweep.

### ADR-619: Cloud heights and edge falloff (2026-12-18)
**Status**: implemented. Extends ADR-617 and supersedes the sample limit in ADR-616. Sample range extended by ADR-620.

The rectangular fade traced the map outline and the shallow volume flattened the cloud shapes.
Measure distance to the nearest point of the map, then vary the reach of the exponential fade with
drifting noise. Follow the view ray through up to 18 half-tile intervals, stopping at solid rock or
near opacity. Give the lower bank and upper tufts independent winds, varying centres and a shared
light direction. Sample toward the light to shade overlapping lobes.

### ADR-620: Foreground cliff wisps (2026-12-18)
**Status**: implemented. Extends ADR-619.

The low cloud bank left the upper rock faces exposed throughout the drift. Extend the march
to 21 half-tile intervals and add two independently moving wisps near the wall. Stop at
scene depth so projecting rocks can hide the cloud behind them. Fade both wisps before
they reach playable tiles.

### ADR-621: Skylight and aerial perspective (2026-12-18)
**Status**: implemented. Extends ADR-488, ADR-489 and ADR-574.

Dark eaves and long tree shadows swallowed details at low sun. Derive a cooler sky fill, sun softness
and airborne light from the same eased week and explored weather as the map. Reuse the opaque colour
pass for depth so the view stays clear near the hero and the fog of war, route signs and HUD keep
their own colours. Keep the underground light steady and preserve the plain atmosphere-off view.

### ADR-622: Weathered cliff faces (2026-12-18)
**Status**: implemented. Extends ADR-483 and ADR-609.

A single ground triangle could span the height of a coastal cliff. A slope threshold traced its
edges as repeated teeth. Carry the continuous water share and the lip height into the ground
material. Give steep ground projecting shelves in the same mesh and shadow caster, so each chunk
owns its detail and gentle ground keeps its triangle count. Leave the authored relief, picking
surface and movement grid intact.

### ADR-623: Walkable ground cover (2026-12-18)
**Status**: implemented. Extends ADR-425, ADR-562 and ADR-601.

The owner wanted natural grass, longer shapes and suitable local litter, with fewer than 1,000 triangles for a
single-cell piece. A blade patch costs 48 triangles. Meadow shading and root density sample the same two scales of
noise so patches keep their shape at a distance. A vine belongs to its root's batch, so edits or a change in what
the viewer knows invalidate nearby roots across batch boundaries. Movement, map data and game randomness stay intact.

Keep the source models for art work and bake their albedo and simplified geometry into a single named mesh pack.
It supplies both scatter and flower beds at all texture settings. Preserve the full 1,024 px terrain colour and
height layers. Filter the packed lighting channels to 640 px to keep the dense map within its video memory budget.

### ADR-624: Forest edges and foothills (2026-12-18)
**Status**: implemented. Extends ADR-554 and ADR-609.

The edges of separate tree pieces can meet in the middle of a forest. Size the canopy after the
view indexes known trees, so placement order cannot create a seam or reveal a hidden neighbour.
Refresh the affected pieces on removal, exploration and river edits. Use the existing scenery batches.

Fit rock shelves to the oriented footprint and the slope of each blocked cell. Keep a taller core
with fractured lower ledges and occasional native scrub. Falling timber keeps its authored direction.
Open ground stays with ADR-623. No movement, generator, save format or simulation changes.

### ADR-625: Plant communities and terrain detail (2026-12-18)
**Status**: implemented. Extends ADR-623 and ADR-624.

Independent scatter gave open terrain little sense of place. Seed irregular colonies in map coordinates so
a group can span several cells and cross rendering batches. Pick its growth from slope, shelter and the edges
the viewer has explored. Stop trails at unexplored or incompatible ground. Give each trail one source so
reveals and edits can rebuild the affected batches without leaving detached pieces.

Use shared meshes for grass, trail segments and local variants. Replace a share of the ordinary scatter to
keep the single-cell triangle limit and dense-map budgets. A filtered field per level carries litter, dampness,
wear and contact shade to the terrain material, so the ground keeps its pattern as blades fade in the distance.

### ADR-626: Flat beaches and outer banks (2026-12-18)
**Status**: implemented. Extends ADR-478 and ADR-573.

At sea level a flat beach can meet the water along a staircase of equal-height corners. Shape the
displayed bed near the waterline with a quadratic B-spline over adjacent water cells. The ground mesh,
object placement and water depth sample the same slope. Keep the centres of single-cell ponds and
islands on their respective sides of the surface.

The last row of water beyond the playable cells has no rising bank to hide its straight edge.
Taper the depth there along an irregular contour so foam and transparency follow the same bank.
Keep the stored relief, terrain and movement rules unchanged.

### ADR-629: Matte ground and peat channels (2026-12-18)
**Status**: implemented. Extends ADR-574 and ADR-625.

Broad sun reflections on damp terrain made the ground look like plastic from the adventure camera.
Let moisture darken low parts of the surface texture. Tint the marsh pattern with peat, moss and
olive grass to make its contours readable as the light moves. Use the same blend weights for colour
and reflectivity so the matte finish meets ice and cliffs continuously. Water has its own shader.

### ADR-630: Terrain at the cliff rim (2026-12-18)
**Status**: implemented. Extends ADR-613 and ADR-622.

Snow made the material boundary at the top of the cliff look like a dark outline. Carry the terrain
over the bevel to the crest. The cap stores distance from that crest and the wall's local shade in UV2.
Use the relief of both textures and the terrain's border noise to expose basalt unevenly over the last
tile, compressing the blend on narrow ledges. Share the stone palette with the wall. The transition
stays outside the playable tiles and the ornamental frame uses its own edge.

### ADR-632: Roadside details and entrance paths (2026-12-18)
**Status**: implemented. Extends ADR-600 and ADR-605.

The owner wants roads to lead the eye to the places they serve. Plan short curves from known
entrances after the viewer's footprints have been indexed. Prefer an explored road ahead of the door,
then a shared walk to a nearby frontage. Reject routes through other objects, water or abrupt drops.
Use one wear texture per level for soil, road shoulders and grass so a viewer change clears all three
together. Repeated strokes take the maximum coverage, independent of discovery order.

Keep regional drift and wheel wear in the road material. Use actual links to pick directions for the
signs and prefer forks over nearby distance stones. Follow the outside of an uphill bend and leave
the inside clear. Fit the stonework to the available verge, with recessed drains on some longer runs.
Batch it with the existing shoulders. Road costs, generated routes, crossing frequency and saved maps stay intact.

### ADR-634: River drops and sheltered water (2026-12-18)
**Status**: implemented. Extends ADR-598, ADR-614 and ADR-626.

The owner wants rivers to meet the terrain naturally and keep crossings sparse. Derive the current
from the map relief at the two ends of each spline link. Both halves share the same direction.
Keep chain order on level ground. Check the drawn height difference before building a cascade.
Only extend a single open channel towards adjacent water. Keep fords, changes of river material and
lava free of waterfalls.

Use the existing river joint surface for the falling sheet, spray and spreading foam. Rocks and
icicles share the bank mesh. Shade submerged stones and floating leaves in the water material,
using depth and the local water style. These details add no blockers, movement costs or saved data.

### ADR-636: Parchment, clouds and remembered land (2026-12-18)
**Status**: implemented. Extends ADR-176, ADR-179 and ADR-541. The day on the hover card superseded by ADR-755.

The owner chose a parchment look alongside Dark and Clouds, sunlit cloud banks for Clouds and
a cool wash for explored land outside sight. Keep a single exploration mask and the existing reveal timing.
Anchor the compass and scrolls to the page so panning never repeats them as landmarks. Anchor the ink
to the explored ground and let the cloud deck drift above it. Load just the chosen backdrop.

Use the opaque map's luminance for the slate wash so buildings and paths remain legible across terrain types.
Date each player's remembered objects when sight ends or a one-off reveal shows them. Carry the day in
the same snapshot as the remembered flag so a joining client can show the same card. Hidden changes never
advance that day. This adds no observer and changes no route.

### ADR-641: Spatial environmental audio (2026-12-18)

The owner wants environmental detail on the adventure map. Keep the existing Ambience control and
[replaceable sounds](../../src/Godot/EternalWars.Godot.Assets/audio/README.md) (ADR-486, ADR-531).
On changes to the camera or the viewer's knowledge, sample the shown level within ten tiles of the
current ground focus. Read sites through visible memory. Derive water sounds from explored banks,
using the authored slope so smoothing cannot disclose adjacent hidden terrain.

Combine each family at its strongest gain and weight the stereo direction by the energy of its sources.
Keep four families and a spare mixer strip for transitions, independent of the number of objects.
The [regional mix](../../docs/design/presentation.md) continues beneath them. Use asynchronous synthesis,
unequal loop periods and staggered entries. Nothing consumes simulation randomness or changes save data.

### ADR-646: Connected river flow (2026-12-19)
**Status**: implemented. Extends ADR-634.

Choosing a direction from each local gradient reversed short reaches. Choose one outlet for
each connected network, preferring a water endpoint, then low ground away from mountains.
Trace whole branches inland from it. Keep an unbroken direction on closed circuits. Local
relief can add rapids and waterfalls only along the current. Bends, junctions and rock wakes
use that same course in the game and editor. No map format change.

### ADR-659: Local weather and water reflections (2026-12-19)
**Status**: implemented. Extends ADR-574, ADR-621 and ADR-646.

Preserve map contrast in steps 17 and 18. Anchor fronts to explored terrain and sample the same
band for precipitation, ripples and drying. Use sparse local wisps and viewer-owned footprints for
shelter. Leave roads clear of wisp anchors and keep the existing fog density.

Reflect nearby opaque geometry with a short screen-space trace checked against the level's fog mask.
Fade missing samples into the existing water shading to avoid a second scene render. Keep floating
debris moving with the established current and preserve open channels through ice. Fallen branches
stay away from roads. These effects change no rules, saves or map data.

### ADR-662: Geology, occlusion and landscape checks (2026-12-19)
**Status**: implemented. Extends ADR-609, ADR-622 and ADR-627.

Keep weathering within the shared landscape height envelope. Interpolate cliff normals at fan
centres to suppress repeated spikes. Use the existing stone mesh for detached rocks in deep water.
Draw a depth-tested cue for a blocked sightline to the selected rider or a visible entrance. Keep the
terrain solid and use the level fog mask and screenshot controls. Fade ground cover and shadow
cascades at range boundaries. None of these effects changes map data, sight or movement.

The Willow Ford fixture repeatedly hit a Godot resource loader error collecting worker
batches immediately. Load the current view's missing scenery synchronously before creating
instances. This trades some potential load-time parallelism for reliable startup. Keep
background preparation for a future viewer separate. Scale the existing flock down close
to the lens so individual wings cannot clip across the ground.

Keep the original three showcase maps as fixtures. Render every terrain and both density tests with
the game camera at all three presets. Compare coarse colour and luminance contrast to tolerate
small moving details. Gate portable renderer counts separately from machine-specific timing.

### ADR-667: Landscape history and site motion (2026-12-19)
**Status**: implemented. Extends ADR-582, ADR-639 and ADR-662.

Use the existing cover and object batches. District coordinates select old traces, clipped against
the viewer's known occupancy, terrain and roads. Aqueduct fragments use a blocked dry ruin's
footprint. Historical battle debris is independent of play and cannot reveal actual encounters.
The map generator, passability, random stream and save format stay unchanged.

Give the static remains more presence than the motion. Attach intermittent effects to existing
models, fade them at distance and mask them in fog. A coastal observatory doubles as a beacon.
The calendar drives succession on original abandoned mines until restoration. No new actors,
light sources affecting other tiles or persistent animation state are needed.

### ADR-669: Road crossings and known settlements (2026-12-19)
**Status**: implemented. Extends ADR-614 and ADR-632.

Leave dirt crossings as fords. Require both approaches to meet the road grade. Before spacing
and slope checks, admit 2 of 16 gravel scores and 5 of 16 cobblestone scores in the wilderness.
Within five tiles of a known settlement, admit 6 and 10 respectively. Give the higher threshold
priority within four tiles. Derive settlement influence from the viewer's drawn footprints so an
unknown village cannot announce itself with a bridge. Rebuild affected road chunks on changes.

Keep the timber supports, stone arches, drains and occasional wayside shrine in existing road
surfaces. Preserve movement costs, saves and map generation.

### ADR-775: Shared textures for walkable ground cover (2026-12-26)

**Status**: implemented. Supersedes the albedo bake for textured meshes in ADR-623.

Sampling colour only at the surviving vertices erased bark, growth rings and leaf veins.
The owner asked to restore the existing paint on ground cover while deferring interactables.
Keep the original texture coordinates and vertex tint in the [shared pack](../../docs/technical/asset-pipeline.md#walkable-ground-cover).
Reuse the existing 256 px images across all presets to limit the cost of loading the whole pack.
Leave untextured pieces, placement, movement and the triangle cap unchanged.

### ADR-777: Natural forest and fungal landmarks (2026-12-26)

**Status**: implemented. Extends ADR-571, ADR-740 and ADR-752.

The owner asked to replace spherical foliage, flat conifers and bright button mushrooms.
Use [rooted forest groups and weathered colonies](../../docs/technical/asset-pipeline.md#forest-and-fungal-landmarks)
for the standalone variants. Give each tree an asymmetric crown, let snow follow individual
branches and vary mushroom age, attachment and colour within a colony. Preserve the map's
blocked cells, variant keys, generator weights and the existing shared fungus ring.
Keep the canopy cutouts across geometry changes and reuse the same mesh at both texture qualities.

### ADR-778: Natural shorelines on ponds, lakes and mires (2026-12-26)

**Status**: implemented. Extends ADR-571 and ADR-752.

The owner asked for more natural water and shoreline transitions on decorative ponds and lakes.
Assigning whole triangles to water left jagged edges. Rolling ground could also hide most of the bed.
Keep the 48 variants on 28 opaque meshes with [overlapping banks and water](../../docs/technical/asset-pipeline.md#ponds-lakes-and-mires).
Use terrain-specific colour, shared relief and roughness, and a buried bank to seat a level pool on slopes.
Protect the depth tint and waterline at both distance switches. Leave interactables, navigable water,
terrain heights and blocked cells unchanged.

### ADR-779: Geological ridges and weathered ruins (2026-12-26)

**Status**: implemented. Extends ADR-571, ADR-624 and ADR-752.

The owner identified repeated peaks and uniform stone blocks as distracting at map scale.
Give [mountains and ruins](../../docs/technical/asset-pipeline.md#mountains-and-ruins) directional
fractures, eroded summits, broken courses and fallen timber. Use lower supporting ledges under
the new ranges so their rock profiles remain visible on snow. Match wall length to the spacing
between occupied cells. Keep the shared meshes and regional finishes, protect material boundaries
at a distance and preserve the existing movement masks and saved variants.

### ADR-781: Eroded landforms, megaliths and ground cover finishes (2026-12-26)

**Status**: implemented. Extends ADR-775 and ADR-779.

The owner asked for more natural fissures, craters, dunes, mounds, standing stones and ground debris.
Shape [landforms and megaliths](../../docs/technical/asset-pipeline.md#eroded-landforms-and-standing-stones)
around the existing blocked cells. Keep recessed beds and windblown ridges visible over rolling ground.
Use weathered rock and soil finishes across terrain variants and confine the glow to volcanic channels.
Give the remaining [walkable cover](../../docs/technical/asset-pipeline.md#walkable-ground-cover)
shared grain and material roughness while retaining the existing geometry. Check both distance switches
and preserve saved map identities, movement and interactions.

### ADR-782: Distinct materials for springs, volcanic vents, ice and abandoned workings (2026-12-26)

**Status**: implemented. Extends ADR-778, ADR-779 and ADR-781.

The [camera review](../../docs/papers/scenery-review-2026-12-26/README.md) found the same stone
finish on 52 scenery models, including branches, ice and machinery. Rebuild them with
[family materials](../../docs/technical/asset-pipeline.md#springs-vents-ice-and-abandoned-workings)
and silhouettes that show the underlying growth, fractures and construction. Seat the three spring
basins like ponds. Keep hot seams local to active vents, preserve thin shoots and keep texture
boundaries intact through both reductions. Retain the saved keys, footprints and intake checks.
The 33–100% window remains a comparison aid. Interactables remain separate.

### ADR-783: Natural woodland, treeline and wetland obstacles (2026-12-27)

**Status**: implemented. Extends ADR-742 and ADR-782.

The [camera comparison](../../docs/papers/woodland-wetlands/README.md) shows how bright caps,
straight cut ends and similarly shaped crowns repeated across different habitats. Use fitted
[woodland and wetland recipes](../../docs/technical/asset-pipeline.md#woodland-treeline-and-wetland-obstacles)
to vary decay, tree habit and shoreline exposure. Share the surface maps by habitat and preserve
cutout coverage through both distance switches. Keep the existing waterlines, occupied cells,
saved keys and intake caps. Leave interactables separate.

### ADR-785: Surface detail for pools, trees, rock and timber (2026-12-27)

**Status**: implemented. Extends ADR-742, ADR-778 and ADR-783.

The [55 model comparisons](../../docs/papers/scenery-materials/README.md) show how flat bark,
coarse shorelines and mismatched relief obscure otherwise distinct shapes. Give the primary
surfaces [full and light finishes](../../docs/technical/asset-pipeline.md#ponds-lakes-and-mires)
and select matching relief with the placement colour, including ice on a shared lake mesh.
Preserve foliage masks, mesh buffers, both distance switches and map footprints. Keep
walkable ground cover on its separate bake and leave interactables for a separate review.

### ADR-786: Adaptive textures for walkable ground cover (2026-12-27)

**Status**: implemented. Supersedes the fixed texture size in ADR-775 and extends ADR-781.

The [surface survey](../../docs/papers/ground-cover-tiers/README.md) shows that the same small
colour sheet can be shared by broad leaves and fine blades. Select [ground cover finishes](../../docs/technical/asset-pipeline.md#walkable-ground-cover)
by preset and model when opening the map. Give High a 512 px set. Keep Medium and Low at 256 px.
Use aligned relief on wood, caps, broad leaves and other exposed surfaces on High and Medium.
Preserve Low's colour maps and vertex shading. Keep one mesh pack, both reductions and one
prepared set for scattered pieces and flower beds. Leave placement and movement unchanged.

### ADR-787: Fitted dry vegetation, animal remains and fractured outcrops (2026-12-27)

**Status**: implemented. Extends ADR-752 and ADR-783.

Dry thickets and animal remains spent much of their geometry on features smaller than a
travel-camera pixel. Repeated rock dressing also made unrelated formations look alike.
Use [fitted obstacle recipes](../../docs/technical/asset-pipeline.md#dry-vegetation-animal-remains-and-outcrops)
for the [125 reviewed models](../../docs/papers/scrub-remains-rocks/README.md). Put relief on
shared plant and rock sheets, preserve the declared stone finishes and protect the outlines of
thin stems and bones across both reductions. Keep the existing map keys, occupied cells and
intake limits. Keep whole-image stone bindings independent of the outcrop meshes.

### ADR-788: Blighted landscapes, burial grounds and fitted tree crowns (2026-12-27)

**Status**: implemented. Extends ADR-752, ADR-783 and ADR-785.

Dense fine branches and repeated crowns obscured the silhouettes at travel zoom. Use
[fitted wood and foliage](../../docs/technical/asset-pipeline.md#blighted-scenery-burial-grounds-and-trees)
and separate weathered finishes for blight and burial grounds. Preserve occupied cells, bark
bindings, foliage masks and the two effect surfaces. Reduce the wood around fixed leaves
except on the three measured conifers. Check both switches and the
[game camera](../../docs/papers/blight-graves-groves/README.md) before publishing.

### ADR-789: Weathered relics, shorelines, settlements and large remains (2026-12-27)

**Status**: implemented. Extends ADR-752, ADR-774 and ADR-788.

Rebuild the broken masonry, ivy, boats and tidal pool that lost their distinctive features
at travel zoom. For the other [reviewed props](../../docs/papers/relics-shores-hamlets/README.md),
shape and weather the existing assets at their fitted size. Keep their finishes and protect
features such as woven cloth, mineral inclusions, sedges and silk during reduction. Use the
[shared fitting process](../../docs/technical/asset-pipeline.md#relics-shorelines-and-village-scenery)
for the modular builds and the two catalogue meshes as well. Keep map placement, occupancy,
intake limits and the advisory status of the block budget unchanged.

### ADR-790: Travel geometry for walkable ground cover (2026-12-27)

**Status**: implemented. Extends ADR-752, ADR-781 and ADR-786.

Fit the [walkable meshes](../../docs/technical/asset-pipeline.md#walkable-ground-cover) at their
map size. A uniform reduction lost flower heads and the openings of shells. Use shape-specific
profiles where needed and preserve the original footprint, ground contact and adaptive material
bindings. Retain the intake limits, the 2 px² review and the minimum saving per switch.
Restore disconnected pieces around failed silhouette samples before discarding an entire cut.
See the [comparison and measurements](../../docs/papers/ground-cover-geometry/README.md).

### ADR-791: Landscape details and faction trades at travel zoom (2026-12-27)

**Status**: implemented. Extends ADR-752, ADR-774 and ADR-783.

Give decorative settlements a working yard, two houses and a trade building. Distinguish the
workshops by their equipment while retaining the faction profiles used on other sites. Shape
the surrounding geology, snow, plant growth and traces of animals to read at travel zoom.
Repeated piles and unsupported benches obscured their purpose in the [camera review](../../docs/papers/landscape-workshops/README.md).
Keep the existing placement, material sets and triangle limits. Protect the texture regions
on both [distance reductions](../../docs/technical/asset-pipeline.md#landscapes-and-faction-workshops)
since a silhouette match alone can still smear wood across rock or water.

### ADR-792: Regional scenery on existing adventure map footprints (2026-12-27)

**Status**: implemented. Extends ADR-759 and ADR-791.

Reserve the dryland, forsaken and fell sets for named scenes in the shipped map recipes.
Adding the sets to the ordinary draw reshuffled scenery on all sixteen maps and still missed
eight models. Apply [exact substitutions](../../docs/technical/map-composing.md#keeping-a-finished-layout)
after the draw on the chosen lot. Keep object identities, occupied cells and valid ground.
The [regional review](../../docs/papers/frontier-landscapes/README.md) checks both distance
switches, camera views and the unchanged gameplay on three maps.

### ADR-793: Distinct scenery on ice, stone circles, coal, lava and beaches (2026-12-27)

**Status**: implemented. Extends ADR-791 and ADR-792.

Give the five sparsest terrain catalogues their own [regional obstacles](../../docs/papers/terrain-variety/README.md).
Where the library already covers a subject, vary how the land formed or what happened to the
structure. A cargo sledge lies overturned, the basalt fans out in broken courses and a ship's
stern survives above the tide. Reuse compatible materials and construction parts. Keep the
scenery available in the editor and place examples explicitly on existing blocked ground.
Maintain the seeded generator's choices and the two distance reductions.

### ADR-797: Terrain deposits and seasonal farm plots (2026-12-27)

**Status**: implemented. Extends ADR-605, ADR-725 and ADR-781.

Make deposits on scenery and adjacent ground respond to the same terrain and world-space pattern.
Check exploration on both pages of the contact image. A mix of visible and remembered terrain
still permits contact when every contributor is known. Keep this check separate from the
fog blur classification so crops stay in place as a rider passes. Use the existing visible
footprint mask for ground wear so hidden objects leave no new marks. Keep visitable foundations
on their existing contact treatment. Fit shallow crop rows to the sampled relief before wind
and apply the same movement in the native shadow pass.

Use [authored farm stages](../../docs/papers/landcare/README.md) to show when a place was planted,
harvested or abandoned. Keep these stages fixed within a scenario. Fit them to existing farm
footprints so a new season in the artwork leaves routes, saves and seeded maps alone.

### ADR-798: Materials and ground contact for loose resources and treasure (2026-12-27)

**Status**: implemented. Extends ADR-437 and ADR-743.

The small resource piles need stronger separation between surfaces than the stock in a
mine yard. Keep the common import recipes. Select [loose pickup finishes](../../docs/technical/asset-pipeline.md#loose-resources-and-treasure)
on the prepared map mesh so the same source can serve the editor, game and mine workshops.
Preserve the silhouette and material cues at travel distance. Align the thin gold spill
with the ground slope to keep its outer coins above the terrain.

The [camera review](../../docs/papers/pickup-rework/README.md) shows the treasure chest
within the ordinary limit. Retire its individual exception under ADR-763. Keep existing
object IDs, visits, rewards and the two distance reductions.

### ADR-800: Gothic ironwork for removable guards and prisons (2026-12-27)

**Status**: implemented. Extends ADR-798. Guard silhouettes superseded by ADR-823.

Players need to recognise a removable obstacle, its condition and the way through at
travel distance. Use paired ironbound posts with a coloured keyhole shield or a sealed
writ. Keep the prison cage open to the elevated camera and place the lock on the side
of the visit. Preserve the existing permanent gates, footprints and interactions.

Reuse the [wagon material maps](../../docs/technical/asset-pipeline.md#guards-and-prisons)
on the prepared meshes of these six sites. This keeps the lanterns independent of
surface weathering and avoids additional texture sets. Check the [camera views](../../docs/papers/gothic-guards/README.md)
and rider clearance after fitting and turning the models.

### ADR-819: Skinned adventure guards with shared idle motion (2026-12-28)

**Status**: implemented

Use the [combat models](../../tools/haven/README.md) for all 189 [adventure guards](../../docs/design/presentation/adventure-map.md#creature-guards)
in play and in the editor. This replaces portrait reliefs on the map (ADR-578) and extends
ADR-749 and ADR-815. Sharing the mesh keeps equipment and silhouettes consistent through a fight.

Sample a quiet [idle loop](../../docs/technical/asset-pipeline.md#skinned-adventure-guards) per creature
type and vary its phase by tile so repeated guards move independently inside the existing regional
batches. Keep the remembered identity, fog, footprint, contact shadow and encounter rules unchanged.
Retain the portrait library for UI and existing fallback workflows.

### ADR-823: One-cell towers for removable guards (2026-12-28)

**Status**: implemented. Supersedes the removable guard silhouettes in ADR-800.

The paired signs are hard to distinguish at travel distance on a single tile.
Use [one tower per guard](../../docs/papers/gothic-guards/README.md#guard-towers-at-travel-zoom)
with a large shield for the border colour or an open book for the quest. Omit the
[visit ring](../../docs/design/presentation/adventure-map.md#adventure-map-readability)
on these guards because it overlaps the identifying detail. Keep permanent gate cues,
prison art, shared materials, interaction cells and removal rules unchanged.

### ADR-852: Mounted faction heroes on the map and in battle (2026-12-30)

**Status**: implemented, superseded in part by ADR-855 (map detail). Supersedes part of ADR-842 and ADR-845.

Use the [mounted figures](../../docs/content/art/mounted-heroes/README.md) for adventure heroes
and [battle commanders](../../docs/design/presentation/battle.md#battle-screen). The two generic
riders made it difficult to recognise a hero's faction. Match the silhouette and charge of the
[fort banners](../../docs/design/presentation/towns.md#town-screen) from ADR-844 so players can
recognise the faction even when the owner changes. Reserve the generic figures for missing art.

The same hero needs a readable standard at travel distance and convincing armour and facial
detail in battle. Supply [three meshes](../../docs/technical/geometry.md#mounted-heroes) on the same
rig. Use the existing camera thresholds to keep the detailed cuts out of ordinary travel views.
Keep the guard levels intact and the commanders outside the playable squares.

### ADR-855: Animate mounted heroes and add intermediate map detail (2026-12-30)

**Status**: implemented. Supersedes the map detail bands for mounted heroes in ADR-852.

Give all [mounted figures](../../docs/content/art/mounted-heroes/README.md) a gait and a
spell gesture on their existing skeleton. Sampling the gait by distance keeps the feet
in step through turns and changes in [travel speed](../../docs/design/presentation/controls-and-navigation.md#speed-settings).
Use the [battle clock](../../docs/design/presentation/battle.md#battle-screen) for the gesture
and release so that fast playback and skipping preserve the order of effects. Both animations
are presentational. They introduce no additional commands, decisions or changes to combat rules.

The jump from travel to close detail was tenfold. Insert an [intermediate mesh](../../docs/technical/geometry.md#mounted-heroes)
between those two views. Preserve the active skeleton and stride during a zoom and keep
the normal travel budget intact. Other map actors retain their existing thresholds.
