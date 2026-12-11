# Code health review and plan (2026-12-11)

The fourth review of the codebase, after [code-review-2026-11.md](code-review-2026-11.md), [refactoring-plan-2026-11.md](refactoring-plan-2026-11.md)
and [code-health-plan-2026-11-29.md](code-health-plan-2026-11-29.md) (closed 2026-12-03, ADR-472). Since then 28 commits landed
(ADR-473 … ADR-519, about 15,000 lines): the atmosphere, water and cliffs, the stand-in looks, sound, the chronicle, the town, tavern,
exchange and spell book screens, creature worth and combat roles. This review covers what that did, and three things the earlier reviews
only touched: draw calls, allocations and security. It ends with the guardrails that would have caught what was found.

**How it was done.** Ten reviewers read the code in parallel, one per area: session and flow; battles and magic; AI, pathfinding and
visibility; objects, towns and heroes; editing and generation; data, network and security; rendering and the apps; the HUD; the editor
and setup screens; the tests, tools and build. The build, the tests, the simulator's profile, map generation and the game's frame probe
were run and their numbers are below. I read the code behind every item marked *checked*; the rest is one reviewer's reading and
should be confirmed with a failing test before it is fixed. Each reviewer lists what it did not read at the end of this paper. No game
code was changed; the smoke and perf scripts now run silent by default (`-Sound` turns sound on).

## Verdict

**What is solid and should be kept:**
- **The rules of the architecture hold in the core.** No Godot in core, mutators `internal`, every front-end through `session.Execute`,
  refusals before mutation in the battle engine and the economy, determinism in the AI and the generator (ordinal sorts, id tie-breaks,
  seed streams), registries with completeness tests.
- **Every fix the last review claimed is really in the code.** Each reviewer checked its area's items; none had come undone.
- **The network boundary is careful.** Length checked before allocation, messages read by direction and strictly, commands checked
  against the link's seat, an allow-list for polymorphic types, chat cleaned and shown without markup, bounded map-event loops.
- **Build and tests are clean.** 0 warnings, 4,354 tests pass in 2 min 1 s. The AI's turn time has not moved (46.2 ms against 46.8).

**Where it falls short:**
1. **The game's frame rate fell by almost two thirds in a week and nothing noticed.** On the 256² benchmark map every budget of
   `perf-game.ps1` is missed: 43 fps idle against about 120 on 3 December. The probe is run by hand and was not run.
2. **Seven rule bugs**, two of them able to end a game wrongly or destroy troops, and **one LAN command a client should not be allowed
   to send**. Two file-path holes let a shared save or campaign make the game open a path of the sender's choice.
3. **The size guardrail does not exist.** The complexity ratchet limits a method, not a class: `TownScreenPanel` grew from 2,350 to
   3,061 lines and `PlaceholderLooks.cs` appeared at 1,602, both inside the rules.
4. **Per-control and per-object Godot resources.** A shader material per bevelled control, a mesh and a batch per distinct piece size, a
   particle system per pickup, twelve style boxes per artifact tile. Each is cheap alone; together they are the draw calls and the
   rebuild cost.
