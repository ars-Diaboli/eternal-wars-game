# Active context

**2026-12-21** · Replace this handoff when work lands. Start with the [project brief](project-brief.md).
The [roadmap](roadmap.md) tracks progress, the [decision index](decisions/README.md) records why,
and [open questions](open-questions.md) tracks owner decisions.

## Current work

The [asset reuse plan](../docs/papers/asset-reuse-plan.md#first-results) covers guard paint tiers
and fishing stamps (ADR-738). See the [nature and assembly results](../docs/papers/asset-reuse-production.md)
for the paired imports, site generators and fishing equipment (ADR-740). Keep the three protected
nature pairs. The [texture checks](../docs/papers/asset-reuse-production.md#shared-texture-imports)
cover shared foliage and lava stone (ADR-742). Verify [workshop finishes](../docs/technical/development.md#shared-object-finishes)
with the site, town, mine and pickup LOD checks (ADR-743). Use the [guard paint command](../docs/technical/development.md#guard-paint)
after portrait edits (ADR-744). Building and rural geometry tiers and placement on shipped maps remain open.

The [battle scenes](../docs/papers/battle-scene-plan.md#reproduction) cover all walkable terrains
and playable siege factions (ADR-736, ADR-737). Check `game-field-*` at frame 24 and compare
`game-fortress-*` before and after the gate shot at 59 and 98. Keep the camera and scripted targets
together. Check the [battle actors and effects](../docs/design/presentation.md#battle-screen)
with `game-actor-*`, `game-engine-*` and `game-cast-*` (ADR-739). Compare `game-battle-inferno-budget`
with `game-battle-budget` at 1440p. Use the [live fixtures](../docs/technical/development.md#battle-timing)
for zoom, gate damage, restore and exit (ADR-741). Review [close ranks and save restoration](../docs/papers/battle-scene-plan.md#roster-and-encounter-checks)
with `game-roster-*`, `game-siege-walls` and `game-siege-reload`. Compare warmed menu rows for
`-BattleExit Entry` and `Return`. Check [entry timings](../docs/papers/battle-scene-plan.md#live-rendering-checks)
alongside the opening batch and actor times in the log. Review attack poses, prolonged spell
effects and hot-seat and spectator cameras. LAN target parity is covered over local TCP.

Check the [artifact slots over the four paper dolls](decisions/presentation.md#adr-704-artifact-slots-over-the-four-paper-dolls-2026-12-20)
with `game-hero-figures`. Check the stance, blank slots, robe folds and knee heights (ADR-707, ADR-708). Watch Aldric's weapon
and shield slots empty and refill, then pick the ring in the exchange. Check the larger figure and
seven left-hand slots (ADR-710, ADR-712) at minimum size with `game-hero-formation-720p` and `game-exchange-preview-720p`.
Check the actions beside the boots with `game-hero-relic-720p` and Elodie's exchange book with `game-hero-figures` (ADR-714).

The [compact UI review](../docs/papers/game-ui-review-2026-12-20.md) tracks the implemented screen decisions
(ADR-694 through ADR-700). The [shared accent and icon finishes](decisions/presentation.md#adr-700-shared-beige-and-command-icon-finishes-2026-12-20)
apply to the command artwork and Hall placeholders. Compare `game-town-shell` with `game-beige-icons`.
The [horse for Move](../docs/papers/game-ui-review-2026-12-20.md#move-reference) and alternative map level selector remain studies.
The [Exchange bug fixes](../docs/papers/game-ui-review-2026-12-20.md#exchange-verification) cover repeated
instructions, destination highlighting and smoke input that could move off the intended slot.

Use [Compact controls](../docs/design/presentation.md#compact-controls) for UI reviews
([ADR-691](decisions/presentation.md#adr-691-compact-controls-in-ui-reviews-2026-12-20)). Compare the hourglass
in `game-bottom-row` with the report columns in `game-intel-table-min` when judging which labels need to stay visible.
Check the pressed formation and its diagram in `game-hero-formation-720p` ([ADR-692](decisions/presentation.md#adr-692-pressed-icons-for-exclusive-game-choices-2026-12-20)).

Use `game-fps-limit` to check the Graphics frame rate preference before play and `game-graphics` for the same row in F10 (ADR-680).

The [fifth review](../docs/papers/code-review-2026-12-18.md) items C1, M1, A2 and C2 are complete.
See [routes](../docs/technical/architecture.md), [map resource lifetime](decisions/architecture.md#adr-660-map-resource-lifetime-and-buffer-ownership-2026-12-19)
and [LAN views](../docs/technical/architecture.md#lan-views). Use matching protocol 12 builds for LAN tests (ADR-690).

The [quest log and adventure cards](decisions/presentation.md#adr-687-quest-history-and-adventure-cards-2026-12-20)
are implemented. Use `game-quest-card-720p` and `game-quest-rival` for stage changes, map focus and failed offers,
`game-puzzle-720p` for a partially opened puzzle and `game-intel-table-min` for the spell report jump.
Compare `game-chest-card-hd`, `game-map-sites` and `game-pickup-arrival` for selection, confirmation and passive outcomes.
Use matching builds on LAN for the new per-player reports.

The [hero and exchange screens](decisions/presentation.md#adr-689-hero-and-exchange-previews-2026-12-20) have transfer and deployment previews.
Use `game-exchange-preview-720p`, `game-exchange-targets`, `game-exchange-gestures` and `game-town-exchange` for both
directions, a specific destination, split counts and the garrison. Compare `game-hero-formation-720p` and
`game-hero-screen` for skill focus, deployment and cancelling or completing dismissal.

[Town service previews](decisions/presentation.md#adr-688-town-service-previews-2026-12-20) are implemented.
Use `game-town-recruit` and `game-dwelling-caravan` for direct hires, growth and dispatch. Compare `game-town-services`
and `game-town-services-720p` for appointment, ownership and delivery. Check Cancel followed by Convert in
`game-transform-720p` and keyboard confirmation in `game-unique-buildings`.

The [battle report](decisions/presentation.md#adr-684-battle-forecasts-reports-and-controls-2026-12-20) and
[inspection windows](decisions/presentation.md#adr-685-anchored-and-pinned-inspection-2026-12-20) are implemented.
Use `game-auto-combat`, `game-battle-report-720p` and `game-necromancy` to check both preview choices and rewards.
Compare `game-info-pin-720p` with `game-hero-screen-controller`, `game-info-windows` and `game-town-tooltips`
for inspection from a slot, an action menu, touch and the controller.

Save and replay selection, takeover and results are implemented (ADR-679, ADR-681). Check named replacement and deletion with
`game-record-confirm` and `game-record-list-720p`. The two `game-result-*` scenarios cover a ranked victory, a computer win, turn counts,
the graph legend and opening replays directly or from the leaderboard. Campaign and LAN results keep replay saving alongside their
existing progression and return actions. The hot-seat load screen now owns its waiting label even outside LAN games.

[Adventure flags](decisions/presentation.md#adr-683-faction-charges-on-adventure-flags-2026-12-20) now carry faction charges (ADR-683).
Compare the sawmill with the windmill before capture and the dwelling afterwards in `game-flags`.
Check the garden's dark stitching in `game-flags-low`, the neutral mine in `editor-flags` and the remembered site in `game-fog-sites`.

Kingdom income, the Thieves' Guild and adventure intelligence now use sortable tables with named columns, units, explicit zeroes and pinned totals
(ADR-678). Captures at 1280×720 and 1920×1080 show the Kingdom and guild tables and intelligence source/day fields; Grave Whisper and Eavesdrop
reports passed their visible-text checks. `TownIntel` carries no observation day, so the Scouting overload displays Unknown instead of inventing one.
The solution now builds cleanly. The final table-level right-click info dispatcher still needs a fresh rendered run. The full suite was not
rerun after the menu fix; the earlier run failed only on menu translations. `UiSourceScanTests` (6) and `SizeRatchetTests`
(5) passed; `tools/guard.sh` timed out after 1,200 seconds without output. Earlier report smoke had 6/9 scenarios pass; Kingdom and the existing
town-screen scenario report Godot shutdown leaks, so investigate teardown separately before considering that check clean.

Godot 4.8 review is complete for save/replay selection and controls (ADR-679) and game preferences (ADR-680). All eight focused scenarios passed
at 1280×720 and 1920×1080 with clean logs. Frame inspection covered the selected replay, save and in-game autosave, the two replay rows clear
of the HUD, mirrored and standard layouts, atmosphere changes and the shared F10 footer. The HD run also exercised 150% UI scale and reset.
The solution build, 139 guard tests and 35 focused save tests passed.

LAN multiplayer groups hosting and discovery, shows connection and seat readiness, marks the local seat, names unseated players and separates
Ready from Leave. Readiness is advisory and tied to a setup revision; setup and seat changes clear it. Lobby chat history and drafts carry into play,
and pause messages identify each waiting colour and reason (ADR-677). Godot rendered browser and host-lobby review remains open.

Spellbooks keep six cost-labelled entries on the left page and show the selected spell's details and refusal on the free right page (ADR-675).
Unavailable spells remain inspectable but cannot be cast; category, school and tier filters stay separate and clear stale details. Build passed with
zero warnings and errors; all 139 guard tests passed (the shell wrapper did not return); four Godot 4.8 smoke scenarios passed for refusal details
at 720p/1080p and existing adventure/battle casts. I inspected both detail captures and confirmed Magus casts Blind in the battle log.

New mechanics, substantial multi-system features, game or art-direction changes, and project-wide architecture/build/agent-workflow
changes now require a durable memory handoff before completion (ADR-671). See the [memory-bank rules](README.md); both agent entry
points and the invariant reviewer link to them. The editor's representative-hardware performance follow-up remains open below.

The [setup repair](../docs/papers/game-ui-review-2026-12-20.md#setup-fix) covers the initial category,
player table and fixed footer (ADR-674, ADR-676). Godot checks covered random maps, arenas and tournaments
at 720p and 1080p. The 720p check starts a game with Details open and the timer enabled.
The hero formation grid grows with the deployed stacks and shares one frame with the army.

Windowed apps now enforce 720–2560 vertical pixels; 100%, 150% and 200% UI scales become available at 720p, 1080p and 1440p (ADR-672).
The saved preference survives temporary resize fallback. The solution build, all 5,460 tests and the 139 guard checks passed; Godot 4.8
captures at 1280×720 and 1920×1080 were inspected with no runtime errors. Confirming Preferences at 720p kept the stored 200 % choice.

The [scenery and editor checks](../docs/papers/geometry-followup-2026-12-20.md) cover the saved distance settings, native mesh
submissions and sampled mips (ADR-673). The [outline pilot](../docs/papers/geometry-outlines-2026-12-20.md) restores
the original conifer coverage and meets the triangle checkpoint with seven revised resources (ADR-682).
The [mixed batch and winter checks](../docs/papers/geometry-residency-2026-12-20.md) support keeping textures resident.
Sampling limits preserved nearby copies on both local GPUs. Synchronous replacement raised peak memory and upload costs.
The [catalog review](../docs/papers/geometry-catalog-2026-12-20.md) extends geometry and texture selection to
the remaining obstacles and scenery (ADR-713). [Vegetation and pickup checks](../docs/papers/geometry-woodland-2026-12-20.md)
cover the next 99 meshes (ADR-720). The [remaining model families](../docs/papers/geometry-interactive-2026-12-20.md)
include guards, artifacts, mines, sites, town exteriors and baked cover (ADR-721).
The [second pass](../docs/papers/geometry-refinements-2026-12-20.md) covers three conifers,
moving guards and protected scenery (ADR-727). Run `-RefinementSample` for the two canopy
switches, wind overdraw, dragon ribs and shoreline masks. Five ground-cover models retain full geometry.
Use `-DesertSample` for the [ten desert plants and eight heavy guards](../docs/papers/map-detail-2026-12-21.md)
(ADR-732). The same report covers tree ordering,
shadow warm-up, roof edges and the offline terrain bake (ADR-733, ADR-734). Normal sight passed
on High. The fully revealed 192² test still misses startup, panning, draw, primitive and node budgets.
The [remaining 130 meshes](../docs/papers/geometry-pairs-2026-12-21.md) now have two reductions
(ADR-735). Run `geometry-pairs.gd` against their packed levels after changing the reducer.
Use `-InteractiveSample` and `-WoodlandSample` for the camera sweeps and
`geometry-instances.gd` for repeated models. Keep checking both [game profiles](../docs/technical/development.md#game-timing).
The [dense retest](../docs/papers/geometry-interactive-2026-12-20.md#timing-checks) missed Low idle FPS
and had intermittent handover stalls. Its High pan peak fits the current preset budget (ADR-724).

Large-map editor opening now prioritizes the shown camera area and resumes per-level work (ADR-670). Software-rendered CI exercises immediate
pan, zoom, level switching and painting during deferred work, then verifies undo and terrain shader texels on both levels.
Road and river geometry now rebuilds alongside edited ground. Soil updates include neighbouring texture borders.
The [editor target](../docs/technical/development.md#editor-timing) is 120 FPS painting on the RX 7900 XT at both
Medium and High. The editor has no Low tier and does not support low-end hardware (ADR-705).
Track [painting performance](../docs/papers/geometry-catalog-2026-12-20.md#editor) independently.
Use `-LodRollout` for the advisory FPS check and keep the other editor budgets binding (ADR-713).
The [editor memory limit](../docs/technical/development.md#editor-timing) applies on both presets
at idle and after painting (ADR-724).

Software-rendered CI runs `game-fog-grove`, `game-fog-reveal` and `game-fog-memory`, checking opening fog,
zoom reveal, and the live, remembered and rediscovered Imp captions. Inspect the captures to confirm plants
appear with the ground at travel and overview zoom and the remembered label is readable in the game camera.

LAN discovery keys this computer's duplicate replies by game port, prefers its network address over loopback,
and keeps same-name remote games distinct. `NetLimitsTests` covers both arrival orders and multiple local interfaces.

Adventure map steps 20–21 use [regional finishes and generated settlements](decisions/presentation.md#adr-661-regional-finishes-and-generated-settlements-2026-12-19).
Steps 23, 25 and 26 cover [geology and occlusion](decisions/presentation.md#adr-662-geology-occlusion-and-landscape-checks-2026-12-19).
Run the [landscape comparisons](../docs/technical/development.md#landscape-comparisons) for terrain and preset changes.
Steps 19 and 24 add [landscape history and site motion](decisions/presentation.md#adr-667-landscape-history-and-site-motion-2026-12-19).
Step 22 adds [settlement-aware crossings](decisions/presentation.md#adr-669-road-crossings-and-known-settlements-2026-12-19).
Check the same town on different terrain and inspect
a generated district from the game camera alongside the obstacle and symmetry tests.

Adventure map steps 17–18 use [local weather and water reflections](decisions/presentation.md#adr-659-local-weather-and-water-reflections-2026-12-19).
Keep the hero, roads and crossings easy to read. Recheck storm fronts, snowbanks and reflected
shorelines with fog of war when changing the map shaders.

Check [battle timeline slots](decisions/presentation.md#adr-657-square-battle-timeline-slots-2026-12-19)
with `game-battle-3d` before and after Wait and `battle-hud-*` at both edges.

The [memory review](../docs/papers/code-review-2026-12-18.md#memory-allocations-and-gc-pressure) covers map teardown, terrain arrays, editor caches and pooled buffers ([ADR-660](decisions/architecture.md#adr-660-map-resource-lifetime-and-buffer-ownership-2026-12-19)).
The [rendering review](../docs/papers/code-review-2026-12-18.md#rendering-performance) covers figure batching, terrain and atmosphere, plant visibility and editor redraws ([ADR-663](decisions/presentation.md#adr-663-map-rendering-and-editor-refresh-costs-2026-12-19)).
The [follow-up checks](../docs/papers/code-review-2026-12-18.md#follow-up-checks) cover v40 generation, protocol 10, translation coverage, repeated restarts and dense-map timing ([ADR-666](decisions/architecture.md#adr-666-explicit-lan-views-and-hot-seat-resource-lifetime-2026-12-19)).

The [algorithm review](../docs/papers/code-review-2026-12-18.md#algorithmic-complexity) covers pathfinding, LAN updates, AI, file reads and generation. Caravan detours use [digest 6](decisions/architecture.md#adr-655-bounded-searches-and-frame-work-2026-12-19).

Check the [adventure camera](decisions/presentation.md#adr-654-adventure-camera-and-capture-2026-12-19)
with `CameraMotionTests`, `game-map-camera` and `game-map-capture`. Compare the rider behind foreground
trees, the clean screenshot and the restored play view. Check the same flyover with depth of field off.

Check [army slot sizing](decisions/presentation.md#adr-653-square-army-slots-on-the-adventure-map-2026-12-19)
with `game-bottom-row` and `game-ui-scale`. The two checks target the same horizontal position at different UI scales.
Check the [End Turn hourglass](../docs/design/presentation.md#camera-and-ui) in `game-bottom-row` and compare
the day markers, calendar and hover text across a day change in `game-hot-seat-shared`.

The [quality review](../docs/papers/code-review-2026-12-18.md#code-quality-and-maintainability) adds rendered CI. Nightly GPU checks need a configured [Windows runner](../docs/technical/development.md#continuous-integration).

Use `game-start-settings` to check the game's windowed startup size. The
[smoke test guide](../docs/technical/development.md#godot-smoke-tests) covers fixed-size recordings.

Check [map reactions](decisions/presentation.md#adr-645-adventure-map-reactions-2026-12-19) with
`MapReactionsTests` and `game-fog-sites`. Compare a mine on first capture and when returning through fog.
For [river flow](decisions/presentation.md#adr-646-connected-river-flow-2026-12-19), run `RiverFlowTests`
and paint a lake against one end of a winding channel. Watch the current around bends and through forks.

Use the [authoring targets](../docs/technical/geometry.md#authoring-limits) for model briefs (ADR-648).
The [grove baseline](../docs/papers/geometry-grove-2026-12-19.md) fixes the comparison set for
nature obstacles and scenery (ADR-650). The [adaptive pilot](../docs/papers/geometry-lod-2026-12-19.md)
uses reviewed index buffers for eight meshes (ADR-651). The [spatial comparison](../docs/papers/geometry-regions-2026-12-19.md)
keeps the existing grid and tests live instance uploads (ADR-656). The
[transition checks](../docs/papers/geometry-hysteresis-2026-12-19.md) exercise hysteresis (ADR-658).
The [boulder pilot](../docs/papers/geometry-rock-2026-12-19.md) uses the reduced source and
keeps ordinary shadow casting (ADR-664). The [cover and canopy pilots](../docs/papers/geometry-cover-2026-12-19.md)
thin small decorative plants and retain the original Spruce Bowl (ADR-665). The
[index order pilot](../docs/papers/geometry-order-2026-12-19.md) covers four obstacles
and the boulder (ADR-668). The [painting and handover checks](../docs/papers/geometry-performance-2026-12-20.md#painting-and-handover-follow-up)
cover the smaller editor chunks, dock culling and staged textures (ADR-628, ADR-693).
The game [culls scenery by its shadow reach](../docs/technical/geometry.md#spatial-groups)
and splits crowded tree draws during close zooms. The [landscape checks](../docs/papers/geometry-shadow-culling-2026-12-20.md)
measure both the saved triangles and extra draws (ADR-703).
At travel and overview zoom the [tree shadow pass](../docs/technical/geometry.md#tree-shadows)
uses simpler wood geometry while retaining the original leaf cards (ADR-706).
Crowded batches can draw distant tree shadows separately across the last cascade
boundary (ADR-709). Only subpixel leaf bends can simplify in those shadow meshes
(ADR-711). Tree shadow batches weigh saved geometry against extra draws and fit
the moving crown separately (ADR-715). Check shadow draws and GPU time together.
The [map shadow checks](../docs/technical/geometry.md#shadow-shaders-and-clouds) cover tree
depth materials, cloud sampling and terrain receivers (ADR-716). Compare automatic
[static depth replay](../docs/technical/geometry.md#static-shadow-cache) with
`--native-shadows` at settlement roof edges and during warm-up (ADR-718, ADR-730).
Use the [surface checks](../docs/papers/map-surfaces-2026-12-20.md) for terrain blends,
bank reflections, shoreline edits and fog across water chunks (ADR-731).
Use the [map lighting probes](../docs/technical/geometry.md#map-lighting-and-occlusion) to
check contact shadows, GTAO history on pans, mist after cuts, cloud drift and hidden draws (ADR-719).
For [map antialiasing](../docs/technical/geometry.md#adventure-map-antialiasing), check wind and
cutout coverage at all three zooms and test GTAO history with projection jitter (ADR-723).

Check [map lighting and adaptive rendering](../docs/technical/geometry.md#map-lighting-and-adaptive-rendering)
with `game-map-scaling`, hot-seat, terrain edits and `tools/map-adaptive.gd` (ADR-725). Compare
Fixed, Auto and FSR2 on the same adapter. Keep revealed landscape stress timings separate
from normal sight and the game rollout budgets.
The owner has stopped further integrated GPU optimization. Retain the
[Low benchmark](../docs/technical/development.md#game-timing) for regression checks
(ADR-728). [Normal sight passed at all three zooms](../docs/papers/low-forest-2026-12-20.md#normal-sight).
The fully revealed forest remains below target as a separate stress case (ADR-729).
Automated intake still follows ADR-643 and ADR-644.

Check [loading and screen transitions](decisions/presentation.md#adr-642-loading-and-screen-transitions-2026-12-18) in
`game-start-settings`, `game-random-map-wait`, `game-town-loading`, `game-hero-screen` and `game-battle-3d`.
Check The War Council in `game-random-map` and Necropolis in `game-save-load` and `game-replay-viewer`.
Compare the handover and video memory budgets in Keep less with preloading in Auto.

Check [spatial environmental audio](decisions/presentation.md#adr-641-spatial-environmental-audio-2026-12-18)
with `MapSoundscapeTests`, `game-map-camera` and `game-fog-sites`. Pan past a river and mill, turn the camera
and zoom out. Listen for a smooth change of direction and a quieter mill at overview zoom.

The [December review](../docs/papers/code-review-2026-12-18.md#architecture-and-solid) covers A1–A10 in [ADR-640](decisions/architecture.md#adr-640-review-boundaries-for-rules-and-views-2026-12-18).

Check [site lighting and motion](decisions/presentation.md#adr-639-site-lighting-and-motion-2026-12-18)
with `SiteLightingTests`, `game-fog-sites`, `game-regional-landmarks` and `editor-landmarks`.
Compare the light at gates and entrances on High and Low with the hero and route in view.

Check [geography-aware generation](decisions/random-maps-and-editor.md#adr-637-geography-aware-generation-2026-12-18)
with `GeographyTests` and the simulator's `maps` sweep. In seed 1 of Free for all, check the woodland by the
northern sawmill and the road across the river. Use Duel to check the first town's clearing and mine routes.

Check the sparse haze and starfield in Dark at travel and overview zoom, and
[Parchment, Clouds and remembered land](decisions/presentation.md#adr-636-parchment-clouds-and-remembered-land-2026-12-18)
in `game-fog-looks`, `game-map-frame`, `game-fog-sites` and `game-fog-memory`. Compare the sawmill's last sighting with the live site.

Check [regional buildings and landscapes](decisions/presentation.md#adr-635-regional-buildings-and-landscapes-2026-12-18)
with `RegionalArchitectureTests`, `game-map-sites` and `editor-towns`. Compare the market, tavern and dwelling
at travel zoom with a nearby town and in open country.

Check [river drops and sheltered water](decisions/presentation.md#adr-634-river-drops-and-sheltered-water-2026-12-18)
with `RiverReachTests`, `editor-coasts` and `editor-landscape-stamps`. Check a raised river mouth and a low beach at game zoom.

Review [entrance paths and roadside details](decisions/presentation.md#adr-632-roadside-details-and-entrance-paths-2026-12-18)
in `game-roads`, `editor-roads` and `editor-landscape-stamps`. Check the gate at travel zoom and after changing viewers.

Check the [cartographic minimap](decisions/presentation.md#adr-633-cartographic-minimap-2026-12-18) in `game-minimap`
and `editor-minimap` at HUD size. Use `game-fog-memory` for remembered sites and `game-map-camera` for the rotated outline.

The [landscape library](../docs/design/tools.md#editor-stamps) uses [built-in stamps](decisions/random-maps-and-editor.md#adr-631-built-in-landscape-stamps-2026-12-18).
Check approaches with `LandscapeStampTests` and placement with `editor-landscape-stamps` when changing the layouts.

[Adventure buildings and faction towns](decisions/presentation.md#adr-627-adventure-buildings-and-faction-towns-2026-12-18)
use the [site generator](../docs/technical/development.md#nature-models). Compare the game and editor
against the [faction paintings](../docs/content/faction-art.md), especially the gate and skyline at travel zoom.

[Plant communities and terrain detail](decisions/presentation.md#adr-625-plant-communities-and-terrain-detail-2026-12-18)
and [environmental motion](decisions/presentation.md#adr-717-living-ground-cover-and-regional-plants-2026-12-20)
cover all six phases of the [ground cover plan](../docs/design/ground-cover-plan.md). Check `game-nature`,
`editor-nature` and `game-route-and-move` at travel and close zoom. Check flight visibility under fog and on Low.

Check [flat beaches and outer banks](decisions/presentation.md#adr-626-flat-beaches-and-outer-banks-2026-12-18)
with `ShorelineTests`, `editor-coasts` and `game-shores`, including water reaching the map edge.
Check [matte ground](decisions/presentation.md#adr-629-matte-ground-and-peat-channels-2026-12-18) in marsh
and cavern light alongside ice and open water.
Check the [cliff rim](decisions/presentation.md#adr-630-terrain-at-the-cliff-rim-2026-12-18)
on snow at travel and close zoom, then rotate the camera in `game-map-cliffs` to see the exposed face.

[Forest edges and foothills](decisions/presentation.md#adr-624-forest-edges-and-foothills-2026-12-18)
use known scenery. Check adjoining woods and banks in `ForestCanopyTests`, crown silhouettes in
`game-material-grove`, and fallen timber and exposed shelves in `game-material-deadwood` and `game-ridges`.

[Skylight and aerial perspective](decisions/presentation.md#adr-621-skylight-and-aerial-perspective-2026-12-18) follow the explored air. Compare the same town in `game-day`, `game-dusk` and `game-graphics`. Check [weathered cliff faces](decisions/presentation.md#adr-622-weathered-cliff-faces-2026-12-18) on the diagonal shore in `editor-coasts`.

[Working hamlets](decisions/presentation.md#adr-618-working-hamlets-2026-12-18) use the existing yard batches. Check mill motion with the river layer on and off, smoke under fog and cloth at the weaver and dyer.

[Resource piles and collectables](decisions/presentation.md#adr-615-resource-pile-animation-and-pickup-light-2026-12-18) share the mines' effects and a softer pickup light. Check against artifacts in `game-pickups` and removal in `game-pickup-arrival`.

[Water detail and sparse bridges](decisions/presentation.md#adr-614-water-detail-and-sparse-bridges-2026-12-18) share the game and editor path layers. Check bridge spacing and fit in `BridgeSitesTests`, waterlines in `game-shores` and `editor-coasts`, and path visibility in `editor-layers`.

[Cliff mist](decisions/presentation.md#adr-620-foreground-cliff-wisps-2026-12-18) can be checked in `game-cliff-wisps` (fixed camera), `game-map-cliffs` (rotation and zoom), `game-map-edge` (live switch) and `game-map-frame` (saved frame with clouds).

[Terrain relief and rock formations](decisions/presentation.md#adr-609-terrain-relief-and-rock-formations-2026-12-18) share the adventure surface in game and editor. Check ridges, waterlines, roads and brush edits in `game-ridges`, `editor-coasts` and `editor-heights`.

Game debug builds show a live FPS counter below the resource bar. F3 still controls the detailed budget panel independently.

[Snow on fixed objects](decisions/presentation.md#adr-606-snow-on-fixed-map-objects-2026-12-17) covers towns, mines and landmarks. Check roof colour, exposed resource seams and nearby pickups in winter scenes.

[Object surroundings](decisions/presentation.md#adr-605-object-surroundings-on-the-drawn-map-2026-12-17) follow drawn footprints and viewer knowledge. Check for unchanged terrain under collectables in game-pickups and editor-pickups.

[Winter scenery](decisions/presentation.md#adr-604-snow-on-nature-models-2026-12-17) uses terrain-driven snow cover and conifers. The generator favours treeline stands on snow.

[Adventure map labels](decisions/presentation.md#adr-602-optional-labels-at-explored-entrances-2026-12-17) are opt-in and follow entrance exploration for each player.

[Scenery loading](decisions/presentation.md#adr-601-reuse-prepared-ground-plants-2026-12-17) reuses the ground catalog's prepared plant meshes on map reveal.

[Mines and deposits](decisions/adventure-map.md#adr-599-outside-mine-entrances-2026-12-17) have 18 [compact architectural models](decisions/presentation.md#adr-603-compact-mine-architecture-2026-12-17) and a passable outside entrance that can hold one neutral guard. Resource fragments share the loose pile finishes. [Site angles](decisions/presentation.md#adr-608-resource-visibility-and-site-angles-2026-12-18) follow the tile across state changes. The [sawmill](decisions/presentation.md#adr-607-dry-land-sawmill-2026-12-17) moves its frame saw and sheds shavings only while working. [Mine animations](decisions/presentation.md#adr-611-mine-motion-and-smoke-visibility-2026-12-18) distinguish working sites, ruins and veins. Smoke follows the fog mask. Maps use format 52.

[Road rendering](decisions/presentation.md#adr-600-shaped-roadbeds-and-regional-wear-2026-12-17) uses terrain cuts, regional surface wear, linked wheel tracks and roadside vegetation.

[River rendering](decisions/presentation.md#adr-598-curved-rivers-and-visible-currents-2026-12-17) includes recessed beds, regional banks, springs, pools and uninterrupted currents at road crossings.

[Artifact tiers](../docs/content/artifacts.md#how-artifacts-work) include Treasure below Minor.
Set pieces stay green (ADR-596).

[Random maps](../docs/design/random-maps.md#pipeline) use curved zone borders in generator v36 (ADR-597).
Check Duel for broad bends, Free for All for mirrored curves and 2v2 for short crossings.

[Hero selection](../docs/design/presentation.md#camera-and-ui) uses five animated effects (ADR-595).
Check selection against the route in game-route-and-move and terrain in game-ridges.

The [adventure map palette](../docs/design/presentation.md#art-direction) uses terrain-specific patches
(ADR-589, ADR-591). Check game-ridges for desert transitions and editor-coasts for the waterline.
The [material probe](../docs/technical/development.md#deadwood-finish) covers mirrored scenery (ADR-594)
and checks shutdown for leaks in both apps.

The [map pickups](decisions/presentation.md#adr-587-modeled-pickups-2026-12-17) include 16 base models from `tools/pickup-models.py`.
[All 117 catalog artifacts](decisions/presentation.md#adr-592-named-artifact-models-and-shared-rarity-colours-2026-12-17)
use individual models from `tools/artifact-models.py` and the inventory rarity colours.

- The [master material library](../docs/papers/material-closeout.md) covers 19 models and 20 finishes (ADR-584 through ADR-586, ADR-593). Follow the [pipeline](../docs/technical/development.md#deadwood-finish) for new users. [Scenery variation and culling](../docs/papers/material-range.md) preserve gameplay inputs. Benchmark editor hardware separately (ADR-590).

- Apply the [adventure map readability guidelines](../docs/design/presentation.md#adventure-map-readability) (ADR-582).
  For ADR-583 use game-random-map, game-map-camera, game-auto-combat, game-ridges, game-pickup-arrival and game-roads.

- Adventure routes use D1 wisps and V2 signs (ADR-581). See [presentation](../docs/design/presentation.md) and the game-route-and-move and game-town-route smoke checks.

- The [asset pipeline](../docs/technical/development.md) keeps the 23 reviewed originals on their own meshes. See `ReviewedOriginalsUseTheirOwnMeshes` for their IDs. Keep the 1024 px finishes, placement masks and canopy wind bindings intact when changing `TerrainArt` or `ScreeArt`.

- Generator v34 and the shared adventure map view use [water by shoreline](../docs/design/presentation.md) (ADR-580). Check `editor-coasts` and `game-shores` for waves and shoreline transitions.

- Check startup graphics and sound with `game-start-settings`, contextual cursors and pickup timing with `game-pickup-arrival`, and shared scenery with `editor-shared-scenery`. Check shared gravel, cypresses and tors in the scenery-models fixtures at both texture sizes. See [presentation](../docs/design/presentation.md) and [asset intake](../docs/technical/development.md).

- [Environment gaps](../docs/content/environment-gaps.md) distinguishes named landscape variants from nature pack coverage. Use the regional-landmarks smoke fixture for the six priority grounds.

- Adventure guards use the [portrait mesh pipeline](../tools/guards/README.md) (ADR-578). Regenerate both texture sets after changes to creature art.

- Zone atmospheres use map v51 and template v14 (ADR-574). The [game UI review](../docs/papers/game-ui-review-2026-12-14.md) has accepted visual directions and shared rules (ADR-575, ADR-576). Follow the screen exceptions in ADR-577. The roadmap distinguishes finished screens from partial work. Setup, campaigns, lobby, hero comparisons, intelligence, town services and combat still need work.
- Hero type labels use Might and Magic through HeroClass.DisplayName(). Keep Warrior and Mage as stable data identifiers.
- All 173 [reviewed creature portraits](../docs/content/art/creature-portrait-review-2026-12-15-round3.csv) are approved and applied. The remaining 16 creatures retain their original art. The local review is in `.shots/portraits/review.html`.

- Terrain mesh and placement share `LandscapeSurface` (ADR-573). Preserve the waterline and partial redraws.
- Roads use world-space materials and shared bends. For map startup order see ADR-572.

- All apps use Godot 4.8 .NET (ADR-569). Import each app separately after upgrading. Check the logs even on exit 0.

- Phases 0–4 are closed in code. Phase 5 covers content and polish. Phase 6 has started with campaigns and
  story events (ADR-241, ADR-242). LAN, arena and tournament play are implemented.
- [Landscape variants](../src/Core/data/scenery-variants.csv), resource sites, obelisk, scatter and moss grass
  are in place (ADR-571). See [regional plants](../docs/content/environment-gaps.md) for coverage and
  [the model pipeline](../docs/technical/development.md#nature-models) for rebuilding. Generator weights are unchanged.
- Parallel smoke checks now fail on timeouts and resource leaks (ADR-566). Clutter loads once on the calling thread.
  Check startup cost when changing model loading. See [Choosing checks](../docs/technical/development.md#choosing-checks)
  and the gameplay, playtesting, asset and release skills in `.agents/skills/`.

## Open work

- [Decided, to build](roadmap.md#decided-to-build) lists garrison visibility on capture (MAP-38, ADR-520).
  Check fog, compare simulator runs and inspect golden games.
- The [fourth code review](../docs/papers/code-health-plan-2026-12-11.md) has delivered phases 0–5 (ADR-567, ADR-568).
  Its [quest checks](../docs/papers/code-health-plan-2026-12-11.md#quest-routes-under-fog) cover LAN joins,
  hidden stage changes and rediscovery (ADR-686). Use matching LAN builds for the updated view schema.
  The [rendering decision](../docs/papers/code-health-plan-2026-12-11.md#remaining-work) remains open. Map format 50 tracks removed hero ids.
- See the [roadmap](roadmap.md#code-health-fifth-review-report) for the remaining fifth review work on rendering, the editor, CI and structure.
- Balance needs measurements for tier 5 and ability upgrades (ADR-507, `sim worth`). On prologue seed 1 the
  main armies can stall at 1.2 to 1. Border Watch's story is provisional.
- Human checks remain for a full Ember March game, the prologue lessons and balance (ADR-474), and the
  [editor workspace](../docs/papers/editor-plan.md) including the 15-minute first-use test (ADR-279).
  Town screen questions TOWN-14 through TOWN-23 are answered (ADR-291, ADR-292). See the roadmap for unfinished UI work.
