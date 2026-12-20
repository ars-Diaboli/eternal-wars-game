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
should be confirmed with a failing test before it is fixed. Each reviewer lists what it did not read at the end of this paper. The
review changed no game code; the smoke and perf scripts now run silent by default (`-Sound` turns sound on). Phase 0 of the plan is
done (ADR-521): its results are under [the plan](#phase-0-instruments-and-a-green-baseline-done-2026-12-11-adr-521).

## Review status (2026-12-20)

All six implementation phases have landed. The original measurements, hypotheses and “open after” notes below
are dated evidence. Use this register for current status. The review remains open for the rendering decision below.
A proposal in the original findings table alone does not establish a defect.

| Phase | Current disposition |
|---|---|
| 0 | G1–G4 and G10 are in place. ADR-567 added coupling checks. ADR-568 bans common culture-dependent numeric string overloads in core and powers in generation. The demo remains a compatibility exception. |
| 1 | B1–B8 and S1–S6 were addressed or tested in ADR-522–528. ADR-547–549 resolved the owner questions and the AI fog follow-up. ADR-568 covers S7 downloads, reserved save names, initial garrison tracking, dig movement and hero ids across undo and save/load. |
| 2 | R1–R6 and R10 have measured interventions. R7 remains a proposal. R8 updates the bed locally. R9 has no separate measured acceptance result. G11 scripts exist, installation is optional. CONT-8 led to ADR-552 and later asset work. |
| 3 | C1–C10 have implementation or measurement notes below. C3 follows MAP-39 (ADR-550/551). C11 now retains reports and textures in the gallery, regenerating the selected seed on demand. AI waiting lines use ordinal id order. |
| 4 | U1–U7 have targeted improvements. Switching viewers reuses minimap storage and recomputes knowledge. Hidden equipment screens skip drag restyling. Whole-section rebuilds remain measurable candidates. |
| 5 | ADR-567 covers the splits, common UI, read models, G5, G7, G8 and G12. Disposal checks remain advisory for Godot and fixtures. Event payload checks inspect direct properties and collection elements, not the contents of every nested record. |

### Phase 1 verification

- A player joining after refog lost the route through a remembered gate. The client now rebuilds the last seen
  link. The LAN regression covers both a known exit and a never-explored exit, which remains hidden.
- Resource addition wrapped at the signed 32-bit limit. Each component now saturates. Purchases, sales, exchanges
  and gifts that exceed the receiving balance are refused before spending. The trade slider uses the same limit.
- The Legion regression produced 18 Footmen instead of 19. Construction and AI estimates now use `TownRules.FirstStock`.
- A failing host view allowed 101 commands in a window of 100. The host now charges logged commands even when a
  subscriber throws. The exception still reaches the host. Normal view delivery resumes on the next poll.
- `Giving_ToWear_NeedsBackpackRoomOnlyForTheSwappedOne` verifies that the full receiver keeps the original
  weapon and pack and the giver retains the offered weapon. `Fit` checks slot capacity before `PutOn`.
- No surviving battle loser was found. `BattleAftermath` removes the losing hero, including a garrison hero,
  and publishes `HeroDefeated` even for retreat and surrender. The chronicle consumes its mark there.

### Quest routes under fog

The [LAN regressions](../../tests/EternalWars.Core.Tests/Network/LanGameTests.Quests.cs) cover the following results (ADR-686).

- Only huts and guards advance. The validator requires a single stage without actions at a Quest Gate,
  and passing it updates the visitor's log without advancing the stage. A guard still barred both routes
  after an unseen completion, but a joining client reset its stage to zero. A connected client also heard
  an unseen removal and missed stage updates from a one-time reveal. The tests compare the remembered stage,
  routes and rediscovery, including the computer player's choice of target.
- The client lacked the quest definition even in sight. The host consulted live enablement and could reveal
  a hidden variable through the route. Tests compare complete paths on join, after a day change, after an
  unseen disable and on return. Opposite hidden values give the same preview and different results on entry.
- `AdventureAiEventTests` reproduces a hidden reward change that raised a remembered hut's value from 0 to 1,500.
  The prospective valuation now stays at zero. LAN join also handles unknown numeric resource ids and creature
  counts spread across stacks whose total exceeds the signed integer limit.
- The [planning rules](../design/adventure-map.md#pathfinding) identify which conditions use only the player's
  information. The client needs no script to plan. It receives the result for each eligible hero and known gate.

## Remaining work

- **Rendering decision.** Profile the same scene on the upgraded engine. For R7 compare imported arrays against current
  video memory, cold startup, export support and visual parity. For R8 and R9 measure large water edits and battle figures
  before adding chunks or caches. Keep or reject each proposal based on those results. Repeat editor painting against 60 fps,
  watch slow runs and record startup, switch, check, road and undo spikes separately. The older laptop figures are not a new baseline.
- **Separate work.** The detailed historical lists preserve the remaining profiling leads, including fog reach, terrain invalidation,
  prefetch, generator progress and cancellation, editor save latency, battle estimates, Hall affordability and duplicate refreshes.
  Continue shrinking literal text and guard exceptions. Older file samples, clock-controlled network tests, coverage and a quick
  test category are useful follow-ups. Track them independently of correctness. The areas under [Not covered](#not-covered)
  are candidates for the next review.
- **Owner choices.** Keep ADR-308's layout policy, existing balance weights, LAN interface policy and idle-link limits pending
  a decision. No recurring GPU job has been installed by this review. A scheduled run needs a chosen machine and time.

Verification before the engine change covered 4,965 passing tests including legacy format samples and unchanged game pins,
plus eight focused scenarios across all three apps on 4.7.2. The checksum was compared with the official manifest.
The export itself and a peak-memory comparison at 200 seeds were not run.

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
  the map-sized `FogVolume` in volumetric fog plus full SSAO. The switch has no handler of the atmosphere's in it: the whole main thread
  runs slower in the slow runs, and the switch's own work is named handler by handler under
  [Phase 0](#phase-0-the-switch-by-handler).
- **Another 8 ms a frame and 5 s of start-up arrived with the atmosphere off.** Suspects are under [Rendering](#rendering-and-draw-calls).
- **The slowest AI turns (200–400 ms) do 4–5 path searches and 0–3 battles**; the profile now shows their time in battle estimates
  (160–269 ms of 243–326).
- **`game-town-open` failed in the smoke script**, as did all four probe runs, on Godot's exit report (1 material, 1 shader, 11–14
  textures, 11 shaped texts and 4 fonts leaked). It was two controls made and never added to the tree, not the static caches; fixed in
  [Phase 0](#phase-0-the-smoke-suite).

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
- [CMB-14](../../memory-bank/open-questions.md#cmb-14): computer Druids almost never cast Regrowth, their only spell since ADR-517: a buff is cast only when the caster cannot strike, and a
  shooter with shots always can (`BattleAi.cs:853`). Count the casts in `sim battle` before deciding.
- [EVT-7](../../memory-bank/open-questions.md#evt-7): a map event's Build ignores the seven-of-nine dwellings rule and the one-Capitol rule (`MapEvents/Actions/BuildHandler.cs:30-63`,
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

### Phase 0: instruments and a green baseline (done 2026-12-11, ADR-521)
- [x] The exit leaks found and fixed; all of the smoke suite run and what else fails recorded ([below](#phase-0-the-smoke-suite)).
- [x] G1: draw calls, primitives, memory, nodes and batch count in the game's and the editor's probe reports, with budgets; today's
      numbers per scene [below](#phase-0-baselines).
- [x] G2: the counters pinned; `generate --profile` by stage; counters and timers for `Explore`, the threat map and the town manager.
- [x] G3, G4, G10: the size ratchet (today's offenders [below](#phase-0-the-size-ratchets-list)), banned APIs, the agent's hook. Not
      done: CA1506, and the bans on culture-sensitive parsing and `Math.Pow` in the generator (their offenders first, Phase 4).
      `DemoScenario` keeps `new Random(seed)` behind a pragma: saves and replays rebuild its map from the seed, so another generator
      would change the map under them.
- [x] The hot-seat switch profiled with the atmosphere on and off, by handler ([below](#phase-0-the-switch-by-handler)).

#### Phase 0: the smoke suite
Two leaks, both a control made in a constructor and never added to the tree (so never freed, with its textures, fonts and shaped
texts): the town screen's tavern book (`TownScreenPanel`, now made when first opened) and the frame, bars and level-up row of a hero card
shown as a prospect (`HeroPortraitCard`, now hidden children). The first full run after the first fix: 236 scenarios, 213 passed. The 23
others, by cause:

| Cause | Scenarios | Done |
|---|---|---|
| The second leak | `game-hero-screen`, `game-hire-hero`, `game-tavern-book`, `game-town-camera`, `game-town-scene`, `game-town-windows`, `game-info-screens` | fixed |
| Textures added since the last import (the Shaman's icon, spell icons) | `game-town-budget`, `game-town-layouts`, `editor-minimap`, `editor-grail-and-town`, `editor-guild-spell`, `editor-inspector-objects` | `--import` run for both apps; a clone needs it after pulling art |
| The script read a warning's backtrace frame (`godot_variant_call_error`) as an error | `game-unique-buildings` | the match is by case |
| The battle's spell book is paged and names a spell with its mana (ADR-493) | `game-battle-zone`, `game-battle-control`, `game-ai-spells`, `game-meteor-rubble` | scripts updated |
| The tavern is a window (ADR-508): the old click fell outside it | `game-info-screens` | script updated |
| The editor's search field moved down | `editor-context-menus` | script updated |
| An information window timed "held" by the wall clock: a slow recorded frame turned a click into a hold and closed it | `game-info-windows`, `game-hero-screen` (only with other scenarios running beside them) | `InfoWindow` counts frame time |
| Godot crashed at exit (`csharp_lang->script_bindings.is_empty()`), passing when run again | `battle-hud-1280x720-100-bottom`, `battle-hud-2560x1440-200-bottom` | Phase 1: .NET's finalizers run before the quit goes on (`EngineExit`) |
| **The editor's object browser is three rows high** at 1600 × 900 with the Terrain tool on: its 21 terrain buttons fill the panel, so a newcomer never sees Towns | `editor-first-use` | Phase 1: the terrains are colour swatches |

The last full run, on the final state: 236 scenarios, 230 passed; the three information-window scenarios among the six that failed
pass since the fix (run again beside 24 others, eight at a time), which leaves `editor-first-use` and two `battle-hud-…` exit
crashes (other sizes than the first run's two; the log names a static `StyleBoxEmpty` and a `ButtonGroup` still referenced from C#). Every run still ends with Godot's warning of four leaked objects (an `AudioStreamWAV` and its playback, twice): the Dummy audio
driver's, a warning the script does not count.

#### Phase 0: baselines
The benchmark map (`ffa-8` at 256 × 256, two levels, seed 1, generator 26: 16,252 objects, 11,548 of them scenery), at 1600 × 900, the
default settings. The draw calls, primitives, nodes and batches are the same on every run, the video memory within a few per cent;
the times are this laptop's.

| Scene | Draw calls | Primitives | Video memory | Nodes | Batches | Budget now |
|---|---|---|---|---|---|---|
| Game, idle frame | 1,151 | 3,951,905 | 650 MB | 8,245 (615 outside the tree) | 147 | 1,270 / 4.83 M / 715 MB |
| Game, dearest frame of the pan | 1,151 | 4,387,840 | 650 MB | 8,245 | 147 | the same |
| Game, after eight switches | 1,330 | 3,434,175 | 691–707 MB | 9,604 (1,359 more) | 1,499 | 1,500 more nodes, no more outside the tree; the frame itself not held yet |
| Editor, idle frame | 3,899 | 4,184,575 | 857 MB | 29,952 (none outside) | 16,725 | 4,310 / 4.625 M / 945 MB |
| Editor, after the stroke | 3,917 | 4,202,452 | 856 MB | 29,966 | 16,727 | the same |

The smoke suite's budget scenarios at 2560 × 1440 (`--budget`; the town scene budget is 1.5 M triangles, 2,000 draw calls, 1 GB), which
now fail when a scene passes one:

| Scene (scenario) | Triangles | Draw calls (shadow passes) | Video memory |
|---|---|---|---|
| The map, Ember March (`game-map-budget`) | 487,000–512,000 | 1,017–1,035 (649–662) | 689 MB |
| A siege battle (`game-battle-budget`) | 55,000–89,000 | 347–526 (155–253) | 605–614 MB |
| The eight greybox towns (`game-town-budget`) | 19,000–34,000 settled; to 659,000 while the map is still drawn | 869–1,453; 1,743 while opening (449–1,211) | 681–883 MB |
| The map behind that scenario's town (`towns`) | 653,000 | **1,877 (1,323)** of 2,000 | 800 MB |

What the baselines add to the review:
- **The editor paints at 1.5–1.6 fps on the benchmark map** (a frame 620–670 ms on average, the worst 4–6 s) and opens it in 9.7–15.7 s;
  ADR-425 measured 72–81 fps and 2.1–2.4 s on the same template and size. `perf-editor.ps1` had not been run since 3 December. The editor draws the map's objects in 16,725
  batches where the game uses 147, and holds 29,952 nodes. This is Phase 2's, before R8.
- **The game's benchmark frame draws 4 M primitives**, against 0.5 M on Ember March: the pieces of scenery, not the terrain (R1).
- **Eight switches leave 1,359 more nodes and ten times the batches** (147 to 1,499): every person's view of the objects is built and
  kept. 615 nodes stay outside the tree throughout (kept by their owners and freed at exit; what they are is not looked at yet).

The simulator (Release, this laptop):

- `sim game --template ffa-8 --size 144 --days 28 --seed 1 --profile`: 224 turns, 43.8 ms a turn (median 23.9). Path searches 799,
  997,000 tiles expanded, 28 % of the time; battle estimates 3,475 asked and 297 played, 44 %; the towns 448 rounds, 9 %; exploring
  799 searches over 201,000 tiles, 3 %; threat lists 806 with 16 enemy reaches, 9 ms. **The slowest turns (243–326 ms) spend
  160–269 ms in battle estimates**: the review's "work the profile does not count" is found, and is C-phase work on the estimator
  rather than on exploring or the towns.
- `sim generate ffa-8 --size 256 --profile`: seed 2 in 5.3 s (one attempt), seed 1 in 9.1 s (three attempts, the second kept). A first
  attempt by stage: settlements 840–870 ms, fairness 720–870, free paths 680–870, treasure 790–800, obstacles 470–590, roads
  450–500, layout 300–320, relief 280–320, connections 180–190, terrain 85–95, the rest under 80 each: no single stage to blame, five
  of about 0.5–0.9 s each.
- Pinned (`WorkCountPinTests`): `duel` at 72 for 28 days (379 commands, 210 path searches, 220,162 tiles expanded, 944 estimates
  asked and 107 played, 7,038 targets, 84,809 explore tiles, 7 enemy reaches) and `ffa-4` at 96 for 14 days (378 commands, 204
  searches, 133,602 tiles, 723 asked and 90 played, 3,777 targets, 33,859 explore tiles), each with its state digest.

#### Phase 0: the size ratchet's list
Files over 800 lines, with the size each may not pass: `PlaceholderLooks.cs` 1,610, `TownScreenPanel.cs` 1,380, `BattleGrid.cs` 1,080,
`TreasurePlacer.cs` 1,050, `StateCodec.cs` 1,010, `BattleAi.cs` 970, `ZoneLayouter.cs` 950, `BattleHud.cs` 850,
`TemplateEditorSession.cs` 850. Partial classes over 1,500 lines across their files: `TownScreenPanel` 3,070. Complexity suppressions: 15.

#### Phase 0: the switch by handler
`GamePerfProbe` times every view's handler over each switch (`HandlerTimes`). Four runs one after another, two with the atmosphere and
two without (`perf-game.ps1 -Settings`), the mean of eight switches:

| Run | Switch | In End turn | The handlers | Idle |
|---|---|---|---|---|
| Atmosphere on, 1 | 2,179 ms | 1,556 ms | 1,847 ms | 50 fps |
| Atmosphere on, 2 | 1,917 ms | 1,471 ms | 1,674 ms | 43 fps |
| Atmosphere off, 1 | 1,590 ms | 1,168 ms | 1,362 ms | 62 fps |
| Atmosphere off, 2 | 362 ms | 262 ms | 306 ms | 62 fps |

(Two earlier runs with the atmosphere on gave 1,096 and 913 ms.) What they say:
- **Nearly all of a switch is the views' handlers** (85–87 % of it in every run), most of them inside the End turn command.
- **The shares are the same in every run**, whatever its speed:

  | Handler | Share of the switch | What it does |
  |---|---|---|
  | `MapObjectsView` on `ViewerChanged` (both levels' views) | 28–31 % | draws every object the next person knows again: "0 kept" in every switch, the level not shown too |
  | `SessionComposer` on `TurnStarted` | 14–16 % | closes the screens, moves the focus, shows the turn (its own part, the viewer's listeners not counted) |
  | `SessionComposer` on `CommandExecuted` | 14–16 % | **the autosave, written inside End turn** on the main thread |
  | `HeroListPanel` on its refresh (twice) | 6–8 % | the hero list rebuilt |
  | `FogView` on `ViewerChanged` (both levels) | 5–6 % | the fog for the next person |
  | `MinimapWidget` on its refresh | 4–6 % | a whole minimap layer (U6) |
  | `AudioComposer` on `LevelChanged` | 4–6 % | once in eight switches, when the next person stands on the other level and the music changes: 120–840 ms in that switch |
  | `TownListPanel`, `TurnBannerPanel` on `TurnStarted` | 1–3 % | U2 |

- **The atmosphere has no handler of its own in a switch.** What changes between a fast and a slow run is the speed of the whole main
  thread, five times over, the autosave's plain C# as much as the views; and one run without the atmosphere was as slow as those with
  it. With the atmosphere the GPU is the limit (43–50 fps idle against 62); on this laptop that seems to slow the processor too (not
  confirmed: it needs a desktop, or a trace). So the atmosphere's cost to a switch goes with its cost to the frame (R2), and the
  switch's own work is the table above.
- **No pipeline is compiled while a switch is drawn** (`--pipelines`: "draw 0" in every frame; 27 mesh and 10 surface pipelines in the
  background over the first three switches).

### Phase 1: bugs and security (done 2026-12-12, ADR-522 … ADR-528)
- [x] B1 transformer, B2 garrison conditions, B3 cursor under fog, B4 unseen gatekeeper.
- [x] S1 turn-by-turn from a client, S2 file paths, S4 template counts, S5 peer text, S6 no-op commands (ADR-525, ADR-526, ADR-527).
- [x] S3 hostile files with G9's test set (`HostileFileTests`, ADR-526); the *reported* bugs (B5, B6, B8 and the smaller list)
      confirmed by a test each, then fixed. Two were not faults ([below](#phase-1-what-the-tests-showed)).
- [x] B7 object ids (ADR-522, map format v49) and the `LevelUpDecision` digest (ADR-523, digest version 4). No golden game, generated
      map or work count changed.
- [x] The failing-view path of `Execute` (ADR-524, amending ADR-446).
- [x] The two owner questions into [open-questions.md](../../memory-bank/open-questions.md): CMB-14 and EVT-7.
- [x] From Phase 0's smoke run: the editor's object browser (the Terrain tool's terrains are swatches); the `battle-hud` scenarios'
      crash at exit (`EngineExit`).

#### Phase 1: what the tests showed
Every finding got a test that failed first, unless the test showed there was no fault. Where the plan's table was wrong:

| Finding | What the test showed |
|---|---|
| B3, the fog | The cursor and the route's end mark are fixed. `FogInvarianceTests` makes seven changes out of a player's sight and asks the core everything the map shows; it found **two more leaks, open** (below) |
| B5, the chronicle | The fix in the table cannot work: `HeroDefeated` comes after `BattleEnded`. The chronicle credits only the hero the battle remembered as its loser |
| B7, object ids | The same fault in a game (a month's monster taking a removed object's id), so the mark is the state's, kept in the map file. A cut and paste now gives new ids |
| The failing view | Worse than written: the rules stopped half-way (a route after its first step, an ended turn with no next turn, `Start` before the week roll) |
| `LevelUpDecision` | Two more decisions digested short: a sphinx's right answer and a map event's hint. A test now goes over every decision type |
| `DemoScenario`'s `System.Random` | Kept, as ADR-521's exception: saves and replays rebuild its map from the seed |
| S6, no-op commands | Older builds sent and logged three of them (a deployment drop on the same cell, auto combat set to its mode, a town renamed to its name). A record written before digest version 4 passes over those refusals, so such saves still load (`OlderRecordTests`) |
| The AI's half-growth ranking | **Not a fault**: 640 rankings are the same by this week's number and by the average. Nothing changed |
| `BattleBlindingHit` before the blind | **Not a fault**: it says the blow landed and the Blind follows as `BattleSpellApplied`. Only its comment was reworded |
| `AsOneStep` | **Not a fault**: a step is what got done (scatter relies on it), `AllOrNothing` is for an operation that must be whole, and no fix can be refused half-way. The comments say so |
| The template editor's crash recovery | The fault was in the core (`AutosaveFolder.BeginSession` marked the session safe with an offer open), for the map too. An offer now stays until it is answered: Restore, Discard, or Later |
| S2, paths | `ranking.json` deleted four of four planted files. One `SafePath` for every name a file holds |
| S3, hostile files | 32 kinds of failure on the first run of the mutated samples; every format is now read strictly |
| S4, templates | 200,000 mines on a 72 map did not finish in 90 s; milliseconds now, and every count and value has a ceiling |
| The crash at exit | Not a static reference: .NET's finalizer thread freeing wrappers while the engine shuts down. The finalizers now run in `_ExitTree`, and what they leave queued in the physics servers is run (a forced collection alone left 12 leaked shapes in `game-hero-armies`). The crash was 2 starts of 236, so a clean suite is evidence, not proof |

The checks on the finished phase: 4,549 tests (3 skipped, the fog's route cases); the guard; the whole smoke suite, 237 scenarios, of
which one failed (`editor-context-menus` clicked the object search by its place, which the swatches moved; its script is updated) and
none crashed or leaked at exit.

**Open after Phase 1** (each with where it belongs):
- **The path finder plans over the live map** (`RouteRules`: blocked cells, guarded tiles, entrances), so a route past a place that
  changed under the fog shows the change, to a person and to the AI. Three cases of `FogInvarianceTests` are skipped for it. The fix
  (the owner's memory under `RouteView.Owner`) changes the AI's routes, so its digests: done in Phase 3 (ADR-542).
- **The map view reads the live object for a caption and a monster's figure** when it is rebuilt (`MapObjectsView`), so a monster
  beaten out of sight loses its figure. It needs the creature and the name in `KnownObject`: done in Phase 3 (ADR-541; no save
  change, the memory is in no save).
- Hero ids are reused in the editor as object ids were (`GameState.NextHeroId`): a Defeat or Lose hero condition can name the next
  hero placed.
- Smaller, each seen once while fixing: `GrailService.Dig` zeroes movement with only `HoleDug`; `GameFlowService.Begin` tracks only
  the heroes on the map; `ResourceSet`'s `+` adds in `int`; a new dwelling's first stock and the AI's `WeeklyGrowth` leave out the
  artifact percent; the bans panel shows a raw town id; `ArtifactService.PutOn` can refuse after moving a swapped artifact;
  `GameSaves.Sanitize` lets a device name through; three `NetLimitsTests` run on the real clock.
- **Older saves** replay differently where a fixed fault had struck (the Transformer, a garrisoned hero ending a game, a full
  backpack at a pickup, an id reused after the newest object was removed) and are refused as other content, as after any rule
  change. Older save, replay and template versions have no samples of their own for the strict reading's tests.
- From the invariant review: a hero that loses a battle and stays on the map keeps the chronicle's `Loser` mark until that slot's
  next battle; a LAN host whose own view throws on a client's command does not count the command against the client's budget or
  answer it; the cursor decides by `MapObjectKind` comparisons where a "pickup" entry in the kind table would serve it and
  `MapObject.IsPickup`.
- Network, low: eight idle links block joining; the listener accepts on every interface (players on an overlay network type the
  address, so closing it is the owner's call).
- S7 (the release script's downloads) was not in this phase: with the next release build.

### Phase 2: the frame (done 2026-12-12, ADR-529 … ADR-536)
- [x] R1 one mesh per shape; R3 and R4 particles; the looks cached per definition (ADR-529). The counts fell (the game's draw
      calls 1,150 → 477, the editor's batches 16,725 → 4,462); the frame did not: the objects were not what filled it.
- [x] The terrain's frame, which the measurements put in R1's place (ADR-534): steep ground alone casts the sun's shadow, the splat
      shader reads 2×2 tiles, the layers are built in parallel. The atmosphere-off numbers are back at 3 December's: 123–139 fps
      idle, a start of 6.2–6.8 s on a quiet machine.
- [x] R6 the fog shader by the fog's reach, R10 the atmosphere under the world, SSAO, bloom and the mist (R2, R5) under a graphics
      level whose default is the whole look (ADR-530): 109–113 fps with the default settings.
- [x] The switch (ADR-531, ADR-532, ADR-536): the autosave a snapshot written on a task, the digest written into its hash, the
      HUD's pictures read ahead, music off the main thread, the hidden level's fog when it shows. The worst switch of a run
      222–279 ms; the budget is 400 ms.
- [x] The editor (ADR-533): a stroke redoes what it touches, the shown level is built first. Painting 39–42 fps and opening
      2.8–2.9 s on a quiet machine: **60 fps is not reached** ([below](#phase-2-what-the-measurements-showed)).
- [x] G11: `tools/probes.ps1` and `tools/schedule-probes.ps1` (ADR-535). The timer itself is the owner's to register.
- [ ] R7 compressed terrain arrays (see [remaining work](#remaining-work)): not at run time (the export template has no `Image.Compress`); through the import it is a
      baking step, open. R8: the water's bed is refreshed by reach; its surface is still one mesh.

#### Phase 2: what the measurements showed
Each part began by measuring, with one thing switched off at a time. Where the plan's table was wrong:

| Suspect | What the measurement showed |
|---|---|
| R1, the scenery's draw calls and primitives fill the frame | Hiding every object changed nothing on the GPU. 3.46 M of the frame's 3.95 M primitives were the terrain in the sun's four shadow splits, and the splat shader took 7.6 ms of 15 on loops over indexed arrays |
| "Another 8 ms arrived with the atmosphere off" | The terrain's shader and its shadow pass: 15.2 → 7.1 ms of GPU once fixed. Nothing capped the frame |
| R2, the mist and SSAO cost 7 ms | The volumetric mist costs 0.25 ms. SSAO costs about 2 ms, most of it the depth pass it forces; the fog-of-war shader 2.1 ms on every pixel, clear ground too |
| The start is the objects and the effects | The objects take 8 ms. The texture layers took 4 s (each picture loaded, uploaded and read back), the two levels' ground 2.3 s, the HUD 1.1 s |
| The autosave is written inside End turn | The write was already on a task; the record serialized to bytes (8–75 ms, 8 MB) and the digest (8–50 ms, 10 MB) were not |
| The switch redraws what both players know | Eight players on a first day know no object in common. The time was first reads: model files one after another, icons and portraits scaled, the underground's music made on the main thread |
| The editor's 16,725 batches are why it paints at 1.5 fps | They cost about 1 ms a frame. Since the shown relief (ADR-478) and the coast (ADR-483) a stroke worked the whole level's relief and water bed out twice a frame |

Before and after, on the benchmark map (256², 16,252 objects), this laptop. Counts are the same on every run; times are the range
of the runs on a quiet machine, and one loaded run can be twice as slow.

| Measure | 2026-12-11 | 2026-12-12 | Budget |
|---|---|---|---|
| Game, default settings: idle / panning | 43 / 42 fps | 109–113 / 102–104 fps | 60 fps |
| … with the atmosphere off | 62 / 61 fps | 123–139 / 85–137 fps | 60 fps |
| … the idle frame on the GPU, default / off | 22.5 / 15.2 ms | 8.2–8.3 / 6.2–7.2 ms | — |
| … start | 10.8 s | 5.4–7.1 s | 7 s |
| … hot-seat switch, mean / worst | 904 / 1,840 ms | 97–148 / 222–279 ms | 400 ms (was 500) |
| … draw calls / primitives at idle | 1,151 / 3,951,905 | 457 / 942,371 | 503 / 1,037,000 |
| … batches at idle / at the end of a run | 147 / 1,499 | 15 / 227 | — |
| … video memory | 650 MB | 676–709 MB | 712 MB |
| Game at the Medium / Low graphics level: idle | — | 133 / 210 fps | — |
| Editor: painting | 1.5 fps | 32–42 fps | 60 fps |
| … opening | 9.7–15.7 s | 2.8–4.8 s | 3 s |
| … draw calls / batches / nodes | 3,899 / 16,725 / 29,952 | 2,454 / 4,462 / 12,142 | 2,710 draw calls |
| … primitives / video memory | 4,184,575 / 857 MB | 4,087,801 / 606–633 MB | 4,525,000 / 652 MB |
| An autosave on the game's thread (256²) | 18–92 ms, 18 MB | 8–13 ms, 1 MB | — |

What a player sees is the same, by frames compared before and after in each part, with two exceptions: open flat ground at dusk is
a shade lighter (the faint shadow flat ground cast on itself is gone), and a level's music starts when it is ready, which can be
a moment after the level shows.

#### Open after Phase 2
- **A slow run of the same build.** About one run in five holds every frame at 19–24 ms (51–53 fps in the game with the default
  settings, 41–44 in the editor) while the GPU works for 10 ms and the scripts for 2: the frame waits about 13 ms inside the
  rendering server. The same build's next run is fast again. Not explained (the laptop's two graphics cards and their driver
  are the suspect; nothing in the game caps a frame), so the 60 fps budget fails in such a run.
- **The editor at 60 fps.** Drawing the picture takes the GPU about 13 ms, the scenery models about 6 ms of it (1,710 draw calls,
  2.94 M primitives: the editor draws every object of the map). The same models are what a hot-seat switch still waits for
  (134–201 ms the first time a viewer sees the large ones, textures of about 4.7 MB each). Cheaper models (smaller textures,
  levels of detail) are an asset decision: asked as CONT-8 in [open-questions.md](../../memory-bank/open-questions.md).
- **The start's budget is met by a small margin** (5.4–7.1 s over the last runs, 8–14 s on a loaded machine). Left in it: the two
  levels' ground (about 1.7 s; the hidden level built after the first frame gives 5.4 s but a frame of 400 ms, until the ground is
  built in pieces), the HUD's screens (1.1 s; the town, hero and exchange screens take 151–333 ms each, too long to build on
  first open), scaling icons (about 0.6 s, 4–8 ms an icon in `UiIcons.LoadScaled`, a read back from video memory).
- **The editor's opening** is 2.8–2.9 s on a quiet machine and 3.5–4.8 s otherwise; the hidden level is built over the next
  64 frames (the worst 0.2–0.3 s).
- The editor: undo and redo of a large stroke about 0.5 s (8,408 objects added again); the road tool lays the level's roads
  again (about 44 ms); the check's stall on the main thread 30–120 ms against 50; about 1,000 empty strip nodes.
- The terrain arrays compressed through the import (about 200 MB of video memory, 0.6 s of the start); the water's surface in
  pieces (R8).
- An autosave's digest is 8–9 ms; each object kind writing its own state into the writer would take another 1.5 ms and 0.9 MB.
- `FogView` works the whole map's reach out again on a viewer change (3.5–8.4 ms); the shader's taps and `FogReach.Radius` are
  tied by a comment, not a test.
- The probes' timer is not registered, and the smoke suite's frames (about 6 GB) are not kept by a run.
- From the invariant review: `ShownRelief`'s levels are unchanging by convention (`Corners()` hands out the live array) and it
  holds its lock through a `Parallel.For`; the reach of a partial height grid and of the water bed's refresh is trusted, not
  tested from the outside; nothing checks that `SceneryModels.Prefetch` asks for the file `Load` later takes; `ClutterModels`
  drops a failed request's result.

The checks on the finished phase: 4,580 tests (3 skipped, the fog's route cases); the guard; the whole smoke suite, 238
scenarios, none failed, run by `tools/probes.ps1` with the game's and the editor's timings (its first line in
`.perf/history/index.csv`); the invariant review, which found no rule broken and two faults, both fixed: the ground's shadow
casters are drawn from both sides (a cliff facing away from the sun cast nothing on the ground behind it; no smoke scenario has
such ground in a game, so this rests on the argument and on fourteen scenarios staying as they were), and the hero card's badges
take their icon again when they are refilled (they kept the old icon style after a change). The release script exported the
finished tree and its game started into a new game with no error in its log (the first export stopped in the C# publish
without a reason given and the second went through; the same configuration builds clean by hand).

### Phase 3: the core's hot paths (done 2026-12-12; digests and generated maps stayed, but for the one rule change)
- [x] The generator to its 5 s target (ADR-537): `sim generate ffa-8 --size 256` in 3.4–3.6 s (seed 2) and 2.4–3.2 s (seed 1),
      every generated map byte for byte as it was. C1 and C2 done; C3 not as planned ([below](#phase-3-what-the-measurements-showed)).
- [x] The AI and the path finder (ADR-538) and the battle, the event bus and the hero lookups (ADR-539), every digest as it was.
      G6's allocation tests written first and failing: `HotPathAllocationTests`, `BattleAllocationTests`,
      `EventBusAllocationTests`.
- [x] The editor and setup (ADR-540): random maps made on a task, the validator only in the Problems panel, erasing by the
      object index, the browser rebuilt after a pause in typing. C11's seeds tab was addressed later (ADR-568).
- [x] From Phase 1: what a player remembers of an object is enough to draw it (ADR-541), and routes are planned over what the
      hero's owner remembers (ADR-542). `FogInvarianceTests` has no skipped case. The one rule change of the phase: the AI plans
      without seeing through the fog, so two work-count pins were set again on purpose.

#### Phase 3: what the measurements showed
Each part began with a profile. Where the plan's table was wrong:

| Suspect | What the measurement showed |
|---|---|
| C1, the road search is the generator's first cost | 8.5 % of an attempt. Treasure 16 % (a delegate bound to a struct method in every neighbour walk), fairness 15 %, settlements 13 %, obstacles 13 %, free paths 12 % |
| C3, retry on blocking problems only | Almost every failed attempt fails on fairness (treasure, mines, the guard way), the last stage: no stage before it knows an attempt doomed, and accepting such maps changes which map about a quarter of the seeds yield. Instead the first two attempts run side by side and a later one gives up once an earlier one has passed |
| C4, `Explore` floods the explored ground | 3 % of a computer turn. Battle estimates 45 %, the cost maps 24 % (the same tile's rule asked again and again within one search), towns 8 % (caravan searches for fetches the rules refuse) |
| C5, `FromOffset` and the guard sort | About 2 %; the `Direction` array's enumerator was 38 MB a game |
| C6, the reach key allocates | True and 0.4 % of the battle's time |
| C7, C8: `PlacementNear`, `TryWarcry`, the engine a turn, `BattleState` copies | 0.2–1.5 % each, left alone. One LINQ call in `Siege.InMoat` made 72 % of the battle's allocated bytes; the reach search's dictionaries and line-of-sight checks took 35 % of the look-ahead and 69 % of an estimate |
| The event bus drops its handler arrays on a subscribe | True; and every publish of every event allocated a 24-byte closure |
| Five linear hero lookups | 0.0 % in every profile; moved to the map's index because it was free |
| C9, the validator after a save | 141 ms, less than the save's own write (375 ms, still on the main thread); the Events tab ran it on every refresh (125–188 ms) |
| The template graph publishes a change a mouse move | About 2.6 ms a change, left |
| A save holds the players' memory (ADR-541 expected a format change) | It does not: the memory is rebuilt by replaying the command log, and the digest does not write it. No format or digest version |

Before and after, Release, this laptop; counts are exact, times are ranges on a quiet machine unless said.

| Measure | 2026-12-11 | 2026-12-12 |
|---|---|---|
| `sim generate ffa-8 --size 256`, seed 2 (keeps its first attempt) | 4.9–5.4 s | 3.4–3.6 s |
| … seed 1 (keeps its second) | 8.4–9.4 s | 2.4–3.2 s |
| … one attempt's allocations | 1.09 GB | 0.40 GB |
| 24 computer battles: allocated | 593–613 MB | 135–138 MB |
| … outcome hash | `5094EABD35908555` | the same |
| `sim game` ffa-8 144, 28 days, seed 1: battle estimates, median of three (loaded machine) | 8.9 s | 4.6 s |
| … path time, median (loaded machine) | 5.0 s | 3.4 s |
| … caravan searches | 570 | 255 (276 in the game the AI plays since ADR-542) |
| … a turn, mean / median, before ADR-542 | 43.8 ms / — | 34.3–35.5 / 18.5–19.5 ms |
| … a turn, mean / median, with ADR-542 | — | 27.9–40.4 / 14.9–21.1 ms |
| … allocated a game | 893 MB | 349 MB before ADR-542, 307 MB with it |
| A reach query that hits, an event publish, a kept route cost, a target score | 96–1,088 B, 24–208 B, 0 B, 64 B | 0 B each, by test |
| A cost map asked again | 29,104 B | at most 2,048 B, by test |
| A random map on the new-game screen, the window frozen | 1.4 s (Duel) to the whole generation | 0 |
| Erasing 100×100 in the editor (1,732 objects) | 386 ms | 121–137 ms |
| Whole validator runs after a save / an Events tab refresh | 1 / 1 | 0 / 0 |

What a player sees that is new: "Generating the map… N s" with Cancel on the new-game screen and in the editor's Generate tab; a
remembered monster keeps its figure and caption after it is beaten out of sight, a remembered town its old name; a drawn route
no longer shows what changed under the fog, and a walk stops (movement kept) when the hero comes to see that its route no longer
holds. LAN builds before and after refuse each other (the memory's new field changes the schema hash).

#### Open after Phase 3
- **Retry by severity** (C3 as planned): accepting a map with fairness problems would halve the attempts (about 380 to 190 over
  190 runs) and change the map of about a quarter of the seeds (8 of 30 for ffa-8 at 256). The owner answered MAP-39 otherwise:
  each measure enforced, advisory or off by the template (ADR-550) and small gaps repaired before an attempt is thrown away
  (ADR-551, generator v27): 325 attempts for the 190 maps became 253.
- **The AI under the fog** plans from its memory (ADR-542), and since AI-1 its targets and the monsters it weighs around them come from
  the memory too (ADR-549): an object never seen is no target, a guard out of sight counts as last seen. Over 48 refog duels of 120
  days, 47 finished against 46, a mean of 65.6 days against 63.7 (noise: one seed set shorter, the other longer); ffa-4 refog 1 of 8
  against 0. Without the refog the two pinned games kept their digests; 4 of 56 sim games differ, each from a monster on unexplored
  ground that no longer guards an explored target. Still open: `ExploreValue` 1200 (900 now) shortened duels by about nine days
  under both fogs in a trial (48 of 48 refog duels finished, mean 58.8): a weight change for every game, with `sim balance`.
- **A LAN client's bare stand-ins**: a gate remembered but not seen since joining has no link, a quest site no quest, so at such
  an object a client can plan another route than its host (the host's step decides).
- The generator: no cancellation and no progress report (a map given up finishes unseen on the pool); `ReliefShaper.FromTerrain`
  5–8 % of an attempt; `LeastGuard` on a priority queue; about 1 s of a `sim` run is the process starting.
- The AI: battle estimates are still about 45 % of a turn (the clearance map a search, `LivingUnitsOf`, `CastContext`, refusal
  strings allocate); the staleness keys, `Explore` and the second `Sortie` question stay as they are (not provably the same
  game); `MovementRules.TerrainCost`, `GameState.CanSee`, `TownRules.MaxAffordable` and `HeroArtifacts.Has` allocate on the
  AI's paths; `CaravanRules.Dwellings` 4.6 % in the build order.
- The editor: the save's write on the main thread (375 ms); the template seeds tab keeps about 4 MB a map (1 GB at 200:
  `ZonePicture` holds the whole `GameState`); `GameState.RemoveObject` is linear a removal (most of what is left of a large
  erase); `TemplateChanged` a mouse move.
- From the invariant review: the AI's waiting lines are ordered by creature id with the culture's comparer
  (`TargetValuer.Towns.cs`, as the LINQ before it), so a replay under another culture could diverge: ordinal, with a scan for
  culture-sensitive comparers in the core, stated as a change if a digest moves. A Quest Gate in a player's route is judged by
  the quest's live stage. A gate that appeared unseen on a tile the route takes as plain moves the hero, and the walk goes on only
  if its next step is beside the exit. The Events tab is rebuilt twice an edit while shown (the edit, then the check landing).
  No smoke scenario saves while a check runs, so the save's "still being checked" message is in no shot.

The checks on the finished phase: 4,798 tests, none skipped (the fog's three route cases pass); the guard; the whole smoke suite,
242 scenarios, none failed (four new: `game-random-map-wait`, `editor-generate-wait`, `game-fog-memory`, `editor-fog-memory`);
`sim generate` and the profiled `sim game` on the finished tree (the table above); the invariant review, which found no rule
broken and five faults, all fixed: under refog a revealed area (an Observatory, a Cartographer, View Terrain, a map event) left
its objects out of the player's memory, so a route planned over the memory crossed that ground through scenery and past
monsters (a reveal now records the objects it shows, as they are then: `ObjectMemory.Shown`, `RevealMemoryTests`); whether an
entrance ends a route moved from a kind chain in `MapObject` into the registered kind table (`MapObjectKinds.EndsRoute`); the
Events tab and the save's message say that a check is still running instead of showing the last check's result as current; the
map captions' texts go through the text table; two doc comments sat on the wrong method. After those fixes the suite, the guard
and ten scenarios were run again (`editor-events-typing`, `editor-files`, `editor-first-use`, `editor-bans`, `editor-fog-memory`,
`editor-towns`, `game-fog-memory`, `game-route-and-move`, `game-ember-march` among them), not the whole smoke suite.

### Phase 4: the UI's allocations (done 2026-12-12, ADR-543 … ADR-546)
- [x] U1 one bevel material a kind and U5 one `NodeAdded` dispatcher (ADR-543); U3 artifact tiles and U7 the battle timeline
      (ADR-544); U4 the town screen's double rebuilds, with U2's lists and U6's hidden hero list (ADR-545).
- [x] G8's scans, each added with the offenders it finds fixed or listed (ADR-546).

#### Phase 4: what the measurements showed
Each part began with a probe in the smoke scenarios that open its screens. Where the plan's table was wrong:

| Suspect | What the measurement showed |
|---|---|
| U1, a material a control ends canvas batching | One material for every frame saves 3–15 % of a screen's canvas draw calls: text and pictures break most batches. The cost was the work: about 500 materials alive, 672 B and 10–18 µs a refresh, and, not in the plan and the largest, a deferred bevel update queued on every `ThemeChanged` (opening the hero screen: 1,633 updates, about 100 ms and 5 MB; an exchange action up to 529 ms and 13 MB) |
| U3, twelve boxes and six theme changes a tile | True, and the boxes were the small part: Godot raises a theme change for every override call, an unchanged one too, and each queued a bevel update (a hero refresh: 65–72 ms in the calls, about 2,700 updates after them). A tooltip built at `Show` was about 85 KB a carried artifact |
| U4, a build rebuilds the open window twice | True at instant speed (the Hall twice: 349 nodes and 343 KB each). At every other speed the Hall was filled once and then closed by the construction scene in the same frame. The quick-recruit row was rebuilt on every army move and trade |
| U4, any gold change rebuilds the Hall's tiles | True and rare (with the Hall open gold changes only by a purchase on the bottom bar): left |
| U5, four `NodeAdded` handlers | 0.5–1.5 µs a node each: under 1 ms in a switch (10–69 nodes), about 13 ms at a game's start (3,600 nodes) |
| U6, the minimap a switch | 2.83 MB and 9–15 ms a switch on 256², but it is the new viewer's and shown: `OnlyWhileShown` saves nothing, the buffer is the core layer's. Left |
| U6, a layout kept a faction | 26–55 ms to load and 30–74 ms to dress in a switch to another faction's first town (loaded machine); keeping one a faction is against ADR-308. The owner's |
| U7, the timeline rebuilt after every action | Many times a frame: 80 builds in 4 frames of a battle, 64 in the one frame of a quick combat, most showing the same order |
| U7, two boxes a spell cell draw | 208 B and 0.1–0.4 ms, and a cell draws only on change: left |
| "Under the town screen" theme changes on a hero screen action | The node named `TownScreen` is the layer that holds every full-screen panel. A closed town screen rebuilds nothing (0 nodes); the signals are the shown hero and exchange screens' own sections |

Before and after; counts and bytes are exact, times are ranges (the machine ran other work).

| Measure | Before | After |
|---|---|---|
| Bevel materials alive on a game screen | 464–519 | 3 |
| Canvas draw calls: HUD / town / hero screen | 117 / 108 / 402 | 112 / 92 / 393 |
| A bevel frame's constructor and refresh | 714 B and 672 B | 0 |
| Opening the hero screen | about 100 ms, 7–10 MB in the frame | 3–8 ms, 3.9 MB |
| An exchange action | up to 529 ms, 15 MB | under 10 ms, 2.2 MB |
| 4,000 nodes added | 33 ms | 18 ms |
| Deferred bevel updates a scenario: hero screen / exchange / artifact drag (the tiles' part alone) | 13,796 / 12,296 / 9,577 | 1,247 / 1,077 / 1,055 |
| A hero refresh | 1.21 MB, 70–146 ms | 0.66 MB, 10–13 ms |
| Tooltip details built in the hero screen scenario | 141 | 5 |
| Timeline builds: `game-battle-3d` / `game-auto-combat` / `game-ai-spells` | 80 / 65 / 55 | 4 / 2 / 25 |
| A build with the Hall open, instant speed | the Hall filled twice (343 + 343 KB, 349 + 349 nodes) | once (389 KB, 365 nodes) |
| … normal speed | filled and closed (343 KB, 349 nodes) and a whole-screen refresh (156 KB, 48 nodes) | closed, no fill |
| An army move, trade or arrival in the shown town: the quick-recruit row | 44 KB, 11 nodes | 0 |
| A hot-seat switch: the hidden hero list and the closed town screen's town list | 14 KB and 5 nodes; 27–31 KB and 4 nodes | 0; 0 |
| `game-hot-seat-shared`: hero list / town list refreshes | 10 / 10 | 6 / 2 |
| A spell book button's empty boxes; a spell cell's boxes a draw | 6; 2 | 0 (shared); 0 |

G8's scans (`UiSourceScanTests`, ADR-546), each run first with no allow-list and every hit read:

| Scan | Found | Fixed | Listed |
|---|---|---|---|
| A direct `.Subscribe` on the event bus in the Godot tiers | 2, both `SubscribeWhileInTree` itself | 0 | 1 file |
| `Refresh…` / `Rebuild…` in the handler of a burst event (`HeroMoved`, `UndoHistoryChanged`, `TemplateChanged`, `TurnStarted`, `ResourcesChanged`) | 8 handlers | 5 (`TurnPanel`, `CalendarLabel`, `AdventureActionButtons`, `GrailView`, the editor's paste ghost) | 3 (`MinimapPanel`: the widget's own scheduler; `TemplateEditorPanel`: ADR-540; `TurnBannerPanel`: its refresh carries the turn's start) |
| `new ShaderMaterial` / `new StyleBox…` where it runs again (Godot.UI) | 6 in 3 files | 4 (the spell book) | 2 (a material a book; the banner's margins, made once) |
| The whole validator outside the Problems panel | 4 | 0 | 4 (the panel, its check on a task, the report's export, Test play) |
| Literal English a player reads | 1,730 texts in 173 files | 0 | 173 files with their counts (Godot.UI 153 files and 1,561 texts, the editor app 11 and 109, the game app 8 and 59) |

What a scan cannot see is written beside it in [development.md](../technical/development.md): a refresh reached through another
method or under another name, a box made by a theme helper, a single English word handed to a helper.

What a player sees that is new: nothing. The frames of the scenarios that show the changed screens were compared before and
after each part (40, 28, 22 and 7 scenarios): differences at the level of two runs of the same code.

#### Open after Phase 4
- **The minimap a switch**: 2.83 MB and 9–15 ms on 256² (`MinimapLayer`'s buffer, in the core).
- **A town layout a faction**: a switch to a player whose first town is of another faction loads and dresses a layout in the
  switch's frame (26–55 ms and 30–74 ms on a loaded machine); keeping one a faction is against ADR-308's one kept layout. The
  owner's to decide.
- **Closed hero and exchange screens restyle their artifact tiles** on a drag's begin and end (63 theme changes a paper doll:
  `HeroGearSection.DragChanged` reaches `ArtifactTile.Mark` while the screen is hidden).
- **The shown hero and exchange screens rebuild their sections whole on each action**: `HeroGearSection` 1.9 MB a refresh
  (16.9 MB over the 12 of `game-exchange`), `HeroCardSection` 370–460 KB and 37 nodes, `HeroSkillIconsSection` 117 KB and 21
  nodes; `HeroPortraitCard` 340 KB and 40 nodes a refresh.
- **The Hall's tiles**: a fill is about 80 ms on a loaded machine, most of it the `BuildingTile` widgets; affordability is not
  updated in place (a purchase with the Hall open fills it again: 406 KB, 363 nodes).
- `AdventureActionButtons` refreshes at once on the route preview's changes (not measured).
- **Literal English**: 1,730 texts in 173 UI files wait for the text table (Phase 5; the allow-list's counts only fall).
- **The bevel frames' count**: Godot keeps a block of its global shader buffer for every canvas item with instance uniforms,
  4,096 at the default size; the game holds about 550 frames, the editor under 50. Past the limit Godot logs an error (a smoke
  scenario fails) and draws the frame with the shader's defaults: the buffer's size is raised if the count comes near (ADR-543).
- A town screen part with events of its own is rebuilt twice in a frame that also refreshes the whole screen (a week's start).
- The editor's painting ran at 57.1 fps in the phase's timing run, under its 60 (32–42 after Phase 2).

The game's timing run on a quiet machine after the phase (`tools/perf-game.ps1`, five runs): idle 108.5–111.9 fps, panning
96.9–97.3, a start of 5.4–5.7 s, a hot-seat switch of 94–108 ms at the mean and 203–216 ms at worst. On the benchmark map of
Phase 2 (generator version 26) the idle frame takes 453 draw calls (457 after Phase 2) and the same 942,371 primitives. The
generator's version 27 (ADR-550, ADR-551) makes another map from the same template and seed, whose idle frame takes 513 draw
calls and whose panning peak 521 and 1,038,903 primitives, over the budgets set from the old map: the two budgets are set again
a tenth over the new map's cost, 573 draw calls and 1,143,000 primitives (`GameTimings`); video memory stays at 712 MB
(693–710).

The checks on the finished phase, on the tree with the owner's answers of 2026-12-12 (ADR-547 … ADR-553) under it: 4,874
tests, none failed or skipped; the guard (102 Guard tests); the whole smoke suite, 250 scenarios, none
failed (two new: `game-artifact-tooltip`, `game-town-hall-open`); the invariant review, which found no rule broken and six
faults, all fixed: the timeline's build at the frame's end ran on a timeline that had left the tree; the audio director stayed
in `TreeWatch` after leaving the tree; `PlaysConstruction` and the scene's own test said two things without saying why; the
`node_added` scan read raw text apart from the other scans; a doc sentence said `ThemedBevels` passes over a box it has seen,
when it passes over a control whose box has not changed; a date stood in a comment. Found by the same review and settled: an
artifact tile made two ring boxes of its own (shared), and the shader's instance uniforms have a limit (counted, above).

### Phase 5: structure (ADR-567)
- [x] `TownScreenPanel`'s windows as sections; `PlaceholderLooks` by kind family; `BattleValuation` and `BattleAiCasting`;
      `BattleGrid` in three (it and `BattleAi` left G3's list in Phase 3, each split in two). Each takes its entry off G3's allow-list.
- [x] One `DocumentFileService<T>`; one marketplace; one hero header; `FortOverview` and the trade limit in core.
- [x] The kind scan widened to `is` and `==`; new UI text through `Texts` (G8's allow-list shrinking).
- [x] G5 warnings as errors and the analyzers, G7 the event tests, G12 the supply chain.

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
