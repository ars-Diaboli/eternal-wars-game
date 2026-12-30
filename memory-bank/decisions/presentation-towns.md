# Decisions: Presentation · towns

**Covers**: Presentation decisions for towns.

**Current rules**: [docs/design/presentation.md](../../docs/design/presentation.md), [docs/content/prompts/](../../docs/content/prompts/). The design and technical docs state the rules as they are now; the ADRs below are the reasons and the history. A later ADR can change an earlier one: check the status and the [index](README.md) before relying on one.

| ADR | Title | Status |
|---|---|---|
| [246](#adr-246-town-screen-overhaul-a-3d-town-scene-with-full-town-windows-planned-in-six-steps-owner-adr-050-adr-114-adr-223-2026-11-20) | Town screen overhaul: a 3D town scene with full town windows, planned in six steps (owner, ADR-050, ADR-114, ADR-223, 2026-11-20) | accepted |
| [292](#adr-292-town-screen-answers-the-proposals-no-creatures-or-hero-models-in-the-scene-art-after-the-key-paintings-town-14--town-23-owner-adr-246-2026-11-22) | Town screen answers: the proposals, no creatures or hero models in the scene, art after the key paintings (TOWN-14 … TOWN-23, owner, ADR-246, 2026-11-22) | accepted, superseded in part by ADR-844 |
| [294](#adr-294-town-screen-steps-0-and-1-the-shell-behind---town-screennew-havens-style-frame-two-font-pairings-nine-slice-frames-the-shared-widgets-the-heroes-swap-adr-246-adr-292-2026-11-22) | Town screen steps 0 and 1: the shell behind --town-screen=new, Haven's style frame, two font pairings, nine-slice frames, the shared widgets, the heroes' swap (ADR-246, ADR-292, 2026-11-22) | implemented |
| [296](#adr-296-town-screen-step-2-the-windows-over-the-key-painting-the-overview-and-plans-in-core-recruit-all-upgrade-all-dismissing-renaming-the-rumour-table-resource-for-resource-sending-to-an-ally-town-17-adr-246-adr-292-2026-11-22) | Town screen step 2: the windows over the key painting, the overview and plans in core, Recruit all, Upgrade all, dismissing, renaming, the rumour table, resource for resource, sending to an ally (TOWN-17, ADR-246, ADR-292, 2026-11-22) | implemented |
| [297](#adr-297-town-screen-step-3-task-1-the-3d-town-scene-behind-the-bars-plots-read-from-layout-scenes-greybox-blocks-hover-and-pick-adr-246-adr-292-2026-11-22) | Town screen step 3, task 1: the 3D town scene behind the bars, plots read from layout scenes, greybox blocks, hover and pick (ADR-246, ADR-292, 2026-11-22) | implemented |
| [300](#adr-300-town-screen-step-3-task-2-greybox-layouts-for-the-eight-towns-after-their-key-paintings-the-layout-check-in-the-game-the-towns-painting-as-the-sky-adr-246-adr-292-adr-297-2026-11-22) | Town screen step 3, task 2: greybox layouts for the eight towns after their key paintings, the layout check in the game, the town's painting as the sky (ADR-246, ADR-292, ADR-297, 2026-11-22) | implemented |
| [301](#adr-301-town-screen-step-3-task-3-plot-states-walls-as-the-siege-has-them-streets-by-the-town-hall-banners-and-the-garrison-heros-banner-town-15-town-19-town-22-adr-291-2026-11-22) | Town screen step 3, task 3: plot states, walls as the siege has them, streets by the town hall, banners and the garrison hero's banner (TOWN-15, TOWN-19, TOWN-22, ADR-291, 2026-11-22) | implemented, superseded in part by ADR-809, ADR-826 and ADR-844 |
| [302](#adr-302-town-screen-step-3-task-4-the-town-camera-turned-25-round-the-town-and-zoomed-in-two-steps-by-the-lens-easing-toward-a-building-behind-its-window-town-14-adr-292-2026-11-22) | Town screen step 3, task 4: the town camera, turned ±25° round the town and zoomed in two steps by the lens, easing toward a building behind its window (TOWN-14, ADR-292, 2026-11-22) | implemented |
| [304](#adr-304-town-screen-step-3-tasks-5-and-6-the-bronze-outline-picking-unused-land-the-ring-of-plots-show-in-town-and-the-construction-scene-town-14-town-15-adr-090-adr-292-2026-11-23) | Town screen step 3, tasks 5 and 6: the bronze outline, picking unused land, the ring of plots, "Show in town" and the construction scene (TOWN-14, TOWN-15, ADR-090, ADR-292, 2026-11-23) | implemented |
| [306](#adr-306-town-screen-step-3-task-7-the-fade-through-black-into-the-hero-shot-and-the-layout-loaded-ahead-town-23-adr-090-adr-292-2026-11-23) | Town screen step 3, task 7: the fade through black into the hero shot and the layout loaded ahead (TOWN-23, ADR-090, ADR-292, 2026-11-23) | implemented; partly superseded by ADR-558 |
| [308](#adr-308-town-screen-step-3-task-8-the-budget-overlay-the-town-scenes-budget-set-and-a-layouts-resources-let-go-town-23-adr-294-adr-306-2026-11-23) | Town screen step 3, task 8: the budget overlay, the town scene's budget set and a layout's resources let go (TOWN-23, ADR-294, ADR-306, 2026-11-23) | implemented, partly superseded by ADR-558 and ADR-828 |
| [481](#adr-481-the-taverns-portraits-and-the-picked-heros-sheet-the-hero-screens-formation-as-radio-buttons-owner-adr-296-adr-407-2026-12-05) | The tavern's portraits and the picked hero's sheet; the hero screen's formation as radio buttons (owner, ADR-296, ADR-407, 2026-12-05) | partly superseded by ADR-692 and ADR-784 |
| [497](#adr-497-towns-fill-their-7--7-footprint-a-cut-cornered-curtain-wall-a-set-back-gatehouse-a-citadel-a-landmark-per-faction-and-streets-drawn-at-93--so-no-piece-reaches-a-free-cell-owner-adr-492-2026-12-05) | Towns fill their 7 × 7 footprint: a cut-cornered curtain wall, a set-back gatehouse, a citadel, a landmark per faction and streets, drawn at 93 % so no piece reaches a free cell (owner, ADR-492, 2026-12-05) | implemented |
| [500](#adr-500-the-taverns-sheet-is-the-hero-screens-card-the-hero-as-hiring-brings-it-its-skills-as-tiles-its-spells-artifacts-and-army-owner-adr-481-2026-12-06) | The tavern's sheet is the hero screen's card: the hero as hiring brings it, its skills as tiles, its spells, artifacts and army (owner, ADR-481, 2026-12-06) | implemented |
| [504](#adr-504-the-town-screen-is-its-3d-scene-over-one-bottom-bar-of-icon-grids-the-emblem-the-heroes-buttons-the-armies-the-stacks-actions-the-windows-and-the-quick-recruitment-row-owner-adr-296-adr-407-2026-12-06) | The town screen is its 3D scene over one bottom bar of icon grids: the emblem, the heroes' buttons, the armies, the stacks' actions, the windows and the quick recruitment row (owner, ADR-296, ADR-407, 2026-12-06) | implemented |
| [508](#adr-508-the-taverns-card-has-no-portrait-no-morale-luck-or-scouting-and-no-bars-experience-mana-and-movement-as-stats-the-tiles-under-them-owner-adr-500-2026-12-06) | The tavern's card has no portrait, no morale, luck or scouting and no bars: experience, mana and movement as stats, the tiles under them (owner, ADR-500, 2026-12-06) | partly superseded by ADR-784 |
| [512](#adr-512-the-taverns-sheet-keeps-its-boxes-in-place-the-skills-beside-the-card-scrolling-up-and-down-under-them-the-army-under-it-the-artifacts-as-large-as-the-skills-scrolling-sideways-the-window-as-wide-as-its-content-owner-adr-508-2026-12-06) | The tavern's sheet keeps its boxes in place: the skills beside the card scrolling up and down, under them the army, under it the artifacts as large as the skills scrolling sideways; the window as wide as its content (owner, ADR-508, 2026-12-06) | partly superseded by ADR-784 |
| [516](#adr-516-the-recruitment-window-as-three-columns-the-towns-creatures-by-tier-the-picked-ones-card-with-recruit-and-recruit-all-and-its-portrait-large-on-its-factions-backdrop-owner-adr-296-2026-12-06) | The recruitment window as three columns: the town's creatures by tier, the picked one's card with Recruit and Recruit all, and its portrait large on its faction's backdrop (owner, ADR-296, 2026-12-06) | implemented |
| [545](#adr-545-the-town-screens-parts-take-the-towns-buildings-themselves-and-the-lists-wait-while-hidden-adr-308-adr-504-adr-521-2026-12-12) | The town screen's parts take the town's buildings themselves, and the lists wait while hidden (ADR-308, ADR-504, ADR-521, 2026-12-12) | implemented |
| [688](#adr-688-town-service-previews-2026-12-20) | Town service previews (2026-12-20) | implemented |
| [695](#adr-695-town-recruitment-and-bulk-action-buttons-2026-12-20) | Town recruitment and bulk action buttons (2026-12-20) | implemented |
| [784](#adr-784-keep-tavern-hiring-visible-at-720p-2026-12-27) | Keep Tavern hiring visible at 720p (2026-12-27) | implemented |
| [826](#adr-826-widen-the-far-side-of-the-town-and-scale-the-castle-to-its-streets-2026-12-28) | Widen the far side of the town and scale the castle to its streets (2026-12-28) | implemented |
| [827](#adr-827-layer-town-landscapes-around-the-playable-plots-2026-12-29) | Layer town landscapes around the playable plots (2026-12-29) | implemented |
| [828](#adr-828-grade-the-town-terrain-and-allow-32-million-triangles-per-town-2026-12-29) | Grade the town terrain and allow 3.2 million triangles per town (2026-12-29) | implemented, triangle limits superseded by ADR-829 |
| [829](#adr-829-allow-four-million-triangles-for-town-architecture-and-its-surroundings-2026-12-29) | Allow four million triangles for town architecture and its surroundings (2026-12-29) | implemented |
| [830](#adr-830-keep-scenery-out-of-3d-town-skies-and-reflections-2026-12-29) | Keep scenery out of 3D town skies and reflections (2026-12-29) | implemented |
| [832](#adr-832-anchor-town-atmosphere-to-the-landscape-2026-12-29) | Anchor town atmosphere to the landscape (2026-12-29) | implemented |
| [844](#adr-844-town-ownership-banners-on-the-fort-2026-12-30) | Town ownership banners on the fort (2026-12-30) | implemented |

### ADR-246: Town screen overhaul: a 3D town scene with full town windows, planned in six steps (owner, ADR-050, ADR-114, ADR-223, 2026-11-20)
**Status**: accepted (the direction and the plan); nothing built. Supersedes ADR-050's "the town screen is 2D, also in the 3D game"
once step 3 of the plan lands. Plan, study and questions: [town-screen-plan.md](../../docs/papers/town-screen-plan.md).

- **Owner**: the town screen is to be overhauled to the quality of a current commercial strategy game, its main screen a **3D town
  scene**, and in function on the level of HoMM3 with HotA and HoMM5: a main screen, a building tree, recruitment, the tavern, the
  marketplace, the blacksmith and the other town windows.
- **Shape**: a 3D diorama per playable faction with a **plot** per building and dwelling (a model per level), hovered and clicked to
  open the building's window; the HoMM bottom bar (garrison and visiting hero, seven slots each) kept; 2D windows over the scene
  (Hall, Recruitment, Mage guild, Tavern, Marketplace, Blacksmith, Fort, Caravan and the rest). Every action stays a command
  (ADR-036); the scene and windows only read state.
- **Order**: six steps, each leaving a working game: decisions and wireframes; the UI foundation (fonts, frames, shared widgets);
  the windows over a 2D main screen; the 3D scene in greybox for all eight playable towns; Haven and Inferno in full art (ADR-034);
  the other six; polish and the adopted extras.
- **Open**: TOWN-14 … TOWN-23 (camera, plots, a 2D fallback, new town mechanics, mood, growth in the scene, creatures and heroes in
  it, the art method, the arrival); the plan follows their proposals until answered. New rules among them (Recruit all, Upgrade all,
  trading any pair, …) each get their own ADR and tests.

### ADR-292: Town screen answers: the proposals, no creatures or hero models in the scene, art after the key paintings (TOWN-14 … TOWN-23, owner, ADR-246, 2026-11-22)
**Status**: accepted, superseded in part by ADR-844 (TOWN-22). The owner's answers in the [town screen plan](../../docs/papers/town-screen-plan.md#questions);
TOWN-15 is ADR-291. The plan's step-by-step implementation is in its [roadmap](../../docs/papers/town-screen-plan.md#implementation-plan).

- **The proposals** (TOWN-14, TOWN-16, TOWN-17, TOWN-18, TOWN-19, TOWN-23): a fixed hero shot turned ±25° and zoomed in two steps, the
  window opening at once; no 2D fallback, `TownPanel` kept in the harness; one lighting set per faction with a light week tint, no day
  cycle; walls by fort level and street filler by town hall level in three steps; a 0.5 s fade into the town.
- **TOWN-17 mechanics**: Recruit all, Upgrade all, tavern rumours, dismissing a stack and renaming a town now; any resource for any
  other at A's sell price over B's buy price; resources sent only between teammates; a goal building later (UI only); no selling of
  artifacts or creatures; spell research a candidate after step 6. Each is built as a core task of the plan's step 2 with its own ADR.
- **TOWN-20** (owner): no creatures idle at the dwellings; the scene has no creatures.
- **TOWN-22** (owner): no hero models in the scene; the garrison hero shows only as its banner on the keep.
- **TOWN-21** (owner): the proposal (a kit per faction, image-to-3D with clean-up for landmarks, Haven and Inferno first,
  `town-scene-prompts.md`), following the latest art direction: the key paintings and faction-art.md (ADR-284) and realistic, not
  cartoon (ADR-248). The style frame of step 0 is Haven's greybox lit after `key_haven-1`.

### ADR-294: Town screen steps 0 and 1: the shell behind --town-screen=new, Haven's style frame, two font pairings, nine-slice frames, the shared widgets, the heroes' swap (ADR-246, ADR-292, 2026-11-22)
**Status**: implemented; the font pairing waits for the owner's pick, the budget numbers for the reference PC and the Deck. The
[town screen plan](../../docs/papers/town-screen-plan.md#implementation-plan)'s steps 0 and 1.

- **Shell** (step 0): `TownScreenPanel` (`Hud/TownScreen/`) opens instead of `TownPanel` with `--town-screen=new` until step 2 ends:
  the top bar (crest, name, ◄ ►, faction, town hall, governor, quick buttons, ×), the faction's key painting as the main area
  (`textures/ui/backgrounds/towns/`) with the notices card, the bottom bar (crest, the two army bars with Swap, income, date), and one
  window at a time over the dimmed painting (Escape closes it, a second Escape leaves). The Hall shows building tiles, the
  recruitment window creature cards with the recruit dialog; the other windows are titled and empty, the marketplace and tavern
  windows open today's screens. Both screens are `ITownScreen`s for the adventure HUD; the town sections take an `ITownSectionHost`,
  so both screens hold them.
- **Style frame** (step 0): `scenes/towns/haven.tscn`, Haven blocked out in CSG after `key_haven-1` (lake left, castle on a rise right,
  the mage guild's orb as the focal point, the tavern in the low foreground, snowy mountains far back). First renderer settings:
  Forward+, no SDFGI or VoxelGI (sky ambient light, SSAO, glow), filmic tone mapping, depth fog with aerial perspective, one shadowed
  sun. The frame budget is still to be measured on the reference PC and the Deck. Smoke `town-style-frame-haven` (a scenario may run a
  scene: `Scene`).
- **Fonts**: two OFL pairings in `fonts/` with their licences: Cinzel with Alegreya Sans (the default) and Marcellus SC with Fira Sans
  (`--fonts=b`, smoke `game-fonts-b`), for the owner's pick. Body text 16 px, headings 22, titles 28 (`HeadingLabel`, `TitleLabel`);
  the editor's compact variant keeps Godot's font and its look.
- **Frames and theme**: `UiFrames` draws greybox textures in code (a window's nine-slice bevelled bronze frame with an inner accent line
  per faction, slots, check and radio marks, the slider's grabber) until the UI art exists; `UiTheme` styles tabs, check boxes, fields,
  scroll bars, sliders, lists, menus, tooltips, separators, progress bars and embedded windows. Every panel with an opaque background
  takes the window frame. `WindowFrame` is a titled frame with a "×".
- **Widgets**: `CostLabel` (the lack in red, the shortfall in the tooltip; `WithCost(…, treasury)` on today's building tree, dwellings,
  tavern, blacksmith; the marketplace's buy price); `SliderDialog` (− / +, Max at what the treasury pays, cost of one, total, the
  treasury after paying; recruiting and splitting use it); `ArmyBar` with `ArmyBarGroup` (drag moves, merges or swaps; Shift + drag
  splits; Ctrl + drag moves one; Alt + click spreads; double or right click opens the information; a click picks and a click moves for
  the keyboard and the controller; the upgrade badge; a hero's frame dragged to the other row) on the town, hero and exchange screens,
  which lose their "Split" and "Recruit to visiting hero" check boxes (recruits go to the garrison, or to the visiting hero when the
  garrison has no room; the caravan sends the whole picked stack); `CreatureCard`; `BuildingTile` with its state by frame and symbol;
  `FocusOrder`.
- **Rules**: `SwapTownHeroesCommand`: the garrison and visiting heroes change places, each with its own troops (the garrison hero leads
  the garrison out, the visitor's army becomes the garrison); it needs both heroes and troops in the garrison, and the heroes on the map
  stay as many. `StackSpread`: a stack shared evenly over its army's empty slots, the stack keeping what does not divide, run as the
  existing stack commands. `TownRules.CheckUpgradeLine` for the badge and the command alike; `BuildingStatus.Closed` and
  `BuildingTree.DwellingStatus` for a line the 7-of-9 rule closed for good. Tests: `TownScreenFoundationTests`; the record names
  `swapTownHeroes` (re-pinned; older saves load unchanged).
- **Keys**: `TownScreenKeys`, the plan's keys as input actions the game app adds to its input map (the harness falls back to the keys);
  each quick button's label and key show on the status bar.
- **Smokes**: `game-town-shell`, `game-town-armies`, `game-hero-armies`, `game-fonts-b`, `town-style-frame-haven`; `game-artifact-drag`'s
  drop points follow the taller army rows.

### ADR-296: Town screen step 2: the windows over the key painting, the overview and plans in core, Recruit all, Upgrade all, dismissing, renaming, the rumour table, resource for resource, sending to an ally (TOWN-17, ADR-246, ADR-292, 2026-11-22)
**Status**: implemented. The [town screen plan](../../docs/papers/town-screen-plan.md#implementation-plan)'s step 2; the TOWN-17 answers
(ADR-292: a, b, c, e, h, i, j now) as rules.

- **Read models** (core, tested): `TownOverview` (the daily income; each line's growth next Monday by part, base, fort, artifacts, growth
  building and Grail, adding up to what the dwelling gets before next week's event, which is drawn on Monday; built today; the governor and its discounts; each plot's
  state: not built, built today, built, closed, citizens' homes while the Capitol stands) and `TownPlans` (Recruit all's and Upgrade
  all's orders and totals), so the screen, the AI and the commands agree. `Town.LastBuiltPlot` names the plot built today.
- **Recruit all** (TOWN-17 a): line by line, top tier first, the most the treasury still pays of the best creature each dwelling sells
  (the upgraded one in an upgraded dwelling), into the garrison while it has room for it, else the visiting hero; a line without room or
  money is skipped. `RecruitManyCommand` carries the orders: each checked as `RecruitCommand` would on copies, all or nothing, paid in
  one sum, one `CreaturesRecruitedMany` event.
- **Upgrade all** (TOWN-17 b): every stack of both rows the town can upgrade, best first (tier, then the larger stack, the garrison
  before the hero), each while the treasury pays the whole stack; skipped stacks leave room for cheaper ones. `UpgradeAllCommand` runs the
  plan it computes itself; refused when the plan is empty.
- **Dismissing** (TOWN-17 i): `DismissStackCommand` for a stack of an own hero on the map (never its last) or an own garrison (may be
  emptied); nothing paid back; `StackDismissed`. **Renaming** (TOWN-17 j): `RenameTownCommand`, one line of 1 to 32 characters once
  trimmed; `TownRenamed`. Both live in saves and replays as commands.
- **Rumours** (TOWN-17 h): the table `src/Core/data/rumours.csv` for maps without their own (a map's rumours, ADR-257, still come first).
  A player's taverns tell one line a week, drawn from a source seeded by the game's seed, the player and the week, as the tavern's offers
  are (ADR-070), not from `GameState.Random` on Monday as the plan said: the same all week while what it names stays, given back by replays
  and saves without being stored, and older records' random draws unchanged. Lines may name the strongest, richest or most-towned player and an artifact lying on
  the map with its third of the land (or the depths); a line naming what the game has not got is not told.
- **Trading** (TOWN-17 c, e): `ExchangeResourcesCommand` gives B units for `ceil(B × buy(B) / sell(A))` units of A at the player's
  marketplace rate (or a map marketplace's), gold on neither side; `SendResourcesCommand` sends any resources to a teammate still in the
  game, from a player with a marketplace town. The AI does not use them yet.
- **Hall columns**: a `kind` column in `buildings.csv` (`core`, `military`, `magic`, `dwelling`, `unique`; `BuildingCatalog.KindOf`).
- **The screen**: `TownScreenPanel` is the game's only town screen and the launch option is gone; `TownPanel` stays in the 2D harness
  (TOWN-16). The top bar renames the town and switches towns; the main area is the key painting with a strip of the town's buildings and
  the notices card; the bottom bar has the governor, the army rows, Split, Upgrade all, Swap, Dismiss, the income, the growth with its
  parts and the date. Windows (one partial-class file per group): the Hall (columns by kind, requirement links, hover chains, the 7-of-9
  block as a column per tier, the detail card with crossed-through previews), Recruitment and the dwelling window (the count dialog with
  its destination, Recruit all's summary), the Mage guild's shelves and the war lodge, the Tavern's hero cards (`TavernCard`, which
  replaces the old tavern screen; the crest until portraits), rumour and Thieves' Guild, the Marketplace (two columns, rate, slider, Trade, the Silo, sending to an ally), the Blacksmith's machine
  cards, the Fort's defences in words, the Caravan, the governor list, the Transformer. `SliderDialog` may ask a choice beside the count;
  `ConfirmDialog` asks before Recruit all, Upgrade all and a dismissal.
- **Tests and smokes**: `TownScreenRulesTests`; the record names `recruitMany`, `upgradeAll`, `dismissStack`, `renameTown`,
  `exchangeResources`, `sendResources` (re-pinned; older saves load unchanged). Smokes `game-town-open`, `game-town-switch`,
  `game-town-build`, `game-town-recruit`, `game-town-windows`; the town smokes run without the option, and `game-dwelling-caravan`,
  `game-info-screens`, `game-unique-buildings` and `game-magic` open the windows they need.

### ADR-297: Town screen step 3, task 1: the 3D town scene behind the bars, plots read from layout scenes, greybox blocks, hover and pick (ADR-246, ADR-292, 2026-11-22)
**Status**: implemented. The [town screen plan](../../docs/papers/town-screen-plan.md#implementation-plan)'s step 3, task 1.

- **`TownScene3D`** (Godot.Shared/Towns): a town type's layout scene with its own camera, light and `WorldEnvironment`, behind the town
  screen's bars. It loads `scenes/towns/<town>.tscn`, keeps one layout loaded, out of the tree while closed (its environment and lights
  leave with it), and frees it with the scene. Its plots follow `TownOverview.PlotsOf` and refresh on `TownBuilt`, `DwellingBuilt`,
  `TownBuildingDowngraded` and `TurnStarted`; a plot is rebuilt only when its state or level changed.
- **Layout convention** (the plan's "layouts as assets", made exact): a `Marker3D` per building and dwelling line, named
  `TownOverview.PlotNode(id)`: `plot_` and the plot id with dots as underscores, since a Godot node's name has no dots
  (`plot_dwelling-haven_footman`). Optional children: `Model` (the layout's own greybox, shown while built), `Hover` (an `Area3D`
  whose shapes are picked as boxes) and `Focus` (the camera's point). The root's `Camera` is the hero shot; missing camera, environment
  or sun get defaults. `TownLayoutTests` checks every layout's plots against its town type, both ways.
- **What a plot shows**: built (and built today, until the construction scene of task 6), the first of
  `models/towns/<town>/<plot id>_<level>.glb` (or a lower level's), the layout's `Model`, or a `PlotBlock`: a block sized by the
  building's kind (core broad, magic tall, a dwelling by its tier, unique), a gabled roof (a cone on magic buildings) and its name on a
  billboard sign. Not built, closed and citizens' homes show the bare land for now (homes, scaffolding and walls by level are task 3).
- **Hover and pick** are a ray against the plots' hover boxes, not physics: nothing waits for a physics frame and nothing collides. The
  town screen hands the scene the pointer through a transparent stage over the main area: the hand cursor, the name as tooltip and on the
  status bar, a click opens the building's window (a dwelling's window, or the information of a building without one) as its strip
  button does, a right click its information.
- **The game app** hides the adventure world, its sun, its camera and the HUD's map parts (`AdventureHud.MapPartsHidden`) while the
  scene is open (`GameScreens.ShowTown`); the notices go too, as the painting hid them; the status bar stays (a question hides the screen). A town type without a layout keeps the key
  painting, as does the 2D harness, which has no scene.
- **Haven's layout**: the style frame (ADR-294) became it: its castle keep is the town hall's model, the curtain walls and corner towers
  the fort's, the mage tower the mage guild's, the tavern, smithy and stables theirs, the archery targets the Archer's dwelling, the
  church the Monk's, the harbour the marketplace's; the other 13 plots stand on free ground as blocks. The style frame smoke runs it with
  every model in sight.
- **Smokes**: `game-town-scene` (the scene, a click on the tavern and on the keep, a right click on a block, back to the map);
  `game-town-open` and the other town smokes now open Haven's scene.

### ADR-300: Town screen step 3, task 2: greybox layouts for the eight towns after their key paintings, the layout check in the game, the town's painting as the sky (ADR-246, ADR-292, ADR-297, 2026-11-22)
**Status**: implemented, sky treatment superseded by ADR-830. The [town screen plan](../../docs/papers/town-screen-plan.md#implementation-plan)'s step 3, task 2.

- **Eight layouts**: Sylvan, Academy, Necropolis, Inferno, Dungeon, Stronghold and Swamp Bestiary join Haven's (ADR-297) in
  `scenes/towns/`, each after its key painting and [faction-art.md](../../docs/content/faction-art.md): the faction's ground, sky, fog and
  sun, and its setting around the town (Sylvan's gorge with a waterfall and giant trees, Academy's snow, frozen lake and the cloud
  temple's peak, Necropolis' dead plain and far ruins, Inferno's ash and lava channels, Dungeon's cavern with a ceiling of stalactites
  and no sky, Stronghold's badlands and ruins, Swamp's channels, dark pines and sunken ruins).
- **One composition**: every layout uses Haven's plot places (the keep and fort on a rise at the back right, the landmark in the middle,
  the lesser buildings around it, a calm front band), so the shared hero shot frames them all; a few plots move where the painting
  wants it (Academy's cloud temple on its peak and observatory on a spur, Sylvan's gallery on a ledge, Swamp's Shell Wall before the
  stronghold). The landmark, the keep, the fort and the buildings the painting names have their own greybox `Model` (primitive meshes,
  so their hover boxes are written in the layout); the rest are blocks. The landmarks: the Elder Grove, Academy's mage tower with the
  castle's orrery beside it, the Necromancy Amplifier, the Altar of Brimstone, the Mana Spring, Stronghold's lodge under the beast skull,
  the Elder Totem (Swamp's War Lodge).
- **The layout check in the game**: `TownScene3D` reports an error when a layout it loads has no plot for one of the town's buildings or
  lines (the core `TownLayoutTests` checks both ways against a default town). The smoke `game-town-layouts` opens a fully built town of
  each type in turn, so it fails on such a layout and leaves a frame of each.
- **The sky**: when `textures/ui/backgrounds/towns/bg_town_<town>.jpg` exists and the layout's environment has a sky, that painting
  becomes the sky (`town_sky.gdshader`): its middle where the hero shot looks, its horizon on the horizon, 2.1 radians wide, the sky's
  top colour above it; the layout's `sky_span` and `sky_horizon` metadata change the fit. The procedural sky stays until the pictures
  are made; Dungeon's cavern has no sky and keeps none.

### ADR-301: Town screen step 3, task 3: plot states, walls as the siege has them, streets by the town hall, banners and the garrison hero's banner (TOWN-15, TOWN-19, TOWN-22, ADR-291, 2026-11-22)
**Status**: implemented, superseded in part by ADR-809, ADR-826 and ADR-844. The [town screen plan](../../docs/papers/town-screen-plan.md#implementation-plan)'s step 3, task 3.

- **Plot states** (`TownPlot`, as `TownOverview.PlotsOf` has them): a plot not built, or a closed line, is unused land (its `Land` child
  when the layout has one, else the layout's ground) with nothing to pick; a building built today stands in scaffolding round its model
  until the next day; a closed line once the town has the Capitol shows the citizens' homes (its `Homes` child, else a few greybox houses in
  the town's look), with nothing to pick.
- **The scenery** is a core read model, `TownScenery`: the settlement (none, village, town, city by the town hall's level 0, 1, 2, 3–4), the
  wall's parts from `SiegeRules.Create` itself (Fort: wall and gate; Citadel: the moat too; Castle: towers and a wall as high as it is
  strong, `WallHealth`), the owner and the garrison hero with the town type of the hero's school. The siege's keep is not built: the
  layouts model it as the town hall on its rise, inside the fort's own walls.
- **Walls**: a layout's `Walls` node holds the wall's line (`Post0`, `Post1`, … markers) and its `Gate` marker; `TownDressing` builds the
  parts along it in the town's siege look (ADR-144): sections, the gatehouse, the moat outside (away from the plots) with a bridge, a
  tower with a banner at every post. Every layout's line runs up its left side and across its back to the keep's rise, the front left
  open for the hero shot.
- **Streets**: `Streets/Village`, `Streets/Town` and `Streets/City`, each shown from its settlement on, hold `Street*` (paving), `House*`
  (a house in the town's look) and `Banner*` markers; the layouts place them clear of the plots and the setting: a street in from the
  gate, lanes inside the walls, houses along them and in the gaps between the plots, the village nearest the middle of the hero shot.
- **Banners**: the owner's colour (grey for a neutral town) with the faction's charge (ADR-211) on the gatehouse, the towers and the
  streets; the garrison hero's banner, bigger and with the charge of the hero's own town type, on top of the town hall (the layout's
  `HeroBanner` marker moves it). A marker with children of its own is the layout's art and shows as it is.
- The scene follows `TownOwnerChanged`, `HeroEnteredGarrison` and `HeroLeftGarrison` besides the building events and the new day. Smoke
  `game-town-states` opens a village, a town, a city and a Capitol; `game-town-build` shows the scaffolding, `game-town-armies` the hero's
  banner.
- Not yet: a captured Capitol dropping to City Hall loses the homes (the plan keeps them; it needs the town to remember the Capitol).

### ADR-302: Town screen step 3, task 4: the town camera, turned ±25° round the town and zoomed in two steps by the lens, easing toward a building behind its window (TOWN-14, ADR-292, 2026-11-22)
**Status**: implemented. The [town screen plan](../../docs/papers/town-screen-plan.md#implementation-plan)'s step 3, task 4.

- **At rest the camera is the layout's hero shot**, and every town opens there (a town switched to with [ or ] too). Its moves are three
  numbers eased together (about 90 % of the way in 0.45 s, closing exponentially, so a new move mid-way just changes the goal): the turn,
  where it looks and the lens.
- **Turn**: Q and E held (60° a second; they turn it the way they turn the adventure map's camera) turn the hero shot up to 25° either way round the
  vertical through the plots' middle, which stays where it is on the screen; the shot's own tilt is kept.
- **Zoom**: the wheel over the scene, or + and − (the numpad's too), steps between the hero shot and two steps in by narrowing the lens (the tangent of half
  the field at 1, 0.75 and 0.56), not by moving the camera, so a close view never runs into the keep's rise or a wall.
- **A building's window**: the window opens at once; the camera eases toward the building's `Focus` marker behind it (to 0.42 of the hero
  shot's distance, the lens back to the hero shot's, the turn kept), whether the window was opened by a click in the scene, the building
  strip or a key. Closing the window, by Escape, ×, or a click beside it, eases it back to the turned and zoomed view. Turning and zooming
  wait while a window is open; Recruitment and the governor's window have no building of their own: opened from the scene's view they leave
  the camera where it is, opened over a building's window they close it and the camera eases back. The building under a still pointer
  follows the moving view, but not under an open window.
- The keys are input actions (`town_turn_left`, `town_turn_right`,
  `town_zoom_in`, `town_zoom_out`) beside the screen's others (ADR-294). The smoke script's `wheel:` takes a screen point
  (`wheel:up,2,640,360`; without one it turns at the screen's centre, as before); smoke `game-town-camera` clicks the tavern, turns, zooms, opens the Hall and comes back.

### ADR-304: Town screen step 3, tasks 5 and 6: the bronze outline, picking unused land, the ring of plots, "Show in town" and the construction scene (TOWN-14, TOWN-15, ADR-090, ADR-292, 2026-11-23)
**Status**: implemented. The [town screen plan](../../docs/papers/town-screen-plan.md#implementation-plan)'s step 3, tasks 5 and 6.

- **Outline**: the building under the pointer gets an outline in the UI's bright bronze, an inverted hull a few pixels wide at any distance
  (`town_outline.gdshader`, the meshes' material overlay), so it reads on any model without a second render pass. Its name and state are on the
  status bar: built, built today or not built, then what its next level waits for (can be built or upgraded, costs more than the player has,
  needs other buildings, or tomorrow when the town built today), in words, never by colour alone. The hand cursor and the right click for the
  information window stay as ADR-297 made them.
- **Unused land picks too**: a plot is picked by its hover shape when a building stands on it, or when the town can still build there
  (`PlotInfo.Buildable`: not a closed line, not the Grail building; lacking resources or buildings still counts). Its
  hover shape is the layout's `Hover`, or a box the size of its greybox block. Hovered, it shows a translucent bronze ghost of its first level;
  a click opens the Hall with that building selected (the Hall's tile keys are the plot ids). Closed lines, the Grail's plot and the
  citizens' homes pick nothing.
- **The ring of plots**: ← and → (the d-pad) walk the pickable plots ordered round the plots' middle as the screen shows them, so → goes right
  along the front and left along the back; the walk goes on from the plot under the pointer, or starts at the front's middle. The plot
  reached is hovered as the pointer would hover it; Enter (A) opens it. The ring takes its keys ahead of a focused button while no window
  is open; a key with nothing to walk or open goes on (Enter to the chat line). The controller's B is Escape and its shoulder buttons are [ and ]. They are input actions (`town_ring_left`,
  `town_ring_right`, `town_ring_open`) with joypad events beside the keys; the screen takes joypad buttons in `_UnhandledInput`.
- **"Show in town"** on the Hall's card closes the Hall and keeps a ghost of the selected level on its plot, the camera eased toward it as
  for a window; its line stands under the bottom bar's date. It is offered only for a plot that stands built or can still be built. Escape, a click in the scene, a step of the ring or any window puts it away and
  the camera eases back. The ghost is the model for that level, the layout's `Model`, or the greybox block, as the built plot would show.
- **The construction scene**: on `TownBuilt` or `DwellingBuilt` for the town shown, once the plots show it and unless the speed is instant,
  the window closes (one building a day: the Hall has nothing left to build), the camera eases to the plot and the building rises out of the ground through its scaffolding in a
  cloud of dust, then the camera eases back. With the Capitol, the citizens' homes on the closed lines rise with it. 1.5 s at normal speed,
  scaled by the own heroes' speed setting (ADR-090: slow 3 s, fast 0.75 s, none at instant), the setting for what the player does; a
  click, Enter or Escape ends it at once. The bell waits for the game's first sounds (step 4, task 6), which list the build sound.
- The smoke script's `move:x,y` moves the pointer without a button (hover). Smoke `game-town-pick` hovers the tavern and the caravan's land,
  walks the ring, opens the Stables' land, shows it in town and clicks the caravan's land; `game-town-build` now plays the construction scene
  before reopening the Hall.

### ADR-306: Town screen step 3, task 7: the fade through black into the hero shot and the layout loaded ahead (TOWN-23, ADR-090, ADR-292, 2026-11-23)
**Status**: implemented; the loader's "latest town wins" amended by ADR-558 (layouts kept as memory allows). The [town screen plan](../../docs/papers/town-screen-plan.md#implementation-plan)'s step 3, task 7.

- **The fade**: when the 3D scene opens from the map, the map's last frame darkens to black and the town's hero shot comes up out of it,
  0.5 s in all at normal speed, scaled by the own heroes' speed setting as the construction scene is (ADR-090: slow 1 s, fast 0.25 s, none
  at instant). It is only a picture over the screen (`TownArrival`, a canvas layer over the town screen and the status bar, under the
  dialogs): the town screen takes the pointer and the keys from its first frame. The map's frame is copied from the viewport once, as the
  scene opens. A town switched to with [ or ] does not fade (the scene stays open), nor does a town type without a layout (its painting).
- **Loaded ahead**: `TownScene3D.Prepare(town)` loads the town type's layout scene and its sky painting on the resource loader's threads
  while the scene is closed; once they are in, the layout is instantiated out of the tree and its plots dressed as that town has them, in
  one frame on the main thread (with the plots' own models, loaded there too: cheap in greybox, a candidate for the loader's threads when
  step 4's models come), so opening only adds it to the tree. One layout is kept, and the latest wish wins: a `Prepare` for another town, or
  the opening of a town of another type, lets a pending load go (collected once it finishes, or when the game leaves). Opening a town whose
  layout is still loading waits for that load rather than starting another. `TownPlot` measures
  its models through the transforms up to its marker, so the plots can be built out of the tree.
- **When**: a route shown on the map (`PathPreview.Shown`) that ends at the gate of a town of the player at this screen, which comes a
  click before the move; and at the start of that player's turn (and the game's) for the town T opens, the first in the town list, since the
  map has no selected town.
- **Under a second**: measured in the smokes at 1600 × 900, the first open took about 90 ms with the greybox layout loaded on the spot, 10–20
  ms loaded ahead, about 3 ms after that (the fade's copy of the map's frame comes after, in `Opened`). `Open` warns when it takes over a second; `LastOpenMilliseconds` keeps the time for the budget
  overlay (task 8).
- Smokes `game-town-arrival` (Orrin walks into Castlebridge, loaded at the turn's start: the fade; T: the fade again) and `game-town-route`
  (a route to Mosswatch loads Sylvan's layout in place of Haven's; the walk in opens it loaded).

### ADR-308: Town screen step 3, task 8: the budget overlay, the town scene's budget set and a layout's resources let go (TOWN-23, ADR-294, ADR-306, 2026-11-23)
**Status**: implemented. ADR-558 amended the single layout limit to keep as many layouts as memory allows. The triangle budget per town frame is superseded by ADR-828. The measurement on the reference PC and on the Deck waits for those machines. The [town screen plan](../../docs/papers/town-screen-plan.md#implementation-plan)'s step 3, task 8.

- **The overlay**: `BudgetOverlay`, a canvas layer over every screen in the game app, shows the frame's triangles, draw calls (with the shadow
  passes' share), the game's video memory and the frame time (the slower of the processor's and the graphics card's, each shown) against
  the budget, a number over its limit in red, and the town scene's opening time while one shows. F3 shows and hides it. The counts are the
  last frame's, the times the mean of half a second; the viewport's render times are measured only while it shows. The budget and the lines
  are engine-free (`TownSceneBudget`, `FrameSample` in Core.Domain/Towns, tests `TownSceneBudgetTests`). The frame time's limit is the
  Deck's when the game runs on one (Steam sets `SteamDeck=1`).
- **Measuring**: `--budget` starts the game with the overlay shown and writes its numbers to the log every ten frames, each line naming the
  town type shown (ten frames are a second of a smoke's movie; in a real window they are a sixth of one at 60 fps); `--budget=2560x1440`
  also renders the 3D that wide through the viewport's 3D scale (kept on a resize, the map's and the battle's 3D too), since a smoke's movie is the
  project's 1600 × 900 window whatever `--resolution` says (the bars are drawn at 1600 × 900, so the 3D costs what 1440p does and the 2D
  less). Smoke `game-town-budget` goes round the layouts map's eight fully built towns twice at 1440p. `TownScene3D.LastOpenMilliseconds`
  now times a town switched to with [ or ] as well as one opened from the map, since a switch to another type loads its layout.
- **The budget at full build**, the whole frame counted as Godot counts it: **≤ 1.5 M triangles; ≤ 2,000 draw calls**, the depth pass and
  the four shadow cascades included; **≤ 1 GB of video memory** for the game while the town shows; **60 fps** (16.7 ms) on the reference
  PC at 1440p and **40 fps** (25 ms) on the Deck; **opening within a second** (TOWN-23). The plan's placeholder of 400 draw calls is
  raised: the fully built greybox towns already draw 850 to 1,450, about half of them for the shadow cascades, and Godot draws each
  surface once for depth and once for colour. The art of step 4 keeps a building to a few surfaces; the Deck preset (step 4, task 8) is the
  place for fewer cascades.
- **Measured** on the development laptop (an RTX 500 Ada laptop GPU, not the reference PC; a debug build under Movie Maker, the 3D at
  2560 × 1440): Haven 33 k triangles, 853 draw calls (449 for shadows), 4–8 ms on the GPU, 8–11 ms on the CPU, opened in 10 ms
  loaded ahead and 22 ms on a switch; Inferno 39 k triangles, 942 draw calls (524), 5–12 ms on the GPU, 9–13 ms on the CPU, 25–85 ms
  to open on a switch. Over all eight: 33 k (Haven) to 385 k (Academy) triangles, 853 to 1,437 (Stronghold) draw calls, 464–511 MB of video
  memory for the whole game (the map alone about 370 MB), never more than 90 ms to open. The laptop's times wander by a factor of two
  between runs; the numbers that hold the line are the reference PC's and the Deck's, measured with the same smoke and F3.
- **A layout's resources let go**: the overlay showed video memory rising by the sky painting (about 37 MB) with each town type opened and
  never coming back, to 736 MB after the eight. The C# wrappers of what `TownScene3D` loaded or made (the layout's packed scene, the sky's
  painting, material, sky and environment, the loader's abandoned results, a plot's model scene) kept their resources alive until a garbage
  collection, which video memory does not prompt. They are disposed as soon as the scene holds what they wrap, so one layout's resources
  stay, as TOWN-23 wants: the second round of the eight stays at about 510 MB.
- Smokes `game-town-open` and `game-town-build` show the 3D scene (Haven's, since ADR-297); their descriptions say so.

### ADR-481: The tavern's portraits and the picked hero's sheet; the hero screen's formation as radio buttons (owner, ADR-296, ADR-407, 2026-12-05)
**Status**: implemented (2026-12-05). ADR-692 supersedes the formation controls. ADR-784 supersedes placement of Hire.

- **Tavern window** (owner): the heroes for hire are large portraits (128 px) with only the name under them, two to a row; a click picks
  one, rimmed in the player's colour as in the hero list, and the window keeps the pick while it is built again. Beside them the picked
  hero's sheet, in two columns: name, crest, class and faction, the primary stats, the specialty and each skill with its icon and what it
  does; the preferred creature and the army it brings (or a returning hero's level and army); its name in gold. Hire, for the picked
  hero, stands under the portraits at the sheet's foot; the Thieves' Guild and the rumour share the line above. The cards' text and the
  gold balance (the resources' bar shows it) are gone.
- **Hero screen** (owner): Loose and Tight are radio buttons, on the right of the army's header just before the action strip; the war
  machines' column stands as far from the figure as the misc column; the close button sits at the very end of the resources' bar. The
  name, in the tavern's gold, and under it the level and class, start at the same edge beside the crest.

### ADR-497: Towns fill their 7 × 7 footprint: a cut-cornered curtain wall, a set-back gatehouse, a citadel, a landmark per faction and streets, drawn at 93 % so no piece reaches a free cell (owner, ADR-492, 2026-12-05)
**Status**: implemented (2026-12-05). The owner: "higher volume, more detailed and taller models for towns that fill entire 7x7 cell field
with cut corners", then "shrink models by 5-7% so it will not expand/occupy free/passable cells". Replaces ADR-492's town look (a square
of walls inside a 5 × 5 area, at most 2.4 tall); the other placeholder looks stay.

- **Outline**: the curtain wall runs on the footprint's outline (the 7 × 7 square with its corner cells cut on the diagonal), the back
  and the sides 0.95 high, the front 0.75 so the town stays in view; every stretch is a piece per tile with a plinth, a coping and its
  tops: merlons (Haven, Academy, Dungeon), stakes or spikes (Necropolis, Inferno, Stronghold) or rounded caps (Sylvan, the swamp).
  Round towers at the eight bends (higher at the back, arrow slits towards the camera; Academy's and Dungeon's domed), a square tower
  halfway along each side.
- **Gate**: two great towers either side of the entrance tile and the gatehouse set back behind it, with its arch, portcullis and arms:
  the hero visiting stands in the gate's mouth.
- **Citadel** at the back on a platform: the keep under the faction's roof (pyramid, dome or spire) with a turret at each corner, the
  great tower (the town's highest point, about 4 tall) and a second tower, the great hall facing the square.
- **Landmark** in the back right corner by faction (Haven's cathedral, Academy's dome and minaret, Necropolis' mausoleum and obelisk,
  Inferno's spires round a fire pit, Dungeon's dome among crystals, Stronghold's great hut and totem, Sylvan's great tree, the swamp's
  hall on stilts), a tall tower in the back left.
- **Streets**: the road from the gate to the hall with a market square (a well, two stalls), two rows of houses each side (half-timbered,
  some with chimneys, a yard here and there; Sylvan's yards trees), houses in the front corners. House sizes come from three widths
  and three heights, so the map's batches by shape and size stay few.
- **Scale**: the town's pieces are drawn at 93 % about its middle (`Kit.ScaleAbout`), so no tower or wall reaches past the footprint
  or into its cut corners, which are free cells; a gap of free cells between two towns stays visible.
- **Cost**: Ember March at 2560 × 1440 (`game-map-budget`) went from about 566 draw calls (290 of them shadows) to about 1,000 (640) of
  the budget's 2,000; triangles about 500,000 of 1,500,000.
- **Smoke scenarios**: `editor-towns` (the eight factions' towns in the editor, then nearer) and `game-towns` (from Castlebridge's gate).

### ADR-500: The tavern's sheet is the hero screen's card: the hero as hiring brings it, its skills as tiles, its spells, artifacts and army (owner, ADR-481, 2026-12-06)
**Status**: implemented (2026-12-06). Builds on ADR-481's tavern window and ADR-461's hero card. The owner's note: make the tavern's hero
panel look closer to the hero screen's left panel, and show the starting spell and starting artifacts.

- **Prospect**: `TavernRules.Prospect` is the hero as hiring would bring it: a copy of a returning hero as it left (ADR-081; a retreat's
  empty army gets the starter army, and a full day's movement, as Hire gives), else a new level-1
  hero of the roster entry (`Hero.Create`: stats, skills, a mage's spell book and specialty spell, the offensive war machine) with its
  starter army (ADR-499) and a full day's movement. It is not added to the game; the sheet reads it instead of the roster entry, so what the
  sheet shows is what Hire gives.
- **Sheet**, three columns so it fits the window without scrolling: the hero screen's portrait card (`HeroPortraitCard`; the header the
  crest beside the name in gold, "Level 1 Mage" and the faction, "(native)" for the town's own; the stats, morale, luck, scouting, the
  preferred creature and specialty tiles, the experience, mana and movement bars); then Skills (the hero screen's group rows of tiles,
  64 px, the skills not learned dimmed) and Spells (a tile per spell, else "No spell book" or "A spell book without spells yet"); then
  Artifacts (the spell book, the war machines and, for a returning hero, what it carries, as tiles) and Army (a line per stack). Each tile's
  name is in its tooltip and its information on a right click.
- **Starting artifacts**: the roster gives no artifacts; a hired hero starts with the spell book (a magic town's mage) and its town's
  offensive machine, so those are what the sheet shows.
- **Tests**: `TavernTests` (the prospect equals the hired hero; a mage's spell book and specialty spell).

### ADR-504: The town screen is its 3D scene over one bottom bar of icon grids: the emblem, the heroes' buttons, the armies, the stacks' actions, the windows and the quick recruitment row (owner, ADR-296, ADR-407, 2026-12-06)
**Status**: implemented (2026-12-06). Changes ADR-296's top bar, building strip and notices and ADR-407's strip beside the town's rows.
The owner's notes, over several screenshots: merge the panels and drop duplicates, the buttons as an icon panel like the adventure map's
action grid, the towns listed as on the adventure map, a quick recruitment row like a hero's army.

- **No top bar**: the close button is the resource bar's, small, as the hero screen's (ADR-463); the player's towns float in the main area's
  top-right corner as the adventure map's town list, as tall as the towns (a click opens one; [ and ] still step). The town's name with
  ◄ ►, the faction and calendar labels, the notices card (built today, caravans coming, the governor's discount) and renaming the town
  are gone from the screen.
- **The bottom bar**, left to right: the faction's emblem (120 px); a column of Swap, Exchange and the garrison hero's button (into or
  out of the garrison; empty with two heroes, Swap being the swap); the garrison over the visitor, a click on the visitor's portrait opening
  the hero screen; the stack actions (ADR-407) as icons two wide and four high, sized so the bar stays the two rows' height; the windows'
  grid three high (the quick windows, the governor, the built buildings without a window of their own; dwellings have none, being the
  row's); then the income and growth with Upgrade all and Recruit all over the **quick recruitment row**: seven army-slot cells, a built
  line's creature (upgraded once the dwelling is) with how many wait in each, a click opening its dwelling window, the cells fitted to the
  room left. Icons: `icon-prompts.md` TWN-1 … TWN-7 in `game/both/{colour,alu}/town/`; Recruit all borrows Recruitment's for now.
- Smoke `game-town-open`, `game-town-recruit` (the Pikeman's cell), `game-town-armies`, `game-town-exchange`, `game-town-tooltips`.

### ADR-508: The tavern's card has no portrait, no morale, luck or scouting and no bars: experience, mana and movement as stats, the tiles under them (owner, ADR-500, 2026-12-06)
**Status**: implemented (2026-12-06). ADR-784 moves the trait tiles beneath artifacts. Changes ADR-500's card. The owner's note, on a screenshot of the tavern: drop the hero's portrait
and the morale, luck and scouting row; show experience, mana and movement in their place the same way; the preferred creature and
specialty below the stats.

- **Card** (`HeroPortraitCard` with `prospect`): the header (crest, name, level and class), the four stats, under them experience
  ("0/1 000"), mana ("30/30") and movement ("1 500/1 500") as icons over their numbers, sharing the row as the stats do, with the bars'
  tooltips; then the preferred creature and specialty tiles at their own width. The portrait is the picked offer's on the left, so the
  card leaves it out; there are no bars and no level-ups line. The hero and exchange screens' cards are as before.
- **Narrow**: the card's column is 280 px and keeps that width; the skills, artifacts and army take the rest of the sheet.
- **Starting spell**: a hero with a spell book has a third tile beside the specialty, its starting spell (ADR-511; a returning hero's
  roster spell if it still knows it, else the first it knows), the name in the tooltip and the spell's information on a right click.
  The sheet's Spells section is gone.
- **Spell book**: a click on the Artifacts' spell-book tile opens the hero screen's book (`HeroSpellBook`, `SpellBookView`) over the
  town screen on the hero as hiring brings it; a cast says to hire the hero first. Escape, the seal or a click beside it closes it,
  Escape before the window. Smoke `game-tavern-book` (Ivo Varro's card, his book, the two Escapes).

### ADR-512: The tavern's sheet keeps its boxes in place: the skills beside the card scrolling up and down, under them the army, under it the artifacts as large as the skills scrolling sideways; the window as wide as its content (owner, ADR-508, 2026-12-06)
**Status**: implemented (2026-12-06). ADR-784 supersedes artifact placement and scrolling. Changes ADR-500's three columns and ADR-505's army under the right-hand columns. The owner's notes,
over three screenshots of the tavern: the army at the sheet's foot under the card; the artifact and unit icons the size of the skill
icons; drop the empty space, the window narrower; the artifacts under the army, scrolling sideways from seven; the skills scrolling when
the groups do not fit; nothing moving when the content changes (one skill group or two).

- **Layout**: the card (ADR-508) and beside it Skills; under both, from the sheet's left edge, the Army row, under it the Artifacts row.
- **Fixed boxes**: Skills is three groups' rows tall (72 px tiles) and scrolls up and down beyond that; Artifacts is one row as wide as
  the army's, tall enough for its scroll bar, and scrolls sideways when the tiles do not fit (seven and more). A returning hero's line
  ("◆ Returns at level …") stands under Hire. So every hero's sheet has the same boxes in the same places.
- **Sizes**: the artifact tiles (spell book, war machines, a returning hero's artifacts) are 64 px icons in 72 px tiles, as the skills';
  the army's slots were already 72 px (`ArmyBar.SlotSize`), the creatures drawn whole within them. The card's rows and each heading over
  its row sit closer, so the sheet fits the window at 1600 × 900.
- **Window**: the tavern is as wide as its offers and sheet (the other town windows stay as large as the main area allows), a little
  taller than they are.
- Smoke `game-tavern-book`: Ivo Varro's sheet, his book from the spell book's tile, then Neriah's (two skill groups) with every box
  where Ivo's was.

### ADR-516: The recruitment window as three columns: the town's creatures by tier, the picked one's card with Recruit and Recruit all, and its portrait large on its faction's backdrop (owner, ADR-296, 2026-12-06)
**Status**: implemented (2026-12-06). Changes ADR-296's recruitment window (a creature card per line, unbuilt lines greyed). The owner's
sketch over the window: on the far left a column of creature icons, up to seven, those whose dwellings are built; to its right a column
with the picked creature's stats and the buttons (Recruit, Recruit all); beside that the creature's full-size picture, 512 × 512. Then,
over a screenshot: the creatures' column over the window's whole height with the title beside it; no tier line and no gold. Then: all
nine creatures in five rows by tier, the unbuilt ones faded but selectable, the icons as large as the window's height lets them be.

- **Creatures**: a column on the window's left over its whole height (`WindowFrame.Side`), a divider beside it, the title and its rule
  beside the column; in it the town's nine lines, a row per tier (two a row for tiers 1 to 4, the tier-5 line alone), each cell the
  line's creature (the upgraded one's face once its dwelling is upgraded) with how many wait in the corner. The cells are square and as
  large as five rows fill the column's height, so the column's width follows the window's height. A line whose dwelling is not built is
  faded, without a count, and can still be picked to read its card. One is picked (the first built line when the window opens), its rim
  in the player's colour; the pick stays while the window rebuilds.
- **Card**: the picked line's `CreatureCard` without its own portrait or tier line (the column is in tier order): the name, Base / Upgraded (the upgraded one first once the
  dwelling is upgraded), the numbers, the abilities, waiting and growth, the cost of one. Under it, at the column's foot, **Recruit
  <creature>** for the creature the card shows (greyed while the dwelling is not built, and for the upgraded one until it is upgraded,
  the tooltip saying which) and
  **Recruit all**; the gold is on the resource bar.
- **Picture**: the shown creature's portrait at 512 px (the size it is painted at) over its faction's backdrop
  (`creature_backdrop_<town>.png`, `neutral` for neutrals); it follows Base / Upgraded.
- **Window**: as wide as its three columns (as the tavern, ADR-512), as tall as the other windows.
- Smoke `game-town-recruit`: pick the Pikeman, show the upgraded one (Recruit greyed), the unbuilt Griffin, back to the Footman, then recruit and Recruit all
  as before.

### ADR-545: The town screen's parts take the town's buildings themselves, and the lists wait while hidden (ADR-308, ADR-504, ADR-521, 2026-12-12)
**Status**: implemented (2026-12-12). Phase 4 of the [fourth code review's plan](../../docs/papers/code-health-plan-2026-12-11.md).

- **Why**: measured, the town screen refreshed whole on the town's buildings and governor, and so did each part and the open
  window, so one build rebuilt every part and the window twice in a frame (the Hall twice: 349 nodes and 343 KB each). At every
  speed but instant the window was filled again and then closed by the construction scene in the same frame. The quick-recruit
  row was rebuilt on every army move and trade (44 KB, 11 nodes) only because Recruit all lived in it. The town lists refreshed
  on every build anywhere, and the town and hero lists of a closed screen, or behind one, refreshed in every hot-seat switch.
- **Decision**: the whole town screen refreshes only on its town and owner, a decision over it, or the turn. The town's buildings
  and governor (`TownScreenEvents.OnBuildings`) are in each part's and each window's own list: an event several sections read
  goes in each one's list and never in the screen's too, so a part is rebuilt once a frame. The header with the income is a part
  of its own. Recruit all's state belongs to the town buttons; the quick-recruit row refreshes on the dwellings and the waiting
  creatures only (`OnWaiting`). A building put up in the shown town closes the open window at once when its construction scene
  will play (`TownScene3D.PlaysConstruction`: not instant speed, a plot the layout has). `TownListPanel` and `HeroListPanel`
  refresh through a `RefreshScheduler` with `OnlyWhileShown`; the town list takes builds, governors and renames of the listed
  player's towns only.
- **Not taken**: the Hall's affordability updated in place on a gold change (with the Hall open gold changes only by a purchase
  on the bottom bar, and a build changes every tile; a tile's cost is its widgets'); `OnlyWhileShown` for the minimap (it is the
  new viewer's and shown: its 2.8 MB a switch on 256² is the core layer's buffer, in the plan's open list); a town layout kept a
  faction for the switch (against ADR-308's one layout kept for video memory: 55–130 ms of a switch to another faction's first
  town on a loaded machine, in the plan's open list).
- **Checked**: smoke `game-town-hall-open` (instant speed: Recruit all and a build with the Hall open, each part following) and
  `game-town-build` (normal speed: the window closes before it is filled, the scene plays), with 23 more town, hero and hot-seat
  scenarios; frames of 22 scenarios compared before and after with no visible change (two differ by as much between two runs of
  the same code: the information window's place, the construction dust). A build with the Hall open at instant speed: the Hall
  filled once, not twice; at normal speed not at all. `game-hot-seat-shared`: the hero list refreshed 6 times against 10, the
  town list 2 against 10. A closed town screen rebuilds nothing on hero or army events (its parts stop at the shown town:
  0 nodes, counted over the hero, exchange and artifact-drag scenarios). `TownScreenPanel.cs` 1,357 lines (1,372), its family 3,017 (3,037).

### ADR-688: Town service previews (2026-12-20)
**Status**: implemented. Extends ADR-296, ADR-516 and ADR-576.

Use the [town service previews](../../docs/design/presentation.md#town-screen) approved in the game UI review.
Keep the recruitment illustration and share the stack and quantity controls. A dwelling's next growth can differ
from this week's, and the same recruits can cost a different amount when sent to a governor. Quote the actual
source, buyer and route before sending the existing commands. Show prices even for owned machines and compare
the governor's benefits with the candidate's in the same units. Keep the army and both stacks together through
the final, Cancel-first transformer question so the player can check every irreversible loss.

### ADR-695: Town recruitment and bulk action buttons (2026-12-20)
**Status**: implemented with the sizing revision. Extends ADR-688.

The owner accepted [finding 02](../../docs/papers/game-ui-review-2026-12-20.md#accepted-improvements).
Two sizes of the same pennant made browsing and bulk recruitment hard to distinguish. Different silhouettes
let both bulk actions share the [town service grid's dimensions](../../docs/design/presentation.md#town-screen)
while preserving the existing purchase preview and confirmation.

### ADR-784: Keep Tavern hiring visible at 720p (2026-12-27)

**Status**: implemented. Supersedes the Tavern placement in ADR-481, ADR-508 and ADR-512.

With four offers the taller hero sheet pushed Hire below the visible town area. Use the available width
for a third column, keep hiring outside the scrolling content and centre the town controls with equal
vertical padding. Keep the service grid at 3×3 so additional buildings never shift the controls or crowd
quick recruitment. Building plots retain their information and the Transformer sits beside the army actions.
Use two rows of seven shortcuts in total so towns with nine built dwellings retain readable creature counts.
Keep tier order stable as stock changes and leave the complete list in Recruitment.
This preserves the portrait and army slot sizes at 1280 × 720. See the
[town screen](../../docs/design/presentation/towns.md#town-screen).

### ADR-826: Widen the far side of the town and scale the castle to its streets (2026-12-28)

**Status**: implemented

Give the castle room along the curved rear of a [fan-shaped town layout](../../docs/technical/content-authoring.md#town-layouts).
Use a shared, centred opening camera. Let the street patterns, terraces and
landmark positions distinguish the factions. Keep the castle and tier-five
dwelling near the rear edge. Give the smaller hall a separate plot and approach
in the rear third so players can see and select it independently of the castle.
Keep each faction's street plan, two future sites, open perimeter and adventure map footprint.
Check the full layout, camera turns and building picks in the [game views](../../docs/papers/town-models/README.md).
This supersedes the hall placement in ADR-301 and the faction-specific opening cameras in ADR-817.

### ADR-827: Layer town landscapes around the playable plots (2026-12-29)

**Status**: implemented, sky treatment superseded by ADR-830

Keep the faction paintings as the far sky. Give the player depth cues when
turning the camera by placing ridges and wooded slopes between the skyline
and the [town terraces](../../docs/technical/content-authoring.md#town-layouts).
Carry the landscape into the streets with local rock, shorelines and low
cover. Reserve the strongest movement for the edges of the view so the
buildings stay recognisable. Build the scenery once per layout and check
the [rendered views](../../docs/papers/town-models/README.md) against the town frame budget.

### ADR-828: Grade the town terrain and allow 3.2 million triangles per town (2026-12-29)

**Status**: implemented, triangle limits superseded by ADR-829 and sky treatment by ADR-830

Build a continuous [town surface](../../docs/technical/content-authoring.md#town-layouts)
from the plot elevations, waterways and paths. Lead the eye from the lower streets
through irregular hillside terraces to four overlapping ranges against the faction
painting. Keep doors, turn limits and future sites usable. Fit plants, boulders and
other ground details to the same surface the player sees.

Allow the added terrain and architecture within a [3.2 million triangle budget](../../docs/technical/geometry.md#town-screen-models).
Check the source buildings and the complete rendered frame independently. Include
the cost of depth and shadows in the latter. Keep the two reserved plots, individual
asset caps, non-town frame budgets and timing targets. This supersedes only the
triangle totals in ADR-807 and ADR-308.

### ADR-829: Allow four million triangles for town architecture and its surroundings (2026-12-29)

**Status**: implemented

Give the architecture room for visible relief, built approaches and street furniture across
building levels. Set independent [source and submitted frame limits](../../docs/technical/geometry.md#town-screen-models)
of four million triangles per town. The first includes the most expensive model on each plot
and space for two future buildings. The second includes the scenery, depth and shadow passes.
Raise the three largest town screen model caps to 24,000, 36,000 and 48,000 triangles
for detail at entrances, roof edges and upgrade silhouettes. Reserve two full-size models.
Verify both totals at 1440p. Keep the triangle area threshold, draw call and memory budgets,
timing targets and all non-town limits unchanged. This supersedes the town triangle totals
in ADR-828 and the individual town screen limits retained in ADR-807 and ADR-828.

### ADR-830: Keep scenery out of 3D town skies and reflections (2026-12-29)

**Status**: implemented

Keep the [3D town sky](../../docs/technical/content-authoring.md#town-layouts) and its
reflections free of painted scenery. A tree or tower in the sky moves differently
from the real ground when the camera turns and can duplicate a landmark. Draw only
sky, clouds and atmospheric light there. Keep ridges, trees and buildings in the
scene. Use the faction paintings as colour references and preserve the 2D fallback.

Precompute the cloud lighting so it fits the existing background load and frame
budget. Check the horizon, highlights and silhouettes in the opening view and at
both turn limits. This supersedes the painted sky in ADR-300, ADR-827 and ADR-828.

### ADR-832: Anchor town atmosphere to the landscape (2026-12-29)

**Status**: implemented

Use low mist and local light to show distance in each
[3D town](../../docs/technical/content-authoring.md#town-layouts). Keep the view
clear of town-wide particles and precipitation so players can pick out doors,
paths and rooflines. Anchor wisps to individual scenery models so the lights
stay with their sources as the camera turns.

Let the existing Atmosphere setting switch these layers off. Scale their density
with graphics quality and share the town frame budget. Keep motion cosmetic,
independent of game state, picking and the 2D fallback.

### ADR-844: Town ownership banners on the fort (2026-12-30)

**Status**: implemented

Small flags scattered among houses compete with the buildings players need to pick.
Concentrate ownership on the skyline of the [town screen](../../docs/design/presentation/towns.md#town-screen).
Fly two matching banners on the built fort at every upgrade level. Give each faction its own
cut and the town's heraldic charge (ADR-211). The owner's colour, grey for a neutral town,
can change independently of the town's identity.

This replaces the street and garrison hero banners in ADR-292 (TOWN-22) and ADR-301.
The bottom bar already identifies the garrison hero. Garrison rules, adventure map flags
and siege scenes stay unchanged.
