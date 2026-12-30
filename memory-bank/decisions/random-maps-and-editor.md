# Decisions: Random maps and the map editor

**Covers**: Templates and the generator, scenery density, relief, the standalone editor and the template editor.

**Current rules**: [docs/design/random-maps.md](../../docs/design/random-maps.md), [docs/design/tools.md](../../docs/design/tools.md). The design and technical docs state the rules as they are now; the ADRs below are the reasons and the history. A later ADR can change an earlier one: check the status and the [index](README.md) before relying on one.

| ADR | Title | Status |
|---|---|---|
| [015](#adr-015-editor-edits-are-undoable-commands-over-a-scenario-gamestate) | Editor edits are undoable commands over a scenario GameState | accepted |
| [023](#adr-023-standalone-editor-template-based-random-maps-in-both-game-and-editor) | Standalone editor; template-based random maps in both game and editor | accepted |
| [064](#adr-064-random-map-generation-project-layout-and-seed-streams-2026-10-17) | Random map generation: project layout and seed streams (2026-10-17) | accepted |
| [086](#adr-086-random-maps-on-the-new-game-screen-2026-10-28) | Random maps on the new-game screen (2026-10-28) | implemented |
| [087](#adr-087-generate-from-template-in-the-map-editor-2026-10-28) | "Generate from template" in the map editor (2026-10-28) | implemented |
| [117](#adr-117-phase-4-close-out-whole-map-fairness-teams-28-mirrored-templates-the-eight-player-template-the-template-editor-adr-064-adr-070-adr-071-adr-073-2026-11-03) | Phase 4 close-out: whole-map fairness, teams 2–8, mirrored templates, the eight-player template, the template editor (ADR-064, ADR-070, ADR-071, ADR-073, 2026-11-03) | implemented; "no undo" superseded by ADR-250 |
| [157](#adr-157-more-scenery-on-random-maps-denser-by-terrain-adr-077-2026-11-09) | More scenery on random maps, denser by terrain (ADR-077, 2026-11-09) | implemented; partly superseded by ADR-416 |
| [181](#adr-181-adventure-map-relief-a-height-per-map-set-by-the-generator-and-the-editor-adr-011-adr-075-2026-11-12) | Adventure map relief: a height per map, set by the generator and the editor (ADR-011, ADR-075, 2026-11-12) | accepted |
| [182](#adr-182-map-37-answered-how-the-relief-is-stored-generated-and-edited-adr-075-adr-174-adr-181-2026-11-13) | MAP-37 answered: how the relief is stored, generated and edited (ADR-075, ADR-174, ADR-181, 2026-11-13) | implemented; water and rock superseded by ADR-478 |
| [247](#adr-247-map-and-template-editor-overhaul-a-creator-app-workspace-planned-in-seven-steps-owner-adr-015-adr-023-adr-117-2026-11-20) | Map and template editor overhaul: a creator-app workspace, planned in seven steps (owner, ADR-015, ADR-023, ADR-117, 2026-11-20) | implemented |
| [250](#adr-250-edit-1--edit-12-answered-the-editor-plans-proposals-adopted-template-undo-scenery-rotation-new-map-content-owner-adr-117-adr-247-2026-11-20) | EDIT-1 … EDIT-12 answered: the editor plan's proposals adopted; template undo; scenery rotation; new map content (owner, ADR-117, ADR-247, 2026-11-20) | accepted |
| [251](#adr-251-map-resize-reframes-the-map-in-place-stamps-are-fragments-in-a-file-format-of-their-own-edit-8-adr-015-adr-250-2026-11-21) | Map resize reframes the map in place; stamps are fragments in a file format of their own (EDIT-8, ADR-015, ADR-250, 2026-11-21) | implemented |
| [252](#adr-252-scenery-has-an-orientation-stored-in-map-format-43-scatter-is-the-generators-scenery-choice-run-through-the-editor-session-edit-6-adr-079-adr-157-adr-174-adr-250-2026-11-21) | Scenery has an orientation, stored in map format 43; scatter is the generator's scenery choice run through the editor session (EDIT-6, ADR-079, ADR-157, ADR-174, ADR-250, 2026-11-21) | implemented |
| [253](#adr-253-the-object-browser-lists-entries-built-in-the-core-the-object-tool-places-its-choice-edit-1-adr-166-adr-250-2026-11-21) | The object browser lists entries built in the core; the Object tool places its choice (EDIT-1, ADR-166, ADR-250, 2026-11-21) | implemented |
| [254](#adr-254-thumbnails-are-renders-of-the-placeholder-model-cached-by-its-hash-the-inspector-has-six-parts-and-computed-jump-links-edit-1-adr-223-adr-245-adr-253-2026-11-21) | Thumbnails are renders of the placeholder model cached by its hash; the inspector has six parts and computed jump links (EDIT-1, ADR-223, ADR-245, ADR-253, 2026-11-21) | implemented |
| [255](#adr-255-multi-edit-writes-one-object-property-to-several-objects-of-one-kind-as-one-all-or-nothing-step-pickers-are-searchable-picture-grids-edit-1-adr-223-adr-245-adr-254-2026-11-21) | Multi-edit writes one object property to several objects of one kind as one all-or-nothing step; pickers are searchable picture grids (EDIT-1, ADR-223, ADR-245, ADR-254, 2026-11-21) | implemented |
| [256](#adr-256-the-map-settings-are-one-window-with-tabs-over-the-editor-each-tab-one-of-the-settings-panels-edit-1-adr-250-adr-255-2026-11-21) | The map settings are one window with tabs over the editor, each tab one of the settings panels (EDIT-1, ADR-250, ADR-255, 2026-11-21) | implemented |
| [257](#adr-257-the-map-content-rumours-a-players-factions-object-names-and-custom-heroes-in-one-format-bump-edit-12-adr-250-adr-256-2026-11-21) | The map content: rumours, a player's factions, object names and custom heroes, in one format bump (EDIT-12, ADR-250, ADR-256, 2026-11-21) | implemented |
| [258](#adr-258-the-maps-texts-one-core-list-with-a-setter-each-and-the-texts-tab-edit-11-adr-256-adr-257-2026-11-21) | The map's texts: one core list with a setter each, and the Texts tab (EDIT-11, ADR-256, ADR-257, 2026-11-21) | implemented |
| [259](#adr-259-the-new-map-wizard-and-the-empty-state-adr-250-adr-087-2026-11-21) | The new-map wizard and the empty state (ADR-250, ADR-087, 2026-11-21) | implemented |
| [260](#adr-260-the-editors-camera-framing-and-bookmarks-adr-022-adr-250-2026-11-21) | The editor's camera: framing and bookmarks (ADR-022, ADR-250, 2026-11-21) | implemented |
| [261](#adr-261-the-editors-minimap-and-go-to-adr-260-2026-11-21) | The editor's minimap and Go to (ADR-260, 2026-11-21) | implemented |
| [262](#adr-262-the-editors-layers-adr-250-2026-11-21) | The editor's layers (ADR-250, 2026-11-21) | implemented |
| [263](#adr-263-the-map-analysis-in-the-core-adr-117-adr-250-2026-11-21) | The map analysis in the core (ADR-117, ADR-250, 2026-11-21) | implemented |
| [264](#adr-264-the-editors-overlays-adr-262-adr-263-2026-11-21) | The editor's overlays (ADR-262, ADR-263, 2026-11-21) | implemented |
| [265](#adr-265-fix-its-for-the-maps-problems-adr-250-2026-11-21) | Fix-its for the map's problems (ADR-250, 2026-11-21) | implemented |
| [266](#adr-266-the-fairness-report-and-the-exports-adr-263-2026-11-21) | The fairness report and the exports (ADR-263, 2026-11-21) | implemented |
| [267](#adr-267-play-test-from-the-editor-adr-250-2026-11-21) | Play-test from the editor (ADR-250, 2026-11-21) | implemented |
| [268](#adr-268-template-undo-edit-2-adr-250-2026-11-21) | Template undo (EDIT-2, ADR-250, 2026-11-21) | implemented |
| [269](#adr-269-template-files-adr-250-2026-11-21) | Template files (ADR-250, 2026-11-21) | implemented |
| [270](#adr-270-the-template-graph-zone-cards-labelled-connections-grid-align-and-spread-adr-117-adr-250-2026-11-21) | The template graph: zone cards, labelled connections, grid, align and spread (ADR-117, ADR-250, 2026-11-21) | implemented |
| [271](#adr-271-the-template-graphs-selection-and-clipboard-adr-268-adr-270-2026-11-21) | The template graph's selection and clipboard (ADR-268, ADR-270, 2026-11-21) | implemented |
| [272](#adr-272-template-mirror-tools-adr-117-adr-271-2026-11-21) | Template mirror tools (ADR-117, ADR-271, 2026-11-21) | implemented |
| [273](#adr-273-the-template-inspectors-pickers-and-zone-presets-adr-117-adr-250-2026-11-21) | The template inspector's pickers and zone presets (ADR-117, ADR-250, 2026-11-21) | implemented |
| [274](#adr-274-the-template-preview-and-generate-many-adr-087-adr-117-2026-11-21) | The template preview and Generate many (ADR-087, ADR-117, 2026-11-21) | implemented |
| [275](#adr-275-the-shortcut-editor-adr-250-2026-11-21) | The shortcut editor (ADR-250, 2026-11-21) | implemented |
| [276](#adr-276-the-editors-f1-help-made-from-the-design-documents-adr-250-2026-11-21) | The editor's F1 help, made from the design documents (ADR-250, 2026-11-21) | implemented |
| [277](#adr-277-the-editors-ui-scale-and-contrast-adr-250-2026-11-21) | The editor's UI scale and contrast (ADR-250, 2026-11-21) | implemented |
| [278](#adr-278-the-editors-timing-on-a-large-map-adr-250-2026-11-21) | The editor's timing on a large map (ADR-250, 2026-11-21) | implemented |
| [279](#adr-279-a-first-map-without-a-manual-adr-250-2026-11-21) | A first map without a manual (ADR-250, 2026-11-21) | implemented |
| [280](#adr-280-the-editor-overhaul-closed-adr-247-2026-11-22) | The editor overhaul closed (ADR-247, 2026-11-22) | implemented |
| [281](#adr-281-content-from-pictures-short-lists-from-drop-downs-adr-255-2026-11-22) | Content from pictures, short lists from drop-downs (ADR-255, 2026-11-22) | implemented |
| [282](#adr-282-side-bars-one-panel-per-region-and-the-plans-check-edit-1-2026-11-22) | Side bars, one panel per region, and the plan's check (EDIT-1, 2026-11-22) | implemented |
| [283](#adr-283-the-measure-tool-edit-1-2026-11-22) | The Measure tool (EDIT-1, 2026-11-22) | implemented |
| [286](#adr-286-context-menus-the-object-tools-random-variant-and-road-snapping-edit-1-2026-11-22) | Context menus; the Object tool's random variant and road snapping (EDIT-1, 2026-11-22) | implemented |
| [287](#adr-287-the-other-level-ghosted-in-the-map-view-the-height-brushs-falloff-edit-1-2026-11-22) | The other level ghosted in the map view; the height brush's falloff (EDIT-1, 2026-11-22) | implemented |
| [288](#adr-288-the-editor-apps-composers-edit-1-2026-11-22) | The editor app's composers (EDIT-1, 2026-11-22) | implemented |
| [290](#adr-290-the-plans-second-check-link-arrows-escape-the-problems-culprit-and-background-fairness-edit-1-2026-11-22) | The plan's second check: link arrows, Escape, the problem's culprit and background fairness (EDIT-1, 2026-11-22) | implemented |
| [416](#adr-416-free-paths-obstacle-fill-and-large-scenery-on-random-maps-adr-157-2026-11-29) | Free paths, obstacle fill and large scenery on random maps (ADR-157, 2026-11-29) | implemented |
| [417](#adr-417-random-map-density-the-owners-answers-to-rmg-14--rmg-22-owner-2026-11-29) | Random map density: the owner's answers to RMG-14 … RMG-22 (owner, 2026-11-29) | accepted |
| [418](#adr-418-treasure-by-density-in-piles-in-pockets-behind-one-guard-adr-064-adr-417-2026-11-29) | Treasure by density, in piles, in pockets behind one guard (ADR-064, ADR-417, 2026-11-29) | implemented |
| [419](#adr-419-new-object-families-map-dwellings-spell-boxes-seers-huts-and-signs-rmg-19-adr-417-adr-418-2026-11-29) | New object families: map dwellings, spell boxes, Seer's Huts and signs (RMG-19, ADR-417, ADR-418, 2026-11-29) | implemented |
| [420](#adr-420-the-maps-monster-strength-multiplies-every-generated-guard-rmg-17-adr-417-2026-11-29) | The map's monster strength multiplies every generated guard (RMG-17, ADR-417, 2026-11-29) | implemented |
| [422](#adr-422-the-shipped-templates-by-density-the-guard-thresholds-and-the-density-target-adr-417-adr-418-2026-11-29) | The shipped templates by density, the guard thresholds and the density target (ADR-417, ADR-418, 2026-11-29) | implemented |
| [424](#adr-424-four-new-templates-three-crowns-six-banners-frostheart-and-deep-roots-adr-417-adr-422-2026-11-29) | Four new templates: Three Crowns, Six Banners, Frostheart and Deep Roots (ADR-417, ADR-422, 2026-11-29) | implemented |
| [425](#adr-425-the-dense-maps-view-scenery-culled-by-square-ground-clutter-with-its-setting-the-editors-timing-on-a-dense-192-map-rmg-20-adr-417-2026-11-29) | The dense map's view: scenery culled by square, ground clutter with its setting, the editor's timing on a dense 192 map (RMG-20, ADR-417, 2026-11-29) | implemented |
| [427](#adr-427-mirrored-zones-keep-their-landmarks-the-step-8-reviews-fixes-adr-425-2026-11-29) | Mirrored zones keep their landmarks; the step 8 review's fixes (ADR-425, 2026-11-29) | implemented; stand-in partly superseded by ADR-560 |
| [434](#adr-434-ground-clutter-at-40--of-its-first-density-owner-adr-425-2026-11-29) | Ground clutter at 40 % of its first density (owner, ADR-425, 2026-11-29) | implemented |
| [478](#adr-478-water-and-cliffs-a-water-surface-over-shallow-and-deep-beds-cliffs-rising-from-the-walkable-ground-lakes-as-water-walkable-ground-shown-smooth-owner-adr-182-adr-209-2026-12-04) | Water and cliffs: a water surface over shallow and deep beds, cliffs rising from the walkable ground, lakes as water, walkable ground shown smooth (owner, ADR-182, ADR-209, 2026-12-04) | implemented, superseded in part by ADR-847 |
| [483](#adr-483-smooth-diagonal-shores-and-banks-cliff-coasts-the-shoreline-above-the-water-as-a-cliffs-lip-the-generator-rings-some-lakes-with-cliffs-owner-adr-478-2026-12-05) | Smooth diagonal shores and banks; cliff coasts: the shoreline above the water as a cliff's lip; the generator rings some lakes with cliffs (owner, ADR-478, 2026-12-05) | implemented |
| [527](#adr-527-a-templates-counts-and-values-have-ceilings-and-a-zone-stops-at-its-first-mine-without-room-adr-023-adr-269-2026-12-12) | A template's counts and values have ceilings, and a zone stops at its first mine without room (ADR-023, ADR-269, 2026-12-12) | implemented |
| [533](#adr-533-the-editors-stroke-costs-what-it-touches-and-the-editor-opens-the-shown-level-first-adr-478-adr-483-adr-521-2026-12-12) | The editor's stroke costs what it touches, and the editor opens the shown level first (ADR-478, ADR-483, ADR-521, 2026-12-12) | superseded by ADR-670 |
| [537](#adr-537-the-generators-hot-paths-searches-on-flat-arrays-fairness-beside-relief-the-first-two-attempts-side-by-side-every-map-as-it-was-adr-424-adr-521-2026-12-12) | The generator's hot paths: searches on flat arrays, fairness beside relief, the first two attempts side by side, every map as it was (ADR-424, ADR-521, 2026-12-12) | implemented; amends ADR-424 |
| [540](#adr-540-the-editors-and-the-setup-screens-waits-random-maps-made-on-a-task-the-validator-only-in-the-problems-panel-adr-532-adr-533-2026-12-12) | The editor's and the setup screens' waits: random maps made on a task, the validator only in the Problems panel (ADR-532, ADR-533, 2026-12-12) | implemented |
| [550](#adr-550-fairness-rules-in-the-template-each-measure-enforced-advisory-or-off-eight-kingdoms-treasure-advisory-owner-map-39-adr-071-adr-117-adr-537-2026-12-12) | Fairness rules in the template: each measure enforced, advisory or off; Eight kingdoms' treasure advisory (owner, MAP-39, ADR-071, ADR-117, ADR-537, 2026-12-12) | implemented |
| [551](#adr-551-small-fairness-gaps-are-repaired-before-an-attempt-is-thrown-away-owner-map-39-adr-117-adr-537-adr-550-2026-12-12) | Small fairness gaps are repaired before an attempt is thrown away (owner, MAP-39, ADR-117, ADR-537, ADR-550, 2026-12-12) | implemented |
| [555](#adr-555-like-grows-by-like-in-the-obstacle-fill-landmark-kinds-a-few-a-fill-generator-version-28-owner-adr-157-adr-416-adr-425-adr-554-2026-12-13) | Like grows by like in the obstacle fill; landmark kinds a few a fill; generator version 28 (owner, ADR-157, ADR-416, ADR-425, ADR-554, 2026-12-13) | implemented |
| [557](#adr-557-resource-piles-at-a-mines-entrance-template-format-v13-generator-version-29-owner-rmg-23-adr-034-adr-117-adr-418-adr-550-adr-551-2026-12-13) | Resource piles at a mine's entrance; template format v13; generator version 29 (owner, RMG-23, ADR-034, ADR-117, ADR-418, ADR-550, ADR-551, 2026-12-13) | implemented |
| [560](#adr-560-the-village-models-medieval-hamlet-iiiv-and-rural-equipment-iii-the-farmyard-kind-the-village-group-landmarks-capped-across-a-mirrored-zone-and-a-zones-seals-generator-version-30-owner-adr-117-adr-425-adr-427-adr-554-adr-555-2026-12-13) | The village models: Medieval Hamlet II–IV and Rural Equipment I–II, the farmyard kind, the village group; landmarks capped across a mirrored zone and a zone's seals; generator version 30 (owner, ADR-117, ADR-425, ADR-427, ADR-554, ADR-555, 2026-12-13) | implemented |
| [561](#adr-561-the-fells-and-backwater-models-drowned-reaches-shallow-backwater-iii-and-the-five-tundra-packs-the-backwater-tor-and-treeline-kinds-a-waterline-seat-stony-clutter-from-the-catalog-generator-version-31-owner-adr-554-adr-555-adr-560-2026-12-13) | The fells and backwater models: Drowned Reaches, Shallow Backwater I–II and the five tundra packs; the backwater, tor and treeline kinds, a waterline seat, stony clutter from the catalog; generator version 31 (owner, ADR-554, ADR-555, ADR-560, 2026-12-13) | implemented |
| [562](#adr-562-the-thin-grounds-models-twelve-packs-for-sand-beach-wasteland-and-the-cursed-lands-the-scrub-shore-blight-and-graveyard-kinds-flowers-on-more-grounds-the-clutter-on-the-light-texture-set-generator-version-32-owner-adr-552-adr-554-adr-555-adr-561-2026-12-13) | The thin grounds' models: twelve packs for sand, beach, wasteland and the cursed lands; the scrub, shore, blight and graveyard kinds, flowers on more grounds, the clutter on the light texture set; generator version 32 (owner, ADR-552, ADR-554, ADR-555, ADR-561, 2026-12-13) | implemented; budgets settled by ADR-563 |
| [564](#adr-564-the-ridges-and-red-rock-models-ten-packs-for-the-wasteland-rocky-ground-sand-and-the-cursed-lands-the-butte-kind-generator-version-33-owner-adr-554-adr-561-adr-562-adr-563-2026-12-14) | The ridges and red-rock models: ten packs for the wasteland, rocky ground, sand and the cursed lands; the butte kind; generator version 33 (owner, ADR-554, ADR-561, ADR-562, ADR-563, 2026-12-14) | implemented |
| [597](#adr-597-curved-zone-borders-2026-12-17) | Curved zone borders (2026-12-17) | implemented |
| [631](#adr-631-built-in-landscape-stamps-2026-12-18) | Built-in landscape stamps (2026-12-18) | implemented |
| [637](#adr-637-geography-aware-generation-2026-12-18) | Geography-aware generation (2026-12-18) | implemented |
| [670](#adr-670-visible-area-first-editor-opening-and-resumable-level-builds-adr-533-adr-521-2026-12-19) | Visible-area-first editor opening and resumable level builds (ADR-533, ADR-521, 2026-12-19) | implemented; representative-hardware performance follow-up open |
| [674](#adr-674-labeled-random-map-setup-and-retry-without-losing-settings-2026-12-20) | Labeled random-map setup and retry without losing settings (2026-12-20) | implemented; rendered review open |
| [676](#adr-676-one-searchable-new-game-map-browser-with-cached-preview-2026-12-20) | One searchable new-game map browser with cached preview (2026-12-20) | implemented; rendered review open |
| [693](#adr-693-smaller-editor-terrain-chunks-and-dock-culling-2026-12-20) | Smaller editor terrain chunks and dock culling (2026-12-20) | implemented, rollout on hold |
| [795](#adr-795-local-variation-in-natural-scenery-and-generator-version-41-2026-12-27) | Local variation in natural scenery and generator version 41 (2026-12-27) | implemented |
| [796](#adr-796-natural-scenery-details-on-repeated-footprints-and-generator-version-42-2026-12-27) | Natural scenery details on repeated footprints and generator version 42 (2026-12-27) | implemented |
| [813](#adr-813-place-working-scenery-beside-its-settlement-2026-12-28) | Place working scenery beside its settlement (2026-12-28) | implemented |
| [818](#adr-818-place-optional-routes-and-challenges-on-settled-scenario-layouts-2026-12-28) | Place optional routes and challenges on settled scenario layouts (2026-12-28) | implemented |


### ADR-015: Editor edits are undoable commands over a scenario GameState
**Status**: accepted (2026-10-15)
The editor edits the same `GameState` type the game starts from. This avoids a second map model.
Each edit is an execute/undo closure pair recorded in `UndoHistory`. Commands publish domain events,
so editor views reuse game views.

### ADR-023: Standalone editor; template-based random maps in both game and editor
**Status**: accepted (2026-10-15); output refined by ADR-064 (a scenario `GameState`, saveable via `MapConverter.ToDocument`)
The map editor stays a separate app. Random maps are generated from **templates** (HotA-style zone
graphs: zones with towns, richness, treasure and monster strength, plus guarded connections). Templates
are authored in the editor's template editor. The game generates from any available template on its
new-game screen; the editor generates into an editable map. Generation lives in a new engine-free
project `EternalWars.Core.Generation`, is deterministic from its inputs, and outputs a plain
`MapDocument`, so generated and hand-made maps share one pipeline.

### ADR-064: Random map generation: project layout and seed streams (2026-10-17)
**Status**: accepted; stages 1–6 and the scenario assembly implemented (layout, terrain, connections, towns/mines, roads, treasure; `MapGenerator`); the retries raised to 15 sub-seeds by ADR-424;
validation of the whole map, mirroring and the new-game screen pending
- `src/Core/EternalWars.Core.Generation` exists (engine-free, warning-free like every core project). It references `Core.Domain`
  only; `Core.Data` references it (template file format). It is a dependency of the tests, and later of the `sim` tool and the apps.
- **Refines ADR-023**: the generator outputs a **scenario `GameState`** (never started: the same object the map editor works on),
  not a `MapDocument`, because `Core.Generation` must not depend on `Core.Data`. `MapConverter.ToDocument(GameState)` turns it
  into the ordinary map file, and the game starts it directly. Generated and hand-made maps still share one pipeline.
- **Seed streams** (`SeedStreams`): each pipeline step draws from its own `GameRandom` derived from the map seed, the step's name and
  an optional index (a zone, a player), with a fixed FNV-1a hash. Tuning or adding a step does not change the numbers other steps
  see, so a seed keeps reproducing the same map where nothing it depends on changed. The pinned test values must change only with
  a generator version bump (shared seeds break).
- Generation never touches `GameState.Random`; the finished map's game starts with the seed of the game options as usual.
- Planned order: template model and validator, zone layout, terrain, borders, connections and guards, towns, mines, treasure,
  monsters, roads, validation (roadmap, Phase 4).

**Template model and file format (2026-10-17)** (`MapTemplate`, `TemplateZone`, `TemplateConnection`, `TemplateValidator`; files `*.ewtemplate.json`
via `Core.Data/Templates/TemplateSerializer`, format version 1; the shipped ones are embedded from
`EternalWars.Godot.Assets/data/templates`, listed by `BuiltInTemplates`; first one: `duel`). Decisions taken for the first version:
- **Zone size is a relative weight** (at least 1): the layout will give every zone a share of the map in proportion.
- **Guard strength is army power** (`GuardValue`, creature value × count, the AI's measure); monster strength of a zone is
  `None / Weak / Average / Strong`, mapped to power by the generator later (tune with play-testing).
- **Connections** are `Normal` (guarded passage), `Wide` (unguarded) or `Gate` (a pair of linked two-way gates, the only way
  across levels). Not in the first version: portals, optional or random connections and mirroring (the format version allows adding them).
- **Start zones**: exactly `MaxPlayers` of them (`PlayerStart` for anyone, `AiStart` computer only), each with a distinct owner slot and at
  least one player town; other zones have no owner and no player towns. `MinPlayers` ≤ players ≤ `MaxPlayers`; with fewer players the generator
  will leave the extra start zones out or neutral (decided with the generator).
- The validator reports **errors** (unusable: broken references, unreachable zones, impassable terrains listed, gate-less level changes,
  start zones that do not match the player count) and **warnings** (zones too small for the smallest size, start zones that differ in size,
  towns, mines, treasure, monsters or distance to their rivals).

**Zone layout, stage 1 (2026-10-17)** (`ZoneLayouter.Layout(template, size, seed, strategy)` → `ZoneLayout`: a zone index per tile and level, text dump,
`UnmetConnections`). Contract: every tile belongs to a zone of its level, every zone is one 4-connected piece, zones get their weight's share of
the map (within about ±40 %), and zones the template joins on one level **touch** (gates need no contact). Deterministic from (template, size, seed,
strategy); it draws only from the `layout` stream per level and uses exact arithmetic (no trigonometry), so it is the same on every platform.
- **Voronoi** (default): a spring model places the zone centres (joined zones attract, all repel; start from a random scatter or from a layered
  embedding with the best connected zone in the middle), then a local search on a 32×32 version of the map (`ZoneLayouter.CoarseSize`; first written here as 48×48) moves centres and swaps zones until every
  connection touches (the objective is the real contact of the area-balanced power diagram), the winner is painted at full size, re-balanced and repaired.
  Make every connection touch on all seeds tried for the shipped templates, including the 4-player wheel graph.
- **Rectangles**: recursive weighted bisection, the cut order a random walk over the zone graph. Blocky, fast, and only good for simple graphs; what it
  cannot make touch is repaired the same way and otherwise reported in `UnmetConnections`.
- **Repair** (`Join`): a connection that still does not touch gets a way cut through other zones along the shortest path, half to each side, through tiles
  those zones can spare without falling apart and that no other contact depends on.
- `sim layout <template> [--size N] [--seed S] [--rects]` prints a layout as text. Second shipped template: `Free for all` (4 players).
- The validator now also refuses a template with a level that has no zone.

**Terrain, borders and obstacles, stage 2 (2026-10-17)** (`TerrainPainter.Paint(template, layout, seed)` → `GeneratedTerrain`: the `AdventureMap`, the layout, `Walls` per pair of
zones and the list of `Obstacles`). User-approved defaults:
- **Terrain**: one main terrain per zone from its `Terrains` list, else the default pool of its level (surface: grass, dirt, rough, highlands, forest floor, sand,
  snow, swamp, wasteland; underground: subterranean, rocky ground, lava); a few patches (3-8 % of the zone each, up to four) of another allowed terrain, or
  dirt / rough / grass for a zone without a list. Terrain is drawn from the `terrain` stream per zone. A start zone's town type is not known at this stage (players pick it at setup), so native terrain is not matched.
- **Borders**: a tile with another zone among its **eight** neighbours becomes `Rock`, so walls are two tiles thick and nothing slips through diagonally (movement is 8-way).
  `Walls` lists the wall tiles per pair of touching zones (a tile at a corner is in several lists): the connections stage cuts its passages there. A walkable pocket a wall
  cuts off is filled in, so each zone keeps one 4-connected walkable piece.
- **Obstacles**: `TemplateZone.Obstacles` (`None / Sparse / Normal / Dense`, default `Sparse`; template format unchanged otherwise): clumps of 2-6 rock tiles, 3 / 8 / 16 per
  thousand tiles of the zone, kept three tiles from the walls and apart from each other; a clump that would cut off part of its zone is dropped (`obstacles` stream).
- `sim layout ... --terrain` prints the painted terrain (map file terrain codes; `#` is rock).

**Connections and their guards, stage 3 (2026-10-17)** (`ConnectionPlacer.Place(template, map, seed)` on a `GeneratedMap`: the terrain of stage 2 plus objects, occupied tiles,
`Passages` and `Problems`). User decisions:
- **Passages per connection are configurable**: `TemplateConnection.Passages` (1 to 8, default 1; one or more, spread along the border at least `max(6, size/12)` tiles apart; the template
  editor will expose it). Extra contact between the zones stays walled. A border too short for all of them gives as many as fit and a problem line.
- **Guards pick a tier by army power with overlapping ranges** (`GuardPicker`): every tier has the counts that look like a guard for it (tier 1: 6–150, 2: 2–80, 3: 1–40, 4: 1–20, 5: 1–10; superseded by the stage 4 addendum below: 6–60, 2–40, 1–25, 1–15, 1–10, `GuardPicker.CountsFor`);
  a creature qualifies when the stack it would need (`value / creature value`) is in its tier's range and within 20 % of the wanted power. So 500 can be about ten tier-1 creatures or
  three tier-2 ones, and 1000 five tier-2 or three tier-3 ones: the same tier in another number, or an adjacent tier. One qualifying creature is drawn (base forms of the playable
  towns and the neutrals), the count is rolled within ±5 %. With none qualifying, the nearest is taken with its count held to the range.
- **Normal** passage: a one-tile way through the wall with the guard on it (`Aggressive` neutral stack, `GuardValue` > 0); **Wide**: the same, five tiles wide (radius 2), never guarded;
  **Gate**: per passage a linked pair of two-way gates (monoliths on one level, subterranean gates across levels), one in each zone, near the border, each with a guard of the full
  value beside its entrance. A passage only opens wall tiles that touch no ground of a third zone (no leaks); if that finds nothing it is allowed to, so a corner contact still opens.
  Thin borders are done first.
- **Layout change**: the Voronoi search now prefers layouts where every connection shares at least about 3 tiles per 32 of map size, taking a layout where all merely touch after 16 tries.
  `sim layout <template> --seeds N` generates N maps (layout, terrain, connections) and lists the ones with problems (Free for all at 96: about 1 in 60 leaves a connection untouched).

**Towns, mines and resources, stage 4 (2026-10-17)** (`SettlementPlacer.Place(template, map, seed)` after the connections; `ZoneGuards` for the strength-to-power table). HoMM3-style defaults
(the user asked for them):
- **Start towns**: each start zone gets `PlayerTowns` (rolled in its range, at least one) in the middle of the zone, as unowned towns of a placeholder type (the zone's first `TownTypes`
  entry, else Haven). `GeneratedMap.Towns` records the player slot of each (`GeneratedTown.Slot`); game setup chooses the type and `GeneratedMap.SetTownType` swaps the town (same id, place,
  garrison) for one of the chosen type, then the owner is set when the scenario is built (last stage).
- **Neutral towns**: `NeutralTowns` in a zone, of a type from its `TownTypes` or any playable town, with a garrison of two stacks that share `ZoneGuards.TownGarrisonValue(monsters)`
  (weak 1500, average 4000, strong 9000; a zone without monsters still gets the weak garrison).
- **Mines**: the zone's minimum of each resource; in a start zone within about 14 tiles of the town and unguarded, elsewhere anywhere in the zone. `TemplateZone.MineGuards`
  (`Auto` default, `Always`, `Never`): auto guards mines outside start zones by the zone's monster strength through the mine's own guard (ADR-034), none when the strength is none.
  Power: weak 800, average 2000, strong 4500, times 1.5 for gold, 1.25 for the rare resources, 1 for lumber and ore.
- **Piles**: `ExtraPiles` per zone, unguarded, drawn 3:2:2:1:1:1 (gold, lumber, ore, crystal, mercury, sulfur); amounts are the defaults of the resource.
- Everything stands on free ground with a free tile all around (towns fall back to no margin in a crowded zone), objects are at least 12 tiles apart for towns, 4 for mines, 3 for piles
  (entrance to entrance), and the zone's entrances must all be reachable from each other or a problem is listed. Guard counts follow `GuardPicker`; its tier ranges are now 6-60, 2-40, 1-25, 1-15, 1-10.
- `sim layout ... --terrain` also shows towns (`T`), mines (`m`), piles (`p`) and lists them; `--seeds N` includes this stage.
**Roads, treasure and the scenario, stages 5–6 and assembly (2026-10-17)** (user answers RMG-1 to RMG-5; `MapGenerator.Generate(template, size, seed)` runs every stage,
`MapGenerator.Build(..., players)` also assembles the scenario):
- **Passages are kept free**: tiles a passage opened are reserved, so no later object stands on them (a mine on an unguarded passage blocked the way before).
- **Roads** (`RoadPlacer`, stage 5, no random draws; RMG-4): every zone has a hub, its first town's entrance or the walkable tile nearest its middle. Roads join the other towns of a zone
  to the hub and every passage to the hubs of both zones, so the zones are joined; where the zone has a town, also its gates and, per resource in `TemplateRoads.Mines`, the mine of that
  resource nearest the hub. Cheapest way over walkable ground, 8 ways, existing road cheaper (roads merge), never through an object's body. Template format **v2** adds
  `roads` (`enabled`, `type` default dirt, `mines` default lumber and ore, `gates` default on); v1 files get the defaults, and saving writes the current version.
  Later objects keep off road tiles.
- **Treasure** (`TreasurePlacer`, stage 6; RMG-1, user accepted the proposal): every band gives `Count` items worth a value drawn in the band. Below 4000 a pile (2 in 3) or a chest;
  from 4000 an artifact (1 in 2: the best tier the value reaches, minor 4000, major 8000, relic 15000, a relic once per map), else a chest or a pile. The generator fixes the contents:
  pile amounts at 1 gold, 100 per lumber or ore, 200 per rare unit (placeholder until marketplace rates, TOWN-2); chests the value as gold, 500 less as experience; the artifact.
- **Treasure guards** (RMG-2 with ADR-065): an item worth more than 1000 in a zone with monsters gets a guard beside it in **Area** mode, 40–60 % of its value × the zone's strength
  (weak 0.75, average 1, strong 1.5), half in start zones. Connection and gate guards stay Classic.
- **No free-roaming monsters** (RMG-3): monsters only guard passages, gates, mines and treasure for now.
- **Scenario assembly** (`ScenarioAssembler`, RMG-5): players in slot order from `PlayerSetup(Slot, Name, IsHuman, TownType, Hero?, Team?)`. A taken slot's towns get the picked type and the
  player as owner; the hero the player **picked at setup** (a hero of that town; none picked: drawn from the town's heroes, stream `heroes`) stands at the first town's entrance with
  one stack of its preferred creature worth about 1000 (placeholder). A slot nobody takes keeps its towns in place, **neutral** (user rule). Refused: no players, a slot taken twice or
  without a town, a human on an AI-only slot, a hero of another town or picked twice, a town that is not playable. The hero choice on the new-game screen is part of the
  new-game screen item (Godot).
- `sim layout ... --terrain` also shows roads (`+`), chests (`c`), artifacts (`a`), Area guards (`A`); `--seeds N` runs every stage (duel at 72: 0 of 40 with problems; Free for all
  at 96: 1 of 40, a crowded zone without room for its neutral town).

**The scenario and native start zones (2026-10-17)** (user answers on RMG-5 and RMG-7):
- **Factions are an input of the generator** in the game: `MapGenerator.Build` resolves "Random" (`PlayerSetup.RandomTown`, stream `factions`) first, then generates with
  the players' towns (`startTowns`, slot → town type). A start zone is painted with a mix of its town's native terrains (`TerrainPainter.NativeTerrains`, intersected with the
  zone's terrain list when that has any of them); other zones follow the template only. Start towns are placed as the picked type at once. Generated in the editor without
  towns, start zones keep the template's terrain and may not match a town chosen later.
- **Start towns**: the default start plus the start zone's `startBuildings` (building id → level) and `startDwellings` (one tier per dwelling, each a line of that tier drawn from
  the seed), template format **v3**; the validator refuses unknown buildings or levels, dwellings among the buildings, more dwellings than the 7-of-9 rule allows, and start
  buildings outside start zones. Without a tier-1 entry, the player's pick (`PlayerSetup.Tier1Dwelling`, chosen on the game creation screen after the faction) is built; a
  computer player, or a player who picked none, gets a random tier-1 dwelling. Every start dwelling opens with a week of creatures, the fort's bonus included (ADR-066).
- **Neutral towns** keep the default start. **A slot nobody takes**: its town stays in place, neutral, with a garrison by the zone's strength (two stacks, as neutral towns).
- **Start hero army** (HoMM3-style, replaces the one-stack placeholder): 2–3 stacks of the town's tier-1 and tier-2 creatures, the preferred creature first when it is one of
  them, 1000–1500 power shared 60/40 or 50/30/20.
- **Problems**: `MapGenerator.GenerateBest` tries the seed, then up to 9 sub-seeds (`AttemptSeed`, deterministic), and keeps the first map without problems; if every attempt
  has some, the one with the fewest, whose problems the new-game screen shows (`GenerationResult`).
- **Rules**: standard (`ScenarioRules.Default`: last team standing, elimination with the 7-day grace period); complexity and fog come with the new-game screen's options. The map
  is named "template size×size #seed".
- **Generator version**: `MapGenerator.Version` (1), bumped when the same inputs would give another map. Game records (format **v3**) carry `GenerationInfo(Template, Size,
  Seed, Attempt, GeneratorVersion)`; `VersionWarning` tells when the seed would give another map with this build. A generated game is saved as an ordinary map
  (`MapConverter.ToDocument`) and replays from it.

**Teams in templates (2026-10-17)** (user answers on RMG-6): a start zone has an optional `team` (format **v4**); start zones with the same number are allies, none = free for all.
The template's teams are the default: `PlayerSetup.Team` changes a player's team on the new-game screen unless the template has `teamsLocked` (then another team is refused and the
game's teams are locked, as for maps, ADR-032). A player with no team gets one of its own, numbered past every team in use. No team fairness checks in the validator (only:
teams on start zones, from 0), and no team rule in the layout: the connections decide where allies are. New starter template **Two against two** (`2v2.ewtemplate.json`, teams
locked): allies share a camp behind their starts and a guarded path between them; the camps meet at a strong front and two contested flanks (128: 0 of 20 maps with problems,
96: 1 of 20, which the retries cover).

**AI games on generated maps and the CI batch (2026-10-17)**: `sim game --template <name|key|file> [--size] [--players]` generates a map per run with
`MapGenerator.Build` (map seed = game seed, all computer players, every town "Random") and lets the adventure AI play it; `--record` keeps the generation info.
`sim maps` is the batch check, run by the CI job `generated-maps` (6 maps per shipped template, 14 days, about 30 s): sizes and player counts cycle (most
players first, so empty slots come up), and a map fails on generator problems after the retries, on a second generation that differs, when a player's hero
cannot walk to another player's start town (passable terrain around blocked cells, through guards and pickups, via gates; other entrances end a route),
on refused AI commands, or when the record does not replay through JSON to the same state. Shipped templates are found by name or file key (`BuiltInTemplates.Keys`:
`2v2`, `duel`, `ffa-4`). Fairness between start zones stays open (RMG-8). First runs: 18 of 18 maps pass, but no game ends within 40 days and heroes stay
at low levels: the AI hardly fights the generated guards (ADR-059 tuning).

**Generate from template in the editor, core (2026-10-17)**: `EditorMapGenerator.Generate(template, size, seed, players?, towns?, catalogs)` returns an
`EditorMap(Scenario, Generation, Issues)`; the editor opens the scenario in a new `MapEditorSession`, like "New" (a new map and undo history, not an undoable edit,
since size and everything else change). It reuses `MapGenerator.Build` with one `PlayerSetup` per slot (`EditorMapGenerator.Players`): the first N slots (default
all), named by colour, human on player-start slots up to `MaxHumans`, computer on AI-only ones, the picked town or "Random". So a generated map is the
game's scenario, playable as it is. Refused: a template with errors, a size the template does not list, more players than slots, a town for a slot without
a player. The map description records template, size, seed, attempt and generator version. `ScenarioAssembler.Build` and `MapGenerator.Build` now take the
building and artifact catalogs too (the editor passes its content). Found on the way: the map validator called a start hero in its town's entrance "inside
an object"; a hero may now stand in the entrance of a town of its own owner, in the validator and in `PlaceHero` (HoMM3 starts heroes visiting their
town). `sim maps` also fails a generated map on validator errors. Changing a town's faction in the editor (`SetTownType`) is a follow-up.

### ADR-086: Random maps on the new-game screen (2026-10-28)
**Status**: implemented (2026-10-28). Carries out the Phase 4 item "new-game screen picks template, size, players (town and hero per player),
seed and options, then generates" (ADR-064, RMG-5, RMG-7). Choices made here are marked *(choice)*.

- **One list** *(choice)*: the map dropdown lists the maps first, then each shipped template as "Random map: <name>" (`BuiltInTemplates.All`). A
  template shows its description, a **size** (its sizes; the middle one by default *(choice)*), the **number of players** (the template's
  minimum to its start slots; the first slots are taken, the others stay neutral as before), and the fog, complexity and seed rows the maps
  have. The seed is both the map's seed and the game's (as in `sim game --template`).
- **Players**, one row per taken slot: **human or computer**, **town** ("Random" or a playable town), **hero** ("Random" or one of the town's
  heroes, `StartSlots.Heroes`, by name; only "Random" while the town is random) and **team** (the start zones' teams by default; not editable
  when the template locks them). An AI-only start offers only "Computer".
- **Defaults** (`StartSlots.Of`) *(choice)*: the first slot a human may take is human, the others are computer players, as in HoMM3 (the editor's
  generator keeps making every player start human). Names by colour (`EditorMapGenerator.PlayerNames`).
- **New rule**: `ScenarioAssembler` refuses more humans than the template's `MaxHumans` (it was only respected by the editor's defaults).
  Refused setups (too many humans, the same hero twice, ...) show their message on the screen.
- **Generating**: on "Start", a frame after "Generating the map…" is shown. `MapGenerator.Build` already retries with sub-seeds. When even the
  best attempt has problems, the screen lists them and the button becomes **"Start anyway"** *(choice)*; any change of a setting drops that
  map.
- **Saves**: the game keeps the `GenerationInfo` (template, size, seed, attempt, generator version) of a generated game and writes it into every
  save and autosave (`GameSaves.Save` / `Autosave` take it). Loading shows the template, size and seed, and `VersionWarning` when the
  generator has changed since.
- **Layering**: `Godot.UI` does not reference `Core.Generation` (architecture table), so the screen takes plain records (`RandomMapChoice`,
  `RandomMapSlot`, `RandomMapRequest`, `RandomMapResult`), and the game app connects them to `MapGenerator.Build`.
- **Not yet**: the tier-1 dwelling pick (RMG-7; drawn at random as for a computer player), the hero limit override (ADR-068), user template
  folders, and the human or computer choice for hand-made maps (they keep the map's players). Town ids are shown as they are.
- Tests: `StartSlotsTests`. Smoke scenario `game-random-map` (Duel, Necropolis and its first hero, Start, K, end turn: the computer plays).

### ADR-087: "Generate from template" in the map editor (2026-10-28)
**Status**: implemented (2026-10-28). The UI for the editor's generator core (`EditorMapGenerator`, ADR-064 / ADR-083).

- **Where**: a "Generate" tab, the last one on the right-hand side. A "From template" button in the file row opens it. It offers the shipped
  templates (`BuiltInTemplates.All`) with the template's description, size (the middle one by default), seed (with "New seed"), the number of
  players (the template's minimum to its start slots), the **hero limit** (the template's by default; another value is passed as the
  `maxHeroes` override, ADR-068) and a **town per player** ("Random" = drawn from the seed; a picked town paints its start zone native).
- **Generate** works like "New": a new map and a new undo history replace the open one, unsaved changes included *(choice; the tab says to
  save first)*. The status line tells the template, size, seed and attempt, the generator's problems when every attempt had some, and how many
  validator issues there are (they are on the Validation tab). A refused request (a size or slot the template does not have) is shown under
  the button. The tab keeps its settings after generating, so the next seed is one click away.
- **Players** are `EditorMapGenerator.Players`: every player start is human (up to `MaxHumans`), which the designer can change on the
  Players tab. The game's new-game screen sets its players up itself (ADR-086).
- **Layering**: as for ADR-086, `GeneratePanel` (Godot.UI) takes plain records (`GeneratorTemplate`, `GenerateRequest`), and the editor app
  calls `EditorMapGenerator.Generate`.
- **Layout fix**: the right-hand tabs now start below the tool rows and are a little wider. A tool's second row (terrains, objects) no
  longer runs under them, and the sixth tab fits (seen in ADR-085).
- No core change. The generator core is covered by `EditorMapGeneratorTests`. Smoke scenario `editor-generate` (Sylvan for Blue, Two against
  two at 128, then the tab again).

### ADR-117: Phase 4 close-out: whole-map fairness, teams 2–8, mirrored templates, the eight-player template, the template editor (ADR-064, ADR-070, ADR-071, ADR-073, 2026-11-03)
**Status**: implemented (2026-11-03); the template editor's "no undo" superseded by ADR-250. Numbers marked *(proposal)* are the agent's, for the owner to confirm or change.

- **Whole-map check** (`MapFairness.Check`, generation stage 8, ADR-071 / RMG-8): after the treasure, every start town must reach every
  other start town, and every town, mine and treasure item must be reachable from some start. The walk uses the step costs (2 straight,
  3 diagonal), skips blocked cells, crosses gates and portals by their target, and stops at entrances that end a route, except guards,
  pickups and garrisons, which it walks through and counts. Each start is measured by three numbers: the **mine distance** (per resource,
  the distance to the nearest mine, summed), the **treasure value** (each item's recorded worth split between the starts by 1 / distance²)
  and the **guard power** (the least guard power on the way to the nearest rival; a Dijkstra on guard, then distance).
- **Teams, not players**, are compared: allies share camps on `2v2`, so a team's numbers are its members' sums (a player without a team is a
  team of one), and only teams whose zones are alike (size, level, towns, mines, piles, treasure bands, monsters) are compared. A team fails
  when a number is more than **±15 %** off its group's average and more than a slack off it *(proposal: 4 tiles, 1500 gold, 300 power, so
  small maps with small numbers are not refused for a step)*. A failure is a generator problem, so `GenerateBest` retries with the next
  sub-seed and reports the last one if every attempt fails. `sim fairness [--template] [--seeds 20] [--size] [--verbose]` prints the
  numbers. `MapGenerator.Version` 8.
- **Teams 2–8** (ADR-070): templates (format v8) and maps (format v28) carry `minTeams` / `maxTeams` (2–8, empty = any). The template
  validator checks 2 ≤ fewest ≤ most ≤ players and the fewest at most `MinPlayers`, and that locked teams fit; `ScenarioAssembler.CheckTeams`
  refuses a setup with another team count; `GameState.SetTeamCounts` before the game starts and `AssignTeams` refuses a change that breaks
  it. The map editor has "Teams from / to" in the map properties (undoable `SetTeamCounts`), the validator an error for locked default teams
  outside the counts (a warning when not locked); the new-game screen shows "— 2 teams" and refuses others. `2v2` is set to exactly 2.
- **Mirrored templates** (ADR-070, ADR-073, RMG-9): `symmetry` None, Vertical, Horizontal, Diagonal, RandomAxis (drawn from the seed),
  HalfTurn or QuarterTurn, and a `mirror` per zone naming its image. Axes and the half turn are for 2 players, the quarter turn for 4 or
  8 (8 = four per level). The validator checks that mirrors exist, are used once, stay on their level, form cycles of 1 or the symmetry's
  order with zones alike, that no start zone is its own image and that every connection's image is a connection like it. The layout
  keeps the zone centres symmetric (only the first zone of each cycle moves), then copies the grid from the first tile of each cycle of
  tiles. Mirrored zones and connections **share their rolls**: every stage seeds a zone by `RollZone` (the cycle's first zone) and walks its
  tiles in the source zone's mapped order (`ZoneLayout.Tiles`), passages are sorted in the first connection's frame, and treasure values
  are drawn before they are placed. The result is the same zone content on every side, though not tile for tile where walls and roads
  meet on the axis.
- **Templates**: `ffa-4` is now mirrored (quarter turn); new `mirror-duel` ("Mirror duel", random axis, 2 teams) and `ffa-8` ("Eight
  kingdoms": 8 players, underground, quarter turn with four starts a level, reserves in a ring, a surface and an underground hub joined by a
  5000 gate; sizes 128, 160, 192) *(proposal: zone sizes and treasure)*.
- **Template editor** (ADR-070, RMG-10): `TemplateEditorSession` in core (blank, load, the template's own settings, add / edit / rename /
  move / remove zones, connect / edit / disconnect, arrange the graph; each change publishes `TemplateChanged` with the validator's live
  issues; **no undo**, as decided). The graph places are stored in the template (`graphX`, `graphY`; old templates get an arranged graph).
  The map editor's "Templates" button opens `TemplateEditorPanel`: the zone graph (drag to move, right-drag to connect, drag the ground to
  pan, wheel to zoom, Delete), an inspector for the template, the zone or the connection, the issues list, New, Open (shipped and user
  templates), Save to `user://templates`, and Generate with a size and seed, which opens the map. The editor's Generate tab lists the user
  templates that validate next to the shipped ones; the game's new-game screen still lists only the shipped ones.
- **Tools**: `sim maps`'s reachability check now walks on from a gate's exit (it stopped at the exit before, which hid nothing on the old
  templates but failed on `ffa-8`); the auto input has `drag` / `rdrag` (`x1,y1,x2,y2`); smoke scenario `editor-template-editor`.
- **Results** (`sim fairness --seeds 6` on each template's sizes): fair at the first attempt in 4–6 of 6 seeds, after retries 6 of 6
  everywhere (duel, 2v2, ffa-4, Mirror duel, Eight kingdoms); `sim maps --days 3`: 15 maps of 5 templates, none failed; 1158 tests pass.
- **Not done**: the new-game screen's user templates; the AI on generated maps (the next step).

### ADR-157: More scenery on random maps, denser by terrain (ADR-077, 2026-11-09)
**Status**: implemented (2026-11-09); partly superseded by ADR-416 (the clumps: scenery now fills a share of the ground off free paths;
the kind weights stay). Random map generator version **9** (every generated map changes). Numbers are placeholders.

- **How many clumps** *(choice)*: the obstacle densities give 4 / 10 / 20 clumps per 1000 tiles (were 3 / 8 / 16), and each tile counts by
  its own terrain (`SceneryDensity.Clumps`): forest floor 250 %, highlands 175 %, rough, swamp and rocky ground 150 %, grass, snow and
  subterranean 125 %, dirt, wasteland and cursed lands 100 %, lava 75 %, sand, beach, ice and the rest 50 %. Mirrored zones keep their images,
  since their tiles and terrains are images too.
- **How large** *(choice)*: a clump aims at 1–6 tiles (was 2–6) plus its start tile's `SceneryDensity.ExtraSize`: forest floor 4, highlands
  2, rough, swamp, rocky ground, grass, snow and subterranean 1. The other clump rules stay: three tiles from the walls, one apart, dropped if
  it would cut off a part of the zone.
- **What fills them** *(choice)*: `SceneryPlacer` draws a kind among those with a fitting piece by `SceneryPlacer.Weight`, then that kind's
  largest fitting piece (before: the largest piece of any kind, which gave many castle walls). Trees 24 on forest floor, 10 on grass,
  highlands and snow, 6 elsewhere; rocks 16 on rough, highlands, rocky ground, lava, subterranean and snow, 6 elsewhere; dead trees 12 on
  wasteland, cursed lands and swamp, 4 elsewhere; mushrooms 6 underground and in swamps, 2 elsewhere; bushes and mounds 3; walls and ruins
  1; the rest 2. On six sample maps (duel and 2v2 at 96, seeds 1–3) scenery went from 289 to 795 pieces, trees and rocks first; walls from 74 to 7.
- **Treasure keeps room for its guard**: in a zone with monsters, every treasure item (not only map sites) is placed where a free cell by its
  entrance is left for the guard (`SettlementPlacer.Find`'s `accept`), since thicker scenery could leave none.
- Tests: `TerrainPainterTests.Obstacles_AreDenserOnWoodedAndBrokenGround_ThanOnSand`, `SceneryTests.TheGenerator_FillsAZone_MostlyWithItsTerrainsOwnScenery`.
- **Not done**: scenery art (the pieces are still placeholder boxes); scenery outside clumps (single trees along roads, forest edges).

### ADR-181: Adventure map relief: a height per map, set by the generator and the editor (ADR-011, ADR-075, 2026-11-12)
**Status**: accepted (the owner's note in `ideas.md`, 2026-11-12); not built. The points marked *(proposal)* were confirmed with MAP-37 in
ADR-182, which holds the details.
Changes ADR-075's "height follows the tile terrain": the height is now the map's own data, which terrain only suggests.

- **Variable height**: the adventure map's ground has a height of its own, kept in the map. The limits are ADR-075's: walkable ground lies
  between **0 and 4 cell widths**, water below, impassable rock above.
- **The generator prefers heights by terrain**:
  - **very low** (near the bottom limit): swamp, shallow water, ice;
  - **high**: rocky ground, lava, highlands;
  - **the rest**: placeholder heights in between *(proposal, in cell widths)*: beach 0.5, sand 0.75, grass, dirt and cursed lands 1,
    forest floor and subterranean 1.25, wasteland 1.5, snow 2, rough 2.5; the high ones 3–3.75; deep water −0.5; impassable rock 4.5–6.
- **Shape**: the height changes smoothly from one terrain to the next, never as a step. Shallow water and ice are **mostly flat**; sand has
  **shallow, wave-like dunes**; the others roll gently *(proposal: within ±0.25 of their height)*.
- **Editor**: the map editor gets tools that change the height, and they keep to the same limits.
- **Not changed**: the rules stay on the 2D grid (ADR-075). *(proposal)* Height does not change movement cost, sight or battles, so core
  rules never read it; the battlefield stays flat.
- **Needs**: a map format bump with a migration that gives older maps their terrains' heights (ADR-174); a generator pass and a generator
  version bump; the 3D map's mesh, and the things standing on it, at the ground's height. Built with the heightmapped terrain (roadmap,
  "Platform and art").

### ADR-182: MAP-37 answered: how the relief is stored, generated and edited (ADR-075, ADR-174, ADR-181, 2026-11-13)
**Status**: implemented (the owner: "use proposals", 2026-11-13; built in five steps, [plan](../../docs/papers/relief-plan.md)); b, c and h for water and rock, and e's noise, superseded by ADR-478. "Heights from terrain"
for a selection is the Height tool's "From terrain" brush (the editor has no selection tool).
MAP-37 leaves the open questions. The heights are placeholders,
tuned once the look-dev spike shows them.

- **a. Looks only**: height changes no rule: not movement cost, sight, the AI, pathfinding or battles (the battlefield stays flat). Core
  rules never read it; it lives in the map so the generator, the editor, saves and the 3D view share one copy.
- **b. Rocks**: walkable rocky ground is high but inside the limit (3.5); impassable rock stands above it (4.5–6), as ADR-075's cliffs.
- **c. Heights by terrain** (cell widths): swamp, shallow water and ice 0–0.25; beach 0.5; sand 0.75; grass, dirt and cursed lands 1; forest
  floor and subterranean 1.25; wasteland 1.5; snow 2; rough 2.5; highlands 3; lava 3.25; rocky ground 3.5; deep water −0.5; impassable rock
  4.5–6. One table in core, used by the generator, the migration and the editor's "Heights from terrain".
- **d. Storage**: one height **per tile corner** (a grid one larger than the map each way, per level), in steps of **1/8 cell width**
  (whole numbers in the file), so neighbouring tiles always meet and slopes are smooth without extra rules. A map format version bump.
- **e. Generator**: a pass once the terrain is final (after the passages and scenery change it; then objects are levelled): each corner
  takes its terrain's height, blended over about **3 tiles** where terrains meet, plus gentle noise from the seed (±0.25; none on shallow
  water and ice; dunes of ±0.15 in rows on sand). Generator version 10; the noise draws only from its own seed streams.
- **f. Objects on a slope**: the ground under an object's footprint is levelled to its entrance's height, by the generator and when the
  editor places an object. Roads and rivers follow the ground; a river is not made to run downhill.
- **g. Editor tools**: raise, lower, level (to the height under the cursor) and smooth, with the terrain brush's radius and strength,
  undoable through `MapEditorSession`; "Heights from terrain" for a selection or the whole map. Painting terrain moves the height to the new
  terrain's only while **"Auto height"** is on (on by default).
- **h. Limits**: walkable terrains are clamped to 0–4, water below 0, impassable rock above 4; nothing more is enforced (a map maker may put
  swamp on a plateau) and the validator does not warn.
- **i. Underground**: the same limits and tools; no ceiling is drawn.
- **j. Older maps** (Ember March, the arenas, saved maps): when loaded they get their terrains' heights with the generator's blending but no
  noise (format v39, ADR-174: the upgrade step computes the height layer from the terrain), and can be reshaped in the editor
  afterwards. Maps built in code (`MapSketch`, Ember March) get the
  same heights from terrain when built.
- **Plan**: [archive/relief-plan.md](../../docs/papers/relief-plan.md).

### ADR-247: Map and template editor overhaul: a creator-app workspace, planned in seven steps (owner, ADR-015, ADR-023, ADR-117, 2026-11-20)
**Status**: implemented (closed in ADR-280; the first-use test with a person and the owner's look at the workspace left open). Plan, study and questions: [editor-plan.md](../../docs/papers/editor-plan.md). EDIT-1 … EDIT-12 answered in
ADR-250.

- **Owner**: the map editor and the template editor are to be overhauled to the quality, usability and style of a professional
  creator app, and in function on the level of the HoMM3 editor with HotA's additions and the HoMM5 editor.
- **Shape**: one workspace with a menu bar, toolbar, command registry and palette, resizable and collapsible regions (tool options and
  an object browser with pictures; the minimap, inspector and layers; problems, history and output) and a status bar; selection,
  move, copy and paste, stamps, area tools and map resize as undoable core edits; overlays, a fairness report and play-test from the
  editor; the template editor as a second workspace tab with undo, presets and a gallery of many seeds. Core keeps every edit
  (ADR-015); the app keeps composition and input mapping only.
- **Order**: seven steps, each leaving a working editor: decisions and a greybox; the shell (with files, autosave and recovery);
  selection and editing; browser and inspector; overlays, analysis and testing; the template workspace; polish.
- **Open**: EDIT-1 … EDIT-12 (layout, template undo, where the template editor lives, several maps, play-test, decoration off the
  grid, scripting, resize, fairness, import, map texts, map content); the plan follows their proposals until answered. New map content
  and format changes among them each get their own ADR.

### ADR-250: EDIT-1 … EDIT-12 answered: the editor plan's proposals adopted; template undo; scenery rotation; new map content (owner, ADR-117, ADR-247, 2026-11-20)
**Status**: accepted (the owner: "use proposals", 2026-11-20); nothing built. Supersedes ADR-117's "no undo" in the template editor. The
step-by-step build is in [editor-plan.md](../../docs/papers/editor-plan.md#implementation-plan); each map format change below gets its own
ADR when it is built.

- **EDIT-1 Layout**: fixed regions (left, right, bottom) with tabs, splitters and collapse; the layout kept per user. No free docking
  and no floating windows.
- **EDIT-2 Template undo**: every template change is one undo step with a name, shown in a History panel like the map's.
- **EDIT-3 Template editor's place**: a "Map" | "Template" workspace tab in the map editor app; both stay open, a generated map goes to
  the Map tab.
- **EDIT-4 Documents**: one map and one template at a time, with Recent; copy and paste between maps through the clipboard and stamps.
- **EDIT-5 Play-test**: a separate process of the game app with new launch arguments: the player, the others computer or off, reveal,
  start at a hero or tile, the day, and a cheat panel that exists only in play-tests.
- **EDIT-6 Decoration**: scenery can be rotated in 90° steps and mirrored, on the grid, stored in the map (a format bump); game objects
  keep their fixed facing; no free placement.
- **EDIT-7 Scripting**: no scripting language; the event tree (ADR-115, ADR-129) stays, and a node-graph view of it comes after the
  plan's step 6.
- **EDIT-8 Resize**: a nine-point anchor, crop to a selection and shift; objects that end up outside are listed, then removed in the
  same undo step; any size from 16 to 256 a side, square or not, the presets offered first.
- **EDIT-9 Fairness report**: per start, the days to the nearest town, mines and providers; the treasure value and guard strength within
  3 and 7 days; the resources around the start town. A warning when a start's number is more than 20 % from the mean *(placeholder)*.
  The same code serves the generator's fairness (ADR-117) where it fits.
- **EDIT-10 Import**: no import of HoMM3 or HotA maps or templates, for 1.0 and after.
- **EDIT-11 Map texts**: one language until the localisation decision (ADR-239); a "Texts" view lists all of a map's texts.
- **EDIT-12 Map content**: rumours for the tavern, per-player allowed factions on a fixed map, and placed objects named for events and
  quests join the map format; custom heroes per map with a name, biography and starting skills (the portrait from the roster).
  Per-player AI style comes later, with the AI's styles.

### ADR-251: Map resize reframes the map in place; stamps are fragments in a file format of their own (EDIT-8, ADR-015, ADR-250, 2026-11-21)
**Status**: implemented (plan step 2, tasks 9 and 10).

- **Resize in place**: `Resize`, `Crop` and `Shift` are one operation, a new frame round the map's content. The scenario keeps its
  `GameState` and its `AdventureMap` object: the map takes the reframed layers (`TakeFrom`) and `GameState.Reframe` moves every
  object and hero and rebuilds the indexes. So `AdventureMap.Width` and `Height` are no longer fixed for the object's life; they
  change only through the editor, before a game starts. A new scenario for every resize was rejected: the session, its undo history
  and every panel hold the scenario.
- **Undo**: the step keeps the map's layers before and after (a few megabytes at 256 × 256 on two levels) and the removals are the
  other editors' own commands in the same step, so an undo is exact.
- **What leaves**: an object with any cell outside, heroes and event cells outside, and a Grail nearer the new edge than placement
  allows. Places that event actions name move with the map and stay when they end up off it: the validator warns of one that is off the map.
- **New ground**: grass on the surface and subterranean below, at the terrain's height, as a new map has.
- **Views**: views of the map copy its size when bound, so the editor builds them again on `MapResized`; the game never sees one.
- **Stamps**: a stamp is a `MapFragment` in `*.ewstamp.json` with its own format version (1). Its objects are written as the map
  format writes them, and the file names that map format (`mapFormat`), so a later map format change can upgrade old stamps. Tiles the
  fragment does not have are spaces in the rows. No migration framework yet: there is one version.

### ADR-252: Scenery has an orientation, stored in map format 43; scatter is the generator's scenery choice run through the editor session (EDIT-6, ADR-079, ADR-157, ADR-174, ADR-250, 2026-11-21)
**Status**: implemented (plan step 2, tasks 7 and 8). [ADR-803](adventure-map.md#adr-803-adopt-adjacent-sites-and-orient-their-footprints-2026-12-27) extends orientation to interactive sites.

- **Orientation**: a piece of scenery lies mirrored left to right, then turned clockwise by 0 to 3 quarter turns (`Orientation`).
  Its cells are the definition's footprint so transformed, from its position as the top-left tile of the box. Only scenery has
  one: an object with an entrance keeps its facing, as EDIT-6 decided.
- **One shape to read**: `MapObject.Footprint` (and `KnownObject.Footprint`) is the shape as the object lies. Everything that asks
  where an object is (the cell index, movement, the fog's memory, the minimap, the view) reads it; the definition's footprint is
  the shape as drawn. A separate rotated definition per orientation was rejected: it would multiply the scenery table by eight.
- **Turning**: a quarter turn is round the middle of the piece's box (half an odd difference rounds towards 0, so four turns
  return it exactly); a mirroring stays in the box. The turned shapes must fit as placement demands, all pieces or none. The view
  is told with `MapObjectMoved`, also when the top-left tile stays.
- **Format 43**: `turns` (1 to 3) and `mirrored` on a `scenery` object, omitted when not set. Older files need no change to load;
  the step `OlderSceneryIsNotTurned` removes those two names from an older file's scenery, so nothing an older file happened to
  carry there turns a piece. A game's digest names the orientation only when there is one, so older replays keep their digests.
- **Stamps follow the map format**: a stamp written under an older map format has its objects upgraded by the map's own steps when
  it is read (ADR-251 promised this); the stamp format itself stays at 1.
- **Scatter**: `ScatterEditor` (Core.Generation) reuses `SceneryPlacer`'s choice (a kind by weight on the terrain, then the largest
  piece that fits) and places through `ObjectEditor.Place`, so it is ordinary undoable edits. The generator's own placement is
  unchanged, and scattered scenery is not turned. Density picks which free tiles are covered; pieces must lie on picked tiles.
- **Keep paths open** is a local rule: a cell is blocked only when the open ground among its eight neighbours stays one piece
  without it and every entrance beside it keeps open ground of that piece beside it. It is stricter than needed (it can leave a
  tile free that could have been blocked) and cheap; a whole-map reachability check per piece was rejected for its cost.
- **Randomness**: the draws come from `GameState.Random`, handed to the edit by `MapEditorSession.AsOneStep(description, random =>
  …)`. The step's undo restores the generator's state, and draws that led to no edit are taken back, so the same map and seed
  give the same scatter, also after an undo. A map file keeps no random state: the generator starts from the seed when a map is
  opened.
- **No key for the tool**: the plan's S is the camera's pan key in the editor, so Scatter is picked from the palette or the menu.
- **The tool scatters on release**, over all the tiles of the stroke: pieces of several tiles fit across the brush's dabs, and the
  result depends on the tiles alone, not on how the brush was dragged.

### ADR-253: The object browser lists entries built in the core; the Object tool places its choice (EDIT-1, ADR-166, ADR-250, 2026-11-21)
**Status**: implemented (plan step 3, tasks 1 and 2).

- **Entries, not definitions**: the browser lists `BrowserEntry`s. Most are one map object definition. A kind whose instances differ
  by one choice is listed once per choice, because that choice is what the user looks for: a monster and a dwelling per creature, an
  artifact pickup per artifact beside the "random" pickup of each tier. The hero is an entry without a definition. New definitions
  per creature or artifact were rejected: the map format and the catalog would grow for the browser's sake.
- **The category is a function of the kind** (`BrowserCatalog.CategoryOf`), not a column of the catalog: a new `MapObjectKind` without
  a category fails a test, as the other tables keyed by kind do (ADR-166). Groups, search words and the rule line are derived from
  what the definition already says (resource, colour, town, a bank's rewards), so the content tables carry nothing new.
- **Terrains** are the scenery table's; a thing made for no terrain suits every one. The terrain filter therefore narrows scenery only.
- **Search** is by word starts in the name and the search words, and inside the name; not the command palette's letters-in-order
  search, which over several hundred entries with search words would find nearly everything.
- **Placement in the core**: `EntryEditor` (`session.Placing`) places an entry through the existing editors, a dwelling or a pickup
  with its creature or artifact as one undo step, and `Check` gives the ghost's cells. The clicked tile is the top-left one, as
  before. Monsters from the browser are aggressive with their number left open; the Monster and Hero tools stay for their options.
- **One choice, shared**: `BrowserChoice` is the app's, so it outlives the map; the browser sets it, the Object tool places it and
  reports it, which fills Recent. Favourites and Recent are lists of entry ids in the editor's settings file (`BrowserLists`); an id
  the catalog no longer knows is kept and not shown.
- **Layout**: the browser stands under the tool palette in the left region's one tab, as the plan draws it; the list scrolls by
  itself, and when the tool's options are long the whole tab scrolls. Entries are buttons, so the smoke scripts press them by name.
  Stamps stand above the categories, where they are in reach without scrolling.
- **The hover preview is a card** at the bottom of the browser, not a tooltip: it also shows the chosen entry, and the footprint needs
  a drawing. Pictures are the placeholder tiles until thumbnails exist (plan step 3, task 3).
- **AutoInput**: a button whose centre a scroll box has scrolled out of view is no longer "visible" to an aimed click; the click
  would land on whatever is drawn there, and the scenario would pass without doing what it says.

### ADR-254: Thumbnails are renders of the placeholder model cached by its hash; the inspector has six parts and computed jump links (EDIT-1, ADR-223, ADR-245, ADR-253, 2026-11-21)
**Status**: implemented (plan step 3, tasks 3 and 4).

- **One description of the model**: there are no model files yet; an object is drawn as blocks on its footprint, with extra shapes
  for the quest objects. That drawing moved out of `MapObjectsView` into `PlaceholderModel` (a list of `ModelPart`s), which the
  map view draws and the thumbnails are rendered from, so the two cannot drift apart. When art lands, the model file takes the
  parts' place and its hash theirs.
- **Rendered once, cached by hash**: `ThumbnailRenderer` renders a model in a hidden `SubViewport` with a world of its own (six at
  a time, a picture after two frames) and writes a 96 pixel PNG named by the hash of the parts plus a version of the renderer's
  look. Definitions drawn alike share a file; a changed model or look gets a new name, so nothing has to be invalidated. The
  folder is `user://cache/thumbs/`; a file that cannot be read or written only costs a render. Pictures are asked for when an
  entry is listed, not for the whole catalog at start.
- **Which picture an entry shows**: its icon where one exists (a town's crest, a resource, the hero's icon), else the rendered
  model, else the lettered placeholder. Monsters and named artifacts keep the placeholder: every monster's model is the same
  block, and a tile with the name's letters tells them apart until portraits and artifact icons exist (ADR-245).
- **Six parts, not a form per kind**: the inspector's rows go into identity, contents, guard, messages, links and events
  (`InspectorPart`). The per-type forms of ADR-223 stay as they are and say which part their rows belong to (`InspectorForm.In`);
  a part without rows is not shown. Which parts are closed is the editor's setting, not the map's.
- **Jump links are computed, not stored**: `MapLinks.Of` reads a thing's links from the scenario each time the inspector fills:
  the gate links, what a quest's conditions name, the cells of a box's event, and the reverse (what runs an event that names the
  thing). Nothing new is saved and no format changes; a link whose target is gone is left out, and the validator reports it.
- **A jump selects**: the link's object or hero becomes the selection and the inspected thing, and the view goes to it; a cell
  only moves the view, since the Events tab is where cells are edited.

### ADR-255: Multi-edit writes one object property to several objects of one kind as one all-or-nothing step; pickers are searchable picture grids (EDIT-1, ADR-223, ADR-245, ADR-254, 2026-11-21)
**Status**: implemented (plan step 3, tasks 5 and 6).

- **One kind is one object type**: the inspector edits objects together when they are all of one type (all monsters, all mines,
  all towns), whatever their definitions; the fields are the type's. A selection of several types lists them by kind and edits
  nothing. Heroes are edited one at a time.
- **A field is an object property**: `ObjectProperty<TObject, TValue>` reads one value from an object and writes it through the
  editor that owns it, passing the object's own values of the fields that editor sets together with it (a monster's creature,
  count, disposition and never-flees), so a multi-edit of one field never copies the others from the first object. The fields
  edited together are listed once in `ObjectProperties` (core, tested); fields that only make sense for one object (names,
  buildings, contents, troops) are not properties and show for one object only.
- **One step, all or nothing**: `MapEditorSession.EditAll` runs the edit on each object inside one undo step; when one object refuses,
  what the others did is undone within the step and the refusal returned, so a multi-edit never leaves the map half changed.
  Values the objects already have record nothing.
- **"—" for values that differ**: `SharedValue<T>` gives the common value or that they differ (lists compare by their items). A
  drop-down gets a "—" item, a picker and a text field show "—", a number box shows "—" until a number is typed (applied on Enter
  or when the box is left, whatever number the box holds underneath), a tick box ends its text in "(—)". A field shown as "—" is
  set only by choosing a value, never by leaving it, and setting one field never writes another field's hidden value: a mine's
  guard is two fields (the creature keeps each mine's count; the count is set on the guarded mines), and chests' fixed values,
  which are one value, are typed after "Fixed values" is ticked.
- **A refused or failed multi-edit leaves nothing**: an edit that is refused or throws is taken back within the step; a town
  retyped (one id, a new object) stays selected.
- **Pickers are grids under the row, not windows**: `PicturePicker` opens a search field and the items by group, each with its
  picture, inside the inspector (the panel refills after every edit, which closes it). The pictures are the lettered placeholders
  until portraits and icons exist (ADR-245); `PickerItems` is the one place that builds the lists, so art lands in one place.
- **Thumbnails only where they tell entries apart** (refines ADR-254): the browser shows a rendered model only when no other entry
  is drawn alike; entries that share a model (every monster, the dwellings, the mines, the banks) keep their lettered tiles, which
  differ. A model that could not be rendered is not asked for again in that run, and a picture is written beside its file and then
  moved into place.
- **Jump links name only what a quest can mean**: a quest's monster or town link is offered only when the id is a monster or town on
  the map and not the quest object itself; a jump to an object or hero switches to the Select tool, so the next click selects.

### ADR-256: The map settings are one window with tabs over the editor, each tab one of the settings panels (EDIT-1, ADR-250, ADR-255, 2026-11-21)
**Status**: implemented (plan step 3, task 7).

- **A window, not a region**: the map's settings are set once in a while, not beside the map, so they leave the right region (which
  keeps the inspector, the events and "From template") for `MapSettingsWindow`, an overlay like Preferences, opened with Map → Map
  settings or F7; the Map menu's other entries open it at a tab, and it opens again at the tab shown last.
- **Tabs**: General (name, description, difficulty, hero limit, arena switch), Players (slots, teams locked, team counts), Victory and
  loss, Bans, Week events. The arena switch is a general setting: it changes what the map is, and the Victory and loss tab only greys
  its rows while it is on. Rumours and the texts list come with their own tasks (EDIT-11, EDIT-12).
- **Changes apply at once**: each control is an undoable session edit, as the panels were; there is no OK or Cancel. The window has its
  own Undo and Redo (and Ctrl+Z, Ctrl+Y outside a text field), since the editor takes no other input while it is open.
- **The panels stay the units**: each tab is a panel bound to the session (`GeneralSettingsPanel`, `PlayersPanel`, `ConditionsPanel`,
  `BansPanel`, `WeekEventsPanel`), so the window holds no rule and no state of the map.

### ADR-257: The map content: rumours, a player's factions, object names and custom heroes, in one format bump (EDIT-12, ADR-250, ADR-256, 2026-11-21)
**Status**: implemented (plan step 3, task 8).

- **One format bump, no migration step**: map format 44 only adds fields (`rules.rumours`, `factions` on a player slot, `name` on any
  object, `biography` and `portrait` on a hero). A town's `name` keeps its key and meaning, now read for every object, so older files read
  as they are (ADR-174's rule for added fields); the v43 sample became the v44 one with every new field.
- **Rumours** are a list in the rules, at most 100, each one line of at most 500 characters. Every tavern, a town's and the map's, tells one a week: the
  map's rumours in order by the week of the game, starting over after the last. No draw, so no randomness changes and every player hears
  the same one. Edited in the map settings window's Rumours tab, one a line, as one undo step.
- **A player's factions** (a fixed map's slot): a list of playable towns, kept in their order; null and every town both mean any, and an
  empty list is refused. The new-game screen's crest picker offers only these; a choice outside them, or Random, is drawn among them when
  the game starts, in the same draw as before (the same result when every town is allowed). They only narrow a choice: a fixed town of
  another faction stays the player's, which Problems warns of. Edited in the Players tab.
- **Object names**: every object may have a name of its own, at most 60 characters and not only digits (a number where an object is asked
  for is its id); a town's name is that name, its faction's when it has none. The editor refuses a name that does not fit, the loader too. References stay ids (events, quests, conditions), so a rename breaks nothing; what names an object shows its name (the event lines,
  the conditions' texts and lists, the inspector's links), and the quest form takes a monster's or hero's name for the id. Names are
  unique, ignoring case: Problems reports as an error a given name that another object's name, a default town name too, matches. Copies keep the name, so a pasted named object is reported
  until renamed. The format reads a name through a public `MapObject.WithName`, for objects not on a map yet: `Core.Data` uses only the
  domain's public members.
- **Custom heroes**: any map hero may have its own name (at most 40 characters, not only digits), skills (one at a time, keeping the group limit), a
  biography (at most 2000 characters, shown on the hero screen and in its full information) and a roster hero's portrait (null: its own
  roster entry's). Portraits are not drawn yet (ADR-245's placeholders); the editor's picker shows the roster hero's. A placeholder that
  becomes a roster hero, or a map hero a campaign's carried hero takes over, drops the biography and the portrait.
- **Not here**: the Texts tab (EDIT-11) lists these texts with the others.

### ADR-258: The map's texts: one core list with a setter each, and the Texts tab (EDIT-11, ADR-256, ADR-257, 2026-11-21)
**Status**: implemented (plan step 3, task 9).

- **One list in the core**: `MapTexts.List` gives every text of a map, each with an id that names its place (a rumour's number, an event
  action's path, so an edit that adds or moves things may give it another text), its
  group, where it is and whether it may have line breaks: the map's name and description, the players' names, the names authors gave
  objects and every town's name, the heroes' names and biographies, sign and Pandora's Box messages, an author's sphinx riddle (its
  question and three answers), the rumours, and the map events' texts (messages, questions and answers, dialogue lines, speakers that are
  not roster heroes, end-of-game texts, a quest stage's proposal, progress and completion). Event names, variable names and content ids
  are not texts: things are found by them.
- **A setter for each, through the panels' edits**: `MapTextEditor.Set(id, text)` (the session's `Texts`) makes the edit the text's own
  panel makes, so its rules hold (a name's length, a rumour on one line, a riddle's different answers) and the change is one undo step;
  texts that must not be blank are refused blank (the map's, a player's and a hero's names, an event's message, question, answer and dialogue
  line, a quest stage's proposal). An id the map no longer has is refused, and so is one whose text is not the one the caller expected
  (the Texts tab passes the text it showed); a text the map would keep as it is, trimmed where the panel trims, records nothing.
- **The test that keeps it whole**: every string the map file writes is either a text, which a test writes with the editor and then finds
  in the list and changes through its setter (one undo step), or named in the test as not a text. A new string field fails the test
  until it is one or the other.
- **The Texts tab** of the map settings window lists them by group with a search box; each is edited in place, applied on Enter or when
  the field is left, with the shown-value guard of the inspector's fields (ADR-257) so a field freed after an undo does not apply again.
- **One language**: a text has one value until the game's localisation decision (ADR-239); the list is where a translation will start.

### ADR-259: The new-map wizard and the empty state (ADR-250, ADR-087, 2026-11-21)
**Status**: implemented (plan step 3, task 10).

- **One way to start a map**: File → New map (Ctrl+N) opens the wizard, which replaces New, New (2 levels) and From template. Three steps:
  the size (the presets 48 to 256, or any size from 16 to 256 a side, square or not), the levels (the surface, or with the underground)
  and the ground (a terrain a hero can walk on, not the underground's); the players (1 to 8) and their kind, a person or the computer by
  default; a template, or none. Everything is picked from buttons; the players' count is a number box.
- **The ends**: without a template, a blank map (`BlankScenario.Create(NewMapSettings)`): the ground, the underground below, the players
  named by colour, each with a hero (the first two in opposite corners, then the other corners, then the middles of the sides). With one,
  the Generate tab, set to the template at its size nearest the chosen (`MapSizes.Nearest`, the smaller of two as near) and to the chosen
  players within the template's range; the designer presses Generate. The template decides the ground and the levels. The kinds go with the
  request: a player the wizard made a computer one is generated as one (`EditorMapGenerator`'s `humans`); a person's slot is still a player
  start within the template's human limit.
- **The empty state**: the editor still starts on a blank map, with a card over it ("Start with a template, or paint a terrain.") that offers
  the wizard, Open and the sample maps. The map under it takes clicks at once; the card goes at the first edit, with its close button or
  when another map opens, and does not come back until the next start.
- **Sample maps** (`SampleMaps`): the shipped hand-made maps (Ember March, Two Towns, the three arenas), opened through the map format as a
  new, unsaved map. The Help menu's sample maps and their own files come with step 6.

### ADR-260: The editor's camera: framing and bookmarks (ADR-022, ADR-250, 2026-11-21)
**Status**: implemented (plan step 4, task 1).

- **A camera of its own**: `EditorCamera` (Godot.Shared) beside the game's `StrategyCamera` (ADR-022), which stays as it is. It keeps the
  game camera's tilt (15° to 30° from vertical, more tilted closer, up to 45° of turn) and adds a straight-down view; it goes out to
  400 tiles' distance, so the largest map fits. The wheel zooms by a share of the distance (a factor of 1.15 a notch at the default preference), so a
  notch feels the same close up and over a 256 × 256 map. W, A, S, D and Q, E stay the camera's keys.
- **The middle button drags the map**: the ground point under the press stays under the pointer (on the plane of the camera's focus),
  followed through the input before the panels see it, so the drag goes on over them.
- **Framing** (`Frame`): an area fits into the part of the window the map shows in (`EditorWorkspace.MapView`, between the panels) with
  two tiles of room, and its middle comes under that part's centre. Straight down the distance is worked out; tilted, the near edge
  shows larger than the far one, so the nearest distance at which all four corners show is searched. Home frames the shown level;
  F frames the selection
  (`MapSelection.Cells`: its tiles and every cell of its objects, heroes and events), on the shown level if it has cells there, else on
  the level of its first, at the ground's mean height there.
- **Bookmarks** (`CameraBookmarks`, Godot.UI): Ctrl+1 … 9 store the view (focus, distance, turn, top-down) with the shown level, 1 … 9
  return to it; View > Bookmarks lists them. They belong to the map open, go when another opens and are not saved: a view is a
  designer's place in a session, not part of the map.

### ADR-261: The editor's minimap and Go to (ADR-260, 2026-11-21)
**Status**: implemented (plan step 4, task 2).

- **The game's minimap, reused**: `MinimapPanel` (Godot.UI) holds the HUD's `MinimapWidget` under the right region's tabs (a footer of the
  region, `EditorWorkspace.SetFooter`, so it shows whichever tab is open and moves nothing above it), fitted into a 200-pixel square. The
  widget gains what the editor needs and the game does not use: a drag reports every tile it passes (`DragMoves`), the view's frame is
  drawn from the ground under the map view's corners (`ViewFrame`, through `EditorCamera.GroundAt`), and it rebuilds after every edit
  (`Refresh` on `UndoHistoryChanged`), since moves, owners and roads publish no event it listens to. A click or a drag moves the view so
  the tile is in the middle of the map view (`EditorCamera.Centre`); the panel is made again for every map and every new size.
- **The other level ghosted**: on a map of two levels, a box under the minimap mixes 35 % of the other level's colour into every cell
  (`GhostOtherLevel`), so the underground can be laid out against the surface. Only the minimap shows it; the 3D view shows one level.
- **Go to** (Ctrl+G, View > Go to…): `GoToBox` searches as you type through `MapGoTo.Find` (Core.Domain). Two numbers, with a third for
  the level, are a tile (the shown level when none is typed), offered first; any text is also searched among the heroes, the named
  objects (a town always has a name) and the events with a cell, ranked as the command palette ranks commands (`CommandSearch`); an
  empty text lists them all, at most 50. A result is a `MapLink`, so going there is the inspector's jump: the view shows it and a hero or
  an object becomes the selection.

### ADR-262: The editor's layers (ADR-250, 2026-11-21)
**Status**: implemented (plan step 4, task 3).

- **Layers in the core**: `MapLayers` (`MapEditorSession.Layers`, Core.Domain) holds which kinds (`MapLayer`: terrain, roads, rivers,
  objects, scenery, monsters, heroes, events, start zones) are hidden and which locked, and publishes `MapLayersChanged`. They belong to
  the session: no undo step, not saved, back to all shown and unlocked with every map opened.
- **Hidden or locked cannot be selected or erased**: the selection finds nothing of such a kind (`At`, `In`, `OfKind`, `Everything`),
  `Set` and `Add` leave it out, and a change of the layers lets go of what the selection held of it (the selection is trimmed before
  `MapLayersChanged` is published); the eraser leaves it, under the brush and over the selection. So Delete, Move, Rotate, Mirror and
  Cut, which work on the selected things, never touch it either. A copy takes no road or river while their layer is hidden or locked,
  and a paste or a duplicate does not paint over them. A hidden kind counts as locked: what cannot be seen is not changed by a box drawn
  over it. Tiles are no kind and stay selectable.
- **Jumps**: a jump link or Go to on a thing of such a kind shows it but neither selects nor inspects it, and the selection stays.
- **What locks**: only the kinds something selects or erases (`MapLayers.Lockable`: roads, rivers, objects, scenery, monsters, heroes,
  events). The terrain and the start zones only hide. The brushes (terrain, roads, rivers, start zones) and the placing tools are
  picked on purpose and work whatever the layers say; what a paste places is not selected when its kind is locked.
- **The views**: `MapViewContext.Hidden` tells the shared map views what to leave out (the ground, roads, rivers, objects by kind,
  heroes, event cells, start zones); the game never sets it. The objects are drawn again only when an object layer changes. The grid
  is drawn on the ground, so it hides with the terrain. The Layers tab (`LayersPanel`, Godot.UI) in the right region has a Show box per
  kind, a Locked box per lockable kind, the grid's box, and "Show and unlock all".

### ADR-263: The map analysis in the core (ADR-117, ADR-250, 2026-11-21)
**Status**: implemented (plan step 4, task 4; EDIT-9).

- **`MapAnalysis`** (Core.Domain, `Analysis`) measures any `GameState`, a scenario in the editor or a game, and changes nothing:
  - **Reach**: the days from a tile to every other, by the game's step costs (`PathFinder.CostsFor`, the cost flood the AI uses) for a
    scout of the player: a hero without skill or artifact whose army is one creature of the start town's faction, so it is at home on
    that faction's terrain (100 a step there, the terrain's own cost elsewhere) as a start hero is; a day is 1500 points
    (`MovementAllowance.NoArmyBase`) whatever the army, so factions compare. Unlike a route in the game, the scout's goes on past
    guards (fought), pickups and other visits (`passThrough`), as a hero that fights and takes walks on; heroes on the map stand in its
    way, and fog is ignored. Days are a route's cost over a day's movement, rounded up: the game lets a day's last step run over, so
    this is an upper bound.
  - **Guard strength** of a cell: the army power (count × fight value) of the monsters whose zone it is in and of one standing on it.
    `GuardPower` is the strength of a monster or a garrison; an open count is the middle of its tier's rolled range, a random monster
    the mean of the creatures it may become. The guards of mines, creature banks and dwellings are not counted (the generator's
    measure leaves them out too).
  - **Treasure value** in gold: resource piles (an open amount as the middle of its range), chests (fixed gold or experience, the more;
    else the rolls' average), artifacts on the ground, Pandora's boxes (resources, experience and artifacts; not creatures or stats). Resources and
    artifacts are worth what the generator gives them (`GoldValue`, `ArtifactValue`, which `TreasurePlacer` reads from here).
  - **Fairness** per start (a player's first town's entrance, else its first hero and its army's faction): days to the nearest town
    (not its own), to the nearest mine of each resource the map has and to the nearest resource provider; treasure value and guard
    strength of what is reached within 3 and within 7 days (a garrison that lets the player through is no guard to it); how many mines
    of each resource lie within 3 days. A warning names each number where a start is more than 20 % from the starts' mean
    *(placeholder)*, and for days also more than a day, as days are whole numbers; or where it reaches none and another start does.
- **Shared where the numbers mean the same**: the generator's `MapFairness` takes its guard power from `GuardPower` (the generator sets
  every count, so its numbers do not change) and its treasure values from the same gold values. Its own measures stay: they compare
  zones the template makes alike, by walking distance in tiles, which is not days of a hero's movement. `sim fairness --verbose` also
  prints the analysis of the game of each seed with every slot taken (built as the new-game screen builds it, which may be another
  attempt than the single map measured; its time is not counted in a seed's).
- The editor's fairness report and overlays (plan step 4) are views of these numbers.

### ADR-264: The editor's overlays (ADR-262, ADR-263, 2026-11-21)
**Status**: implemented (plan step 4, task 5).

- **One overlay at a time**, or none, chosen in the Overlays tab of the right region (View > Overlays; View > Overlay lists them too):
  - **Passability**: an object's entrance, a blocked cell (impassable terrain or an object's blocked cell), a cell a monster guards.
  - **Owners**: the cells of everything that can have an owner and of every hero in the owner's colour; an unowned one neutral.
  - **Guard strength**: the army power of the monsters guarding each cell (`MapAnalysis.GuardStrength`) in five heat bands that split
    the level's weakest to strongest guard evenly on a log scale (one band when all are alike); the legend gives each band's powers.
  - **Reach**: the days from a chosen start to every tile (`MapAnalysis.Reach`), a band per day up to 7 and one for more; a tile no
    route reaches is not tinted. The start is a player's (`MapAnalysis.Starts`: its first town, else its first hero) or the first
    selected cell, for the first player.
  - **Zones**: a generated map's zones, laid out again from its description: it names the template, size, seed and attempt, and only
    the layout stage runs (`GeneratedZones`, Core.Generation, over the shipped and the user's templates). The legend names each zone with
    its type and whose start it is, and warns when another generator version made the map. A map that was not generated, whose template
    is not found or whose size changed shows its start zones instead, and the legend says why. The zones move with the map's content
    when it is shifted, resized or cropped in the same session; a move made in an earlier session and saved cannot be told.
  - **Height contours**: lines where the ground crosses every half cell of height, thicker at whole cells, traced over the tile
    corners (marching squares).
- Overlays show the whole map whatever layers are hidden (ADR-262): they are for checking it.
- **The numbers are the core's** (`MapOverlays`, Core.Domain/Analysis): per level, the tinted tiles or the lines, a legend of bands
  (`OverlayTint` says what a band means; the views choose the colour) and a note. The overlay is computed again after every edit and
  when the level changes; a generated map's zones are laid out once per description and size.
- **Drawn as one multimesh per overlay** (`OverlayView`, Godot.Shared): a see-through plate on each tinted tile, or a thin bar along
  each line, over the ground. The legend lies over the map view's lower left corner while an overlay is shown. Overlays are views: they
  change nothing, add no undo step and are not saved; every map opened starts with none.

### ADR-265: Fix-its for the map's problems (ADR-250, 2026-11-21)
**Status**: implemented (plan step 4, task 6).

- **A `MapIssue` may carry a fix** (`MapFix`) where the answer is clear; none is guessed where there are several:
  - an unlinked two-way gate: link it with the one gate of its kind that points at it, else with the one other unlinked gate of its kind
    when the map has exactly two that nothing points at (`LinkGatesFix`; a subterranean gate never pairs with a portal);
  - a two-way link that is not mutual, when the gate pointed at is of its kind, linked to nothing and pointed at by this gate alone:
    link that one back;
  - a one-way entrance without an exit, or an exit no entrance uses, when the map has exactly one of each: point the one at the other
    (`GateExitFix`);
  - a town, mine or garrison that belongs to a player the map does not have: make it neutral (`OwnerFix`);
  - a player without a starting hero or town, when exactly one neutral town has its entrance in that player's start zone: give it to
    the player (`OwnerFix`; the issue then points at the town).
- **A fix is data**: the ids of what it changes and what it found there (an owner fix records the owner it saw), because the Problems
  panel validates a copy of the map on a task; object ids are the live map's. `MapEditorSession.Fix` validates the live map again and
  runs the fix only when an issue there still carries the same fix: through the editors, as one undo step named "Fix: …". Otherwise it
  refuses (`InvalidTarget`, nothing changed).
- **The Problems panel** names a problem's fix in its row; the Fix button runs the selected problem's fix (it is off while the map is
  being checked) and the editor's messages say what was done or why not. The map is checked again after it, refused or not.

### ADR-266: The fairness report and the exports (ADR-263, 2026-11-21)
**Status**: implemented (plan step 4, task 7).

- **The Fairness tab** of the right region (View > Fairness, Map > Fairness) shows `MapAnalysis.Fairness` (ADR-263): a row per start
  with its player (numbered as the warnings name it, and its name), its tile, the days to the nearest town, mine of each resource the map has and resource provider (— where none is
  reached), the treasure and guards within 3 and 7 days, and the mines within 3 days (the start town's surroundings); under it the
  warnings and what the columns mean. Selecting a row shows the start on the map. The numbers are computed again a moment after the
  edits stop, and only while the tab shows; a hidden tab computes when it is shown.
- **The layout is the core's** (`MapReport`, Core.Domain/Analysis): `Table` gives the headers and the rows' texts that the panel and the
  report share, `Markdown` the whole report.
- **File > Export report (Markdown)** writes the report of the map as it is now: its name and size, its problems (validated again,
  errors first, each with its kind, tile and fix), the fairness table, what the columns mean, and the warnings.
- **File > Export map picture (PNG)** writes the level shown, top-down and north up: a hidden viewport that shares the map view's world
  renders it with an orthographic camera (`MapPicture`), 4 to 32 pixels a tile so the longer side is at most 4096. What the map view
  draws is in it (an overlay shown, the grid); the selection's marks and the objects' captions are left out.
- Both ask for the file with a save dialog that starts beside the map's file (else in the maps folder) with a name made from the map's,
  and say in the editor's messages where they wrote. Exports change nothing in the map and add no undo step.

### ADR-267: Play-test from the editor (ADR-250, 2026-11-21)
**Status**: implemented (plan step 4, task 8; EDIT-5).

- **The game's play-test arguments** (after `--`, read by `PlayTestArguments.Parse` in Core.Domain, exposed as `LaunchArguments.PlayTest`):
  `--player=N` (the player number played, 1 for the first; it makes the run a play-test), `--others=ai|off`, `--reveal`,
  `--start=x,y[,level]`, `--day=N` (1 to 9999), `--cheats`; the map is `--map=`. A play-test starts that map at once, with no menu; an
  argument that cannot be read, a missing map or a start that cannot be used opens the main menu with a window that says why.
- **Setup**: the play-tester's player is played by a person, every other by the computer (`PlayTestArguments.Prepare`). The rest are the
  game's options (`GameOptions.PlayTest`, `PlayTestRules`), kept in saves and replays (save format 7) and applied when the game starts:
  the starting day; the first person's first hero (after the hero placeholders are drawn) on the start tile, unless a hero of theirs
  stands there, which is then the hero selected; the whole map revealed to the people playing. A start must be on the map, on walkable
  ground and free of objects and of other players' heroes; an arena map starts on day 1.
- **Others off**: the players nobody plays end each turn at once (`AdventureAi.PassTurn`: what they are asked is answered as the AI
  answers it, then their turn ends).
- **Cheats are commands** (ADR-036): `CheatResourcesCommand` (no amount negative), `CheatLevelsCommand` (1 to 10 levels' experience; the
  level-ups are offered as usual), `CheatCreaturesCommand` (1 to 9999, merged or in a free slot). Each is refused unless the game is a
  play-test with cheats. The cheat panel (`CheatPanel`, Godot.UI) exists only then, over the map's left edge, for the player whose turn
  it is and the selected hero: Resources (10 000 gold, 20 lumber and ore, 10 of each other), +1 level, +10 of the hero's first creature.
- **Not ranked**: a play-test never scores (`ScoreRules.IsRanked`), so the ranking never gets it.
- **The editor's Test** (F5, Test > Test the map): a window with the player, the others off, where the hero starts (where the map puts it,
  the selected hero, whose owner is then played, or the first selected cell), the starting day, reveal and cheats, and the command the game
  is started with. A map with errors is not tested. Test saves the map to `playtest.ewmap.json` in the system's temporary folder
  (`EternalWars/`) and starts the game as a separate process; the editor stays as it is, and the choices are offered again by the next
  Test. The game is the path in Preferences: an exported game's program, run as it is, or the game's Godot project (its folder or its
  `project.godot`), run in the Godot the editor runs in (`PlayTestLaunch`; an exported editor is no Godot, so it needs an exported game);
  empty, the game project beside the editor's where there is one. The window refuses choices the game would refuse (a start the player
  cannot use, an arena map not on day 1). A play-test keeps its saves in the temporary folder (`EternalWars/playtest-saves`), apart from
  the player's; its cheats wait for a battle or a question to end and are refused in a LAN game.

### ADR-268: Template undo (EDIT-2, ADR-250, 2026-11-21)
**Status**: implemented (plan step 5, task 1).

- **Every change is one named step** (`TemplateEditorSession`, Core.Generation): the session keeps an `UndoHistory` whose steps hold the
  template before and after (templates are values, so a step keeps both and puts one back whole). Names: "Add zone treasure-1",
  "Change zone middle", "Rename zone a to b", "Move zone x", "Remove zone x", "Connect a – b", "Change connection a – b",
  "Remove connection a – b", "Change the template's settings", "Arrange the graph". A change that leaves the template as it is (a field
  left as it was, a zone moved to where it is) records nothing.
- **Undo, Redo, UndoTo** put a kept template back and publish `TemplateChanged` with `Replaced`, so the views show every part again;
  `UndoHistoryChanged` and `UnsavedWorkChanged` are the map's events, published on the template's bus. `IUndoSession` (Core.Domain) is
  what the map's and the template's sessions share for the History list.
- **A drag is one step**: `BeginStep` / `EndStep` gather the changes between them (the graph opens one when a zone is pressed and closes it
  on the release, when it is hidden, and before a Delete or a connection); a drag that ends where it began records nothing. An undo, a
  redo, a load or the question over unsaved work ends an open step first.
- **Loading** (New, a file, a shipped template, a restored autosave) starts the history anew and counts as saved; zones without a graph
  place are placed as part of the load (`Load(arrange: true)`), not as a step.
- **The editor**: Edit > Undo and Redo (Ctrl+Z, Ctrl+Y) work on the tab shown, the template's history on the Template tab. The template
  editor shows the template's History beside its Issues under the graph (the bottom region's History belongs to the Map tab); a click on a
  row jumps there. A field of the inspector (text or number) that loses the focus while an undo rebuilds the inspector does not apply
  what was typed in it.

### ADR-269: Template files (ADR-250, 2026-11-21)
**Status**: implemented (plan step 5, task 2).

- **`TemplateFileService`** (Godot.UI, Editor/Shell) does for the template what `FileService` does for the map: which file the template
  is, New, Open and Save as with the file dialog (in the user's templates folder, `user://templates`), Save to the file, the recent files
  (the editor settings' `template-files` section), the question before unsaved work is left (another template, quitting: the template's
  question comes first, then the map's), and the autosave every few minutes (the Preferences' interval) while there is unsaved work.
  The formats are the app's (`ITemplateFiles`, implemented by the editor's `TemplateFiles` with `TemplateSerializer`).
- **The unsaved marker**: the Template tab reads "Template*", and the template editor's top row names the template with an asterisk.
- **Shipped templates** open read-only (the top row's Shipped list, Templates > Shipped templates): they have no file, the name says
  "(shipped, read-only)", and Save asks where to keep a copy.
- **Autosaves and recovery**: `AutosaveFolder` (Core.Data) holds the session marker and the timed autosaves for both editors;
  `MapAutosaves` and `TemplateAutosaves` are its two kinds, each in its own folder (`templates/.autosave` for templates). A template
  autosave left by a session that did not close is offered at start when the map asks nothing, else when the Template tab first shows
  (never over the map's question); quitting before then offers it first. Until it is offered the session is not marked safe, so a
  second crash still finds it. A Templates-menu command chosen while that question is open is not run.
- **Commands**: Templates > New template, Open template…, Recent templates, Shipped templates, Save template, Save template as… (each
  shows the Template tab first). File > Open, Save and Save as, and their shortcuts, work on the tab shown; New map… stays the map's.
  The template editor's top row has New, Open…, Shipped…, Save and Save as.

### ADR-270: The template graph: zone cards, labelled connections, grid, align and spread (ADR-117, ADR-250, 2026-11-21)
**Status**: implemented (plan step 5, task 3).

- **Cards, not circles** (`TemplateGraphView`): a zone is a fixed-size card (150 × 84 pixels; header only below a zoom of 50 pixels per
  graph unit) whose header has the type's colour, icon and the id, and whose lines give the type with owner and team, the size, the
  monster strength, the towns and the mines. The size no longer draws as the node's radius: it is written, since a card's area would
  not read as a weight anyway. A connection's label (kind, guard, value, passages, chance) is drawn over the cards so that it always
  reads, and a click on it selects the connection.
- **The blank template spaces its zones three graph units apart** (was two), so the cards do not overlap at the default zoom; new zones
  look for a free spot a card's size away.
- **Geometry in the core** (`TemplateGraph`, Core.Generation): `Snap` to a grid (`Grid` = half a graph unit), `Align` (a row at the
  zones' mean height or a column at their mean x, snapped) and `Spread` (even steps between the outer two, in their order along the
  line). The session's `AlignZones` (two zones or more) and `SpreadZones` (three or more) apply them as one step; they change only graph
  places, never the map.
- **Snap to grid** is a view setting, on by default and not saved: dragging snaps the held zone and moves the rest of the selection by
  the same step, so zones off the grid keep their offsets; nothing moves until the pointer is 4 pixels from the press, so a click on a
  zone off the grid does not snap it. Align snaps; Spread does not (it would break the even steps); Paste moves the zones by whole grid
  steps from where they were copied. A drag whose step an undo or a load ended moves nothing more.
- **Graph tools** sit in a row over the graph: Snap to grid, Align in a row, Align in a column, Spread across, Spread down, Arrange
  (moved from the top row; auto-arrange is unchanged).

### ADR-271: The template graph's selection and clipboard (ADR-268, ADR-270, 2026-11-21)
**Status**: implemented (plan step 5, task 4).

- **Selection** (`GraphSelection`): several zones, or one connection, or nothing. Click selects, Ctrl or Shift + click adds or drops a
  zone, a left drag on empty ground draws a marquee (adding with Ctrl or Shift); pressing a zone of a multi-selection drags all of it
  (`MoveZones`, one step "Move N zones"), and a click on it without a drag keeps only that zone. Panning moved to the middle button and a
  right drag on empty ground, since a left drag there is the marquee. Several selected zones show their own inspector (the ids, the
  connections between them, align, spread, copy, duplicate, remove).
- **Clipboard in the core** (`TemplateFragment`, Core.Generation): the zones and the connections with both ends among them.
  `TemplateEditorSession.Copy`, `Paste(fragment, x, y)` (centred there) and `Duplicate(ids, dx, dy)` are one step each ("Paste N zones",
  "Duplicate zone x"). Pasted zones get new ids (the id's stem without its number plus the next free number: `treasure-2` → `treasure-3`,
  `middle` → `middle-1`), start zones the lowest free player slots with their teams kept (the whole paste is refused when the slots are
  too few), a mirror only when its image is in the fragment, and every other field as copied. `RemoveZones` removes a selection with its
  connections and the mirrors naming it as one step.
- **Commands**: Edit > Select all, Deselect, Cut, Copy, Paste, Duplicate and Delete (and their shortcuts) work on the tab shown, the
  graph's selection on the Template tab, as Undo does (ADR-268); the graph no longer handles Delete itself. Paste goes under the pointer
  when it is over the graph, else to the view's middle, on the grid; Duplicate goes one unit right and one and a half down. The
  clipboard belongs to the template editor, so it survives opening another template (zones go from one template to another) and is apart
  from the map's.

### ADR-272: Template mirror tools (ADR-117, ADR-271, 2026-11-21)
**Status**: implemented (plan step 5, task 5).

- **Make the images** (`TemplateEditorSession.MakeMirror`): only in a template with a symmetry, only for zones that name no mirror and
  that no zone names (`MirrorRefusal` says why not; the Mirror button shows it). One image per step of the symmetry (one, or three for a
  quarter turn) per zone, as one step "Mirror zone x" / "Mirror N zones": a copy with a new id (as Paste, ADR-271), the lowest free player
  slot for a start zone and no team (an image is another player, no ally unless set so), and the zones linked in a cycle (zone → first image → … → zone). The images' graph places are the
  zone's place under the symmetry around the middle of the other zones (a random axis draws as the vertical one); an image that would
  cover a card (`TemplateGraph.CardRoom`) moves down until it does not. Graph places are only a picture, so this keeps them readable
  rather than exact.
- **Connections follow**: each connection of a mirrored zone gets its images, to the other zone's image when that zone is mirrored (or
  among the zones mirrored) and to the zone itself when it is its own image; a connection whose other end is in a broken chain gets none.
- **In sync while the cycle is closed** (`TemplateMirrors.Cycle`): an edit of a zone carries only the fields it changed to its images
  (`TemplateMirrors.Carry`), so a field an image has differently (from a file) stays until it is edited; the id, player slot, team,
  mirror and graph place are always each zone's own. A zone turned into a start zone gives its images the lowest free slots (refused when
  too few are free); turned into another type, they drop slot and team; without a change of type, slots and teams stay. A zone naming
  itself as its mirror counts as its own image, as the validator reads it. An edit that changes the zone's mirror itself carries nothing. Connect, a change of a connection
  (while its ends stay) and Disconnect apply to the connection's images (`ImagePairs`) in the same step. Moving, renaming and removing
  zones are not mirrored: removing one leaves the validator to report the broken cycle.
- **Break mirror** (`BreakMirror`) unlinks a whole cycle as one step, so zones that should differ can be edited apart. The inspector's
  Mirror field names a mirror by hand.
- The graph draws a thin dotted line from each zone to its mirror.

### ADR-273: The template inspector's pickers and zone presets (ADR-117, ADR-250, 2026-11-21)
**Status**: implemented (plan step 5, task 6).

- **Every field in the inspector**: each field of the file has a control. Lists of choices are **tick-box pickers**, not drop-downs:
  a zone's terrains (the terrains the session's tables, `TemplateEditorSession.Content`, call passable), its neutral town types (the
  playable towns), the week events' factions (`WeekEventSettings.Factions`) and the roads' mines. None ticked means any for terrains and
  town types (kept as null); factions ticked as the playable towns are kept as null, the default. A start zone's start buildings are a
  level per town building (0: not built; the Grail is left out) and its start dwellings a count per tier (two for tiers 1 to 4, one for
  tier 5); the validator judges the whole (ADR-030). Roads get their type, mines and gates; week events the weeks before the first.
- **Zone presets** (`ZonePreset`, `ZonePresets`, Core.Generation): a name and a zone's settings without what belongs to the zone (id,
  slot, team, mirror, level, graph place). Built in: Rich treasure, Mine junction, Guarded start. The session's `AddZone(preset, x, y)`
  ("Add zone x (preset)") and `ApplyPreset(id, preset)` ("Apply preset p to zone x") are one step each; applying keeps the zone's own
  fields, gives a zone made a start zone the lowest free slot (refused when none is free) and drops slot and team otherwise, and goes
  through the mirror sync (ADR-272).
- **User presets are files** (`ZonePresetFolder`, Core.Data): `*.ewzone.json` holding the template format's version, the name and the
  zone, in `user://template-presets/` (the app's `ZonePresetFiles` behind the panel's `IZonePresetFiles`, since Godot.UI does not use
  Core.Data). The name makes the file name (characters a file name cannot have become `_`); saving over a name replaces it; a file that
  cannot be read, or one of a newer template format, is left out of the list; a list, range or band a hand-edited file leaves null is
  made empty (`ZonePresets.Settings`, which also copies the tables, so zones made from one preset share none), and Delete finds a preset
  whose file was renamed by hand. The lists are read each time a preset menu opens, so
  presets saved elsewhere show without a restart.

### ADR-274: The template preview and Generate many (ADR-087, ADR-117, 2026-11-21)
**Status**: implemented (plan step 5, tasks 7 and 8).

- **The template editor generates in the core** (`TemplateBatch.Generate`, Core.Generation): every start slot a player, towns drawn from
  the seed, as `EditorMapGenerator` makes it. The panel runs it off the main thread and shows the map in a **Preview** tab beside the
  graph instead of opening it; the app only opens a map it is handed (`TemplateEditorHost.Open`, "Open in map editor"), and gives the
  content tables (`TemplateEditorHost.Content`). A newer Generate drops the result of one still running. A handed-over map belongs to the
  map editor, so opening again generates the seed afresh rather than sharing a `GameState` between two sessions.
- **The picture is core data** (`ZonePicture`): each tile's minimap cell (`Minimap.Build`, omniscient) and its zone from the generation's
  `ZoneLayout`, the borders between zones and a label tile per zone (its tile nearest the mean of its tiles, so a bent zone's label stays
  on it). The view (`ZonePictureView`, Godot.UI) only colours it: at three or more pixels a tile a border is the tile's last pixel row or
  column, below that the tile is darkened. Built off the main thread with the map.
- **Generate many** (`TemplateBatch.RunAsync`): N seeds (default 20, at most 200) counting up from the top row's seed, at most
  `DefaultParallel` (half the processors) at once through `Parallel.ForEachAsync`, cancellable, returned in seed order; a template with
  errors, a size it lacks or a bad count is refused before any map. Each map (`BatchMap`, `Check`) has the `sim maps` checks without the
  AI's play: the generator's problems, the same digest from a second generation, `MapConnectivity.UnreachableRivalTowns`, the map
  validator's errors. Fairness is the generator's own `StartMeasure`s (already computed per map); per map each measure's **imbalance** is
  (largest - smallest) / mean in percent, and the batch's `BatchSummary` gives how many passed and the smallest, mean and largest of the
  attempts and of each imbalance. A batch's maps equal single runs of their seeds (tested).
- **Workers never call Godot**: many workers deferring calls at once crashed the engine, so Generate's task and the batch's workers queue
  their results (`ConcurrentQueue`) and the panel drains the queue in `_Process` while one runs, dropping a Generate older than the newest
  and what belongs to an older batch. A batch runs on while the panel leaves the tree (it does at every map open) and stops only when
  the panel is freed. Handed-over maps are remembered weakly, so the panel keeps no closed map alive.

### ADR-275: The shortcut editor (ADR-250, 2026-11-21)
**Status**: implemented (plan step 6, task 1).

- **Any command can be rebound**, in Preferences' Shortcuts tab; the keys are the command registry's, so the menus, the toolbar's
  tooltips, the palette and the tool buttons show the key in effect. A command's registered key is its default
  (`EditorCommand.DefaultShortcut`); the registry puts the user's keys over the defaults (`CommandRegistry.UseShortcuts`).
- **The rules are in the core** (`KeyChord`, `ShortcutBindings`, Core.Domain.Editing): a chord is a key name with Ctrl, Shift and Alt,
  kept as text ("Ctrl+Shift+S"); `Conflicts` lists the chords several commands share; `Changes` is what differs from the defaults;
  `Resolve` puts kept changes over the defaults, dropping changes for commands that no longer exist and changes giving one chord to
  several commands (a hand-edited file), and taking a default chord from its command when the user gave it to another (the user's
  choice wins, so a later default never silently steals a user's key). No chord is ever two commands'.
- **Conflicts are shown, not allowed**: both commands in red, each naming the other, a line over the list; OK is disabled until every
  key is one command's. The editor never runs a shared key ambiguously.
- **Kept in the editor settings** (`editor-settings.cfg`, section `shortcuts`): only the changes, by command id; an empty value is no
  key, and a key the engine does not know counts as none.
- **Capturing**: a click on a key waits for the next key press; Escape gives up waiting, so binding Escape itself is only by
  "Default" (Deselect's default). Only the commands are rebindable; the camera's keys and the panels' own keys stay as they are.

### ADR-276: The editor's F1 help, made from the design documents (ADR-250, 2026-11-21)
**Status**: implemented (plan step 6, task 2).

- **One text**: the help's pages are the design documents' own paragraphs, so the docs stay the one statement of the rules and the help
  never drifts from them. `docs/design/tools.md` (section "Map editor") and `random-maps.md` ("The template", "Editor", "Template
  editor") are built into Godot.UI as embedded resources; no second copy is kept in `res://`.
- **Pages by structure** (`HelpBook`, Core.Domain.Editing): a heading, and every paragraph or bullet that starts with a bold term
  (optionally after "The"), is a page titled with the term; a bullet with a term under a paragraph, or nested under such a bullet, is
  its child; text without a term at its start belongs to the page above. An anchor before a page is its id (so the docs' own
  `#editor-…` links open pages); other bold terms in a page are its aliases (the Terrain, Road and River tools find Brushes). The
  decision and question numbers are left out of the shown text. The docs are written so this works: each tool and each kind of
  problem has a paragraph or bullet led by its name, and new editor text keeps doing so.
- **The page for what is hovered** (`EditorHelp`, Godot.UI): from the hovered control outwards, a control's own topics
  (`IHelpTopics`: the Problems list gives the row's kind, "Hero problems"), a topic set with `Tag`, for a tab the topic of what it
  shows, the hovered control's text (a button, a label, a tab; an icon button's tooltip), then the node names ("Inspector",
  "Problems"). Where a word means two things the control is tagged: the Events panel ("Map events", not the inspector's Events), the
  workspace's page tabs, the Preferences' tabs. Links resolve anchors and `file.md#heading` targets of the two documents. A topic matches a page id, then a title, then an alias,
  ignoring case, articles, a trailing "tool" or "tab" and a plural; the Template tab prefers random-maps.md's pages, the Map tab
  tools.md's. Nothing found: the first page.
- **F1 is the Help command's key** (rebindable, ADR-275), taken in the app's `_Input` so it also works over a window (Preferences, the
  map settings) and inside text fields (a plain key rebound to it stays the field's); the Help menu opens the first page. The help window lists the pages by document and as
  sub-pages, searches titles as the command palette does, and links the page's parent, children and the docs' links.
- **Tests on the real documents**: every tool name, every kind of problem, the panels and the template's fields find a page, and no
  page shows a decision number; a doc change that breaks one fails the build's tests.

### ADR-277: The editor's UI scale and contrast (ADR-250, 2026-11-21)
**Status**: implemented (plan step 6, task 4).

- **Fit any window at any scale**: the scale is the window's content scale, so a large scale leaves few points (1600 × 900 pixels at
  200 % is 800 × 450). Rather than refuse a scale, the editor fits: when the layout is applied (at start, and when the window or the
  scale changes) the left region takes at most 30 % of the width, the right 35 %, the bottom 40 % of the height, while the kept sizes stay
  in the settings for a larger window; the boxes over the editor scroll inside the window (`EditorOverlay`); the Template tab's bars and
  the Problems filters wrap (flow containers); tab rows scroll with their arrows.
- **High contrast** is a preference (`EditorPreferences.HighContrast`), not a second theme file: `UiTheme` picks its colours by
  `UiTheme.HighContrast` (opaque near-black grounds, light frames, white text, lighter quiet and disabled text, a 2-pixel focus frame),
  and `UiTheme.Apply` again switches a running editor: every theme item is set in both looks except the text colours, which go back to
  Godot's own. The editor's panels built in code take their look from theme variations (`RegionPanel`, `DialogPanel`, `CardPanel`,
  `TilePanel`, `PagePanel`, `QuietLabel`), so they follow a switch without being rebuilt; drawn controls redraw, the Problems rows and
  the status bar's counts are shown again, and other rows coloured in code (the history, the seeds) take the new tones at their next
  refresh. The game keeps the normal look.
- **Checked by smoke at every scale**: Movie Maker records at the project's window size whatever is asked, so the scales are checked
  at 1600 × 900: the same tour of every panel and window at 100, 150 and 200 % and in high contrast, turned off at the end. AutoInput's
  points are the UI's (turned into window pixels when sent) and it scrolls a tab out of sight into view before clicking it, so one
  script runs at every scale.

### ADR-278: The editor's timing on a large map (ADR-250, 2026-11-21)
**Status**: implemented (plan step 6, task 5).

- **Timed in the editor itself, in real time**: `tools/perf-editor.ps1` generates a 256 × 256 two-level map (`ffa-8`) and runs the
  editor with `--perf=<report>`; `EditorPerfProbe` (Godot.UI, added by the editor's composition) opens it the way File → Open does,
  paints with the Terrain tool through real mouse events (a stroke over new ground every frame, Auto height on) and waits for the
  Problems panel. The statistics and the budgets are engine-free (`FrameStats`, `EditorTimings` in Core.Domain.Editing): open within
  3 s to the first frame drawn, paint at a mean of 60 fps, no frame over 50 ms while validating. Not under Movie Maker (its fixed
  frame rate hides the work) and not in CI (no GPU): run by hand, numbers compared on one machine.
- **The hot spots fixed**, each found by timing the frame's parts:
  - an Auto-height dab copied and compared every corner of the map one call at a time (`GroundEdit`): now each level's corners are
    copied whole and compared a run of equal bytes at a time (`AdventureMap.Corners`), from about 8 ms a dab to under 1 ms;
  - the minimap made its whole picture again for every `TerrainPainted`: now the painted tiles' pixels only, the texture sent once a
    frame;
  - the ground's chunks are worked out side by side on the thread pool (the meshes still made on the main thread), at opening and
    when a reshape spans chunks, from rented arrays passed to Godot as spans (new large arrays per stroke kept the collector doing full
    collections);
  - roads and rivers fill their multimeshes through one buffer at opening rather than one call a tile;
  - the fog's height range reads the corners straight from the map.
- **Measured** on the development machine: open 2.4 s → 1.3 s; painting 67 → about 110 fps (95th percentile 30 → 17 ms); the
  validation's copy on the main thread about 25 ms, its check about 100 ms on a task.

### ADR-279: A first map without a manual (ADR-250, 2026-11-21)
**Status**: implemented (plan step 6, task 6); the timed test with a person is still to do.

- **A scripted first use stands in until a person tries it**: smoke `editor-first-use` walks the path a newcomer takes (the wizard's
  blank two-player map, a town for each player from the browser, the Problems panel's fixes, Save, Test). What it tripped over is fixed;
  the plan's 15-minute test with someone who has not seen the editor stays open.
- **Things with an owner are placed for one**: the Object tool names an owner (Neutral at the start, or a player) for a town, mine,
  resource provider, garrison or dwelling (`EntryEditor.HasOwner`), and `EntryEditor.Place` sets it in the placement's undo step (an
  unknown player is refused before anything is placed).
  Before, a town was always placed neutral and its owner was found only through the Select tool and the Inspector.
- **The wizard's warnings come with fixes** (ADR-265's rule: only where the answer is clear):
  - a player without a town is offered the neutral town nearest its heroes on their level, unless another neutral town or another
    townless player's hero is as near (`OwnerFix`);
  - a hero without an army is offered what a hired hero brings: its type's starter stack (`TavernRules.StarterStack`), or, for a hero of
    no type, a week of the first creature with a growth of its owner's nearest town on its level, a random town not counted
    (`HeroArmyFix`); no fix when neither tells the creature, nor for a hero of an unknown type.
  A blank map with a town for each player and these fixes has no problem left (`FirstMapTests`).
- **The blank map says what comes next**: after the wizard's blank map the status bar names the steps (a town for each player, Problems,
  Test).
- **A file name gets its extension once** (`RecentFiles.WithExtension`, for maps and templates): a name typed over the suggested one can
  keep its ".json" and the dialog add its own; "name.json.ewmap.json" is saved as "name.ewmap.json", unless that file exists (the
  dialog asked about the other name), then as picked (`RecentFiles.SavePath`).

### ADR-280: The editor overhaul closed (ADR-247, 2026-11-22)
**Status**: implemented (plan step 6, task 7).

- **The target list is ticked item by item** in [editor-plan.md](../../docs/papers/editor-plan.md#target), each with what shows it.
  Discoverable, Safe, Fast, Truthful and One look are met; Direct waits for the timed test with a person (ADR-279).
- **What the check found is fixed**, for Discoverable:
  - every tool has a key: R Road, I River, Z StartZone, G Height, C Scatter, N Monster, H Hero, K LinkGates, P Paste, B Grail, beside
    T, O, E, V and M; none of the camera's W, A, S, D and Q (E, its other key, was Erase's already); each can be rebound (ADR-275);
  - a tool the user picks (button, key, Tools menu; `ToolPalette.Pick`) says in the status bar what a click or a drag does with it
    (`IEditorTool.ClickHint`); code that switches tools on its way to its own message (paste, stamps, the browser, links) does not;
  - the bookmarks' Store is in the View menu (View > Store bookmark), not only on its key; both bookmark lists are empty off the Map tab.
- **Left open, in the roadmap**: the first-use test with a person; the drop-downs step 3 left (since done, ADR-281); the owner's look
  at the workspace, which replaces step 0's greybox sign-off now that the editor is built.
- **A finished plan stays in `docs/papers/`** as the report of how the work was done (as the code review, relief and refactoring
  plans do since the docs were restructured): no `archive/` folder.

### ADR-281: Content from pictures, short lists from drop-downs (ADR-255, 2026-11-22)
**Status**: implemented (step 3's done-when, left open by ADR-280).

- **What step 3's "nothing from a plain drop-down" means**: the game's content (creatures, heroes, artifacts, spells, skills) is
  picked from the searchable picture grids (ADR-255) everywhere in the editor, and a faction always shows its crest. A drop-down stays
  where the list is short and fixed (a disposition, a road type, a symmetry, a difficulty, the UI scale), where it lists files
  (templates), or this map's own towns, objects and prisons, which are found by name and place.
- **Moved to pictures**: the Monster tool's creature (`ToolOptions.Picker`), the Victory and loss tab's hero and artifact; the crests
  on Generate's town per player and the template editor's faction tick boxes. A picker's grid goes with it when its row is rebuilt (a tool's options), and a picker's list can
  change under it (`PicturePicker.SetItems`, the map's heroes).
- **"Any player" in a condition is any player**: its item had id -1, which a Godot drop-down takes as "number by index", so the
  condition was made for the first player.

### ADR-282: Side bars, one panel per region, and the plan's check (EDIT-1, 2026-11-22)
**Status**: implemented (the follow-ups the check found are open in the plan and the roadmap).

- **Side bars, as in IDEs**: a thin bar on each edge of the window with a button per panel, its icon over its name. The left bar
  holds the left region's panels at its top and the bottom region's at its foot; the right bar the right region's. A button shows its
  panel and opens its region, or collapses the region when its panel is the one showing; the buttons of the panels in sight are lit.
  F11 hides the regions and keeps the bars. The bars take their width from the regions' default sizes, so the map keeps its room.
- **One panel per region**: a region shows its panel under a header (its icon, its name, a Hide button) instead of a tab bar. The
  header is as tall as the tab bar was. EDIT-1 stands: fixed regions, no docking, no floating windows.
- **A compact tool palette**: a tool's button is its icon alone, its name and key in the tooltip; the tools take two or three rows. The
  Object tool's options no longer repeat what the status bar's hint says, so the browser keeps the room.
- **Every scrolled panel of the editor keeps the scroll bar's room** (`ScrollMode.Reserve`, made in one place: `UiScroll`): with the
  bar shown only when needed, a panel whose height depends on its width (the tools wrapping, the browser's card) turned the bar on and
  off without end at some widths, and the editor hung (the left region at 268 px). The regions' panels, the browser's list, the events,
  the bans, the map settings' pages, the shortcut editor, the template editor's inspector and gallery, and the overlays' room all scroll
  this way.
- **From the check of the plan** (the plan's "After the close"): Find on the map (Ctrl+F) is Go to's box that also finds the map's
  objects by their kind ("gold mine": every gold mine, named or not, after the names; `MapGoTo.Find(…, kinds: true)`), so an unnamed
  object can be found without knowing its id; Go to finds an object or a hero by id ("#12"); the top-down view is orthographic. The
  icons prompted but not drawn (sheets C4 and C7) and those with no prompt yet (new sheets C12 and C13: the panels of the side bars,
  Find, sample maps, the exports, the Map and Template tabs) have their `UiIcon` values, so a file shows once it exists; a lettered
  placeholder stands in until then.

### ADR-283: The Measure tool (EDIT-1, 2026-11-22)
**Status**: implemented.

- **What it measures**: the route the game's pathfinding takes between two tiles, for a hero with the movement points a day the user
  picks (100 to 5000; 1500, a hero with no army, at first) and of the player picked. Two clicks pick the tiles; between them the route
  follows the pointer; a third click starts again. Nothing is edited, so nothing goes through `MapEditorSession`.
- **The game's route, not the analysis's reach**: unlike the fairness analysis's scout (ADR-263), which walks on past guards and visits,
  the measured hero walks as one in the game does: round guarded tiles and visits, onto a monster, a hero (not an allied one) or a
  barring quest object as the route's end, through gates; the fog is ignored. `PathFinder.FindPathFor` is `FindPath` for a hero not
  on the map; `MapMeasure` gives a stand-in of the player (no army, skill or artifact: at home on no terrain, the costs of the scout
  with no town) and counts the days again
  with the points picked, by the game's rule (a day ends when a step leaves no point).
- **Shown as the game shows a route**: the world view's `PathPreview` draws it by day; the status bar gives the steps (a gate's jump is
  none), the movement points and the days. No route, a start no hero can stand on, or one tile: the status bar says there is no route.

### ADR-286: Context menus; the Object tool's random variant and road snapping (EDIT-1, 2026-11-22)
**Status**: implemented.

- **Context menus from the registry**: a right click on the map, a browser entry, a region's header or a panel's side bar button opens
  a menu of command ids, shown as the menu bar shows them (`CommandPopup`, shared with `MenuBarView`: greyed with the reason, the
  shortcut, the tick). Which commands each menu lists is the app's composition; a group that does not apply is left out and the stray
  separators with it (`MenuItems.Tidy`). The map's menu follows the selection (things, tiles only, nothing); a right click on a hero or
  object not selected selects it first, as Select's click would (`SelectionEditor.PickUnlessSelected`). A browser entry's menu chooses the entry and offers the Object tool,
  Favourite and Find on the map (new commands `browser.favourite` and `browser.find`); the right click no longer toggles the favourite by
  itself. A panel's menu lists its region's other panels, what the panel works with (History: Undo, Redo), the region and Hide all.
- **Random variant**: `BrowserCatalog.VariantsOf` is the entries of the chosen one's category and group, placed alike and of the same
  order (tier), the chosen first; an entry with no group has none but itself. `EntryEditor.PlaceAny` draws among those that fit from
  the scenario's random numbers as one undo step (undo puts the draw back; no draw when one or none fits); a variant other than the
  chosen one counts only where it suits the terrain.
- **Road snapping**: `EntryEditor.Spot` moves a thing with an entrance up to 3 tiles (`SnapReach`) so its entrance is on a road or
  beside one (a tile round it not its own), the nearest fitting place first, then the entrance on the road, then top and left; none: it
  stays. `Preview`, for the ghost, is the first variant that fits where it goes: Ok exactly when the click places something; with
  Random variant on, the one drawn may be another of another shape and spot.

### ADR-287: The other level ghosted in the map view; the height brush's falloff (EDIT-1, 2026-11-22)
**Status**: implemented.

- **Ghost the other level**: one switch of the view (`MapViewContext.GhostOtherLevel`; View > Ghost the other level, the minimap's box,
  the map's context menu), kept from map to map, not saved with the map. On a map of two levels the shown level's ground mixes in the
  other level's terrain colours at the minimap's share (35 %), tile by tile: the ground shader reads the other level's terrain map
  (`ghost_map`, the texture that level's view already keeps up to date) and each terrain's flat palette colour. Only the terrain: the
  other level's objects, roads and heights are not drawn, so nothing of it can be mistaken for the shown level's or picked. The minimap
  ghosts with the same switch. The game never sets it.
- **The height brush's falloff**: `HeightEditor.Raise`, `Lower`, `Level` and `Smooth` take a falloff, 0 to `MaxFalloff` (6) tiles past
  the brush's full circle over which the strength fades smoothly (`DefaultFalloff` 1, the brush as before); 0 is a hard edge, the
  circle's corners at full strength and none past it. The Height tool's Falloff box passes it; From terrain has none (it reshapes from
  the terrains, which blend by themselves).

### ADR-288: The editor app's composers (EDIT-1, 2026-11-22)
**Status**: implemented.

- **`Main` is composition and input mapping only**: it makes the editor's lasting parts (the camera, the file services, the settings),
  builds the views and the panels for each map opened (and again for a resized one), and routes the pointer to the tool in use and the
  keys to the commands.
- **One composer per area**, a plain class in the app, registering its commands into each map's registry and holding what its
  commands do: `FileComposer` (new map, open, save, the exports, the template files, quit), `EditComposer` (undo, the selection, the
  stamps, the browser's choice), `MapComposer` (the map settings window, resize, crop), `ViewComposer` (tabs, regions, levels, the
  grid, the camera, Go to and Find, the panel commands, jumps), `TestComposer`, `WindowComposer` (palette, preferences, help, the
  preferences applied), `GenerateComposer` (the templates offered, generating), `MenuComposer` (the menu bar, the toolbar, the tool
  commands) and `ContextMenuComposer` (ADR-286). The order of registration stays the order the palette and the preferences list.
- **`EditorParts`** is what they share: the parts kept from map to map, and the open map's (session, view context, workspace, the
  panels the commands need, the registry), set again on each Open. A composer reads them when its command runs, so it always works on
  the map open; `Say`, `IsBusy`, the tab checks and the command helper live there. The editor's folders are `EditorFolders`.
- Nothing moved to the libraries or the core: the composers hold composition (which window opens, which panel shows, the messages
  said), and the editing goes through `MapEditorSession` as before.

### ADR-290: The plan's second check: link arrows, Escape, the problem's culprit and background fairness (EDIT-1, 2026-11-22)
**Status**: implemented.

A second check of [the editor plan](../../docs/papers/editor-plan.md) against the code found these left out, and they are built:
- **Links drawn as arrows** (the plan's tools table): while the LinkGates tool is picked, `SelectionView.ShowLinks` draws every gate
  link on the shown level as an arc raised over the things between, with an arrowhead where a hero comes out: two-way gates cyan (a
  pair has a head at each end), one-way portals orange; a gate whose partner is on the other level gets a post with a head pointing up.
  The gate picked first is outlined until the second click. Redrawn when objects are placed, removed or moved, or a link changes.
- **Escape drops the selection or the tool** (the plan's shortcuts): a tool can be in the middle of something (`IEditorTool.IsBusy`,
  `Abort`: a gate picked to link, a route measured); Escape drops that first, then ends pasting, then drops the selection, and with
  nothing selected picks the Select tool. Before, Escape only deselected and was greyed with nothing selected.
- **A click on a problem selects the culprit**: the hero, else the object, on the problem's tile is selected and inspected as a jump
  link does it (ADR-254); a problem of the ground alone shows its tile. `MapIssue` stays as it is: the tile names the culprit.
- **The fairness numbers in the background** (the plan's "validation, analysis … run on tasks over a snapshot"): the Fairness panel
  works them out on a task over a copy of the map made as the problems' is, and the status bar shows "Analysing fairness…" beside
  "Checking the map…". A map the copy refuses is analysed on the main thread, as before.
- **The Monster and Hero tools' ghost** ("as the Object tool does"): the cell under the pointer, red where it does not fit;
  `MonsterEditor.Check` gives what `Place` would.
- **The owner on the status bar** ("Gold mine (Red)" in the plan's layout) for a hero or a thing with an owner; **Test on the
  toolbar** (the plan's layout).

Left as built, by earlier decisions: the map picture exports the level shown (ADR-266); a player's start is the town or hero placed
for them, not a setting of the Players tab; the overlays work on the main thread (they read the live view and are quick); the
template's history is its own list in the Template tab (ADR-268); scenery is turned by commands on the selection, not in the
inspector (ADR-252).

### ADR-416: Free paths, obstacle fill and large scenery on random maps (ADR-157, 2026-11-29)
**Status**: implemented (2026-11-29; step 2 of the [map density plan](../../docs/papers/map-density-plan.md)). Random map generator version
**17** (every generated map changes). Numbers are placeholders. What the obstacle density means is RMG-15, answered by ADR-417. The
mirrored zones' copy is refined by ADR-427 (pieces that do not lie exactly lie near, or as a piece made for the image's ground).

- **Scenery fills what is left, last** *(choice)*: `TerrainPainter` paints terrain and walls only; `ObstacleFiller`, after the treasure
  and the obelisks, fills a share of each zone's fillable ground (open ground no object, road, free path, town's clearing, passage or
  river takes). The obstacle density is that share: sparse 30 %, normal 52.5 %, dense 72.5 %, the middles of the plan's targets, each
  tile by its terrain's `SceneryDensity.Fill` (forest floor 110 % down to sand, beach and ice 90 %; narrow, so every terrain stays in its
  target). Before: 4 / 10 / 20 rock clumps per 1000 tiles turned into scenery (ADR-157), 2–3 % of the ground on sparse.
- **Free paths keep everything reachable** *(choice)*: `ZonePaths`, after the roads, joins every passage of a zone (and the middle of a
  zone without a town) and waypoints 6 / 8 / 10 tiles apart by a minimum spanning tree over walking costs, plus one in six of the other
  pairs of nodes whose areas touch. One search from all the nodes gives the areas; the tree over their borders is one of all the walking
  costs (Mehlhorn), so a 160 map's paths take one search a zone, not one a node. **Entrances are leaves, never nodes**: a visit ends a
  move, so an entrance where ways met would cut off what lies beyond it once the ground around is filled (the review found it on 8 of 46
  dense maps with entrances as nodes). Each entrance gets a spur to the nearest path, through its guard if that is the way: the objects
  already placed when the paths are laid, the treasure and obelisks after. Roads are paths two tiles wide (not the road's end on an
  entrance). The filler never fills a path, so nothing is cut off by construction; `MapFairness` still checks it, and a test walks
  every shipped template's dense maps from the starts as it does.
- **Towns' clearings**: the free tiles within 2 of a town's cells stay open.
- **Largest first**: pieces of 6 cells or more until half the share, then any piece; `SceneryPlacer.Pick` keeps ADR-157's kind weights,
  a single rock where nothing else fits. No piece goes past the zone's target, so every terrain stays inside its density's band.
- **Mirrored zones** (ADR-117): the first zone of a mirror cycle is filled and its images get its pieces through the symmetry, turned to
  lie as the image (scenery orientations, ADR-252); image cells that are not fillable there are covered with what fits, then the image is
  topped up to its own share. The paths choose by the first zone's frame (`ZoneLayout.Unmirror`). A mirrored zone's objects are not
  always exact images (footprints are not mirrored), so the share filled is equal and most pieces are copies, not all.
- **Large scenery**: nine kinds in `scenery.csv` (mountain, forest, lake, crater, volcano, ice ridge, dune ridge, cave pillars, mire), two
  sizes each (mountains three, as the plan's table has) and shaped with free cells; volcano, mire and dune ridge got a second size the
  plan's table did not have (5×5, 5×3, 6×3), so every kind comes in at least two. Until the art (plan step 8), the placeholder model gives each large kind a colour and a height. The editor's
  Scatter tool offers them too.
- **Measured** (`sim density all`, 20 seeds): every zone of the eight shipped templates, all sparse, has 29.6–31.0 % of its fillable
  ground under scenery, against 2–3 % before; the paths, clearings and passages leave 60–73 % of a zone fillable (was 77–92 % with only
  the roads kept); the mean walk to an object stays 6–13.5 tiles. `MapDensity` on a generated map keeps the same tiles out of the
  fillable ground as the filler.

### ADR-417: Random map density: the owner's answers to RMG-14 … RMG-22 (owner, 2026-11-29)
**Status**: accepted (2026-11-29); being built by [map-density-plan.md](../../docs/papers/map-density-plan.md#plan): steps 1 and 2 built
(ADR-416), step 3 (ADR-418), step 4 (ADR-419), step 5 (ADR-420), step 6 (ADR-422), step 7 (ADR-424), step 8 (ADR-425): built.

- **Owner**: the recommendations of [map-density-plan.md](../../docs/papers/map-density-plan.md#questions) for every question:
  - **RMG-14** how much treasure: HoMM3's number of piles, a band's `density` per 500 tiles, the values tuned by AI games in step 6;
  - **RMG-15** what the obstacle density means: the share of the ground the paths and objects leave that is filled, sparse 25–35 %,
    normal 45–60 %, dense 65–80 % (built by ADR-416);
  - **RMG-16** piles: one to five objects behind one guard, in a pocket off the path;
  - **RMG-17** the map's monster strength: chosen on the new-game screen and the Generate panel, as in HoMM3;
  - **RMG-18** free-roaming monsters: none (RMG-3 stays): every monster guards something;
  - **RMG-19** new object families: map dwellings, spell boxes, signs and Seer's Huts; zone object overrides later;
  - **RMG-20** ground clutter: yes, in the view only, with a setting to turn it off;
  - **RMG-21** `count` stays beside `density`, exactly one per band, so user templates still load;
  - **RMG-22** the four new templates: Three Crowns, Six Banners, Frostheart and Deep Roots.
- The plan's steps follow from these: step 5 (the monster strength) and the Seer's Huts of step 4 are no longer optional.

### ADR-418: Treasure by density, in piles, in pockets behind one guard (ADR-064, ADR-417, 2026-11-29)
**Status**: implemented (2026-11-29; step 3 of the [map density plan](../../docs/papers/map-density-plan.md)). Template format **v11**,
random map generator version **18** (every generated map changes). Numbers are placeholders for step 6's tuning; its guard thresholds are
superseded by ADR-422. Changes RMG-2's guard
threshold (one value, 1000) to one by the zone's strength.

- **Density beside count** (RMG-21): a treasure band has either `count` or `density`, piles per `TreasurePlacer.DensityArea` (500) tiles of
  the zone, rounded (HoMM3's meaning). The validator wants exactly one, at least 1. Older files have counts and load unchanged, so there is
  no migration step; samples of v10 and v11 are pinned (`TemplateFormatTests`). The template editor's band row has a Count / Density switch.
- **Piles** (RMG-16, `TreasurePiles`): a band item is a pile of one to five objects that share its drawn value exactly (`Split`, each
  share within a quarter of an even one). In order: one in 3 a site (ADR-068, a pile of one, worth its own value); from 5000 one in 5 a
  Pandora's Box; from 4000 one in 4 a map marketplace (one a zone); else one roll of four: from 4000 two give a hoard (the best artifact
  the value reaches and the rest in up to three resource piles), from 2000 one a spell scroll (level by two thirds of the value at 1500 a
  level, up to 3; the rest in up to two resource piles), from 1500 one two or three chests; the rest two to five resource piles. No share
  below 250 (a chest 500). A pile that finds no pocket for all its objects is tried as its first object worth the whole value.
- **Pockets** *(choice)*: the objects' entrances stand around the pile's **mouth**, an open tile beside a free path (else one a spur joins
  to the paths), with no other entrance or passage beside it. A guarded pile's guard stands on the mouth in Area mode, and in a zone with
  paths scenery (`SceneryPlacer.Cover`) seals every other open tile around the entrances, so the pile is reached only past its guard; a
  spot where a kept tile (path, road, passage, river, clearing, mouth) or an open tile of another zone touches an entrance is not taken.
  An unguarded pile's mouth is kept open. The filler never fills a mouth (`ObstacleFiller.Kept`), counts the seals toward its share, and
  `MapDensity` leaves the mouths out of the fillable ground.
- **No ground cut off**: a pocket whose objects and seals split the open ground within 4 tiles of it is not taken, and the zone's paths are
  one network (`ZonePaths` joins a road's stretch the tree does not reach), so a pocket beside a path never closes off a town or an
  obelisk; `MapFairness` checks that obelisks and signs are reached too. **Seal budget**: before each pile the seals may take the zone's
  obstacle share of the ground still fillable; past it a guarded pile goes unsealed, its Area guard still guarding every entrance. Found by
  the step's invariant review with bands of HoMM3's density (d10 + d5 in every zone), which also showed seals at up to 64 % before.
- **Spacing**: mouths keep `PileSpacing` apart: 5 tiles below a total band density of 8, one less for every 4 more, 2 from 16 (a band by
  count counts as the density its piles make).
- **Guards**: a pile worth more than `GuardThreshold`, weak 3000, average 1500, strong 800 (was 1000 for all), gets one guard of 40–60 %
  of its guarded value × the zone's strength, half in start zones (as before). Sites that fight for themselves get none.
- **Mirrored zones** (ADR-117): the counts and spacing go by the first zone's area; the values and contents come from the first zone's
  streams; the mouths are ordered by a number drawn per tile of the first zone's frame (`pile-places`), where each pile's search starts is
  such a number; the seals' scenery comes from a stream of each zone (`pockets`); the tiles around a mouth are tried in the first zone's
  frame. The map-wide limits are the same for a whole mirror cycle: its zones are placed one after another, a site limited per map takes
  room for every zone of the cycle, and relics go only to zones that are their own image. So mirrored zones' piles are alike even where
  the zones differ by a tile (`TreasurePileTests`).
- **Measured** (`sim density all`, 20 seeds, the shipped templates still by count): scenery stays 29.8–31.0 % of the fillable ground,
  `sim maps` passes on all 24 maps; objects per 100 tiles rise with the piles' extra objects, guards fall a little with the higher
  thresholds.

### ADR-419: New object families: map dwellings, spell boxes, Seer's Huts and signs (RMG-19, ADR-417, ADR-418, 2026-11-29)
**Status**: implemented (2026-11-29; step 4 of the [map density plan](../../docs/papers/map-density-plan.md)). Random map generator version
**19**; no template or map format change. Numbers are placeholders for step 6's tuning; the Seer's Hut's target zone is refined by ADR-422. Zone object overrides (RMG-19) stay for later.

- **Map dwellings**: after the site, box and marketplace draws, one pile in `TreasurePlacer.DwellingOdds` (6) is a map dwelling of a base
  creature (the playable towns' and the neutrals') whose `DwellingValue`, a week's growth × fight value × 1.5, lies between half the drawn
  value and the value; at most two of a tier a zone; worth its own value, a pile of one. Tiers 3–5 keep their own guard rolled at game
  start (ADR-068); a tier 1 or 2 dwelling worth more than the zone's threshold has its own creature as the guard on the mouth (the plan's
  "a dwelling's guard is its own creature").
- **Spell boxes** *(choice)*: a Pandora's Box's contents are one kind of four, the fourth spells: a level drawn among those where one to five
  spells at `BoxSpellValue` (1000 × the level) make the value, and as many different spells of it as the value buys. The spells are a hero
  event of `SpellAction`s that the box runs for its opener (ADR-100's box event), so `BoxContents` and the map format stay as they are; a
  hero without a spell book learns none, as with every taught spell.
- **Seer's Huts**: then from `SeerHutThreshold` (3000) one in `SeerHutOdds` (12), at most one a zone, unguarded, worth the value. It asks
  (`QuestForms.Artifacts`) for a minor artifact, no scroll, which after every zone's piles is placed as a pile of its own worth 4000 and
  guarded by it in the hut's target zone (`QuestTarget`: another zone, not a start zone while there are others, drawn for the first zone of
  the mirror cycle and turned for its images), else in the hut's zone; the reward is the value as gold or four fifths of it as experience.
  If no zone takes the artifact the hut asks for a hero level (the value / 1000, 5–15). Streams `seer-targets` and `quests`.
- **Signs**: `SignPlacer`, after the obelisks: one sign post a zone with paths, its entrance beside a path and none of its cells beside a
  pile's mouth or another entrance, with a line from a short placeholder table; no value.
- **Map events**: `GeneratedMap.Events` holds the huts' quests (`seer-<id>`) and the spell boxes' events (`box-<id>`); `ScenarioAssembler`
  gives them to the scenario, so the game and the editor's generated maps have them.
- Tests: `ObjectFamilyTests` (dwellings' value, tiers and guard creature; spell boxes' level and count; huts' quest, artifact pile, guard,
  reward and one a zone; signs beside a path, one a zone; a generated editor map with its events and no validator errors).

### ADR-420: The map's monster strength multiplies every generated guard (RMG-17, ADR-417, 2026-11-29)
**Status**: implemented (2026-11-29; step 5 of the [map density plan](../../docs/papers/map-density-plan.md)). Save and replay format **8**;
no generator version change (normal gives the maps of version 19).

- `MapMonsterStrength` (weak, normal, strong) is chosen on the new-game screen (beside the difficulty, random maps only), on the editor's
  Generate panel and by `sim generate --monsters`; normal is the default. *(choice)* It **multiplies** each guard's power the generator
  places (`MapMonsters.Percent`: 50 %, 100 %, 150 %; placeholders for step 6) on top of the zone's own strength (the plan's "multiplies the
  zones' guard strength"; the "plus the template's" of the step's line read as this), rather than moving each zone a step as HoMM3 does:
  one number, and zones of no strength stay unguarded. It scales piles' guards, mine guards, connection guards and garrisons and neutral
  town garrisons (`GeneratedMap.GuardPower`); whether a pile is guarded stays the zone's threshold (ADR-418). Guards rolled at game start
  (banks, dwellings, abandoned mines) are not changed.
- `MapGenerator.Generate` / `GenerateBest` / `Build` and `EditorMapGenerator.Generate` take it; `GeneratedMap.Monsters` keeps it; an editor
  map's description names a strength other than normal. `GenerationInfo.Monsters` saves it with a generated game (format 8; a file of
  format 7 or older reads as normal).
- Tests: `MapMonsterStrengthTests` (the percentages; four duel maps' guards about half and one and a half as strong; the piles and passages
  unchanged; saved and read back, an older save as normal; the editor's description).

### ADR-422: The shipped templates by density, the guard thresholds and the density target (ADR-417, ADR-418, 2026-11-29)
**Status**: implemented (2026-11-29; step 6 of the [map density plan](../../docs/papers/map-density-plan.md)). Random map generator version
**20**; the shipped templates move to template format v11. Supersedes ADR-418's guard thresholds and refines ADR-419's Seer's Hut target.

- **Every shipped template's treasure by density**, by the zone's role (*choice*; [random-maps.md](../../docs/design/random-maps.md)):
  start zones 400–900 d5 and 900–1800 d1; treasure zones with weak monsters 1000–2000 d5, 2000–4000 d2, 4000–7000 d1; average
  800–2000 d4, 2000–5000 d3, 5000–9000 d1; strong 1500–4000 d5, 4000–8000 d2, 8000–14000 d1; junctions keep none (a crossing: towns,
  mines and guards). Obstacles stay sparse everywhere: thicker obstacles are the owner's call per template (the target holds for each).
- **Guard thresholds** weak 1200, average 800, strong 500 (were 3000 / 1500 / 800): with the treasure zones' bands most piles are
  guarded, which the guards-per-100-tiles target needs. The guard's share of the value (40–60 % × the zone's strength) and the pile
  table stay; **`DensityArea` stays 500**, HoMM3's, so a template's densities read as HoMM3's (the bands above set the richness).
- **The density target in code** (`DensityTarget`): the plan's target table per zone type, obstacles and monsters; junctions are held
  to their scenery only, start zones not to guards. `sim maps` checks each shipped template over 20 maps at its middle size
  (`--density N`) and fails one off it; `sim density` lists the misses and fails on a shipped template's; the template editor's Seeds
  tab draws a mean off its target in the warning colour and lists the misses. Over 20 maps every shipped zone is on it.
- **AI games before and after** (`sim game`, 4 seeds a template at its smallest size, 100 days; the before is generator version 19 with
  the counted bands):

  | Template | Days (mean) | Wins by seat | Battles a game | Army power a player at the end |
  |---|---|---|---|---|
  | Duel 72 | 64 → 54 | 2 / 2 → 1 / 2, one unfinished | 26 → 25 | 69k → 121k |
  | Mirror duel 72 | 49 → 49 | 1 / 3 → 2 / 1, one unfinished | 18 → 24 | 43k → 66k |
  | Two against two 96 | 90 → 94 | 1 / 1, two unfinished → 0 / 1, three | 47 → 64 | 152k → 259k |
  | Free for all 96 | 94 → 101 | one win → all unfinished | 62 → 97 | 219k → 224k |
  | Eight kingdoms 128 | all unfinished | — | 98 → 130 | 285k → 295k |
  | Twin Vales Small / Twin Vales / Large (tournaments, 15 days) | — | 1 / 3 → 3 / 1; 1 / 3 → 1 / 3; 2 / 2 → 2 / 2 | — | champions' median army 10.5k → 12.6k; 28.9k → 21.9k; 13.9k → 12.7k |

  The AI's turn, timed alone (two games each): duel 41 → 92 ms, two against two 39 → 48 ms, eight kingdoms 39 → 60 ms.

  Richer maps: a start zone holds two to five times the treasure value it did (unguarded), a treasure zone three to four and a half
  times (most of it The games show no runaway: lengths and wins move within the seeds' noise (four seeds), the AI fights more and its armies are larger on
  the two-player and team maps, and its turn takes up to twice as long (more piles and fights; under 0.1 s). Values per pile can come down if longer games show
  the economy too rich (RMG-14).
- **Fixes the games and the steps 4–5 review found**: a Seer's Hut sends only to a zone whose mirror cycle fits its own (its length
  divides the hut zone's), so a hut in a zone that is its own image no longer gives one zone of a mirrored set an extra artifact pile;
  a pile's spur to the paths searches its neighbours in the first zone's frame, so mirrored zones' spurs are images; `sim generate
  --monsters` refuses a number. A guard (a stack, or a mine's or dwelling's) that wins with none of its own creatures left (a Breeder's
  imps stood) leaves the map or leaves its site unguarded, where it stayed as a stack of none that crashed the next encounter; a stack that
  leaves so counts as beaten by the player whose hero fought it, for the map events and quests that wait on it.
- Tests: `DensityTargetTests` (the target, the check, every shipped template by density, the duel on target),
  `TreasurePileTests.MirroredZones_GetTheSamePiles_WithSeersHutsInZonesOfTheirOwnImage`,
  `GuardTests.AGuardThatWinsWithOnlySummonedCreaturesLeft_LeavesTheMap` (with the defeat recorded); the pinned maps at version 20.

### ADR-424: Four new templates: Three Crowns, Six Banners, Frostheart and Deep Roots (ADR-417, ADR-422, 2026-11-29)
**Status**: implemented (2026-11-29; step 7 of the [map density plan](../../docs/papers/map-density-plan.md)). Random map generator version
**20** (with ADR-422's maps); twelve shipped templates. Amended by ADR-537 for how the attempts run side by side.

- **Three Crowns**, **Six Banners**, **Frostheart** and **Deep Roots** in `src/Core/data/templates`, as the plan lays them out (zones,
  sizes, players, teams, towns, mines, monsters, connections; [random-maps.md](../../docs/design/random-maps.md)). The new-game screen and
  the editor list them with the others; `sim maps` checks them.
- *Choices* where the plan's placeholders did not hold up in Generate many and `sim fairness`:
  - **Treasure** by the zone's role as ADR-422, raised for normal obstacles' target (starts 400–900 d5, 900–1800 d2, Frostheart's rich
    starts d6 and d2), each treasure zone with a band of cheap unguarded piles below its guard threshold (300–800 d4; strong zones
    250–500 d4) so the walk to an object stays within 4 tiles without more guards; the prize zones (crown, hub, heart, core) top at
    10000–15000 d1 instead of the plan's 10000–20000.
  - **Start zones sparse**, the rest normal: in alike start zones that no symmetry makes images, normal obstacles made the walks to
    the mines too unequal for the fairness check.
  - **Three Crowns' starts have all six mines** (the larders keep theirs as extras): in a triangle the larders' rare mines stood too
    unevenly far from the towns (no seed in eight passed at the first attempt).
  - **Deep Roots is mirrored by a quarter turn** on each level (the plan said none mirrored): unmirrored, the share of the core's and
    caves' treasure each start is nearest to swung with where the gates fell, and at 192 only 3 seeds in 10 had a fair map after ten
    attempts (40 s a seed). Mirrored, 20 in 20 at every size.
  - **Six Banners' borders** hold two rare mines each, in turn (crystal and mercury, mercury and sulfur, sulfur and crystal), so every start
    has each rare resource next door, which the plan's "one each, turn about" asks.
  - **Frostheart's border guards are blue** (the Keymaster colours are red, green, blue and black). The tent of a colour now stands in the
    first zone of the first connection of that colour **in template order** (it was the shortest border first), so a template says
    where the key is: Frostheart lists far–heart first, a blue border guard too, so the tent is in the far zone.
- **`MapGenerator.Attempts` 16** (was 10): the unmirrored three- and six-player starts need more tries now and then (Three Crowns 96 seed
  10 and Six Banners 160 seed 8 found theirs at the 12th and 13th); a map that passed within ten tries is the same.
- Checked (20 seeds at every size, `sim fairness`): a fair map at the first try in 5–85 % of the seeds, and after the retries in 239
  of 240 (Three Crowns 128 seed 5 keeps its fewest-problems map); every zone on the density target over 20 maps; `sim maps` passes.
- **Mirrored zones place each pile as their first zone did** (the review of steps 6–7): the first zone of a mirror cycle records whether
  each pile went in whole, as its first object worth the whole value, or not at all (its band stopping there), and its images do the
  same, trying nothing else. Their ground is not an exact image, so each deciding on its own had made them differ silently under rich
  bands (a pile whole in one zone and one object in its image). An image without room for a pile its first zone placed reports the want
  of room, a problem the retries see. The shipped templates' maps are unchanged (the pinned maps stand). `DensityTarget.Check` holds the
  first row of a name only, so a zone called `map` is not checked again as the whole map's row.
- Tests: `TemplateTests` (the twelve keys, every shipped template valid with no warnings), `ConnectionGuardTests` (the tent by template
  order), `TreasurePileTests` (mirrored piles under rich bands: mirror-duel 72, ffa-8 128 seed 3, deep-roots 128), `DensityTargetTests`
  (a zone called `map`), the pinned maps at version 20 with the four new templates.

### ADR-425: The dense map's view: scenery culled by square, ground clutter with its setting, the editor's timing on a dense 192 map (RMG-20, ADR-417, 2026-11-29)
**Status**: implemented (2026-11-29; step 8 of the [map density plan](../../docs/papers/map-density-plan.md); the clutter at 40 % of this density since ADR-434). Views and tools only: no
rule, map file or save changes.

- **Scenery by square.** `MapObjectsView` keeps one `MultiMesh` per box size **and square of 32 × 32 tiles**, each with fixed bounds
  (the square, a tile past it, the level's height range), so the renderer leaves out a whole square out of the camera's or a shadow's
  view; before, one batch per size spanned the level and every box was drawn in every pass. An object makes a node only for parts of
  its own (a quest object's shape, a caption), so scenery makes none. A reshape of the ground finds the objects to place again from the
  tiles drawn, and an object is looked up by id, not searched for among all those known (a paint stroke on a dense map had rebuilt
  every known object's record per tile changed). The plan's "one `MultiMesh` per scenery definition" waits for the models: the
  placeholder boxes share one per size, which is fewer.
- **Ground clutter** (RMG-20): `GroundClutter` (Core.Domain, engine-free, so it is tested) gives each tile its pieces from its position
  alone: grass tufts, pebbles, flowers, reeds and bones by terrain, 0.3–1.4 a tile on average (at most 3), each placed within the tile,
  turned, sized 0.7–1.3 and shaded; none on water, rock, roads, rivers or tiles an object stands on. Repainting a tile changes the kinds,
  not where the pieces stand. `GroundClutterView` draws them per level as one `MultiMesh` per kind and square of 16 × 16 tiles,
  without shadows, only within 34 units of the camera; a change of terrain, roads, rivers, heights or objects rebuilds the squares it
  reaches once in the next frame. The objects that leave tiles bare are those the views draw (the viewer's memory in the game), so the
  clutter tells no more than the objects do; the fog's pass hides it on hidden tiles. Placeholder shapes (a cone, a flat stone, a cup,
  a stalk, a bar) until the art.
- **The setting**: `InterfaceSettings.GroundClutter` (on by default; settings files without it read as on), "Ground clutter" in the F10
  menu's Settings tab; the map editor's View → "Ground clutter" toggle, on by default, kept from map to map. Off, nothing is built.
- **The editor's timing on a dense map**: `sim generate --obstacles none|sparse|normal|dense` gives every zone that density;
  `tools/perf-editor.ps1 -Dense` times a 192 × 192 `ffa-8` map with dense obstacles (22324 objects, 19674 of them scenery, 21832
  clutter pieces). The report's first line names the objects, the scenery and the clutter with its build time. This machine, three runs
  each:

  | | Before | After |
  |---|---|---|
  | Open | 2.2–2.9 s | 1.7–2.2 s |
  | Idle frame, p95 | 17–21 ms | 6–13 ms |
  | Painting | 48–65 fps | 73–81 fps |
  | Validation's worst frame | 20–27 ms | 20–52 ms (one 52 ms frame, its main-thread copy 40 ms against 15–20 ms otherwise) |

  The clutter takes 165–280 ms to build in all (the first build and every rebuild while painting). The default timing (256 × 256,
  13956 scenery pieces, 75920 clutter pieces) meets every budget: open 2.1–2.4 s, painting 72–81 fps.
- **Art prompts for the owner's review**: the nine large scenery kinds (18 rows of `scenery.csv`) in
  [large-scenery.md](../../docs/content/prompts/environment/large-scenery.md), each with its footprint, its
  families and a proposed height; the ground clutter's `flowers`, `reeds` and `bones` beside `tufts` and `pebbles` under Scatter debris.
- Tests: `GroundClutterTests` (the same pieces every time, within the tile, each terrain's share and kinds, none on water, rock, roads,
  rivers or objects, a repaint keeps the places).

### ADR-427: Mirrored zones keep their landmarks; the step 8 review's fixes (ADR-425, 2026-11-29)
**Status**: implemented (2026-11-29; after step 8 of the [map density plan](../../docs/papers/map-density-plan.md)); the image's stand-in piece partly superseded by ADR-560 (its own kind first, landmarks within the cap). Random map generator
version **21**.

- **Mirrored zones keep their landmarks.** An image's paths, objects and rivers are alike but not exact images of its first zone's, and a
  start zone's terrain is its town's, so a third of the first zone's pieces did not lie exactly in an image (Deep Roots 160: 60–75 % landed)
  and were broken into small pieces: images had 1.5–2 times the pieces and lost a third of the large ones. Now `ObstacleFiller`'s copy
  puts a piece of the same shape made for the image's ground where the terrain differs; a piece whose image is not all fillable lies as
  near as it fits (any way round, up to `RefitReach` 4 tiles off, on at least a third of its image; a large piece may be another large
  kind made for the ground), leaving the image cells it misses open; a large piece that lies nowhere is laid elsewhere by the image's own
  fill, large pieces first. Deep Roots 160 (4 maps, towns drawn per slot): the start images 250–350 pieces against 249 in start-1
  (were 421–481), fields and caves within 2 % of theirs (were up to 20 % over). A start of a ground without large kinds (dirt) still
  has small pieces where its first zone's landmarks are. Generation time unchanged (the committed generator side by side).
- **The step 8 review's fixes:**
  - A mirror image stops where its first zone ran out of room only after the draws that pile made, so the images' later bands draw
    alike (they had differed silently on maps with problems).
  - `GenerateBest` keeps what each attempt of a wave threw and looks at them in order, so an exception is the one a serial loop would
    meet, after any clean attempt before it.
  - `GroundClutterView` builds nothing while hidden (the setting off, or the editor's terrain hidden), the marks waiting for it shown.
  - `GroundClutter.Spread` 0.3 (was 0.42): the largest piece at its largest stays on its tile.
  - `perf-editor.ps1` names its generated map with the generator version, and times a map saved with problems with a warning.
  - Seen and kept: the clutter leaves tiles bare under objects of the editor's hidden layers (the editor only).
- **The walk bound:** Frostheart's far zone and Deep Roots' core stood at the target's 4-tile walk (3.9–4.01); their band of cheap
  unguarded piles is d5 (was d4).
- **Three Crowns: one passage from each march to the crown** (the plan said two): at 128 the crown often had no room for the second
  (a problem that failed the attempt), and fewer openings make the starts' nearest treasure less uneven. Fair after the retries at every
  size in 20 seeds of 20 (128 seed 5 had not been), at the first try 10, 7 and 8 of 20 (were 6, 4 and 10).
- `sim fairness`, 20 seeds at every size of the twelve templates: fair after the retries in every seed (600 of 600); Deep Roots at the
  first try 13, 17 and 17 of 20, in 2.3–4.4 s a seed.
- Tests: `ObstacleFillerTests.MirroredZones_KeepTheirLargePieces_AndAboutTheirNumberOfPieces`,
  `TreasurePileTests.MirroredZones_DrawAlike_AfterTheFirstZoneRunsOutOfRoom` (the mirrored-pile check accepts a want of room only in an
  image), the pinned maps at version 21.

### ADR-434: Ground clutter at 40 % of its first density (owner, ADR-425, 2026-11-29)
**Status**: implemented (2026-11-29). View only: no rule, save, map format, generator or LAN change. Changes ADR-425's clutter density.

- **Owner**: 60 % less of the clutter on walkable ground.
- **Density** (`GroundClutter.Look`): every terrain's average pieces a tile is 40 % of ADR-425's (grass and forest floor 1.4 → 0.56, sand
  0.6 → 0.24, ice 0.3 → 0.12, the others alike); the kinds' weights, the three a tile at most and where a tile's pieces stand are as they
  were, so a tile keeps a part of the pieces it had.

### ADR-478: Water and cliffs: a water surface over shallow and deep beds, cliffs rising from the walkable ground, lakes as water, walkable ground shown smooth (owner, ADR-182, ADR-209, 2026-12-04)
**Status**: implemented (2026-12-04); supersedes ADR-182 b, c and h for water and rock (the cliff's foot, shallow water's height, the
limits round water and rock) and ADR-182 e's noise rule. Map format v48 (an upgrade step), generator version 23; no rule, AI, save or
LAN change: the relief stays looks only. Visible rock relief superseded by ADR-847.

- **Owner**: proper bodies of water, and cliffs where the height changes and on the edge of impassable rock, looking realistic; prompts for
  any assets needed; the walkable ground of generated maps smoother (many small bumps on some terrains).
- **Water** (`WaterView`, `water.gdshader`): one flat, transparent surface a level at the **sea level** (height 0) over deep and shallow
  water and a tile round them (and the apron past the map's edge). Its colour comes from the depth over the bed (the light's path is
  absorbed towards a dark blue-green, the water clearer where it is shallow, so the bed shows near the shore), two drifting reads of a
  wave normal map, the sky reflected at a grazing look, and foam along the waterline. It writes no depth, so the fog covers it as it
  covers the ground. Heroes and markers on water tiles stand just under the surface (`MapSpace.StandHeight`).
- **Beds**: shallow water's bed lies flat **0.25 cell under** the surface (table −2 eighths, −3 … −1); deep water's sinks 0.5 cell for each
  corner step from the shore, down to **1.5 cells** (`ReliefLimits.DeepestBed`, `ReliefShaper.BedSlope`). The shoreline (a corner with
  water and anything else round it) is held at the sea level. The splat swaps at the waterline instead of a tile's edge: above the
  surface the land's terrains, under it the bed's (the lake bed picture, else shallow water's).
- **Cliffs**: rock rises from the **walkable ground at its foot** (no longer from 4 cells): its edge corners stand `CliffRise` (2.5 cells)
  above the ground's height blurred over about 7 tiles, and climb 0.75 cell a step further in (`RockClimb`), above 4 cells and up to
  the stored limit; the generator adds crags (±0.75 cell, a rough noise two corners apart, its own `crags` stream). The 3D view lifts
  rock up to 1.5 cells more (±35 % by a noise) by its share of the tile-wide square round a point (`ReliefSurface.Lift`), so a rock
  wall one tile wide stands up and rock's corners are rounded. Steep ground (past about 40°, all of it by 60°) takes the cliff picture
  from the sides (its own layer, `cliff.png`, else rock's picture), read upright, with its normal map turned to each side.
- **Limits** (`ReliefLimits.RangeAt`): a corner with water and dry ground or rock round it is exactly 0; with dry ground (also beside
  rock) 0–4 cells; only rock above 4; only water below 0.
- **Smooth walkable ground** (`ShownRelief`, view only): the stored eighths make a gentle slope or the noise into flat terraces a step
  apart along the tile grid, which light picks out as small ledges. The 3D view draws each dry corner as the weighted mean of the dry
  corners within 2 that lie within 2 eighths of it (a larger step, water and rock keep their heights), about a third as sharp a bend
  on generated maps; the shoreline's corners move up or down by the share of water round them, so the waterline curves instead of
  running in steps. The generator's noise is no longer added on the shoreline or under water.
- **Lakes become water** (generator stage 6c, `WaterBodies`): a pond or lake the filler laid leaves the map and its blocked tiles become
  deep water; a lake on snow keeps its (frozen) model. Water blocks walking as the piece did, so no path, guard or zone changes.
- **Map format v48**: a corner with only water round it, some of it shallow, stored at or above the sea level moves to shallow water's
  bed (older maps kept shallow water as walkable ground at 0–0.25). Other corners keep their heights; "Heights from terrain" in the
  editor gives an older map its cliffs and deep beds.
- **Assets** *(proposals)*: `cliff.png` and `lake_bed.png` (with their maps) and `water_normal.png`'s role in
  [terrain-texture-prompts.md](../../docs/content/prompts/terrain-texture-prompts.md); cliff foot and rim models in
  [rocks.md](../../docs/content/prompts/environment/rocks.md) (nothing places them yet). Until they come, the cliff takes rock's
  picture and the bed shallow water's.
- Tests: `ShownReliefTests`, `WaterBodiesTests`, `ReliefTests` (the cliff's foot, deep beds, an area reshape equals the whole
  level's), `ReliefSurfaceTests` (the lift), `ReliefPainterTests` (crags, no noise on the shore, the shown ground's bend on three
  generated maps), `HeightFormatTests` (the v48 step); format samples v47 and v48, the pinned maps at version 23.

### ADR-483: Smooth diagonal shores and banks; cliff coasts: the shoreline above the water as a cliff's lip; the generator rings some lakes with cliffs (owner, ADR-478, 2026-12-05)
**Status**: implemented (2026-12-05); amends ADR-478's limits (the shoreline beside dry ground may stand above the sea level) and its
shown ground. Generator version 24; no rule, AI, save, LAN or map format change (the corner heights keep their codes; only the range a
shoreline corner may take widens).

- **Owner**: diagonal height transitions look angled (a diagonal coast's bank and waterline run in tile steps): make them smoother; let a
  surface meet water by a cliff too; the random map generator should use both kinds (smooth and cliffs) for its bodies of water.
- **Smooth diagonals** (`ShownRelief`, view only): a dry corner's mean now also takes every beach shore corner within 2 (at its shown
  height), so the bank down to the water is one even slope instead of a step per corner row; a water corner takes the mean of the water
  and beach shore corners within 2 (the bed's slope even too, held under the surface); the shore corner's share of water weighs the
  nearer of the 4 × 4 tiles more (binomial). A diagonal coast's waterline is straight to within a few hundredths of a tile.
- **Cliff coasts**: a shoreline corner beside dry ground may stand 0–4 cells (`ReliefLimits.RangeAt`); at the sea level it is a beach, above
  it the lip of a cliff. `ReliefShaper.FromTerrain` takes the water tiles with cliff coasts: their lips get the land's height with that
  water left out of the blur (as rock is), at least `CliffLip` (¼ cell), so the ground runs level to the edge, and the bed under them is a
  step deeper (−1 cell at the first corner). Levelling under objects leaves the shoreline alone.
- **Drawn along the coast's line** (`ShownRelief.Coast`, `ReliefSurface`): in the tiles round a lip and the ring past them the surface is
  the ground above the cliff (the lips' mean carried over the water) down to the bed below it, the face where the share of water round
  the point (interpolated from the corners) crosses a half, about a third of a tile wide (`CliffFace`); so the cliff's edge follows the
  coast's line, not its tiles' steps. Steep ground takes the cliff picture (ADR-478). The water's shader reads the shown surface at 4
  samples a tile (`WaterView.BedDensity`), so its depth and foam follow the face and the beaches.
- **The editor**: the height brush raises a shoreline into a cliff's lip and lowers it back to a beach; "Heights from terrain" and Auto
  height give beaches.
- **The generator** (stage 6c, `WaterBodies`): each flooded pond or lake on land at least 0.75 cell high (sand and up, by its neighbours'
  terrain) is ringed by cliffs one time in two, drawn from its own stream (`coasts`), so the rest of the map is the same either way; the
  relief pass reads `GeneratedMap.CliffCoasts`.
- Smoke `editor-coasts` (`tools/smoke/coasts.ewmap.json`): a lake with beaches and one ringed by cliffs, both with diagonal shores.
- Tests: `ShownReliefTests` (a diagonal beach's straight waterline, a diagonal cliff coast's straight edge and its drop, at two slopes;
  the bed under the surface), `CliffCoastTests` (the range, the shaper's lip and bed, an area reshape equals the whole level's, levelling
  leaves the shore), `HeightEditorTests` (the brush raises a lip and lowers it to a beach), `WaterBodiesTests` (beaches and cliffs on six
  generated maps), the pinned maps at version 24.

### ADR-527: A template's counts and values have ceilings, and a zone stops at its first mine without room (ADR-023, ADR-269, 2026-12-12)
**Status**: implemented (2026-12-12). Phase 1 of the [fourth code review's plan](../../docs/papers/code-health-plan-2026-12-11.md) (S4).
No generator version change: the generated maps are the same.

- **Why**: a template from another player could ask for two billion mines or piles, or a huge density or value; the validator
  refused only negative counts. The settlement placer scanned the zone twice for every mine even after the first found no room
  (200,000 Gold mines on a 72 map did not finish in 90 s), so the generator hung or ran out of memory.
- **Ceilings** (`TemplateLimits`, checked by `TemplateValidator`, so the generator refuses too): zone size 100; 8 player towns and 8
  neutral towns; 16 mines a resource; 64 extra piles; 16 treasure bands; a pile's value and a guard's value 100,000; a band's density
  50 per 500 tiles and its count 13,107. Each is many times what the shipped templates and presets ask (a test keeps them at half a
  ceiling or less) and keeps the work bounded on the largest map. *(choice: the density ceiling is 50, not 20, because a test of
  mirrored zones uses 40.)*
- **The mine loop** stops at a resource's first mine without room and reports each mine left out. A search that finds no room draws
  nothing from the random numbers, so the draws, the count of problems that picks the best attempt and the generated maps are
  unchanged (`GeneratedMaps.txt` untouched). Piles and treasure bands already stopped at their first failure.
- **Not taken**: a work budget or a timeout inside the generator (not deterministic); ceilings at what a map can physically hold
  (quadratic work for piles on the largest map).
- **Checked**: `TemplateTests` (the ceilings; the shipped templates under them), `SettlementPlacerTests` (200,000 mines in
  milliseconds, each reported), the Generation tests and the generated-map pins.

### ADR-533: The editor's stroke costs what it touches, and the editor opens the shown level first (ADR-478, ADR-483, ADR-521, 2026-12-12)
**Status**: superseded by ADR-670 for opening and ADR-693 for terrain chunk size. Phase 2 of the [fourth code review's plan](../../docs/papers/code-health-plan-2026-12-11.md).
Painting at 60 fps is not reached (39–42 fps).

- **Why**: on the 256² benchmark map (16,252 objects, two levels) the editor painted at 4.4 fps (72–81 fps on 3 December) and
  opened in 5.2 s. Since the shown relief (ADR-478) and the coast (ADR-483) a Terrain stroke worked the whole level's relief and
  the whole level's water bed out twice a frame, once for `TerrainPainted` and once for the `GroundHeightsChanged` that follows
  it. Behind that: ground pieces of 32 tiles rebuilt whole for a small brush, shadow casters the editor never draws, every
  levelled object gathered on each reshape, the clutter's buffers made again, the roads laid again whole. The object batches the
  plan suspected cost about 1 ms a frame. Opening read the scenery models one after another, built the hidden level and checked
  the map for the Events panel.
- **Decision, the relief**: `ShownRelief` keeps each level as an unchanging snapshot read without a lock; when the map's
  revision changes it compares terrain and stored corners with what it was worked out from and works out again only the corners
  they reach. The result is exactly a whole recompute's (tests compare random strokes cell for cell), and `ReliefSurface.Grid` has
  a part of the grid that is bit for bit the whole grid there.
- **Decision, a reshape**: the map view gathers a frame's reshapes into one and keeps heights by ground piece; roads and rivers
  are set on the moved ground rather than laid again; the water bed is refreshed over the change's reach and only when water is
  within three tiles; the clutter keeps a buffer whose count does not change; start-zone plates are kept by tile and forgotten
  over a change's reach; levelling gathers the objects whose reach overlaps the touched ones.
- **Decision, the editor's own settings** (`MapViewContext`; the game keeps the defaults): no shadow casters (its sun casts none),
  ground pieces of 16 tiles, and the levels that are not shown built after the first frame, 6 ms a frame, finished at once when
  one is shown or ghosted. Scenery models and strip pictures are asked of the loader's threads before the views are made; the
  Events panel is built when its tab first opens.
- **Not taken**: building the hidden level when it is first shown (the switch would take seconds); coarser scenery models in the
  editor (another picture); the water's surface in pieces (it is rebuilt only when the covered tiles change); moving the objects'
  instances in place on a reshape (open: it is what a large undo costs); raising a budget.
- **Measured**: painting 4.4 → 39–42 fps (a stroke frame 225 → 24–25 ms: 9 ms of edit and reshape, 14 ms of drawing); opening
  5.0–5.4 → 2.8–2.9 s on a quiet machine (3.5–4.8 s under load), the hidden level built over about 64 frames after the first
  (the worst about 0.2 s); a level switch 64–94 ms; idle counts 2,454 draw calls, 4,087,801 primitives, 4,462 batches, 12,142
  nodes. The game's counts are unchanged. 60 editor scenarios pass and their frames match the ones from before. The primitive
  budget is lowered to 4,525,000.
- **Why not 60 fps**: drawing the picture takes the GPU about 13 ms on this machine, the scenery models about 6 ms of it (1,710
  draw calls, 2.94 M primitives: the editor draws every object of the map). Under 16 ms a frame needs those drawn cheaper.
- **Open**: undo and redo of a large stroke about 0.5 s (8,408 objects added again); the road tool lays the level's roads again
  on `RoadsPainted` (about 44 ms); the minimap 45 ms on an undo; the check's stall on the main thread (30–120 ms against 50);
  about 1,000 empty strip nodes.
- **Docs**: [architecture.md](../../docs/technical/architecture.md), [development.md](../../docs/technical/development.md)
  (Editor timing).

### ADR-537: The generator's hot paths: searches on flat arrays, fairness beside relief, the first two attempts side by side, every map as it was (ADR-424, ADR-521, 2026-12-12)
**Status**: implemented (2026-12-12). Phase 3 of the [fourth code review's plan](../../docs/papers/code-health-plan-2026-12-11.md).
Amends ADR-424: the seed is no longer tried alone first.

- **Why**: `sim generate ffa-8 --size 256` took 5 s (seed 2) and 9 s (seed 1, which keeps its second attempt) against a 5 s
  target, and one attempt allocated 1.09 GB. The plan named the road search first; the profile put it at 8.5 %. The costs were
  spread: treasure 16 % (a delegate bound to a struct method in every neighbour walk, boxing), fairness 15 % (an iterator and a
  priority queue a start), settlements 13 % (the whole level flooded through a hash set for every zone, dear tests first),
  obstacles 13 %, free paths 12 % (every earlier waypoint scanned). Retries come from fairness problems (treasure, mines, the
  guard way), and fairness is the last stage: over 190 runs of eight templates and sizes no earlier stage knew an attempt doomed.
- **Decision**: the generator's searches run on flat arrays. Roads settle tiles from buckets by cost, each sorted by tile index,
  which is the heap's order (cost, row, column), so ties fall as they did. Fairness distances use Dial's buckets; its walks from
  each start run in parallel into indexed arrays, and fairness runs beside the relief (the relief writes ground heights, fairness
  reads terrain and objects). Neighbour walks use `Neighbours.Eight` in direction order. Placement tests run the cheap checks
  first and the nearest places first; reachability uses masks and stops when every entrance is reached. Base creatures are kept a
  catalog. `GenerateBest` runs a first wave of two attempts (the seed and its first sub-seed), then waves doubling up to four
  (half the processors, at least one), examined in order; a later attempt gives up at its next stage once an earlier one has
  passed. The kept map is the one trying the attempts one after another keeps: every generated map is byte for byte as it was.
- **Not taken**: retry by severity, accepting a map with fairness problems (attempts over the 190 runs would fall from about 380
  to about 190, but about a quarter of the seeds would yield another map, 8 of 30 for ffa-8 at 256: the owner's to decide, a
  generator version if taken); stopping an attempt at the stage that dooms it (none does before the last); A* for roads (another
  tie order, other maps); `ReliefShaper.FromTerrain` (5–8 %, the rules' side).
- **Checked**: 190 generated maps (ffa-8 256 and 144, duel 96 and 72, deep-roots 160 and 128, three-crowns 96, six-banners 128)
  hash the same before and after, each keeping the same attempt; `GeneratorPinTests` untouched; `GeneratorHotPathTests` (the
  nearest-first search picks what testing every place would, the road search's work pinned at 16 searches and 12,149 tiles on
  duel 72, the best of several attempts equal to one after another over ten seeds, the profile's problems under their stage).
  ffa-8 at 256 on a quiet machine: seed 2 4.9–5.4 to 2.6–3.6 s, seed 1 8.4–9.4 to 2.5–3.3 s; one attempt's allocations 1.09 to
  0.40 GB. CI's `--max-seconds` 60 to 20.

### ADR-540: The editor's and the setup screens' waits: random maps made on a task, the validator only in the Problems panel (ADR-532, ADR-533, 2026-12-12)
**Status**: implemented (2026-12-12). Phase 3 of the [fourth code review's plan](../../docs/papers/code-health-plan-2026-12-11.md).

- **Why**: measured, the main thread froze while a random map was made (1.4 s for a game's Duel, 7 s for the editor's Two against
  two at 128, more on larger maps); the whole validator ran after every save (141 ms) and on every refresh of the Events tab
  (125–188 ms); erasing looked each object up by a scan over every object (a 100×100 erase of 1,732 objects: 386 ms); the object
  browser was rebuilt on every key (12–63 ms). The template graph's change a mouse move measured about 2.6 ms and is left.
- **Decision**: a random map on the New game screen and in the editor's Generate tab is made in a `BackgroundJob<T>` (core, after
  `AutosaveWriter`, ADR-532): one job at a time, the result waiting in an inbox the node reads on its own thread, a numbered
  request so a result that arrives late or after Cancel is dropped, a failure returned as the exception it was. The request, the
  template and the content are captured on the main thread (`GameContent.All` fills itself on first read), so the task touches
  nothing shared and calls the generator through its public entry; opening the map is the main thread's. While a map is made the
  screen says so with the seconds waited, whatever would start a second map is greyed, and Cancel, a changed setting or leaving
  the screen gives the result up. The editor runs the whole validator only in the Problems panel; the save's message and the
  Events tab read that panel's last check, and say so while a check is still running ("Checking the map…", the findings marked
  as the last check's; a save's message that the map is still being checked). Editor lookups by object id go through `Scenario.FindObject`. The object browser
  rebuilds after a 0.15 s pause in typing. The seeds tab redraws its stale line only when staleness flips. The smoke scripts'
  inputs have `wait:<words>` (later inputs held while the text shows), and a run that ends still waiting is an error.
- **Not taken**: a progress bar and cancelling the generator itself (it reports no progress cheaply and takes no cancellation: a
  run given up finishes unseen on the pool); saving off the main thread (the write is 375 ms); lighter kept maps in the template
  seeds tab (about 4 MB a map, up to 1 GB at 200: `ZonePicture` keeps the whole `GameState`, the generator's side); one
  `TemplateChanged` a drag (it would risk the one undo step a drag rule for 2.6 ms).
- **Checked**: `BackgroundJobTests` (7, among them a map made on a task, two at once, with the digest of the map made in place);
  the generator pins, the work counts and digests unchanged; smoke `game-random-map-wait` and `editor-generate-wait` added, eight
  generating scenarios waiting for their map, all 61 editor scenarios and seven game ones passing; erase 100×100 386 to 121–137 ms,
  2,000 id lookups 509–714 ms to 0.3 ms.

### ADR-550: Fairness rules in the template: each measure enforced, advisory or off; Eight kingdoms' treasure advisory (owner, MAP-39, ADR-071, ADR-117, ADR-537, 2026-12-12)
**Status**: implemented (2026-12-12). Answers MAP-39 (first part). Template format **v12**.

- **Why**: the generator threw an attempt away for any fairness gap (mine distance, treasure within reach, the guard way), the last
  stage, so the whole attempt was paid for; over the plan's 190 runs almost every thrown attempt failed on fairness alone. The owner:
  "make some fairness rules configurable in templates, so they could be forced or skipped according to configuration and not by game
  type; but some of the shipped templates may have those settings enabled/disabled depending on the target game type".
- **Decision**: a template has `fairness` with `mines`, `treasure` and `guardWay`, each `Enforced` (a gap is a problem and fails the
  attempt, after ADR-551's repairs), `Advisory` (measured, compared and reported as a note with the map, never a reason to try again)
  or `Off` (not measured: its number is 0 and nothing is compared). A template that says nothing, and every older file, enforces all
  three (today's behaviour). Connectivity stays always enforced; a tournament's separation stays as ADR-366 has it. `TemplateFairness`,
  `FairnessRule`; the existing `FairnessMeasure` (mine distance, treasure value, guard power) names the measures. `MapFairness.Check`
  returns its gaps (`FairnessGap`: team, slots, value, average, allowed, advisory) and `Advisories`; `GeneratedMap.Advisories`,
  `GenerationResult.Advisories`. A rule the format does not define (a number in the file) is refused as a broken file. The sentence players read
  ("Fairness: treasure advisory.") is built from whole lines of the text tables (`fairness.loose`, `fairness.<measure>.advisory|off`;
  `generate.advisory` for the new-game screen's notes, ADR-496).
- **No per-template tolerance**: the ±15 % and the slacks are the map analysis's "alike" numbers (`MapAnalysis.AlikePercent`), which the
  editor's Fairness panel and the template validator use too; a template's own tolerance would call one map fair in one place and unfair
  in another, and Advisory already covers "looser".
- **Where it shows**: the template inspector (nothing selected) has a row per measure (Enforced (retry the map), Advisory (keep, report),
  Off (not measured)), undoable through `TemplateEditorSession.UpdateTemplate`. The new-game screen adds the template's measures that are
  not enforced after its description ("Fairness: treasure advisory."), lists a map's advisory notes beside its problems when every try
  left problems, and starts a map with notes only at once. The editor's Generate tab and the template preview add "Advisory, kept by the
  template's fairness rules: …"; the Seeds tab's card says "ok, N advisory" in the warning colour (notes and repairs in its tooltip),
  shows "off" for a measure turned off, and its summary counts the maps repaired and with notes and names the loose rules.
- **Shipped templates** (all at format v12, each with an explicit `fairness` block): every one enforces all three measures except
  **Eight kingdoms**, whose treasure is advisory. Measured (`sim fairness`, 30 seeds each at 256 and 144): treasure was the measure that
  failed most on it (12 of 19 gap lines at 256, 11 of 19 at 144), and it matters least there: the quarter turn gives every start the same
  zones, so the gap comes only from how the shared middle's items split between the starts by 1 / distance², which a repair may not
  change on a mirrored map (ADR-551). The duels, Mirror duel, Frostheart and the Twin Vales tournaments are two-player games where
  fairness is the point; Two against two is a team game; Three Crowns and Six Banners are unmirrored, so ADR-551's repairs take most of
  their gaps; Free for all (its failures were the guard way, 8 lines in 2 of 20 attempts at 128, 1.10 attempts a seed) and Deep Roots
  (mixed: treasure 5, mines 4, guard way 3 over 20 seeds at 160) fail rarely enough to keep everything.
- **Checked**: `FairnessRulesTests` (a template that says nothing enforces all; each rule reads from the file for each measure; an
  unknown rule refused, as a word or a number; an enforced gap a problem, an advisory one a note and no problem, a map kept with only notes; an off measure
  neither measured nor reported); `TemplateFormatTests` (the v12 sample with treasure advisory and guard way off, the v11 sample
  enforcing all, its upgraded form pinned).

### ADR-551: Small fairness gaps are repaired before an attempt is thrown away (owner, MAP-39, ADR-117, ADR-537, ADR-550, 2026-12-12)
**Status**: implemented (2026-12-12). Answers MAP-39 (second part). `MapGenerator.Version` **27**.

- **Why**: the owner: "may generator try to fix some small/easy fairness problems instead of throwing away entire attempt". Measured
  first (`sim fairness --verbose`, the plan's eight templates and sizes): most gaps lay within a few percent of the band (Six Banners'
  treasure gaps a median 2.5 % of the average beyond it, mines 4.5 %; the duel's treasure 5.6–9.6 %).
- **Decision** (`FairnessRepairs`): an attempt whose only problems are enforced gaps, each at most `SmallGapPercent` = **8 %** of its
  group's average beyond the allowed band (about half the tolerance), and no stage problem of its own, is repaired and checked again, at
  most `Rounds` = 2 times; what is still wrong fails the attempt as before. A repair changes no tile (connectivity, roads, paths, the
  relief and the obstacle fill stay as they were) and draws no random number (ties by object id), so a seed still gives one map. It runs
  after the relief (which reads the objects), and not once an earlier attempt of `GenerateBest` has passed.
  - **Treasure** (templates without symmetry): the unguarded resource piles and chests of a short team's start zones are made worth more,
    a rich team's less, each by at most `TreasureChangePercent` = 50 % of its worth, nearest the team's starts (largest 1 / d² share)
    first (an item is changed only when its rounded amount differs from what it holds and moves the team the right way), until the team
    is `MarginPercent` = 25 % of the band inside it (a team alone off its group moves by n / (n − 1) more, as the
    average moves with it). Amounts stay whole resources, chests whole hundreds of gold; the pile's value follows.
  - **Mines** (any template): two working mines of one zone (no abandoned mine, which is treasure), both or neither on the roads' list,
    of one footprint trade places with their guards, the swap that most narrows the groups' total excess first, `MineSwaps` = 2 at
    most. Each zone keeps its mines and their places, so a mirrored template's zones still hold the same on every side; their objects were
    already alike, not exact images (the obstacle fill's rule, ADR-117), and a swap makes one zone's mines stand in another order than
    its images'. This is the one repair on a mirrored template; the owner may rule it out (then a mirrored map's mine gaps fail the
    attempt as before: `Mendable` would accept no gap on a mirrored template).
  - **Guard way** (templates without symmetry): the monster guards on the team's least-guarded way (`Walk.LeastGuard` now traces the
    way) grow (a way too weak) or shrink (too strong) by at most `GuardChangePercent` = 25 % of their count, within their tier's counts;
    a guard changed once a round is not changed again.
  - A mirrored template's treasure and guard gaps are not repaired: its zones and connections share their rolls (ADR-117), and a
    per-side change would break "the same on every side".
  What was changed is listed in `GeneratedMap.Repairs` (`GenerationResult.Repairs`), shown in the Seeds tab's tooltip and counted in the
  preview's status line and in `sim fairness`.
- **Not taken**: moving a mine or a pile to another tile or placing a new one (the map is full of scenery by then; a move would need
  room, a spur to the paths and a new seal, and would change the relief); repairs on mirrored templates' treasure (a swap of two
  unguarded pickups inside a shared zone keeps the content and could narrow such gaps; left open).
- **Measured**: see the handoff's measurements (attempts a seed over the plan's runs, before and after, and the repairs' count).
- **Checked**: `FairnessRulesTests` (a start a little short of treasure repaired by what its piles hold, nothing placed, moved or
  removed, the piles' values following, every recorded worth what its object holds and every repaired object changed; a large gap and a mirrored template's treasure gap not repaired, a mirrored template's mine
  gap repairable; a mine swap that keeps every zone's mines and gives the same map from the same seed; the least-guarded way's guards adding up to its
  power; a guard-way repair within a quarter a round and its tier's counts, the same from the same seed); `GeneratorHotPathTests` moved to
  the duel at 96 (at 72 no seed of 1–30 now needs a second attempt); `GeneratorPinTests` and the two work-count pins redone.

### ADR-555: Like grows by like in the obstacle fill; landmark kinds a few a fill; generator version 28 (owner, ADR-157, ADR-416, ADR-425, ADR-554, 2026-12-13)
**Status**: implemented (2026-12-13). Generator version 27 → 28: the same template, size and seed give another map.

- **Owner**: "explore options how to improve visual fidelity and realism of output of map generator - better combining of various
  environment object like trees, stones and smaller doodads together".
- **Options weighed**: (1) a kind drawn more beside its own kind and group (taken); (2) a stand's species (taken in the look, ADR-554: it
  needs no rule change); (3) accents at a wood's edge and a tree's foot (taken in the look); (4) a "biome" pass painting clusters before
  the fill (not taken: the fill's shares and the fairness measures, ADR-550, would need redoing); (5) a noise field deciding kinds (not
  taken: less control than the weights, and the neighbourhood already groups like with like).
- **Like by like** (`SceneryNeighbourhood`): a kind's weight is times 4 when a piece of the same kind lies within 2 tiles, times 2 when
  one of its group does (woods, stone, the dead, the wet, the desert; `SceneryPlacer.GroupOf`). In the zone fill, the cover of a mirrored
  image's left cells and the editor's scatter alike. Only the choice of kind changes; the shares filled do not.
- **New kinds' weights** (`SceneryPlacer.Weight`): outcrops 6 on broken ground, 3 elsewhere; cacti 9 on sand and wasteland; marsh 9 in
  swamps; thickets 6 on forest floor; deadwood 3 on blighted ground; relics 1; skeletons 2 on sand, beach, wasteland and cursed lands, 1
  elsewhere; the hamlet 1 (each 3 where it is not its ground's).
- **Landmarks** (`SceneryPlacer.MostOf`): a fill lays at most one giant skeleton and three hamlet buildings. The fill takes a kind's
  largest fitting piece, so without a cap the whale filled wastelands (an all-wasteland duel at 96: 384 cells of skeletons, 54 with it).
- **Mirrored zones**: an image's share of scenery stays within 5 points of its first zone's. The test held 2 for its two seeds; over
  seeds 2–9 of both templates the gap was up to 3.8 before this change and 4.0 after (a start zone's image has its town's terrain and so
  its own share). `ObstacleFillerTests.MirroredZones_AreFilledAlike` holds 5, a point over the worst seen.
- **Pinned**: `GeneratorPinTests` and the two work counts redone (other maps: the duel at 72, seed 1 plays 403 commands and 10 battles,
  was 379 and 8; ffa-4 at 96 359 and 3, was 374 and 10).
- **Tests**: `SceneryNeighbourhoodTests` (the affinities, the caps, a wasteland's skeletons), `SceneryTests` and `ScatterEditorTests` with
  the new kinds.
- **Docs**: [random-maps.md](../../docs/design/random-maps.md) (obstacle fill).

### ADR-557: Resource piles at a mine's entrance; template format v13; generator version 29 (owner, RMG-23, ADR-034, ADR-117, ADR-418, ADR-550, ADR-551, 2026-12-13)
**Status**: implemented (2026-12-13). Answers RMG-23. Template format 12 → **13**, `MapGenerator.Version` 28 → **29**: the same template,
size and seed give another map.

- **Owner**: the note "generator can place 0-2 resource piles near mine entrance - similar to homm3/4"; the answer to the question: "a
  seeded roll a mine: none, one or two, one most often - no piles-20%, 1 pile-40%, 2 piles-30%, 3 piles-10%; use proposals for the rest".
- **Decision** (`SettlementPlacer`, stage 4, after a zone's mines and before its extra piles):
  - **How many**: each mine of the zone's minimums rolls 0, 1, 2 or 3 piles at 20 / 40 / 30 / 10 % (`MinePileChances`,
    `MinePileCount`). The counts are rolled first, one a mine in the mines' order, from a stream of their own (`mine-piles` by the zone
    whose rolls a zone uses), so mirrored zones get the same counts (ADR-117); the places draw from another (`mine-pile-places`). Nothing
    else's draws move: with the switch off a map's mines and towns stand where they did.
  - **What**: piles of the mine's own resource, each a day of its output (`MinePileAmount`: gold 1000, lumber and ore 2, a rare resource
    1; placeholders to tune), fixed by the generator.
  - **Where** (`MinePileTiles`): free open tiles of the mine's zone within 2 of its entrance, nearest first (for the mines' 3×2 footprint
    the two tiles beside the doorstep, then the mine's flanks and the corners below them), drawn among the nearest left; never the
    doorstep (the tile in front of the entrance) nor the three in front of it, never behind the mine, never in front of another object's
    entrance, and only where the mine's entrance and each of its piles keep a way out over free ground (`WayOut`: by a wall the tiles beside
    the doorstep can be its only way in, which the first build shut in a sparse duel). A mine without room gets fewer, with no problem.
  - **Guard**: "inside its guard's reach, so they are taken with the mine" cannot hold as proposed: a mine's guard is its own stack, fought
    at its entrance (ADR-034), with no reach over the tiles around it. The piles stand right by the entrance, unguarded, so the hero who
    takes the mine finds them there; guarding them would need a monster on the map beside every guarded mine (not taken: it changes the
    guard power on the ways and the density's guard count).
  - **Treasure**: each pile is treasure of its worth (`GeneratedMap.RecordTreasure`), so it counts in its zone's treasure and in the
    fairness check's treasure value (1 / d² between the starts); it is no pile of a band (`GeneratedMap.Piles`): the bands' counts and
    densities leave it out. `GeneratedMap.MinePiles` names each pile's mine.
  - **Repairs** (ADR-551): the treasure repair leaves the piles by mines at their day of output (it changes the other unguarded piles and
    chests); a mine swap gives the piles beside each place to the mine that took it (its resource, a day of its output, the treasure worth
    following), so a pile is always the resource of the mine it stands by.
  - **Switch**: the template's `minePiles` (format v13), on by default, so every older file and the shipped templates have them; the
    template inspector's tick "Piles by mines" (text table `template.mine-piles`). Older files load unchanged (the default fills the
    missing field); the v12 sample's upgraded form is pinned.
- **Measured**: `sim fairness --seeds 8` over every shipped template and size (240 seeds), with the piles and with a copy of each template
  that turns them off: first attempts clean 169 / 240 against 167, every seed clean after retries in both, 1.37 attempts a seed against
  1.39, repairs on 63 attempts (38 mended) against 69 (35). A duel at 72–96 gets 18–20 piles by mines, ffa-4 at 96 27, Six Banners at 128
  40–47. `sim density all` (20 maps a template) keeps every shipped template's zones on the density target (ADR-422) with the piles
  counted as objects. Work counts (other maps): the duel at 72, seed 1, 28 days, plays 384 commands and 9 battles
  (was 403 and 10); ffa-4 at 96, seed 1, 14 days, 356 commands and 11 battles (was 359 and 3).
- **Tests**: `MinePileTests` (the roll's shares over 20,000 rolls; the places beside the entrance, nearest first, the way in kept; on the
  duel, ffa-4 and Three Crowns every mine's piles of its resource, a day of its output, among its places, in its zone, recorded as
  treasure, nothing in front of an entrance; none, one, two and three about as often as rolled over six ffa-4 maps; the switch leaving
  them out and every mine and town where it was; mirrored zones of Mirror duel and Eight kingdoms rolling the same counts; on a finished
  map every pile standing, of its mine's resource, treasure of no band, reached; a mine swap of the duel at 72, seed 7 giving the piles
  beside both places to the mines that took them); `TemplateFormatTests` (the v13 sample keeps `minePiles: false`, a v12 file gets them,
  the v10–v12 samples' upgraded forms); `SettlementPlacerTests` (the extra piles counted without the mines' own); `GeneratorPinTests` and
  the two work counts redone.
- **Docs**: [random-maps.md](../../docs/design/random-maps.md) (the template's switch, stage 4, piles by mines, the repairs, the
  template inspector).

### ADR-560: The village models: Medieval Hamlet II–IV and Rural Equipment I–II, the farmyard kind, the village group; landmarks capped across a mirrored zone and a zone's seals; generator version 30 (owner, ADR-117, ADR-425, ADR-427, ADR-554, ADR-555, 2026-12-13)
**Status**: implemented (2026-12-13). Generator version 29 → **30**: the same template, size and seed give another map.

- **Owner**: "this folder has more model packs - add them" (five more ChatGPT-made Godot packs beside the earlier ones, ADR-554).
- **Intake** (`tools/nature-models.py`, ADR-554's way): Medieval Hamlet II, III and IV (18 buildings, `building_*`) and Rural Equipment I
  and II (12 farmyard props, `rural_*`) under `models/nature/`, their pictures in `textures/` and the light set in `256/`
  (`tools/model-textures.py`); the catalog 286 → 316 models. Each has a row of its own in `scenery.csv`, a full rectangle of cells over
  the outline the pack gives (Hamlet II a collision outline; III, IV and the props a bounding rectangle that takes in their loose items:
  a cart's sacks, a well's bucket), on two grounds or more; 20 of them made to be seen from the front (ADR-554: turned at most 45°).
- **Kinds**: the buildings join the hamlet (24 buildings, 4 to 12 cells); the props are a new kind, the **farmyard** (1 to 4 cells), weight
  1, at most 3 a fill like the hamlet (`SceneryPlacer.MostOf`), and both are the **village** group (`GroupOf`), so a cart or a rick is
  drawn twice as often by a building.
- **Landmarks across a zone**: a mirrored image on other ground than its first zone swapped a piece that does not suit it for the first
  piece of its shape made for that ground (ADR-427, whose stand-in rule this replaces). With the new shapes those were often buildings:
  a swamp start of Deep Roots at 128, seed 1 had 26 buildings and 16 props where its first zone had 3 and 2, and 261 pieces against 169. Now a piece gives way to one of its own kind
  first, then to a kind the image may still lay with room kept for the first zone's pieces of that kind still to be copied
  (`ObstacleFiller.Substitutes`, `SceneryNeighbourhood.Allows(kind, reserved)`), and the copy, its cover and the image's own fill share
  one `SceneryNeighbourhood`, so they count toward one cap; a zone's treasure seals share another (`TreasurePlacer.ZoneContext.Seals`),
  where each seal laid its own giant skeleton before (5 in one zone of the same map). A zone so lays each landmark kind at most its cap
  in its fill and as often again in its seals. `TreasurePlacer.cs` grows by three lines within its size cap (850): the seals'
  neighbourhood belongs with the zone's other treasure state, and nothing in it splits off on its own.
- **Pinned**: `GeneratorPinTests` and the two work counts redone (the duel at 72, seed 1 plays 334 commands and 6 battles, was 384 and 9;
  ffa-4 at 96 398 and 12, was 356 and 11). The AI's other counts move with the maps, not from any change to it (ffa-4's battle estimates
  540 to 801 and tiles expanded 119,257 to 137,481; the duel's estimates 678 to 844).
- **Tests**: `SceneryNeighbourhoodTests` (a farmyard by a hamlet and capped; each landmark kind within its cap in a zone's fill and
  in its seals, over Deep Roots, Eight kingdoms and the duel at several sizes and seeds), `ObstacleFillerTests`
  (a mirrored zone's large pieces compared only where its ground has a large kind a fill lays freely), `SceneryTests` and
  `ScatterEditorTests` with the new kind. Smoke: `editor-village`, `game-village` (`tools/smoke/village.ewmap.json`).
- **Docs**: [random-maps.md](../../docs/design/random-maps.md) (obstacle fill, mirrored zones),
  [adventure-map.md](../../docs/design/adventure-map.md) (nature models), [development.md](../../docs/technical/development.md) (the
  intake's prefixes).

### ADR-561: The fells and backwater models: Drowned Reaches, Shallow Backwater I–II and the five tundra packs; the backwater, tor and treeline kinds, a waterline seat, stony clutter from the catalog; generator version 31 (owner, ADR-554, ADR-555, ADR-560, 2026-12-13)
**Status**: implemented (2026-12-13). Generator version 30 → **31**: the same template, size and seed give another map. Partly
supersedes ADR-554 (its stony clutter: pebbles kept the low-poly pieces alone).

- **Owner**: "this folder has more model packs - add them" (eight more ChatGPT-made Godot packs, ADR-554), and "update environment gaps
  doc after completion".
- **Intake** (`tools/nature-models.py`, ADR-554's way): Drowned Reaches, Shallow Backwater I and II, Tundra Fells, Tundra Outcrops and
  Tundra Treeline (56 obstacles, `obstacle_*`, in `models/nature/`), Tundra Heath and Tundra Stones (16 clutter pieces, `clutter_*`, in
  `models/clutter/`); the catalog 316 → 388 models. A pack's ground in a name (`shallow_water_`, `tundra_`) is dropped, since the catalog
  lists the grounds and a `clutter_<terrain>_` file is that ground's earlier stony piece; Tundra Outcrops' basalt pipes became
  `obstacle_basalt_stack` beside the Stone Obstacles' `obstacle_basalt_pipes`. Each obstacle has a row of its own in `scenery.csv`, its
  footprint the pack's outline (1 to 4 cells), on two grounds or more; four made to be seen from the front.
- **Kinds** (`SceneryPlacer.Weight`, `GroupOf`): the **backwater** (28: mangroves, cypresses, willows, snags, reed and lotus beds, a weir,
  ruins) on shallow water and swamp, weight 9 on shallow water and 3 elsewhere, in the wet group; the **tor** (13 rocks) and the
  **treeline** (13 wooded rock stands) weight 8 on tundra, 4 on snow and highlands (tors also rocky ground, stone circles and ice) and 2
  elsewhere, in the stone and woods groups. Two pieces of dead wood (an uprooted giant, silver snags) join the deadwood kind. No caps:
  none is a landmark.
- **Waterline seat**: the backwater models have their origin at the water's line, so the catalog's new `seat` column says `waterline`
  (`ScenerySeat`): the view sets such a model at the water's surface over water and on the ground elsewhere
  (`SceneryModels.Dress`, `MapSpace.WaterY`); a ground model still stands on its lowest point. Clutter stands on the ground: the catalog
  refuses a clutter model's waterline.
- **Stony clutter from the catalog**: a clutter model may dress `pebbles` (it does not sway); a ground's stony pieces are its earlier
  `clutter_<terrain>_` models (a file the catalog lists is not one of them, whatever its name), the catalog's pebbles for that ground and
  the generic one, a square drawing at most three of them (`ClutterModels.PebblesPerSquare`, like the plants, ADR-554), so a ground with
  eleven costs a square three batches; tundra, highlands, rough, rocky ground, snow, stone circles and forest floor draw the Tundra
  Stones. The six heath plants dress tuft, flower or litter like the earlier plants.
- **Pinned**: `GeneratorPinTests` and the two work counts redone (the duel at 72, seed 1 plays 343 commands and 5 battles, was 334 and 6;
  ffa-4 at 96 371 and 10, was 398 and 12). The AI's other counts move with the maps (the duel's battle estimates 844 to 926, ffa-4's
  801 to 802 and tiles expanded 137,481 to 126,405).
- **Tests**: `SceneryArtTests` (a seat read and refused, a clutter model's waterline refused, pebbles still, every backwater model at its waterline and suiting shallow
  water, tundra's stones), `SceneryTests` and `ScatterEditorTests` with the new kinds; `ObjectToolOptionsTests` says the grass its blank
  map is made of, since the backwater now sorts first. Smoke: `editor-fells`, `game-fells` (`tools/smoke/fells.ewmap.json`).
- **Budgets** (unchanged): on the map generator 31 makes (Eight kingdoms at 256, seed 1) the game draws 549 calls idle and 556 at the
  pan's peak (573), 1.17 to 1.26 M primitives (1.348 M) and 766 MB of video memory (800). The editor holds its budgets on generator
  28's benchmark map (3,198 draw calls, 6.43 M primitives, 883–887 MB); on generator 31's it draws 3,236 calls and 7.05 M primitives
  (3,550 and 7.1 M) but holds 1,051 MB, 6 MB over its 1,045: the tors', treeline's and backwater's own textures where the map lays
  them. Left open for the owner (roadmap): a budget a tenth over the new map, or the editor's light texture set by default.
- **Docs**: [environment-gaps.md](../../docs/content/environment-gaps.md) (shallow water and tundra filled, the stony clutter),
  [random-maps.md](../../docs/design/random-maps.md) (the groups), [adventure-map.md](../../docs/design/adventure-map.md) (nature
  models), [development.md](../../docs/technical/development.md) (the seat, pebbles, the dropped prefixes), the two `CREDITS.md`.

### ADR-562: The thin grounds' models: twelve packs for sand, beach, wasteland and the cursed lands; the scrub, shore, blight and graveyard kinds, flowers on more grounds, the clutter on the light texture set; generator version 32 (owner, ADR-552, ADR-554, ADR-555, ADR-561, 2026-12-13)
**Status**: implemented (2026-12-13); the budgets it missed settled by ADR-563 (the owner's budgets, the models simplified). Generator version 31 → **32**: the same
template, size and seed give another map. Partly supersedes ADR-552 (the ground clutter followed the graphics level's texture set).

- **Owner**: "this folder has more model packs - add them" (twelve more ChatGPT-made Godot packs, ADR-554), the environment gaps doc
  updated after as for the sets before.
- **Intake** (`tools/nature-models.py`, ADR-554's way): Amber Wadi, Blackbriar Vale, Brine Cove, Knell Fen, Pall Wood, Salt Reach,
  Thornfall and Vesper Moor (74 obstacles, `obstacle_*`, in `models/nature/`), Ashen Hollow, Riffle and Fen, Sirocco and Tide Line (48
  clutter pieces, `clutter_*`, in `models/clutter/`); the catalog 388 → 510 models. More of a pack's ground dropped from its names
  (`cursed-lands_`, `sand_`, `beach_`, and for clutter `swamp_`, `shallow-water_`, `shallows_`). Three names would have written over
  earlier models (Blackbriar's dry well and hollow elder, Brine Cove's willow creels): they became `obstacle_bramble_well`,
  `obstacle_blighted_elder` and `obstacle_lobster_creels`, and the tool now refuses a file that exists with other bytes unless run with
  `--replace`. Each obstacle has a row of its own in `scenery.csv` on two grounds or more, its footprint the pack's blocked outline (1 to 4
  cells; a piece whose outline covers under 40 % of every cell blocks its whole rectangle), sized by its pack (0.32 for Amber Wadi, Brine
  Cove, Salt Reach and Blackbriar Vale, 0.2 for Knell Fen, Thornfall and Vesper Moor, 0.14 for Pall Wood); eight made to be seen from
  the front. Blackbriar's spore bank is the "Spore mound", since the editor's search for banks found it.
- **Kinds** (`SceneryPlacer.Weight`, `GroupOf`): the **scrub** (15 desert and dune shrubs, weight 2 on sand, beach and wasteland, 1
  elsewhere, the desert group), the **shore** (7 wrecks, driftwood and creels, 2 on the beach, the wet group), the **blight** (21 thorns,
  blighted trees and spore mounds, 4 on the cursed lands) and the **graveyard** (22 graves, gates, vaults and ruins, 3 on the cursed
  lands), both in the dead group; eight outcrops join the rocks and a fallen wyrm the skeletons. Accents, not the grounds' bulk: their
  models average 14–19 k triangles (scrub 19.3 k, blight 16.6 k, graveyard 13.8 k) against about 5 k for the rocks and thickets, and
  the first weights (6 to 8) had the game draw 1.53 M primitives. Among the light weights tried, 3 on the scrub and shore, or the
  graveyard at 2, left ffa-4's start-4 with 11 large pieces against its first zone's 15, under `ObstacleFillerTests`' three quarters (the
  random streams move with any weight); the test is unchanged and the weights are ones it passes at.
- **Clutter on each ground it lists** (`GroundClutter.Look`): a ground draws every kind the catalog has pieces of for it, so flowers
  take 5–10 % on swamp, dirt, rough, wasteland, the cursed lands, sand, beach, subterranean, rocky ground, shallow water, tundra and
  stone circles; horsetails also dress tufts, the soft rush left grass and the bog arum the forest floor. The packs' bones, wood and
  shells dress `pebbles` (ADR-561), their fungi flowers and litter. A test checks each catalog clutter piece against its grounds' kinds.
- **The clutter on the light set**: every catalog clutter piece is loaded whether a map uses it or not, and drawn about half a tile
  wide, so `GroundClutterView` reads one `ClutterModels` for every level from the light texture set, whatever the graphics level or the
  editor's preference; and `ClutterModels` asks for the one file a model is drawn from (it read a light copy's full file too). On
  generator 31's map the game held 830 MB with the new pieces and 767 MB after (766 before these packs).
- **Pinned**: `GeneratorPinTests` and the two work counts redone (the duel at 72, seed 1 plays 370 commands and 6 battles, was 343 and
  5; ffa-4 at 96 404 and 9, was 371 and 10).
- **Tests**: `SceneryArtTests` (`EveryCatalogClutterPiece_IsDrawnOnEachGroundItLists`), `SceneryTests` and `ScatterEditorTests` (37
  kinds) with the new kinds. Smoke: `editor-shores`, `game-shores` (`tools/smoke/shores.ewmap.json`, all 74 pieces on cursed lands, sand,
  beach and shallow water).
- **Budgets** (settled by ADR-563): before the models were simplified and with the graveyard at 2, on the map generator 32 makes (Eight kingdoms at 256, seed 1) the game draws 561 calls idle
  and 574 at the pan's peak (573), 1.42 M primitives idle and 1.54 M at the peak (1.348 M), and holds 770 MB (800); the editor draws
  3,346 calls (3,550) and 8.68 M primitives (7.1 M) and holds 1,288 MB (1,045). On generator 28's benchmark map the editor holds its
  budgets (about 3,205 calls, 6.44 M primitives, 922 MB). The owner chose both higher budgets and simplified meshes (ADR-563).
- **Docs**: [environment-gaps.md](../../docs/content/environment-gaps.md) (the cursed lands, beach, sand and wasteland no longer thin;
  lava, subterranean, stone circles and rocky ground with their new pieces; the stony clutter),
  [random-maps.md](../../docs/design/random-maps.md) (the groups), [adventure-map.md](../../docs/design/adventure-map.md) (nature
  models), [presentation.md](../../docs/design/presentation.md) (the clutter), [development.md](../../docs/technical/development.md)
  (scales, prefixes, renames, `--replace`, the clutter's set), the two `CREDITS.md`.

### ADR-564: The ridges and red-rock models: ten packs for the wasteland, rocky ground, sand and the cursed lands; the butte kind; generator version 33 (owner, ADR-554, ADR-561, ADR-562, ADR-563, 2026-12-14)
**Status**: implemented (2026-12-14). Generator version 32 → **33**: the same template, size and seed give another map.

- **Owner**: "another set of 3d models - use them" (ten more ChatGPT-made Godot packs, ADR-554).
- **Intake** (`tools/nature-models.py`, ADR-554's way): Ash Divide, Red Scarp and Dry Arroyo (the wasteland), Frost Cirque and Grey Arete
  (rocky ground), Sunstone (sand), Silk Hollow and Widow Vale (the cursed lands): 72 obstacles in `models/nature/`; High Tarn (rocky
  ground) and Red Gully (the wasteland): 24 clutter pieces in `models/clutter/`; the catalog 510 → 606 models. The packs' `wasteland_`,
  `rocky-ground_` and an obstacle's `blight_` are dropped from the names like the grounds before them. Four names would have written over
  earlier models: Red Scarp's hookthorn became `obstacle_hookthorn_brake`, High Tarn's blue fescue, creeping juniper and stonecrop
  `clutter_alpine_fescue`, `clutter_juniper_mat` and `clutter_goldmoss`. Each obstacle has a row of its own in `scenery.csv` on two
  grounds or more, its footprint the pack's blocked outline (1 to 6 cells), sized by its pack: 0.2 for the four packs of 8 to 14 m
  pieces (like Vesper Moor), 0.32 for the four of 2 to 5 m (like Amber Wadi); three made to be seen from the front. Red Scarp's
  plumegrass bank is the "Plumegrass drift", since the editor's search for banks found it (as ADR-562's spore bank).
- **Kinds**: 22 scrub (thornbushes, sage, tumbleweed dams, tussocks, a flat-top acacia, a fan palm, chuparosa), 9 graveyard pieces and 8
  blight (webbed trees, nests and dens, an ossuary wall, an urn, a cage, a fallen chapel roof), 7 treeline stands (junipers, mountain
  pines, a birch, a larch and a rowan growing from rock), 11 outcrops (granite, schist, limestone, gneiss and basalt set pieces of rocky
  ground; a salt ridge and an ammonite scree), 3 deadwood (petrified timber, a lightning snag, an avalanche tangle), 2 cacti (a Joshua
  tree, a foxtail agave), 2 skeletons (a ribbed wash, a shed carapace). No weight changes for them.
- **The butte** (`SceneryPlacer.Weight`, `GroupOf`): a new kind for the desert's red-rock formations of 2 to 6 cells (a rust arch, a
  fortress mesa, caprock twins, ironstone fins, a split monolith, banded clay spires, honeycomb sandstone, gypsum rosettes), weight 1
  everywhere, in the stone group. As outcrops they were the kind's largest pieces, which the placer takes first: a wasteland zone's
  outcrop cells went 75 → 339, over its dead trees (298) and craters (290), and sand's 88 → 241, against ADR-416's rule that a zone is
  mostly its ground's own small or large kind (`SceneryTests`' wasteland case failed). As buttes the wasteland zone holds craters 371,
  dead trees 281, buttes 126, outcrops 58; sand dunes 332, buttes 83, outcrops 78. Drawing the large packs at 0.17 instead still left
  fortress mesa at 6 cells and outcrops on top. Rocky ground keeps its six-cell outcrops (rocks 786 cells, outcrops 338, mountains 205).
- **Clutter**: High Tarn's cushion plants, saxifrage, stonecrop, gentian, fescue, ferns, dwarf willow and juniper mats dress rocky
  ground, highlands and tundra (flowers and tufts), its granite pebbles, scree, shield lichen and quartz slabs `pebbles`; Red Gully's
  stubble, tussocks, thistles, thorns, bark and rosettes dress the wasteland (tufts, litter), its gravel, shale, ironstone, salt crust
  and fossil bed `pebbles`. Saxifrage left snow and burnt stubble lava, which draw no flowers or tufts (`SceneryArtTests`).
- **Simplified** (`tools/simplify-models.py`, ADR-563): 31 models, 333,579 → 266,689 triangles, each checked rendered beside its
  original (no visible change); left as made: 24 with cut-out materials (the webs, leaf cards and plumes), 6 thorny or tangled
  obstacles (11–15 k triangles) and 15 clutter pieces the half percent error allows no tenth off (3.4–9.6 k triangles: gravel, salt
  crust and ironstone nodules the heaviest), and 20 already within their goals.
- **Measured** on generator 33's map (Eight kingdoms at 256, seed 1): the game 574 draw calls idle and 584 at the pan's peak (1,000),
  1.36 M primitives idle and 1.46 M at the peak (2 M), 753 MB (800); the editor 3,343 calls (3,550), 8.18 M primitives (11 M), 1,345 MB
  (1,900; 1,264 on generator 32's map). The start, the pan, the editor's opening, painting and validation miss their times on this
  laptop as before.
- **Pinned**: `GeneratorPinTests` and the two work counts redone (the duel at 72, seed 1 plays 339 commands and 5 battles, was 370 and
  6; ffa-4 at 96 397 and 13, was 404 and 9).
- **Tests**: `SceneryTests` (the butte among the kinds), `ScatterEditorTests` (38 kinds). Smoke: `editor-ridges`, `game-ridges`
  (`tools/smoke/ridges.ewmap.json`, all 72 pieces on the wasteland, rocky ground, sand and cursed lands).
- **Docs**: [environment-gaps.md](../../docs/content/environment-gaps.md) (rocky ground no longer thin; lava, subterranean and stone
  circles with their new pieces; the stony clutter), [adventure-map.md](../../docs/design/adventure-map.md) (the kinds' counts, the
  butte), [random-maps.md](../../docs/design/random-maps.md) (the stone group), [development.md](../../docs/technical/development.md)
  (the prefixes), the two `CREDITS.md`.

### ADR-597: Curved zone borders (2026-12-17)

The owner wants more varied shapes than straight zone boundaries. Generator v36 keeps the
coarse graph search and bends the full-size sampling plane with two scales of smooth noise.
Both neighbours use the same coordinates, so a bay on one side fits the other side. The
`contours` stream is separate for each level. Reflect or rotate displacement vectors with
the template, then rebalance the areas on that plane before cutting passages.

Try tied coarse solutions when full-size borders lack room for a crossing. At a three-zone
junction, widening a pass into a neighbouring wall could leave a route around its guard.
Keep that extra width within the two connected zones. Explicit rectangular layouts keep
their straight cuts. Existing map files need no conversion.

### ADR-631: Built-in landscape stamps (2026-12-18)

The owner wants settlements and landmarks that map authors can reuse. Ship twelve compositions as ordinary
stamp documents (ADR-250) with game-camera previews. Resolve each document against the open scenario when
chosen. The existing Paste tool checks placement, assigns fresh object ids, respects the layer choices and
groups each click into one history step. The resulting map needs only its ordinary tiles and objects.

Keep the embedded collection separate from personal files so a saved variation can share a name with its
original. Routes reach the edges and leave an approach to each site. A map author chooses where to connect
them, preserving the generator's route, reward and guard budgets.

### ADR-637: Geography-aware generation (2026-12-18)

The owner wants the ground, routes and objects in a random map to tell a consistent story. Share a seeded
estimate of elevation, moisture and channels across the [generation stages](../../docs/design/random-maps.md#pipeline).
Average the values across each template symmetry before scoring sites. Use independent streams per level
so adding a hill consumes no rolls for treasure or guards. Keep local influences in the generation attempt.
The map file still contains ordinary terrain, heights, objects, roads and rivers.

Choose among legal placements and keep the original search as a fallback for constrained sites. Use finite
costs for difficult grades and crossings so a necessary route remains possible. Preserve the template's
zone graph, native ground, density and reward budgets, guard checks and final fairness tests.

These choices change seeded layouts. Generator v39 replaces the twelve map digests and both AI work
samples, whose commands and explored tiles depend on those maps. Grade-aware A* visits 7,839 tiles
across the 16 searches in the Duel road fixture. Duel seed 16 and Six Banners seed 49 exercise the mine
and guard repairs respectively on the new layouts.

### ADR-670: Visible-area-first editor opening and resumable level builds (ADR-533, ADR-521, 2026-12-19)
**Status**: implemented; local performance budgets met, representative-hardware follow-up open.
Amends ADR-533's editor startup policy.

- **Why**: the large editor map's hidden-level iterator was drained synchronously when a level was shown or ghosted. Camera movement during opening could also finish all opening work, so a nearby view change waited behind distant chunks and objects.
- **Decision**: For editor maps of at least 16,384 tiles with a bounded camera view, bind and build the shown level's camera area before its first draw. Keep one iterator per level; spend up to two shown-level steps for each background-level step within the existing 6 ms frame budget. Preserve partially built jobs across level switches. A level switch prepares only that view's opening area, while ghosting binds the other level far enough to provide its terrain texture. Camera moves, resizes and level changes prioritize newly visible ground and clutter, and sort nearby objects by camera distance; pending objects are looked up again from the current map state. Defer the unused map-edge apron until a viewer needs it. The game, fogged views and small-map path keep their existing behavior.
- **Not taken**: synchronously draining all distant chunks and objects on a camera or level change; increasing the per-frame budget; changing the mesh or texture preset path.
- **Verification**: Godot 4.8 .NET, Windows, Eight Kingdoms (generator 40, seed 1). Normal 256² and dense 192² runs opened in 1.57/2.50 s, painted at 66.8/64.0 FPS, and built deferred work with 110/103 ms worst steps; level switches averaged 95/75 ms. Immediate-input runs drew the first map frame in 934/795 ms, pan/zoom in 94/89 ms and underground in 221/226 ms. Deferred underground paint, undo, and ground shader texels passed on both maps. The dense capture had 130 visible instances at frame 24 and a stable 1,102 at frames 560/600 with the same camera pose; inspect the saved opening and settled images.
- **Timing limits**: the 6 ms scheduling slice does not bound an indivisible build step; the worst measured steps remain above a frame at 60 FPS. Repeat on representative editor hardware before closing the follow-up.

### ADR-674: Labeled random-map setup and retry without losing settings (2026-12-20)
**Status**: implemented; rendered review open.

Keep player identity and choices in one labeled table, with template generation controls visibly separate from player seats. Put fog, difficulty,
turn timer and the debug-only seed under collapsed **Details** so advanced rules remain available without competing with the map and players.
During a failed or refused roll, preserve the current setup and keep Start available as **Try again**; if a generated map has problems, keep the best
result available as **Start anyway**. Any actual setup edit continues to invalidate that cached result, preventing a stale map from starting.

This changes presentation only: player limits, locked teams, tournament constraints, seed policy, and generation rules remain unchanged. Smoke coverage
checks the generation and player headings at 720p and opens Details; inspect the rendered screen at the normal game size and 720p before closing the review.

### ADR-676: One searchable new-game map browser with cached preview (2026-12-20)
**Status**: implemented; rendered review open.

Present hand-made maps and random-map templates in one searchable list, initially showing every category. Keep category and size filters and the saved
name/size sort. Preserve player choices when sorting leaves the selected map visible; when a filter removes it, select a visible map or clear stale setup
details and disable Start when nothing matches. Keep a launch-provided map as the preferred opening selection.

For hand-made maps, cache a copy of the surface terrain and scenario objectives with the existing preview metadata. Show the thumbnail, player/team
summary and objectives beside each other. Do not generate template maps while browsing; show that they are generated only on Start. If preview loading
fails, clear old map details and prevent starting the invalid selection. This is presentation-only and does not change scenario or generation rules.
Smoke coverage exercises the all-category opening, selected summary and a category filter; inspect the rendered screen before closing the review.

### ADR-693: Smaller editor terrain chunks and dock culling (2026-12-20)
**Status**: implemented, rollout on hold. Amends ADR-533 and extends ADR-682.

Ground and path work dominated editor strokes. Use eight tiles per side for the editor's ground
and path meshes. The smaller rebuild area is worth the extra nodes on the two large maps.
Keep the game, object regions, cover chunks, relief samples and opening schedule unchanged.

The depth mask still paid for hidden vertices. Omit fitted scenery copies entirely outside
the editor view or wholly behind one opaque dock. Use the same inset as the depth mask and
include wind travel. Keep original bounds for mesh selection and stable slots for undo.
Restore the complete set for atmosphere previews and the shared-world export camera.
The [performance review](../../docs/papers/geometry-performance-2026-12-20.md) records
the remaining integrated GPU limit. Keep the existing budgets and pilot scope.

### ADR-795: Local variation in natural scenery and generator version 41 (2026-12-27)

**Status**: implemented. Extends ADR-555, ADR-637 and ADR-792. Amends ADR-793 for generated maps.

Keep the weighted footprint draw stable. More entries in that draw would change the later
layout and make a larger art family more common. Give repeated natural pieces a separate
[local choice](../../docs/design/random-maps.md#free-paths-and-obstacle-fill) compatible with
the whole footprint. This includes regional outcrops on their home ground. Keep the original
piece for mirror fitting and use version 41 because the resulting object definitions are saved.
The [shipped recipes](../../docs/technical/map-composing.md#keeping-a-finished-layout) protect
their explicit scenes. The [comparison](../../docs/papers/scenery-composition/README.md)
checks model combinations, occupied cells, navigation and gameplay separately.

### ADR-796: Natural scenery details on repeated footprints and generator version 42 (2026-12-27)

**Status**: implemented. Extends ADR-795, ADR-793 and ADR-554.

Different pine or mushroom rows can draw the same model. A mirrored zone can also
produce a run of the first rock or shrub that suits its ground. Make a separate
[detail choice](../../docs/design/random-maps.md#free-paths-and-obstacle-fill)
for these repetitions. Keep the family choice for spacing and the original piece
for fitting. Reserve the existing treasure seals and authored scenes. The changed
scenery IDs persist in generated maps, so use generator version 42.

The [review](../../docs/papers/wild-scenery/README.md) compares repeated model
combinations and occupied tiles across both map sources. It also checks the
[two distance switches](../../docs/technical/geometry.md) and the placement of
eight previously unused pieces in shipped scenarios.

### ADR-813: Place working scenery beside its settlement (2026-12-28)

**Status**: implemented

Smaller ovens and stacks fitted isolated gaps and repeated near one another. Generator version
46 ties them to [working yards](../../docs/design/random-maps.md#free-paths-and-obstacle-fill)
using exchanges that preserve occupied cells. The [composer](../../docs/technical/map-composing.md)
groups village and farm scenes along lanes and reserves free named plots before scatter so that
changes to a yard cannot take those plots. Keep exact footprint checks on existing substitutions.
See the [paired map review](../../docs/papers/working-yards/README.md).

### ADR-818: Place optional routes and challenges on settled scenario layouts (2026-12-28)

**Status**: implemented

Drawing new sites before stocking a settled scenario moves existing guards and can change
the roads to whole regions. Append [exact plots](../../docs/technical/map-composing.md#optional-routes-and-challenges)
after fitting the lot and keep old object IDs. Give each side a route to the keys and towns
without using the shortcuts. The [sixteen scenarios](../../docs/content/shipped-maps.md#optional-routes-and-finds)
pair information sites, offer resource investments and keep original starting mines.

A combat place alone has no effect outside an arena. Recognise an optional battle on its
south approach so that the marker can announce a real challenge while unused markers still
raise a warning. Existing hero events handle the choice and reward. Keep arena starts,
random map generation and the map format unchanged.
