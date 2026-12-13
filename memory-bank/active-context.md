# Active context

**As of 2026-12-14.** Refresh this file at the end of every piece of work: replace, do not append.

## Where the project is
Phases 0–4 are done and closed out (ADR-114, ADR-117). Phase 5 (content and polish) is in progress: magic, sieges, relics, map events,
the owner's missing-mechanics picks, the arena and LAN multiplayer are built. Phase 6 has begun: campaigns and story events (ADR-241,
ADR-242). The November refactoring plan is closed (ADR-226; the plan is in [docs/papers](../docs/papers/refactoring-plan-2026-11.md)).
Detail: [roadmap.md](roadmap.md).

## Last work
- The model tools in the repository (ADR-565, 2026-12-14): the packs' notes kept in `tools/model-packs/` (66 packs) by the intake;
  `tools/scenery-rows.py` appends catalog rows from a spec, footprints from the packs' outlines; `simplify-models.py --keep` and
  `tools/compare-models.py` render each simplified model beside its original; development.md's "Outside the repository" and
  "Working with agents".
- The ridges and red-rock models (ADR-564, 2026-12-14): ten more packs (96 models) for the wasteland, rocky ground, sand and the
  cursed lands: 22 scrub, 17 blight and graveyard pieces, 7 treeline stands, 11 outcrops, 7 deadwood, cacti and skeletons, a
  new kind, the butte (8 red-rock formations, weight 1, so a wasteland zone stays mostly dead trees and craters), and 24 clutter pieces; rocky ground's plant gap
  filled. 31 models simplified (334 k → 267 k triangles). Generator v33; work counts pinned again (duel 370 → 339 commands, 6 → 5
  battles; ffa-4 404 → 397, 9 → 13); generator 33's map within every count budget (game 1.46 M primitives at the pan's peak, editor
  8.18 M and 1,345 MB). Smoke `editor-ridges`, `game-ridges`.
- Models simplified, budgets raised (ADR-563, 2026-12-13): the owner's budgets (game 1,000 draw calls and 2 M primitives; editor
  11 M primitives and 1.9 GB) and `tools/simplify-models.py` (gltfpack, `npm install -g gltfpack`): 115 heavy models, set 4's
  obstacles first, 1.65 M → 1.24 M triangles within 0.5 % of their shape, checked by rendering each beside its original; leaf-card
  crowns and two grassy clutter pieces left as made. Generator 32's map now within every count budget (game 1.46 M primitives at the
  pan's peak, editor 8.25 M and 1,264 MB).
- The thin grounds' models (ADR-562, 2026-12-13): twelve more packs (122 models). The scrub (15) on sand, beach and wasteland, the
  shore (7) on the beach, the blight (21) and graveyard (22, weight 3) on the cursed lands, eight outcrops and a fallen wyrm; 48 clutter pieces of
  stones, shells, bones, driftwood, fungi and plants. Every ground now draws the clutter kinds its catalog pieces dress (flowers on
  twelve more grounds); the clutter always reads the light texture set, one file a model. Generator v32; work counts pinned again
  (duel 343 → 370 commands, 5 → 6 battles; ffa-4 371 → 404, 10 → 9). Its budgets settled by ADR-563.
  [environment-gaps.md](../docs/content/environment-gaps.md) updated. Smoke `editor-shores`, `game-shores`.
- The fells and backwater models (ADR-561, 2026-12-13): eight more packs (72 models). The backwater (28 pieces) on shallow water and
  swamp, seated at the water's surface by the catalog's new `seat` column; tors and treeline stands (13 each) for the tundra and the
  cold grounds; the Tundra Stones and two heath stones as stony clutter (`pebbles`) of tundra, highlands, rough, rocky ground, snow,
  stone circles and forest floor, three kinds a square at most; six heath plants. Generator v31; work counts pinned again (duel 334 → 343 commands, 6 → 5 battles; ffa-4 398 → 371,
  12 → 10). [environment-gaps.md](../docs/content/environment-gaps.md) updated. Smoke `editor-fells`, `game-fells`.
- The village models (ADR-560, 2026-12-13): Medieval Hamlet II–IV and Rural Equipment I–II taken in like the nature packs (30 models:
  18 `building_*` in the hamlet, 12 `rural_*` in a new farmyard kind, 3 a fill, drawn twice as often by a building). A mirrored zone on
  other ground had swapped its first zone's rocks and craters for buildings (26 in a swamp start of Deep Roots); a piece now gives way
  to its own kind first, and a zone's copy, cover and fill count toward one cap and its seals toward another (`ObstacleFiller.Substitutes`,
  `TreasurePlacer.ZoneContext.Seals`). Generator v30; work counts pinned again (duel 384 → 334 commands, 9 → 6 battles; ffa-4 356 →
  398, 11 → 12). Smoke `editor-village`, `game-village`.
- Mine prompts (2026-12-13): [mine-prompts.md](../docs/content/prompts/mine-prompts.md), the mines' 3D rules (3 × 2, the entrance low,
  the back-middle spot left for the game's banner) and ready blocks for the ore mine, the abandoned ore mine and the ore deposit
  (`object_mine_ore.glb` and so on); the other five mines still to write.
- The owner's answers of 2026-12-13 (ADR-556 … ADR-559), three built by agents side by side:
  - CONT-2 (ADR-556): the Behemoth and Ancient Behemoth Medium (3×3); Large only for the five great Dragon Utopia dragons and the
    Bone, Ghost and Lich Dragon (8 of 189). `sim towns`: Stronghold 56 % to 51 % overall.
  - RMG-23 (ADR-557): each mine rolls none, one, two or three piles of its own resource (20 / 40 / 30 / 10 %, mirrored zones alike)
    beside its entrance, each a day of its output, the way in kept open; treasure for the fairness check, no pile of a band, left at
    their day by the treasure repair and following a mine swap (`SettlementPlacer`, `GeneratedMap.MinePiles`, `FairnessRepairs`); the
    template's `minePiles` switch (format v13, on by default; the inspector's "Piles by mines"). Generator v29; attempts a map 1.37
    against 1.39 without the piles over 240 seeds; work counts pinned again (duel 403 → 384 commands, 10 → 9 battles; ffa-4 359 → 356,
    3 → 11).
  - TOWN-24 (ADR-558): `InterfaceSettings.Memory` (Auto, Keep more, Keep less) and the engine-free `MemoryPolicy` / `MemoryUse`
    (Core.Domain/Presentation; `MemoryPolicies` reads the machine). The town scene keeps the layouts of the factions at this screen
    (`KeptTownLayouts`, `PrepareLater`), up to 8 by free memory, loading one more only within 1 GB of video memory; a layout not kept
    opens behind "Loading the town…" (`TownLoadingPanel`). perf-game `-Memory` / `-Switches`; smoke `game-town-loading`,
    `game-town-budget-kept`.
  - CONT-4 (ADR-559): [departures.md](../docs/design/departures.md) is "Eternal Wars beside HoMM5 and Olden Era": ten areas, each a
    table and why we differ, Olden Era as of its Early Access (patch 0.82) with † on facts no official source confirms, and ten open
    twists that can become open questions.
  - Open: the roadmap's "Left by them" under these lines.
- The nature packs (ADR-554, ADR-555, 2026-12-13): the owner's model packs, generated with ChatGPT (set 1: woodland, conifers, tropical, desert,
  wetland, winter, wasteland and others; set 2: creature remains, giant skeletons, a medieval hamlet) imported by
  `tools/nature-models.py` into `models/nature/` and new `models/clutter/` plants, 286 models catalogued in
  `src/Core/data/scenery-models.csv` (role, scenery row or clutter kind, several terrains each, facing, weight, scale).
  `SceneryArt` / `SceneryDressing` (Core.Domain) dress each scenery piece from its tile's hash, nothing saved: sized ±10 %,
  turned freely (front-facing models ±45°, large ones along their footprint); `SceneryModels` draws trees and obstacles 18 %
  larger and turns on the vertex colours the packs rely on (`TintByVertices`). `ClutterModels` picks each square's grasses,
  flowers and reeds per terrain. The old trees, forests, dead trees and plant clutter are gone; rocks and the mineral clutter
  stay. The generator keeps like with like (`SceneryNeighbourhood`) and caps skeletons at 1 and hamlet buildings at 3 a fill
  (`SceneryPlacer.MostOf`); generator v28, `GeneratedMaps.txt` and both `WorkCounts` pinned again; `MirroredZones_AreFilledAlike`
  allows ±4. Ember March, Towns, Frostfang Pass and Four Banners carry the new scenery (`BuiltInSceneryTests`: terrains, no
  validator errors, the same entrances reachable). Smoke: `editor-nature`, `editor-nature-remains`, `game-nature` on
  `tools/smoke/nature.ewmap.json`. The benchmark map costs more primitives and video memory (the game 1.23 M and about 720 MB, the
  editor 6.45 M and about 940 MB) at the same GPU time; budgets set a tenth over (`GameTimings`, `EditorTimings`; ADR-554's
  "Measured"). Open: the roadmap's "Left by the nature packs".