5. **Most written rules are enforced by review only.** Of the rules in `CLAUDE.md`, the build or a test enforces about half, several of
   those narrowly (table under [Guardrails](#guardrails)). One is already broken: `DemoScenario` draws from `System.Random`.

## Measurements

Release build, this laptop (NVIDIA RTX 500 Ada, mains power), working tree of 2026-12-11, generator version 26.

| Measure | 2026-12-03 | Today | Budget |
|---|---|---|---|
| Build warnings / tests | 0 / 4,147 in 100 s | 0 / 4,354 in 121 s | — |
| `sim game` ffa-8 144² ×2, 28 days, seed 1 | 46.8 ms a turn (median 25.8) | 46.2 (median 26.1) | none set |
| … of it path searches / battle estimates | 21 % / 36 % | 27 % / 42 % | — |
| `sim generate ffa-8 --size 256`, seed 1 / seed 2 | about 8 s an attempt | 14.1 s (two attempts) / 9.0 s | < 5 s |
| Game, 256² map: start | 5.2–5.6 s | 10.8 s | 7 s |
| … idle / panning | about 120 / 125 fps | 43.2 / 41.8 fps | 60 fps |
| … hot-seat switch, mean / worst | 156–197 / 318–406 ms | 904 / 1,840 ms | 500 ms |
| The same with the atmosphere setting off: idle / panning | — | 62.7 / 61.4 fps | 60 fps |
| … switch, mean / worst; start | — | 230 / 445 ms; 10.8 s | 500 ms; 7 s |

What the numbers say:
- **The atmosphere (ADR-485 … ADR-489) costs about 7 ms a frame**, and with it on a hot-seat switch takes 670 ms longer. The frame cost is
  the map-sized `FogVolume` in volumetric fog plus full SSAO. The switch cost is not explained: `AtmosphereView` does nothing on a viewer
  change, so it has to be profiled before it is fixed (Phase 2).
- **Another 8 ms a frame and 5 s of start-up arrived with the atmosphere off.** Suspects are under [Rendering](#rendering-and-draw-calls).
- **The slowest AI turns (200–400 ms) do 4–5 path searches and 0–3 battles**, so their time is in work the profile does not count.
- **`game-town-open` fails in the smoke script today**, as did all four probe runs, on Godot's exit report: 1 material, 1 shader, 11–14
  textures, 11 shaped texts and 4 fonts leaked, "6 resources still in use". Static caches added since 3 December hold Godot resources
  (`SpellBookArt.Loaded`, a static `Shader`); which ones is to be confirmed with `--verbose`. Until it is fixed the smoke suite cannot
  tell a new error from this one.

## Bugs

| # | Problem | Where | Fix |
|---|---|---|---|
| B1 | **The Undead Transformer destroys troops** when one order's result merges into a slot another order still has to transform. All orders are planned against the army as it stands, then applied one by one: footmen become skeletons and join slot 0 (4 + 10), then slot 0's own order empties it. The town screen and the AI both send several orders. *Checked.* | `Towns/TownArmyService.cs:153-178` | Build the result army on a copy (take every ordered stack out, then add the results) and swap it in. Test: both order sequences conserve the creatures the rule promises |
| B2 | **"Lose hero" and "Defeat hero" fire when the hero enters a garrison.** Both ask `state.Heroes`, which lists heroes on the map only; `EnterGarrison` removes the hero from it. A tracked hero that garrisons defeats its owner, or wins the game for the enemy, at the next settle. "Obtain artifact" and "Release hero" miss garrison heroes the same way. *Checked.* | `Game/Conditions/LoseHeroHandler.cs:16`, `DefeatHeroHandler.cs:17`, `ObtainArtifactHandler.cs:16`, `ReleaseHeroHandler.cs:31`; `Towns/TownService.cs:105` | `state.FindHero(id)` / `AllHeroesOf`. One test per condition kind with its subject in a garrison |
| B3 | **The cursor and the route's end mark read the live object, not the player's memory.** A remembered monster killed out of sight shows Visit instead of Attack, so hovering tells what changed under the fog. *Checked.* | `Cursors/AdventureCursors.cs:63-79, 97` | Decide from `known.Definition.Kind`. A fog test: remove a remembered object out of sight; cursor, route end, info sheet and description answer as before |
| B4 | **The AI drops a town as a target because of a hero it cannot see** at its gate (the method's own comment says an unseen hero is not known). *Checked.* | `AI/AiTargetValuers.Fights.cs:77-84` | `CanSee` in the pattern; otherwise value the garrison |
| B5 | **The chronicle credits a defeated player's heroes to the last battle's winner.** The slot's battle is never cleared, so heroes removed by an elimination count as beaten in battle; the count feeds an achievement and the lifetime records (ADR-490). *Reported.* | `Game/GameChronicle.cs:226-231`, `GameFlowService.cs:308` | Clear the slot's battle on `BattleEnded` |
| B6 | **Three screens show next week's growth without the artifact percent**; `TownOverview` and Monday's hook include it, so two screens disagree with the Legion pieces worn. *Reported.* | `Info/InfoSheets.cs:482`, `Widgets/CreatureCard.cs:131`, `Hud/TownScreen/DwellingsSection.cs:40` | One `TownRules.NextWeekGrowth(state, town, line)` for all |
| B7 | **Object ids are reused in the editor.** `NextObjectId` is the highest id plus one, so removing the newest object frees its id; a condition that named the removed town then points at whatever is placed next, and the validator sees nothing wrong. It also scans every object per placement. *Checked.* | `Game/GameState.cs:480`, `Editing/ObjectEditor.cs:122-150` | A high-water id in the scenario, seeded from the loaded maximum (check the digests) |
| B8 | **Text typed in the editor's Events panel is lost on any edit**: every undo step rebuilds the panel, the node text not yet applied and a new form's fields included. *Reported.* | `Editor/EventsPanel.cs:111-114, 451-466` | Keep typed values across `Refresh`, as `TextsPanel` does |

**Smaller, each reported once:**
- The template editor's crash recovery is lost after a second crash: `AutosaveFolder.BeginSession` marks the session safe before the
  offer is answered (`Shell/TemplateFileService.cs:150`); Escape on the map's restore question discards for good.
- `AsOneStep` records a half-done operation as a named undo step when a middle edit refuses (`Editing/EditorContext.cs:65-87`,
  `MapFix.cs:66-79`).
- Mutations with no event: a captured town's governor cleared, a wrong sphinx answer zeroing movement, a pickup from the next tile
  spending movement, a returning caravan raising a dwelling's stock (`TownVisitService.cs:133`, `ObjectDecisionService.cs:267`,
  `HeroMovementService.cs:201`, `CaravanService.cs:149`).
- Event order against [event-system.md](../technical/event-system.md): payment before `DecisionResolved` (three decisions in
  `ObjectDecisionService.cs`), `ArtifactGained` before `MapObjectRemoved` (`MapObjectRewardVisits.cs:51`), `BattleBlindingHit` before the
  blind takes hold (`BattleSpellResolver.cs:82`).
- `LevelUpDecision` has no `ToString`, so the digest does not tell two level-ups with different offers apart
  (`Decisions/PendingDecision.cs:185`). Fixing it changes digests: a digest version.
- `TavernRules.Prospect` copies a hero field by field and never joins it to the game, so a map's own artifacts count for nothing on the
  tavern's card and new `Hero` fields will be missed (`Towns/TavernRules.cs:140-166`).
- The AI ranks half-growth dwellings by this week's 2 or 3 instead of the average (`AI/TownManager.cs:168`).
- The Fort window says "10 + 2 per building" where the core doubles the keep's shot, and the tavern's tooltip shows the raw town id
  (`TownScreenPanel.Defences.cs:91`, `TavernCard.cs:91`); the `BlindOnHit` sheet says "each of its attacks", the engine blinds on melee
  blows only (`Info/InfoSheets.cs:128`).
- Gold interest multiplies in `int` and wraps above about 214 million gold (`Economy/IncomeSources.cs:30`).
- `DemoScenario` draws from `System.Random` (`Scenarios/DemoScenario.cs:27`, *checked*): the rule in `CLAUDE.md`, broken.

**For the owner to decide** (an open question each, not a fix):
- Computer Druids almost never cast Regrowth, their only spell since ADR-517: a buff is cast only when the caster cannot strike, and a
  shooter with shots always can (`BattleAi.cs:853`). Count the casts in `sim battle` before deciding.
- A map event's Build ignores the seven-of-nine dwellings rule and the one-Capitol rule (`MapEvents/Actions/BuildHandler.cs:30-63`,
  *suspected*). Either events may break them (say so in an ADR) or they skip closed lines.

## Security

Threat model: a LAN peer may send anything; maps, templates, campaigns and saves are shared between players; settings and records
files may be corrupt. Rated for a hobby LAN game: none of these runs code, the worst leak a Windows credential hash or spoil a game.

| # | Problem | Where | Fix |
|---|---|---|---|
| S1 | **A LAN client can end the simultaneous days for everyone.** The host refuses a client's `HandTo…` commands but not `PlayTurnByTurnCommand`, which the session allows at any time. Of two open battles against one foe the later is dropped unfought; it works in a tournament too. *Checked.* | `Network/GameHost.cs:482`, `Game/GameSession.cs:427` | Refuse it from a client beside `HandTo…`. A test sends every "any time" command from a client and expects a refusal unless it is on a host-only list |
| S2 | **Paths read from a file are opened unchecked.** A save's campaign `source` and a campaign's map name go to `File` calls as they are. A UNC path makes Windows send the user's NTLMv2 hash to the named server; `..` reads outside the folder. A LAN host can plant one in the record a client saves. *Checked.* | `Apps/EternalWars.Game/CampaignComposer.cs:93, 182` | A campaign map is a bare file name; a source must resolve inside the campaigns or maps folder. One `SafeChild(folder, name)` helper |
| S3 | **A hostile file breaks a whole screen.** An old-format map with a width of 999, a template with `"zones": null` or a save with a width of 0 throws exceptions the folder scans do not catch, so the new-game screen does not open and Continue stops at the first bad save. *Reported.* | `MapMigrations.cs:179`, `MapConverter.cs:124`, `TemplateValidator.cs:45`; catch lists in `NewGameChoices.cs:105`, `TemplateFolder.cs:34`, `GameSaves.cs:175` | Check sizes first and throw `FormatException`; read files with nullable annotations respected, as the network does; one catch per file at each folder scan |
| S4 | **A template can hang or exhaust the generator.** The mine loop runs the template's count and goes on after a failure, each turn two zone scans; the validator only refuses negative counts. Treasure counts are made into a list before placing. *Checked (mines).* | `Generation/SettlementPlacer.cs:149-158`, `TemplateValidator.cs:192`, `TreasurePlacer.cs:191` | Stop at the first mine without room; cap every count in the validator |
| S5 | **A peer's bytes reach everyone's chat as the game's own line.** An unknown message `type` (up to 64 KiB, newlines included) goes into the exception text, the close reason and the announcement. *Reported.* | `Network/NetMessages.cs:202`, `Connections.cs:254`, `SeatManager.cs:113` | No peer bytes in exception text; close reasons through `ChatText.Clean` |
| S6 | **A client can grow the host's command log without limit**: `autoCombat` with the mode it already has is accepted and logged, 16 a frame. *Reported.* | `Battles/BattleCommandHandler.cs:273` | Refuse an unchanged setting; a per-peer budget of accepted commands |
| S7 | **The release script trusts its downloads**: export templates fetched with no checksum (the release exe comes from them), NuGet audit switched off. *Reported.* | `tools/build-release.ps1:41, 63-74` | Check the published SHA-512; keep the audit on |

**Low:** `ranking.json` can name any file for deletion when its row drops off the table (`Records/Ranking.cs:225`); a client's link to a
hostile host has no limits (`Connections.cs:130`); eight idle links block joining (`NetLimits.cs:23`); the listener accepts on every
interface while discovery is private-only (`Connections.cs:281`); CI actions pinned by tag with no `permissions` block.

**A failing view leaves a command applied but not logged** (*checked*, by design since ADR-446): `Execute` catches only a refusal, so an
exception from a view's handler leaves the state changed, the command out of the log and the game unsettled; a save then replays to
another game. A `CommandRefusedException` thrown inside a handler (an id that has just gone) is taken for a refusal although the state
changed. Fix: collect the outside bus's failures and rethrow after the log and the settle (`Game/GameSession.cs:134-140, 358-377`).

## Performance

### Rendering and draw calls
Nothing below is profiled beyond the table above; each cost is reasoned from the code and the suspects are in the order the rendering
reviewer rated them. Phase 0 adds the counters that will tell.

| # | Where | Problem | Fix |
|---|---|---|---|
| R1 | `Shared/Map/MapObjectsView.cs:450-475, 590`; `PlaceholderLooks.cs` (*checked: the key*) | **A batch per distinct piece size.** Batches are keyed by the mesh's size, and the stand-in looks (ADR-492) size trees, peaks, rocks and bushes by noise. Every distinct size in every 32² region is its own `MultiMesh` with its own mesh and a handful of instances, drawn again in the depth prepass and each shadow cascade. The first suspect for the 8 ms | One unit mesh per shape, the size in the instance's transform (as `SelectionView` does); no shadows on small pieces |
| R2 | `Shared/Map/AtmosphereView.cs:177-222, 326` | **Mist and SSAO: about 7 ms a frame** (measured). A map-sized `FogVolume` in volumetric fog, full SSAO, both behind one setting, on by default | The mist as the environment's height fog; separate settings; off by default on weak GPUs, or a quality level |
| R3 | `MapObjectsView.cs:288-344` | A `GpuParticles3D` per pickup and two per town, each preprocessing 1.6–3.2 s of simulation, freed and remade on every redraw (a hot-seat switch on day 1 remakes hundreds) | Sparkle in the halo batch's shader; keep nodes of unchanged objects; no preprocess |
| R4 | `Shared/Effects/Vfx.cs:30-106`, `ShaderWarmup.cs:127` | Every effect call makes new particle materials and textures though the doc says they are shared; the warm-up, keyed by material, then copies every pickup's and chimney's system at start | Static materials per effect; dust per ground colour |
| R5 | `AtmosphereView.cs:309-323` | Bloom is always on, on the map and in battle, with no setting | Under the quality setting |
| R6 | `shaders/fog_of_war.gdshader:195-221` | Every pixel pays a 25-tap blur and a 12-octave sky, on clear ground too (not new, but the costliest pass) | Read the mask first and return when nothing hides the pixel |
| R7 | `Shared/Map/TerrainSplat.cs:102-284` | About 50 terrain layers at 1024² uncompressed: roughly 270 MB of video memory, decoded and resized on the CPU at the first map | Compressed texture arrays |
| R8 | `Shared/Map/WaterView.cs:69-155` | The whole level's water (a million samples, a 4 MB texture) is rebuilt on every editor stroke; the editor's budget was last measured before ADR-478 | Update the stroke's reach; chunk the water |
| R9 | `PlaceholderFigure.cs:221`, `BattleUnitView.cs:66-115` | About 28 mesh nodes a figure with their own meshes and materials: about 600 meshes and 240 materials in a battle | Cache meshes by shape and size, materials by paint |
| R10 | `Apps/EternalWars.Game/WorldComposer.cs:46`, `GameScreens.cs:136` | The atmosphere is a sibling of the world and stays live behind the town and battle scenes | Under the world node |

Start-up (10.8 s against 5.4): the terrain arrays (R7), the looks built per object instead of per definition
(`MapObjectsView.cs:316`), thousands of meshes and batches (R1), the warm-up's copies (R4).

### The HUD and the turn switch

| # | Where | Problem | Fix |
|---|---|---|---|
| U1 | `UI/Widgets/BevelFrame.cs:56` (*checked*) | **A shader material per bevelled control.** Every button, panel, list and text field gets its own `ShaderMaterial`, which ends canvas batching at each of them and allocates one per rebuilt control | One shared material; the seed per instance |
| U2 | `UI/Hud/TownListPanel.cs:46-63` (*checked*) | Both town lists (the HUD's and the hidden town screen's) rebuild whole and at once on every turn start and every build of any player, with no scheduler | `RefreshScheduler` with `OnlyWhileShown`; update in place |
| U3 | `UI/Widgets/ArtifactTile.cs:344-357` | Twelve style boxes and six theme changes a tile on every `Show`: 69 tiles on the hero screen, 140 on the exchange; every tooltip built eagerly | Styles built once; tooltips on demand |
| U4 | `UI/Hud/TownScreen/TownScreenPanel.cs:245-272, 901-925` | A build rebuilds the open window twice in a frame; any gold change rebuilds the Hall's 35 tiles | The screen refreshes only its own parts; affordability in place |
| U5 | `StatusBar`, `ThemedBevels`, `AudioDirector` | Four tree-wide `NodeAdded` handlers run for every node any rebuild makes | One dispatcher |
| U6 | `UI/Hud/MinimapWidget.cs:391`, `HeroScreenPanel`, `TownArrival` | Per switch: a whole minimap layer, a hidden hero list refreshing, the next faction's town layout loaded again | `OnlyWhileShown`; a layout kept per faction |
| U7 | `UI/Battle/BattleTimeline.cs:79`, `Books/SpellBookParts.cs:118` | The battle timeline rebuilt after every action; two style boxes allocated per spell cell draw | Reuse |

### The core

| # | Where | Problem | Fix |
|---|---|---|---|
| C1 | `Generation/RoadPlacer.cs:138-188` | Each of 100–150 roads is a whole-level Dijkstra on hash tables, five lookups a neighbour. The best candidate for the generator's missing seconds | Flat arrays with a generation stamp (maps stay byte-identical) |
| C2 | `SettlementPlacer.cs:213-279`, `ObstacleFiller.cs:129`, `MapFairness.cs:256` | The expensive fit test before the cheap radius test; a whole-level flood per zone; hash-set masks in inner loops | Cheap tests first; `bool[]` masks |
| C3 | `MapGenerator.cs:128` | Any problem, cosmetic or not, retries the whole map (seed 1 pays 14 s for it) | A severity; retry on blocking ones only |
| C4 | `AI/TargetValuer.cs:640-703` | `Explore` floods all explored ground on every move when fewer than eight frontier tiles are safe; not counted by the profile, and fits the 200–400 ms turns | Skip it when its best score cannot win; one `Passable` a tile; a stamped visited array |
| C5 | `Common/Direction.cs:35`, `Pathfinding/PathFinder.Costs.cs:493`, `RouteRules.cs:152` (*checked*) | `FromOffset` is a LINQ search with boxing, called for all eight neighbours of every node of a reverse cost map; the guard list is sorted again per guard | A switch; the opposite direction; a guard overload |
| C6 | `Battles/BattleGrid.cs:181-212, 845-873` (*checked*) | Building a reach key allocates on every query, hits included: `AddRange([...])` binds to the `IEnumerable` overload | `Add` one by one |
| C7 | `Battles/BattleMagic.cs:113-123, 471-566` | `CreatureSpells` builds a sorted list per check, inside the AI's threat score; `PlacementNear` sorts the whole field to find one cell | A no-allocation check; one scan for the minimum |
| C8 | `BattleAi.TryWarcry`, `BattleFlow.PlayComputer:106`, `BattleState.cs:176` | Fixed costs every AI unit turn (refusal strings thrown away, a new engine); three or four dictionaries per unit copy | Early outs; one engine a loop; a private copy constructor |
| C9 | `UI/Editor/EventsPanel.cs:98`, `Shell/FileService.cs:323` | The full validator on the main thread at every refresh of the Events tab, and after every save | Read the Problems panel's last result |
| C10 | `Setup/NewGameScreen.cs:367`, `Editor/GeneratePanel.cs:210` | Random maps generated on the main thread: seconds frozen, a LAN host not polling meanwhile; the editor generates before asking about unsaved work | A task with a result inbox |
| C11 | `Editing/HeightEditor.cs:126`, `ObjectEditor.cs:355`, `TemplateSeedsTab.cs:36` | Levelling one object builds a set of every levelled object's corners; erasing k objects scans n each; Generate many keeps 200 whole maps alive | The overlapping ones only; `FindObject`; keep the seed and summary |

**Low:** `ArmyPower` and the turn's constants recomputed per candidate; `Valued()` rebuilt over every object after each pickup; `Sortie`
computed twice a move; five staleness keys across the AI's caches (the object count misses a remove-and-place); `EventBus` drops every
cached handler array on any subscribe; five more linear hero lookups (`GameSession.cs:440`); the object browser rebuilt per keystroke;
the template graph publishing `TemplateChanged` per mouse move.

## Structure

- **Classes regrown.** `TownScreenPanel` 3,061 lines over five files; `PlaceholderLooks.cs` 1,602; `BattleGrid` 1,070 (reach and its
  cache, cover and line of fire, approach, clearance); `BattleAi` 969, which the spell handlers call back into (`Worth`, `StackValue`,
  the percent constants), a cycle. Split: the town screen's windows as sections of their own (ADR-223's shape), the looks one file per
  kind family, `BattleValuation` and `BattleAiCasting` out of `BattleAi`, `BattleGrid` in three.
- **Parallel implementations.** `FileService` and `TemplateFileService` share about 70 % and have drifted (their autosaves catch
  different exceptions); two marketplaces (`TownScreenPanel.Shops`, `MarketplacePanel`); the hero header three times
  (`HeroScreenPanel`, `ExchangeHeroPanel`, `TavernCard`); the seeded shuffle three times; the war machine wish list still twice;
  the AI's lasting-spell percent twice.
- **Rules in the UI.** The Fort window computes shot damage and garrison strength, the marketplace the trade limit. They belong in core
  read models (`FortOverview`, `MarketplaceRules`), as `TownOverview` and `TownPlans` already are.
- **Kind knowledge still spreads.** `ArchitectureTests.KindArm` catches `case` arms only; about 80 `is` / `==` comparisons with
  `MapObjectKind.X` sit in 38 files.
- **New text is hard-coded English.** In the HUD about 140 literal assignments and 180 interpolated sentences since ADR-496; only three
  panels use `Texts`.
- **Smaller.** A new command field is a raw string where `SpellId` exists (`GameCommands.cs:357`); `HeroRecruitment.Join` takes two bool
  flags and a comment already contradicts one (`ObjectShopService.cs:95-105`); AI numbers outside `AiWeights` (five places);
  `GameFlowService.Defeat` lists five flaggable kinds by hand though `state.Flaggables` exists; boolean constructor flags on
  `HeroPortraitCard` and `CreatureCard`.

## Guardrails

Most of this code is written by an agent following `CLAUDE.md`. What a build or a test fails on is followed every time; what only the
prose says drifts within days. The table is the guardrail reviewer's; the gaps decide the list after it.

| Rule | Enforced by | Gap |
|---|---|---|
| Core never uses Godot; the dependency table | build + test | none that matters |
| Complexity of a method ≤ 30 | build (CA1502) | suppressions can be added freely; nothing limits a class or a file |
| Kind switches only in the registered tables | test (text scan) | `is` and `==` pass; `PlaceholderLooks` is on the list |
| `*Rules` are pure | test (reflection) | a method that returns something and mutates passes |
| Views subscribe while in the tree and never poll | test, for `HeroMoved` only | any other event, a direct subscribe, polling in `_Process` |
| Files written atomically | test (text scan), core only | the Godot side (`EditorSettingsFile` writes in place) |
| Theme tokens | test (text scan) | colours, sizes held in a constant, constant overrides |
| Format version, sample, migration | tests (pins) | `EW_UPDATE_PINNED=1` passes everything silently |
| Only `Execute` changes a game; refusals change nothing | `internal` + `CheckRefusals` | compares the digest only (not fog, memory, chronicle) |
| Randomness only from `GameState.Random` | **nothing** | already broken once |
| Events are sealed, past-tense records, published after the change | **nothing** | three orders broken above |
| Apps hold composition and input only; nodes built in code; choices through `PendingDecision` | review | — |
| Performance budgets (frame, start, switch, generation, AI turn) | **nothing automatic** | the regression above |
| Warnings fail the build | core and the sim only | 68,000 lines of Godot code and the tests |

**The set to add, in order of what it buys:**

| # | Guardrail | Stops | Cost |
|---|---|---|---|
| G1 | **Rendering numbers in the probes' report with budgets**: draw calls, primitives, video memory, node and orphan counts (`RenderingServer.GetRenderingInfo`, `Performance.GetMonitor`), the map view's batch count. `BudgetOverlay` over budget pushes an error under `--budget`, so the smoke run fails | Draw-call and frame regressions like this week's | 1 day |
| G2 | **The simulator's counts pinned per seed** (`WorkCounters`, path and estimate counters are deterministic), plus `--max-ms-per-turn` and `--max-seconds` on `sim game` and `sim generate` in CI with a wide margin, and a stage-by-stage `generate --profile` | Algorithmic regressions in the core, exactly and without a GPU | hours |
| G3 | **A size ratchet test**: a file over 800 lines or a partial-class family over 1,500 fails, with an allow-list that may only shrink; the count of complexity suppressions pinned; CA1506 (class coupling) on | God classes growing back | hours |
| G4 | **Banned APIs in core** (`Microsoft.CodeAnalysis.BannedApiAnalyzers`, RS0030 as an error): `System.Random`, `DateTime.Now`, `Guid.NewGuid`, `Console`, `File.WriteAll*`, culture-sensitive parsing; `Math.Pow` and its kin in Core.Generation. Replaces two text scans | Nondeterminism, in-place writes | an hour |
| G5 | **Warnings as errors everywhere and a root `.editorconfig`** with the performance rules on (CA1826, CA1827, CA1829, CA1851, CA1860, CA1861, CA1868), CA1305 and CA2000 | Warning rot, the LINQ and allocation smells of C5–C7 | hours, then cleanup |
| G6 | **Allocation tests on the hot paths**: after warm-up a reach query that hits, a cost map, a target score and an event publish allocate nothing (`GC.GetAllocatedBytesForCurrentThread`) | C5, C6, C7 coming back | hours |
| G7 | **Event tests**: every event a sealed record with no domain object or list of them; the orders of event-system.md's table as tests; a fog-invariance test for cursors, info and descriptions | B3 and the event-order items | hours |
| G8 | **Source scans widened**: no `.Subscribe<` outside `SubscribeWhileInTree` / `RefreshScheduler` in the Godot tiers; a handler of `UndoHistoryChanged`, `TemplateChanged`, `TurnStarted` or `ResourcesChanged` may not call `Refresh` / `Rebuild` directly; no `new ShaderMaterial` or `new StyleBox*` in a widget's constructor or `_Draw`; no `MapValidator.Validate(` in Godot.UI outside the Problems panel; an allow-list of UI files that may hold literal English, which may only shrink | U1–U4, C9, new hard-coded text | hours |
| G9 | **Hostile-input tests**: every format sample mutated (size 0, size 9999, three levels, null lists, wrong kinds, `int.MaxValue` in every number) through every public `Load` and the template validator, expecting only the format's own exceptions; every "any time" command sent from a LAN client | S1, S3, S4 | 1 day |
| G10 | **A project `.claude/settings.json` hook** that builds and runs the architecture, size and scan tests after edits to `.cs` files, so the agent meets the rules while it works; `EW_UPDATE_PINNED` refused when `CI` is set | Rules read but not followed | an hour |
| G11 | **A scheduled run of `smoke-godot.ps1`, `perf-game.ps1` and `perf-editor.ps1`** on a Windows machine with a GPU (a self-hosted runner, or this laptop on a timer), the reports kept. Without it G1 is still run by hand | The probe not being run | 1 day |
| G12 | **Supply chain**: lock files with locked restore in CI, Dependabot for NuGet and the actions, a `permissions` block, actions pinned by SHA, the audit as an error in CI | Vulnerable or drifting dependencies | hours |

Also worth an hour each: the timing-dependent network tests on the injected clock they already have elsewhere
(`NetLimitsTests.cs:184, 207, 661`); a `Slow` trait for a quick test loop; coverage reported in CI with no gate.

## Plan

Order: put the instruments back, fix what is wrong, win back the frame, then the algorithms, then the structure. Each step ships alone
behind the tests. Effort is for one person.

### Phase 0: instruments and a green baseline (2–3 days)
- [ ] The exit leaks found and fixed, so the smoke suite is green again; run all of it and record what else fails.
- [ ] G1: draw calls, primitives, memory, nodes and batch count in the game's and the editor's probe reports; today's numbers recorded
      here as the baseline, per scene (map, battle, town).
- [ ] G2: the counters pinned; `generate --profile` by stage; counters and timers for `Explore`, the threat map and the town manager.
- [ ] G3, G4, G10: the size ratchet (today's offenders listed), banned APIs (`DemoScenario` fixed), the agent's hook.
- [ ] The hot-seat switch profiled with the atmosphere on and off (`--pipelines`, a .NET trace), so Phase 2 fixes the cause and not a
      suspect.

### Phase 1: bugs and security (3–4 days; a failing test first for each)
- [ ] B1 transformer, B2 garrison conditions, B3 cursor under fog, B4 unseen gatekeeper.
- [ ] S1 turn-by-turn from a client, S2 file paths, S4 template counts, S5 peer text, S6 no-op commands.
- [ ] S3 hostile files with G9's test set; the *reported* bugs (B5, B6, B8 and the smaller list) confirmed by a test each, then fixed.
- [ ] B7 object ids and the `LevelUpDecision` digest: both change digests or ids, so an ADR and the golden set.
- [ ] The failing-view path of `Execute` (rethrow after the log and the settle): an ADR, since it amends ADR-446.
- [ ] The two owner questions into [open-questions.md](../../memory-bank/open-questions.md).

### Phase 2: the frame (about 1 week; `perf-game.ps1` after each item)
- [ ] R1 one mesh per shape; R3 and R4 particles; the looks cached per definition. Target: the atmosphere-off numbers back at
      3 December's (about 120 fps, start under 7 s).
- [ ] R2 the mist without volumetric fog, SSAO and bloom (R5) under a quality setting; R6 the fog shader's early out. Target: 60 fps on
      the benchmark map with the default settings on this laptop.
- [ ] The switch: whatever Phase 0's profile names, then U2 town lists, U6. Target: under 500 ms at worst.
- [ ] R7 compressed terrain arrays; R10 the atmosphere under the world; R8 the water by reach, with `perf-editor.ps1`.
- [ ] G11: the scheduled run, so the next week's work is measured without anyone remembering to.

### Phase 3: the core's hot paths (about 1 week; digests and generated-map hashes must stay)
- [ ] The generator to its 5 s target: C1, C2, C3, the stage timings telling the order.
- [ ] The AI: C4, C5 and the low items; the battle: C6, C7, C8. G6's allocation tests written first and failing.
- [ ] The editor and setup: C9, C10, C11.

### Phase 4: the UI's allocations (about 1 week; smoke scenarios after each)
- [ ] U1 one bevel material; U3 artifact tiles; U4 the town screen's double rebuilds; U5 one `NodeAdded` dispatcher; U7.
- [ ] G8's scans, each added with the offenders it finds fixed or listed.

### Phase 5: structure (ongoing, one per change)
- [ ] `TownScreenPanel`'s windows as sections; `PlaceholderLooks` by kind family; `BattleValuation` and `BattleAiCasting`;
      `BattleGrid` in three. Each takes its entry off G3's allow-list.
- [ ] One `DocumentFileService<T>`; one marketplace; one hero header; `FortOverview` and the trade limit in core.
- [ ] The kind scan widened to `is` and `==`; new UI text through `Texts` (G8's allow-list shrinking).
- [ ] G5 warnings as errors and the analyzers, G7 the event tests, G12 the supply chain.

## What to watch
- **Digests and hashes.** Phases 2–4 must change no digest and no generated map. B7, the level-up's `ToString` and any A* in the road
  placer do: a version bump each, never a re-pin alone.
- **AI behaviour.** B4, C4 and anything in the battle AI need the sim A/B of the earlier plans and `sim battle` win rates.
- **Rendering changes need eyes.** R1, R2 and R3 change how the map looks. Compare smoke frames with the commit before, and look at the
  mist and the sparkles in the running game.
- **The probe's numbers are this laptop's.** Budgets in G1 and G11 are set from a recorded baseline with a margin, per machine.
- **Run Godot silent.** The scripts pass `--audio-driver Dummy` unless `-Sound` is given.

## Not covered
Each reviewer stopped at a budget. Not read: `Analysis/`, the minimap's and the refog's per-step cost, the arena parts of the AI;
`BattleOutcome`, `BattleAftermath`, necromancy and the heal, dispel, zone, raise, sacrifice and revive handlers; `Grail`, creature
banks, training sites, the thieves' guild, most map event action handlers; the tournament, the deciding battle and the scenario
builders other than the demo; `ZonePicture`, `MapDensity`, the hero, town and map event editors; the replay controller, the autosave
folders, `ViewMirror` for what a client's view may leak; the battle view's tweens, the town dressing, the 2D harness, the UI shaders;
the town screen's army, caravan and dwelling sections, the adventure HUD and the decision builders; the new-map wizard, the shortcut
editor and most inspector sections. A next review should start there.
