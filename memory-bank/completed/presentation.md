# Presentation delivery history

### Presentation and UI (ADR-116)
- [x] Built: icon prompts and the list of missing mechanics (ADR-116)
- [x] Stack health bars in battle: the top creature's hit points against its full health, green over 50 %, yellow 21–50 %, red 20 % and
      below (ADR-118, ADR-145)
- [x] Dividing obstacles: cliffs or walls of 6–12 cells that split the field partly, at least two gaps, flyers pass over; on highlands,
      rough, rocky and subterranean ground, one battle in three, never in sieges or banks (ADR-118, ADR-146)
- [x] More scenery on random maps (trees, rocks and the like, denser by zone terrain; ADR-077's scenery, ADR-157)
- [x] Spacing pass: shared margins and gaps for every panel, no font or theme change; first (ADR-118, ADR-163)
- [x] Configurable layout: initiative bar, minimap corner, hero and town lists, action buttons' corner; a "Layout" tab, kept in the player's settings (ADR-118, ADR-156, ADR-210)
- [x] Information windows (right-click) for creatures, heroes, skills, spells, artifacts, buildings and map objects; "detailed tooltips", off by default (ADR-118, ADR-154)
- [x] Information windows for the kingdom overview, the tavern and the decision prompts (ADR-178)
- [x] Information windows on touch: a finger held still opens the window, a tap clicks, a moved finger drags (ADR-154, ADR-190)
- [x] Fullscreen: a "Window mode" setting (Windowed / Fullscreen), Alt+Enter (ADR-186)
- [x] Set the [game's windowed startup size](../../docs/design/presentation.md#camera-and-ui) and preserve the existing smoke test coordinates.
- [x] Short resource amounts: gold over 999 999 as "321.7m", other resources over 9 999 as "31.7k", across the UI (ADR-186)
- [x] A status bar along the bottom of the adventure map (16:9 wide at most): tooltips and labels on the left, resources on the right (ADR-186)
- [x] Decision prompts, notices and alerts in the centre of the screen (ADR-186)
- [x] A bigger new-game screen with tabs: Scenarios, Random maps, Arenas, Campaign; map list, details and players, options (ADR-201)
- [x] Two icon looks, coloured and aluminium, chosen per icon (ADR-421): the Icons and Cursors settings, `IconLibrary` and `IconPlaces`,
      the icon files by scope, look and area, icon-prompts.md with a coloured or aluminium twin of every sheet drawn both ways; attack an
      axe, damage the crossed swords
- [x] Icon, cursor and spell prompts as 2 × 2 sheets, an icon drawn both ways on one paired sheet (coloured above, aluminium below),
      one detail rule per group (ADR-423)
- [x] Faction crests beside the faction's name across the UI (ADR-211)
- [x] The faction's charge on the town screen's banners in the player's colour, the garrison hero's banner too (ADR-211, ADR-301)
- [x] Faction charges on adventure flags for towns, mines, dwellings and resource providers (ADR-211, ADR-683)
- [x] Icon-only buttons (48 px in bars and panels, 32 px in windows), their label and hotkey on the status bar (ADR-204)
- [x] A status bar on the battle, town and hero screens and the screens before a game (ADR-204)
- [x] Map lists on the new-game screen sorted by name or size and filtered by size, kept in the settings (ADR-204)
- [x] The difficulty as a row of five chess-piece buttons on the new-game screen, the piece on the victory screen and the leaderboard; the level's
      name stands in until the pieces are drawn (ADR-204, ADR-225, ADR-227)
- [x] Difficulty levels renamed Easy … Master (old names moved up one; map v41, saves v5 and ranking v2 read old names), no "Map
      default": the map's own difficulty or Normal preselected, its description on the status bar (ADR-225, ADR-227)
- [x] New-game options tidied: fog "Permanent reveal" / "Refog", no refog margin, turn timer checkbox with minutes, seed only in debug
      builds, hero limit beside the fog (ADR-225)
- [x] New-game players: "+" / "−" for a random map's players, a colour choice per player (`Player.Colour`), the town as a 2 × 4 crest panel (ADR-225, ADR-227)
- [x] An "×" at the top right closes the new-game screen (no Back); every window's "×" in its top-right corner (ADR-225)
- [x] The calendar on the adventure map's status bar right of the resources; no "Turn: <player>" label (ADR-225)
- [x] Cursors: the cursor for what is under the pointer (core resolvers, adventure map and battle), system cursors standing in (ADR-204)
- [x] The cursor images for menus and the adventure map (sets 1–3 of [cursor-prompts.md](../../docs/content/prompts/cursor-prompts.md), ADR-204)
- [x] The battle cursor images (sets 4–7; set 5 mirrors set 4) (ADR-204)
- [x] The days a move takes drawn on the move cursor (ADR-204)
- [x] The cursor images of sets 1–3 again, in grey iron instead of brown and bronze, and drawn realistically (ADR-245, ADR-248)
- [x] The icons and crests already generated (tiers A and B, the heraldry crests) again, painted realistically instead of as
      cartoons (ADR-248; done 2026-11-21, the icons since redrawn by ADR-312 and ADR-421)
- [x] The puzzle map's pictures (the eight playable factions) and its frame, shown on the closed pieces (ADR-140, ADR-245)
- [x] The art from the new prompt files that is in, with its views: the 36 spell icons, the creature portraits, the hero portraits but
      Bestiary's, the town icons walled and as villages, the town skies (ADR-245)
- [x] Road, river and environment prompts as one ready block a strip, a model or a material (ADR-426)
- [x] Apply the 128 approved creature portraits from the [portrait review](../../docs/content/art/creature-portrait-review-2026-12-15.csv).
- [x] Apply the 26 new approvals from the [second portrait review](../../docs/content/art/creature-portrait-review-2026-12-15-round2.csv).
- [x] Apply the final 58 changes and verify all 173 [approved creature portraits](../../docs/content/art/creature-portrait-review-2026-12-15-round3.csv).
- [x] Main menu priorities and conditional Continue (ADR-577).
- [x] New game and scenario browser with one searchable list, cached map preview and setup summary (ADR-676).
- [x] Random map and player setup with separate generation settings, player rows, advanced rules under Details and preserved settings for retry (ADR-674).
  - [x] Fix the [category, player table and footer](../../docs/papers/game-ui-review-2026-12-20.md#setup-fix). Verify the player rows at 720p and 1080p and click Start with Details open at 720p.
- [x] Arena and tournament setup shares the Random Map player-row order. Show match details beside the rows, with Tournament restrictions separate. Checked at 720p and 1080p.
- [x] Multiplayer browser, LAN lobby, chat and pause. Group connection status, host, seats and readiness; mark the local seat, name waiting players and explain why, preserve chat through joining and keep Leave separate from Ready (ADR-677; rendered review open).
- [x] Load, save and replay selection. Compact map, player, day, time and compatibility columns, selected previews and named overwrite and delete prompts (ADR-679, ADR-681).
- [x] Replay controls and takeover. One day-marked scrub bar, speed and event stepping, with separate takeover and branch explanations (ADR-679).
- [x] Leaderboard, records, victory and defeat. Result, player and score or day above graphs with named markers, turns and statistics. Watch replays, advance or return (ADR-681).
  - [x] Square End Turn hourglass and day markers ([ADR-310](../decisions/presentation.md#adr-310-the-adventure-huds-frames-drawn-by-a-shader-a-bevelled-dark-panel-with-a-lit-worn-grey-rim-slots-sunk-in-the-panel-opacity-a-setting-adr-191-adr-294-adr-309-owner-2026-11-24)).
- [x] Hero exchange and garrison transfer. Mirrored inventories, named direction and selection, both outcomes, separate Transfer All, Split, Undo and Done, with dragging and modifier shortcuts ([ADR-689](../decisions/presentation.md#adr-689-hero-and-exchange-previews-2026-12-20)).
- [x] Hero formation, skills, war machines and dismissal. Deployment preview, skill names and levels on focus, machine availability and separate dismissal with a named loss list ([ADR-689](../decisions/presentation.md#adr-689-hero-and-exchange-previews-2026-12-20)).
- [x] Spellbook and spell details. Keep separate school and tier filters, show costs, mark unavailable spells and explain why; details stay on the free page ([ADR-675](../decisions/presentation.md#adr-675-spell-costs-and-details-stay-within-the-open-book-2026-12-20)).
- [x] Kingdom, intelligence and thieves’ guild. Use sortable tables with named rows, units and totals; keep unknown scouting values distinct from zero and show report source/day ([ADR-678](../decisions/presentation.md#adr-678-sortable-kingdom-guild-and-intelligence-reports-2026-12-20)).
- [x] Quest log, adventure intelligence and puzzle map. Group active, completed and failed objectives, show requirements, costs and rewards, limit jumps to explored positions and keep the final clue hidden until every obelisk is visited ([ADR-687](../decisions/presentation.md#adr-687-quest-history-and-adventure-cards-2026-12-20)).
- [x] Decisions, pickups, site visits and notices. Shared illustrated cards keep labeled consequences visible through selection and confirmation. Each player's passive outcomes wait for acknowledgement ([ADR-687](../decisions/presentation.md#adr-687-quest-history-and-adventure-cards-2026-12-20)). Windows open as the hero arrives and hold the map; resources are a status line ([ADR-754](../decisions/presentation-interface.md#adr-754-windows-open-when-the-hero-arrives-and-hold-the-map-resources-only-on-the-status-bar-owner-2026-12-25)), and so are a lookout's view and a town's gift ([ADR-762](../decisions/presentation-interface.md#adr-762-a-lookouts-view-and-a-towns-gift-are-lines-on-the-status-bar-owner-2026-12-26)).
- [x] Town view, town switching and loading. Only show the town name while loading.
- [x] Mage guild and tavern. Use a compact spell shelf in the Mage Guild and explain why each locked tier is unavailable. Leave the tavern unchanged.
- [x] Marketplace and gifts. Use a compact Give → Receive layout with equal resource pickers (128 × 128 icons in two rows of three on each side), a central exchange rate and amount, and live balances before and after the trade. Show the recipient above the gift controls.
- [x] Recruitment, external dwellings and caravans (ADR-688). Preserve the recruitment illustration and reuse its stack and quantity controls. Show available stock, next growth, destination, arrival time and total cost before hiring or dispatching.
- [x] Blacksmith, governor and undead transformer (ADR-688). Show machine ownership and prices consistently. Compare the current governor’s benefits with the candidate’s before appointment. Preview input and output stacks with owner labels and require confirmation before irreversible conversion.
- [x] Battle stack details, spells and combat controls. Only move Retreat and Surrender away from routine combat actions.
- [x] Auto-combat, battle report and combat settings (ADR-684). Align both armies’ losses in rows and show rewards and the next action. Explain when players can resume manual control. Keep battle speed and animation controls separate from strategic settings.
- [x] Tooltips, context menus and information windows (ADR-685). Show short tooltips in the status bar. Anchor larger information windows beside the control. Use one consistent inspection gesture and offer a way to keep details open.
- [x] Show the map's hover card only to name the owner of what another player holds, and keep the heading over a hero's skills fixed. The status bar says the rest: what a thing gives, the owner of a hero, town or garrison, and the day a remembered object was last seen (ADR-755).
- [x] Cut the game's and the editor's tooltips to what the screen does not show, as the owner marked them: a name alone on the status bar, gestures on the action buttons, longer descriptions in the information windows (ADR-757).
- [x] Apply [compact controls](../../docs/design/presentation.md#compact-controls) in agent instructions, playtests and UI reviews (ADR-691).
- [x] Show exclusive game choices with pressed icon buttons and keep the chosen formation distinct from a preview in a narrow grid (ADR-692).
- [x] Unify selection and highlight rims in the player's colour, with beige as the fallback. Check thickness and glow across the UI (ADR-697).
- [x] Apply Marketplace 06 and Exchange 07 to the resource tiles, quote, transfer groups and swaps (ADR-697).
- [x] Apply Quests 08 and Replay 09 (ADR-698).
- [x] Fix Exchange's duplicate instruction and outline the receiving backpack once. Check both directions, the hovered slot, split and Undo.
- [x] Apply both save improvements (10), selectable consequence rows (11) and reports sized to their contents (12). Preserve the [text references](../../docs/papers/game-ui-review-2026-12-20.md#accepted-improvements) (ADR-699).
- [x] Apply the shared beige, both metal finishes and Hall placeholders (13). Keep restrictions visible on compact war machine slots (14) (ADR-699, ADR-700).
- [x] Remove nearby duplicate titles and shortcuts, starting with Quick combat and Split. Check that the warning or refusal stays visible (ADR-694).
- [x] Apply [battle control decision 01](../../docs/papers/game-ui-review-2026-12-20.md#accepted-improvements) to Retreat, Surrender and Wait. Check Quick combat recognition at play size (ADR-694).
- [x] Apply [town decision 02](../../docs/papers/game-ui-review-2026-12-20.md#accepted-improvements) to the recruitment icons and match both bulk buttons to the town service grid (ADR-695).
- [x] Apply [army decision 04](../../docs/papers/game-ui-review-2026-12-20.md#accepted-improvements) across hero, exchange and town. Check One against Singles and Dismiss stack against Dismiss hero, in a row and in the two-column grid (ADR-696).
- [x] Zone atmospheres, seeded template choices, painting and live preview (ADR-574)
- [x] Rolling terrain, meadow colours, blended ground boundaries and wet shorelines (ADR-573)
- [x] Terrain-specific light and dark patches on adventure land (ADR-589)
- [x] Distinct patch shapes for each adventure land surface (ADR-591)
- [x] Correct lighting on mirrored scenery in the game and editor (ADR-594)
- [x] Animated hero selection by faction pair in the owner's colour (ADR-595)
- [x] Meandering rivers with recessed beds, shoreline scenery, whitewater, springs, pools and fords (ADR-598)
- [x] Curved roads with shaped beds, regional shoulders, ruts, worn paving and wider junctions (ADR-572, ADR-600)
- [x] Scenery drawn as its models by ground family, the nearest family standing in; the owner's 24 rocks and 8 dead trees in (ADR-429)
- [x] Environment prompts one file a category in `environment/`; walkable ground clutter prompts, the five shared pieces and three or
      four of each terrain's own (ADR-441)
- [x] The ground clutter's models in the view: the nature packs' grasses, flowers and reeds chosen per terrain and square, the
      pebbles and bones from the earlier models and the packs' remains (ADR-554)
- [x] Melee direction in battle: the side to strike from by the pointer's place in the cell (8 sides), the stand cells highlighted (ADR-204)

### Town screen overhaul (ADR-246; [plan](../../docs/papers/town-screen-plan.md), questions TOWN-14 … TOWN-23 answered)
- [x] Step 0a: answers to TOWN-14 … TOWN-23 (ADR-291, ADR-292)
- [x] Step 0: the greybox shell of the new screen (`--town-screen=new`); Haven's style frame and the look-dev spike (ADR-294; the
      budget numbers on the reference PC and the Deck still to measure)
- [x] Step 1: UI foundation: fonts, nine-slice frames, `CostLabel`, `SliderDialog`, the swap and spread commands, `ArmyBar` (drag,
      split, swap), `CreatureCard`, `BuildingTile`, hotkeys and focus order (ADR-294; the owner picks one of the two font pairings)
- [x] Step 2: core read models and the TOWN-17 rules (Recruit all, Upgrade all, dismiss, rename, rumours, any-pair trade, sending to
      teammates); the windows over a 2D main screen (Hall, Recruitment, Mage guild, Tavern, Marketplace, Blacksmith, Fort, Caravan,
      the rest); the bars; previous / next town; `TownPanel` to the harness only (ADR-296)
- [x] Step 3: the 3D town scene in greybox for the eight playable towns: plots and their states, streets and walls, camera, hover and
      pick, construction scene, arrival, loading ahead, budget (the budget's measurement on the reference PC and the Deck still to do)
      - [x] Task 1: `TownScene3D` behind the bars, plots from the layout scenes, greybox blocks, hover and pick; Haven's layout (ADR-297)
      - [x] Task 2: greybox layouts for the eight towns after their key paintings, the layout check in the game (`game-town-layouts`), the painting as the sky (ADR-300)
      - [x] Task 3: plot states (scaffolding, citizens' homes), walls as the siege has them, streets by the town hall, banners and the garrison hero's banner (ADR-301)
      - [x] Task 4: the camera: turned ±25°, zoomed in two steps, easing toward a building behind its window (ADR-302)
      - [x] Task 5: hover and pick: the bronze outline, name and state, unused land picked, the ring of plots, "Show in town" (ADR-304)
      - [x] Task 6: the construction scene: the building rising through its scaffolding in dust, by the speed setting (ADR-304)
      - [x] Task 7: arrival and loading: the fade through black into the hero shot, the layout loaded ahead on a route or at the turn's start (ADR-306)
      - [x] Task 8: the budget overlay (F3, `--budget`), the budget set from the greybox towns at 1440p, a layout's resources let go (ADR-308)
### Adventure HUD redesign (ADR-309; [plan](../../docs/papers/adventure-hud-plan.md#plan), HUD-1 and HUD-2 answered in ADR-317; closed)
- [x] Step 1: the decisions recorded (ADR-309); the two open points moved to HUD-1 and HUD-2, answered (ADR-317: the notice cards,
      a card waiting for its player's turn, a lost town or hero on the status line)
- [x] Step 2: core models (layout mirrored flag, UI scale, hero card, town build state, descriptions by ownership, route days, hotkeys)
      - [x] The fully built rule (`BuildingTree.IsFullyBuilt`) and the route's end action (`AdventureCursors.RouteEndOf`)
      - [x] The layout as a mirrored flag (`LayoutSettings.Mirrored`, `HudArrangement`; older layouts load as the default or its mirror;
            the side panel follows it) and the UI scale (`InterfaceSettings.UiScalePercent`)
      - [x] The hero card (`HeroCard`) and the descriptions by ownership (`MapDescriptions`)
      - [x] Route days (`RouteDays`), the hotkey table (`AdventureHotkeys`) and End turn's question (`EndTurnCheck`)
- [x] Startup graphics and sound settings, muted debug defaults, complete war machine icons, contextual cursors and pickups timed to arrival.
- [x] Show FPS automatically in debug builds of the game.
- [x] Share scenery geometry across terrain finishes and wall lengths (ADR-579). Keep fog of war independent of the map colour grade.
- [x] Step 3: the HUD rebuilt on the flat theme (the town list's build mark, the replay bar's icons and the level
      icons on Switch level already in)
      - [x] The top resource bar (`ResourceTopBar`) and the status bar's subject and detail
      - [x] The turn banner and timer pill, the minimap's caption, zoom buttons, frame and pictograms, the hero and town lists
      - [x] Pan the adventure map smoothly within and across tiles by dragging on the minimap.
      - [x] Show relief, paths, clustered strategic symbols, remembered sites and the clipped camera frame in both minimaps (ADR-633).
      - [x] The bottom row (hero card, army strip, 2×5 action grid, End turn's hourglass and question), the route's day colours and arrival status
      - [x] Use square army slots when all seven fit beside the other adventure controls (ADR-653).
      - [x] D1 route wisps and terrain-aligned V2 action markers (ADR-581)
      - [x] Adventure map readability guidelines and rendered review checklist (ADR-582)
      - [x] Hero and guard visibility, grass blockers, pickup silhouettes and road contrast (ADR-583)
      - [x] Sixteen pickup models, artifact tier effects and caption cleanup (ADR-587)
      - [x] Optional object labels at explored entrances, including on hover (ADR-602)
      - [x] Animated campfire, faceted sulfur, polished coins and glassy crystal pickups
      - [x] Resource piles share mine animations and collectables glow softly under the fog mask (ADR-615)
      - [x] Individual map models for all 117 catalog artifacts with shared inventory colours (ADR-592)
      - [x] Four strength tiers including Treasure and a separate green set colour (ADR-596)
      - [x] The map's hover card, the question card with its picture, notices with Continue, the dim behind questions and the pause card, the chat by the town list
      - [x] The replay bar's day slider; the army strip cut with a fade on narrow screens; the UI scale on the Layout tab, applied
- [x] Step 4: checked at every target size, UI scale and mirror (the scale lowered on small windows; under ~1,000 px of UI width the
      action buttons move up above the row and the army strip takes their place, ADR-315)
- [x] Step 5: the painted pieces (icon sheets 30–33 cut into `textures/ui/icons/`; the 17 question pictures in
      `textures/ui/questions/`)
      - [x] The HUD's frames drawn by a shader instead (ADR-310): panels, slots and buttons; the panel opacity on the Layout tab
      - [x] The same frames for every window, dialog, tooltip, card and button of the game; the rest of the theme in its grey (ADR-311)
- [x] Step 6: the battle HUD's mockups drawn, a decision table with recommendations, the restyle planned
      ([battle-hud-plan.md](../../docs/papers/battle-hud-plan.md)); the owner's decisions are its step 1

### Battle HUD restyle (ADR-314; [plan](../../docs/papers/battle-hud-plan.md#plan))
- [x] Step 1: the owner's decisions recorded (ADR-314, 2026-11-26)
- [x] Step 2: Core: the attack estimate (kills as a range, the return blow named), the battle's hotkey table, the spell book's rows with
      the warcries, the opponent hero by Scouting, the combat settings, the stack panel and the result's summary
- [x] Step 3: the HUD rebuilt in the bevel frames, the 4 × 2 action grid with Combat settings and Menu
      - [x] `BattleHudLayout`, the side and round plates, the timeline, the stack panel, the action grid, the spell book and combat
            settings windows
      - [x] Show square battle timeline slots when the full order fits (ADR-657).
      - [x] The log growing on hover, the chat's place, the status bar's prompt and estimate (`BattleHoverLine`); deployment and the
            result windows (`BattleLossRow`, the field dimmed); the narrow form, the replay viewer and the LAN wait
- [x] Step 4: checked at every target size and UI scale; battle smokes, a LAN battle, the budget
- [x] Step 5: the painted pieces and the battle part of presentation.md
      - [x] The bevel shader's divider, the cut icons on the buttons, the stack panel's and mana's icons; sheet 34 written, generated
            and cut
      - [x] The battle part of presentation.md: its battle screen section

### Hero and exchange screens (ADR-407; [plan](../../docs/papers/hero-screen-plan.md#plan), HXS-1 … HXS-13 answered)
- [x] Show male and female Might and Magic paper dolls behind the original artifact slots on both screens (ADR-701, ADR-704).
- [x] Bring the feet closer together and leave empty artifact cells blank (ADR-707).
- [x] Give both Magic robes tailored openings and fit all four figures to adult proportions (ADR-708).
- [x] Stack war machines above miscellaneous artifacts and enlarge the hero figure (ADR-710).
- [x] Separate the two groups and share their layout with both exchange heroes (ADR-712).
- [x] Place actions beside the boots and let players inspect both spell books in exchange (ADR-714).
- [x] Step 0: the owner's answers to HXS-1 … HXS-12 and the rarity tints (ADR-407); the mockups are optional
- [x] Step 1: Core: the army arrangements, artifact and machine transfers, the exchange's revert, dismissing a hero, the stat sources,
  artifact compare and rarity (`ArrangeArmyCommand` with `ArmyArrangements`, `TransferArtifactsCommand`, `UnequipAllCommand`,
  `GiveWarMachinesCommand`, `RevertExchangeCommand`, `OpenTownExchangeCommand`, `HeroStatSources`, `ArtifactWearPreview`, `ArtifactOrder`,
  `ArtifactRarity`, `DismissHeroCommand` with `HeroDismissal`)
- [x] Step 2: the shared widgets: the army row's shortcuts and action strip (`ArmyBarGroup.Arrange` / `Dismiss` with
  `ArmyArrangementPreview`, `ArmyActionStrip`, also on the town screen's bottom bar, the split dialog's quick buttons), the artifact tile
  with rarity tints (`ArtifactTile`, `RarityMark`), paper doll, backpack grid and portrait card (`PaperDoll`, `BackpackGrid`,
  `HeroPortraitCard`)
- [x] Step 3: the hero screen on one page, with Dismiss hero (`HeroScreenPanel` behind `--hero-screen=new`: the columns, bottom row, hero
  strip and tabs, the drop marks, double click, slot filter and compare tooltip, the stat sources, level-ups and specialty, Dismiss hero,
  `HeroScreenKeys`, the focus order and the status bar's keys; `game-hero-screen`)
- [x] Step 4: the exchange screen with its spine; the exchange in a town (`ExchangeScreenPanel` behind `--hero-screen=new`: the mirrored
  panels, the spine greyed by `ArmyArrangementPreview` and `ExchangeTransferPreview`, `ExchangeScreenKeys`, the hover badges, Revert; the
  town screen's Exchange; `game-exchange`, `game-town-exchange`)
- [x] Step 5: checked at every size, mirrored and on the controller; the old screens and `--hero-screen` retired; the docs; the
  owner's layout notes (ADR-460, ADR-461)
- [x] The owner's second round on the reworked screen: 72 px artifacts, the close button on the resources' bar, panel padding, whole skill
  groups, the backpack's scroll bar only when needed (ADR-463); army formations, loose and tight, with ARM-5's icon prompts (ADR-462)
### Random map density ([plan](../../docs/papers/map-density-plan.md#plan), ADR-417)
- [x] Step 0: the owner's answers to RMG-14 … RMG-22: every recommendation (ADR-417, 2026-11-29)
- [x] Step 1: density measures (`MapDensity`, `sim density`, the Seeds tab) and today's baseline (2026-11-29)
- [x] Step 2: free paths, obstacle fill and large scenery (`ZonePaths`, `ObstacleFiller`, ADR-416; 2026-11-29)
- [x] Step 3: treasure density, piles and guards (template format v11, `TreasurePiles`, pockets; ADR-418, 2026-11-29)
- [x] Step 4: new object families (map dwellings, spell boxes, signs; Seer's Huts; ADR-419, 2026-11-29)
- [x] Step 5: the map's monster strength on the new-game screen, the editor's Generate panel and `sim generate --monsters` (ADR-420, 2026-11-29)
- [x] Step 6: the eight shipped templates retuned to densities, the guard thresholds, the density target in `sim maps` and the Seeds tab; AI games before and after (ADR-422, 2026-11-29)
- [x] Step 7: four new templates (Three Crowns, Six Banners, Frostheart, Deep Roots), twelve in all (ADR-424, 2026-11-29)
- [x] Step 8: the view: scenery culled by square, ground clutter with its setting, the editor's timing on a dense 192 map, the large
  scenery's art prompts for the owner's review (ADR-425, 2026-11-29)
- [x] After step 8: mirrored zones keep their landmarks, the step 8 review's fixes, the walk bound's margin (ADR-427, 2026-11-29)
### Editor overhaul (ADR-247, ADR-250; [plan](../../docs/papers/editor-plan.md#implementation-plan), EDIT-1 … EDIT-12 answered)
- [x] Step 0a: answers to EDIT-1 … EDIT-12 (ADR-250: the proposals)
- [x] Step 1: the shell: regions, tools as classes, the command registry with the menus and the toolbar (built: `EditorWorkspace`,
      `IEditorTool`, `CommandRegistry`, the history's steps and `UndoTo`, Problems / History / Output, the status bar, `IsDirty`, `FileService` with the file dialogs, recent files, the
      unsaved marker, autosave and crash recovery, `CommandPalette`, `PreferencesWindow`, the compact theme and placeholder icons,
      the Map / Template tabs; plan tasks 1 to 12)
- [x] Step 2: selection and editing (`MapSelection`, the Select tool with marquee, filter and multi-select, Delete, Move with its
      ghost, `MapFragment` with copy, cut, paste and duplicate, brushes with size, shape, line and fill, erase by kind, scatter,
      scenery rotation and mirroring (map format 43), resize / crop / shift, stamps; plan tasks 1 to 10; ADR-251, ADR-252)
- [x] Step 3: browser, inspector and map content (the browser with categories, search, favourites, recent, stamps and thumbnails;
      the inspector in sections with jump links, multi-edit and picture pickers; the map settings window; rumours, allowed factions,
      object names, custom heroes (map format 44); the Texts tab; the new-map wizard and the empty state; content picked from pictures
      everywhere; plan tasks 1 to 10; ADR-253 to ADR-259, ADR-281)
- [x] Step 4: minimap, go to, bookmarks, layers and overlays, fix-its, the fairness report, play-test from the editor (the editor's
      camera with framing and bookmarks, the minimap and Go to, layers, the map analysis in the core, the overlays, fix-its, the
      fairness report and the exports, play-test with cheats; plan tasks 1 to 8; ADR-260 to ADR-267)
- [x] Pan smoothly from the editor minimap while keeping the chosen point centred between the panels.
- [x] Step 5: the template workspace: undo, zone cards, multi-select and copy, presets, mirror tools, preview, Generate many
      (template undo, the template's files, the graph's cards, grid and align, multi-select and copy, mirror tools, the full inspector
      and zone presets, the preview and Generate many; plan tasks 1 to 8; ADR-268 to ADR-274)
- [x] Step 6: F1 help, sample maps, UI scale, shortcut editor, performance on 256 × 256, a scripted first use, the plan's target list
      ticked (the shortcut editor, F1 help, sample maps, UI scale and contrast, the timing on 256 × 256, the scripted first use and its
      fixes, the close with a key and a status-bar hint for every tool; plan tasks 1 to 7; ADR-275 to ADR-280)
- [x] The plan's check (ADR-282): side bars with a button per panel, one panel per region under a header, the compact tool palette,
      the scroll bar's room kept (a hang at some widths), Find (Ctrl+F), Go to by id, the orthographic top-down view, the icon prompts
      for what had none
- [x] The Measure tool (U, ADR-283): the game's route between two clicked tiles drawn by day, its steps, points and days for the
      movement points picked
- [x] Context menus from the command registry (the map, a browser entry, a panel) and the Object tool's random variant and road
      snapping (ADR-286)
- [x] The other level ghosted in the map view (View > Ghost the other level, with the minimap) and the height brush's falloff
      (ADR-287)
- [x] The editor icons of sheets C4, C7, C12 and C13 drawn and cut
- [x] The editor app's `Main` as composition and input mapping only: its commands, menus and windows in one composer per area
      (ADR-288)
- [x] The plan's second check (ADR-290): gate links drawn as arrows, Escape drops the selection or the tool, a problem's click selects
      the culprit, the fairness numbers in the background, the Monster and Hero tools' ghost, the owner on the status bar, Test on the
      toolbar

### Platform and art
- [x] Built: speed settings (ADR-095, UI-1)
- [x] Smooth fog (ADR-099, ADR-176, ADR-179): a soft fade from the visible to the hidden area; objects half under the fog show their explored part
      correctly (rendering only, the rules keep cell-by-cell visibility), opening as the hero walks
- [x] Add Parchment alongside Dark and sunlit Clouds, with slate-blue remembered land and dated sightings under Refog (ADR-636).
- [x] Give Dark the Celestial Abyss sky with drifting dust, filaments, veils, violet nebulae, layered stars and occasional meteors.
- [x] Terrain (ADR-183): heightmapped landscape, one mesh a level, with a splat shader and blended biome transitions (by height, ADR-200); the grid only as an
      overlay, a setting (off by default in the game, a "Grid" box in the editor)
- [x] Relief in the map (ADR-181, ADR-182, [plan](../../docs/papers/relief-plan.md) steps 1–2): per-corner heights in 1/8 cell widths, the terrain
      height table, map format v39; older and code-built maps get their terrains' blended heights; read by nothing in the rules
- [x] Relief in the generator (plan step 3): terrain heights blended over ~3 tiles, seeded noise (none on shallow water and ice, dunes on
      sand), ground levelled under objects; generator version 10
- [x] Relief in the 3D map (plan step 4): the ground mesh, objects, heroes, paths, the grid overlay and the fog at the ground's height;
      picking a tile on a slope
- [x] Relief in the editor (plan step 5): raise, lower, level and smooth; "Heights from terrain"; "Auto height"; levelling on placement;
      clamped to the limits, undoable
- [x] Water and cliffs (ADR-478): a water surface over shallow and deep beds, cliffs rising from the walkable ground with crags, lakes as
      water on random maps, the walkable ground shown smooth; map format v48, generator version 23
- [x] The cliff picture (`cliff.png` and its maps, ADR-478)
- [x] The lake bed picture (`lake_bed.png`) and the water surface's waves (`water_normal.png`, ADR-478)
- [x] Eight water shader presets, with travelling crests and broken shoreline foam on temperate and tropical water
- [x] Generator v34 and the shared game and editor view select water by shoreline terrain and scenery (ADR-580)
- [x] UI theme (ADR-191): dark slate and bronze; the HoMM-style side panel (minimap, lists, actions) on the right or left, or off; the
      status bar (ADR-186)
- [x] Audio system (ADR-486): event-driven effects, music by screen, ambient beds by the ground, the Sound tab's five volumes; stand-in
      sounds made in code until files arrive in `audio/`
- [x] Motion and atmosphere (ADR-485, ADR-487 … ADR-489): eased hero walks and a gliding camera; spell bursts, sparkles, dust, smoke,
      fireflies; SSAO, valley mist, a colour grade by the ground, bloom, cloud shadows; wind sway, lapping water, birds, banners; the
      week's light (dawn on day 1, dusk on day 7)
- [x] End-of-game summary and records (ADR-490, ADR-491): weekly army, gold and territory graphs and a statistics table; 20
      achievements and the lifetime statistics under Leaderboard
- [x] The spell book as an open book (ADR-493): leather, parchment and gilt drawn in a shader, category tabs (world map, offensive,
      buffs, debuffs, summoning), eight chapter bookmarks (every spell, six schools, warcries), ranks on a badge; one book for the map, the
      hero screen and the battle; the mage guild keeps its look
- [x] Spell book art: the twelve painted pieces of spellbook-prompts.md (`textures/ui/spellbook/`, imported with mipmaps)
- [x] Spell icons for the 66 spells without one (prompts SPL-13 … SPL-30 in spell-icon-prompts.md): all 102 in (2026-12-06), every school
  on its dark backdrop (Chaos's SPL-9 and SPL-10 and Death's and Shadow's sheets redrawn, the better of each second take kept)
- [x] Shader warm-up (ADR-494): every way the world draws something drawn once out of sight as a game begins; no pipeline compiles in
      play (`--pipelines` measures it)
- [x] Localisation pipeline (ADR-496): keyed text tables in Core per language, Godot's `TranslationServer` fed from them, a Language
      setting, the pseudo-language; the main menu, the game menu, the end screen, the leaderboard and the achievements moved
- [x] The other screens' lines in the text tables (ADR-756): the new-game, HUD, hero, town and battle screens, the information sheets,
      refusals, question cards, LAN notices, the editor and the map generator's findings; a rule gives its reason as a key
- [x] Five languages beside English and a language picker above the settings' tabs (ADR-773): the content's names and stories looked up by
      their English wording, the body's bold for the headings in Cyrillic
- [x] Automated AI-vs-AI balance (ADR-495): `sim balance` plays every faction pairing from both seats; win rates with 95 % intervals
- [x] Creature worth by fights to the end (ADR-507): tiers 1–3 of the playable towns scaled down to tier 4 at 2.5 per tier, upgrades ×1.15 (never below their base), growth in range, the Inferno tier-4 lines swapped; `sim worth`
- [x] Tier-4 growth 2 and 2.5 with a half growth (ADR-509), the lines and upgrades tuned to ADR-507
- [x] The owner's combat roles (ADR-513): 44 creatures' shots, throwers without the melee penalty, three shooters made melee, placeholder
      spells; a creature caster picks among its spells (ADR-514); magic channel (Familiar) and blinding attack (Unicorn) (ADR-515)
- [x] Battles between computers open only [where the player sees them](../../docs/design/presentation/battle.md#battle-screen) (ADR-760), so the computers' turn no longer stops for each one in the fog