- The fourth code review's Phase 4, the UI's allocations (ADR-543 … ADR-546, 2026-12-12;
  [plan](../docs/papers/code-health-plan-2026-12-11.md), "Phase 4: what the measurements showed"): measured first, and the
  plan's reasons were again partly wrong (a material a frame cost 3–15 % of a screen's draw calls; the cost was a bevel update
  queued on every `ThemeChanged`). Every `BevelFrame` of a kind shares one material and sends its own values as instance
  uniforms (colours as `Vector4`; at most 4,096 frames alive at Godot's default buffer, about 550 in the game); `ThemedBevels`
  looks at a control once a frame; `TreeWatch` (Godot.Shared) is the one `NodeAdded` handler (`Add<T>` / `Remove<T>`).
  `ArtifactTile` shares its rim and ring boxes and works its tooltip's details out on first hover or focus; `BattleTimeline`
  builds at the frame's end when the order changed. The town screen refreshes whole only on its town and owner, a decision or
  the turn; each part and window takes `TownScreenEvents.OnBuildings` itself, and a build closes the window at once when its
  construction scene will play; `TownListPanel` and `HeroListPanel` wait while hidden (`OnlyWhileShown`). New Guard tests,
  `UiSourceScanTests` over `SourceTree` (the sources read once, comments and literal text blanked): no direct `.Subscribe` in
  the Godot tiers, no `Refresh…` / `Rebuild…` in a burst event's handler, no `new StyleBox…` / `new ShaderMaterial` where it
  runs again, the whole validator only in its three places, and literal English counted a UI file: every allow-list is a count
  with a reason and only shrinks, so new UI text goes through the text table or fails the guard. Smoke: `game-artifact-tooltip`,
  `game-town-hall-open`. Nothing a player sees changed.
- The owner's answers and notes of 2026-12-12 (ADR-547 … ADR-553), built by five agents side by side on Phase 3:
  - EVT-7 (ADR-547): a map event's Build skips a line's dwelling the 7-of-9 rule has closed and builds a second Capitol; the
    validator's "Event problems" warn about a Build it will skip (`MapEventChecks`, `MapEventBuildTests`).
  - CMB-14 (ADR-548): the battle AI weighs a creature's heal like a damage spell, the wound of the stack's top creature up to one
    round's regrowth against the caster's own shot (`BattleAi.CreatureCasts.cs`, `HealWorth`): computer Druids cast Regrowth 0.5
    times a battle (0.02); `sim battle` prints the creatures' casts.
  - AI-1 (ADR-549): the adventure AI's targets are the objects its player remembers, the monsters it weighs those remembered there,
    out of sight at the count last seen (`Recollection.Remembers`, `MonsterSighting`); refog games as long as before; without the
    refog the pinned digests held and 4 of 56 sim games differ (a monster on unexplored ground). `AiMemoryTests`.
  - MAP-39 (ADR-550, ADR-551): a template holds its maps to each fairness measure as `Enforced`, `Advisory` or `Off` (template
    format v12, `TemplateFairness`, the template inspector's rows, notes on the new-game screen, Generate tab, preview and Seeds
    tab; Eight kingdoms' treasure advisory); gaps up to 8 % beyond the band are repaired without touching a tile before an attempt
    is thrown away (`FairnessRepairs`: treasure amounts, mine swaps, guard counts; `GeneratedMap.Repairs`). Generator v27;
    1.71 → 1.33 attempts a map over the plan's 190.
  - CONT-8 (ADR-552): `tools/model-textures.py` writes each textured model's light copy into its folder's `256/` (pictures at most
    256 px; `ModelTextureFilesTests` fails on a model added without it); High draws the full set, Medium and Low the light one, read
    when a map loads (`ModelTextureSets`, `GraphicsLevel.ModelTextures`); the editor's "Model textures" preference. The scenery's
    textures 117–125 → 8–15 MB of video memory; the editor's frame is triangles, not textures.
  - The owner's UI notes (ADR-553): the shoot cursor's badge shows the share of damage a shot keeps (`ShotFactor`, `CursorBadge`;
    `--show-cursor` for smoke shots, `game-shot-factor`); a green check mark in the town list for a town that built today
    (`BuildingTree.MarkOf`); hero portraits as tall as town pictures (`UiSizes.ListPictureHeight`); war machines in colour, silver
    only for an empty slot (`HeroIcons.EmptyMachineSlot`).
  - Asked: RMG-23 (resource piles at a mine's entrance, the owner's new note). Open: the roadmap's "Left by them". Phase 4 of the
    fourth review (ADR-543 … ADR-546) is merged after this by its own session.
- The fourth code review's Phase 3, the core's hot paths (ADR-537 … ADR-542, 2026-12-12;
  [plan](../docs/papers/code-health-plan-2026-12-11.md), "Phase 3: what the measurements showed"): each part profiled first, and
  again most suspects were small (the road search 8.5 % of an attempt, `Explore` 3 % of a turn, the battle's reach key 0.4 %).
  The generator makes the 256² ffa-8 map in 2.4–3.6 s with every map as it was (`Neighbours`, bucket searches, fairness beside
  the relief, two attempts side by side: amends ADR-424). A path search asks a tile's rule once; the battle's reach is a
  `ReachMap` on arrays; the event bus keeps a handler array an event type and a publish allocates nothing; hero lookups go
  through `GameState.FindHero`. Allocation tests (G6): `HotPathAllocationTests`, `BattleAllocationTests`,
  `EventBusAllocationTests`, with the helper `Allocations.Of`. Random maps are made in a `BackgroundJob<T>` (new-game screen,
  the editor's Generate tab; smoke inputs have `wait:<words>`); the editor validates only in the Problems panel. A player's
  memory carries an object's look (`ObjectLook`, `MapCaptions`; `KnownObject.Live` for the editor), and with `RouteView.Owner`
  routes are planned over that memory through a `RouteMap`, the walk meeting the real map step by step
  (`RouteRules.Holds`, `HeroMovementService`), and a reveal records the objects it shows (`ObjectMemory.Shown`);
  `FogInvarianceTests` has no skipped case. The memory is in no save and no digest;
  LAN builds before and after refuse each other (schema hash). The one rule change: the AI plans without seeing through the
  fog, so `WorkCounts.duel.txt` and `WorkCounts.ffa-4.txt` were pinned again, and under refog it plays slower (duels a mean of
  59 days against 52). MAP-39 and AI-1 answered since (ADR-549 … ADR-551); open: the plan's "Open after Phase 3".
- The fourth code review's Phase 2, the frame (ADR-529 … ADR-536, 2026-12-12;
  [plan](../docs/papers/code-health-plan-2026-12-11.md), "Phase 2: what the measurements showed"): each part measured first, and
  the plan's suspects were mostly wrong (the frame was the terrain's shader and its shadow pass, not the objects; the editor's
  stroke redid the whole level twice a frame). On the 256² map the game runs at 109–113 fps with the default settings and starts
  in 5.4–7.1 s, a hot-seat switch takes 222–279 ms at worst (`GameTimings.SwitchBudgetMs` 400), the editor paints at 32–42 fps.
  New: `PieceMeshes` and `LastingEffects` (map objects), the ground's shadow casters, `FogReach`, `GraphicsLevel` with the menu's
  Graphics setting, `AutosaveSnapshot`, `DigestWriter`, the incremental `ShownRelief`, `PictureWarmup`, `tools/probes.ps1`.
  Open: about one run in five holds frames at 19–24 ms for a reason not found; the editor at 60 fps and the scenery models'
  weight (CONT-8), the start's margin, the probes' timer (the owner's to register).
- The fourth code review's Phase 1, bugs and security (ADR-522 … ADR-528, 2026-12-12;
  [plan](../docs/papers/code-health-plan-2026-12-11.md), "Phase 1: what the tests showed"): an object id is given once
  (`GameState.HighestObjectId`, map format v49); digest version 4 writes a pending decision whole (older records check by their own
  version); a view's failure no longer stops the rules (`ViewFailures`: thrown after the log and the settle); the LAN host refuses
  host-only commands, the rules refuse a command that changes nothing, 100 commands a colour in 20 s; names and paths from files
  only through `SafePath`, every format read strictly, `HostileFileTests` mutating every sample (`EW_HOSTILE_FULL=1` for all of
  them); template ceilings (`TemplateLimits`); the Undead Transformer, garrison heroes in conditions, the cursor under fog, the
  unseen gatekeeper, next week's growth, the chronicle's credit; an editor autosave offer stays until answered (Restore, Discard,
  Later); the Events panel keeps typing (`TypedFields`); the Terrain tool's terrains are swatches; `EngineExit.FinalizeGarbage` at
  each app's quit. A record written before digest version 4 passes over the refusal of a command that changes nothing
  (`GameRecordDocument.PassesOver`), so saves of older builds holding one still load. Smoke scripts can check a text (`expect:`). The guard's hook skips agents' worktrees (an agent runs
  `sh tools/guard.sh` by hand). Open: routes are planned over the live map under the fog (three skipped cases of
  `FogInvarianceTests`) and the map view's captions read the live object, both with Phase 3; hero ids are reused in the editor;
  S7. Next: Phase 2 (the frame).
- The fourth code review's Phase 0 (ADR-521, 2026-12-11; [plan](../docs/papers/code-health-plan-2026-12-11.md) with the baselines):
  the two exit leaks fixed (the tavern book, a prospect's hero card); render loads with budgets in `perf-game.ps1` and
  `perf-editor.ps1`; the AI's work counters pinned (`WorkCountPinTests`; `CI= EW_UPDATE_PINNED=1` rewrites them when a change is
  meant); `sim generate --profile` by stage and two speed limits in CI; the size ratchet; banned APIs in the core (RS0030);
  `tools/guard.sh` with the `Category=Guard` tests, run by a hook after an agent's edits; the `invariant-reviewer` agent; a
  switch's time by view handler (`HandlerTimes`). The smoke suite: 230 of 236 on the last full run, the three information-window
  ones fixed since; `editor-first-use` and a flaky `battle-hud` crash at exit were left to Phase 1. Found on the way: the editor paints the benchmark map at 1.5 fps (72–81 in ADR-425), and a switch is
  its views' handlers (the objects redrawn for the next person, the autosave inside End turn), not the atmosphere. The smoke and perf scripts run silent unless `-Sound`. MAP-38 answered: a map
  garrison that changes hands reveals the ground around it (ADR-520, to build). Asked: CMB-14 (the computer's Druids and Regrowth),
  EVT-7 (a map event's Build and the building rules).
- The Bestiary (ADR-519, 2026-12-07): players read "Bestiary" (`BuiltInMapObjects.TownName`; the id stays `swamp-bestiary`), the docs
  say it too; the Shaman and Witch Doctor (`swamp-bestiary.shaman`, `…witch-doctor`) are its tier-2 class-A line and the Jungle Horror
  and Terror (`neutral.jungle-horror`, `…jungle-terror`) neutral; the Shaman's health 24 and fight values 153 / 177 by `sim worth`;
  Mudjaw (Archery) and Murrok (Warcry) prefer the Shaman; portraits and the town scene's plot renamed; generator version 26.
- The owner's preferred creatures (ADR-518, 2026-12-07): Haven's tier-4 lines swapped among Cyprian Vey, Osric Brand, Gerrit Hale and
  Elodie Marsh, the Dungeon's Shadow Mistress and Manticore among Vorn, Phyrra, Vhaeris and Lyrthas; Sesha and Valeska Rune swapped;
  thirteen campaign heroes prefer another line than the hero they copy (`heroes.csv` notes, `hero-roster.md`'s Copies column);
  campaign heroes may prefer a tier-5 line (the Conflux's void elementals, Dragon Utopia's dragons).
- The recruitment window in three columns (ADR-516, 2026-12-06): the nine lines in five tier rows sized to the frame's full-height
  `WindowFrame.Side` (unbuilt faded, selectable), the picked one's `CreatureCard` (`portrait: false`, `tier: false`, `UpgradedChanged`)
  with Recruit and Recruit all, its portrait at 512 px on `CreatureIcons.Backdrop`. Smoke `game-town-recruit`. The quick recruitment row
  keeps its size after a recruit; map smoke and sparkles drawn under the fog of war.
- The owner's combat roles (ADR-513, 2026-12-06): 44 creatures changed in `creatures.csv` from the owner's roles page: shot counts, new
  shooters (throwers with no Melee Penalty), Wight, Wraith and Ice Elemental melee, placeholder spells (Smite, Weakness, Firebolt, …; the
  list is in spells.md), the Seraph without mind immunity (five rules). Several spells per creature caster (ADR-514):
  `BattleMagic.CreatureSpells`, the spell id on `BattleCreatureCastCommand` / `CreatureCastAction` (none: the first by id), the AI weighs
  each, the battle HUD a column per spell (up to three). `MagicChannel` (Familiar 20 %) and `BlindOnHit` (Unicorn 20 %) (ADR-515;
  `BattleManaChanneled`, `BattleBlindingHit`). The Druids cast Regrowth instead of Call Lightning (ADR-517). Tests: `CreatureSpellChoiceTests`. Open: fight values and growth not re-measured for the
  new roles (ADR-507's `sim worth`); the battle HUD's spell columns not yet seen in Godot.
- A half growth (ADR-509, 2026-12-06): `growth` 2.5 is 2 and 3 in alternate weeks (`CreatureDefinition.GrowthIn`, `HalfGrowth`;
  `TownRules.WeeklyGrowth` takes the week's date); tier 4 grows 2 (Pit Fiend, Treant, Naga) or 2.5 (the rest, the Roc from 5), tuned to
  ADR-507 with every upgrade ×1.16–1.21; tier-4 fight values moved by the measured worth.
- Creature worth by fights to the end (ADR-507, 2026-12-06): tier 4 the mark and each tier below 2.5 times weaker, as `StackDuel`
  (Core.Domain/Battles) measures it and `sim worth` prints it; tiers 1–3 of the eight playable towns scaled down in `creatures.csv`
  (health and damage), upgrades ×1.15 and never below their base (eight have their base's stats), growth into the owner's ranges
  (Goblin, Harpy, Iron Golem, Minotaur, Jungle Horror), the Inferno tier-4 lines swapped (Pit Fiend the stronger), fight values moved by
  the measured worth (tier 1 about half); the prologue's armies scaled to keep their strength against its neutrals;
  `MapGenerator.Version` 25 and the pins redone; two smoke maps' hero armies trimmed so their wolves still fight. The prologue's AI game
  stalls on seed 1 (the two main armies, 1.2 : 1, keep each other home from day 16 with no income to grow on; seeds 2–8 win by day 12),
  so its test runs seeds 2 and 3. Open: ADR-507's list (tier 5, seven ability upgrades over their band).
- The town screen reworked (ADR-504, 2026-12-06): no top bar (close on the resource bar, the towns floating as the adventure map's
  `TownListPanel`, no notices, no renaming here); one bottom bar of icon grids (`TownScreenPanel.GridButton`; the strip's `AsIcons`), the
  quick recruitment row (`ShowQuickRecruit`, seven cells), Upgrade all and Recruit all; the 28 town icons (TWN-1 … TWN-7) cut into
  `game/both/{colour,alu}/town/`. The exchange's armies in one row with the strip between them, the tavern's army as a read-only
  `ArmyBar` (ADR-505). Short tooltips on the status bar only, its line always one line (ADR-506, `StatusBar.HideShortTip`). Smoke
  `game-town-tooltips` added; `game-town-open`, `game-town-recruit` updated. Open: renaming a town has no place on the screen now;
  Recruit all has no icon of its own.
- The exchange screen laid out as the hero screen (ADR-503, 2026-12-06): `ExchangeHeroPanel` builds each side of the hero screen's panels
  and sections (card with header and skill table, doll with machines and backpack, army at the foot), mirrored on the right; the portrait
  card's compact mode and `HeroSkillStripSection` removed. Smoke `game-exchange*`, `exchange-screen-*` (points and targets updated).
- The tavern's sheet as the hero screen's card (ADR-500, 2026-12-06): `TavernRules.Prospect` (the hero as Hire brings it, not added to the
  game) shown by `TavernCard` with `HeroPortraitCard`, the skills as `HeroSkillIconsSection.Cell` tiles, spell, artifact (spell book, war
  machine) and army columns. Smoke `game-hire-hero`. The card without portrait, morale, luck, scouting or bars, narrow, experience, mana
  and movement as stats and the tiles under them with the starting spell; no Spells section; the spell-book tile opens the book (ADR-508,
  `HeroPortraitCard(prospect: true)`, smoke `game-tavern-book`). Attunement-specialist mages start with own magic and attunement
  (ADR-510); every spell-book mage starts with one spell, the roster's `spell` column for those without a spell specialty (ADR-511).
  The sheet's boxes fixed: the skills beside the card scrolling, the army under them, the artifacts (as large) under it scrolling
  sideways; the window as wide as its content (ADR-512).
- Relics' and sets' descriptions in their pieces' tooltips and information (ADR-501, 2026-12-06): `InfoSheets.ArtifactWhole`; under the doll
  only Join and Take apart. Smoke `game-hero-screen`.
- Starter armies of equal worth (ADR-499, 2026-12-06): `TavernRules.StarterArmy` (2000 fight value: the preferred creature for half, the
  town's tier-1 creature for the rest) for hires, returning heroes, placeholders, carried heroes and the editor's `HeroArmyFix`.
- The hero screen's skills as 80 px tiles packed close without names, the level on the spell book's rank badge (ADR-502, 2026-12-06;
  `HeroSkillIconsSection`, `SpellCell.DrawRankBadge`); the preferred creature and specialty tiles as wide as the portrait.
- Release builds (ADR-498, 2026-12-05): `tools/build-release.ps1` exports a commit for Windows x64 from a temporary worktree after
  `dotnet test`, checks the exported game starts a new game, and zips it into `build/release/`; the "Windows Desktop" preset is in
  `src/Apps/EternalWars.Game/export_presets.cfg`; the `release-build` skill (`.claude/skills/`) drives it. Not yet: other platforms,
  an icon, version numbers, signing.
- Towns fill their footprint (ADR-497, 2026-12-05): `PlaceholderLooks.Town` builds a cut-cornered curtain wall on the 7 × 7 outline with
  eight towers, a set-back gatehouse, a citadel, a landmark per faction, streets and a market square, drawn at 93 % (`Kit.ScaleAbout`) so
  nothing reaches a free cell. Ember March's draw calls about 566 → 1,000 of 2,000. Smoke `editor-towns`, `game-towns`.
- The spell book as an open book (ADR-493, 2026-12-05): `SpellBookView` (Godot.UI `Books/`) for the adventure map, the hero screen and
  the battle (the mage guild untouched; `AdventureSpellButtons` removed): leather and parchment in `ui_spellbook.gdshader`, category
  tabs from `SpellCategories` (Core), eight bookmarks (every spell, the six schools, the warcries; faded when empty under the open tab),
  plain names with ranks II / III on a badge and in the line. Its twelve painted pieces (`spellbook-prompts.md`) are in
  `textures/ui/spellbook/` (imported with mipmaps, the book drawn with mipmap filtering; the medallion reaches 12 px past the frame,
  the names below it). Smoke `game-action-buttons`, `game-magic`, `game-battle-magic` pass.
- Invariant review of ADR-462 … ADR-496 (2026-12-05), fixed: a game begun from inside another (Play again, a replay's seek, a replayed
  simultaneous day) no longer has its music, ambience and sky reset by the old one's exit; a battle that ends the game leaves its result's
  music on; a veiled hero's steps and unexplored ground's terrain (ambience, colour grade) are no longer heard or shown; the battle's
  opening sound plays; the chronicle keeps each turn slot's battle apart (a simultaneous day credited one player's battle to another);
  `records.json` is added to only when read whole (a corrupt one kept as `.bak`, a locked or newer one left alone); the spell book's pages
  reset when it closes mid-turn, the hero screen's arrows turn its pages and C closes it, the week-long "again" lines no longer need the
  spell still known. Doc fixes: ADR-475 (a townless player risks any target), ADR-474's ford, ADR-490 (a LAN client's chronicle is partial).
  Open: a LAN client counts a map and colour once (the seed is hidden: needs a game id from the host); a LAN client's chronicle; a
  remembered monster's figure read from live state (`MapObjectsView`); the hearing rules still in `AudioComposer`.
- Shader warm-up, balance runs and localisation (ADR-494 … ADR-496, 2026-12-05): `ShaderWarmup` draws one hidden copy of every way the
  world is drawn as a game begins (cold-cache pipeline compiles moved from frame 72 of play into the warm-up; `--pipelines`,
  `--no-warmup`). `sim balance` plays every faction pairing from both seats (`Balance`; first run on duel: Necropolis weak at 21 %, the
  first seat 41 %). Text tables in Core (`TextTable`, `TextCatalog`, `Texts`; `src/Core/data/text/en.csv`), `TextTranslation` feeding
  Godot's `TranslationServer`, a Language setting, the pseudo-language; the main menu, game menu, end screen, leaderboard and
  achievements moved to keys. Smoke `game-pseudo`; `game-save-load`'s clicks moved with the taller game menu.
- Placeholder looks (ADR-492, 2026-12-05): the objects without art are built of shapes on their footprint (`PlaceholderLooks`): walled
  towns by faction, mines' hills and adits, the buildings, the scenery kinds; `ModelPart` adds pyramids, gable roofs, flattened spheres
  and turns; `MapObjectsView` batches every piece by shape and size. New-game screen: a map's fixed starting hero shows faded in a Hero
  column (`MapPreviewHero`).
- End-of-game summary and records (ADR-490, ADR-491, 2026-12-05): `GameState.Chronicle` (`ChronicleService`) keeps each player's weekly
  standing (army fight value, gold, territory) and tallies; the result screen shows army, gold and territory graphs (`ChronicleChart`), a
  statistics table and the achievements earned; 20 achievements and lifetime statistics in `records.json` (`ProfileRecordsFile`; a run
  with its own saves keeps its own), shown under Leaderboard. Smoke `game-records`, `game-battle-mirror`.
- Motion, sound and atmosphere (ADR-485 … ADR-489, 2026-12-05): eased hero walks (`StepEasing`) and a gliding camera (`MapCamera.GlideTo`);
  event-driven audio (`SoundCues`, `AudioDirector`, `AudioComposer`) with stand-ins made in code (`Synth`) until files arrive in
  `audio/`, and a Sound tab; particles (`Vfx`: spell bursts, sparkles, dust, smoke, fireflies); `AtmosphereView` (SSAO, valley mist,
  a colour grade by the ground, bloom, cloud shadows, birds, the week's light: dawn on day 1, dusk on day 7) behind an "Atmosphere"
  setting; wind sway (`foliage.gdshader`), lapping water, banners (`banner.gdshader`). Smoke `game-day`, `game-dusk`.
- Pickups (ADR-484, 2026-12-05): resource piles turned 30–45° off the grid; piles, chests, artifacts, loot and Pandora's Boxes glow a little
  (a warm rim as the model batches' overlay, a round light under them; `shaders/pickup_glow.gdshader`). Smoke `editor-pickups`, `game-pickups`.
- Smooth shores and cliff coasts (ADR-483, 2026-12-05): the shown ground blends the bank and the bed with the beach's corners, so a
  diagonal coast's waterline runs straight; a shoreline beside dry ground may stand above the water as a cliff's lip, drawn along the
  coast's line (`ShownRelief.Coast`); the water shader reads the shown surface at 4 samples a tile; the generator rings half its lakes on
  ground 0.75 cell or higher with cliffs (`coasts` stream, generator version 24). Smoke `editor-coasts`.
- Roads as smooth curves (ADR-482, 2026-12-05): `PathCurves` (Core) lays a B-spline through the road tiles, round at turns and twisting
  a little on straight stretches; `PathStrips` bends the strip along it (rivers keep ADR-428's pieces). Smoke `game-roads`, `editor-roads`.
- Tavern window and hero screen touches (ADR-481, 2026-12-05): large selectable portraits beside the picked hero's sheet; Loose/Tight
  as radio buttons, with ARM-5's icons (2026-12-05); the doll's columns evenly spaced; the close button at the bar's end.
- Creature portraits on one scale (ADR-479, 2026-12-04): prompts and `NEG-CREATURE` now size a creature by its `size` and let long
  weapons, tails and wings be cut; 154 portraits can be re-framed (no script yet), 26 sheets need regenerating (listed in the ADR).
  Regenerated and framed so far (2026-12-05): Haven H5, H6, H7, Sylvan S7, S8, S9, Necropolis N1–N11, Inferno I3, I5, I8, Dungeon D5, D7, Stronghold T4, Dragon Utopia U2, Conflux C2, C7, Swamp Bestiary W2, W4, W5, W6, W7, Neutral X1, X2.
- Water and cliffs (ADR-478, 2026-12-04): a transparent water surface at the sea level over shallow water's bed (0.25 cell under) and deep
  beds sinking to 1.5 cells, coloured by depth, with waves, foam and the bed showing near the shore (`WaterView`, `water.gdshader`); rock
  rises as a cliff from the walkable ground at its foot, with crags, a view-only lift so one-tile walls stand up, and the cliff picture on
  steep faces; the walkable ground shown smooth (`ShownRelief`: the eighths' terraces evened out, the waterline rounded); generated lakes
  become water (stage 6c, generator version 23); map format v48 moves older shallow beds under the surface. The cliff and the lake
  bed have their own pictures (`cliff.png` with its maps, `lake_bed.png`), and the surface its waves (`water_normal.png`, 2026-12-05).
- The adventure AI's balance pass (ADR-475, 2026-12-04): a sure win over an enemy hero may cost up to 0.8 of the enemy's power; a hero
  holding its town sorties to beat an enemy hero it reaches today; a guard that holds the town is left at home when the hero can spare it; a
  townless player ignores danger to retake a town; a heroless player sells its stock for a hero and builds a tavern first; a town's waiting
  troops call a hero home only as far as the gold it does not keep back buys them. Ember March's hero fights 20 → 33 over 12 games; Two Towns'
  first-seat edge and the large templates' length are still open (roadmap).
- Hero portraits without spell effects (ADR-477, 2026-12-04): no fireballs, sparks, motes, smoke, flying insects or floating things in any hero
  prompt or `NEG-HERO`; Belzra, Ozmund, Sepulka, Qadir and Vorhaz redrafted, Ithiel's insects gone, Thalion's pixie gone, Ishara without horns. Drawn and cut (2026-12-04): Haven Mages 1–4, Sylvan
  Warriors 1–4, Mages 1–4 and Mages 5–8, Necropolis Mages 1–4 and 5–8, Inferno Warriors 1–4,
  Mages 1–4, Mages 5–8 and Campaign 1–4, Academy Mages 5–8, Dungeon Mages 5–8 (Ilphar now right), Stronghold Mages 1–4. Swamp Bestiary's twenty portraits cut (ADR-476; the lizardfolk from the
  masculine second take). Dragon Utopia · Dragons redrawn, each dragon its own breed. Every hero
  portrait is now in.
- Swamp Bestiary heroes recast (ADR-476, 2026-12-04): nine male lizardfolk, the minotaur Tharg, the elf ranger Ylsa, six
  human men (Kethra renamed Kerrath) and three human women; Dragon Utopia's Seravyn and Nymeriss redrafted as heavy males. Prompts
  only: the five Swamp Bestiary sheets and Dragon Utopia · Dragons need generating.
- The prologue (ADR-474, 2026-12-04): Border Watch's first map, "Prologue: The Border Road" (36 × 22, Greywatch against the Hollow Keep, wolves and
  bandits on the road), also the main menu's "Prologue" at Easy; its lessons are map event messages marked `hint` (map format v47), which the
  new "Hints" setting (F10, Settings; on by default) answers unseen when off; the Grey Ford carries Maren in; a Border Watch save from
  before goes on at its map (`CampaignRules.Realign`). Smoke `game-prologue`, `game-prologue-no-hints`; `game-campaign` opens on it.
- The owner's v2 terrain textures in (ADR-473, 2026-12-03): every terrain's picture, normal, roughness, occlusion and height (lava's
  glow too) from the owner's sets (lava the folded-lava set of 2026-12-04), the final terrain pictures in place of the ones generated
  meanwhile on `main`, downsized to 1024 px, on the adventure map and the battlefield alike (the battlefield now reads the
  maps as well); the tints of the placeholder days no longer shift the own pictures, the splat's normals and occlusion at the maps' own
  strength and its broad patches at 6 %; lava's cracks glow (`glow_layers`). Three new terrains for the new sets, tundra, stone circles
  and coal mine (codes t, o, m, map format v46): passable at 150 with no native town, placeholders for the owner; not in the
  generator's pools. Their prompt sections are still to write.
- Code health plan closed (ADR-472, 2026-12-03): the game's timing (`tools/perf-game.ps1`, `GamePerfProbe`, `GameTimings`; starting 7 s,
  60 fps, a hot-seat switch 500 ms; the 256² ffa-8 map with eight people meets them, a switch about 160–200 ms); smoke scenarios
  `game-hot-seat-shared` and `game-save-load`; the three End turn scripts press the button by its tooltip; the game menu clears its old
  message, and a LAN client's open save list refreshes when the host's record arrives; LAN checked in Godot (discovery, lobby, hero screen,
  save, turns); CA1502 lowered to 30 with 14 methods suppressed by name; the generator pin makes its maps side by side; the suite's time
  measured (about 100 s of wall time, bound by the cores).
- The owner's answers of 2026-12-03 (ADR-470, ADR-471): UI-4, the theme's near values: two wrapping widths (420, 520), one screen title size
  (28), one window dim (0.5), the Events tab's colours follow the high contrast, the editor's sizes stay; LOC-1: localisation after 1.0 (keys
  and an English table in Core, CLDR plurals, the information windows first), meanwhile new sentences made in Core in one format string. Not
  seen in Godot yet (texts wrap wider or narrower, three headings larger, the map's dim a little darker).
- Code health guardrails (ADR-469, 2026-12-03): CA1502 at 40 as a build error for every `src/` project (`CodeMetricsConfig.txt`,
  `complexity.globalconfig`; `GameStateDigest.Describe` suppressed by name); `ArchitectureTests` fails on a `MapObjectKind` switch outside the
  five kind tables and on a view refreshing from a `HeroMoved` handler; the dwelling, marketplace and object service panels refresh through a
  `RefreshScheduler` (not seen in Godot yet).
- Code health plan, Phase 5's rest (ADR-467, ADR-468, 2026-12-03): `Hero.Create` on a `HeroSetup`, `GameState`'s constructor on one
  `ContentCatalogs`; a road or river on impassable ground one warning a stretch; the editor's undo history capped at 128 MiB as its steps
  tell (`IEditorCommand.Bytes`) besides 200 steps; the sim's usage made from `SimCommand.All`. Skills, roster heroes and town types are
  `SkillId`, `HeroTypeId`, `TownTypeId` (no file change; the LAN schema hash changed); a map event node with an id left out is refused
  when the editor reads it. `InfoSheets` as structured lines waits for localisation after 1.0 (ADR-471). Every digest and sample as before.
- Placeholder figures (ADR-466, 2026-12-03): `PlaceholderFigure` puts creatures and heroes together from primitives by their tags and
  role (humanoids with sword and shield, bow or staff; beasts, riders, dragons, constructs, elementals; wings, halos, horns); battle
  stacks, map monsters with a known creature (batched) and map heroes (riders with a banner, turning to each step) draw it.
- The owner's notes of 2026-12-03 (ADR-462 … ADR-465): army formations, loose and tight (`Hero.Formation`, `SetFormationCommand`, the
  deployment packs a tight column in the middle; Loose / Tight on the hero screen's army header, icon prompts ARM-5); on the owner's
  reworked hero screen 72 px artifacts, the close button on the resources' bar (`ResourceTopBar.ShowClose`) with the hero list at the
  top of the right column, panels 16 / 12 px inside, the secondary skills as whole groups of three (`HeroSkillTable`, unlearned half
  visible), the backpack's scroll bar only when its rows do not fit; the defenders of a siege cannot retreat (`SurrenderRules`); hired,
  freed and event-given heroes get their map model; a click on a reachable own hero routes to it and meets it; a visited town or
  object's screen opens once the walk has played (`MapViewContext.AfterPlayback`). Left in ideas.md: the ranged penalty by the cursor,
  the tavern's starting army, the town list's built-today mark, the hero list's portrait height. Smoke: new game-hire-hero and
  game-meet-by-click; the scripts follow the spell book (its seal "Close", the spells' labels "… (n mana)") and the portrait's
  "Hero screen"; 216 of 219 pass, the three "End turn" scripts stay on the roadmap.
- The hero and exchange screens, step 5 and the owner's layout (ADR-460, ADR-461, 2026-12-02): `HeroPanel`, `ExchangePanel`, their
  sections and `--hero-screen` retired; both pages scroll only when too small, the hero screen smaller under 1,600 px and mirrored with
  the map; the controller's Y (information) and X / Menu (`ActionMenu`, the focused stack's or artifact's actions), a focus rim, the
  LAN chat hidden under full screens; `game-hero-screen-controller`. The owner's notes: four misc slots (a rule change; old replays
  that wore a fourth replay differently), the misc column left of the doll and the machines in colour right of it, the army and the
  backpack each half the bottom row, no status line, the stats as icons over values, "current/total" inside the bars
  (`HeroCard.ExperienceToNext`), the preferred creature (`HeroCard.Preferred`) and the specialty on the portrait card. Left: the
  high-contrast shot (the game has no switch for it) and the two-process LAN exchange in Godot.
- Terrain texture prompts at 120 m, surface only (ADR-458, 2026-11-30): `MAP-LEAD` paints a texture as about 120 × 120 m; every
  terrain block lost its scattered flowers, leaves, stones, twigs, shells and bones (`TERRAIN-NEG` names them; ground clutter models
  carry those); every texture even (no waves, streaks or large blotches); the forest floor in decayed-leaf brown, not red; rough as
  pale limestone, dirt as dry, matte fertile soil, cursed lands in Necropolis' near-colourless grey (the `dead` scenery family too),
  highlands as deep cool turf with moss cushions, lava with obsidian and quieter cracks and no sulphur (the `fire` family
  too), sand natural beige in even, medium ripples, beach an even bed of pebbles and gravel, swamp dim olive and teal; the clutter
  pieces follow (dirt's puddle now a molehill, lava's sulphur now obsidian). The terrain set made at 30 m is to be regenerated.
- Environment prompts split, ground clutter prompts (ADR-441, 2026-11-30): [environment-prompts.md](../docs/content/prompts/environment-prompts.md)
  keeps the shared rules and indexes one file a category in `environment/` (blocks moved word for word);
  [ground-clutter.md](../docs/content/prompts/environment/ground-clutter.md) has its own style, size sentences and `CLUTTER-NEG`, the
  five shared pieces (`clutter_<id>.glb`) and 54 terrain pieces (`clutter_<terrain>_<piece>.glb`). The view still draws the
  placeholder shapes; using the terrain pieces is a roadmap item.
- Code health plan, Phase 5's theme tokens (ADR-459, 2026-12-01): font sizes from `UiFonts`' scale by role, least sizes through
  `UiSizes` (named roles, the editor's scale one number), the dims and dimmed modulates named in `UiTheme`; `ThemeTokenTests` fails on a
  literal. No picture changed (90 smoke scenarios). UI-4 asks which near values to unify.
- Code health plan, Phase 4 done (ADR-449 to ADR-457, 2026-11-30): `GameState` in parts (`TurnSlots`, a private `MapIndex` that
  `MoveObjects` alone changes, `ScenarioSetup` as `state.Setup`) and an explicit acting turn (`CurrentPlayerIndex` the turn order only,
  ADR-451); the game app's composers over `GameParts` and Core's `BattleSeats` (ADR-452); the question card's builders with Core's words
  and the object panel's refusals from Core (ADR-453); the new-game screen in parts with its LAN lobby on signals (ADR-454); the template
  editor and HUD in parts (ADR-455); the town scene in parts and one map camera base (ADR-456); towns, map events, quest sites and the
  editor's selection (ADR-457). Every digest as before. Next: the complexity guardrail.
- Code health plan, Phase 4's first two (2026-11-30): the adventure AI values targets with one valuer per kind in a table (ADR-449,
  `ListTargets` 143 → 8, traces of 30 games identical, `sim game --targets`); the battle AI's turn as steps, one `TakeTurn` for play and
  look-ahead, spell facts on their handlers and typed options per spell kind (ADR-450, `Act` 37 → 4, `SpellEffectReader.Build` 117 → 26).
  Every digest and battle as before.
- Code health plan, Phase 3 done (ADR-442 to ADR-448, 2026-11-30): owner changes through `Ownership.SetOwner` and one `ObjectOwnerChanged`;
  one passability rule (`RouteRules`) for routes, cost maps, the threat map and the explorer (13 of 24 A/B digests changed, 2 endings);
  one `HeroArtifactsChanged` per changed hero and `Hero.Bonus` worked out when read; the event bus dispatches on past a failing handler;
  LAN messages by direction, waiting links capped, shape errors, discovery kept to private networks; spend, guard, army event, fit
  check, flood and Pandora's box each written once.
- Code health plan, Phase 2 done (ADR-440, 2026-11-30): object memory re-reads only what changed (full refreshes 481 → 1 in a fogged
  game), battle searches kept by their key and shared with the look-ahead (spell battles 27–39 % faster), the generator's flags grid
  and incremental treasure stage (256² stages about 4 s), the LAN feed by dirty pieces (2–3×), the town screen and minimap by parts,
  connect, map list, previews and autosave off the frame. Every digest, map and client byte as before.
- Code health plan, Phase 1 done with its Godot items (ADR-439, 2026-11-30): selection overlays on kept MultiMeshes, replaced chunk
  meshes freed, the pick range kept per level, hidden levels' fog and clutter wait until shown, `WhileInTree` for the map view's
  events; the hero list after a replay's play-on and the question card's second press fixed. Smoke frames as before.
- Code health plan, Phase 1's UI and editor items (ADR-438, 2026-11-30): the hero list and HUD on one shared event set and a scheduler
  (the list keeps its entries by hero), seven editor tabs wait while hidden, `PlayersPanel` rows kept, the question card once a frame;
  the editor's Select All and moves by id and in sets (Select All on 6,889 chests 1.3 s → 0.1 s).
- Pickups drawn as their models (ADR-437, 2026-11-30): the owner's 16 models (six piles, three chests and boxes, three artifact tiers,
  four loot sites) in `models/objects/`; any object other than scenery with an `object_<id>.glb` there is drawn as it (one model for
  every ground), the others keep their boxes. Most are over the prompts' triangle budget: the dense map's editor idles lower and opens
  in 3.4–4.4 s (budget 3 s); the mercury glass draws opaque (no transmission in Godot's importer).
- Code health plan, Phase 1's core (ADR-436, 2026-11-30; [plan](../docs/papers/code-health-plan-2026-11-29.md)): the AI's target list
  walks only the kinds it values (cached), guards once a tile, the best targets by a heap, `MapHero` / `ObjectsById`, 37 more
  `AiWeights`; caravan searches bounded and once a town; town lines cached; creature capabilities as bits; cover and placements without
  allocating; zone tiles once. Every digest, battle and generated map as before (a fixed set against the commit before); AI turns about
  10 % faster, 256² generation 25–40 %, spell battles 10–15 %.
- Map object prompts (2026-11-30): [map-object-prompts.md](../docs/content/prompts/map-object-prompts.md), one ready 3D block for
  each one-tile pickup (six resource piles, treasure chest, Mage's chest, Pandora's box, three artifact tiers, campfire, supply crates,
  traveler's wagon, corpse), `object_<id>.glb`; the map still draws them as boxes until it loads the models.
- Stats as icons, town quick buttons greyed (ADR-435, 2026-11-29): the information window's lines of numbers, the creature card and the
  tavern card show each stat as its icon; the town's Mage guild, Tavern, Marketplace, Blacksmith, Fort and Caravan buttons are off while
  the building is not built.
- Ground clutter at 40 % of its density (ADR-434, 2026-11-29): every terrain's average pieces a tile scaled down (grass 1.4 → 0.56).
- Heroes by portrait (ADR-433, 2026-11-29): the new-game screen's hero picker a table of the town's heroes by class, four a row; the army
  rows' frames show the hero's portrait (a dimmed icon without one), no row captions; the town bar as tall as its two rows (the action
  strip beside them in two columns, the garrison hero's button with Upgrade all, Swap and Exchange); the tavern's cards headed by the
  hero's portrait.
- Code health plan, Phase 0 done (ADR-431, ADR-432, 2026-11-29; [plan](../docs/papers/code-health-plan-2026-11-29.md)): ADR-431's
  garrison heroes on defeat, hero type undo, the battle AI's return-blow estimate and `AtomicFile`; then the LAN host reads only messages
  that hold what their type says (nullable annotations, required fields), cleans a joining name and closes only the failing link; the
  review's reported faults confirmed with a test each and fixed (undo order, every object problem shown, entry kinds, the altar's events,
  the editor's flags and Players tab, the threat map's reach: the AI plays differently, the 18 A/B games end alike); `WorkCounters` and
  the plan's Baseline (AI turns at 144², generation 13–25 s at 256² against 5 s, the editor at 256² within budget). Open in Phase 0: the
  game's frame time with hot-seat switching needs a real-time game run. Phase 1 (cheap wins, no digest change) is next.
- The ground mesh at 3 × 3 squares a tile (ADR-430, 2026-11-29): smoother hills, textures the same size (world space); the dense map's
  editor opening about +250 ms, near its 3 s budget.
- Scenery as its models (ADR-429, 2026-11-29): `SceneryFamilies` (Core) gives a piece its ground family, `SceneryModels` finds
  `models/scenery/scenery_<kind>_<size>_<family>.glb` or the nearest family drawn, and the map instances its meshes per 32-tile square
  in place of the boxes; the owner's 24 rocks and 8 dead trees in (pictures split out at 1024 px). Rows without a model keep their
  boxes. The dead trees are 2–6 times the prompts' triangle budget: the dense map's editor is at its painting and opening budgets.
- Roads and rivers as textured strips (ADR-428, 2026-11-29): `PathLinks` (Core) gives a tile's links (orthogonal, diagonal only
  without an orthogonal between), `PathStrips` lays the kind's strip from the centre toward each link on the ground, the picture
  unbroken along straight stretches, per 32-tile square; the owner's seven strips and seven joints (a round patch over bends,
  forks and ends) in `textures/paths/`. The resources from RES-1 and RES-2 cut in too.
- Road, river and environment prompts as one ready block a file (ADR-426, 2026-11-29): every strip, bridge, scenery model (a row
  and ground family), obstacle, debris piece and material is the old lead and item joined, with one negative a kind. The art roadmap
  checked: the spell, creature, hero (but Swamp Bestiary's 20) and town pictures and the town skies are in and shown; still to come
  are those 20 portraits, roads, rivers and scenery, views for the creature backdrops and the screen backgrounds, and the charges on
  the map's flags (the town screen's banners carry them).
- Icon prompts as 2 × 2 sheets (ADR-423, 2026-11-29): icon-prompts.md, cursor-prompts.md and spell-icon-prompts.md rewritten, every
  sheet four cells; an icon drawn both ways and every cursor on a paired sheet (each column one icon, coloured above, aluminium below);
  each group (action buttons, stats, marks, skills, …) one style paragraph and one detail rule repeated in its prompts, its subjects
  rewritten to it; sheets named by group (`ACT-1`, `CUR-8`). Generated and cut: in both looks the cursors, the action buttons, the
  stats, the marks, the war machines, the difficulty pieces (shown at the hero list's portrait size, 48 px, on the new-game screen and
  the victory screen) and the charges of CHG-1 … CHG-4 (the other six charges in aluminium only; the white masks cleaned of haze); in
  colour the skills of SKL-1, SKL-2 and SKL-4, the magic schools and the crests; in aluminium the buttons and the army and artifact
  buttons. In colour too the resources of RES-1 and RES-2. Still to generate: SKL-3, SKL-5, SKL-6 and the spells.
- Two icon looks (ADR-421, 2026-11-29): every icon coloured, aluminium or both, as the owner chose per icon in a table of all 467;
  the Icons and Cursors settings (aluminium by default; the cursors change at once), `IconLibrary` finding a file by name in the chosen
  look or the other while a take is missing; the files moved to `textures/ui/icons/<common|game|editor>/<colour|alu|both/…>/<area>/`
  and `cursors/alu/`, their credits in `icons/CREDITS.md`; icon-prompts.md with a coloured twin of each sheet drawn both ways (and
  aluminium charges), the colour-only sheets back to their last coloured wording, every table naming the file's path. Attack is to be
  a double-headed axe, damage the crossed swords. Checked in the game (the hero screen in both looks); the owner regenerates the icons.
- The hero and exchange screens' button icons (hero screen plan step 6, 2026-11-29): sheets 35–37 of icon-prompts.md written, generated
  by the owner and cut into `textures/ui/icons/` (`UiIcon.Split` … `LevelUpOpen`): the action strip's eight buttons, the spine's swaps,
  the town's Swap, Dismiss hero, the backpack's Sort, Take off all, Join, Take apart and the level-up's Open; give all waits.
- Random map density, after step 8 (ADR-427, 2026-11-29; generator version 21): mirrored zones keep their first zone's landmarks (a piece
  that does not lie exactly lies near, or as a piece made for the image's ground; lost large pieces laid elsewhere), the step 8 review's
  fixes (images draw alike after a stop, a wave's exceptions in order, no clutter built while hidden, clutter within its tile, the perf
  map named by version), Frostheart's far zone and Deep Roots' core a denser cheap band for the walk bound, Three Crowns one
  passage from each march to the crown; every template fair after the retries in 600 seeds of 600. Left: the large scenery's art (owner).
- Random map density step 8 (ADR-425, 2026-11-29), the plan's last: the scenery boxes batched per size and 32 × 32-tile square with
  fixed bounds (culled whole), objects looked up by id on a reshape; ground clutter (`GroundClutter` in Core.Domain, `GroundClutterView`)
  with the "Ground clutter" setting (F10 menu; the editor's View menu); `sim generate --obstacles`, `perf-editor.ps1 -Dense` (192 × 192
  `ffa-8`, 19674 scenery pieces: painting 48–65 → 73–81 fps, idle p95 17–21 → 6–13 ms); the large scenery's art prompts in
  environment-prompts.md for the owner's review. Waiting on the owner: the prompts' heights, then generated pictures and models.
- Random map density step 7 (ADR-424, 2026-11-29): Three Crowns, Six Banners, Frostheart and Deep Roots shipped (twelve templates), on
  the density target and fair after retries in every seed (since ADR-427); start zones sparse, Three Crowns' starts
  with all six mines, Deep Roots mirrored by a quarter turn, the Keymaster's Tent of a colour in its first connection's zone by template
  order, `MapGenerator.Attempts` 16.
- Random map density step 6 (ADR-422, 2026-11-29; generator version 20): every shipped template's treasure by density by the zone's role
  (start, treasure by monster strength; junctions none), guard thresholds weak 1200 / average 800 / strong 500, `DensityArea` kept at 500;
  `DensityTarget` holds each zone to the plan's target (`sim maps` fails a shipped template off it, `sim density` lists misses, the Seeds
  tab marks them); every shipped zone is on it over 20 maps. AI games before and after are in the ADR (richer maps, more fights, AI turns
  up to twice as long, no runaway). Fixed with it: a Seer's Hut in a self-image zone, mirrored spurs, a guard winning with only summoned
  creatures left.
- Random map density step 5 (ADR-420, 2026-11-29; save format 8): the map's monster strength (weak, normal, strong) on the new-game screen,
  the editor's Generate panel and `sim generate --monsters` multiplies every generated guard's power (50 / 100 / 150 %) on top of the
  zones' strength; saved in `GenerationInfo.Monsters`.
- Random map density step 4 (ADR-419, 2026-11-29; generator version 19): map dwellings (a week's growth × fight value × 1.5, two of a tier
  a zone, tier 1–2 guarded by their own creature), spell boxes (a box's hero event teaching spells of one level), Seer's Huts (a minor
  artifact placed guarded in another zone, gold or experience worth the value) and a sign a zone; the huts' quests and the boxes' events
  are the scenario's map events. Step 3's invariant review fixed with it: pockets cut no ground off, the zone's paths are one network,
  seals keep within the obstacle share, mirrored zones count by the first zone's area and share the map-wide limits.
- Random map density step 3 (ADR-418, 2026-11-29; template format v11, generator version 18): a treasure band has a count or a density
  (piles per 500 tiles of the zone; the template editor's Count / Density switch); each item is a pile of one to five objects sharing its
  value (`TreasurePiles`: resources, chests, a hoard, a scroll, or one site, box or marketplace) around a mouth beside a free path; a pile
  worth more than its zone's threshold has its guard on the mouth and scenery sealing the rest, so it is reached only past the guard.
  Mouths keep 5 down to 2 tiles apart as the bands get denser, are never filled and leave the fillable ground.
- Random map density step 2 (ADR-416, 2026-11-29; generator version 17): scenery comes last and fills a share of each zone's ground off
  free paths (`ZonePaths`: passages and waypoints joined by a spanning tree with some loops, every entrance a spur), towns'
  clearings, passages and rivers (`ObstacleFiller`): the obstacle density is that share, 30 / 52.5 / 72.5 %, large pieces first; mirrored
  zones copy the first zone's pieces, turned. Nine large scenery kinds (mountains, forests, lakes, craters, volcanoes, ice ridges, dunes,
  cave pillars, mires) as coloured blocks. Shipped templates (all sparse) now have about 30 % of their fillable ground under scenery,
  was 2–3 %.
- Random map density step 1 (2026-11-29): `MapDensity` (Core.Generation) measures each zone of a map: fillable ground (open, not taken
  by another object, a guard or a road; the roads stand in for step 2's paths), its share under scenery, scenery pieces, objects, obelisks
  and guards per 100 tiles, and the mean walk to an object. `TemplateBatch` measures every map; the Seeds tab has a table per zone and a
  line per card; `sim density <template|all> [--markdown]`. The baseline over the eight shipped templates is in the plan's Study.
- Random map density planned ([map-density-plan.md](../docs/papers/map-density-plan.md), 2026-11-29): generated zones are about 85 %
  fillable ground with 2–3 % of it under scenery and 0.2–1.0 objects per 100 tiles besides 25 obelisks a map, against roughly 5–8 and
  40–60 % obstacles on a HoMM3 map.
  The plan: free paths with the rest filled by obstacles (large scenery first), treasure bands by density with piles behind one guard
  (template format v11), map dwellings and spell boxes, the map's monster strength, ground clutter in the view, and four new
  non-mirrored templates. The owner took every recommendation of RMG-14 … RMG-22 (ADR-417).
- The days a move takes drawn on the route cursors (ADR-204, 2026-11-29): from the 2nd day on a badge of light digits on a dark plate at
  the cursor's bottom right (`DaysBadge` in Core.Domain, painted by `GameCursors`; up to 99).
- Terrain pictures repeat every 8 tiles on the adventure map, was 16 (ADR-415, 2026-11-29): smaller, more detailed ground.
- Artifact icons drawn (2026-11-29): all 117 `icon_artifact_<id>.png` cut from sheets 1 to 24 of artifact-icon-prompts.md into
  `textures/ui/artifacts/`, so the tiles show them instead of initials; with the nine slot glyphs and the paper doll's figure (`doll.png`).
- The Angelic Alliance has five pieces (ADR-414, 2026-11-29): Seraph's Helm and Breastplate of the Vow added (Head, Body), the relic
  now blocks four slots; its prompt sheet is 2 × 3.
- Artifact icon prompts written (2026-11-29): [artifact-icon-prompts.md](../docs/content/prompts/artifact-icon-prompts.md), 24 sheets
  for the 117 artifacts (each combination's parts with its relic on one sheet, the set pieces together, the rest by slot), two sheets
  of slot glyphs and the paper doll's figure; not generated yet.
- Necropolis and Inferno heroes drawn (2026-11-29): the five sheets of each generated from the current prompts and cut into
  `textures/ui/heroes/`.
- Dungeon heroes reworked and drawn (ADR-413, 2026-11-29): the troglodytes as eyeless half-human cave-folk instead of lizards, the
  minotaurs all bulls (Zesrin), four women (Nethra and Ghaunis now men), Mages 1–4 redone whole; the five sheets generated and cut
  into `textures/ui/heroes/`. Ilphar redrawn as cave-folk with that sheet (2026-12-04).
- Stronghold heroes recast and drawn (ADR-412, 2026-11-28): six orcs, six humans, two goblins, two centaurs (Urzog a steppe rider),
  two ogres, a harpy and a cyclops, five of them women; the five sheets generated and cut into `textures/ui/heroes/`.
- Conflux heroes recast and drawn (ADR-411, 2026-11-28): seven elementals drawn like their creature portraits (Orrath earth, Ignar
  fire, Maerin void, Ilumiel energy, Kalderon magic, Vaeyra storm, Hrimnar ice) and the female djinn Zephra; both sheets generated and
  cut into `textures/ui/heroes/`.
- Dragon Utopia heroes recast and drawn (ADR-410, 2026-11-28): five menacing dragons (Vharos, Seravyn, Nymeriss, Ruvak, Morvayne), two
  hornless humans with scaled cheeks (the wizard Solvaric, the scout Kaira Ashwing) and a hornless dwarf (Garundar); both sheets
  generated and cut into `textures/ui/heroes/`.
- Puzzle map pictures regenerated (2026-11-28): all eight faction pictures and the frame replaced from the reworked
  [puzzle-map-prompts.md](../docs/content/prompts/puzzle-map-prompts.md), now one whole prompt per picture and a frame prompt of its
  own (`NEG-PUZZLE-FRAME`); Haven now shows the sun banner its prompt asks for.
- Dragon Utopia portraits from the paired sheets U2–U5 and the backdrop cut (2026-11-28): the wingless dragonyte and the dark
  purple faerie dragon (ADR-409), the red, green, azure and gold dragons and the darker, high-contrast black dragon (ADR-408, U5's
  right take) redone; U1 (haspids) is not regenerated yet.
- Conflux portraits from the paired sheets C1–C7 and the backdrop cut (2026-11-28): the four spirits, the psychic and void
  elementals and the worldwatcher (all new), the wisp, the storm, ice, earth, fire, magic and energy elementals and the backdrop
  redone; the psychic and magic elementals as hooded and helmed cloaked figures. C6 was generated before ADR-403 and still shows
  floating fragments. Reviews ADR-403 to ADR-406.
- The hero and exchange screens planned ([hero-screen-plan.md](../docs/papers/hero-screen-plan.md), 2026-11-28): one-page
  layouts in the bevel frames, HotA-style army and artifact shortcuts shared with the town screen (split off one, singles, gather, give
  or swap the whole army and the gear), atomic core commands and a six-step plan. The owner answered HXS-1 … HXS-12 (ADR-407): the
  recommendations, plus dismissing a hero (lost army and gear, back to the tavern at level 1) and Diablo II-style artifact rarity
  tints (HXS-13). Step 1 in part: `ArrangeArmyCommand` (split one, spread, singles, gather, send a stack or a kind, give all, swap;
  planned whole by `ArmyArrangements`, `StackSpread` gone), `TransferArtifactsCommand` (all, backpack, swap worn), `UnequipAllCommand`
  and `GiveWarMachinesCommand`; `RevertExchangeCommand` (the exchange keeps both heroes as they opened it), `OpenTownExchangeCommand`
  (a town's visitor and garrison hero, the garrison as the garrison hero's army) and the read-outs `HeroStatSources`,
  `ArtifactWearPreview`, `ArtifactOrder` and `ArtifactRarity`, and `DismissHeroCommand` (the rule in heroes.md; the hero gone with its
  army and gear, a garrison's troops staying, a roster hero offered again as a new hire). Step 1 is done. Step 2 is done: the army row's quick arrangements by modifier, the hover send badge, Alt + drag to send a kind, the `ArmyActionStrip` (beside the old hero panel's army, under the exchange panel's columns and the town screen's rows, `game-town-armies` extended) and the split dialog's quick buttons and typed number, all checked against `ArmyArrangementPreview` before sending; `ArtifactTile` with the rarity tints and marks, `PaperDoll`, `BackpackGrid` and `HeroPortraitCard` (placed by steps 3 and 4), and the text artifact buttons in their rarity's colour. Step 3 is done (the hero screen, `HeroScreenPanel` behind `--hero-screen=new`): the three columns, bottom row, hero strip and tabs, the drop marks, picking, double click, slot filter and compare tooltip, the stat sources, level-ups and specialty, Dismiss hero with its question and greyed reasons, `HeroScreenKeys` (Escape, H, [ ], Ctrl + Tab), the focus order and Enter on an artifact, with `game-hero-screen` dismissing a hero and seeing it in the tavern. Step 4 is done (the exchange screen, `ExchangeScreenPanel` behind the same flag): the mirrored hero panels from the hero screen's sections, the spine (everything, army, machines, artifacts) greyed by `ArmyArrangementPreview` and the core's `ExchangeTransferPreview`, `ExchangeScreenKeys`, the artifact and machine hover badges, Revert (Ctrl + Z), and the town screen's Exchange (X), with `game-exchange` and `game-town-exchange`. The paper doll and tiles show the painted figure, slot glyphs and artifact icons (`textures/ui/artifacts/`). An audit of steps 1–4 against the plan added the hero screen's upgrade badge (HXS-11), refusals on the status bar for the three screens, a LAN exchange test, and two rule fixes (only the exchange's own heroes arrange during it; a garrison hero is not offered in a tavern). Next: step 5 (every size, mirrored, high contrast, controller and LAN; the docs).
- Swamp Bestiary portraits generated from the paired sheets and cut (W1–W10 and the backdrop, 2026-11-28), the faction's first,
  with the neutral shaman and witch doctor from W10; the reviewed W1, W2, W4 to W10 (ADR-394 to ADR-402): athletic lizardmen, a
  turtle-like kappa shaman, a yellow-brown serpent fly, a teal greater basilisk, plated and teal-to-maroon gorgons, great-horned-owl
  owlbears, lithe wyverns, a teal-accented hydra and a hooded shaman.
- Stronghold portraits generated from the paired sheets and cut (T1–T9 and the backdrop, 2026-11-28), the faction's first; the
  reviewed T2, T5, T8 and T9 (ADR-390 to ADR-393): harpies with semi-folded bird wings, leaner ogres with short tusks and a
  fireless shaman, grey cyclopes and hunched ape-like behemoths after the owner's reference.
- Inferno portraits regenerated from the paired sheets and cut (I1–I11 and the backdrop, 2026-11-27), with the reviewed I1–I8 and
  I10 (ADR-381 to ADR-389): the hounds, tormentors, succubi, pit fiends, juggernauts and horned demons follow the owner's reference
  art; the gog, magog and breeders are the neutral portraits from I10–I11.
- Necropolis portraits regenerated from the paired sheets and cut (N1–N9, N11 and the backdrop, 2026-11-27), with the reviewed
  N2, N4, N6, N8 and N11 (ADR-375 to ADR-380); the mummy and lich dragon portraits are new. Sheet N10 (specter, banshee; ADR-378)
  was not in the batch, so those two keep the earlier portraits.
- Dungeon portraits regenerated from the paired sheets and cut (D1–D9 and the backdrop, 2026-11-27), with the reviewed
  shadow mistress and matriarch (ADR-372), spectator and beholder (ADR-373) and shadow horror and reaper (ADR-374).
- Sylvan portraits regenerated from the paired sheets and cut (S1–S10 and the backdrop, 2026-11-27), the wolf and dire wolf
  with them; the masked dancers (ADR-370) and the pixie and sprite (ADR-371) are in.
- Haven portraits regenerated from the paired sheets and cut (H1–H9 and the backdrop, 2026-11-27).
- Academy portraits regenerated from the paired sheets and cut (A1–A11 and the backdrop, 2026-11-27): the eighteen Academy
  creatures, the thanes, the efreet and the golden golem; each cell centred on a square so the whole figure sits in the middle 2:3.
  Prompt follow-ups not yet regenerated: the pale naga (ADR-367), the efreet and golden golem (ADR-368), metal-skinned titans in
  Greek helmets (ADR-369).
- Tournament mode (ADR-366, owner): [tournament-plan.md](../docs/papers/tournament-plan.md) and the roadmap's section; TRN-1 …
  TRN-9 answered (the proposals; lengths 1–14 days then whole weeks up to 12; battles at the same time on every simultaneous day).
  Step 1 begun: `ScenarioRules.Tournament` (map format v45), `GameOptions.TournamentDays`, `TournamentRules` (lengths, `MapProblems`,
  `WhyNot`), the validator's `TournamentCheck` and `GameSession.Start` refusing an unfit tournament; the game flow: the arena's battle
  generalised to the deciding battle (`DecidingBattles`, `DecidingBattleService`, `GameState.DecidingBattle`), started on day N + 1 before
  any turn, the map's conditions ignored, never ranked, `MapKind.Tournament`; the battle (`TournamentRules.Plan` with the coin toss,
  neutral ground, `BattleState.NoLeaving`, no town help, the no-hero and no-army endings); isolation (`TournamentRules.Reaches` for sight
  and spells, per-player tavern pools, no sending, a Grail per zone, artifact rolls per zone); `TournamentTests`. Step 1 is done. Step 2
  done: `MapTemplate.Tournament` (template format v10), the validator's per-player parts (`MapTemplate.Reach`), the generator's
  tournament (the rules, one hero, each part as its player's start zone) and `MapFairness` keeping the starts apart; the shipped
  mirrored Twin Vales (72, 96, 128) in `sim maps`, which skips a tournament's rivals check; the map validator's `TournamentCheck` also
  wants a start zone each, no way between them (`Joined`) and warns of a much richer zone (`MapAnalysis.AlikePercent`);
  `TournamentTemplateTests`. Step 3 done: `SimultaneousDayCoordinator` opens every tournament day before the battle at once (the
  start zone each); the LAN lobby hides its switch for a tournament and always sets the option (`RandomMapChoice.Tournament`); each open
  turn of a simultaneous day has its own battle, question and map events (`TurnSlot`; `GameState.OpenBattles` / `BattleOf` /
  `DecisionFor` / `SlotPlayer`), nobody waits for another's, a battle between two people or against what another person fights is a
  conflict, a slot left open waits for its person's turn; digest version 3; the replay viewer follows one battle at a time
  (`GameSession.Watch`), views hear only their turn's (`InShownTurn`); `SimultaneousBattleTests`, `LanSimultaneousBattleTests`,
  `LanTournamentTests`. Step 4 done: the AI plays its zone for the deadline (`AiContext.DaysLeft`, `TargetValuer.Homecoming`, towns
  spending army-first in the last days, the last day's army gathered first, the weights `CarefulDays`, `LeashShare`, `ArmingDays`);
  `sim game --length` prints the champions' armies at the battle; `TournamentAiTests`. Step 5 in part: the new-game screen's
  Tournaments tab (the length stepper, `TournamentRules.Step` / `LengthText`) and the adventure HUD (the calendar's
  `TournamentRules.Countdown`, the last day's notice, `HeroCard.Limit`, `TavernRules.LimitRefusal`, `ThievesGuild.Closed`);
  `TournamentScreenTests`, smoke `game-tournament-setup`; the battle's greyed Retreat and Surrender (`SurrenderRules.TournamentRefusal`
  in the first prompt), the result screen's wording and "Play again", smoke `game-tournament`; a garrison hero counts towards the one
  hero, and rumours tell nothing of the other player. Step 6 done: the editor's Tournament switch (`TournamentRules.Switched`), the
  missing start zone's fix (`StartZoneFix`), the template inspector's flag (`TemplateEditorSession.WithTournament`);
  `TournamentEditorTests`, smoke `editor-tournament`. Step 7 done: seen in Godot against the computer, hot-seat and on the LAN, 120 AI
  runs; the rules in victory-and-modes.md, the plan is the report. Fixed: `TournamentRules.Shown` (the computer's battles on no screen),
  `PlayerViewFeed` (a battle's heroes in its sides' views), `DecisionPanel` (no word of the other's battles); built: `GameHost`'s
  "Red has ended the day." (TRN-6). Step 5's hot-seat hand-over built: `GameDirector.HandOver` (the clock still meanwhile),
  `HandOverPanel`, smoke `game-tournament-hot-seat`. The tournament is done.
- Creature prompts as sheets of two (ADR-360): the base and its upgrade side by side, each creature whole in a 2:3 cell, files still
  512 × 512 (the cell centred on a square); every faction's sheets renumbered (Haven H1–H9 … neutral X1–X3); the owner's later
  reviews folded in (Bestiary W1–W5, Academy A1, Conflux ADR-357 to ADR-359, the toad-like kappa ADR-365). New creatures, all
  placeholder stats and no portrait yet: the shaman and witch doctor (Bestiary by lore, ADR-361), the peasant, gnoll and halfling
  (neutral, ADR-362; the War Mammoth removed), the mummy and the lich dragon (Necropolis by lore, ADR-363), the worldwatcher (the
  wisp's tier-2 upgrade, ADR-364); `MapGenerator.Version` 16.
- The Plague Bearer is now the Zombie (`necropolis.zombie`, ADR-336; same stats and upgrade; generated maps change, so
  `MapGenerator.Version` 15). The owner's third review of the creature prompts: Dungeon D1–D4, Haven H1–H5, Inferno I1–I6 and
  Necropolis N1–N4 rewritten (ADR-321 to ADR-339), Haven again in one livery (ADR-340), every creature sheet now full height (ADR-341); those sheets wait to be regenerated.
- Conflux roster redone (ADR-320): the wisp; the air, water, earth and fire spirits (tier 2) upgrading to the storm, ice, earth and fire
  elementals (tier 3), an upgrade one tier up now allowed in a non-playable town (`CreatureCatalog`); the psychic elemental to the magic
  elemental (4), the void to the energy elemental (5); placeholder stats; Bind Elemental calls the spirits. The Conflux prompts are
  three sheets of bases over upgrades (faceless, some human-shaped) and a wisp sheet; the six new creatures have no portrait yet.
- The owner's second review of the creature prompts: Academy (ADR-318: snow spirits for the snow maiden and enchantress, a clean-shaven
  titan in classical armour, a faceless iron golem, a bare hollow animated armour, long narrow naga swords, an open-faced shieldguard
  with an axe) and Sylvan S4 (ADR-319: an antlered moon doe, a bare unicorn, faint treant faces, a green maple crown); to regenerate.
- Sylvan creature portraits redone (ADR-293 implemented): sheets S1–S5 and the backdrop cut into `textures/ui/creatures/`, the
  timber wolf and the dire wolf (the first dire wolf portrait) among them; 37 creatures still lack one (Stronghold, Swamp Bestiary, banshee).
- The town pictures: the prompts moved to [town-picture-prompts.md](../docs/content/prompts/town-picture-prompts.md), reshaped for
  the town list's 130 x 64 entry (wide, full-bleed, the landmark centred, the governor's and build mark's corners left to sky and
  ground; `NEG-TOWNPIC`); the five sheets generated and cut into `textures/ui/towns/` (`town_<town>[_village].png`, 260 x 128). The
  town list fills each entry with its picture (`TownPictures`; a town without a fort shows its village, the crest while one is missing).
- The battle HUD plan is done ([battle-hud-plan.md](../docs/papers/battle-hud-plan.md), ADR-314 implemented): presentation.md has a
  battle screen section stating the battle HUD's rules once (plates, bottom row, stack panel, timeline, action grid, spell book, combat
  settings, log, status bar and estimate, deployment, result, narrow form, replay viewer); the map's parts link to it.
- The battle HUD's bottom row in the adventure HUD's sizes: the stack panel as wide as the hero card, its portrait as tall as the panel,
  the numbers in two rows (damage, Attack, speed, morale, shots / health, Defense, initiative, luck, a creature caster's casts left:
  `StackPanel.Casts`), the marks at the right of the name; the timeline's entries the army strip's 2:3 slots, as tall as the row.
  Review fixes: a drag follows the pointer over HUD buttons, an armed spell is dropped when another stack acts or a battle opens, no
  field preview under a window, a move's second aim named as a cell, no trailing divider, the defender's mana row mirrored.
- The battle HUD plan's step 5, first part ([battle-hud-plan.md](../docs/papers/battle-hud-plan.md)): the timeline's divider is a
  bevel groove with a bronze rim; Start battle and Return to the map carry `confirm`, a creature's spell without an icon `cast`, the side
  plate's mana its stat icon; the stack panel's numbers and native-terrain mark take sheet 34's icons (`StackStatIcon`; prompt in
  icon-prompts.md, cut into `textures/ui/stats/`). The plan lists the art the battle HUD still lacks (57 battle spell icons without
  prompts, 38 creature portraits). Next: the battle part of presentation.md.
- The battle HUD plan's step 4 done ([battle-hud-plan.md](../docs/papers/battle-hud-plan.md)): `battle-hud-*` shoots a battle at the
  adventure HUD's five sizes and three UI scales with the timeline at the bottom and on top; `game-battle-budget` logs the siege's budget
  at 1440p (about 440 draw calls of 2,000; the log names the battle scene); the battle smokes and a LAN arena battle (host and client on
  one computer) pass.
- The battle HUD plan's step 3 done ([battle-hud-plan.md](../docs/papers/battle-hud-plan.md)): `BattleHudLayout` places the side
  plates, the round plate (the timer's pill under it), a bottom row of one height (`BattleStackPanel`, `BattleTimeline` or the timeline
  under the round plate, the 4 × 2 action grid), the log above the grid (3 lines, the last 20 on hover) and the LAN chat above the stack
  panel. `BattleSpellBookWindow` (C) and `CombatSettingsWindow` stand over the field, which takes no command while one is open. The status
  bar carries the prompt, the refusals, the other computer's moves and `BattleHoverLine` (Core: what a click would do, with the attack
  estimate). Deployment tints the deployer's columns in its colour; the result, Necromancy and auto-combat windows are framed over the
  field dimmed, losses as portraits (`BattleLossRow`). Below 1,400 px of UI width the stack panel and log take short forms.
- The battle HUD plan's step 2 done ([battle-hud-plan.md](../docs/papers/battle-hud-plan.md)): the combat settings
  (`InterfaceSettings.BattleGrid`, `BattleReach`, on the menu's Settings tab for now; the initiative bar's default at the bottom),
  `StackPanel` (the stack's numbers now and its marks) and `BattleSummary` (the result's title for this screen, the reason, each side's
  losses), read by the HUD's text until step 3. Next: step 3, the HUD in the bevel frames.
- The battle HUD plan's step 2 begun: `AttackEstimate` (damage range, kills,
  whether the target strikes back, for a blow, a shot and a damage spell) on the engine's return-blow rule, now shared as `Retaliation`;
  `BattleHotkeys`, the battle's key table, read by `BattleInputController` and the battle's button hints; `BattleSpellBook` (the battle
  spells by school with cost and `BattleMagic.BookRefusal`, the known warcries apart); `AdventureIntel.ScoutBattleHero` and
  `InfoSheets.BattleHero` (the opponent's hero by the Scouting of the viewer's hero in the battle).
- The battle HUD's decisions recorded (ADR-314; [battle-hud-plan.md](../docs/papers/battle-hud-plan.md) step 1): the recommendations,
  with the opponent's hero shown by Scouting, warcries in the spell book, Combat settings and Menu in a 4 × 2 action grid (also during
  deployment), and the attack estimate naming the kills as a range and whether the target strikes back.
- The adventure HUD plan is closed (ADR-309): `q_event-message` in, so all 17 question pictures are (`textures/ui/questions/`), scaled
  to 1024 × 576, their edges blended into the card's slate; step 5's painted frames were replaced by the shader (ADR-310, ADR-311). The card's see-through background is darker than that slate over the map, so a faint box
  shows round the picture.
- HUD-1 and HUD-2 answered (ADR-317): notice cards for a map event's message, the new week, a player defeated, a quest done or lost
  to another player (`QuestLost`, new) and an artifact picked up; a card for a human whose turn it is not waits for its next turn, and
  several show one after another (`NoticePanel`); a lost town or hero is the status line's. The long answer list was already built.
- Icon sheets 2, 8, 17, 18, 30, 32 and 33 regenerated by the owner and cut to 128 px (`icons/`, `stats/`; sheet 33 gives the action
  grid's eight buttons, the kingdom a crown and the puzzle map a jigsaw piece; sheet 32's spare unused).
- The minimap fills its slot, its panel at most a third of the screen's height; the action grid 2 × 4 without Switch level and Hero
  screen (ADR-316; `AdventureHud.BuildMinimap`, `AdventureActionGrid`). icon-prompts.md grouped by where the icons are shown; the eight
  buttons on one new sheet, 33, in one style and detail (sheet 15 keeps the hero, End turn, level and thieves' guild; 16 is gone; 22's
  menu cell a spare). Move shows `move.png`.
- On a narrow screen the action buttons move up above the bottom row and the army strip takes their place (ADR-315,
  `AdventureHudLayout.PlaceBottomRow`): where the cut would leave the strip under half its width; beside the minimap's panel where they
  would cover it; a list stops above them.
- The town list in its own panel (ADR-313): `TownListPanel` a growing column with no arrows, framed like the hero list
  (`AdventureHud.ListFrame`) and placed by `AdventureHudLayout.SetTownList` on the minimap's side, down on the bottom row and growing up
  to the minimap's panel, which now ends under the minimap; the chat between them when there is room.
- The UI icons and the cursors in aluminium (ADR-312): icon-prompts.md's tiers A–C and cursor-prompts.md rewritten for pale satin
  aluminium with a grainy texture, worn edges and a thick dark outline, from the owner's test sheet (shared style blocks, `NEG-ALU`,
  `NEG-CURSOR`); stats and skills moved to the glyph tier; the
  crests stay in colour. ui-element-prompts.md keeps only the screen backgrounds, the frames being drawn in code (ADR-311). The 28
  cursors are cut in from the owner's aluminium sheets (set 4 is set 5 turned half round). The button icons of sets 15–22
  and 29–32 (59 files in `textures/ui/icons/`) are cut in too. Next: sets 1–14 (resources, war machines, stats, skills, schools,
  conditions) as their sheets come. The 16 screen backgrounds are in `textures/ui/backgrounds/` (2560 × 1440 JPEG): the eight
  `towns/bg_town_<town>.jpg` are the 3D town scene's skies; the eight `bg_<screen>.jpg` are shown by no screen yet.
- Every frame of the game drawn by the shader (ADR-311): the game theme's boxes are marked boxes (`UiFrames.Themed`) and `ThemedBevels`
  puts a `BevelFrame` behind each control drawn with one (an internal child); windows (`WindowFrame`, `Screens.UseOpaqueBackground`),
  questions, dialogs, tooltips, cards, tiles, lists, fields and buttons; tabs, menus, scroll bars, sliders and marks flat in the grey
  (`UiTheme.Rim`, `Face`). The editor and high contrast keep their flat boxes. Next: the battle HUD's panels with its restyle (ADR-314).
- The adventure HUD's frames drawn by a shader (ADR-310; `shaders/ui_bevel.gdshader`, `Widgets/BevelFrame.cs`, `UiFrames.Bevel`): panels,
  sunken slots and buttons in place of the painted HUD frames, each keeping its old margins; the panel opacity (40–100 %) on the Layout
  tab (`InterfaceSettings.PanelOpacityPercent`). The trial screen is `--ui-sample[=black|clear]` (`UiStyleSample`, smokes
  `ui-style-sample*`); `hud-1920x1080-100-opacity-60` shoots the opacity. The battle HUD's plan records its decisions as ADR-314.
- The battle HUD's round 1 (adventure HUD plan step 6, ADR-309): five mockups on a canvas, a decision table with a recommendation per row and the restyle
  planned on them ([battle-hud-plan.md](../docs/papers/battle-hud-plan.md)); the round-1 prompt now asks for the square grid.
- Adventure HUD step 4 checked (ADR-309): the `hud-*` smokes shoot the map at five sizes, three scales and both mirrors (a scenario's
  `Resolution` runs its group with an `override.cfg`, Movie Maker ignoring `--resolution`); the UI scale is lowered on small windows
  (`InterfaceSettings.ScaleFor`, [presentation.md](../docs/design/presentation.md)); `game-town-build` scrolls the Hall; `game-map-budget` logs the map's budget; a LAN game
  run on one machine. Open: the army strip has no room on under ~1,000 px of UI width.
- The painted UI frames are in (ADR-294; `textures/ui/frames/`, `UiFrames.Painted.cs`): the eight pieces of ui-element-prompts.md's
  "Frames and panels" on windows, title plates, the bottom row, tooltips and the hover card, the bars, the side column, the minimap and
  dividers; high contrast and a missing file keep the flat look.
- The adventure HUD redesign recorded (ADR-309; [plan](../docs/papers/adventure-hud-plan.md)): the owner's six mockups decided row by
  row into one arrangement, mirrored or not, with a bottom row of equal panels and a 2 × 5 icon grid; it supersedes in part ADR-156,
  ADR-186, ADR-191, ADR-204 and ADR-210. HUD-1 and HUD-2 answered in ADR-317. Already in: the town list's build
  mark with the fully built rule (`BuildingTree.IsFullyBuilt`), the mark over a route's end (`AdventureCursors.RouteEndOf`), the
  replay bar's icons and the level icons on Switch level (icon sheets 30–32). New prompt file
  [question-picture-prompts.md](../docs/content/prompts/question-picture-prompts.md); the UI element and question picture prompts are
  one ready block each. Step 2 begun: the layout is a mirrored flag (`LayoutSettings.Mirrored`; older layouts load as the default or
  its mirror; the Layout tab offers the mirror) and the UI scale is a setting
  (`InterfaceSettings.UiScalePercent`, 100/150/200). The hero card (`HeroCard`), the descriptions by
  ownership (`MapDescriptions`), the route's day tags (`RouteDays`) and End turn's question (`EndTurnCheck`) are Core models; the keys
  and action buttons read the hotkey table (`AdventureHotkeys`). Step 3: the resources on a top bar over the
  full-screen panels (`ResourceTopBar`), the status bar's subject and detail, the turn banner and timer pill, the minimap's caption,
  zoom buttons, frame and pictograms, the hero list (portraits, bars, hover card) and the town list (four slots), the bottom row (hero
  card, army strip, 2×5 action grid with Move, End turn's hourglass and question), the route's day colours and tags, the map's hover
  card, the question card (picture placeholders, a list past four answers), notices with Continue, the dim behind questions and the
  pause card, the LAN chat by the town list, the replay bar's day slider, the army strip cut with a fade on narrow screens and the UI
  scale on the Layout tab (applied at start and when changed): step 3 done. Next: step 4, the check at every target size, UI scale and
  mirror.
- Necropolis heroes: three living humans, four liches, six vampires, a ghost, a wraith and five other dead; prompts
  rewritten, data unchanged (ADR-307).
- Dungeon heroes: four minotaurs, three troglodytes, a medusa and two humans among the dark elves; prompts rewritten,
  data unchanged (ADR-305).
- Academy heroes: three dwarves, five ageless djinn (four renamed), a naga and a golem (Talos); the naga Sesha replaces Mirela
  Quist, new campaign mage Halvor Brenn; prompts rewritten; generator version 14, maps re-pinned (ADR-303).
- Hero portrait prompts: women's hair medium to long, and a pose of each kind on every sheet (towards the viewer, left, right,
  chin raised) instead of all facing right; Sylvan men beardless, no wide faces, some slightly East Asian; the twenty Haven
  portraits cut into `textures/ui/heroes/`, not yet shown in the game (ADR-299).
- Campaign heroes and the hero portraits redone (ADR-298): 48 campaign heroes (4 per town, 8 each for Conflux and Dragon
  Utopia) never drawn at random; 14 heroes renamed as men (about a third women); varied close-crop prompts. Generator version 13.
- Stronghold's Wolf Rider line moved to tier 2 and the Centaur line to tier 3, numbers swapped with the tier; generator version 12,
  maps re-pinned (ADR-295).
- The town screen plan's step 3, done (ADR-297, ADR-300, ADR-301, ADR-302, ADR-304, ADR-306, ADR-308): `TownScene3D` behind the town screen's bars, plots read from
  `plot_*` markers and shown as the town has them (model, the layout's greybox or a block; scaffolding the day it is built; citizens'
  homes on the closed lines under the Capitol), hover and pick opening the windows; greybox layouts for all eight playable towns,
  checked in the game (smoke `game-town-layouts`); walls as the siege has them, streets and houses by the town hall's level, banners in
  the owner's colour and the garrison hero's banner on the keep (`TownScenery`, smoke `game-town-states`); the camera turned ±25°
  with Q and E, zoomed in two steps by the lens, easing toward a building behind its window and back (smoke `game-town-camera`); the
  bronze outline, name and state on the status bar, unused land that can be built on picked too (a ghost of it, a click for the Hall),
  ← → and the d-pad walking a ring of plots, "Show in town" from the Hall, and the construction scene (the building rising through its
  scaffolding in dust, the Capitol's homes with it, by the speed setting; smoke `game-town-pick`, `game-town-build`); the fade through
  black from the map into the hero shot and the layout loaded ahead on a route to an own town or at the turn's start, about 15 ms to
  open (ADR-306, smoke `game-town-arrival`, `game-town-route`); the budget overlay on F3 (triangles, draw calls, video memory, frame
  time, opening time; `--budget=2560x1440`, smoke `game-town-budget`), the budget set at 2,000 draw calls with the shadow cascades
  counted, and each layout's resources let go when another replaces it (ADR-308). Open: the bell (step 4's sounds), the budget measured
  on the reference PC and the Deck. Next is step 4 (Haven and Inferno in full art).
- The town screen plan's step 2 (ADR-296): the game's only town screen is the new one, its windows over the key painting with a strip
  of the town's buildings (Hall with columns by kind and requirement links, Recruitment and the dwelling window, Mage guild, Tavern,
  Marketplace, Blacksmith, Fort, Caravan, governor list, Transformer), the bars with Split, Upgrade all, Swap and Dismiss, rename and
  ◄ ►; in core `TownOverview`, `TownPlans`, Recruit all, Upgrade all, dismissing, renaming, the rumour table, resource for resource
  and sending to an ally. `TownPanel` stays in the 2D harness. Next is step 3 (the 3D scene in greybox).
- The town screen plan's steps 0 and 1 (ADR-294): the shell, Haven's greybox style frame (`scenes/towns/haven.tscn`), two font
  pairings for the owner's pick (`game-fonts-b`), nine-slice frames, the shared widgets, the heroes' swap and the stack spread. Open:
  the owner's font pick, the frame budget on the reference PC and the Deck.
- Sylvan creature prompts redone to the owner's review: faerie pixies, male saber dancers, huntress and male archer with
  recurve bows, ridden pegasi, ghostly moon doe, black dire wolf, no moss or leaves on bodies (ADR-293).
- The town screen plan's questions answered (ADR-292: the proposals, no creatures or hero models in the scene, art after the key
  paintings) and its roadmap broken into tasks per step ([implementation plan](../docs/papers/town-screen-plan.md#implementation-plan));
  next is step 0's greybox shell and Haven's style frame.
- The Capitol needs six dwellings of tiers 1–4 (ADR-291, owner's new rule with the TOWN-15 answer): in build, the town tree, the editor,
  the validator and the AI; the plan's plots show unused land when not built and citizens' homes on the two closed lines once the
  Capitol stands.
- The editor plan's second check (ADR-290): every section checked against the code; built what was left out: the gate links drawn as
  arrows while LinkGates is picked, Escape that drops the tool's half-done action, the selection or the tool, a problem's click that
  selects the culprit, the fairness numbers worked out in the background, the Monster and Hero tools' ghost, the owner on the status
  bar and Test on the toolbar. Smoke `editor-link-arrows`.
- Creature portraits in high contrast, plain bases and clearly upgraded upgrades on every sheet; Academy creatures redone to the
  owner's review (no teal, musket gremlin, female djinn sultan, living colossus and steel titan); the thanes, efreet and golden golem
  drawn as Academy by lore (A6), the specter and banshee as Necropolis (N5), the wolves as Sylvan (S5) and the gogs and breeders as
  Inferno (I5, I6), all still neutral in the game; the last neutral sheet X1 (mammoth, war mammoth, bandit, troll) cut in
  2026-11-26 (ADR-289).
- The editor app split (ADR-288): `Main` (about 540 lines, from 1452) makes the lasting parts, builds each map's views and panels and
  maps the input; the commands, menus and windows are composers by area (`FileComposer`, `EditComposer`, `MapComposer`,
  `ViewComposer`, `TestComposer`, `WindowComposer`, `GenerateComposer`, `MenuComposer`, `ContextMenuComposer`) over a shared
  `EditorParts`; folders in `EditorFolders`. No change in behaviour; every editor smoke scenario passes.
- Editor icons C4, C7, C12 and C13: the owner's sheets cut into `textures/ui/icons/` (22 files); every editor command, panel and tab
  now has its drawn icon, none a lettered placeholder.
- The other level ghosted and the height falloff (ADR-287): View > Ghost the other level (the minimap's box and the map's context menu
  too; `MapViewContext.GhostOtherLevel`) mixes the other level's terrain colours into the shown ground (`terrain_splat.gdshader`'s
  `ghost_map`, `AdventureMapView.Ghost`) and the minimap; the Height tool's Falloff (0–6 tiles, `HeightEditor` brushes' `falloff`).
  Tests in `HeightEditorTests`; smoke `editor-minimap`.
- Editor context menus and Object tool options (ADR-286): a right click on the map (by what is selected; a thing under the pointer is
  selected first), a browser entry (Object, Favourite, Find on the map) or a panel's header or side bar button opens a menu of registry
  commands (`CommandPopup`, shared with the menu bar; `MenuItems.Tidy`); the Object tool's Random variant (`BrowserCatalog.VariantsOf`,
  `EntryEditor.PlaceAny`, drawn from the scenario's random numbers, suiting the terrain) and Snap entrance to a road
  (`EntryEditor.Spot`, `Preview`). Tests `ObjectToolOptionsTests`, `MenuItemsTests`; smoke `editor-context-menus`.
- Creature and puzzle prompts redone to the key paintings, creature sheets 2 × 2 (five a town), rocky ground dark granite in the
  prompts and as a placeholder tint (ADR-285).
- Faction key paintings (ADR-284): the owner's town paintings (19, every town incl. Conflux and Dragon Utopia) in
  `docs/content/art/towns/` set each faction's look; [faction-art.md](../docs/content/faction-art.md) describes them and the recipe for
  more. Town-model, town-icon, town-screen background, puzzle and Necropolis backdrop prompts aligned; three existing pictures to
  regenerate.
- The editor's Measure tool (U, ADR-283): two clicks, the route the game's pathfinding takes drawn by day (the world view's
  `PathPreview`), its steps, points and days in the status bar; options: movement points a day and the player. Core `MapMeasure` over
  `PathFinder.FindPathFor` (a hero not on the map). Smoke `editor-measure`.
- Editor plan check and side bars (ADR-282): IDE-like side bars with a button per panel, one panel per region under a header, an
  icon-only tool palette, the scroll bar's room kept in every scrolled editor panel (`UiScroll`; an editor hang at some widths), Find
  (Ctrl+F) by name, id or kind ("gold mine"), Go to by id, an orthographic top-down view, icon prompts C12 and C13. The gaps the check
  found are in the plan's "After the close" and the roadmap. Smoke `editor-side-bars`.
- Editor overhaul, step 3's done-when (ADR-281): content is picked from pictures everywhere (the Monster tool's creature through
  `ToolOptions.Picker`, the Victory and loss tab's hero and artifact, crests on Generate's towns; `PicturePicker.SetItems`); "Any
  player" in a condition no longer becomes the first player. Smoke `editor-content-pickers`.
- Editor overhaul closed (step 6 task 7, ADR-280; ADR-247 implemented): the plan's target list ticked item by item; every tool has a
  key and a status-bar hint when picked (`IEditorTool.ClickHint`); View > Store bookmark. The plan stays in `docs/papers/` as the
  report. Left open in the roadmap: the first-use test with a person, the owner's look at the workspace.
- Editor overhaul, step 6 task 6 (ADR-279): a scripted first use (smoke `editor-first-use`) and its fixes: the Object tool places a
  town, mine, provider, garrison or dwelling for an owner (`EntryEditor.HasOwner`); fixes for a player without a town (nearest neutral
  town) and a hero without an army (`HeroArmyFix`, the starter army); the blank map's next steps in the status bar; one extension on a
  saved name (`RecentFiles.WithExtension`). Tests `FirstMapTests`.
- Editor overhaul, step 6 task 5 (ADR-278): `tools/perf-editor.ps1` times the editor on a generated 256 × 256 two-level map
  (`--perf=`, `EditorPerfProbe`; `FrameStats` and `EditorTimings` with the budgets in the core, tests `EditorTimingsTests`). Hot spots
  fixed: `GroundEdit` compares whole corner arrays (`AdventureMap.Corners`), the minimap repaints only painted tiles, ground chunks are
  computed in parallel from pooled arrays, roads and rivers filled in one buffer. Open 2.4 → 1.3 s, painting 67 → ~110 fps.
- Editor overhaul, step 6 tasks 3 and 4: Help > Sample maps (smoke `editor-samples`); UI scale and contrast (ADR-277): the editor fits
  any window at any scale (regions capped to a share of the room, overlay boxes scroll, Template and Problems bars wrap), a High contrast
  preference switched live through `UiTheme.Apply` and theme variations; AutoInput points are UI points and reveal hidden tabs. Smoke
  `editor-scale-100/150/200`, `editor-contrast`.
- Editor overhaul, step 6 task 2 (ADR-276): F1 help. `HelpBook` (Core.Domain.Editing) makes pages from tools.md and random-maps.md
  (bold-led paragraphs and bullets, anchors as ids, aliases, decision numbers dropped), built into Godot.UI as embedded resources;
  `EditorHelp` finds the page for the hovered control (`IHelpTopics`, tags, text, node names; the Template tab prefers random-maps.md);
  `HelpWindow` lists, searches and links the pages. tools.md gained leads for Start zones, Height, Link gates, the Grail and each kind
  of problem. Tests `HelpBookTests` (on the real docs); smoke `editor-help`.
- Editor overhaul, step 6 task 1 (ADR-275): the shortcut editor. Preferences has a Shortcuts tab (`ShortcutEditor`): click a key, press
  the new one; None, Default, a filter; conflicts in red and OK disabled while any. The rules in the core (`KeyChord`,
  `ShortcutBindings`: Resolve, Changes, Conflicts); the registry's `UseShortcuts`, the commands' `DefaultShortcut`; the changes kept in
  `editor-settings.cfg` (`ShortcutStore`). Tests `ShortcutBindingsTests`; smoke `editor-shortcuts`.
- Editor overhaul, step 5 tasks 7 and 8 (ADR-274): Generate in the template editor runs off the main thread and shows the map in the
  Preview tab beside the graph (`ZonePicture` in the core, `ZonePictureView`; zones outlined and named; Open in map editor through
  `TemplateEditorHost.Open`). The Seeds tab's Generate many runs `TemplateBatch.RunAsync` (N seeds, capped parallel, cancellable; each
  map's `sim maps` checks and fairness imbalances) into a gallery of thumbnails with the spread over the batch. Tests
  `TemplateBatchTests`; smoke `editor-template-preview`, `editor-template-batch`. Step 5 is done.
- Editor overhaul, step 5 task 6 (ADR-273): the template inspector edits every field: tick-box pickers for a zone's terrains and neutral
  town types, the week events' factions and the roads' mines; start buildings by level and start dwellings by tier; road type and gates,
  weeks before events. Zone presets: `ZonePresets` (Rich treasure, Mine junction, Guarded start), the session's `AddZone(preset)` and
  `ApplyPreset`, user presets as `*.ewzone.json` in `user://template-presets/` (`ZonePresetFolder` in Core.Data, the editor's
  `ZonePresetFiles` behind `IZonePresetFiles`); + Preset, Apply preset, Save as preset…, Delete preset. Tests `ZonePresetTests` and the
  undo theory; smoke `editor-template-presets`.
- Editor overhaul, step 5 task 5 (ADR-272): mirror tools. `TemplateEditorSession.MakeMirror` adds the images of zones under the
  template's symmetry (new ids, free slots, a mirror cycle, mirrored graph places, the connections' images); while a cycle is closed an
  edit carries its changed fields to the images (`TemplateMirrors.Carry`) and Connect / a connection change / Disconnect apply to the
  connection's images; `BreakMirror` unlinks a cycle. Mirror over the graph and in the inspectors; dotted mirror lines. Tests
  `TemplateMirrorTests`; smoke `editor-template-mirror`.
- Editor overhaul, step 5 tasks 3 and 4 (ADR-270, ADR-271): the template graph. Zones are cards (type colour and icon, owner, team,
  size, monsters, towns, mines), connections carry labels (kind, guard, value, passages, chance); Snap to grid, Align in a row / column,
  Spread across / down and Arrange sit over the graph (`TemplateGraph` in Core.Generation holds the geometry). Multi-select with
  Ctrl/Shift + click and a marquee; a selection drags as one step (`MoveZones`); `TemplateFragment` with the session's `Copy`, `Paste`,
  `Duplicate` and `RemoveZones` (new ids, free player slots, inner connections and mirrors). Edit > Select all / Deselect / Cut / Copy /
  Paste / Duplicate / Delete follow the tab shown. The blank template's zones are 3 units apart. Tests `TemplateGraphTests` and the
  undo theory; smoke `editor-template-graph`.
- Editor overhaul, step 5 task 2 (ADR-269): template files. `TemplateFileService` (Godot.UI, Editor/Shell) over the app's
  `ITemplateFiles` (`TemplateFiles` in the editor): New, Open, Save, Save as, recent, shipped templates read-only (saved as a copy),
  "Template*" over unsaved work, the question before leaving it (quitting asks for the template first), the autosave and its recovery
  offered when the Template tab first shows. `AutosaveFolder` (Core.Data) is shared by `MapAutosaves` and `TemplateAutosaves`;
  `EditorFileDialog` is both services' dialog. File > Open / Save / Save as follow the tab shown. Tests `TemplateAutosavesTests`; smoke
  `editor-template-files`.
- Editor overhaul, step 5 task 1 (ADR-268): template undo. `TemplateEditorSession` records every change as a named step of whole
  templates (`UndoHistory`, `IUndoSession` shared with `MapEditorSession`), `BeginStep`/`EndStep` for a drag, `Load` starts the history
  anew, `TemplateChanged.Replaced` after an undo; the template editor shows its History beside the Issues, and Undo / Redo follow the tab
  shown. Tests in `TemplateEditorSessionTests`; smoke `editor-template-undo`.
- Editor icons: 77 files cut from the owner's sheets of `editor-icon-prompts.md` into `textures/ui/icons/`;
  `UiIcon` has their values (the file name is the value in snake case), `IEditorTool.Icon` gives each tool its own, and the commands,
  panel tabs, problems, layers, favourites, brush and height options and the template editor's lists show them.
- Editor overhaul, step 4 task 8 (ADR-267), which closes step 4: play-test. `PlayTestArguments` (Core.Domain/Game) reads the game's
  `--player= --others= --reveal --start= --day= --cheats` (`LaunchArguments.PlayTest`) and prepares the map; `PlayTestRules` in
  `GameOptions.PlayTest` (save format 7) sets the day, the start tile and the reveal at `GameSession.Start`, and idles the others in
  `GameDirector`; cheat commands `CheatResourcesCommand`, `CheatLevelsCommand`, `CheatCreaturesCommand`; never ranked
  (`ScoreRules.IsRanked`). The game starts a play-test at once (`PlayTestComposer`) with `CheatPanel`; the editor's Test (F5,
  `PlayTestWindow`) saves to a temporary file and starts the game (`PlayTestLaunch`, `EditorPreferences.GamePath`). Tests
  `PlayTestTests`; smokes `editor-playtest-args`, `game-playtest`. Next: step 3's done-when (the drop-downs below), then step 5.
- Editor overhaul, step 4 task 7 (ADR-266): the fairness report and the exports. `MapReport` (Core.Domain/Analysis) lays out
  `MapAnalysis.Fairness` as a table (`FairnessTable`) and the whole report as Markdown with the problems; `FairnessPanel` (Godot.UI, a
  right-region tab) shows it and computes it while shown; File > Export report (Markdown) and Export map picture (PNG, `MapPicture`: a
  viewport sharing the map's world, top-down) through `FileService.PickExport`. Tests `MapReportTests`; smoke `editor-fairness`.
- Editor overhaul, step 4 task 6 (ADR-265): fix-its. `MapIssue.Fix` (`MapFix`: `LinkGatesFix`, `GateExitFix`, `OwnerFix`) where the
  answer is clear (gates with one possible partner, a missing player's things made neutral, a player's only neutral start-zone town);
  `MapEditorSession.Fix` runs one as an undo step and refuses it when the map changed since the check. The Problems panel's Fix button
  runs the selected one. Tests `MapFixTests`.
- Editor overhaul, step 4 task 5 (ADR-264): overlays. `MapOverlays` (Core.Domain/Analysis) computes passability, owners, guard strength,
  reach from a `MapAnalysis.Starts` start or a cell, zones and height contours per level as tinted cells or lines with a legend;
  `GeneratedZones` (Core.Generation) lays a generated map's zones out again from its description. `OverlayView` (Godot.Shared) draws
  one multimesh per overlay; `OverlaysPanel` (Godot.UI, a right-region tab) chooses it and shows `OverlayLegend` over the map view.
  Tests `MapOverlaysTests`; smoke `editor-overlays`.
- Editor overhaul, step 4 task 4 (ADR-263): `MapAnalysis` (Core.Domain/Analysis) over any `GameState`: `Reach` in days by the game's
  step costs for a scout of the start's faction that walks past guards and pickups (`PathFinder.CostsFor`, `passThrough`), `GuardStrength` per cell, `GuardPower`, `TreasureValue`, and `Fairness` per start
  with warnings over 20 % from the mean. `MapFairness` and `TreasurePlacer` take guard power and gold values from it; `sim fairness
  --verbose` prints it. Tests `MapAnalysisTests`.
- Editor overhaul, step 4 task 3 (ADR-262): layers. `MapLayers` (`MapEditorSession.Layers`, Core.Domain) hides and locks per `MapLayer`;
  what is hidden or locked is not selected (`SelectionEditor`) or erased (`EraseEditor`), and leaves the selection when its layer
  changes (`MapLayersChanged`). `MapViewContext.Hidden` hides kinds in the shared map views; the Layers tab is `LayersPanel`. Tests
  `EditorLayersTests`; smoke `editor-layers`.
- Editor overhaul, step 4 task 2 (ADR-261): the minimap `MinimapPanel` under the right region's tabs (`EditorWorkspace.SetFooter`; the
  HUD's `MinimapWidget` with `DragMoves`, `ViewFrame`, `GhostOtherLevel`, `Refresh`); Go to (Ctrl+G, `GoToBox` over `MapGoTo.Find`,
  results are `MapLink`s run through the inspector's jump). `EditorCamera.Centre` puts a tile in the middle of the map view (Go to, the
  Problems panel, the events, the minimap, switching level). Tests `MapGoToTests`; smoke `editor-minimap`.
- Editor overhaul, step 4 task 1 (ADR-260): the editor's own camera `EditorCamera` (Godot.Shared, beside `StrategyCamera`): tilted or top
  down (View > Top-down view), middle-button drag, the wheel zooming by a share of the distance; F frames the selection
  (`MapSelection.Cells`), Home the whole level, both into `EditorWorkspace.MapView`; Ctrl+1 … 9 / 1 … 9 bookmarks (`CameraBookmarks`).
  AutoInput has `mdrag`. Smoke `editor-camera`.
- Editor overhaul, step 3 task 10 (ADR-259): the new-map wizard `NewMapWizard` (File → New map, Ctrl+N; replaces New, New (2 levels) and
  From template): size, levels and ground, players and their kind, a template; it ends on a blank map (`NewMapSettings`,
  `BlankScenario.Create(settings)`) or in the Generate tab (`GeneratePanel.Preset`, `MapSizes.Nearest`, `EditorMapGenerator`'s `humans`).
  The empty state `EmptyStateCard` over the start-up map offers the wizard, Open and `SampleMaps`. Tests `NewMapTests`; smoke
  `editor-new-map`. Next: step 3's done-when: replace the
  remaining drop-downs (`ConditionsPanel`, `BansPanel`, `GeneralSettingsPanel` difficulty, `EventsPanel` quest kind, `GeneratePanel`,
  `TemplateEditorPanel`, `ToolOptions`, `PreferencesWindow`, the `ObjectBrowser` and `ProblemsPanel` filters), then step 4.
- Editor overhaul, step 3 task 9 (ADR-258, EDIT-11): the map's texts in one core list (`MapTexts.List`, `MapText` with an id, group and
  place) set through `MapTextEditor.Set` (the session's `Texts`), which makes each text's own panel edit; the map settings window's Texts
  tab (`TextsPanel`, Map → Texts) edits them in place with a search box. `MapTextsTests` fails when a string the map file writes is
  neither a listed text nor named as not one. Smoke `editor-texts`.
- Editor overhaul, step 3 task 8 (ADR-257, map format 44): rumours (`ScenarioRules.Rumours`, the Rumours tab `RumoursPanel`, the taverns
  show `TavernRules.Rumour`), a player's factions (`Player.Factions`, `PlayerFactions`, the Players tab's Factions menu, the new-game
  screen's `CrestPicker.Towns`, a random choice drawn among them), object names (`MapObject.Name`/`GivenName`/`Label`, a town's is its
  name; `ObjectEditor.SetName`, the inspector's Name field, `ObjectNames`, the quest form takes names, `NameCheck`), custom heroes
  (`Hero.Biography`, `Hero.Portrait`, `HeroEditor.SetName`/`SetBiography`/`SetPortrait`/`SetSkill`; the hero screen shows the
  biography). `FactionsCheck` warns of a fixed town outside a player's factions. Tests `MapContentTests`; smoke `editor-map-content`.
- Editor overhaul, step 3 task 7 (ADR-256): the map settings window `MapSettingsWindow` (F7, Map menu) with the tabs General
  (`GeneralSettingsPanel`: name, description, difficulty, hero limit, arena), Players (`PlayersPanel`, now with teams locked and team
  counts), Victory and loss (`ConditionsPanel`), Bans (`BansPanel`) and Week events (`WeekEventsPanel`); the right region keeps
  Inspector, Events and Generate; `MapPropertiesPanel` is gone. Also from the review of tasks 5 and 6: a mine's guard is two fields
  (`MineGuardCreature`, `MineGuardCount`), a "—" number box applies a typed number on Enter, chests' values wait for "Fixed values", a
  multi-edit that throws is taken back, a retyped town stays selected (`EditorContext.ReplaceObject`). Smoke `editor-map-settings`.
- Editor overhaul, step 3 tasks 5 and 6 (ADR-255). Multi-edit: `ObjectProperty<TObject, TValue>` and `SharedValue<T>`, the field
  list `ObjectProperties`, `MapEditorSession.EditAll` (one undo step, all or none) and `ObjectsOfOneKind`; the inspector's
  sections take a list of objects, `InspectorForm` binds fields with "—" for differing values, the Select tool opens several
  objects in the inspector. Pickers: `PicturePicker` / `PickerItems` (Godot.UI) for creatures, heroes, artifacts, spells and
  skills in the inspector and the Events tab's event form. Also from the review of tasks 3 and 4: thumbnails only for models no
  other entry shares, quest links never to the quest object itself or to an id of the wrong kind, a jump switches to the Select
  tool, a gate's missing target is named. Tests `EditorMultiEditTests`, `EditorLinksTests`; smoke `editor-multi-edit`.
- Editor overhaul, step 3 tasks 3 and 4 (ADR-254). Thumbnails: `PlaceholderModel` (Godot.Shared: the parts of an object's
  stand-in model, drawn by `MapObjectsView`), `ThumbnailRenderer` (hidden `SubViewport`s, PNG cache by the model's hash in
  `user://cache/thumbs/`), used by `ObjectBrowser` after icons and before the lettered placeholder. Inspector: `InspectorPart`
  (identity, contents, guard, messages, links, events) with `InspectorForm.In`, closed parts kept in the settings; jump links
  from `MapLinks` (Core.Domain.Editing), `InspectorPanel.LinkRequested`. Tests `EditorLinksTests`; smoke
  `editor-inspector-sections`.
- Editor overhaul, step 3 tasks 1 and 2 (ADR-253). Core: `BrowserCatalog` / `BrowserEntry` / `BrowserCategory` (every map object
  kind has a category; monsters and dwellings per creature, pickups per artifact, the hero), `BrowserCatalog.Search`, `BrowserLists`
  (favourites, recent), `EntryEditor` (`session.Placing`: `Check` for the ghost, `Place` as one step), `HeroEditor.CanPlace`,
  `SceneryTable.KindOf`. UI: `ObjectBrowser` under the tool palette in the left region, `BrowserChoice` shared with `ObjectTool`
  (O; ghost through `SelectionView.ShowMove`); the Object tool's drop-down and stamp buttons are gone. `AutoInput` no longer aims at a
  button a scroll box has scrolled out of view. Tests `EditorBrowserTests`; smoke `editor-browser-place`.
- Editor overhaul, step 2 tasks 7 and 8 (ADR-252); step 2 is complete. Scenery orientation: `Orientation` (mirrored, then 0 to 3
  quarter turns clockwise) on `Scenery`; `MapObject.Footprint` / `KnownObject.Footprint` are the shape as it lies
  (`Footprint.Oriented`), read by the cell index, the fog's memory, the minimap and `MapObjectsView`; `ObjectEditor.Rotate` /
  `Mirror` / `CheckTurn` (`SceneryTurner`: round the middle of the box, all or none, one step, `MapObjectMoved` per piece) and
  `SelectionEditor.Rotate` / `Mirror`. Map format 43 (`turns`, `mirrored` on scenery; step `OlderSceneryIsNotTurned`; sample v43;
  stamps of an older map format are upgraded on reading, sample `v01-map42`). Scatter: `ScatterEditor` in Core.Generation
  (`ScatterOptions`: density, kinds, keep paths open; `SceneryPlacer.Pick`), through `MapEditorSession.AsOneStep(description,
  random => …)`, whose undo restores the random state. UI: `ScatterTool` (no key: S pans the camera; scatters on release over the stroke's tiles), commands
  Rotate scenery (Ctrl+R) and Mirror scenery (Ctrl+M). Tests `SceneryOrientationTests`, `ScatterEditorTests`, cases in
  `EditorUndoTests`; smoke `editor-scatter-rotate`.
- Editor overhaul, step 2 tasks 9 and 10 (ADR-250, ADR-251). Core:
  `MapEditorSession.Resize(width, height, anchor)`, `Crop()`, `Shift(dx, dy)` and their `Check…` (a `ResizeCheck`: the new frame and
  what would leave the map), all through `MapResizer`: what is outside is removed by the other editors, then one command reframes
  the map in place (`AdventureMap.Reframed` / `TakeFrom`, `GameState.Reframe`: objects, heroes, the guard index), moves the event
  cells and the places event actions name, moves or drops the Grail, and publishes `MapResized`. Sizes 16 to 256 a side
  (`MapSizes.MinDimension`), square or not. Data: stamps (`Core.Data/Stamps`: `StampDocument` v1, `StampSerializer`, `StampFolder`;
  pinned sample in `tests/.../Data/StampSamples`). UI: `ResizeWindow` (size, presets, anchor, shift, the list of what is removed),
  `NameBox`, commands Resize map, Crop to selection, Save selection as stamp; the browser lists the stamps and hands one to the
  Paste tool; the app builds the world's views again on `MapResized` (a new `MapViewContext`). Tests `EditorResizeTests`,
  `StampFormatTests`, cases in `EditorUndoTests`; smokes `editor-resize`, `editor-select-move-paste`.
- Editor overhaul, step 2 tasks 4 to 6 (ADR-250). Core: `MapFragment` and `FragmentEditor` (`session.Fragments`: `Copy`, `Cut`,
  `CheckPaste`, `Paste` with `FragmentLayers`, `DuplicateAt`; new ids, links remapped inside, dropped to outside; no heroes, start
  zones or event cells); objects are copied through `IMapObjectCopier`, implemented in Core.Data by `MapObjectCopier` over the map
  format's codecs and passed to `MapEditorSession` (`copier:`; without one, copying an object throws). `Brush` (size 1 to 9, square or
  round, `Line`), `TerrainEditor` paints tile sets and has `Fill`; `EraseEditor` (`session.Erasing`: `Erase` under tiles,
  `EraseSelection`, `EraseKinds`); `MapEventEditor.RemoveCells`; `EditorContext.AsOneStep` for operations made of several edits.
  UI: `BrushTool` paints along lines, Shift + click line, brush outline (`SelectionView.ShowBrush`), `TileBrushTool` with the shared
  `EditorToolContext.Brush`; Terrain tool (T) with Fill; `EraseTool` (E) and `PasteTool` in `Tools/FragmentTools.cs`; commands Cut,
  Copy, Paste, Duplicate; the clipboard (`EditorClipboard`) is the app's and outlives the map. A key that ran a command is ignored by the camera while held (E is Erase and
  the camera's turn key). Open for the owner: a cut and paste gives new ids, so conditions and events that name the object lose it. Tests `EditorFragmentTests`, cases in `EditorUndoTests`; smoke
  `editor-clipboard`.
- Editor overhaul, step 2 tasks 1 to 3 (ADR-250). Core: `MapSelection` (tiles, objects, heroes, event names) on the session,
  changed only through `session.Selecting` (`SelectionEditor`: `At`, `In` a `TileArea`, `OfKind`, `Everything` with a
  `SelectionFilter`; `Set` / `Add` / `Remove` / `Clear` publish `SelectionChanged`, no undo step; `Delete` and `Move` are one step);
  a removed thing leaves the selection. `MapMover` checks and makes moves under placement's rules and levels the ground;
  `ObjectEditor.Move`, `HeroEditor.Move`; events `MapObjectMoved`, `HeroRepositioned` (`MapObject.Position` has an internal setter,
  used only while the object is off the cell index). UI: `SelectTool` (V) and `MoveTool` (M) in `Tools/SelectTools.cs`,
  `SelectionView` (Godot.Shared) for outlines, handles, marquee and ghost; `EditorToolContext` carries the press's modifiers
  (`PointerPress`), the filter and the visible area; commands Select all (Ctrl+A, the shown level), Deselect (Escape), Delete; tools may have a
  shortcut key. Plain keys run no command while a text field has the focus. Tests `EditorSelectionTests`, cases in
  `EditorUndoTests`; smoke `editor-selection`.
- Editor overhaul, step 1 tasks 10 to 12 (ADR-250), which close step 1. `CommandPalette` (Ctrl+Shift+P; `CommandSearch` in core
  ranks the names) offers the commands that can run now. `EditorPreferences` (core record with its ranges) are edited in
  `PreferencesWindow` (Ctrl+,), kept by `PreferencesStore` in `EditorSettingsFile` and applied by the app: the window's
  `ContentScaleFactor`, `FileService.AutosaveMinutes`, the camera's `PanSpeed`, `RotateSpeedDegrees` and new `ZoomStep`, the size
  of a new map. The editor runs `UiTheme.Apply(compact: true)` (14 px font, tighter spacing); `PlaceholderIcons` draws a tile with
  two letters for every tool and command without art (menus, toolbar, tool palette, command palette). `EditorWorkspace` has pages
  with tabs after the menus (`AddPage`, `ShowPage`): Map (the regions) and Template (`TemplateEditorPanel`, no longer an overlay;
  its Close button and Escape are gone); map-view commands are greyed on the Template tab. The palette, Preferences and the
  `QuestionBox` share `EditorOverlay`. `StrategyCamera` ignores its keys while a text field is edited (the game too) and while the app says so (`KeysBlocked`: an overlay, the Template tab). The template panel is made once and moved into each new workspace.
  `AutoInput` takes `key:Ctrl+Shift+P`. The compact theme moved the `editor-*` smoke clicks; new smokes `editor-palette` and
  `editor-preferences`.
- Editor overhaul, step 1 tasks 8 and 9 (ADR-250): `FileService` (`Godot.UI/Editor/Shell/`) owns the map's file: Open, Save, Save
  as (Godot's `FileDialog`, native unless the run is scripted), Open recent (`RecentFiles`, ten, in `EditorSettingsFile`, which the
  workspace's layout shares), the title's asterisk, the question over unsaved work (`QuestionBox`: New, From template, Open, Quit,
  the window's close request), the autosave every 2 minutes and the recovery offer at start. Every map the app shows goes through
  it (`Start`, `OpenNew`). It reads and writes through `IMapFiles`, which the app implements (`MapFiles`) with the map format and
  `MapAutosaves` (Core.Data: the newest five autosaves, the session marker with its process id and the last safe time).
  `MapEditorSession.MarkUnsaved` marks a restored map as unsaved work. The name field is gone. With `--settings=` the editor keeps
  its maps folder and autosaves beside that file. Smokes `editor-files` and `editor-recovery`.
- Editor overhaul, step 1 task 7 (ADR-250): `UndoHistory` remembers the position saved at (`MarkSaved`), so
  `MapEditorSession.IsDirty` is exact (an undo back to the saved step is clean; a step recorded over the saved one, or the saved
  one dropped from a full history, stays dirty until the next save); `UnsavedWorkChanged` is published when it flips. The editor's
  status bar reads it. Tests in `EditorHistoryTests`.
- Editor overhaul, step 1 tasks 5 and 6 (ADR-250): the bottom region holds `ProblemsPanel` (the validator on a copy of the map, on a
  task, 0.2 s after the last change; counts, a filter by severity and by `IssueKind`, which the validator now sets on every
  `MapIssue` from its check), `HistoryPanel` (a click jumps, `UndoTo`) and `OutputPanel` (the messages, kept in an `EditorLog`);
  `StatusBarView` under the regions shows the pointed tile, the last message, the background work, the problem counts, the save
  state and the zoom (`StrategyCamera.ZoomPercent`). `ValidationPanel` and the top bar's status row are gone, so the `editor-*`
  smoke clicks moved 29 px up; new smoke `editor-bottom-panels`.
- Editor overhaul, step 1 task 4 (ADR-250): `UndoHistory` is a list of steps with a position (`Steps`, `Position`, `Count`);
  `MapEditorSession.UndoTo(step)` jumps there by single undos or redos and publishes one `UndoHistoryChanged`, which now carries the
  position and the count; tests in `EditorHistoryTests`.
- Editor overhaul, step 1 task 3 (ADR-250): `CommandRegistry` (`Godot.UI/Editor/Shell/`) holds every action of the editor as an
  `EditorCommand` (id, name, icon, shortcut, why it cannot run, whether it is on); `MenuBarView` and `ToolbarView` are built from it
  and the app hands it the unhandled keys. The file row and the workspace's own toggle buttons are gone; the map's name field stays
  beside the toolbar until the file dialogs (task 8). Test and Help are greyed placeholders. The top bar is 8 px taller, so the
  `editor-*` smoke clicks were re-aimed; `editor-shell` also opens the Edit and Tools menus.
- Editor overhaul, step 1 task 2 (ADR-250): the editor's tools are classes (`IEditorTool` in `Godot.UI/Editor/Tools/`: `BrushTool`
  for the five that paint, one class per tool, `EditorToolContext` for the session, the inspector and the status line); `ToolPalette`
  shows the tools it is given, and the app only routes press, drag, release and hover to the one in use. No change in behaviour.

- Editor overhaul, step 1 task 1 (ADR-250): `EditorWorkspace` (`Godot.UI/Editor/Shell/`) docks the editor's panels in three regions
  around the map (tools left, settings and inspector right, Validation bottom), with splitters, collapse, F11 and the layout kept in
  `editor-settings.cfg`; smoke `editor-shell`, the other `editor-*` scenarios re-aimed. The map is still drawn behind the regions and
  the camera centres on the window, not on the map view (the editor camera is step 4).
- ADR-250 (random maps and editor): EDIT-1 … EDIT-12 answered with the proposals (template undo, scenery rotation, new map
  content, play-test as a separate process, resize 16–256); [editor-plan.md](../docs/papers/editor-plan.md#implementation-plan) now
  has a step-by-step implementation plan; next is the step 0 greybox.
- ADR-249 (presentation): every prompt file reworked so a prompt is ready to paste: one block a sheet (cells written out),
  at most a lead and an item for variants, negatives joined in advance; no blocks borrowed from other files.
- ADR-248 (presentation): icon and portrait prompts painted realistically, not as cartoons: new style blocks, `ICON-NEG-TOON` on every
  painted sheet; the icons and crests already generated and cursor sets 1–3 are to be regenerated.
- ADR-247 (random maps and editor): the map and template editor overhaul is planned: one creator-app workspace, seven steps;
  [docs/papers/editor-plan.md](../docs/papers/editor-plan.md); nothing built.
- ADR-246 (presentation): the town screen overhaul is planned: a 3D town scene per faction with full town windows, six steps;
  [docs/papers/town-screen-plan.md](../docs/papers/town-screen-plan.md); questions TOWN-14 … TOWN-23 asked; nothing built.

## Next
1. A person's full game on Ember March (the Phase 3 exit's last check).
2. A person's play of the prologue (ADR-474): whether its lessons are enough and its numbers right; Border Watch's story is a placeholder.
3. The remaining Phase 5 items in [roadmap.md](roadmap.md) ("Presentation and UI", "Adventure HUD redesign", "Town screen overhaul", "Editor overhaul",
   "Platform and art", "Roster"); the town screen overhaul starts with the owner's answers (TOWN-14 … TOWN-23); the editor
   overhaul is closed (the plan's "After the close" list done, ADR-288), with the first-use test with a person and the owner's look
   at the workspace open.
4. The rest of ADR-507 (tier 5, the ability upgrades over ×1.15), measured with `sim worth`; the
   AI's stand-off on the prologue's seed 1 (neither main army attacks at 1.2 : 1).
5. The third code-health plan is closed (ADR-472). Left by it: `InfoSheets` as data with the localisation after 1.0 (ADR-471); the 14
   methods suppressed at CA1502's threshold of 30, split when next changed (then lower the threshold).

## Known problems
- Numbers marked *(placeholder)* in the ADRs and in [open-questions.md](open-questions.md) wait for play-testing.
