# Decisions: Presentation · rendering

**Covers**: Presentation decisions for rendering.

**Current rules**: [docs/design/presentation.md](../../docs/design/presentation.md), [docs/content/prompts/](../../docs/content/prompts/). The design and technical docs state the rules as they are now; the ADRs below are the reasons and the history. A later ADR can change an earlier one: check the status and the [index](README.md) before relying on one.

| ADR | Title | Status |
|---|---|---|
| [453](#adr-453-code-health-phase-4-the-question-card-by-one-builder-per-decision-with-cores-words-the-object-panels-refusals-and-texts-from-core-adr-170-adr-438-2026-11-30) | Code health Phase 4: the question card by one builder per decision with Core's words; the object panel's refusals and texts from Core (ADR-170, ADR-438, 2026-11-30) | implemented |
| [454](#adr-454-code-health-phase-4-the-new-game-screen-in-parts-its-lan-lobby-sends-on-the-controls-signals-adr-192-adr-366-2026-11-30) | Code health Phase 4: the new-game screen in parts; its LAN lobby sends on the controls' signals (ADR-192, ADR-366, 2026-11-30) | implemented |
| [455](#adr-455-code-health-phase-4-the-template-editor-and-the-adventure-hud-as-compositions-of-parts-adr-247-adr-438-2026-11-30) | Code health Phase 4: the template editor and the adventure HUD as compositions of parts (ADR-247, ADR-438, 2026-11-30) | implemented |
| [456](#adr-456-code-health-phase-4-the-town-scene-in-parts-one-base-for-the-map-cameras-and-one-camera-math-adr-260-adr-297-adr-302-2026-11-30) | Code health Phase 4: the town scene in parts; one base for the map cameras and one camera math (ADR-260, ADR-297, ADR-302, 2026-11-30) | implemented |
| [459](#adr-459-code-health-phase-5-theme-tokens-for-font-sizes-least-sizes-and-dimmed-colours-a-ratchet-test-adr-163-adr-250-adr-294-2026-12-01) | Code health Phase 5: theme tokens for font sizes, least sizes and dimmed colours; a ratchet test (ADR-163, ADR-250, ADR-294, 2026-12-01) | implemented |
| [494](#adr-494-shader-warm-up-one-hidden-copy-of-every-way-the-world-is-drawn-a-few-frames-after-it-is-built-so-no-pipeline-compiles-in-play-owner-adr-487-adr-488-2026-12-05) | Shader warm-up: one hidden copy of every way the world is drawn, a few frames after it is built, so no pipeline compiles in play (owner, ADR-487, ADR-488, 2026-12-05) | implemented |
| [530](#adr-530-the-atmospheres-cost-the-fogs-reach-the-atmosphere-under-the-world-and-a-graphics-level-adr-488-adr-489-adr-521-2026-12-12) | The atmosphere's cost: the fog's reach, the atmosphere under the world, and a graphics level (ADR-488, ADR-489, ADR-521, 2026-12-12) | implemented |
| [534](#adr-534-the-terrains-frame-and-the-games-start-steep-ground-alone-casts-the-suns-shadow-the-splat-shader-reads-22-tiles-the-layers-are-built-in-parallel-adr-521-2026-12-12) | The terrain's frame and the game's start: steep ground alone casts the sun's shadow, the splat shader reads 2×2 tiles, the layers are built in parallel (ADR-521, 2026-12-12) | implemented |
| [558](#adr-558-the-memory-setting-town-layouts-kept-a-faction-where-the-machine-has-room-a-loading-panel-where-it-has-not-owner-town-24-adr-306-adr-308-adr-530-adr-545-2026-12-13) | The memory setting: town layouts kept a faction where the machine has room, a loading panel where it has not (owner, TOWN-24, ADR-306, ADR-308, ADR-530, ADR-545, 2026-12-13) | implemented |
| [590](#adr-590-editor-hardware-and-material-review-2026-12-17) | Editor hardware and material review (2026-12-17) | accepted |
| [643](#adr-643-screen-space-geometry-budgets-2026-12-18) | Screen-space geometry budgets (2026-12-18) | implemented, superseded in part by ADR-858 |
| [645](#adr-645-adventure-map-reactions-2026-12-19) | Adventure map reactions (2026-12-19) | implemented, superseded in part by ADR-858 |
| [647](#adr-647-lod-targets-for-future-models-2026-12-19) | LOD targets for future models (2026-12-19) | proposed |
| [648](#adr-648-shared-reference-for-map-readability-2026-12-19) | Shared reference for map readability (2026-12-19) | accepted for briefs |
| [649](#adr-649-scenery-optimization-pilots-2026-12-19) | Scenery optimization pilots (2026-12-19) | pilot implemented |
| [650](#adr-650-geometry-comparison-set-2026-12-19) | Geometry comparison set (2026-12-19) | accepted |
| [651](#adr-651-adaptive-scenery-pilot-2026-12-19) | Adaptive scenery pilot (2026-12-19) | accepted |
| [654](#adr-654-adventure-camera-and-capture-2026-12-19) | Adventure camera and capture (2026-12-19) | implemented |
| [656](#adr-656-scenery-region-sizes-and-live-instances-2026-12-19) | Scenery region sizes and live instances (2026-12-19) | implemented, superseded in part by ADR-846, ADR-848, ADR-850, ADR-851, ADR-856 and ADR-857 |
| [658](#adr-658-hysteresis-for-scenery-batches-2026-12-19) | Hysteresis for scenery batches (2026-12-19) | implemented |
| [663](#adr-663-map-rendering-and-editor-refresh-costs-2026-12-19) | Map rendering and editor refresh costs (2026-12-19) | implemented |
| [665](#adr-665-ground-cover-density-and-canopy-overdraw-2026-12-19) | Ground cover density and canopy overdraw (2026-12-19) | implemented |
| [668](#adr-668-offline-scenery-index-order-2026-12-19) | Offline scenery index order (2026-12-19) | implemented |
| [672](#adr-672-resolution-based-ui-scales-and-window-bounds-2026-12-20) | Resolution-based UI scales and window bounds (2026-12-20) | scale choices superseded by ADR-794 |
| [673](#adr-673-scenery-texture-mips-follow-the-reviewed-geometry-lod-2026-12-20) | Scenery texture mips follow the reviewed geometry LOD (2026-12-20) | geometry retained, sampling superseded by ADR-750 |
| [682](#adr-682-protect-projected-outlines-and-cull-hidden-editor-geometry-2026-12-20) | Protect projected outlines and cull hidden editor geometry (2026-12-20) | limited pilot |
| [703](#adr-703-adventure-map-shadow-culling-2026-12-20) | Adventure map shadow culling (2026-12-20) | implemented |
| [705](#adr-705-adventure-map-performance-by-hardware-2026-12-20) | Adventure map performance by hardware (2026-12-20) | implemented |
| [706](#adr-706-tree-trunk-shadow-detail-2026-12-20) | Tree trunk shadow detail (2026-12-20) | implemented |
| [709](#adr-709-adaptive-tree-shadow-batches-2026-12-20) | Adaptive tree shadow batches (2026-12-20) | implemented, threshold superseded by ADR-715 |
| [711](#adr-711-screen-space-leaf-shadow-detail-2026-12-20) | Screen-space leaf shadow detail (2026-12-20) | implemented |
| [713](#adr-713-editor-painting-target-and-catalog-lods-2026-12-20) | Editor painting target and catalog LODs (2026-12-20) | implemented |
| [715](#adr-715-tree-shadow-cost-and-wind-bounds-2026-12-20) | Tree shadow cost and wind bounds (2026-12-20) | implemented |
| [716](#adr-716-map-shadow-shaders-receivers-and-static-cache-2026-12-20) | Map shadow shaders, receivers and static cache (2026-12-20) | implemented, cache prototype |
| [717](#adr-717-living-ground-cover-and-regional-plants-2026-12-20) | Living ground cover and regional plants (2026-12-20) | implemented |
| [718](#adr-718-static-depth-replay-in-map-cascades-2026-12-20) | Static depth replay in map cascades (2026-12-20) | default superseded by ADR-730 |
| [719](#adr-719-map-lighting-history-and-occlusion-2026-12-20) | Map lighting history and occlusion (2026-12-20) | implemented |
| [720](#adr-720-adaptive-vegetation-and-pickups-2026-12-20) | Adaptive vegetation and pickups (2026-12-20) | implemented |
| [721](#adr-721-adaptive-detail-for-the-remaining-map-models-2026-12-20) | Adaptive detail for the remaining map models (2026-12-20) | implemented |
| [722](#adr-722-editor-video-memory-budget-2026-12-20) | Editor video memory budget (2026-12-20) | superseded by ADR-724 |
| [723](#adr-723-adventure-map-antialiasing-2026-12-20) | Adventure map antialiasing (2026-12-20) | implemented |
| [724](#adr-724-preset-video-memory-budgets-2026-12-20) | Preset video memory budgets (2026-12-20) | superseded by ADR-748 |
| [725](#adr-725-map-lighting-and-adaptive-rendering-2026-12-20) | Map lighting and adaptive rendering (2026-12-20) | implemented |
| [726](#adr-726-integrated-graphics-benchmark-2026-12-20) | Integrated graphics benchmark (2026-12-20) | superseded by ADR-728 |
| [727](#adr-727-conifer-canopies-moving-guards-and-thin-scenery-2026-12-20) | Conifer canopies, moving guards and thin scenery (2026-12-20) | implemented |
| [728](#adr-728-integrated-graphics-at-720p-2026-12-20) | Integrated graphics at 720p (2026-12-20) | implemented |
| [729](#adr-729-low-forest-and-map-edge-rendering-2026-12-20) | Low forest and map edge rendering (2026-12-20) | implemented |
| [730](#adr-730-automatic-static-shadow-caching-2026-12-20) | Automatic static shadow caching (2026-12-20) | default superseded by ADR-750 |
| [731](#adr-731-terrain-neighbourhoods-and-water-chunks-2026-12-20) | Terrain neighbourhoods and water chunks (2026-12-20) | implemented |
| [732](#adr-732-desert-plants-and-heavy-guards-2026-12-21) | Desert plants and heavy guards (2026-12-21) | implemented |
| [733](#adr-733-scenery-visibility-and-cached-roof-shadows-2026-12-21) | Scenery visibility and cached roof shadows (2026-12-21) | implemented |
| [734](#adr-734-live-terrain-materials-2026-12-21) | Live terrain materials (2026-12-21) | implemented |
| [735](#adr-735-paired-geometry-for-static-models-2026-12-21) | Paired geometry for static models (2026-12-21) | reduction requirement superseded by ADR-752 |
| [748](#adr-748-preset-memory-and-dense-forest-performance-targets-2026-12-22) | Preset memory and dense forest performance targets (2026-12-22) | implemented |
| [750](#adr-750-native-map-sampling-and-shadows-with-preset-scene-budgets-2026-12-22) | Native map sampling and shadows with preset scene budgets (2026-12-22) | implemented |
| [752](#adr-752-integrated-map-resolution-and-optional-geometry-reductions-2026-12-22) | Integrated map resolution and optional geometry reductions (2026-12-22) | implemented |
| [763](#adr-763-reviewed-geometry-exceptions-for-adventure-interactables-2026-12-22) | Reviewed geometry exceptions for adventure interactables (2026-12-22) | implemented |
| [774](#adr-774-adventure-model-budgets-by-occupied-cells-2026-12-26) | Adventure model budgets by occupied cells (2026-12-26) | planning trial |
| [776](#adr-776-editor-frame-rates-during-painting-and-animated-standby-2026-12-26) | Editor frame rates during painting and animated standby (2026-12-26) | implemented |
| [794](#adr-794-shared-125-percent-ui-scale-at-1600--900-2026-12-27) | Shared 125 percent UI scale at 1600 × 900 (2026-12-27) | implemented |
| [836](#adr-836-adventure-map-triangle-targets-per-lod-step-2026-12-29) | Adventure map triangle targets per LOD step (2026-12-29) | accepted for authoring and review |
| [837](#adr-837-reviewed-leaf-card-reductions-for-living-trees-2026-12-29) | Reviewed leaf card reductions for living trees (2026-12-29) | implemented. Supersedes the living-tree foliage restrictions of ADR-720 and ADR-727. |
| [838](#adr-838-paired-shrub-branch-and-foliage-levels-2026-12-29) | Paired shrub branch and foliage levels (2026-12-29) | implemented. Supersedes the shrub foliage restriction of ADR-720. |
| [839](#adr-839-outline-preserving-dead-tree-levels-2026-12-30) | Outline-preserving dead tree levels (2026-12-30) | implemented. Extends ADR-720 and ADR-836. |
| [840](#adr-840-screened-triangle-budgets-for-adventure-scenery-2026-12-30) | Screened triangle budgets for adventure scenery (2026-12-30) | implemented. Extends ADR-836 and ADR-839. |
| [841](#adr-841-reviewed-reductions-for-adventure-map-interactables-2026-12-30) | Reviewed reductions for adventure map interactables (2026-12-30) | implemented. Extends ADR-836 and ADR-840. |
| [842](#adr-842-adventure-map-detail-bands-for-mounted-heroes-and-skinned-guards-2026-12-30) | Adventure map detail bands for mounted heroes and skinned guards (2026-12-30) | implemented, superseded in part by ADR-852 |
| [843](#adr-843-cull-the-adventure-map-perimeter-in-independent-cliff-sections-2026-12-30) | Cull the adventure map perimeter in independent cliff sections (2026-12-30) | implemented |
| [846](#adr-846-batch-four-wetland-obstacles-in-smaller-regions-2026-12-30) | Batch four wetland obstacles in smaller regions (2026-12-30) | implemented |
| [847](#adr-847-lower-the-visible-rise-of-impassable-rock-2026-12-30) | Lower the visible rise of impassable rock (2026-12-30) | implemented |
| [848](#adr-848-use-smaller-living-tree-regions-only-at-close-zoom-2026-12-30) | Use smaller living tree regions only at close zoom (2026-12-30) | implemented |
| [849](#adr-849-simplify-gentle-adventure-terrain-without-moving-its-edges-2026-12-30) | Simplify gentle adventure terrain without moving its edges (2026-12-30) | implemented |
| [850](#adr-850-batch-adventure-ruins-and-craters-in-eight-tile-regions-2026-12-30) | Batch adventure ruins and craters in eight-tile regions (2026-12-30) | implemented |
| [851](#adr-851-batch-resource-piles-and-treasure-chests-in-eight-tile-regions-2026-12-30) | Batch resource piles and treasure chests in eight-tile regions (2026-12-30) | implemented |
| [853](#adr-853-split-ground-cover-into-smaller-groups-only-at-close-zoom-2026-12-30) | Split ground cover into smaller groups only at close zoom (2026-12-30) | implemented |
| [854](#adr-854-draw-roads-and-rivers-in-sixteen-tile-sections-2026-12-30) | Draw roads and rivers in sixteen-tile sections (2026-12-30) | implemented |
| [856](#adr-856-group-sites-and-artifacts-in-sixteen-tile-regions-2026-12-30) | Group sites and artifacts in sixteen-tile regions (2026-12-30) | implemented |
| [857](#adr-857-group-dead-trees-in-eight-tile-regions-only-at-close-zoom-2026-12-30) | Group dead trees in eight-tile regions only at close zoom (2026-12-30) | implemented |
| [858](#adr-858-show-remembered-fortifications-on-playable-adventure-towns-2026-12-30) | Show remembered fortifications on playable adventure towns (2026-12-30) | implemented |
| [859](#adr-859-use-earlier-shadow-cuts-on-screened-adventure-map-objects-2026-12-30) | Use earlier shadow cuts on screened adventure map objects (2026-12-30) | implemented |
| [860](#adr-860-fit-wide-adventure-shadows-to-the-strategy-camera-2026-12-30) | Fit wide adventure shadows to the strategy camera (2026-12-30) | implemented |
| [861](#adr-861-specialise-opaque-adventure-scenery-shaders-2026-12-30) | Specialise opaque adventure scenery shaders (2026-12-30) | implemented |
| [862](#adr-862-index-shown-scenery-batches-for-camera-updates-2026-12-30) | Index shown scenery batches for camera updates (2026-12-30) | implemented |

### ADR-453: Code health Phase 4: the question card by one builder per decision with Core's words; the object panel's refusals and texts from Core (ADR-170, ADR-438, 2026-11-30)
**Status**: implemented (2026-11-30), Phase 4 of the [code health plan](../../docs/papers/code-health-plan-2026-11-29.md) (S7, part). Two buttons follow their command's refusal
(below); otherwise no behaviour change.

- **Builders**: `DecisionPanel`'s switch is one `IDecisionBuilder` per decision type (`Godot.UI/Hud/Decisions`, a table by type), each
  filling a `DecisionCard` (prompt, answers, closing button). Every prompt and answer word is Core's `DecisionText`, beside the decisions.
  `Refresh` 156 lines (complexity 38) → 25 (9). The once-a-frame refresh was already ADR-438's.
- **Refusals**: `ObjectShopRules.Check*` says why a hill fort upgrade, factory machine, merchant artifact, refugee recruit, map tavern
  hire, garrison owner or stack move, or school lesson is refused; the commands refuse through it with the same words, and the panel
  disables a button it refuses. A garrison's Leave is disabled when the garrison has no slot for the stack, and a map tavern's hire button
  gives the price refusal as its tooltip (both refused on press before).
- **Texts**: `ObjectShopText` holds the panel's words; rule values come from the rules (`HillFortRules.MaxTier`, `CostPercent`).
- **Left**: the altar's buttons stay enabled where the command refuses (an owner question); the panel still refreshes on each event.
- **Checked**: tests pin every prompt, refusal and text and that each command refuses with the panel's words; the golden set identical;
  17 smoke scenarios, one new (`game-object-services`: hill fort, factory, map tavern, garrison, chest, deposit, a dialogue filling a full
  army).
- **Review**: the hill fort's price is worked out from `CostPercent` too, so the text and the price cannot part.

### ADR-454: Code health Phase 4: the new-game screen in parts; its LAN lobby sends on the controls' signals (ADR-192, ADR-366, 2026-11-30)
**Status**: implemented (2026-11-30), Phase 4 of the [code health plan](../../docs/papers/code-health-plan-2026-11-29.md) (S7, part). No behaviour change but the colour names
(below).

- **Parts**: `NewGameScreen` keeps the layout, the chosen map's details and the start; plain classes own their controls: `MapList`,
  `PlayerTable`, `ScenarioForm` (a hand-made map's players), `RandomMapForm` with `RandomPlayerRow`, `TournamentLengthRow`,
  `GameOptionsForm`, `SeatControllers`; the choice records are in `MapChoices.cs`. 1,550 → 651 lines over the two files, 69 → 25 fields.
- **Lobby on signals**: the 0.25 s poll is gone. Every control the lobby's setup reads raises the change by its own signal; settings set
  in code change inside flows that already raise it. The change is sent once a frame (`CallDeferred`) and only when the setup's text
  differs from the last sent; it now includes the colours' names, so a colour swap reaches the joined players. What comes back only
  rewrites the Joined labels, so nothing echoes.
- **Left**: the per-map preview cost on selection (P27).
- **Checked**: lobby and LAN tests; 14 smoke scenarios; a two-process LAN lobby in Godot (the client follows the host's map, settings,
  seats and tournament length; the client's seat and chat reach the host).
- **Seat names**: a hand-made map's seat whose colour differs from its place shows its colour's name in the lobby's
  joined text and messages, as a random map's already did.

### ADR-455: Code health Phase 4: the template editor and the adventure HUD as compositions of parts (ADR-247, ADR-438, 2026-11-30)
**Status**: implemented (2026-11-30), Phase 4 of the [code health plan](../../docs/papers/code-health-plan-2026-11-29.md) (S7, part). No behaviour change.

- **Template editor**: `TemplateEditorPanel` (1,537 lines over two files → 169) builds the same tree from parts in `Editor/Template/`:
  `TemplateTopRow`, `TemplateGraphTools`, `TemplateViews` with `TemplateSeedsTab`, `TemplateInspector` with `ZoneInspector`,
  `ConnectionInspector` and `TemplateSettingsInspector` on a `TemplateInspectorForm`, `TemplateGraphEdits` (the selection's edits and
  the clipboard), `ZonePresetMenus`. Generate's and the batch's workers hand results back through one `WorkerInbox` that `TemplateViews`
  drains each frame; the Seeds tab stops its batch when freed. Largest method complexity 45 → 16.
- **HUD**: `AdventureHud` (974 → 568 lines, 31 → 16 fields) keeps its public members, the dim, the hover card, the selected hero's card
  and army, End turn and `_Input` (so input order is unchanged), and composes `AdventureMinimap`, `AdventureActionButtons`,
  `EndTurnQuestionPanel`, `AdventureScreenLayer` (every full-screen panel and the spell book; the screens' properties read through it) and
  `GameFlowStatus`. P18's shared hero-display events were already in place (ADR-438).
- **Left**: `AdventureHudLayout`; the `--hero-screen` switch until ADR-407 is done.
- **Checked**: 33 smoke scenarios before and after (differences only from the template editor's random seed, the pointer and shimmer).
- **Review**: the template inspector's rebuild is `Rebuild` (a `Show` hid `CanvasItem.Show`).

### ADR-456: Code health Phase 4: the town scene in parts; one base for the map cameras and one camera math (ADR-260, ADR-297, ADR-302, 2026-11-30)
**Status**: implemented (2026-11-30), Phase 4 of the [code health plan](../../docs/papers/code-health-plan-2026-11-29.md) (S7, part). No behaviour change.

- **Town scene**: `TownScene3D` (1,043 → 558 lines, 35 → 12 fields) keeps its public members and composes `TownLayoutLoader` (the
  background loads, ADR-306), `TownLayout` (plots, hero shot, clip planes, pivot), `TownSky`, `TownCamera` (a child camera the scene's
  `_Process` advances, ADR-302), `TownHover` (ADR-304) and `ConstructionScene` (the rising building, the Capitol's homes, the dust).
- **Cameras**: `MapCamera` is the base of `StrategyCamera` and `EditorCamera`: focus, distance, yaw, pan and turn, the held keys and the
  typing guard, the ground under the screen, the tilted placement (134 shared lines once). Each keeps its distances, tilt range and wheel;
  the editor's its middle drag, framing and top-down view. `CameraOrbit` is the math all cameras share: the tilted orbit (the battle
  camera too), tilt by distance, the town camera's turn and ease, the ground under a point. The town camera is not a `MapCamera` (it turns
  an authored shot and zooms by its lens). The math stays in Godot: Core has no 3D vectors.
- **Checked**: 24 smoke scenarios before and after, two new (`game-map-camera`, `game-battle-zoom`); differences only from shimmer, dust
  particles, overlay timings and the real pointer (a re-run of `editor-camera` matches exactly).

### ADR-459: Code health Phase 5: theme tokens for font sizes, least sizes and dimmed colours; a ratchet test (ADR-163, ADR-250, ADR-294, 2026-12-01)
**Status**: implemented (2026-12-01), Phase 5 of the [code health plan](../../docs/papers/code-health-plan-2026-11-29.md) (theme). No picture change.

- **Font sizes**: `UiFonts` holds one scale by role, 11 to 96 (`TinySize`, `SmallSize`, `CaptionSize`, `CompactBodySize`, `BodySize`,
  `PlateNameSize`, `EmphasisSize`, `PanelTitleSize`, `ButtonGlyphSize`, `HeadingSize`, `TileMarkSize`, `DisplayNameSize`,
  `ScreenHeadingSize`, `TitleSize`, `ResultTitleSize`, `MenuTitleSize`, `TileCrossSize`). Every font-size override and drawn size in the
  UI names one (37 literals before). Close values keep their own names; unifying them is the owner's (UI-4).
- **Least sizes**: `UiSizes`, beside `UiSpacing`, names the recurring roles (38, the town, hero and inspector widths among them, out of
  `UiTheme`), and every least size goes through `UiSizes.Width` / `Height` / `Size` / `Square`, which scale by `CompactScale` in the
  editor's compact variant (`UiTheme.Compact`). `CompactScale` is 1, so the editor keeps today's sizes; changing them is one number (UI-4).
  A size one control uses stays a number at its place, through the accessor (109 lines); a widget's own measures stay its constants.
- **Colours**: `UiTheme` names the dims behind windows (`MapDim` 0.45, `WindowDim` 0.5, which replaces `DimmedCenter.Dim`) and the dimmed
  modulates, faintest first (`DimmedPlaceholder` 0.3 … `DragLabel` 0.9), the editor side bar's washes and `DimmedLocked`.
- **Ratchet**: `ThemeTokenTests` fails on a literal font size, a dimmed white or a literal least size in `src/Godot` or `src/Apps` outside
  the theme files (the style sample and Godot.Shared's `FormBuilder` excepted).
- **Left**: the 3D labels' font sizes; `EventsPanel`'s error and warning colours, which do not follow the high contrast; a control built
  before `UiTheme.Apply` takes the game's scale (harmless while `CompactScale` is 1).
- **Checked**: build, the full suite, 90 smoke scenarios before and after (differences only from tooltips, hover timing, animation,
  seeds, paths and the clock; 14 editor scenarios pixel-identical).

### ADR-494: Shader warm-up: one hidden copy of every way the world is drawn, a few frames after it is built, so no pipeline compiles in play (owner, ADR-487, ADR-488, 2026-12-05)
**Status**: implemented (2026-12-05). The owner's "shader warm-up to avoid first-use stutter": the glow, water and effect shaders compiled
the first time each came into view, a frame's stall mid-play.

- **What** (`ShaderWarmup`, Godot.Shared): two frames after the session's world is built, a hidden 64 × 64 `SubViewport` with its own
  world draws one copy of every distinct way the world draws something: each `MeshInstance3D` surface (its material, its mesh's vertex
  format, its override and shadow setting), each `MultiMeshInstance3D` (a one-instance copy with the same format flags), each
  `GpuParticles3D`, `FogVolume`, `Label3D` and `Sprite3D`, plus one of each effect (`ShaderWarmup.Effects`: the spell bursts, sparkles,
  dust, smoke and fireflies of ADR-487, which are made only when needed). Copies are deduplicated by those keys, scaled to about a unit at
  the origin, lit by a copy of the sun and seen through the map's environment (so the glow and the colour grade's variants compile too);
  the viewport draws three frames and frees itself. *(choice: draw real copies rather than list shaders: Godot compiles pipelines per
  surface format and render state, which only drawing reaches.)*
- **Measured** (`--pipelines`, `PipelineWatch`: Godot's rendering info on mesh, surface and draw compilations, per frame): with the
  caches cleared, the coasts and pickups maps compiled surface pipelines at frame 72 of play without the warm-up; with it, at frame 4
  (inside the warm-up) and none later. `--no-warmup` turns it off to compare.
- **Cost**: one hidden draw of a few hundred small copies at the start of a game, before the first turn's input; the pipeline cache on
  disk makes later starts cheaper still.

### ADR-530: The atmosphere's cost: the fog's reach, the atmosphere under the world, and a graphics level (ADR-488, ADR-489, ADR-521, 2026-12-12)
**Status**: implemented (2026-12-12). Phase 2 of the [fourth code review's plan](../../docs/papers/code-health-plan-2026-12-11.md)
(R2, R5, R6, R10). The default level is the look of ADR-488 and ADR-489, unchanged.

- **Why**: after the terrain's frame (ADR-534) the 256² benchmark map took the GPU 9.3 ms a frame with the default settings.
  Measured by render pass: the fog-of-war shader cost about 2.1 ms on a hidden map and on an explored one alike (its blur, sway,
  shoreline and starfield ran on every pixel, clear ground too, before the pixel was thrown away); ambient occlusion about 2 ms,
  most of it the depth pass with normals it forces, not its own pass; the volumetric mist the plan blamed about 0.25 ms. The
  atmosphere kept processing and drawing behind the town scene and battles, and a weaker computer had no way to trade the look
  for the frame.
- **Decision, the fog's reach**: `FogReach` (Core.Domain, engine-free) gives each tile one byte, what the blurred mask can be
  within 3 tiles of it: clear, hidden, veiled or mixed. `FogView` works it out again for the changed region and uploads it beside
  the mask. The shader discards a clear tile of the map at once, draws only the sky on a hidden one and only the veil on a veiled
  one; only a mixed tile runs the blur, the sway and the shoreline. The starfield runs where stars show, skips a star past its
  halo and stops the nebula's octaves once they cannot show. The picture is the same pixel for pixel; the blur's reach must stay
  within `FogReach.Radius`.
- **Decision, under the world**: the atmosphere is a child of the world node, so it hides with the world behind the town scene
  and a battle and stops processing while hidden; it processes after the camera.
- **Decision, a graphics level** for each computer (`InterfaceSettings.Graphics`, beside Atmosphere in the menu's Settings tab;
  `GraphicsLevel` lists what each draws): **High**, the default, is the whole look. **Medium** leaves out ambient occlusion and
  its depth pass, draws the mist as height fog and halves the fireflies. **Low** also leaves out bloom, the fireflies and the
  void's nebula, takes a 2048 shadow atlas with two hard cascades out to 60 m, and draws the 3D at 0.75 scale with the interface
  at full size. The level holds on the map, in battle and in the town scene (a layout's authored occlusion and glow come back
  when the level rises). The Atmosphere switch keeps its meaning at every level; a file without the field, or with a number that is no level, reads as
  High (a name that is no level makes the file a damaged one, as for every other setting).
- **Not taken**: the mist without volumetric fog at the default (it is cheap); a lower render scale at the default (the scene is
  bound by geometry); changing the fireflies (their cost did not show again); a switch for each effect (three named levels are
  easier to choose); ambient occlusion at a lower quality (the depth pass, the real cost, stays); the reach worked out in a
  shader pass (a pass and a texture against a few milliseconds on a viewer change).
- **Measured** (the benchmark map, this laptop): with the default settings the GPU 9.3 → 8.2–8.3 ms, idle 98 → 109–113 fps,
  panning 78–91 → 103–104 fps; the fog pass about 2.1 → 1.07 ms over hidden ground and 0.1 ms over explored ground. Medium 6.4 ms
  and 133 fps; Low 3.5 ms and 210 fps (330 draw calls, 691,021 primitives, 601 MB). Counts at the default as before, but 18
  nodes more (the menu's new row) and 0.13 MB for the reach. `FogView`'s work on a viewer change 1.1–1.6 → 3.5–8.4 ms (the reach
  of the whole map again; keeping each viewer's would cut it).
- **Docs**: [presentation.md](../../docs/design/presentation.md), [architecture.md](../../docs/technical/architecture.md),
  [development.md](../../docs/technical/development.md).

### ADR-534: The terrain's frame and the game's start: steep ground alone casts the sun's shadow, the splat shader reads 2×2 tiles, the layers are built in parallel (ADR-521, 2026-12-12)
**Status**: implemented (2026-12-12). Phase 2 of the [fourth code review's plan](../../docs/papers/code-health-plan-2026-12-11.md)
(R7 in part).

- **Why**: on the 256² benchmark map the frame was bound by the GPU at about 15 ms with the atmosphere off (61 fps against about
  120 on 3 December), and the game took 10 s or more to start. Measured, not reasoned: nothing capped the frame (no vsync, no frame
  limit; with the world hidden the game ran at 196 fps); 3.46 M of the frame's 3.95 M primitives were the terrain drawn into the
  sun's four shadow splits (2.1–2.6 ms); the splat shader took 7.6 ms, on loops over nine slots that index arrays, not on its
  texture reads; the texture layers took 4 s to build, each picture loaded, uploaded and read back one after another.
- **Decision, the shadow**: the ground's shown pieces cast no shadow. Each has a child mesh that only casts, holding the
  triangles steeper than the week's lowest sun less 5° (19°), drawn from both sides: a ray to the sun meets the ground only
  across a slope steeper than the sun is high, whichever way that slope faces, so flat ground's shadow fell on nothing.
- **Decision, the shader**: a pixel reads 2×2 tiles (the blend band is under half a tile), a pixel inside one terrain and one
  variation cell reads one picture, and no array is indexed in a loop. The picture is the same by the arithmetic.
- **Decision, the start**: the layers are planned on the main thread and built in parallel, each picture decoded straight from
  its imported file (the terrain pictures stay imported lossless, without mipmaps; a file that does not read that way goes through
  video memory as before). The water bed, the road and river strips and the apron are worked out in parallel, the clutter models
  load on the loading threads, and `ShownRelief` is read without a lock once a level is worked out.
- **Not taken**: compressing the arrays at run time (`Image.Compress` is not in the export template); compressing them through
  the import (a baking step and import changes on about 110 files; it would save about 200 MB of the arrays' 275 MB and the 0.6 s
  of building them, proposed for later); a coarse caster mesh (shadow acne, and the cliffs' shadow outlines moved); a shorter
  shadow distance or two splits (a different picture); a disk cache of the layers (about 230 MB); a quality setting (ADR-530).
- **Measured** (counts the same on every run): primitives 3,951,857 → 942,371, the shadow pass 3,460,564 → 451,030, draw calls
  477 → 457; idle with the atmosphere off 61 fps → 123–128 fps (GPU 15.2 → 7.1 ms), with the default settings 43 → 98 fps (GPU
  22.5 → 9.3 ms); the shadow pass 2.1–2.6 → 0.22 ms; the start 10.3–14.1 s → 6.2–6.8 s on a quiet machine (8–14 s when other work
  loads it, every stage slower alike). Eleven looks scenarios against their shots before: only the dusk's open flat ground a shade
  lighter, the faint shadow flat ground cast on itself under the low sun being gone. Budgets lowered: 503 draw calls and
  1,037,000 primitives in the game.
- **Open**: an exported game starts and shows the ground, but whether it decodes the pictures straight or falls back to the
  texture path there is not measured; the water mesh by reach (R8); the arrays compressed through the import.
- **Docs**: [architecture.md](../../docs/technical/architecture.md),
  [terrain-texture-prompts.md](../../docs/content/prompts/terrain-texture-prompts.md).

### ADR-558: The memory setting: town layouts kept a faction where the machine has room, a loading panel where it has not (owner, TOWN-24, ADR-306, ADR-308, ADR-530, ADR-545, 2026-12-13)
**Status**: implemented (2026-12-13). Presentation only: no rule, save, map format or LAN change. One more field in the settings file
(`interface.memory`, Auto when missing or unknown). Amends ADR-308's one kept layout (now the Keep less mode, and Auto's floor).

- **Owner** (TOWN-24): "possibly we could introduce internal settings/mode - for low memory hardware : to load factions that are owned
  by all players if there is enough memory otherwise - show loading bar; could also be applied to other memory consuming things;"
- **The setting**: `InterfaceSettings.Memory` (`MemoryMode`: Auto, the default; Keep more; Keep less), in the game menu's settings
  beside the graphics level (F10, `settings.memory*` in the text table). Saved as `"memory": "Auto" | "KeepMore" | "KeepLess"`; an older
  file without it, or a number the game does not know, reads as Auto (an unknown name, as for the graphics level, leaves the file unread
  and every setting at its default).
- **The policy** (`MemoryPolicy`, Core.Domain/Presentation, engine-free): a view names what it keeps as a `MemoryUse` (its log name,
  main memory each, video memory each, the most worth keeping) and asks the policy built from the setting, the graphics level and
  what the machine reports (`MachineMemory`: Godot's `OS.get_memory_info()` "free" and "physical", read by `MemoryPolicies` in
  Godot.Shared/Effects when a game begins and when the memory setting or the graphics level changes).
  - `Keeps(use)`: Keep more the most; Keep less one; Auto one on the Low graphics level (weak machines) and on a machine reporting
    nothing, else `1 + (free − 2 GB) / bytes each`, between one and the most.
  - `HasVideoRoom(use, used)`: whether one more may be loaded to keep: always (Keep more), never (Keep less), Auto while the video memory
    in use plus two more (the one kept and one a screen may still have to load) stays within `TownSceneBudget.VideoMemoryBytes`
    (1 GB, ADR-308): up to 832 MB for town layouts.
  - `IsOverVideoBudget(use, used)`: Auto only, no room left for one more to load (over 928 MB for town layouts): one kept thing goes.
    Loading only with room and letting go only when over leaves what is kept between the two alone (with no gap Auto rebuilt a layout
    on every switch). The margin of one is needed because Godot counts video memory let go a frame late and some only after a .NET
    collection: with the ceiling at the 1 GB itself, `game-town-budget-kept` reached 1,044 MB.
  - The game's log says what the policy keeps (`Memory (Auto, graphics High, 27.5 GB free): keeps 8 town layouts`).
- **Town layouts** (`MemoryUses.TownLayouts`: 128 MB main memory, 96 MB video memory, at most 8 — a faction for each of eight players):
  `TownScene3D.Memory` takes the policy; `KeptTownLayouts` keeps the layouts besides the one used last, built and dressed out of the
  tree, the one used last first; the one used longest ago goes first, past the count, before a new layout loads without video room,
  and once a use finds the video memory over the budget. A kept layout freed takes its meshes and pictures at once (ADR-308's rule).
  - Which factions: those of the towns of the persons at this screen (`TownArrival`, the current player first), after the current
    player's first town (ADR-306's `Prepare`); `PrepareLater` queues them on the loader (`TownLayoutLoader.Many`) while fewer than the
    count are built or waiting and the video memory has room. The computer's players' towns are never opened on this screen, so their
    factions are not loaded ("owned by all players" read as all the players at this screen).
  - A layout prepared in the background is built in one frame and its plots dressed in the next (two frames of 7–90 ms, not one).
- **The loading panel** (owner: "otherwise - show loading bar"): a town whose layout is neither built nor in from the loader
  (`TownScene3D.Open` returns `TownSceneShow.Loading`) shows the screen's backdrop with a bevelled panel "Loading the town…"
  (`TownLoadingPanel`, `town.loading`) for one frame, then the layout is loaded and built on the game thread and the scene raises
  `LayoutLoaded`, on which the screen shows the town. A town shown before stays open under the panel, so the map does not come back for a
  frame. No progress bar: the load is one synchronous step after the panel is drawn, with nothing to count. The open's time on the
  budget overlay (`LastOpenMilliseconds`) includes the wait.
- **Measured** (`tools/perf-game.ps1`, the benchmark map Eight kingdoms 256² generator v28, 8 persons, 4 town types held, 16 switches;
  `-Memory` and `-Switches` added; the GPU and CPU times and counts trusted over fps, which jumps 110/64/32 on the laptop):
  - A layout: 32–75 MB of video memory (the four held: +54, +75, +32, +63 MB) and 5–10 MB of static memory. Built from files in
    23–118 ms on a loaded machine (9–16 ms quiet), dressed in 27–95 ms the first time; a kept layout dressed again in 1–18 ms.
  - Quiet machine: Keep less idle 747 MB video memory, 856 MB at the end, every GameTimings budget met; Keep more idle 906 MB, 1,008 MB at
    the end. The switches' times are the same (second round 54–102 ms against 59–94 ms, mean about 77 ms both): the layout is built and
    dressed in the frames after a switch, not in it (ADR-306 already). Idle GPU 8.6 against 9.3 ms. Orphan nodes 615 against 2,073
    (the kept layouts out of the tree).
  - Auto on the same machine (27.5 GB free: 8 kept by count) keeps the four layouts after the first round and builds none again (only the
    dressing, 1–18 ms), idle 883 MB; Keep less builds a layout again in nearly every switch (23–118 ms plus 27–95 ms of dressing).
  - Opening a town of a faction not kept (`game-town-budget`, Keep less, ] through eight types): 40–370 ms under Movie Maker on a quiet
    machine, 0.3–5.2 s on one loaded by other work (frames of 150–870 ms GPU time), against 10–250 ms before with the layout loaded in
    the open's frame: the open's time now counts the panel's frame and the build's, which the player sees as the panel rather than a
    frozen map. A town kept opens in 11–15 ms quiet. Video memory with Keep less 677–961 MB over 16 opens (the 1 GB held).
  - Godot's threaded load finishes a layout's many resources a frame at a time: 1.3–6.6 s under Movie Maker. Hence the synchronous
    build after the panel's frame for an open; the loader's threads stay for the background `Prepare`.
- **Budgets**: GameTimings stays as it was (800 MB video memory, 400 ms a switch); `perf-game.ps1` checks with Keep less by default, so
  the map's video memory budget keeps measuring the map with one layout. With Auto or Keep more the idle video memory is over 800 MB by
  the layouts kept, which is the point; the town scene's 1 GB (ADR-308) is what Auto holds to. Smoke `game-town-budget` runs Keep less
  (the town scene's budget as before), `game-town-budget-kept` Auto (three to five layouts kept, at most 993 MB).
- **Tests**: `MemoryPolicyTests` (the default, each mode, Auto by free memory 0 / 2 / 2.25 / 2.75 / 4 GB, Low graphics, unknown memory,
  the town layouts' numbers, `Of` normalizing, the video room and the over-budget gap); `SettingsFileTests` (the mode kept, Auto from an
  older file and from an unknown value); `LocalisationTests` and the size ratchet as they were (`TownScreenPanel` 1,357 to 1,377 lines of its 1,380 for the loading panel's wiring, its family 3,037 of 3,040: the next town-screen change moves the panel's wiring into a class of its own; `TownScene3D` 787 of 800 after `KeptTownLayouts` and `TownSceneShow` moved out) (`KeptTownLayouts` and `TownSceneShow`
  their own files, `TownScene3D.cs` 787 lines). Smoke: `game-town-loading` (Keep less: the panel drawn over the backdrop, the town in
  the next frame), `game-town-budget` (Keep less, 677–961 MB), `game-town-budget-kept` (Auto, at most 993 MB), with `game-town-open`,
  `-arrival`, `-route`, `-build`, `-hall-open`, `-layouts`, `game-hot-seat-shared` and `game-graphics`.
- **Docs**: design/presentation.md (the Memory setting, the F10 list, the town screen's loading panel), technical/architecture.md
  (`MemoryPolicy`, the town scene), technical/development.md (perf-game's `-Memory` and `-Switches`, the two budget smokes).
- **Other memory users the policy can take** (not applied yet; each a `MemoryUse` and a view asking `Keeps`): the scenery models of
  both graphics levels' texture sets (ADR-552) kept on a level change; the battle fields' scenes and the siege layouts kept between
  battles; music and ambient streams kept decoded; the minimap's layer buffers (2.8 MB a switch, ADR-545's open list) kept per person;
  the hero and town portraits warmed at a game's start; the other level's adventure chunks kept built after a level switch.
- **Not taken**: a progress bar (nothing to count in one synchronous build; a panel says the same); the open waiting for the loader's
  threads (seconds, above); instantiating the layout on a thread (Godot's scene instancing belongs on the main thread for a tree that
  joins it); `GC.Collect` after a layout goes (the wrappers' lag is below); the video card's total memory in the policy (Godot has no
  API for it; the used count and the fixed 1 GB stand in); the free memory read again every turn (read at a game's start and on a
  setting change).
- **Open**: the video memory still climbs 25–60 MB per town type opened until .NET collects (Keep less from 719 to 955 MB over 16
  switches; the same before this change, 688–899 MB in `game-town-budget`): some wrappers keep their resources until a collection, not
  freed at once as ADR-308 means; the budget measured on the reference PC and the Deck (ADR-308's open item) now for both modes.

### ADR-590: Editor hardware and material review (2026-12-17)

**Status**: accepted

The editor can require more capable hardware than the game. Evaluate their minimum specifications
independently. The [large-map comparisons](../../docs/papers/material-range.md) showed variable
opening times in both builds and no repeatable slowdown from the renderer changes.

Keep ADR-278's three-second map-open target and the probe's failure reporting. A timing miss alone
need not stop material work when a matched control shows no reproducible regression. Apply the
[batch criteria](../../docs/papers/master-material-library-plan.md#acceptance-and-reporting)
without changing game budgets or editor correctness and responsiveness checks.

### ADR-643: Screen-space geometry budgets (2026-12-18)
**Status**: implemented, superseded in part by ADR-858. Extends ADR-563 and ADR-623.

The [survey](../../docs/papers/geometry-2026-12-18.md) found that some of the smallest props use
more triangles than whole towns. Project the vertices at their fitted size and bound new geometry by
its screen extent. Use the smallest sampled placement for a shared mesh and charge baked plants individually.
Keep existing overages at most at their recorded counts while replacements undergo visual review.
Measure imported LODs separately because the renderer may select much simpler geometry or keep full detail.
The [intake rules](../../docs/technical/geometry.md) leave the visual error stop and protected silhouettes intact.

### ADR-645: Adventure map reactions (2026-12-19)
**Status**: implemented, superseded in part by ADR-858. Resolves REACTION-1.

Use the last observed construction stage to dress a town's inner courtyard. Weekly stocks leave
dwellings unchanged. Animate witnessed mine handovers and tie the lamps, equipment and local
sound to operation. Avoid new actors. Show brief ground scuffs and battle approach effects only
to directly witnessing participants. Ordinary travel needs direct sight of the rider and both
ends of the step. The view drops temporary marks when sight or the viewer changes. Keep these
effects out of game state, saves and movement rules.

### ADR-647: LOD targets for future models (2026-12-19)
**Status**: proposed, triangle shares superseded by ADR-836. Extends ADR-643 and ADR-644. Implementation paused.

The [survey](../../docs/papers/geometry-2026-12-19.md) found that nature obstacles and scenery
retain nearly all their geometry at travel zoom. Record [screen-size LOD targets](../../docs/technical/geometry.md#lod-targets-for-future-models)
for future briefs. Let each family preserve its identifying features and judge savings on submitted
geometry in matched scenes. Existing intake caps and renderer settings remain in force.

### ADR-648: Shared reference for map readability (2026-12-19)
**Status**: accepted for briefs. Partly supersedes ADR-644. Implementation paused.

Players see scenery and interactables together. Compare them at the same projected size in a
single 1440p view. Give interactables more visible detail so players can pick out destinations,
rewards and threats at travel zoom. The [authoring guide](../../docs/technical/geometry.md#authoring-limits)
sets the relative budget. The [optimization priorities](../../docs/technical/geometry.md#optimization-priorities)
guide future trials. The automated audit retains ADR-644's calibration.

### ADR-649: Scenery optimization pilots (2026-12-19)
**Status**: pilot implemented. Extends ADR-647 and ADR-648.
[Combined verification](../../docs/papers/geometry-rollout-2026-12-19.md) holds wider rollout
pending the fixed travel checkpoint, editor budget investigation and lower-end hardware review.

The [target review](../../docs/papers/geometry-targets-2026-12-19.md) shows that the proposed
switches leave many large landmarks at full detail. Use the existing pilot threshold as an
initial checkpoint and reserve the larger goal for the combined work. The
[plan](../../docs/technical/geometry-plan.md) tests level selection and spatial grouping separately
and together before changing assets. Compare frame cost and readability before wider adoption.

### ADR-650: Geometry comparison set (2026-12-19)
**Status**: accepted for measurement. Implements the first step of ADR-649.

Freeze the [three travel views](../../docs/papers/geometry-grove-2026-12-19.md) before tuning
the renderer. Count submitted triangles by surface and drawn instance. Keep recognition controls
and passes separate. Godot's raw primitive counter can omit repeated instances on surfaces with
imported LODs. Cross-check the selected indices against the intact scene, and use independent
launches for timing so screenshots and isolation work stay outside the samples.

### ADR-651: Adaptive scenery pilot (2026-12-19)
**Status**: accepted for eight source meshes under ADR-649 and ADR-650.

Lowering the bias alone removed visible branches and cutout cards. Use reviewed index buffers
on private copies of the original meshes, including matching shadow indices. Let Godot choose
levels for the existing fitted batches. Keep close geometry, controls and unrelated meshes intact.
The [authoring procedure](../../docs/technical/geometry.md#map-pilot-levels) and
[measurements](../../docs/papers/geometry-lod-2026-12-19.md) cover the limits of this pilot.

### ADR-654: Adventure camera and capture (2026-12-19)
**Status**: implemented.

Keep the strategic camera's zoom stops and tilt. Integrate motion in elapsed time, damp the zoom
towards accumulated wheel input and limit height correction to explored ground. Project the visible
selected rider into tree shaders. Fade overlapping foreground fragments with a feathered cutout so
shared scenery batches, nearby crowns, shadow silhouettes and the playable grid stay intact.

Keep [capture controls](../../docs/design/presentation.md#camera-and-ui) local to the view. Hide
annotations and block map commands while preserving fog and turn timing. Scope bookmarks to the
viewer, map level and open session. Only the optional cinematic lens uses depth of field, at 0.0525
strength, half the reviewed example. The Graphics preference lives in local interface settings.

### ADR-656: Scenery region sizes and live instances (2026-12-19)
**Status**: implemented for the spatial pilot under ADR-649. Superseded in part by ADR-846 for four wetland obstacles, ADR-848 for close living trees, ADR-850 for scenery ruins and craters, ADR-851 for resource piles and chests, ADR-856 for sites and artifacts and ADR-857 for close dead trees.

Keep 32 × 32 tile groups for fitted map meshes. In the [four-way comparison](../../docs/papers/geometry-regions-2026-12-19.md),
smaller groups increased draw counts for little GPU benefit. Even a targeted split lost frame time in
five of six paired runs. Keep 16 and 8 available for debug comparisons. Test larger maps before rollout.

Fit the bounds and LOD bias to live instances only. Hide an empty batch and skip its buffer upload.
When a fitted batch has holes, pack live transforms and colours in the upload while retaining stable
logical slots for subsequent edits, layer changes and reveals. Leave ground cover and effects alone.

### ADR-658: Hysteresis for scenery batches (2026-12-19)
**Status**: implemented for the eight pilot meshes from ADR-651.

Remember one level per fitted batch. Use the [screen-space bands](../../docs/technical/geometry.md#lod-targets-for-future-models)
on its calibrated projected side. Restart after a refit, visibility change or frustum exit. Coalesce
camera and viewport changes, and steer Godot's existing index selection through local bias.
This keeps a single draw per surface and avoids uploading transforms during zoom. Retain the
group sizes from ADR-656 and test actual index counts in both map projections.

Keep Tumble Snare's first reduction conservative. The [matched transition captures](../../docs/papers/geometry-hysteresis-2026-12-19.md)
found a detached stem beyond the close-up limit. Retaining 114 more triangles in LOD1 corrected
it. Leave the source model, full-detail geometry and second reduction unchanged.

### ADR-663: Map rendering and editor refresh costs (2026-12-19)
**Status**: implemented. Extends ADR-530, ADR-621 and ADR-660.

Use a rigid surface per placeholder figure, with paint roles and selection on the instance.
Keep the root transform for movement and attacks. Group merlons by wall section so damage
still removes the right pieces. Give short plants their own shadowless batches. Allow a grass
chunk's nearest corner to flatten before the centre enters the visibility fade.

Sample a shared 256 KiB noise lattice for ground variation. Retain the unwrapped grass placement
field and stochastic material offsets. Low skips decorative patterns, cover and shingle.
The screen texture contains only opaque geometry. Share the colour table and distance calculation
with transparent map materials, keeping fog of war, navigation and HUD colours independent.
Lit surfaces apply the grade to their base and add haze through emission before blending.

Use incremental minimap events. Compute one overlay at a time on a detached snapshot and discard
obsolete results. During a template drag redraw the graph immediately and defer auxiliary panels
until release. Superseding a preview cancels its generation at stage boundaries. Retain the run
number check for results already in transit.

### ADR-665: Ground cover density and canopy overdraw (2026-12-19)
**Status**: implemented. Extends ADR-625 and ADR-658.

Limit density scaling to decorative grass, bramble runners and daisies. Use projected size at
the level plane so a pan does not reshuffle patches. Keep each root's rank stable, keep a
sorted buffer per batch and vary only the visible prefix on zoom. Hide empty batches and
leave ground shading, placement, occupancy and visibility rules intact.

Retain the original Spruce Bowl cards. Trimming transparent margins saved potential fragment
work but missed the silhouette tolerance and gave no consistent GPU win. Keep both
[experiments](../../docs/papers/geometry-cover-2026-12-19.md) separate from the obstacle
and scenery travel checkpoint.

### ADR-668: Offline scenery index order (2026-12-19)
**Status**: implemented. Extends ADR-651 and ADR-664.

Reorder opaque reduced triangles offline where both vertex cache estimates improve materially.
Keep each surface's oriented triangles, thresholds, original packed attributes, full detail and
material boundaries. Check the main and shadow resources independently against both texture tiers.

Use the [selective order](../../docs/papers/geometry-order-2026-12-19.md) on four obstacles and
the large boulder. It retains most of the modeled shadow benefit at a smaller storage cost than
the wider trial. Frame times were effectively unchanged. Leave vertex welding and shared fetch
remapping in the offline analysis until a full-stream implementation shows a measured benefit.

### ADR-672: Resolution-based UI scales and window bounds (2026-12-20)
**Status**: scale choices superseded by ADR-794. Window bounds and HUD fitting remain in effect.

Constrain windowed apps to 720–2560 vertical pixels. Do not resize native fullscreen, where the monitor mode may be outside those bounds.
Offer 100 % at 720p, 150 % at 1080p and 200 % at 1440p, with smaller options retained at taller heights. Normalize legacy editor
preferences to the shared 100/150/200 % choices. A saved preference above the current height's limit remains saved while its effective
scale temporarily falls to the largest available choice; growing the window restores the preference. Keep the game's separate width-fit
cap for the 960 × 540 HUD safety area.

### ADR-673: Scenery texture mips follow the reviewed geometry LOD (2026-12-20)
**Status**: geometry retained, sampling superseded by ADR-750. Extends ADR-651 and ADR-658.

Use the existing scenery batch's projected-size selection for both reduced geometry and texture
sampling. The full, medium and low levels cap the largest sampled texture side at 1024, 512 and
256 px, respectively; do not make duplicate texture copies or alter shared source materials.
Apply the cap to albedo, normal and roughness maps, respecting each map's own dimensions and
retaining sources smaller than the selected cap. A saved Scenery detail distance preference
scales the same projection measure: High 1.35×, Medium 1× (the existing thresholds), Low 0.75×.
This changes selected mips, not texture residency; the separate graphics quality setting still
chooses the model texture set when a game starts or loads. Inspect slow zooms and representative
hardware before expanding the reviewed geometry pilot.

### ADR-682: Protect projected outlines and cull hidden editor geometry (2026-12-20)
**Status**: limited to the reviewed pilot and editor. Extends ADR-651, ADR-668, ADR-670 and ADR-673.

Uniformly simplifying opaque surfaces erased thin details in the fixed comparison views.
Lock projected outlines and holes from multiple directions before reducing those surfaces.
Keep the imported filter on static cutouts, original canopy cards, full-detail vertices and
the fixed comparison set. Review the new reduced silhouettes separately while checking the
same full-detail coverage. Meeting the triangle target alone does not authorize expansion.

The integrated GPU spends much of the editor frame drawing objects outside the visible map
and shading ground behind docks. Limit submissions with conservative local bounds and use
the opaque interiors of editor panels to reject hidden fragments. Keep the gameplay camera,
editor picking coordinates, resolution and performance budgets unchanged. See the
[measurements](../../docs/papers/geometry-outlines-2026-12-20.md).

### ADR-703: Adventure map shadow culling (2026-12-20)

**Status**: implemented. Extends ADR-022, ADR-588 and ADR-656.

The owner chose a 7–28 m play camera starting at 15 m. Close to the ground, one tree can
keep a whole grove in several shadow cascades. Keep the logical regions and draw only copies
whose wind-expanded bounds or cast shadows can reach the view. Partition crowded tree draws
at close range. The extra draws buy little at travel zoom. Coarse shadow meshes lightened the
canopy in a matched view, so keep the original meshes and sun settings. See the
[spatial groups](../../docs/technical/geometry.md#spatial-groups) for the rendering rules.

### ADR-705: Adventure map performance by hardware (2026-12-20)
**Status**: implemented. Extends ADR-472, ADR-530, ADR-590 and ADR-649. ADR-713 supersedes the editor painting requirement for LOD rollout. ADR-728 supersedes the integrated FPS target.

The owner chose 30 FPS on Low for the Zen 4 integrated Radeon and at least 120 FPS on High for
the RX 7900 XT. Use the [game timing profiles](../../docs/technical/development.md#game-timing)
for the large-map rollout checks. Keep the general probe and the loading, handover and resource
limits. A window that shrinks to the desktop can mask a miss, so fix the output size for both profiles.

The integrated GPU spent most of the opening frame shading terrain. Compile the two ground paths
separately and reduce repeated samples on [Low](../../docs/design/presentation.md) while retaining
the preset's resolution and height blending across different terrains. Keep the full pattern on
Medium, High and the editor.

The owner excludes low-end hardware from editor support. Keep the two existing texture sets
as High and Medium. Require both to meet the [editor target](../../docs/technical/development.md#editor-timing)
of 120 FPS on the RX 7900 XT. The editor draws the entire map and has different hardware
requirements from play. Integrated editor timings are diagnostic only.
Use optimized C# for the editor stroke. The [measurements](../../docs/papers/geometry-performance-2026-12-20.md#hardware-targets)
include the initial press. Keep terrain chunks parallel and finish the shared corner calculation
before dispatching the chunks. Scheduling more workers while readers waited for the same
height cache could stall a single brush press for over a second.

### ADR-706: Tree trunk shadow detail (2026-12-20)
**Status**: implemented. Extends ADR-703.

The owner asked to reduce shadow geometry at travel and overview zoom. At those distances
most trees in the landscape fixtures still cast visible shadows. Splitting groups further
adds many draws for little gain, and simplifying the leaf cards lightens the canopy. Use
the imported lower-detail trunk and branch indices only in the shadow pass. Keep the leaf
surface and the camera-facing tree intact. The [tree shadow rules](../../docs/technical/geometry.md#tree-shadows)
cover the zoom thresholds, fallback and comparison control.

### ADR-709: Adaptive tree shadow batches (2026-12-20)
**Status**: implemented. Extends ADR-703 and ADR-706. Split threshold superseded by ADR-715.

The owner chose adaptive shadow batching to preserve canopy detail. One nearby tree can
pull a grove into two sun cascades. Individual draws avoid that overlap at a steep cost
in draw calls. Allow one extra shadow draw where enough trees clear the last split
together. Retain all visible instances and leaf cards. See the [tree shadow rules](../../docs/technical/geometry.md#tree-shadows)
and [measurements](../../docs/papers/geometry-shadow-culling-2026-12-20.md#adaptive-tree-shadow-batches).

### ADR-711: Screen-space leaf shadow detail (2026-12-20)
**Status**: implemented. Extends ADR-706 and ADR-709.

Flattening every leaf card changed fine shadows in dense crowns. The owner chose to
simplify only bends that project below half a pixel, preserving every card and its
alpha texture. Use the existing shadow batches and keep full detail at close zoom
and in cinematic views. See the [tree shadow rules](../../docs/technical/geometry.md#tree-shadows).

### ADR-713: Editor painting target and catalog LODs (2026-12-20)
**Status**: implemented. Supersedes the editor FPS gate in ADR-705. Extends ADR-651 and ADR-673.

The owner kept the 120 FPS editor target on the RX 7900 XT and made it advisory for LOD rollout.
Keep measuring both editor tiers and require valid samples, opening, validation, resource and game
checks. The [editor timing probe](../../docs/technical/development.md#editor-timing) retains strict
standalone checks. Extend the [map levels](../../docs/technical/geometry.md#map-pilot-levels) to
obstacles first and then scenery. Protect thin surfaces even when only texture detail can change.

### ADR-715: Tree shadow cost and wind bounds (2026-12-20)
**Status**: implemented. Supersedes the split threshold in ADR-709 and extends ADR-711.

Trees vary in cost across species and zoom levels. The owner chose to weigh the triangles
that can skip a cascade against the extra draws. Use tighter bounds for the shadow draws
that still include the full gust and rider motion. Keep the original bounds for visible
trees, close zoom and cinematics. See the [tree shadow rules](../../docs/technical/geometry.md#tree-shadows).

### ADR-716: Map shadow shaders, receivers and static cache (2026-12-20)
**Status**: implemented, cache prototype. Extends ADR-488, ADR-703 and ADR-715.

The owner asked to reduce repeated shading and shadow work. Use dedicated materials on
the shadow-only tree meshes, share a cloud field over terrain and water and reject
off-screen casters only when known terrain rules out every receiver. Separate static
and moving depth in an isolated prototype so invalidation and overlap can be tested
before changing the game's sun cascades. See the [map shadow rules](../../docs/technical/geometry.md#shadow-shaders-and-clouds).

### ADR-717: Living ground cover and regional plants (2026-12-20)
**Status**: implemented. Extends ADR-554, ADR-625 and ADR-645.

The owner asked to complete environmental motion and fill the remaining regional plant gaps.
Reuse existing scatter positions and the projected density rule for six small shared meshes.
Keep motion in the renderer so camera, visibility and quality changes leave the simulation
and saved maps alone. Batch the rare airborne details by clutter chunk and filter them by
current sight. See [ground cover](../../docs/design/ground-cover-plan.md#6-environmental-motion)
and [regional coverage](../../docs/content/environment-gaps.md).

### ADR-718: Static depth replay in map cascades (2026-12-20)
**Status**: default superseded by ADR-730. Extends ADR-716.

The owner asked to measure static shadow caching in the game at travel and overview
zoom while preserving visual quality. Replay static scenery depth in the sun's existing
cascades so dynamic shadows, receivers and soft filtering still use the same depth test.
Keep native casting as the default while replay has measurable edge differences.
See the [static shadow cache](../../docs/technical/geometry.md#static-shadow-cache).

### ADR-719: Map lighting history and occlusion (2026-12-20)
**Status**: implemented. Extends ADR-488, ADR-530, ADR-621 and ADR-716.

The owner asked to ground scenery and small objects, avoid drawing hidden geometry
and reuse lighting during camera movement. Use GTAO and sun contact shadows on the
High adventure map. Reproject one lighting sample and accumulate low mist separately,
discarding history across players and camera cuts. Preserve the shared cloud field.
Use Godot's hierarchical depth test with explored hill faces and opaque building
faces that survive every detail level. See the [map lighting rules](../../docs/technical/geometry.md#map-lighting-and-occlusion).

### ADR-720: Adaptive vegetation and pickups (2026-12-20)
**Status**: implemented. Extends ADR-673, ADR-706 and ADR-713.

The owner asked to extend adaptive detail to living trees, deadwood and shrubs, then resource
piles, chests and pickups. Reuse the scenery distance setting and projected-size bands.
Retain leaf cards and independent tree shadow cuts to protect canopy gaps and the existing
depth pass. Fit reviewed pickups to their live instances and allow for vertex motion. Keep
procedural effects and transparent surfaces intact. Compare repeated models by instance
because the Godot 4.8 primitive counter can omit copies of surfaces with LODs.
See the [map detail rules](../../docs/technical/geometry.md#map-pilot-levels) and
[rendered comparison](../../docs/papers/geometry-woodland-2026-12-20.md).

### ADR-721: Adaptive detail for the remaining map models (2026-12-20)
**Status**: implemented. Extends ADR-673 and ADR-720.

The owner asked for smooth geometry switches and three texture sampling limits across the
remaining map models. Share the projected-size bands and retain their history through edits to
the same group. Protect camera-facing guard contours, moving machinery and entrance lights.
Keep smoke and heat separate so fitted bounds cannot clip the effect or change fog handling.
The [map detail rules](../../docs/technical/geometry.md#map-pilot-levels) apply to the baked
cover pack independently of density. See the [camera checks](../../docs/papers/geometry-interactive-2026-12-20.md).

### ADR-722: Editor video memory budget (2026-12-20)
**Status**: superseded by ADR-724. Supersedes only the editor video memory limit in ADR-563.

The owner raised the editor limit to 3.5 GB to accommodate the full map with adaptive models.
Keep the existing probe units and enforce the limit for both supported texture sets, including
during LOD rollout. Gameplay budgets and the advisory painting target remain unchanged.
See [editor timing](../../docs/technical/development.md#editor-timing).

### ADR-723: Adventure map antialiasing (2026-12-20)
**Status**: implemented. Extends ADR-716 and ADR-719.

The owner asked for temporal and specular filtering, stable leaf coverage and better
occlusion during pans. On High, use Forward+ motion vectors with native-resolution
temporal AA. Restore local contrast after accumulation to keep distant crowns and grass
readable. Draw the HUD afterwards and isolate history by viewer.
Use one set of measured alpha scales for visible and shadow foliage. Keep the existing
normal variance filter and adjust its strength on the map. See the
[rendering rules](../../docs/technical/geometry.md#adventure-map-antialiasing).

### ADR-724: Preset video memory budgets (2026-12-20)
**Status**: superseded by ADR-748. Supersedes ADR-722 and the game video memory limit in ADR-554.

After the dense map checks, the owner requested 900 MB for Low gameplay, 1.9 GB for Medium,
3.7 GB for High and 5.5 GB for both editor presets. Use the active graphics setting for the
[game probe](../../docs/technical/development.md#game-timing) so custom runs get the same allowance
as matching hardware profiles. Keep the existing probe units. The
[editor probe](../../docs/technical/development.md#editor-timing)
still enforces memory during LOD rollout. All frame rate and handover targets stay unchanged.

### ADR-725: Map lighting and adaptive rendering (2026-12-20)
**Status**: implemented. Extends ADR-530, ADR-605 and ADR-723.

The owner asked for terrain contact blending, indirect lighting, adaptive particles and dynamic
resolution with FSR2. Generated maps and editor strokes need lighting that follows the current
terrain. Reuse the ground samples for contact shading and gather diffuse return from explored
terrain into a small probe grid. Keep the HUD and gameplay effects independent of GPU pressure.
Offer FSR2 explicitly because its reconstruction and memory cost vary across adapters. Preserve
the graphics preset in cinematic views and other scenes. See the [rendering rules](../../docs/technical/geometry.md#map-lighting-and-adaptive-rendering).

### ADR-726: Integrated graphics benchmark (2026-12-20)
**Status**: superseded by ADR-728. Extends ADR-705 and ADR-725.

The owner selected 1440 × 900 output at 30 FPS for integrated graphics. Measure the
[game profile](../../docs/technical/development.md#game-timing) at minimum, default and
maximum zoom. Report the internal scale separately so adaptive resolution remains visible
in comparisons. Keep the desktop profile and players' display settings unchanged.

### ADR-727: Conifer canopies, moving guards and thin scenery (2026-12-20)
**Status**: implemented. Extends ADR-711, ADR-713, ADR-720 and ADR-721.

Repeated conifers still submitted nearly every needle card. Allow visible card reductions on
the three [reviewed species](../../docs/papers/geometry-refinements-2026-12-20.md) at the two
existing switches. Keep full-detail cards, texture coverage, the original spruce bowl pilot
and independent shadow displacement limits. Require matched canopy masks and fewer measured
card samples before extending this exception.

Guard paint carries motion weights. Include those weights and displaced poses in the reduction
checks. Protect narrow gaps and thin stems by pinning triangles near silhouette failures.
Keep the finer mesh when the live camera exposes a gap, even if the offline checks passed.

### ADR-728: Integrated graphics at 720p (2026-12-20)
**Status**: implemented. ADR-748 replaces the FPS and routine sampling requirements. Supersedes ADR-726 and the integrated FPS target in ADR-705.

After the [forest measurements](../../docs/papers/integrated-900p-2026-12-20.md), the owner chose
20 FPS at 1280 × 720 output on Low for the [integrated GPU benchmark](../../docs/technical/development.md#game-timing).
Retain all three zooms and report the internal 3D scale. Keep player settings, the desktop
profile and the separate revealed stress test. The benchmark sets a minimum, leaving faster
frames uncapped.

### ADR-729: Low forest and map edge rendering (2026-12-20)
**Status**: implemented. Extends ADR-703, ADR-706 and ADR-728.

The [revealed forest](../../docs/papers/integrated-720p-2026-12-20.md#revealed-forest) is GPU
bound even at Low's minimum scale. The owner requested separate tree visibility for camera
and sun, front-to-back drawing, cached fog detail and shared tree wind. Keep the current
geometry, motion, exploration rules and resolution. Limit the changes to Low gameplay
and compare [identical views](../../docs/technical/geometry.md#low-forest-rendering) at
all three zooms.

### ADR-730: Automatic static shadow caching (2026-12-20)
**Status**: default superseded by ADR-750. Supersedes the opt-in default of ADR-718.

The [settlement comparison](../../docs/papers/map-surfaces-2026-12-20.md) showed lower
GPU times at both distances. Limit automatic replay to repeated, high-triangle stationary
geometry. Keep native casting during edits, camera churn and preparation. Share the same
depth row across translations of an identical basis. Keep native and expanded comparison
modes because fine shadow edges differ and the forest gains little.

### ADR-731: Terrain neighbourhoods and water chunks (2026-12-20)
**Status**: implemented. Extends ADR-478 and ADR-533.

Bake terrain IDs and shoreline membership per tile. Preserve live blending, relief and
lighting and the editor's ghost layer. The flat water shader uses world coordinates,
so equal spans of covered cells can share triangles. Split those rectangles at chunk
boundaries to keep painting and culling local. Keep the apron independently visible.
See the [surface checks](../../docs/papers/map-surfaces-2026-12-20.md).

### ADR-732: Desert plants and heavy guards (2026-12-21)
**Status**: implemented. Extends ADR-727.

Keep a passing middle reduction while independently retrying the far mesh against both
references. Accept a heavier middle mesh where moving guard outlines need it. Preserve
agave leaf seams and check colour inside the silhouette because an outline test missed
yellow patches. See the [18 comparisons](../../docs/papers/map-detail-2026-12-21.md).

### ADR-733: Scenery visibility and cached roof shadows (2026-12-21)
**Status**: implemented. Extends ADR-729 and ADR-730.

Cull bounded single copies with the same conservative shadow test as repeated scenery.
Order trees independently of their shadow casters at four-cascade travel and overview
zoom. The [forest and settlement checks](../../docs/papers/map-detail-2026-12-21.md)
support fewer submitted primitives and a shorter cache delay. Reconstruct roof slopes
inside each tile while rejecting depth discontinuities at eaves.

### ADR-734: Live terrain materials (2026-12-21)
**Status**: implemented. Extends ADR-731.

Keep full material baking in an offline probe. The [three fixtures](../../docs/papers/map-detail-2026-12-21.md#terrain-materials)
show a GPU saving, but the textures alone exceed High memory limits on large maps at
64 texels per tile. The bake also loses close detail and captures time-dependent shading.
Keep the live shader in both game and editor.

### ADR-735: Paired geometry for static models (2026-12-21)
**Status**: reduction requirement superseded by ADR-752. Extends ADR-732.

Retry middle and far cuts independently on static surfaces. Require a decreasing
total at each switch across the mesh, allowing protected surfaces to stay intact.
The [rendered checks](../../docs/papers/geometry-pairs-2026-12-21.md) caught small
disconnected features that passed the offline masks. Store their projected positions
with the reduction settings so rebuilds protect the same regions. Keep native vertex
streams, texture caps, shadow correspondence and switching thresholds.

### ADR-748: Preset memory and dense forest performance targets (2026-12-22)

**Status**: implemented. Supersedes ADR-724 and the timing and sampling targets in ADR-705,
ADR-713 and ADR-728 where specified below.

The owner assigned separate video memory allowances to each game and editor preset to leave room for
higher detail. Keep the existing probe units and reserve Ultra in the [targets](../../docs/technical/performance.md#game-timing)
until the game supports it. Use the loaded editor texture set and require 90 FPS painting on RX hardware.
Keep the rollout exception for painting and enforce resource limits throughout.

Reduce routine integrated GPU work to two Low smoke scenarios, one normal travel run (6 FPS)
and one revealed forest sample (4 FPS). The forest stresses canopy coverage beyond normal play.
Preserve the extended probes for diagnosis and the desktop rollout checks. These are acceptance
thresholds and leave player frame caps unchanged.

### ADR-750: Native map sampling and shadows with preset scene budgets (2026-12-22)

**Status**: implemented. Extends ADR-748. Supersedes the scene memory allowance in ADR-308 and
ADR-558, the Medium texture choice in ADR-552, the mip limits in ADR-673, ADR-720 and ADR-721,
and the automatic cache default in ADR-730.

The owner prioritised image quality under the new budgets. The [sampling experiment](../../docs/papers/geometry-residency-2026-12-20.md)
found no residency savings from geometry-dependent mip limits. Let the renderer filter the loaded
textures while keeping geometry selection, cutout coverage and seasonal finishes. Medium uses full
textures in both apps. The editor stores its budget separately and reads older size preferences.
Use the active game preset for scene checks and automatic town retention. Keep native shadows by
default because [cached settlement shadows](../../docs/papers/map-detail-2026-12-21.md) changed
fine edges for a small measured saving. Preserve replay for controlled comparisons.

See the [rendering rules](../../docs/technical/geometry.md#map-pilot-levels) and
[performance targets](../../docs/technical/performance.md#game-timing).

### ADR-752: Integrated map resolution and optional geometry reductions (2026-12-22)

**Status**: implemented. Extends ADR-725 and ADR-748. Supersedes the mandatory reductions in ADR-735.

Integrated Auto can spend the normal play frame budget on a sharper map. Start at native
resolution, keep a fallback for sustained pressure and preserve explicit scaling preferences.
The [matched measurements](../../docs/papers/integrated-map-detail-2026-12-22.md) left room
above both integrated targets. Static geometry switches that save very few triangles can
duplicate almost the entire index buffer. Allow shared geometry across bands while retaining
the [switch distances and silhouette review](../../docs/technical/geometry.md#lod-targets-for-future-models).
Keep intermediate geometry where the direct transition fails review.

### ADR-763: Reviewed geometry exceptions for adventure interactables (2026-12-22)

**Status**: implemented. Extends ADR-643 and ADR-648.

The owner retained the geometry caps and triangle-area threshold after the
[intake comparison](../../docs/papers/geometry-intake-2026-12-22.md). Allow
[reviewed exceptions](../../docs/technical/geometry.md#reviewed-interactable-exceptions)
for visually important interactables. Bind each to the reviewed model and keep its
unadjusted overage visible so permission cannot silently transfer to a replacement.
The [mercury flask](../../docs/papers/mercury-flask-2026-12-22.md) tests the benefit
of a distinctive silhouette and the cost of repeating an object many times.

### ADR-774: Adventure model budgets by occupied cells (2026-12-26)

**Status**: planning trial. Complements ADR-643, ADR-648 and ADR-763.

Occupied cells give artists a starting budget before a model has a final silhouette.
The owner wants the numbers tuned against the library while retaining the current pass/fail checks.
Compare [footprint, role and height](../../docs/technical/geometry.md#cell-budget-trial) independently
of projected size. Keep the [comparison](../../docs/papers/geometry-cell-trial.md) separate from
the immutable overage inventory and model approvals. No model changes follow from the trial alone.

### ADR-776: Editor frame rates during painting and animated standby (2026-12-26)

**Status**: implemented. Supersedes the editor frame rate targets in ADR-278 and ADR-748. Extends ADR-713.

The owner set separate targets for the cost of terrain edits and continuous map animation.
Use 30 FPS while painting and 90 FPS in standby when animation is running in both
[editor timing profiles](../../docs/technical/performance.md#editor-timing).
Enforce the means in standalone runs and report slow rates as advisory during LOD rollout.
Keep valid measurements, opening, validation and resource checks mandatory. Leave frame
pacing, editor hardware support and game performance targets unchanged.

### ADR-794: Shared 125 percent UI scale at 1600 × 900 (2026-12-27)

**Status**: implemented

Supersedes the choices and normalization in ADR-672. At 1600 × 900, scaling by 125 % preserves the same
1280 × 720 layout as 1080p at 150 % and 1440p at 200 %. Offer 125 % in both apps when both dimensions
meet the threshold. Include it when normalizing preferences and preserve the saved choice across resizes.
Keep the other thresholds, window bounds and HUD fitting rules.

### ADR-836: Adventure map triangle targets per LOD step (2026-12-29)

**Status**: accepted for authoring and review

Supersedes the triangle shares in ADR-647. Dense adventure scenes show modest savings
at both switches, especially for trees. The owner chose a 40% reduction from each
preceding level as the current [authoring target](../../docs/technical/geometry.md#lod-targets-for-future-models).
Apply it to the whole model. Preserve the existing screen-size bands, silhouette checks,
intake caps and shared geometry allowed by ADR-752.

### ADR-837: Reviewed leaf card reductions for living trees (2026-12-29)

**Status**: implemented. Supersedes the living-tree foliage restrictions of ADR-720 and ADR-727.

Most of the geometry in dense crowns is foliage. The owner approved the three-level tree
comparison against ADR-836. Allow [reviewed canopy reductions](../../docs/technical/geometry.md#regenerate-the-catalog-buffers)
on the 49 selected species. Keep the other four on their existing cuts. Protect exposed
branches and cards when live zooms reveal holes, even if a model then misses its triangle
target. Preserve the independent shadow selection and camera bands. Shrubs remain a separate trial.

### ADR-838: Paired shrub branch and foliage levels (2026-12-29)

**Status**: implemented. Supersedes the shrub foliage restriction of ADR-720.

The owner approved all 12 shrubs against the whole-model targets in ADR-836. Branch
reductions alone leave most of the cost in the leaves. Extend ADR-837 to shrubs with
[independent branch and card choices](../../docs/technical/geometry.md#regenerate-the-catalog-buffers)
at each reduced level. Keep extra geometry where the silhouette would break at a switch.
Preserve the full mesh, materials, shadow selection and camera bands.

### ADR-839: Outline-preserving dead tree levels (2026-12-30)

**Status**: implemented. Extends ADR-720 and ADR-836.

The owner approved all 17 dead trees at the whole-model triangle targets. Independent
reductions lost exposed twigs and left gaps at travel zoom. Use [reviewed edge collapses](../../docs/technical/geometry.md#regenerate-the-catalog-buffers)
that preserve branch outlines and let the far level build on the middle level.
Keep the original vertices, bark finishes, fitted bounds and camera bands. Check the
import signature before replaying the passes and verify the matching depth geometry.

### ADR-840: Screened triangle budgets for adventure scenery (2026-12-30)

**Status**: implemented. Extends ADR-836 and ADR-839.

The owner approved the four shared rocks and extended the triangle targets to all
non-interactive adventure scenery. A fixed reduction on every surface can break
shorelines, expose gaps in foliage or erase a useful intermediate level. Apply
[screened reductions](../../docs/technical/geometry.md#regenerate-the-catalog-buffers)
across the whole model. Retain cheaper existing bands and keep detail where the
switch checks require it. Preserve LOD0, fitted bounds, finishes and camera settings.
Record enough information to reproduce the reviewed main and depth geometry.

### ADR-841: Reviewed reductions for adventure map interactables (2026-12-30)

**Status**: implemented. Extends ADR-836 and ADR-840.

Apply the approved [interactable reductions](../../docs/technical/geometry.md#regenerate-the-catalog-buffers)
to 310 of the 326 static adventure objects. Keep the existing cuts on the other 16.
Check the whole model against the triangle targets. An outline can pass even when
an emblem, inscription or fitting has disappeared. Preserve those details in the
reviewed cuts and retain cheaper existing levels. Keep the full mesh, the camera
switches, animations and material bindings intact. The skinned guard and mounted
hero previews are outside this decision.

### ADR-842: Adventure map detail bands for mounted heroes and skinned guards (2026-12-30)

**Status**: implemented, superseded in part by ADR-852 (hero meshes). Extends ADR-658 and ADR-836.

Use the [map detail selector](../../docs/technical/geometry.md#map-pilot-levels) and reviewed
triangle lists for both mounted hero shapes and every skinned adventure guard. Imported
guard levels could lose important features when forced, yet the 16-guard camera sample
stayed at full detail across the normal zoom range. Keep motion, player colours and
selection cues intact. Reuse the group fit for guards and update individual riders
during movement even when the camera is stationary. Leave battle assets and global
renderer thresholds unchanged.

### ADR-843: Cull the adventure map perimeter in independent cliff sections (2026-12-30)

**Status**: implemented

Keep the closed perimeter of ADR-613 and the terrain blend of ADR-630. A single
bounding box spans the entire map, so interior cameras submit the full rim. Give
the [cliff sections](../../docs/technical/geometry.md#outer-cliffs) separate bounds
without changing the original triangles. Compute normals before partitioning
and keep the same material instances, UV channels and shadow settings. Validate
corners, switches between map edge styles and replacement after terrain edits.

### ADR-846: Batch four wetland obstacles in smaller regions (2026-12-30)

**Status**: implemented

Use smaller [spatial groups](../../docs/technical/geometry.md#spatial-groups) for the four
wetland models that account for most of the excess geometry in dense swamp views.
At travel zoom on Eight Kingdoms these groups saved almost as many triangles as halving
the region width for every obstacle, with about a third of the extra draws. Retain the
existing fitted bounds, LOD thresholds, wind and shadow handling and the debug comparison.

### ADR-847: Lower the visible rise of impassable rock (2026-12-30)

**Status**: implemented

Revise the [visible relief](../../docs/design/presentation/art-direction.md) of ADR-478
to expose more of the map behind impassable ridges. Scale the rise from nearby shared
corners and the extra lift together so narrow walls and broad ridges both respond.
Deep in rock, estimate the foot from the generator's fallback ground and maximum climb.
Remove one radial segment from the projecting shelves of ADR-622 on impassable rock.
Use the same surface for display and picking, with conservative bounds for shadow tests.
Keep stored corners, passability, coastal lips and the perimeter of ADR-843 intact.

### ADR-848: Use smaller living tree regions only at close zoom (2026-12-30)

**Status**: implemented

Extend the close partition of ADR-703 to fit [living tree groups](../../docs/technical/geometry.md#spatial-groups)
before filtering by camera and light. In dense close views, smaller regions reduce excess
geometry at modest draw cost. At travel and overview distances, additional draws grow faster
than the savings justify. Switch at the existing close distance on all presets. Reuse the
same placement, wind and fog membership for both sizes. Keep the shadow-only copies needed
by Low and leave wetland obstacles and editor grouping independent.

### ADR-849: Simplify gentle adventure terrain without moving its edges (2026-12-30)

**Status**: implemented

Keep the 3 × 3 grid of ADR-430 and simplify the [visible ground](../../docs/technical/geometry.md#ground-terrain)
inside individual squares. In dense views the 10 mm limit saved about one in five ground
triangles without changing draw counts. A shared edge never moves, so adjacent chunks
can rebuild independently. Keep the original samples for placement, picking, ledges
and steep casters. Preserve full detail along paths, water and rock.

### ADR-850: Batch adventure ruins and craters in eight-tile regions (2026-12-30)

**Status**: implemented

Use smaller [spatial groups](../../docs/technical/geometry.md#spatial-groups) for scenery
ruins and craters. On Eight Kingdoms at travel zoom, this saved about 46,300 triangles
per view for 7.5 additional draws. Including craters cost roughly the same number of draws
as ruins alone. Keep the existing LOD thresholds, placements, shadows and debug overrides.

### ADR-851: Batch resource piles and treasure chests in eight-tile regions (2026-12-30)

**Status**: implemented

Use smaller [spatial groups](../../docs/technical/geometry.md#spatial-groups) for the
fitted resource piles and treasure chests of ADR-720. Sparse pickups in large regions
kept distant copies at high detail. The smaller groups saved about 75,800 visible
triangles per view for ten additional draws at travel zoom on Eight Kingdoms.
The raw shadow count increased, particularly at wide zoom. Check frame time separately.
Retain the editor override and the existing handling of effects and unreviewed meshes.

### ADR-853: Split ground cover into smaller groups only at close zoom (2026-12-30)

**Status**: implemented

Extend the close distance of ADR-848 to [ground cover](../../docs/technical/geometry.md#spatial-groups).
On Eight Kingdoms at 7 m, splitting the whole layer saved about 25,750 visible triangles
per view for six extra draws. At 28 m, the gain fell to about 3,100 for 47 extra draws.
Prepare both groups on chunk edits and switch their visibility on camera changes.
Keep the density rules of ADR-665 and the placement grid of ADR-625. The extra buffers
trade memory for avoiding regeneration on zoom.

### ADR-854: Draw roads and rivers in sixteen-tile sections (2026-12-30)

**Status**: implemented

Supersede the in-game section size of ADR-428.
Use smaller [drawing sections](../../docs/technical/geometry.md#spatial-groups) for
the strips of ADR-482 and ADR-598 so a visible bend submits less off-screen geometry.
In 16 travel views on Eight Kingdoms the trial saved about 30,600 triangles for
3.4 extra draws per view. Eight-tile sections saved another 11,000 for 11.1 more
draws, rising to 30.9 more draws at wide zoom. Keep the terrain grid and expand
its deferred builds and edit notifications to the corresponding strip sections.
Direct path edits already use strip coordinates.

### ADR-856: Group sites and artifacts in sixteen-tile regions (2026-12-30)

**Status**: implemented

Supersede the group sizes of ADR-437 and ADR-656 for fitted [sites and artifacts](../../docs/technical/geometry.md#spatial-groups)
in play. Smaller groups limit how often a nearby copy keeps distant copies at high detail.
At travel zoom on Eight Kingdoms the sixteen-tile trial saved about 2,380 visible
triangles per view with little change in draws. Eight-tile groups saved about 350 more.
Mines and towns showed no triangle reduction. Retain the editor override and the
existing treatment of moving effects. Check frame time separately.

### ADR-857: Group dead trees in eight-tile regions only at close zoom (2026-12-30)

**Status**: implemented

Extend the [close grouping](../../docs/technical/geometry.md#spatial-groups) of ADR-848 to
dead trees, superseding ADR-656 at close zoom. In 16 close views on Eight Kingdoms,
the eight-tile trial saved about 12,350 dead tree triangles for 1.3 additional draws per view.
At wide zoom it cost about 22 more draws and increased shadow submissions. Keep the
original wide groups and the dead trees' own shadow behavior at every distance.

### ADR-858: Show remembered fortifications on playable adventure towns (2026-12-30)

**Status**: implemented

Players need to recognize the same town from the road and inside its gates, and to read
the strength of its defences. Replace the courtyard progression of ADR-645 on the eight
playable exteriors with [four silhouettes](../../docs/design/presentation/art-direction.md#art-direction)
selected by the last observed fort level. Keep the existing footprint and ownership rules.
Use the same snapshot in the editor and over LAN. A scout must rediscover a hidden upgrade.

Reuse the town screen buildings at their original detail and reduce repeated small props
first. For these 32 assemblies, measure the [entire composition](../../docs/technical/geometry.md#adventure-town-assemblies)
against three quarters of its original study count. This supersedes the single exterior
budget of ADR-643 for those assemblies only. Keep the individual asset checks, projected
triangle review and existing single-model fallbacks. Check silhouettes and gates in play.

### ADR-859: Use earlier shadow cuts on screened adventure map objects (2026-12-30)

**Status**: implemented

The rock experiment showed that a separate caster can reuse a fitted instance
buffer. Extend this to [reviewed object transitions](../../docs/technical/geometry.md#object-shadow-detail)
where the sun sees a similar outline. Keep the camera geometry and depth mesh
paired. Test each band independently because branches that survive a camera
switch can lose their shape at low sun. This revises the dead tree shadow
choice in ADR-857 while keeping its close regions and the living tree path.

Across 48 dense views, fewer primitives reached the shadow passes with the
same number of shadow draws. Warmed timings on the RX 7900 XT showed no
consistent GPU gain. Keep the debug comparison for checking other adapters.

### ADR-860: Fit wide adventure shadows to the strategy camera (2026-12-30)

**Status**: implemented

The overhead view concentrates visible terrain around the last split, drawing
many objects into two shadow maps. Fit the [cascade coverage](../../docs/technical/geometry.md#adventure-shadow-coverage)
to that view. This supersedes the wide play range in ADR-593 and keeps the
other cameras, filtering, caster selection and atlas unchanged.

In the 28 m dense-map trial, shadow primitives fell 34.5% across 16 views.
Warmed viewport GPU time on an RX 7900 XT fell from 8.45 to 7.86 ms across
three positions. A single map was slower than four fitted cascades. Rejecting
more distant casters saved only another 0.02 ms before the CPU cost of tracking
them during movement, so retain the existing visibility rules.

### ADR-861: Specialise opaque adventure scenery shaders (2026-12-30)

**Status**: implemented

Specialise static scenery at material creation so known opaque surfaces
can omit the texture alpha test. Share the surface code with the general
shader to keep seasonal and regional finishes consistent.

Native back-face culling filled gaps in low-sun branch shadows even when
primitive counts matched. Keep the fragment face test on one-sided surfaces.
At 24°, 32° and 55° the corrected variants preserved the reference shadow
masks on ordinary and mirrored pairs with and without snow. See
[opaque scenery surfaces](../../docs/technical/geometry.md#opaque-scenery-surfaces).

### ADR-862: Index shown scenery batches for camera updates (2026-12-30)

**Status**: implemented

Track shown scenery batches in a bit set per viewport. During a dense map pan,
only about a third of registered batches passed the existing visibility check.
Skip hidden slots before accessing the batch and keep the original traversal
order across visibility changes and slot reuse. Retain the viewport subscription
until its final participant leaves, even when every batch is hidden.

Use the existing visibility notifications. A camera-frustum test would exclude
off-screen casters that still affect the map. Keep their colour and shadow
histories independent under the [geometry rules](../../docs/technical/geometry.md#map-pilot-levels).
