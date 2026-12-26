# Decisions: Presentation · interface

**Covers**: Presentation decisions for interface.

**Current rules**: [docs/design/presentation.md](../../docs/design/presentation.md), [docs/content/prompts/](../../docs/content/prompts/). The design and technical docs state the rules as they are now; the ADRs below are the reasons and the history. A later ADR can change an earlier one: check the status and the [index](README.md) before relying on one.

| ADR | Title | Status |
|---|---|---|
| [154](#adr-154-right-click-information-windows-and-detailed-tooltips-adr-118-ui-3-cd-adr-125-2026-11-09) | Right-click information windows and "Detailed tooltips" (ADR-118 UI-3 c–d, ADR-125, 2026-11-09) | implemented |
| [156](#adr-156-the-configurable-layout-and-the-layout-tab-adr-118-ui-3-2026-11-09) | The configurable layout and the "Layout" tab (ADR-118 UI-3, 2026-11-09) | implemented; partly superseded |
| [163](#adr-163-the-spacing-pass-the-main-menus-picture-and-small-usability-fixes-adr-101-adr-118-ui-3-b-2026-11-09) | The spacing pass, the main menu's picture and small usability fixes (ADR-101, ADR-118, UI-3 b, 2026-11-09) | implemented |
| [178](#adr-178-information-windows-for-the-kingdom-overview-the-tavern-and-the-decision-prompts-adr-154-2026-11-11) | Information windows for the kingdom overview, the tavern and the decision prompts (ADR-154, 2026-11-11) | implemented |
| [186](#adr-186-fullscreen-short-resource-amounts-a-status-bar-along-the-bottom-and-centred-pop-ups-adr-118-adr-156-owner-notes-2026-11-16) | Fullscreen, short resource amounts, a status bar along the bottom and centred pop-ups (ADR-118, ADR-156, owner notes, 2026-11-16) | accepted; partly superseded |
| [190](#adr-190-a-long-press-opens-the-information-window-on-touch-adr-154-roadmap-2026-11-16) | A long press opens the information window on touch (ADR-154, roadmap, 2026-11-16) | implemented |
| [191](#adr-191-the-ui-theme-and-the-homm-style-side-panel-adr-118-adr-156-adr-163-adr-186-roadmap-2026-11-16) | The UI theme and the HoMM-style side panel (ADR-118, ADR-156, ADR-163, ADR-186, roadmap, 2026-11-16) | implemented; partly superseded |
| [204](#adr-204-cursors-icon-only-buttons-a-status-bar-on-every-screen-sorted-map-lists-difficulty-icons-adr-116-adr-186-adr-201-owner-notes-2026-11-17) | Cursors, icon-only buttons, a status bar on every screen, sorted map lists, difficulty icons (ADR-116, ADR-186, ADR-201, owner notes, 2026-11-17) | accepted; partly superseded |
| [309](#adr-309-the-adventure-hud-redesign-one-arrangement-mirrored-parts-along-the-edges-and-a-bottom-row-of-equal-panels-icon-only-buttons-in-a-2--5-grid-adr-156-adr-186-adr-191-adr-204-adr-210-owners-mockups-2026-11-24) | The adventure HUD redesign: one arrangement, mirrored; parts along the edges and a bottom row of equal panels; icon-only buttons in a 2 × 5 grid (ADR-156, ADR-186, ADR-191, ADR-204, ADR-210, owner's mockups, 2026-11-24) | accepted; partly superseded |
| [310](#adr-310-the-adventure-huds-frames-drawn-by-a-shader-a-bevelled-dark-panel-with-a-lit-worn-grey-rim-slots-sunk-in-the-panel-opacity-a-setting-adr-191-adr-294-adr-309-owner-2026-11-24) | The adventure HUD's frames drawn by a shader: a bevelled dark panel with a lit, worn grey rim; slots sunk in; the panel opacity a setting (ADR-191, ADR-294, ADR-309, owner, 2026-11-24) | implemented |
| [311](#adr-311-every-frame-of-the-game-drawn-by-the-shader-windows-dialogs-tooltips-cards-buttons-the-rest-of-the-theme-in-its-grey-adr-191-adr-294-adr-310-owner-2026-11-24) | Every frame of the game drawn by the shader: windows, dialogs, tooltips, cards, buttons; the rest of the theme in its grey (ADR-191, ADR-294, ADR-310, owner, 2026-11-24) | implemented |
| [312](#adr-312-the-ui-icons-and-the-cursors-in-aluminium-ui-element-promptsmd-down-to-the-backgrounds-adr-116-adr-204-adr-311-owner-2026-11-24) | The UI icons and the cursors in aluminium; ui-element-prompts.md down to the backgrounds (ADR-116, ADR-204, ADR-311, owner, 2026-11-24) | accepted |
| [313](#adr-313-the-town-list-in-its-own-panel-the-hero-lists-twin-the-side-column-down-to-the-minimap-adr-309-owner-2026-11-25) | The town list in its own panel, the hero list's twin; the side column down to the minimap (ADR-309, owner, 2026-11-25) | implemented |
| [315](#adr-315-on-a-narrow-screen-the-action-buttons-move-up-above-the-bottom-row-the-army-strip-takes-their-place-adr-309-owner-2026-11-25) | On a narrow screen the action buttons move up above the bottom row; the army strip takes their place (ADR-309, owner, 2026-11-25) | implemented |
| [316](#adr-316-the-minimap-fills-its-slot-and-its-panel-takes-at-most-a-third-of-the-screens-height-switch-level-and-hero-screen-leave-the-action-grid-2--4-adr-309-owner-2026-11-25) | The minimap fills its slot and its panel takes at most a third of the screen's height; Switch level and Hero screen leave the action grid (2 × 4) (ADR-309, owner, 2026-11-25) | implemented |
| [317](#adr-317-notice-cards-for-what-the-player-must-not-miss-the-rest-on-the-status-line-more-than-four-answers-as-a-scrolling-list-hud-1-hud-2-owner-2026-11-25) | Notice cards for what the player must not miss, the rest on the status line; more than four answers as a scrolling list (HUD-1, HUD-2, owner, 2026-11-25) | implemented |
| [421](#adr-421-two-icon-looks-coloured-and-aluminium-chosen-per-icon-with-an-icons-and-a-cursors-setting-the-icon-files-by-scope-look-and-area-owner-adr-312-2026-11-29) | Two icon looks, coloured and aluminium, chosen per icon, with an Icons and a Cursors setting; the icon files by scope, look and area (owner, ADR-312, 2026-11-29) | accepted; partly superseded |
| [423](#adr-423-icon-sheets-of-four-an-icon-drawn-both-ways-on-one-paired-sheet-one-detail-rule-per-icon-group-owner-adr-421-2026-11-29) | Icon sheets of four; an icon drawn both ways on one paired sheet; one detail rule per icon group (owner, ADR-421, 2026-11-29) | accepted |
| [470](#adr-470-the-themes-near-values-unified-two-wrapping-widths-one-screen-title-size-one-window-dim-the-events-tabs-colours-follow-the-high-contrast-owner-ui-4-adr-459-2026-12-03) | The theme's near values unified: two wrapping widths, one screen title size, one window dim; the Events tab's colours follow the high contrast (owner, UI-4, ADR-459, 2026-12-03) | implemented |
| [493](#adr-493-the-spell-book-as-an-open-book-tooled-leather-and-parchment-category-tabs-eight-chapter-bookmarks-ranks-on-a-badge-the-mage-guild-keeps-its-look-owner-adr-210-adr-314-adr-407-2026-12-05) | The spell book as an open book: tooled leather and parchment, category tabs, eight chapter bookmarks, ranks on a badge; the mage guild keeps its look (owner, ADR-210, ADR-314, ADR-407, 2026-12-05) | implemented |
| [506](#adr-506-a-short-tooltip-shows-only-on-the-status-bar-whose-line-is-always-one-line-owner-adr-309-2026-12-06) | A short tooltip shows only on the status bar, whose line is always one line (owner, ADR-309, 2026-12-06) | implemented |
| [575](#adr-575-game-interface-art-direction-2026-12-14) | Game interface art direction (2026-12-14) | accepted |
| [576](#adr-576-shared-game-interface-rules-2026-12-14) | Shared game interface rules (2026-12-14) | partly superseded by ADR-691 |
| [577](#adr-577-main-menu-priorities-2026-12-14) | Main menu priorities (2026-12-14) | accepted |
| [602](#adr-602-optional-labels-at-explored-entrances-2026-12-17) | Optional labels at explored entrances (2026-12-17) | implemented |
| [633](#adr-633-cartographic-minimap-2026-12-18) | Cartographic minimap (2026-12-18) | implemented |
| [642](#adr-642-loading-and-screen-transitions-2026-12-18) | Loading and screen transitions (2026-12-18) | implemented |
| [644](#adr-644-reference-resolutions-for-model-generation-2026-12-19) | Reference resolutions for model generation (2026-12-19) | implemented, briefs superseded by ADR-648 |
| [653](#adr-653-square-army-slots-on-the-adventure-map-2026-12-19) | Square army slots on the adventure map (2026-12-19) | implemented |
| [675](#adr-675-spell-costs-and-details-stay-within-the-open-book-2026-12-20) | Spell costs and details stay within the open book (2026-12-20) | implemented |
| [678](#adr-678-sortable-kingdom-guild-and-intelligence-reports-2026-12-20) | Sortable kingdom, guild and intelligence reports (2026-12-20) | implemented; final rendered check pending |
| [680](#adr-680-game-menu-preferences-live-previews-and-stable-category-actions-2026-12-20) | Game menu preferences, live previews and stable category actions (2026-12-20) | implemented and verified in Godot |
| [683](#adr-683-faction-charges-on-adventure-flags-2026-12-20) | Faction charges on adventure flags (2026-12-20) | implemented |
| [685](#adr-685-anchored-and-pinned-inspection-2026-12-20) | Anchored and pinned inspection (2026-12-20) | implemented |
| [687](#adr-687-quest-history-and-adventure-cards-2026-12-20) | Quest history and adventure cards (2026-12-20) | implemented |
| [691](#adr-691-compact-controls-in-ui-reviews-2026-12-20) | Compact controls in UI reviews (2026-12-20) | accepted |
| [692](#adr-692-pressed-icons-for-exclusive-game-choices-2026-12-20) | Pressed icons for exclusive game choices (2026-12-20) | implemented |
| [696](#adr-696-army-controls-and-group-spacing-2026-12-20) | Army controls and group spacing (2026-12-20) | implemented |
| [697](#adr-697-player-colour-and-selection-feedback-2026-12-20) | Player colour and selection feedback (2026-12-20) | implemented |
| [698](#adr-698-adventure-and-replay-symbols-2026-12-20) | Adventure and replay symbols (2026-12-20) | implemented |
| [699](#adr-699-compact-actions-and-readable-details-2026-12-20) | Compact actions and readable details (2026-12-20) | implemented |
| [700](#adr-700-shared-beige-and-command-icon-finishes-2026-12-20) | Shared beige and command icon finishes (2026-12-20) | implemented |
| [754](#adr-754-windows-open-when-the-hero-arrives-and-hold-the-map-resources-only-on-the-status-bar-owner-2026-12-25) | Windows open when the hero arrives and hold the map; resources only on the status bar (owner, 2026-12-25) | implemented; superseded in part by ADR-761 and ADR-762 |
| [755](#adr-755-the-map-card-only-over-what-another-player-holds-and-a-fixed-heading-over-the-skills-2026-12-24) | The map card only over what another player holds, and a fixed heading over the skills (2026-12-24) | implemented |
| [757](#adr-757-a-tooltip-adds-only-what-the-screen-does-not-show-2026-12-25) | A tooltip adds only what the screen does not show (2026-12-25) | implemented. Extends ADR-506, ADR-694 and ADR-755. |
| [761](#adr-761-a-players-hero-walks-a-step-at-a-time-and-a-new-order-interrupts-it-owner-2026-12-25) | A player's hero walks a step at a time, and a new order interrupts it (owner, 2026-12-25) | implemented |
| [762](#adr-762-a-lookouts-view-and-a-towns-gift-are-lines-on-the-status-bar-owner-2026-12-26) | A lookout's view and a town's gift are lines on the status bar (owner, 2026-12-26) | implemented |

### ADR-154: Right-click information windows and "Detailed tooltips" (ADR-118 UI-3 c–d, ADR-125, 2026-11-09)
**Status**: implemented (2026-11-09), superseded in part by ADR-685 (placement and pinning). *(Proposal)* marks the agent's choices, for play-testing.

- **Window**: a right click opens one panel beside the pointer, above every screen: a title, what kind of thing it is, then its lines.
  *(proposal)* Holding the right button and letting go after 0.3 s closes it again (read while held); a quick click leaves it open until the
  next click or key. A left click or Escape that closes it does nothing else; another right click goes on to open the next window. The hover
  tooltips stay as they were.
- **What has one**: on the map a hero, a neutral stack, a town, any other object and open ground (terrain, road, river); in battle a stack
  (its count, top creature's health, Attack and Defense with what its hero, terrain and spells add, speed, initiative, morale, luck, shots,
  whether it retaliated, its rules in words and the spells on it); on the hero screen the army, the skills, the known spells (now one button
  each), the adventure spells and the artifacts; on the exchange screen the two heroes, their stacks and artifacts; on the town screen the
  buildings (every level with its cost, needs and income, what is built), the dwellings, the recruit buttons and the stacks; in battle the
  hero's and the stack's spell buttons.
- **What the player may know**: another player's hero, a neutral stack and a town show what the viewer's Scouting shows (ADR-125); an object
  under the fog shows as last seen (*"Last seen here; it may have changed since"*), an unexplored cell has no window. A town of the player's
  own lists its buildings; an object given once per hero or to its first visitor says which of the player's heroes took it.
- **"Detailed tooltips"** (off by default): a checkbox in the F10 menu, kept in `settings.json` beside the speeds (a new `interface` section;
  a file without it reads as off). It adds the formulas and the raw numbers: a creature's strength and map speed, the damage formula in
  battle, a spell's effect at each rank with the amount at the hero's Spell Power, an artifact's effects, a hero's base stats, ids.
- **Code**: core `Info/InfoSheets` (`InfoSheet` records, pure functions of the state: `Creature`, `BattleStack`, `Hero`, `Skill`, `Spell`,
  `Artifact`, `Building`, `Dwelling`, `MapCell`, `Town`); `DamageCalculator.AttackOf` / `DefenseOf` (what `Damage` already added, now shared);
  `InterfaceSettings`, `SettingsFile.LoadInterface`. Godot `InfoWindow` (a canvas layer) and `control.WithInfo(detailed => sheet)`. The map's
  right click (which showed a scouted army on the status line and an enemy town in the intel panel) now opens the window. Tests
  `InfoSheetTests`, `SettingsFileTests`; smoke scenario `game-info-windows`. No save format change.
- **Not done**: a long press on touch; windows for the kingdom overview, the tavern's heroes and the decision prompts.

### ADR-156: The configurable layout and the "Layout" tab (ADR-118 UI-3, 2026-11-09)
**Status**: implemented (2026-11-09); superseded in part by ADR-309 (one arrangement, mirrored or not) and ADR-314 (the initiative bar at the bottom by default). *(proposal)* marks the agent's choices, for play-testing.

- **The tab**: the F10 menu now has three tabs, "Save and load", "Settings" (auto combat, the speeds, "Detailed tooltips") and "Layout".
  Close and "Main menu" stay below the tabs. The layout choices: the battle's initiative bar (top, under the title, or bottom), the
  minimap's corner (any of four), the hero and town lists (beside the minimap, or along the bottom) and the action panel's side (right or
  left), plus "Default layout". A change shows at once, on the map and in a running battle.
- **Kept per computer**: `LayoutSettings` in the `layout` section of `settings.json`, beside the speeds and the interface settings. It is
  not in saves and changes no rule. A file without the section gives the default, which is the layout before this ADR.
- **Where the parts go** *(proposal)*, `HudArrangement`: each corner holds a stack of parts, from the corner outwards. The minimap (with
  "Switch level") is nearest its corner. Lists "beside the minimap" follow it in its stack, as in HoMM. Lists "along the bottom" run as rows
  between the bottom stacks, with narrower entries. The action panel (kingdom, quests, puzzle map and dig, marketplace) stands at the top
  of its side, after the minimap and lists if they are there. The turn, resources and status block does not move: it stays at the top left,
  beside the top-left stack. The bottom right leaves room for the menu button. With the initiative bar at the bottom, the battle log and
  the actions move up above it.
- **Code**: core `LayoutSettings` and `HudArrangement` (Domain) and `SettingsFile.LoadLayout` / `ReadLayout` (Data), with tests. Godot
  `AdventureHudLayout` is a full-screen container that lets the mouse through. It places the parts and moves them without reparenting,
  because a part's event subscriptions last only while it is in the tree. `HeroListPanel` and `TownListPanel` have a `Horizontal` form,
  `BattleHud` has `Layout`, and `GameMenuPanel` has its tabs and `LayoutChanged`. No save format change. Smoke scenario `game-layout`;
  `game-auto-combat` and `game-speed-settings` now open the "Settings" tab.
- **Not done**: the spacing pass (ADR-118 b); a layout for the 2D harness and the map editor.

### ADR-163: The spacing pass, the main menu's picture and small usability fixes (ADR-101, ADR-118, UI-3 b, 2026-11-09)
**Status**: implemented (2026-11-09); *(proposal)* marks the agent's choices, for play-testing.

- **Spacing** (UI-3 b): one set of numbers, `UiSpacing`, as theme constants, with Godot's default fonts, colours and boxes: 4 px between
  slots and grid cells, 6 between rows, 8 between controls side by side, 16 above a section's heading, 8 inside a panel, 16 inside a
  screen or window over the map, 8 from the window's edge *(proposal: the numbers)*. Each app merges them into Godot's default theme at
  start (`UiSpacing.Apply`): a theme on the root window does not reach controls under a `CanvasLayer`, where every HUD part and screen
  is. Panels lose their own separation numbers; the HUD's corners, the battle HUD, the turn timer, the information window, the menu
  button and the editor's and harness's panels place themselves with `UiSpacing.ScreenEdge`. Section headings (`AddHeading`) on the
  hero, exchange and town screens, the F10 menu's speed settings and the editor's inspector and conditions panels.
- **Main menu picture**: the reference prototype's main-menu picture (`reference/ew`, the owner's), saved as
  `textures/ui/backgrounds/main-menu.jpg` (JPEG, 0.4 MB instead of a 2.9 MB PNG, for the LFS quota), covers the window behind the main
  menu, the new-game screen and the leaderboard (`MenuBackground`: cropped to fit, never stretched, darkened by a quarter
  *(proposal)*). Those screens stand in dark panels that let a little of it through (`Screens.UseMenuPanel`); the main menu is a column
  on the left, as in the prototype.
- **Usability** *(proposal: which ones)*:
  - **Continue** heads the main menu: it loads the newest save (autosave or named; its tooltip names it) and has the focus; without a
    save it is disabled and New game has the focus. A save that fails to load leaves the F10 menu open with the reason.
  - The "Menu (F10)" button shows only in a game; on the screens before a game it covered nothing useful and opened a menu with only
    Load (F10 still works).
  - The F10 menu and the result screen are opaque, like the other screens: the map and the picture no longer show through their text.
  - The new-game screen's title is centred, like the leaderboard's.
- **Smoke**: `game-main-menu` presses its buttons by name (which button has the focus depends on whether the computer has a save).
- **Not done**: fonts and a theme of our own (the art pass); the town screen's inner rows keep their own layout; the editor's toolbar
  rows keep fixed offsets.

### ADR-178: Information windows for the kingdom overview, the tavern and the decision prompts (ADR-154, 2026-11-11)
**Status**: implemented (2026-11-11); *(proposal)* marks the agent's choices, for play-testing.

- **Kingdom overview**: a right click on a row's name or detail opens what it pays (a provider: what a week brings and what waits there),
  then the town's, mine's, provider's or hero's own window, as on the map. The "Every day" and "Waiting at providers" rows open the totals
  split into towns, mines and heroes *(proposal)*.
- **Tavern**: a right click on a hero's card or its Hire button (the tavern screen, and the town screen's Tavern row) opens the hero for hire:
  stats, specialty, each starting skill with what it does, the preferred creature and what that gives, the troops it brings, the price or why
  it is refused; detailed, its roster id and its rank in the faction's pool. A hero of the player's own coming back shows its hero window. The
  card's preferred creature and troops lines open the creature's window.
- **Decision prompts**: a right click on the prompt opens what it is about: the object the hero visits, with what it offers now in place of
  "Visit it to see what it holds" (the chest's two rewards, the price, the sphinx's question, the hut's skills, the gate's towns); the stack
  offering to join or fleeing, with its exact count; the hero who levels up or whose army is full. A map event's message, the battle and the
  exchange have none. The skill buttons (a level-up, a witch hut) open the skill with the level it would reach, a town gate's buttons the
  town, a full army's ticks the stack, a guard's buttons the stack.
- **Code**: core `InfoSheets.Income`, `KingdomTotal`, `TavernHero`, `Decision`, `SkillChoice` (`InfoSheets.Screens.cs`); the Godot panels add
  `WithInfo`. Tests `InfoSheetScreenTests`; smoke scenarios `game-info-screens` and `game-info-prompts`. No rule, map or save format change.
- **Not done**: the map tavern's offers (the object service screen), a long press on touch.

### ADR-186: Fullscreen, short resource amounts, a status bar along the bottom and centred pop-ups (ADR-118, ADR-156, owner notes, 2026-11-16)
**Status**: accepted (2026-11-16), built (2026-11-16); superseded in part by ADR-309 (the resources leave the status bar). From the owner's notes in `ideas.md`;
*(proposal)* marks the agent's fill-ins, for the owner to change.

- **Fullscreen**: the game plays only in a window today. A "Window mode" row in the F10 menu's "Settings" tab: Windowed or Fullscreen
  (borderless, the screen's own size) *(proposal: Godot's borderless fullscreen, not exclusive)*; kept in `settings.json` with the other
  settings, not in saves; applied at once and at start. Alt+Enter switches it too *(proposal)*. The map editor gets the same setting
  *(proposal)*.
  - *Built*: `InterfaceSettings.Window` (`WindowMode`: Windowed, Fullscreen) in the `interface` section of `settings.json`; Godot's
    non-exclusive fullscreen. The map editor has no menu: Alt+Enter alone switches it, kept in the editor's own `settings.json`.
- **Short resource amounts** everywhere the UI shows a stock of resources (the resource bar, the kingdom overview, the marketplace,
  costs): gold shows up to 6 digits (999 999); above that in millions with one decimal, "321.7m". The other resources show up to 4 digits
  (9 999); above that in thousands with one decimal, "31.7k". Rounded down *(proposal: never shows more than there is)*; a trailing ".0"
  stays *(proposal: the width stays steady)*; gold past 999.9m goes on in millions ("1234.5m") *(proposal)*. The right-click information
  window shows the full number *(proposal)*. One engine-free formatter in core, with tests.
  - *Built*: `ResourceAmountText` in core; the resource bar, the kingdom overview, the marketplace, every cost row (town, tavern, decision
    prompts, buttons with a price) and the gold balance use it. A shortened amount names the full one in its tooltip; the information
    windows and costs in words (tooltips) keep full numbers. Past 999.9 of a unit the formatter steps up to the next one, for gold as well:
    "1.2b" rather than "1234.5m", and other resources go "999.9k" → "1.0m" (as `ResourceAmountText` was written and tested before this
    was built; the owner may still prefer millions for gold).
- **Status bar** on the adventure map: a narrow stripe along the bottom edge, edge to edge on screens up to 16:9; on wider screens it
  stays 16:9 wide, centred *(proposal: centred)*. The resources sit on it, aligned right; its left part shows the game's tooltips and
  labels (what is under the pointer, the hints line and the messages that now go to the status line at the top left). The top-left block
  keeps the turn and End turn *(proposal)*. Lists "along the bottom" (ADR-156) and the bottom corners' parts stand above the stripe; the
  "Menu (F10)" button moves onto the stripe's right end *(proposal)*. In the replay viewer the viewer's bar stands above it *(proposal)*.
  - *Built*: `StatusBar` on the adventure HUD; the top-left block holds only the turn and End turn. On the map, the status line names the
    hero, object or ground under the pointer (the information window's title). In the replay viewer the status bar stands *above* the
    viewer's bar, not below it: the viewer's bar is also shown in battle, where there is no status bar, so it keeps the bottom edge; the
    menu button stays in the corner beside it there. In battle the menu button stands in the bottom right corner as before.
- **Pop-ups in the centre**: decision prompts (questions, choices), notices and alerts open in the middle of the screen, over the map,
  instead of in the top-left block. The information window (right click) still opens at the pointer *(proposal)*.
  - *Built*: the questions (`DecisionPanel`) and notices (`NoticePanel`, which also carries the week's event and other alerts) in a
    centred column, 520 px wide, with opaque panels.

### ADR-190: A long press opens the information window on touch (ADR-154, roadmap, 2026-11-16)
**Status**: implemented (2026-11-16); *(proposal)* marks the agent's choices, for play-testing.

- **Touch as the mouse**: the game reads a touch screen itself instead of through Godot's mouse emulation (turned off while the game runs).
  One finger is the pointer: a **tap** is a left click where the finger went down; a finger **moved** more than 12 px *(proposal)* is a
  left drag from there; a finger **held still for 0.5 s** *(proposal)* is a right click there, so it opens the information window of what is
  under it, on the map, in battle and on every screen, exactly as a right click does (ADR-154, ADR-178). Every screen keeps handling the
  mouse only.
- **No click under a long press**: the left press waits until the touch is known to be a tap or a drag, so holding a finger on a hero or a
  tile never also selects it or plans a route. A tap therefore acts when the finger lifts.
- **The window stays open** *(proposal)* when the finger lifts, unlike a held right button (a finger covers the screen while it is held);
  the next tap closes it and does nothing else, as a left click does.
- **A second finger** while the first is still undecided cancels the touch; there are no two-finger gestures (pinch zoom) yet.
- **Code**: core `Settings/TouchGesture` (the tap, drag and long press, from finger events and a clock; no Godot), Godot `TouchInput` (a node
  the game adds: touch events in, mouse events out through `Input.ParseInputEvent`). `AutoInput` gained `touch:x,y,frames`. Tests
  `TouchGestureTests`; smoke scenario `game-info-touch`. The map editor does not take touch. No save format change.

### ADR-191: The UI theme and the HoMM-style side panel (ADR-118, ADR-156, ADR-163, ADR-186, roadmap, 2026-11-16)
**Status**: implemented (2026-11-16); superseded in part by ADR-309 (the side panel goes, the theme stays). *(proposal)* marks the agent's choices, for play-testing and the art pass.

- **The side panel**: one framed column down a side of the adventure map, from the top edge to the status bar (ADR-186), holding the
  minimap with "Switch level", the hero and town lists and the action panel, as in HoMM. It is opaque and takes the clicks on it, so a
  click there never reaches the map. A new row in the F10 menu's "Layout" tab, **Side panel**: Right (the default), Left or Off. The
  owner's note: the panel can stand on either side, as the game's settings say.
- **With the panel on** the minimap, lists and action rows of the tab are greyed: the panel puts the minimap at the top of its side, the lists
  beside it (vertical) and the action panel below them. Their values are kept, and apply again when the panel is **off**: then the parts
  stand free in the corners as in ADR-156. A settings file without the row gets the panel on the right *(proposal: the HoMM look is the
  default, also for a file that had placed the parts freely)*.
- **The turn block** (date, player, End turn) stays at the top of the map, beside the panel when the panel is on the left *(proposal: not in
  the panel; the date with the week's event is too wide for it)*. The status bar keeps its place and the menu button; the panel stops
  above it.
- **The theme** *(proposal: the colours)*: dark slate panels framed in bronze, Godot's default fonts. `UiTheme` holds the colours and
  builds the theme from `UiSpacing`'s spacing (ADR-163) plus the panel box and the buttons' boxes (Button, OptionButton, MenuButton: a
  dark face, a dim bronze frame, bright bronze under the pointer, with the focus and pressed); each app merges it into Godot's default theme
  at start (`UiTheme.Apply`, in place of `UiSpacing.Apply`), so the map editor and the 2D harness get it too. The opaque screens, the
  menu panels before a game, the status bar (a 2 px bronze top edge) and the side panel (a 3 px frame) share the colours.
- **Code**: core `SidePanel` in `LayoutSettings` (the `sidePanel` key of the `layout` section in `settings.json`), `HudArrangement.PanelSide`
  and `Effective`, with tests; Godot `UiTheme`, `AdventureHudLayout` draws the panel behind its side's stack, `GameMenuPanel` has the row.
  Smoke scenario `game-side-panel`; `game-layout` turns the panel off first. No save format change.
- **Not done**: the camera still centres on the whole window, so a hero it centres on stands a little towards the panel's side; fonts,
  textured frames and icons of our own (the art pass); the battle HUD and the town screen keep their own layouts.

### ADR-204: Cursors, icon-only buttons, a status bar on every screen, sorted map lists, difficulty icons (ADR-116, ADR-186, ADR-201, owner notes, 2026-11-17)
**Status**: accepted (2026-11-17); superseded in part by ADR-309 (End turn leaves the side panel); built: the map lists' sort and filter (`MapListView`, `MapSizeClass` in Core.Domain, kept as
`InterfaceSettings.MapSort` / `MapSortReversed` / `MapSizeFilter`; a map file that does not load has no size: listed under All sizes only, last
by size); the cursors' choice (`AdventureCursors`, `BattleCursors`, `GameCursor`, Core.Domain `Cursors`) and the melee side
(`BattleTargeting.SideOf`, `CompassSide`), shown by `GameCursors` (Godot.UI), which falls back to system cursors (arrow, hand, cross,
forbidden, busy) until the images exist; the hotspots are a table in `GameCursors.Definition`, not a `cursors.csv`; the icon-only buttons
(`UiIcons.WithIcon`, label in `status_label` metadata, `SetLabel` for buttons renamed later; the map editor shows the label as the tooltip);
the status bar on the town, hero and exchange screens (the map's bar on its own layer above them), in battle (no resources; the menu button
on its right end) and before a game (`SetupScreenHost.Bar`); the days a move takes from the 2nd on, a badge of light digits on a dark plate
at the route cursor's bottom right (Core.Domain `DaysBadge`, drawn by `GameCursors`, the image widened to the right so the hotspot stays).
Not built: the difficulty icons (no art yet); a button with a description or a refusal in its tooltip still shows it as a pop-up as well. From the
owner's notes in `ideas.md` and their answers; *(proposal)* marks the agent's
fill-ins, for the owner to change. No rule, save or map format change.

- **Cursors** ([cursor-prompts.md](../../docs/content/prompts/cursor-prompts.md)): the pointer changes with what a click would do, with HoMM3's and HoMM5's
  states and our own art. A standard arrow on menus, the town and hero screens and panels; an hourglass while a computer turn plays or a game
  loads; a horse on the adventure map (move, visit, attack, exchange with a hero, enter a town; the days a move takes drawn by the game from
  the 2nd day on), a helmet and a keep to select a hero or town, a shovel to dig, a spell cursor for an adventure spell's target; in battle a
  sword for melee, a bow (an arrow, and a broken arrow when the shot deals half or less), a wand for a one-target spell, a ring for an area
  spell, a boulder for the controlled siege engine against walls, a boot, a wing or a portal for walking, flying and teleporting, and a
  blocked sign where nothing can be done. **Static images** (the owner's answer), shipped at 64 px and scaled to 48 and 32; the hotspot per
  cursor in a `cursors.csv` *(proposal)*. A missing file falls back to the system arrow, as missing icons keep the text.
- **Melee direction**: over an enemy, the pointer's place in the hovered cell (eight 45° sectors round its centre) picks the side to strike
  from, one of **eight**; the sword cursor points that way and the cells the attacker would stand on (its whole footprint) are
  highlighted. The sectors are taken round the **target's centre** (for a 2 × 2 target its whole footprint), not the hovered cell's. A side
  the attacker cannot reach gives way to the nearest reachable one by angle *(proposal)*; a click attacks from the shown side. The choice of side and stand cells is engine-free (Core.Domain, beside `BattleGrid.AttackPositions`, with tests); so is the
  choice of cursor for what is under the pointer, on the map and in battle *(proposal: one resolver each, returning a cursor id; the views
  only map ids to images)*.
- **Icon-only buttons**: a button with an icon (`UiIcons`) shows the icon alone on a **square** button, **48 px** where buttons stand in a
  bar or panel (the side panel's actions, wrapping into rows; the battle bar; End turn) and **32 px** in rows and window headers (Close,
  the hero screen's arrows, the hero list's info) *(proposal)*; no text label. The owner's change: the buttons along a **window's bottom**
  (OK, Accept, Cancel, Start, Back, Leave, Close (Esc), Save, Load, Delete, Save replay) keep their **text** with a small icon before it,
  are as wide as their text and stand at the **right** of their row (`Screens.ButtonRow`). Hovering it shows its label, with its hotkey when it has one ("End turn (E)"), on the **status bar**, not as a pop-up
  tooltip. A button whose icon file is missing keeps its text.
- **The turn block in the side panel** (the owner's change): with the side panel on, **End turn** stands with the panel's action buttons
  (after the marketplace) and the **calendar** (the date with the week's event, whose turn it is) at the **bottom** of the panel, above the
  status bar, its lines wrapping to the panel's width. With the panel off, both stay at the top left as before (`TurnPanel.InPanel`).
- **A status bar on every screen** (the owner's answer): the adventure map's (ADR-186) also along the bottom of the battle, town and hero
  screens and the screens before a game (main menu, new-game screen, lobby, leaderboard, replay list) *(proposal: the same 16:9-wide
  stripe; resources only on the map and the town screen)*. Windows over a screen use that screen's bar. The map editor keeps pop-up
  tooltips *(proposal)*.
- **Map lists sorted and filtered**: every map list on the new-game screen's tabs (ADR-201), in the game and the LAN lobby, gets a **Sort**
  choice, **Name** (A–Z, the default) or **Size** (small first, then by name), a second press reversing it, and a **Size** filter: All, or
  one of the map presets (48 … 256; adventure-map.md) *(proposal)*. A map counts as the smallest preset that holds its larger side (an
  arena of 35 × 18 is 48); a template is listed under every size it supports and sorts by its smallest. The tab counts show what passes the
  filter; a chosen map that the filter hides gives way to the first listed. Sort and filter are kept in `settings.json`, the same for every
  tab *(proposal)*. The ordering and size rule are engine-free (Core, with tests).
- **Difficulty icons** ([icon-prompts.md](../../docs/content/prompts/icon-prompts.md), sheet 29): five icons for the five levels (Beginner … Expert), one
  helmet growing grander, as HoMM3 shows its levels as a row of pictures. The owner's answer: **icons only**; difficulty still sets only
  the starting resources and the score and never changes the AI (ADR-101). On the new-game screen the complexity becomes a row of the
  five icon buttons after a "Map default" text button *(proposal)*, the label on the status bar; the victory screen and the leaderboard
  show the icon beside the name.

### ADR-309: The adventure HUD redesign: one arrangement, mirrored; parts along the edges and a bottom row of equal panels; icon-only buttons in a 2 × 5 grid (ADR-156, ADR-186, ADR-191, ADR-204, ADR-210, owner's mockups, 2026-11-24)
**Status**: accepted (2026-11-24); building by the [adventure HUD plan](../../docs/papers/adventure-hud-plan.md#plan); superseded in part
by ADR-757 (the selected hero's card in the hero list, the day in End turn's line),
ADR-755 (what the map's hover card shows and the status bar's wording by ownership), ADR-653 (army slot proportions), ADR-633 (the minimap's terrain, symbols and frame), ADR-581 (route markers), ADR-315 (the narrow screen's bottom row) and ADR-316 (the minimap's size, the grid's buttons); its open points 9.1 and 9.2 settled by ADR-317. Supersedes in part ADR-156, ADR-186, ADR-191, ADR-204 and ADR-210, as said below. No rule, save or map format change; the settings file's layout shrinks
(the plan's step 2). The guide to every part is the [paper's guide](../../docs/papers/adventure-hud-plan.md#guide); the owner's decisions,
row by row, are in the Claude doc it cites. Built so far: the town list's build mark and the "fully built" rule
(`BuildingTree.IsFullyBuilt`), the mark over a route's end (`AdventureCursors.RouteEndOf`, `RouteEnd`), the replay bar's icons, and the
level icons on Switch level (icon sheets 30–32); the layout as a mirrored flag (`LayoutSettings.Mirrored`, `HudArrangement`; today's
side panel stands on the mirrored side until the plan's step 3) and the UI scale setting (`InterfaceSettings.UiScalePercent`); the
hero card's model (`HeroCard`, its bars as `Gauge`s) and the descriptions by ownership for the status bar and the hover card
(`MapDescriptions`), the route's day tags and shades (`RouteDays`) and End turn's question (`EndTurnCheck`); the hotkey table
(`AdventureHotkeys`), which the input controller and the action buttons read; the top bar
with the resources (`ResourceTopBar`), and the status bar's subject and detail (`StatusBar.ShowSubject`, the map's from
`MapDescriptions`); the turn banner (`TurnBanner`, `TurnBannerPanel`) and the timer's pill and ribbon (`TurnClockText`,
`TurnTimerPanel`); the minimap's pictograms (`Minimap.Pictograms`), camera frame, level caption (`MapLevels`) and zoom buttons; the hero
list with portraits, bars and its hover card (`HeroHoverCard`) at the edge away from the minimap; the town list's four slots; the
bottom row: the hero card (`SelectedHeroCard`) and army strip (`ArmyStrip`), the 2×5 action grid (`AdventureActionGrid`, Move on
Space, Marketplace on M), End turn's hourglass with the week's dots and its question (Z); the route's day colours and tags, the
selection ring in the owner's colour; the map's hover card (`MapHoverCard`, `MapDescription.HasCard`), the question card with its
picture (`QuestionPictures`) and its list for more than four answers, notices with Continue, the map dimmed behind questions and the
the pause card in the middle, and the LAN chat by the town list (amends ADR-194's bottom left); the replay bar's day slider with its
week marks; on a narrow screen the army strip cut with a fade (`CutPart`) and shown whole on hover; the UI scale on the Layout tab,
applied at start and when changed.

- **Why**: the side panel (ADR-191) and the Layout tab's corners (ADR-156) grew part by part; the owner's six mockups set one HUD that
  leaves the map's middle free. The owner decided each of their 71 differences; the paper states the result once.
- **The arrangement**: resources top left; the turn banner top centre (single player: a few seconds at the turn's start; hot-seat and
  LAN: the whole turn, the timer pill under it); the minimap top right with the level caption and zoom buttons under it; the hero list
  down the left edge, growing; the town list down the right edge, four slots that scroll; along the bottom the selected hero's card, the
  army strip (7 slots), the action grid and End turn, panels of one height; the status bar under them. The default and its mirror (left
  and right columns swapped) are the only layouts.
- **Supersedes in part**:
  - ADR-156: the Layout tab's choices (minimap corner, lists beside the minimap or along the bottom, the action panel's side) become one
    choice, mirrored or not; older saved layouts load as the default or its mirror.
  - ADR-186: the resources leave the status bar for a bar of their own at the top left, which stays over the full-screen panels; the
    status bar keeps the hints, the messages, what the pointer is over and the calendar.
  - ADR-191: the side panel goes; its parts move to the edges and the bottom row. The theme (dark slate in worn bronze) stays.
  - ADR-204: End turn leaves the side panel for an hourglass tile at the bottom right with the week's seven day dots, today's in the
    player's colour, on Z, asking first when a hero can still move. Icon-only buttons, with names and reasons on the status bar, stay.
  - ADR-210: the 3 × 3 grid becomes 2 × 5 buttons wider than tall: Move (new, Space), Spellbook, Kingdom, Quests, Puzzle map / Dig,
    Marketplace (new key M), Switch level, Hero screen, Menu. Tab stays the next hero, with no button.
- **Player colour**: selections, the turn banner, the day dots and the hero's ring take the colour of the player whose HUD it is; the
  painted pieces that take it are painted pale and tinted at run time ([ui-element-prompts.md](../../docs/content/prompts/ui-element-prompts.md)).
- **Fully built** (the town list's mark): every building of the town's faction at its last level, and every dwelling line built out or
  closed for good by the 7-of-9 rule (ADR-030), so 7 of 9 dwellings count as all; the Grail building and a second Capitol do not count.
- **The route's end** shows what the hero does there, as the cursor decides it (ADR-204), with picking up (a pile, a chest, an artifact)
  told apart from other visits; a plain move shows nothing. The route's day colours are placeholders until the art pass.
- **UI scale**: a game setting of 100, 150 or 200 %, applied as the map editor's is, lowered on a window too small to keep 960 by 540 of the
  UI's own pixels (not below 100 %).
- **Open**: [HUD-1](../open-questions.md#hud-1) (which events stop play with a notice card) and [HUD-2](../open-questions.md#hud-2)
  (long answer lists).

### ADR-310: The adventure HUD's frames drawn by a shader: a bevelled dark panel with a lit, worn grey rim; slots sunk in; the panel opacity a setting (ADR-191, ADR-294, ADR-309, owner, 2026-11-24)

**Status**: implemented (2026-11-24); supersedes in part ADR-294 (the adventure HUD's painted frames) and ADR-309 (the HUD's frames);
superseded in part by ADR-311 (the frames everywhere, not the HUD's only).

- **Decision**: the adventure map's HUD frames are drawn in code by one shader (`shaders/ui_bevel.gdshader`, `BevelFrame` behind the part,
  `UiFrames.Bevel`) in place of the painted column, overlay, minimap, bar and tooltip frames and the flat slot and button boxes. The look
  and its parts are stated once in [presentation.md](../../docs/design/presentation.md) (Adventure HUD frames, Panel opacity).
- **Why**: the owner's reference screens frame the HUD in thin, unevenly lit grey rims on near-black faces, which no stretched or tiled
  texture reproduces: the rim's light changes along each edge. The owner tried the shader on a sample screen (`--ui-sample`: a gradient
  face, uniform black, black at 40 %) and chose the gradient face with the bevel lowered and corners of 6 px.
- **Kept**: each part keeps the content margins of the painted frame it replaced, so the layout (ADR-309) does not move; the town and
  hero screens, windows and tooltips elsewhere keep the painted frames (ADR-294). Two changes to the parts themselves, at the owner's
  word: the action buttons are square (they were wider than tall), and End turn's hourglass has no frame of its own inside the tile's,
  with the week's dots on a ring round it instead of a row under it (the tile square, the days gone by in the player's colour, today's glowing, the days to come grey). Then: the hero card's portrait as tall as the card (the same margin
  to the frame all round) and "LV 3 | Orrin", the primary stats, and morale, luck and mana (no mana bar) on three rows (the card 360 px wide); the stacks' counts in large type; the army strip's slots as
  tall as the row and two thirds as wide, the creature cut to 2:3; the hero list down on the bottom row, growing upwards.
- **Panel opacity**: an interface setting of 40, 60, 80 or 100 % (`InterfaceSettings.PanelOpacityPercent`), on the Layout tab, applied at
  once; the faces' opacity only, a button's never under 55 %.
- **Cost**: one draw call per frame (each has its own material for its size), a few dozen on the map, far inside ADR-308's budget.

### ADR-311: Every frame of the game drawn by the shader: windows, dialogs, tooltips, cards, buttons; the rest of the theme in its grey (ADR-191, ADR-294, ADR-310, owner, 2026-11-24)

**Status**: implemented (2026-11-24); supersedes in part ADR-191 (bronze on slate), ADR-294 (the painted window, title plate, tooltip
and divider) and ADR-310 (the shader for the HUD only).

- **Decision**: the adventure map's look (ADR-310) is the whole game's: the screens and their windows, questions and notices, dialogs,
  tooltips, the menu's panels, cards, tiles, lists, text fields and every button are framed by the shader, and the controls it does not
  frame (tabs, drop-down menus, scroll bars, sliders, marks, dividers) are drawn flat in its near-black and grey. The rules are stated
  once in [presentation.md](../../docs/design/presentation.md) (Frames, Theme).
- **Why**: the owner saw the end-turn question in the painted bronze frame beside the new HUD and asked for one look across windows,
  tooltips, questions and the other elements.
- **How**: the game theme's boxes are empty boxes marked with a frame kind (`UiFrames.Themed`); `ThemedBevels` gives every control drawn
  with one its frame behind it as it enters the tree or its box changes, as an internal child, so the screens' children are untouched. A
  frame's tint and opacity ride on the box: a faction's accent, a building's state, a spell's school; windows opaque, the HUD's panels
  the panel opacity setting.
- **Kept**: the map editor's compact theme and high contrast keep their flat boxes (ADR-250, ADR-277); the painted pieces stay as high
  contrast's window and as the content margins the frames keep. The battle HUD's own panels wait for its restyle (ADR-314).
- **Cost**: one draw call per framed control; the town screen's windows and the menu stay far inside ADR-308's budget.

### ADR-312: The UI icons and the cursors in aluminium; ui-element-prompts.md down to the backgrounds (ADR-116, ADR-204, ADR-311, owner, 2026-11-24)

**Status**: accepted (2026-11-24); supersedes in part ADR-116 and ADR-204 (the icons painted in colour, the cursors in grey iron); superseded in part by ADR-421 (two looks, chosen per icon).

- **Decision**: every UI icon but the heraldry, and every cursor, is **aluminium**: pale satin metal with a fine grainy bead-blasted
  texture, faint brushed lines and worn edges, light silvery grey faces and near-white bevels, soft low-contrast reflections, never dark
  and never mirror-bright, in a thick near-black outline with a thin white edge inside it; no gold, bronze or other colour but the dark
  red of the blocked sign. Three tiers: small aluminium objects in three-quarter view (resources, war machines, difficulty), bold
  aluminium glyphs seen from the front (stats, skills, magic schools, hero condition, the map's and the battle's actions, the HUD's
  marks), and the simplest glyphs, which the theme tints (buttons, the replay bar). Subjects are told apart by shape alone; spells and
  portals by a soft white glow. The crests keep their faction colours and the charges stay white masks. The prompts are in
  [icon-prompts.md](../../docs/content/prompts/icon-prompts.md) and [cursor-prompts.md](../../docs/content/prompts/cursor-prompts.md).
- **Why**: the owner asked for the icons, cursors and other elements in the style of their HUD mockup; of the test sheets (polished
  silver, grainy dark iron, lighter iron, aluminium) they chose the aluminium one, which keeps the old iron cursors' grain and detail.
- **Also**: [ui-element-prompts.md](../../docs/content/prompts/ui-element-prompts.md) keeps only the screen backgrounds: the frames,
  buttons, slots, bars and HUD pieces it described are drawn by the shader (ADR-310, ADR-311) and need no art.
- **Open**: resources and magic schools lose the colour that told them apart; if they read badly at 24 px, a faint wash of their own
  colour is the fallback.

### ADR-313: The town list in its own panel, the hero list's twin; the side column down to the minimap (ADR-309, owner, 2026-11-25)

**Status**: implemented (2026-11-25); supersedes in part ADR-309 (the town list in the side column, four slots and arrows) and ADR-194
(the chat's place under the town list).

- **Decision**: the town list leaves the side column for a panel of its own on the minimap's side, made like the hero list's at the
  other edge: down on the bottom row and growing up to the minimap's panel, one entry per town, no heading, no text, the wheel scrolling
  what does not fit. The side column's panel ends under the minimap. The LAN chat goes between the two panels when there is room, else
  beside the minimap's panel. The rules are in [presentation.md](../../docs/design/presentation.md) (UI, Town list, LAN chat).
- **Why**: the owner saw the column mostly empty under a single town and asked for a separate panel like the hero list, without titles
  or labels.
- **How**: `TownListPanel` lists every town; `AdventureHud.ListFrame` frames both lists; `AdventureHudLayout.SetTownList` places it. A
  list's panel hides while the list is empty.

### ADR-315: On a narrow screen the action buttons move up above the bottom row; the army strip takes their place (ADR-309, owner, 2026-11-25)

**Status**: implemented (2026-11-25); supersedes in part ADR-309 (on a narrow screen the army strip only cut, with a fade).

- **Decision**: where the bottom row does not fit and cutting the army strip would leave it under half its width, the action buttons
  move up, just above the place they leave (or beside the minimap's panel, towards the middle, where they would cover it), and the army
  strip takes that place. A list whose foot would stand under them stops above them. A smaller overflow still cuts the strip with a
  fade, shown whole on hover. The rule is in [presentation.md](../../docs/design/presentation.md) (Hero card and army strip).
- **Why**: under about 1,000 px of the UI's own width (1920×1080 at 200 %, 1280 wide above 100 %) the cut left the strip no room to be
  hovered; the owner chose to give it the actions' place and show the actions above it.
- **How**: `AdventureHudLayout.PlaceBottomRow` (`LeastStripShare`, `ActionsLifted`); the lists' foot from `Above`. Checked by the
  `hud-*` smokes at 1280×720, 1280×800 and 1920×1080.

### ADR-316: The minimap fills its slot and its panel takes at most a third of the screen's height; Switch level and Hero screen leave the action grid (2 × 4) (ADR-309, owner, 2026-11-25)

**Status**: implemented (2026-11-25); supersedes in part ADR-309 (the 2 × 5 grid with Switch level and Hero screen; the minimap's fixed
320 px).

- **Decision**: the minimap fills its sunk slot up to the slot's rim, with no dark band and second border inside it. Its longer side is
  320 px at most, less on a low screen so that the minimap's panel takes at most a third of the screen's height, never under 140 px; the
  panel narrows with it. The action grid drops Switch level and Hero screen and becomes two rows of four: Move, spell book, kingdom,
  quests; puzzle map, dig, marketplace, menu. H and L stay as keys; the hero card opens the hero screen, the minimap's caption switches
  level. The rules are in [presentation.md](../../docs/design/presentation.md) (Minimap, Action buttons).
- **Why**: the owner saw two borders round the minimap and a panel too large on small screens, and wanted the two buttons gone, each
  having another way in.
- **How**: `AdventureHud.BuildMinimap` (the slot's padding the rim's 3 px; the cell size refitted when the layer resizes);
  `MinimapWidget.CellPixels` resizes the widget; `AdventureActionGrid` (`Columns` 4).

### ADR-317: Notice cards for what the player must not miss, the rest on the status line; more than four answers as a scrolling list (HUD-1, HUD-2, owner, 2026-11-25)

**Status**: implemented (2026-11-25); settles HUD-1 (decision 9.2) and HUD-2 (decision 9.1) of ADR-309. Superseded in part by ADR-687 for notices and answer confirmation, and by ADR-754 for the cards.

- **Decision**: a notice card (Continue) stops play for a map event's message, the new week's announcement, a player defeated, a quest
  done or failed (another player completed it first), and an artifact picked up from the map; the objects' own messages stay cards
  (ADR-068). Everything else is the status bar's line: resources picked up, a site's ordinary reward, a mine or dwelling flagged, a town
  or hero lost. A card for a human whose turn it is not waits for that player's next turn; several cards show one after another. A
  question card shows up to four answers as buttons and more as a scrolling list of rows (picture and name), the card's height capped.
  The rules are in [presentation.md](../../docs/design/presentation.md) (Pop-ups).
- **Why**: the owner's answers to HUD-1 (the proposal without a town or hero lost, with artifacts) and HUD-2 (the proposal).
- **How**: `QuestLost` (Core, published with the dropped log entries); `NoticePanel` (a queue per player, the new cards);
  `AdventureHud.ReportGameFlow` (a lost town or hero on the status line). The long answer list was built with the question card
  (ADR-309's step 4). Not yet: the status line's own words for a pickup, a reward or a flag (after a move it shows the move's outcome).

### ADR-421: Two icon looks, coloured and aluminium, chosen per icon, with an Icons and a Cursors setting; the icon files by scope, look and area (owner, ADR-312, 2026-11-29)
**Status**: accepted (2026-11-29); supersedes in part ADR-312 (every icon in aluminium); superseded in part by ADR-423 (paired sheets) and ADR-700 (icon finishes).
Built: the settings, the loaders and the files' folders; the coloured and aluminium takes still to draw come from icon-prompts.md, which
the owner regenerates whole.

- **Owner**: both kinds of icons are wanted, with a setting to switch; resources, every skill (the magic schools too), the war machines,
  every spell and artifact stay coloured; small icons and the confirmation, button and close icons are always aluminium; action buttons
  and the main hero stats are either, by the setting. The owner chose each icon's look in a table of every icon (the map editor's out of
  scope): the war machines, the hero's condition, the battle stack panel's numbers, the difficulty pieces, the map's marks, the faction
  charges and the cursors were set to both as well, the paper doll's figure to aluminium.
- **Looks**: an icon is **coloured** (painted realistically in colour), **aluminium** (ADR-312) or **both**. Always coloured: resources,
  skills, magic schools, spells, artifacts, faction crests. Always aluminium: buttons, the replay bar, the army and artifact buttons, the
  artifact slots' glyphs, the paper doll's figure, the small view icons, the map editor's icons. Both: the map's and the battle's action
  buttons, the hero's stats and condition, the stack panel's numbers, difficulty, the map's marks, war machines, the faction charges, and
  the cursors.
- **Settings**: **Icons** and **Cursors**, each Aluminium (the default, today's look) or Coloured, on the game's "Settings" tab, kept in
  `settings.json` with the interface settings (`InterfaceSettings.Icons`, `.Cursors`, `IconStyle`). The cursors change at once; screens
  already built keep their icons until built again. The map editor shows the default looks.
- **Same shape**: an icon drawn both ways has the same subject, pose and outline in both takes; only the finish differs. icon-prompts.md
  gives each such sheet a coloured twin with the same cells. **Attack** becomes a double-headed axe; the crossed swords that were attack's
  are **damage** (min–max).
- **Files** (`textures/ui/icons/`): `<scope>/<look>/<area>/<name>.png`, scope `common` (both apps use it), `game` or `editor` (no look
  level); look `colour`, `alu`, or `both/colour` and `both/alu`; area by meaning (`resources`, `hero`, `battle`, `buttons`, …). Names are
  unique across the tree. Cursors: `textures/ui/cursors/<colour|alu>/`. The resources, skills, machines, spells, artifacts, stats and
  heraldry folders are gone; their credits are in `icons/CREDITS.md`.
- **Code**: `EternalWars.Godot.Shared.Art.IconLibrary` finds a file by name (`IconPlaces` maps each name to its folder) in the chosen
  look, or in the other while that take is missing; changing a look raises `StyleChanged` and the loaders drop their cached pictures.
  `UiIcons`, `HeroIcons`, `ResourceIcons`, `SpellIcons`, `DifficultyIcons`, `Heraldry`, `ArtifactTile`, `PaperDoll`, the town's banners
  and `GameCursors` load through it.

### ADR-423: Icon sheets of four; an icon drawn both ways on one paired sheet; one detail rule per icon group (owner, ADR-421, 2026-11-29)
**Status**: accepted (2026-11-29); supersedes in part ADR-421 (a coloured twin sheet for each sheet drawn both ways). Built: icon-prompts.md,
cursor-prompts.md and spell-icon-prompts.md rewritten to it; most groups generated and cut (the roadmap lists the rest).

- **Owner**: every sheet holds four icons (2 × 2), the coloured and aluminium takes may share a sheet, and the icons of one group (all the
  action buttons) get one level of detail and one style. The icons drawn so far showed why: within the action buttons a painted hero
  bust beside three plain bars; among the skills a landscape and a face beside single objects; twin sheets drawn apart gave one icon a
  different shape in each look.
- **Sheets**: 2 × 2 at 1024 × 1024, one 512 px cell an icon. A **coloured** or an **aluminium** sheet has four icons in one look; a
  **paired** sheet has two icons, each column one icon, the top row its coloured take, the bottom row its aluminium take (the charges:
  the white mask above). Every icon drawn both ways and every cursor is on a paired sheet, so its two takes keep one silhouette (and, for
  a cursor, one hotspot). Spells are square paintings, two sheets a school.
- **Groups and detail rules**: icons the game shows together form a group (action buttons, stats, marks, war machines, difficulty,
  charges, resources, skills, magic schools, crests, buttons, army and artifact buttons; the cursors; the spells). A group has one style
  paragraph and one detail rule (how much of the cell the subject fills, how many small details it carries, what it may not have: ground,
  a second object, a face), both repeated word for word in each of its prompts; its subjects are rewritten to the rule (the hero a helm,
  Pathfinding a signpost, Warcry the war horn, surrender a sword with a cloth).
- **Ids**: sheets are named by group (`ACT-1`, `STA-3`, `CUR-8`, `SPL-12`), not numbered across the file; code and docs cite a group by
  its section name.

### ADR-470: The theme's near values unified: two wrapping widths, one screen title size, one window dim; the Events tab's colours follow the high contrast (owner, UI-4, ADR-459, 2026-12-03)
**Status**: implemented (2026-12-03). The owner's answer to UI-4: the editor need not adapt to very small screens or high magnification (it is
a desktop app for medium to large screens); the rest as proposed.

- **The editor's sizes stay** (a): `UiSizes.CompactScale` stays 1; the editor's panels keep the sizes they were laid out at (ADR-250).
- **Two wrapping widths** (b): `UiSizes.DialogTextWidth` (420) for a panel's or a window's text, `MessageWidth` (520) for a screen's message.
  The dwelling, notice and end-turn texts (360) and the battle's windows (460) take 420; the game menu, the adventure intel and the play-test
  window (560) take 520. `NoteTextWidth`, `BattleTextWidth` and `WideMessageWidth` are gone.
- **One screen title size** (b): `UiFonts.TitleSize` (28) for every heading of a screen's size; the new-game screen's and the battle result's
  heading (26) and a campaign's name shown large (24) take it. `ScreenHeadingSize` and `DisplayNameSize` are gone.
- **One window dim** (b): `UiTheme.WindowDim` (0.5) also behind a question, the LAN pause card, a confirmation and a slider dialog over the map
  (`MapDim`, 0.45, is gone).
- **The Events tab** (c): its error and warning colours are the problem list's (`UiTheme.IssueError` / `IssueWarning`), so they follow the
  high contrast; without it they are the same colours as before.
- Left as they were, the proposal not naming them: the 17 / 18 name sizes, the 20 / 22 small window titles, the editor's small print, the
  seed fields, lobby chats, table windows, cards and the fades.

### ADR-493: The spell book as an open book: tooled leather and parchment, category tabs, eight chapter bookmarks, ranks on a badge; the mage guild keeps its look (owner, ADR-210, ADR-314, ADR-407, 2026-12-05)
**Status**: implemented (2026-12-05), superseded in part by ADR-757 (the rank in a spell's tooltip). Supersedes the spell book windows of
ADR-210 (adventure map), ADR-314 (battle) and ADR-407 (hero screen) in their look and layout; what they cast and how is unchanged.

- **Owner**: make the spell book look like a book, as in HoMM3 and HoMM4, at the polish of a current game, the mage guild excepted;
  eight bookmarks (every spell, the six schools, the warcries); a second sorting by what a spell is for (world map, offensive, buffs,
  debuffs, summoning); a spell's rank not in its name but in its line and as a mark on its picture; prompts for the art.
- **One book** (`SpellBookView`, Godot.UI `Books/`): the adventure map (`SpellBookPanel`), the hero screen (`SpellBookSection`) and the
  battle (`BattleSpellBookWindow`) show the same control, fed a `SpellBookContent`. A tooled leather cover with brass corners and two
  parchment pages drawn by `shaders/ui_spellbook.gdshader`; six spells a page in two columns, each its picture in a gilded frame, its plain
  name and a line (level, rank II or III, mana; in red ink why it cannot be cast now). The mana there is now beside a crystal on a small brass
  plaque at the foot (no name, no maximum; outside battle the tooltip adds the most mana), a wax seal (or Escape, C, a click beside the book) closes it; lifted page corners, the arrow keys, Page Up and Down and the wheel
  turn the pages. The whole book is laid out at one size and scaled to fit. The adventure map's separate spell buttons are gone.
- **Tabs** (top edge): All, then the categories (`SpellCategories`, Core): an adventure spell is the world map's; a battle spell's comes
  from its rank I effect (damage, a slaying, a zone that hurts: offensive; a buff, healing, reviving, moving, an own dispel, a sacrifice:
  buff; a curse, a dispel of the enemy's or of any spells, a zone that only blocks or darkens: debuff; a summon, a copy, raising the dead:
  summoning). Rally is a buff, Intimidate and Terror debuffs. The battle's book has no world map tab.
- **Bookmarks** (right edge): every spell together, the six schools in their order and the warcries (Primal Fury, ADR-067), always all
  eight in their places; one with nothing under the open tab is faded. A page shows its chapter's lines under the open tab. A book
  opens at every spell, or at the first chapter with anything (a hero of Primal Fury at its warcries). The Ledger of Ages and Eavesdrop
  read again for the week (rank III) stand beside their spells.
- **Rank**: the name is the spell's plain name; ranks II and III show in its line, in its tooltip and as a numeral on a gilded badge at
  its picture's lower right corner. The scripted input still names a spell with its rank ("Bless II (5 mana)").
- **Art** (`SpellBookArt`): twelve optional painted pieces `ui_spellbook_<id>.png` in `textures/ui/spellbook/`
  ([spellbook-prompts.md](../../docs/content/prompts/spellbook-prompts.md)); each one missing is drawn in code. A spell without its icon
  shows its school's emblem on its school's colour.
- **Mage guild**: keeps its own screen and look.
- **Tests**: `SpellCategoryTests` (a sample of every kind of effect, each category holding shipped spells, the warcries'). Looked at in the `game-action-buttons`, `game-magic`
  and `game-battle-magic` smoke runs.

### ADR-506: A short tooltip shows only on the status bar, whose line is always one line (owner, ADR-309, 2026-12-06)
**Status**: implemented (2026-12-06), superseded in part by ADR-685 (short artifact tips). The owner's note: tooltips broke the status line's labels; drop short tooltips where the status bar
is, and say such brief descriptions there.

- While a status bar shows, the popup of a tooltip of at most three lines and 120 characters (lines joined by " · ") is hidden as Godot
  adds it (`StatusBar` watches the tree for the `TooltipPanel` popup under its control); the status line says the same. Longer tooltips
  and artifacts' (the name in its rarity's colour) keep their popups. Tooltip texts are not touched, so the code that sets them is as before.
- The status line's detail is always one line: a description's line breaks become " · ", so the line never grows and moves what is on it.

### ADR-575: Game interface art direction (2026-12-14)

**Status**: accepted

Use Dark Court for shared game controls, Illuminated Manuscript for narrative and reading surfaces,
and Compact Command for data-heavy views. The three directions can coexist within a screen. Keep a
common meaning for selected items, focus and primary actions. The owner accepted the art directions.
Individual layouts, shared interaction proposals and rollout order remain under review in the
[game UI review](../../docs/papers/game-ui-review-2026-12-14.md).

### ADR-576: Shared game interface rules (2026-12-14)

**Status**: accepted. ADR-691 supersedes the default for control labels.

Adopt the seven [shared rules](../../docs/papers/game-ui-review-2026-12-14.md#accepted-shared-rules)
for window sizing, navigation, readability, interaction, economy, information and responsive layout.
Use the numeric readability targets for design and testing. This resolves the pending shared rules
in ADR-575. Individual screen layouts and implementation order remain under review.

### ADR-577: Main menu priorities (2026-12-14)

**Status**: accepted

Use the [approved main menu layout](../../docs/papers/game-ui-review-2026-12-14.md#screen-proposals).
Give a valid save a prominent Continue action, keep primary play options together and retain direct access
to secondary activities. Keep Quit separate to reduce accidental exits.

### ADR-602 Optional labels at explored entrances (2026-12-17)

**Implemented.** A building can enter memory when a player sees just one corner. Gate its floating
caption on exploration of the entrance, even on hover. Refresh captions on tile reveals because
the remembered object can stay unchanged. Store the preference locally, off by default. Keep editor
annotations and information cards independent of the preference.

### ADR-633: Cartographic minimap (2026-12-18)
**Status**: implemented. Supersedes the terrain, symbols and frame of ADR-309 in part. Extends ADR-261 and ADR-278.

The owner wants routes, obstacles and strategic sites to remain legible at HUD size. Keep the existing event-driven
layer and draw terrain, the camera footprint and symbols independently. Pack known ground and path links into
tile textures and sample them at display resolution. A changed tile affects its neighbours' slopes and path links.
Camera movement only redraws the clipped footprint.

Use the viewer's object memory and sight for both badges and terrain details. The editor sees the whole level.
Group symbols by their screen bounds, keeping the highest priority symbol at its own location. These choices do
not affect movement, visibility rules, saved games or the map format.

### ADR-642: Loading and screen transitions (2026-12-18)
**Status**: implemented. Extends ADR-540 and ADR-558.

Give long waits a painted loading screen and short page changes a motion preference. The owner chose
a Gothic direction with faded colours. Keep live labels separate from the paintings. The generator
reports completed stages from its profile, including concurrent attempts. Session replacement stays
synchronous so no command can reach a half-built world. Draw the loading layer explicitly between
construction stages, then fade it away while the map draws. The bar measures milestones, not time.

Prepare built-in scenario metadata off the UI thread, warm the first hero's hidden inventory and
queue model files for small local starting areas when memory permits. Keep viewer knowledge separate.
Keep less skips speculative loading to protect the initial video memory budget. Use a dark reveal
across battle boundaries and keep old town scenery only within a town switch.

### ADR-644: Reference resolutions for model generation (2026-12-19)
**Status**: implemented. Extends ADR-643 at the owner's request. ADR-648 supersedes the reference for briefs.

Budget non-interactive scenery at 1920 × 1080 and interactables at 2560 × 1440 at normal travel
zoom. The higher resolution reserves more detail for subjects that players inspect. Keep the 2 px²
area threshold and the existing [size bands](../../docs/technical/geometry.md#authoring-limits).
Set the reference in generation briefs and use it both for the fitted LOD0 cap and when measuring
the renderer's chosen LOD. Higher resolution can cause a finer LOD to be drawn. The
[calibrated inventory](../../docs/papers/geometry-2026-12-19.md) preserves the same source counts
for existing assets. These targets do not change game or editor display settings.

### ADR-653: Square army slots on the adventure map (2026-12-19)
**Status**: implemented. Supersedes the fixed slot proportions in ADR-309.

Use spare width in the bottom row to show more of each creature portrait. Give all seven slots a square
when the framed strip fits beside the other controls. Keep the compact width as the basis for clipping
and moving the actions up (ADR-315), so widening the slots never displaces a control.

### ADR-675: Spell costs and details stay within the open book (2026-12-20)
**Status**: implemented. Extends ADR-493 and preserves its cover, category tabs, school bookmarks and spell actions.

Keep six spell entries on the left page and use the free right page for the selected spell's information. Hover, focus or right-click selects
details; a left click casts or arms only an available entry. An unavailable entry remains inspectable and marked, and its complete reason
appears in red. Keep its actual cost visible in the list and details, including discounts, rather than replacing it with the refusal or a base
cost from the generic information sheet. Bound long notes and effects in a scroll view. Keep the category tabs, school bookmarks and tier picker
independent; reset the selected detail when a page or filter changes. Battle-only spells outside battle show their restriction without casting.

No rules or saved data change. Verify the 720p and 1080p game book renders, refusal text, and existing adventure and battle spell actions.

### ADR-678: Sortable kingdom, guild and intelligence reports (2026-12-20)
**Status**: implemented; final rendered check pending.

Use a shared, scrollable report table with visible sortable headings, named rows, units and explicit totals. Kingdom income rows show source and
detail, daily amounts or provider stock across all six resource columns; show zero as `0` and keep daily and stored totals outside sorting. Guild
rows name the category and unit and compare players by rank only: do not expose the balances used to calculate those ranks. Preserve tavern row
limits, the Den's full table and the tournament refusal.

Intelligence rows use only the event's report data, label the source and report day when supplied, and distinguish absent/unknown fields from known
zeroes. Keep Veil and Scouting count ranges and aggregate them as ranges rather than estimates. The event has no older per-object sighting timestamp;
do not infer one or persist a report history. If a Scouting snapshot has no day, show Unknown rather than the current day.

No rules, save format or protocol changes. Verify kingdom, guild and intelligence layouts and sorting at 720p and 1080p, including report source
and day labels and existing tournament/tavern gates.

### ADR-680: Game menu preferences, live previews and stable category actions (2026-12-20)
**Status**: implemented and verified in Godot.

Keep preferences in distinct general, Sound, Layout, Graphics and Combat categories, separate from Save/load. Long category pages scroll inside a
bounded viewport while the action footer remains in the same position. Reset category changes only that category; Apply persists the live changes,
and Resume (or Close before a game) leaves the panel and saves them. Before a game, expose Graphics, Sound and Layout without requiring a map.

Show a lightweight illustrative map/HUD in Layout and Graphics. It reflects the actual effective UI scale and mirrored side arrangement; Graphics
also indicates Atmosphere on or off. This preview communicates settings but is not an in-world scene or a performance simulation. Smoke checks cover
pre-game changes and category resets at 1280×720 and 1920×1080. Rendered frames at both sizes confirmed the preview changes and stable F10
footer across all five preference categories, with 150% scale and reset also checked at 1080p.

### ADR-683: Faction charges on adventure flags (2026-12-20)
**Status**: implemented. Extends ADR-211, ADR-301 and ADR-489.

Keep the town screen's convention on the map. A town's figure identifies its faction and the cloth identifies
its owner. Mines, dwellings and providers can change hands independently of the buildings around them. Use
the remembered owner's public starting faction for these flags. Looking up current towns could disclose a
capture through fog or give two sightings of the same owner different arms. Leave the cloth plain when
there is no faction to show. The editor can preview a fixed starting town before a game exists.

Sample the existing charge art on the moving cloth so it follows the folds and the mine's change of flag.
Mipmapped layers let every faction share one regional cloth batch. Tilt the fabric beyond its hoist so
the figure is legible from the [adventure camera](../../docs/design/presentation.md#adventure-map-readability).

### ADR-685: Anchored and pinned inspection (2026-12-20)
**Status**: implemented. Extends ADR-460 and supersedes the placement and dismissal rules in ADR-154 and the short artifact exception in ADR-506.

Use the same [information sheet](../../docs/design/presentation.md#information-windows) for a right click, the controller
and the action menu. A control's rectangle is a stable anchor regardless of where the pointer last rested. Keep long sheets
scrollable and allow one pinned snapshot so the player can compare it with another control without losing the source.
Dismiss it on handover so the next player cannot read it. Measure translated tips after hover details have loaded to keep
brief descriptions in the status bar and leave the larger sheet for deliberate inspection.

### ADR-687: Quest history and adventure cards (2026-12-20)
**Status**: implemented. Extends ADR-678 and ADR-686. Supersedes the notice and answer presentation in ADR-317. Superseded in part by ADR-754 for passive cards.

Keep the [stage a rival won](../../docs/design/adventure-map.md) as personal history. Replaying the same commands rebuilds it
without changing quest eligibility or the save digest. Use remembered entrances for navigation. Send each LAN seat only
its offered objectives, answer effects and opened puzzle cells relative to the frame. This keeps scripts, other stages
and the puzzle origin private. The view schema requires matching builds.

Use one [illustrated card](../../docs/design/presentation.md#camera-and-ui) for requests and reports. Selecting an answer
leaves the consequences available for comparison until confirmation. Queue passive results separately for each player
so movement and a follow-up question cannot discard a reward or obscure a required choice.

### ADR-691: Compact controls in UI reviews (2026-12-20)
**Status**: accepted. Extends ADR-204 and supersedes the control labelling default in ADR-576.

The shared recommendation to pair an icon with a verb encouraged duplicate captions. On the End turn tile,
the caption took space away from both the hourglass and the day markers. The status bar already carries the verb
and shortcut. Apply [Compact controls](../../docs/design/presentation.md#compact-controls) in design and in agent reviews.

Reviewers should test recognition at play size and check the status bar before recommending text. A comparison
table needs headings because the player reads several values at once. That distinction depends on the task,
so the agent instructions, playtest skill and invariant checklist carry the check.

### ADR-692: Pressed icons for exclusive game choices (2026-12-20)
**Status**: implemented. Extends ADR-691 and supersedes the formation controls in ADR-481.

The owner asked for the choice itself to show the selection. The radio ring beside each formation took room
from the diagram and left little space for the difference between the two icons. The shared button frame now
keeps a grouped selection inset while another button has focus. This also distinguishes the saved deployment
from a temporary preview. See [Compact controls](../../docs/design/presentation.md#compact-controls).

### ADR-696: Army controls and group spacing (2026-12-20)
**Status**: implemented with the spacing revision. Extends ADR-691.

The owner accepted [finding 04](../../docs/papers/game-ui-review-2026-12-20.md#accepted-improvements).
In the first sketch, the button bevels, enclosing frames and divider crowded one another. The town grid
already fits a narrow space and can be reused. Dismiss hero and Dismiss stack both resembled a crossed-out
stack, despite different losses. Use the [shared layout and icon rules](../../docs/design/presentation.md#compact-controls)
to keep actions recognisable in a row or grid and identify the target before confirmation.

### ADR-697: Player colour and selection feedback (2026-12-20)
**Status**: implemented. Extends ADR-692 and ADR-689.

The owner accepted [findings 05, 06 and 07](../../docs/papers/game-ui-review-2026-12-20.md#accepted-improvements).
Inconsistent outlines made different controls look more or less important. Apply the same
[player colour and highlight treatment](../../docs/design/presentation.md#compact-controls) across the game.
Marketplace needs stock counts and the trade quote during comparison. Exchange needs a single clear destination
and predicted results because moving an item and swapping two inventories have different effects.

### ADR-698: Adventure and replay symbols (2026-12-20)
**Status**: implemented for Quests and replay.

A rolled scroll could read as a telescope. The two replay jumps resembled playback controls and the takeover
button resembled a second Play button. The owner accepted the [quest and replay proposals](../../docs/papers/game-ui-review-2026-12-20.md#accepted-improvements).
Move is a separate [recognition study](../../docs/papers/game-ui-review-2026-12-20.md#move-reference).

### ADR-699: Compact actions and readable details (2026-12-20)
**Status**: implemented. Extends ADR-678, ADR-679, ADR-687, ADR-689 and ADR-691.

The owner accepted [both save proposals, findings 11–14 and the text references](../../docs/papers/game-ui-review-2026-12-20.md#accepted-improvements).
Distinct symbols help players recognise building types and distinguish deleting a record from resuming play.
Repeated record fields, selection summaries and oversized report windows make the extra information harder
to find. Players still need costs, outcomes, restrictions and explicit confirmations at the point of decision.
See [Compact controls](../../docs/design/presentation.md#compact-controls) and the [save browser](../../docs/design/victory-and-modes.md).

### ADR-700: Shared beige and command icon finishes (2026-12-20)
**Status**: implemented. Supersedes part of ADR-421. Extends ADR-697 and ADR-699. Resolves ICON-1.

The owner chose `#E0B060` after comparing the heading, title, selection and icon shades together.
[Compact controls](../../docs/design/presentation.md#compact-controls) share this accent so a change of
screen does not change the meaning of the highlight. Player colour takes precedence on selection.
The [two command finishes](../../docs/design/presentation.md#camera-and-ui) reuse one silhouette and
exchange the materials. Keeping Coloured as a separate option preserves existing preferences and
recognition of painted artwork. The Hall identifies types by stable building ids and dwellings by their
creatures, so different languages and upgrades need no new initials or artwork.

### ADR-754: Windows open when the hero arrives and hold the map; resources only on the status bar (owner, 2026-12-25)
**Status**: implemented. Supersedes ADR-687 for passive cards (movement no longer continues behind them, resources take none) and returns to ADR-317's choice of what needs a card. Extends ADR-465. Superseded in part by ADR-761 for the orders the map takes during a walk and the battle scene of the player's own hero, and by ADR-762 for two more windows.

The owner saw a pickup's window open before the hero reached the pile, and windows stacking up as the hero went on. The rules finish a
whole move at once and publish its events. The map then plays the walk, but the cards and questions followed the events. Three changes:

- **What gets a window.** Resources are frequent and need no answer, so they are a line on the status bar. Artifacts and visits that change
  the hero or ask something keep their card.
- **When it opens.** The windows a move brings wait on the clock that plays the walks, which already held back a visited object's screen
  (ADR-465). They wait only for the steps booked before them, so another person's hero on a simultaneous day does not delay them.
- **The map is held** from the click to the answer, not only while the window shows. A click during the walk would otherwise start a
  second move, whose window follows the first. An open question holds the HUD's buttons too, which used to open screens over it. The rules
  know nothing of this: a card is no pending decision, so replays, saves, LAN and the AI are unchanged.

The [current rules](../../docs/design/presentation/camera-and-ui.md#camera-and-ui) list the cards. `WalkPlayback`, `ArrivingQuestion` and
`NoticeQueue` hold the timing without the engine. A battle's scene still opens on the click unless the width is asked first: it is built from
the live battle and its events as they come, so holding it back means holding them back too. That is left on the [roadmap](../roadmap.md).

### ADR-755: The map card only over what another player holds, and a fixed heading over the skills (2026-12-24)

**Status**: implemented. Supersedes what the map's hover card shows in ADR-309 and ADR-636, the status bar's wording by ownership in
ADR-309, and the skills' focus caption in ADR-689.

The owner asked to cut tooltips that say too much or act as a second status bar. A card opened beside the pointer over every object
and hero on the map, with the name and any owner and yield, although the status bar already named and described the same thing. Under
the fog it added "(then)" to the owner and a line with the day of the last sighting. The heading over a hero's skills changed to the
skill under the pointer or in focus, which the status bar also named with its level.

Keep the card only for what another player holds, with the name and the owner, and only where the
[status bar](../../docs/design/presentation/camera-and-ui.md) has something else to tell: what a mine or dwelling gives, or the day a
remembered object was last seen. For another player's hero or town the owner chose "Owner: Red" on the status bar and no card. A garrison
follows them, having nothing else to tell. What a mine, dwelling or provider gives reads the same whoever holds it, after "Yours" for the
player's own, whose dwelling tells how many creatures wait instead. "When captured" is true of everything that can have an owner, so only a
town or garrison nobody holds, with nothing else to tell, still says "Yours when captured". The heading over the
[skills](../../docs/design/presentation/heroes-and-exchange.md) names the section and stays as it is. Other tooltips change as the owner
picks them.

### ADR-757: A tooltip adds only what the screen does not show (2026-12-25)

**Status**: implemented. Extends ADR-506, ADR-694 and ADR-755.
Supersedes the selected hero's card and the day in End turn's line in ADR-309, the group's points in a skill's tooltip in ADR-463, the list
of pieces in an artifact's tooltip in ADR-501, the rarity there in ADR-544 and the rank in a spell's tooltip in ADR-493.

The owner went through a list of the game's and the editor's tooltips and marked what to cut. Most of them repeated what stood beside
the pointer: the number inside a bar, a tile's own state, the name of the hero just picked, a button's caption. Others explained a click,
or listed every gesture of an army slot over the next slots. What was new among them, such as a limit or the reason for a refusal, was hard
to find.

Follow the [compact controls](../../docs/design/presentation/controls-and-navigation.md#compact-controls): name the thing, then add only
what the screen leaves open.

- **A name alone** has nothing after it on the status bar, nor the divider. Before, the latest message stood there and read as a
  description. The map's ground keeps the message beside its name, because a planned route's travel days belong to it.
- **Gestures** are on the buttons of the action strip, which do the same. An army slot gives its count and name.
- **What a whole relic gives**, each of its pieces, the rarity, a skill's highest level and its group's points are in the information window.
- **"Put on"** shows only when it tells more than the artifact's own bonus: something comes off, a set is completed or broken, a relic can
  be assembled, or the artifact cannot be worn.
- **In the editor** the browser's card keeps the stamp chosen last instead of following the pointer, because a stamp's tooltip describes it.

The owner kept the numbers under a hero's name as they were, with the total before its sources. Long descriptions still open as a tooltip,
and the bar still says how to open their information window (ADR-685).

### ADR-761: A player's hero walks a step at a time, and a new order interrupts it (owner, 2026-12-25)

**Status**: implemented. Supersedes in part ADR-754 (the map took no order from the click on, and the battle scene opened on the click). Extends ADR-465 and ADR-485.

The owner saw the gold counted before the hero had reached the pile, and wanted to send a walking hero somewhere else. Both had one cause.
The rules finished the whole route on the click, and the map played the walk afterwards. ADR-754 had made the windows wait for that
playback, but the resource bar, the sounds, the fog and the battle could not wait, and the hero had already arrived when the player
changed their mind.

Now the screen orders the walk one tile at a time. `HeroWalks` gives the next `StepHeroCommand` a frame before the last step has been
walked, so every result comes at its place on the way. A new destination, a key or an aimed spell takes over from the tile the hero has reached.
The [current rules](../../docs/design/presentation/controls-and-navigation.md#moving-a-hero) say what else happens during a walk.

- **Delaying each view until the hero arrives** was the other way. It needs a delay in every panel, sound and scene, and still cannot take a
  walk back.
- **One set of stop rules.** `RouteFollower` decides the next step and the end of the walk for both the stepwise walk and the whole route.
  The computer, instant speed and tools still use `MoveHeroCommand`. A test plays the same routes both ways and compares the state digests.
- **A deposit on the way** asks nothing (ADR-599), but a single step into its entrance would ask. So a step says when the route goes on:
  `Passing`. This is the only addition to the commands: record format 10 and LAN protocol 14. Older saves and replays play as before.
- **On a LAN** each step goes to the host. A client sends the next one early by the time the last one took to come back. A step that
  spends movement does not count towards the client's command budget (ADR-525), which was set for one command a click.
- **On a simultaneous day** another person's hero walks at the same time as this screen's. Behind each other, two walks made of single steps
  would slow one another down more and more.
- **End turn** waits for the walk instead of cutting it off, because the player has already decided where the hero goes. An order and what
  waits for it last until the turn ends, never into the next day.
- **What stays.** The computer's heroes move in whole routes, so a battle they start in sight (ADR-760) still opens before their walk is shown
  ([roadmap](../roadmap.md)).

### ADR-762: A lookout's view and a town's gift are lines on the status bar (owner, 2026-12-26)

**Status**: implemented. Supersedes in part ADR-754 (both had a card). Answers HUD-3.

The [window review](../../docs/papers/map-window-review-2026-12-25.md#could-become-a-status-line) listed ten simple actions that still opened
a window. The owner chose two: looking out from an observatory, a Magi's window or the Crypt (4), and entering an own town with a unique
building (10). The other eight keep theirs. The [current rules](../../docs/design/presentation/camera-and-ui.md#camera-and-ui) list both kinds.

- **A bought map** goes with the lookouts, because a cartographer shows its level through the same event. The line names the level.
- **One line for one moment.** The bar holds a single line, and a Magi's window reveals an area for each Eye of its colour. So
  `StatusLines` tells what comes at the same moment together, the same words once.
- **A gift without a visit.** A town also gives to a hero who stands there when the turn starts, is hired there or sees the building finished.
  Those are lines too. A turn may start with news as well, so the gift comes behind news still on the bar. For a player who does not
  have the screen it waits beside the news, and later news does not replace it.
- **Known limit.** The bar describes what the pointer is over before it shows a message. A gift at the start of a turn stays covered while the
  pointer still rests on End turn, as news does. The bar also cuts off what does not fit, so several gifts at the start of one turn may not
  all be readable on a small screen. The hero screen shows what each hero has.
