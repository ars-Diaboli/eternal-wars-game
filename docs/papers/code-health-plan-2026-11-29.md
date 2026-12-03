# Code health review and plan (2026-11-29)

The third review of the codebase, after [code-review-2026-11.md](code-review-2026-11.md) (ADR-165 … ADR-175) and
[refactoring-plan-2026-11.md](refactoring-plan-2026-11.md) (ADR-202 … ADR-226). Since the second one closed, about 200 ADRs have
landed (ADR-226 … ADR-428): the town and hero screens, the tournament, the editor overhaul, map density, icons and the relief. This
review looks at what that growth did to quality, complexity, structure and speed, and plans the fixes.

**How it was done.** Seven reviewers read the code in parallel, one per area: session, AI and pathfinding; battles and magic;
objects, towns and map events; editing and analysis; generation, data and network; Godot.UI; Godot.Shared and the apps. Cyclomatic
complexity was measured for every method with a Roslyn script. The build and the full test suite were run. I checked every bug
below and the top claim of each area in the code myself; the rest are one reviewer's reading, marked *reported*, and should be
confirmed before they are fixed. Nothing was profiled, so every cost is reasoned from the code. Nothing was changed.

**Closed 2026-12-03 (ADR-472).** Every item below is done or handed on: `InfoSheets` as structured lines waits for localisation after
1.0 (ADR-471), and the 14 methods above the lowered complexity threshold are split when they are next changed.

## Verdict

**What is solid and should be kept:**
- **Layering and rules hold.** Core has no Godot use and no `System.Random`. The UI changes the game only through `session.Execute`.
  All 228 UI subscriptions use `SubscribeWhileInTree`. Services mutate, then publish. The `*Rules` classes stay pure.
- **The handler registries work.** Spell effects, map event actions, adventure spells, conditions, checks, commands and object codecs
  each have one place to add a kind, with a completeness test.
- **The earlier performance work holds.** Pooled path buffers, cost maps, the battle reach cache (its key is complete), the
  estimator's two-generation cache, incremental fog, the event bus's per-type tables, `RefreshScheduler`, chunked ground and batched
  MultiMeshes.
- **Build and tests are clean.** 0 code warnings (the 12 warnings are NU1900, an unreachable vulnerability feed). All 3,815 tests
  pass, in 3 min 49 s.

**Where it falls short:**
1. **Dense maps made old linear scans expensive.** Map density (ADR-422 … ADR-425) multiplied the objects on a map, mostly scenery.
   Code that walks every object, or every remembered object, now pays for all that scenery: the AI's target choice on every move,
   memory refreshes on every pickup, the cursor and the info sheet on every hover, caption lookups.
2. **Newer panels skipped the refresh rules.** `HeroListPanel`, `AdventureHud`, `DecisionPanel`, the town screen's window and about
   12 editor panels rebuild on every event, some once per hero step. This is the pattern the first review fixed in `TownPanel` and
   `HeroPanel`.
3. **Per-kind knowledge is spreading again.** A new map object kind now touches 13–20 production files. The AI's `Targets` grew to
   complexity 150. Owner changes have five event types and six hand-written copies.
4. **A few new god classes.** `GameState` (904 lines, 122 members, used by 240 files), the game app's `Main` (2,280 lines over six
   partials), `NewGameScreen`, `TemplateEditorPanel`, `TownScene3D` and `BattleAi`.
5. **The network boundary has gaps on the game path.** The lobby cleans its input; the running game's host does not.

## Measurements

Roslyn, production code only (7,116 methods; tests have another 3,393). The complexity counts branches, loops, `catch`, `?:`,
`??`, `?.`, `&&`, `||`, switch arms and pattern `or`/`and`.

| Measure | Count |
|---|---|
| Methods with complexity > 10 | 474 (6.7 %) |
| > 20 | 95 |
| > 40 | 12 |
| Longer than 80 lines | 59 (6 longer than 150) |
| 7 or more parameters | 68 |
| Nesting depth 5 or more | 9 |

| Project | Methods | Mean complexity | > 20 | > 80 lines |
|---|---|---|---|---|
| Core.Domain | 3,449 | 3.78 | 48 | 16 |
| Godot.UI | 1,994 | 3.78 | 17 | 25 |
| Godot.Shared | 479 | 3.81 | 5 | 7 |
| Core.Generation | 454 | 5.13 | 15 | 8 |
| Core.Data | 239 | 3.76 | 3 | 0 |
| Core.Network | 184 | 3.95 | 3 | 1 |
| Apps (all three) | 227 | 3.6 | 2 | 2 |

The means are healthy. Generation is the most branched project, as expected for placement code. The debt is concentrated in a few
methods:

| Complexity | Lines | Method | Comment |
|---|---|---|---|
| 150 | 216 | `TargetValuer.Targets` (AI/TargetValuer.cs:451) | A switch over every object kind; the top item of this plan |
| 117 | 173 | `SpellEffectReader.Build` (Magic/Parsing:123) | Cross-checks of a flat bag of spell flags |
| 56 | 61 | `BattleNarrator.Line` | A switch over battle events, one line each: acceptable |
| 51 | 29 | `MapEventEvaluator.Read` | Expression evaluator: acceptable |
| 49 | 48 | `Palette.ForObject` (Godot.Shared) | A per-kind switch outside `MapObjectKinds` |
| 49 / 48 | 20 / 49 | `BrowserCatalog.CategoryOf` / `RuleOf` | Per-kind switches (86 arms in the file) |
| 49 | 153 | `GameStateDigest.Describe` | Versioned and append-only by design: leave it |
| 45 | 141 | `TemplateEditorPanel.ShowZone` | UI form builder |
| 41 | 97 | `TemplateValidator.ValidateZone` | |
| 39 | 104 | `ConnectionPlacer.CutPassages` | 12 parameters |
| 38 | 156 | `DecisionPanel.Refresh` | A switch over about 15 decision types |
| 37 | 114 | `BattleAi.Act` | 12 early returns across level gates |
| 32 | 75 | `Hero.Create` | 23 parameters |

## Bugs (checked in the code)

| # | Problem | Where | Fix |
|---|---|---|---|
| B1 | A defeated player's **garrison hero is left behind**. `Defeat` removes `HeroesOf(player)`, which reads only the heroes on the map. A garrison hero lives on its town (`AllHeroesOf` exists for this). A player defeated by a condition, a deadline or a script while it still holds a garrisoned town leaves that town neutral with the defeated player's hero inside, and no `HeroDefeated` event. | `Game/GameFlowService.cs:281` | Remove `AllHeroesOf`, clear `town.GarrisonHero`, publish `HeroDefeated`. Write the failing test first |
| B2 | **Undoing "make hero a roster type" loses spells.** `Hero.Apply` resets `HasSpellBook` and the spells. The undo snapshot keeps 10 fields but neither of those, and publishes no `HeroSpellsChanged`. `EditorUndoTests` misses it because its case is a warrior with no spell book. | `Editing/HeroEditor.cs:294`, `Heroes/Hero.cs:447` | Add the spell book and spells to the snapshot (or snapshot through the copier); add a case with a mage type |
| B3 | **The battle AI's retaliation estimate has drifted from the engine.** The engine lets a blinded or terrified (`NoAttack`) stack strike back at half damage; `RetaliationLoss` treats it as never striking back. Its ranged check also differs from `Retaliation.ShootsBack` (Stasis and NoAttack against NoRetaliation and Blind). The AI scores an attack on a blinded stack as a free hit. `Retaliation.cs` says it is shared with the estimate; this copy is not. | `Battles/BattleAi.cs:346-354` vs `Battles/Retaliation.cs`, `BattleEngine.cs:494` | Build on `Retaliation.*` plus the half-damage rule; a test comparing the estimate with the engine. Changes AI choices: sim A/B |
| B4 | **The game host trusts a joining client.** `Seat(peer, taken, request.Name)` takes the name raw, while `LobbyHost` cleans it (`ChatText.Clean(...) ?? "Player"`). A null name is *reported* to make the seat look free to a second client. A `SendCommand` with a null `Command` throws at `send.Command.Player`, and `GameHost` catches nothing, so the exception leaves `Poll`: the other peers' messages and the views are skipped that frame, and a client can repeat it 16 times a poll. | `Network/GameHost.cs:391, 455, 473` | Clean the name; validate messages after reading (or `RespectNullableAnnotations`); wrap each peer's `Handle` so a failure refuses and closes that link only |
| B5 | **Maps, templates, stamps, campaigns, zone presets and settings are written in place.** A crash or a full disk mid-write truncates the user's file. Saves, autosaves and the ranking already write a temp file and move it. | `MapSerializer.cs:18`, `TemplateSerializer.cs:33`, `StampDocument.cs:211`, `CampaignSerializer.cs:88`, `ZonePresetFolder.cs:63`, `SettingsFile.cs:25` | One atomic write helper over a stream, used by all of them |

**Reported and plausible, to be confirmed with a test first:**
- `MapObjectsView.Caption` reads the live object even for a remembered one. A caption can then show what the viewer has not seen,
  against "player views draw objects from memory" (`Godot.Shared/Map/MapObjectsView.cs:291`).
- `ArtifactService.Remove` leaves publishing to its callers by design, and they publish different sets: the altar only
  `HeroArtifactsChanged`, the map event only `ArtifactLost`. `HeroSection` refreshes on the second only, so a sacrifice at an altar
  is reported not to refresh it (`ArtifactService.cs:186`).
- `MapObjectsView` does not subscribe to `GarrisonOwnerChanged`, so a garrison's flag colour can be stale (follows from the five
  owner events, S2).
- `ThreatMap.ReachOf` ignores locked border posts and Quest Gates, so the AI overstates the danger behind them. `ThreatMap._reach`
  is cleared only at turn start and goes stale after a guard dies (`AI/ThreatMap.cs:73, 91`).
- `ObjectCheck.Check` stops at the first problem of an object, so a second one shows only after the first is fixed
  (`Editing/Checks/ObjectCheck.cs:17`).
- `EntryEditor.Made` ignores a refused setup and still places the object (`EntryEditor.cs:288`).
- `UndoHistory.Undo` moves the position before the command undoes. A command that throws leaves history and map out of step
  (`UndoHistory.cs:98`).
- `EventBus`: a handler that throws drops every queued event after the state has changed (`EventBus.cs:48`).
- `PlayersPanel` and `ConditionsPanel` rebuild their rows on every undo step, including the panel's own spin box edits, so the
  control being clicked is replaced: focus is lost and held arrows stop repeating (`Editor/PlayersPanel.cs:56`).

## Performance

Grouped by where the cost lands. "Checked" means I read the code and confirmed the claim.

### Core: the AI and the turn

| # | Where | Problem | Fix |
|---|---|---|---|
| P1 | `AI/TargetValuer.cs:451-666, 290` (checked) | `Targets` orders **every** object by id (scenery included) on every move of every hero, up to 24 moves. `ChooseTarget` then sorts the whole list. `GuardsOf` (which allocates and sorts) runs twice per object; `HillFortUpgrades`, `FactoryWants`, `GateTown` and `TownNeed` run once per matching object; `GateTown` scans all towns per gate. | Walk only the kinds with value through `ObjectsOf<T>()`; keep the candidate list per `ChangeStamp`; compute the guard list once per object; a top-K heap (`CandidatesChecked` = 10) instead of a full sort |
| P2 | `AI/TargetValuer.cs:673-734` | `Explore` allocates a set, a queue and a list on every call, and runs `Danger` (LINQ) on every open tile before the cheap "next to unknown ground?" test. | Test the unknown neighbour first; reuse buffers; `Danger` as a loop |
| P3 | `Visibility/VisibilityService.cs:83-180`, `ObjectMemory.cs:65-156` | Removing, placing, changing or flagging any object refreshes the memory of **every** player over all objects × their cells. Each step that reveals tiles also walks all the player's known objects (`ForgetGone`). | Refresh only the changed object, for the players whose sight covers it; a "remembered but gone" set fed by `MapObjectRemoved` |
| P4 | `Towns/CaravanRules.cs:114, 219` (checked) | `InReach` runs a full Dijkstra with fresh map-sized `int[]` and `bool[]` (about 640 KB on an XL two-level map) **per provider or dwelling**. Called per town per AI turn and on every refresh of the town screen's caravan section. `Route` has no bound. | One bounded search from the town (the reach is about 75 tiles) on pooled buffers; the reachable set kept per town per `ChangeStamp` |
| P5 | `Towns/TownRules.cs:173`, `CreatureCatalog.cs:71` | `Lines()` builds a set over the whole creature catalog and sorts it on every call; 36 call sites, including inside the requirement loop the editor and validator run for every town. | Cache the lines per town type in the catalog |
| P6 | 23 sites in 19 files; `GameState.GetPlayer` | `Heroes.FirstOrDefault(h => h.Id == …)` although `_heroById` exists (`FindHero` also searches garrisons, so there is no "hero on the map" query). `GetPlayer` / `AreEnemies` allocate a closure per call, inside the AI's loops. `MapEventService.HeroOf` scans per action. | `MapHero(HeroId)`; a player index |
| P7 | 16 daily and weekly hooks | Re-sort `ObjectsOf<T>()` by id (a string compare) and `ToList()` on every call. | Keep the cached per-type lists in id order |

### Core: battles

| # | Where | Problem | Fix |
|---|---|---|---|
| P8 | `Creatures/CreatureDefinition.cs:248-255` | `Has(kind)` and `CapabilityValue` allocate a delegate per call; `IsImmuneTo` builds a set per call. Both sit under every reach key, damage estimate and spell aim. | A capability bitmask, a value array, an immunity set and a tag set, built once |
| P9 | `Battles/BattleAi.cs:435-569` | The spell look-ahead plays up to 4 copies to the end of the next round. In each, an enemy hero with nothing worth casting scores every spell × aim on every turn (`mayLookAhead: false` lifts the first-turn gate). The copies start with an empty reach cache. | Remember per side and round that there is nothing to cast; P8's immunity set; optionally cap aims per spell |
| P10 | `Battles/BattleGrid.cs:456-481, 579-616` | `CoverEighths` allocates two sets and a list and scans units per line-of-fire cell, and is computed twice per shot in `OwnBest`. `ApproachSteps` and `IsFree` build a whole `Clearance` per call, inside per-cell loops (`MoveHandler.Aims`, `IsFallen`). | Reuse one occupancy buffer; reuse the penalty `CanShoot` returns; `FreePlacements` in loops; cache `ApproachSteps` like reach |
| P11 | `Battles/BattleState.cs:39` | `BattleUnit.Side` scans the unit's spells on every read (inside `LivingUnitsOf`, `IsFoe`, `ReachKey`); `Queue.Select(GetUnit)` is O(n²). | Keep the controlling side next to the cached modifiers in `ActiveSpellList` |

### Core: generation, network, data

| # | Where | Problem | Fix |
|---|---|---|---|
| P12 | `Generation/ZoneLayout.cs:55-62`, `TreasurePlacer.cs:449` | `Tiles(zone)` scans the whole grid on every call (twice for a mirrored zone); about 12 sites per zone per stage. `Place` calls `ObstacleFiller.Fillable` per pile: piles × size² × levels. | Each zone's tiles once in the constructor (the layout never changes) |
| P13 | `GeneratedMap.cs:127`, `ObstacleFiller.cs:43` | One tile check costs about 10 set lookups (the map is about 12 `HashSet`s shared by all stages), in the innermost loops. | A per-tile flags `byte[]` (occupied, road, river, reserved, path, clearing, mouth); this also puts the shared state's rules in one place |
| P14 | `TreasurePlacer.cs:636-760`, `ZonePaths.cs:452` | Every zone tile is tried as a pile's mouth, each with LINQ lists, two floods and a fresh `WayToPath` BFS with an `OrderBy` per node: O(zone tiles²) per pile when no path is reachable. `Scatter` filters the scenery catalog per tile. | One multi-source distance-to-path field per zone, refreshed after each pile; static offset arrays; scenery bucketed by terrain and size once |
| P15 | `Network/PlayerViewFeed.cs:83-357` | After any event, each poll writes every peer's whole view through reflection into JSON trees and hashes each piece to find what changed: O(visible state × peers) per frame during AI turns. | Dirty sets from the event subjects (`EventShape` already extracts them) plus the sight change; a struct key; hash straight from the writer |
| P16 | `Network/StateCodec.cs:139-459` | `IsScalar` calls `GetInterfaces()` per value; `ShapeOf` locks per object; getters box; reads use `SetValue`, `Invoke` with a new array per item, `Activator`. | Cache scalar status per type, a concurrent shape table, compiled setters and adders |
| P17 | `Data/Records/GameRecord.cs:286-367` | Loading a record reads it three times (text, a `JsonDocument` for the map version, the bytes for the record version). | Read the bytes once; peek both versions with one `Utf8JsonReader` |

### Godot

| # | Where | Problem | Fix |
|---|---|---|---|
| P18 | `UI/Hud/HeroListPanel.cs:54-94` (checked), `AdventureHud.cs:318-356` | 23 and about 28 direct subscriptions, `HeroMoved` among them; each frees and rebuilds every entry (a button, a `BevelFrame` with a new `ShaderMaterial`, two gauges, the portrait). A 10-step move is 10 rebuilds, AI heroes' moves included. The two copy the same event list. | One shared "hero display" event set on a `RefreshScheduler`; update entries in place by `HeroId` |
| P19 | `UI/Hud/TownScreen/TownScreenPanel.cs:198-233, 1030` | One scheduler on 34 events (any hero's move, any resources); each rebuilds the header, notices, strip and the whole open window, losing its scroll. Picking a Hall tile rebuilds the window to change the selection. | The windows as `ScreenSection`s with narrow events (ADR-223); the selection in place |
| P20 | About 12 editor panels | Refresh synchronously on every `UndoHistoryChanged`, shown or not; holding Ctrl+Z multiplies it. Only `EventsPanel` uses `OnlyWhileShown`. | A base editor panel with `RefreshScheduler(...).OnlyWhileShown()`; `PlayersPanel` / `ConditionsPanel` synced in place like `GeneralSettingsPanel` |
| P21 | `UI/Hud/DecisionPanel.cs:90` | Rebuilds on every `BattleRoundStarted` with no coalescing. | Scheduler (and S7's builders) |
| P22 | `Shared/Map/MapObjectsView.cs:96-124, 328-372` | Every hot-seat viewer change frees and remakes every caption and re-adds every box one instance at a time (three interop calls each), and also re-dirties all clutter and snaps the whole fog. | Fill one `float[]` per batch and set `MultiMesh.Buffer` once (as `GroundClutterView` does); keep caption nodes and update them |
| P23 | `Shared/Map/SelectionView.cs:136-143, 352-376` | `ShowBrush` / `ShowMove` run on every mouse motion; each frees its children and makes a new mesh, material, MultiMesh and node. | One MultiMesh per overlay and one material per colour; rewrite only the buffer |
| P24 | `Shared/Map/AdventureMapView.cs:278`, `PathStrips.cs:152` (checked) | A rebuilt chunk's old `ArrayMesh` is not disposed; it waits for the GC on every height or road stroke (the problem ADR-308 fixed for the town scene). | Dispose the replaced mesh |
| P25 | `Shared/Map/MapSpace.cs:48-77` | `PickTile` scans every corner of the level for its height range on every mouse motion. | Cache the range per level; drop it on `GroundHeightsChanged` |
| P26 | `FogView.cs:125`, `GroundClutterView.cs:96, 218` | Fades allocate and upload the whole mask every frame for every level, hidden ones too; clutter rebuilds hidden levels (`Visible`, not `IsVisibleInTree`) and allocates 16 floats per piece. | Skip hidden levels; reuse buffers |
| P27 | Main thread | Blocking calls in front of the player: `TcpConnection.Connect` (up to 5 s, `Main.Network.cs:192`, checked); `NewGameChoices.Describe` loads and converts every editor map to show its size; `NewGameScreen.ShowPlayers` builds a whole game state per map selected; the autosave writes the full record at each turn start. | Connect on a task and finish in `Poll`; read the size from the map's header; cache previews; write the autosave on a task from a snapshot |
| P28 | `UI/Hud/MinimapWidget.cs:97-107, 216-300` | Each `HeroMoved` rebuilds the whole minimap (coalesced to once a frame, still a full scan per frame during a move); the camera frame is pulled every frame with three array allocations. | Update the cells around `From` / `To`; push the camera frame |
| P29 | `Cursors/AdventureCursors.cs:61, 97`, `Info/InfoSheets.Map.cs:46` | Every hover scans all the player's remembered objects and their cells. | A per-player cell → known-object index in `ObjectMemory` (shared with P3) |

## Structure (SOLID)

**S1. Per-kind knowledge outside `MapObjectKinds`.** A new kind touches 13–20 production files: Cartographer touched 20, SkillSchool
and RefugeeCamp 13–14. The tables are the visit rules, `BrowserCatalog` (93 references to `MapObjectKind.`), `Palette` (44 switch
arms), `TargetValuer.Targets`, `ObjectCheck`, `MapObjectDefinition`'s 20 kind-specific nullable fields (and its 77-line `Validate`),
and for kinds that ask something `DecisionResponder` and `DecisionPanel`. ADR-166 closed the AI, validator, info sheets and inspector
switches by choice, each with a safe default. The AI switch has since grown to complexity 150, so this plan reopens that one (a new
ADR): an `IAiTargetValuer` per kind, with the guard check and army shared. The browser description and palette key could ride on
`MapObjectKinds.Entry`, so Core has one table per kind. The rest stays closed unless touched.

**S2. Owner changes are typed per kind.** `IFlaggable.Owner` has no setter. Every kind sets its owner by hand and publishes its own
event (`TownOwnerChanged`, `MineOwnerChanged`, `DwellingOwnerChanged`, `ProviderOwnerChanged`, `GarrisonOwnerChanged`). The code is in
five services (`GameFlowService.Defeat` has five near-identical loops), and the editor has six more copies that disagree:
`ObjectCheck` reports a missing owner for 3 kinds of 5. `VisibilityService` implements 19 `IEventHandler<>`s. Fix: one
`SetOwner(IFlaggable, PlayerId?)` step and a generic `ObjectOwnerChanged` (keep `TownOwnerChanged` if the town screen needs it).
`VisitMine` / `VisitDwelling` then become one `ClaimOrFight`.

**S3. `GameState` is a god object, and the current player is an ambient context.** 904 lines and 122 members mix catalogs, five
spatial indexes, turn slots and simultaneous-day state, ten pre-start setters each guarded by `if (IsStarted) throw`, id allocation
and the editor's `Reframe`. `Battle`, `PendingDecision` and `Slot` resolve through `CurrentPlayerIndex`, which `TakeTurnOf`,
`PointAtOpenTurn`, `TryOpen` and `TurnService`'s `-1` sentinels rewrite, so the same read answers differently depending on when it
runs. Fix, in steps: extract `TurnSlots` (owned by `SimultaneousDayCoordinator`), a `MapIndex` (with a `MoveObject` mutator, since
`MapObject.Position`'s internal setter can desync the cell and guard indexes today), and a `ScenarioSetup` facade for the pre-start
setters. Then pass the acting turn explicitly (an `ActingTurn` scope) and keep `CurrentPlayerIndex` for turn order only.

**S4. Movement passability is written four times.** `PathFinder.CanStandOn` / `VisitAt`, `ThreatMap.PassesThrough` / `ReachOf`,
`TargetValuer.Explore`'s `Open` / `Teleport` and the cost maps' `Expand`. They already disagree (the bug reported under ThreatMap
above). Fix: one `RouteRules.Passable(hero, tile, mode)` that all four use.

**S5. The battle AI.**
- `Act` is 113 lines with 12 early returns. Make it an ordered list of turn steps (siege engine, warcry, cast, creature cast, shoot,
  melee, gather, break gate, wait, block, advance), each `bool TryX(...)` carrying its own level check.
- The "closest reachable placement" LINQ chain is written 8 times with small differences. Make it one `ClosestPlacement` helper.
- `Outlook` copies `BattleFlow.PlayComputer`'s dispatch. Share one `TakeTurn`.
- Drain, Martyrdom, Split and HealthLimit choose second aims and refuse targets outside the handlers, and
  `SpellEffect.TwoClicks` / `IsHostile` switch on `Kind`. That goes against ADR-219's "`BattleAi` only dispatches". Move these onto
  `ISpellEffectHandler`.
- `SpellEffect` is a flat record of 12 parameters and 34 properties, which is why `SpellEffectReader.Build` has complexity 117. Give
  each kind a typed options record that validates its own words.
- Creature abilities (Breath, MultiHead, Cleave, DoubleStrike, PackHunter, …) are hard-coded in the engine. A modifier registry pays
  off only if more abilities are planned: an owner decision.

**S6. Hand-refreshed caches.** `Hero.Bonus` must be refreshed by hand at 20 call sites after any artifact change (`RefreshArtifacts`).
`Hero.Create` and `ExchangeSide` rely on their callers to do it. A version stamp on `HeroArtifacts` and a lazy `Bonus` remove the
coupling.

**S7. UI god classes and rules in the UI.**
- **God classes:** `NewGameScreen` (1,232 lines, 53 fields), `TemplateEditorPanel` (1,537 with its partial), `AdventureHud` (1,007),
  `TownScreenPanel` (2,350 over five partials), `TownScene3D` (1,042: loading, camera, hover, construction, sky). Split them into
  per-mode builders, for example `RandomMapSetup` / `ScenarioSetup` and a `ZoneInspector`.
- **`DecisionPanel`:** its 156-line switch should become a builder per decision type, with the prompts from core.
- **Rules in the UI:** `ObjectServicePanel` re-derives refusals (`!CanAfford(price) || BackpackFull`) and writes rule values as
  prose ("tiers 1–3 for 150 %"). They belong in core `WhyNot` functions and texts, as `TownRules.CheckSwapHeroes` and
  `MoveOutcomeText` already do.
- **Duplicate screens:** two hero screens and two exchange screens live side by side behind `--hero-screen` (ADR-407); the exchange
  pair has no common interface, so the HUD casts. Retire the old pair when ADR-407's screen is done.
- **LAN polling:** `NewGameScreen.Lan` checks its own controls every 0.25 s by diffing a joined string. The controls' signals should
  raise the change instead.

**S8. The game app's `Main`.** It is 2,280 lines over six partials, with 40 fields. `BeginGame` alone wires the director, focus,
autosave, views, HUD, battle, town, timer, replay and about ten event handlers in 140 lines. The editor already has the better shape:
composers over `EditorParts` (ADR-288). Apply it to the game: World, Hud, Battle, Town and Session composers. `BattleView3D` holds
seat and turn policy (`Commander`, `WaitingFor`, `QuickCombatOf`, which `DecisionPanel` also calls); that belongs in Core, beside
`session.Battles`, with tests.

**S9. Smaller cohesion issues.**
- `TownService` (597 lines) mixes commands, weekly hooks, game-start draws and turn-start appointments. Split out a town-army part
  and a town-calendar part.
- `MapEventService` re-exposes 8 services as a second context beside `ObjectInteractionContext`.
- `PandorasBoxService` re-implements the rewards the map event action handlers already grant, down to the mana cap
  `2 * MaxMana`, which is written in both.
- `QuestSite` skips the visit registry (`HeroMovementService.cs:228`).
- The editor's `EditorContext.Selecting` / `Layers` are nullable back-references set after construction. `SelectionEditor` could
  subscribe to the removal events instead.
- `ReliefSurface`, `ReliefShaper` and `GroundClutter` are rendering-only geometry in Core.Domain. This is low priority: move them
  when a presentation core assembly exists.

## Duplication and smells

- **Copied helpers in services:**
  - "`TrySpend` or throw 'Not enough resources'" (10+ copies). Use `EconomyService.Spend`.
  - `private static void Refuse(...)` (4 copies) and "resolve the pending decision first" (7 copies). Use one guard helper.
  - `new ArmyChanged(hero.Id, hero.Army.Slots.ToList())` published by hand 25 times. Use an `ArmyService` helper.
- **Copied rules in the editor:**
  - The fit check is written five times (`ObjectEditor.CanPlace`, `EntryEditor.Check`, `FragmentEditor.CheckPaste`,
    `MapMover.Check`, `HeroEditor.CanPlace`), and the object limits twice. Use one `PlacementRules.Fits`.
  - Four nearly identical floods over `HashSet<MapPosition>` (`MapConnectivity`, `TournamentCheck` ×2, `ArenaCheck`), plus
    `TerrainEditor.Fill`. Use one `MapFlood` over a `bool[]`.
  - `EditorContext.Object<T>` / `Hero` scan the object list although `FindObject` is a dictionary. This makes Select All and
    `MapMover` (which runs on every pointer move during a drag) O(k·n). Use `FindObject` and `HashSet`s.
- **AI numbers:** 68 numeric literals in `TargetValuer` outside `AiWeights` (`TrainingValue`, `LootValue`, `BoxValue`, prison 2500,
  observatory 600, …). `AdventureAi.cs:314` recomputes "a third of the gold" beside `AiWeights.KeptGoldPart`. The war machine wish
  list is written twice (`TargetValuer.FactoryWants`, `TownManager.BuyWarMachines`). The AI caches use three different staleness
  keys: `CommandLog.Count`, `ChangeStamp` and turn start.
- **Theme:** 31 literal font sizes (`UiFonts.HeadingSize` and `TitleSize` exist), 180 literal minimum sizes that ignore compact mode
  (ADR-250), and hard-coded colours and "dimmed" modulates in about 8 panels.
- **Godot.Shared:**
  - `StrategyCamera` and `EditorCamera` share about 150 identical lines.
  - 24 hand-written `context.X += …; TreeExiting += () => context.X -= …` blocks for `MapViewContext`'s C# events. Unlike
    `SubscribeWhileInTree`, they do not subscribe again when the node re-enters the tree.
  - `HeroView` subscribes to `HeroMoved` twice.
- **Parameter lists:** `Hero.Create` (23), `GameState` constructor (13), `Town` constructor (12), `ConnectionPlacer.CutPassages`
  (12), `SettlementPlacer.Find` (11).
- **Apps:** `EditorMapsFolder` is declared twice. The new game seed is drawn in three places. The editor's Alt+Enter loads the
  settings file three times.
- **Sim:** the hand-written usage text has fallen behind the commands (`export` is missing). Generate it from `SimCommand.All`.

## Network robustness (besides B4)

- The listener starts two threads per accepted socket before `AdmitNew` runs, and nothing caps `_accepted`. A connection flood costs
  two threads each. Cap the pending links in the listener, or use one async loop per link (`Connections.cs:54, 267`).
- One message type list serves both directions, so the host reads host-only messages (`JoinAccepted` with a map, `RecordSent`) from
  clients before closing the link. Give client-to-host messages their own list (`NetMessages.cs:190`).
- The client catches four exception types. A malformed update throws `InvalidCast` or `NullReference` from the codec's casts out of
  the frame. Throw `InvalidDataException` on shape mismatches (`GameClient.cs:229`).
- `LanAnnouncer` answers any 12-byte probe with a larger reply; the browser's answer queue and strings are unbounded. Cap them and
  ignore non-private sources (`LanDiscovery.cs:103, 209`).
- `ConnectAsync(...).Wait(timeout)` leaves an unobserved task on timeout (`Connections.cs:95`; P27 moves it off the main thread).

## Plan

The order follows the previous plan's, which worked: fix the bugs, measure, take the cheap wins that change no digest, then the
algorithms, then the structure. Each step ships alone behind the tests. Effort is for one person.

### Phase 0: bugs and a baseline (2–3 days)
- [x] B1 garrison hero on defeat, B2 hero type undo, B5 atomic writes: each with its failing test first.
  - Done (ADR-431). B5 also covers the ranking, game records and the editors' session marker (a crash while writing the marker, the file
    that tells a crash, left half of it); a test fails on any `File.WriteAll*` in the core.
- [x] B3 retaliation estimate on `Retaliation.*`, with a test against the engine. It changes AI choices: run the 18-game sim A/B of
      the previous plan and `sim battle` win rates.
  - Done (ADR-431). The A/B found a second fix needed: with the true estimate a unit waited for an own shooter's free hit on a blinded
    stack, and the shot woke it (Shadow Mistresses with Dark Raiders against Pikemen and Monks: 74.8 % won, then 32 %). A blinded target
    is now never waited on. After both: 17 of the 18 games end as before (the 18th won by the same team on the same day), `sim battle` win
    rates as before on four matchups (400 runs each), within 2 battles of 400 with `--spells`.
- [x] B4 host input: the name cleaned, messages validated, one exception boundary per peer; `NetLimitsTests`-style tests for a null
      name and a null command.
  - Done (ADR-432). The messages are checked as they are read (nullable annotations and required fields respected), so neither reaches
    the host; the boundary closes the one link a failure comes from.
- [x] Confirm the *reported* list above with a test each; fix the ones that fail.
  - Done (ADR-432). Confirmed and fixed: `UndoHistory.Undo`, `ObjectCheck`, `EntryEditor.Made` (reachable only through an entry whose
    definition is not of its placement's kind), the altar's events (`ArtifactService.Remove` now publishes the loss for every caller), the
    garrison's and the town's flag in the editor, the Players tab, `ThreatMap` (border posts, Quest Gates and a stale reach: the AI plays
    differently; the 18 A/B games end with the same winners on the same days). Confirmed and left: the event bus (fail fast, by design) and
    `MapObjectsView.Caption` (needs the memory to keep what the caption shows: Phase 3). Not confirmed: `ConditionsPanel` keeps its controls.
- [x] **Baseline on a dense map.** Recorded below ([Baseline](#baseline-2026-11-29)); the game's frame time with hot-seat switching by
      `perf-game.ps1` (ADR-472). Original item: The last baselines (refactoring plan, Phase 0) predate map density. Record `sim game --profile`
      on a generated 144² two-level map at `MapGenerator.Version` 21 (several templates, 28 days), `sim generate` times for 256²×2
      (target < 5 s), editor dab and validation times on a generated 256² map, and the game's F3 `BudgetOverlay` frame time on a dense
      map with hot-seat switching. Add counters where the plan needs them: `TargetValuer` candidates, memory refreshes, caravan
      searches.

#### Baseline (2026-11-29)
Release build, this laptop (NVIDIA RTX 500 Ada), `MapGenerator.Version` 21, after ADR-432. Times vary by about 10 % between runs; the counts
are the same on every run of a seed.

`sim game --template T --size 144 --days 28 --seed 1 --profile` (the adventure AI plays every slot; generation not included):

| Map | Turns | ms a turn (median) | Path searches / cost maps | Tiles each | Paths | Battle estimates (asked / played) | Estimates | Target lists (targets each) | Memory refreshes | Caravan searches |
|---|---|---|---|---|---|---|---|---|---|---|
| ffa-8 144² ×2 | 224 | 46.8 (25.8) | 770 / 770 | 632 | 21 % | 2,684 / 245 | 36 % | 770 (37) | 1,265 | 726 |
| deep-roots 144² ×2 | 112 | 56.3 (42.5) | 382 / 382 | 622 | 28 % | 2,044 / 87 | 31 % | 382 (34) | 332 | 198 |
| ffa-8 144² ×2, dense obstacles | 224 | 48.7 (31.1) | 747 / 747 | 316 | 8 % | 3,850 / 370 | 35 % | 747 (38) | 1,713 | 554 |

About 40 % of a turn is neither path searches nor battle estimates: the target lists, the threat map and the town manager, which the new
counters (`WorkCounters`) now count but do not time. The same ffa-8 game at the commit before ADR-432 ends with the same digest at 50.7 ms a
turn, so the threat map's new checks cost nothing that shows.

`sim generate T --size 256 --seed S` (two levels): ffa-8 12.9, 15.0 and 26.4 s (seed 1 needed a second attempt), deep-roots 22.7, 23.2 and
25.1 s: about 13 s an attempt for ffa-8, 23 s for deep-roots, against the 5 s target. A dense 144² ffa-8 takes 11.0 s.

`perf-editor.ps1` on the 256² ffa-8 map of seed 1 (16,508 objects, 11,773 of them scenery, 75,700 clutter pieces; two runs): opening 2.90 s
(budget 3 s), painting 66–73 fps (mean 13.6–15.1 ms, p95 27.6–34.2 ms, worst 52–79 ms), validation 24–34 ms on the main thread and
127–133 ms on a task, every budget met. The dense 192² map misses the opening budget (3.3 s, measured the same day with the dead-tree
models, ADR-429).

`perf-game.ps1` (added 2026-12-03, ADR-472) on the same 256² ffa-8 map, eight hot-seat people (16,508 objects, 42,434 clutter pieces):
starting 5.2–5.6 s (budget 7 s), idle about 120 fps and panning about 125 fps (budget 60), a hot-seat switch 156–197 ms on average and
318–406 ms at worst (budget 500 ms; the first switch carries the warm-up). A switch is the viewer change (10–50 ms), selecting and
focusing the hero (2–67 ms), the autosave's snapshot (15–63 ms: digest, record and JSON about 10, 9 and 7 ms, with collections) and the
rules. On day 1 no two people know the same objects, so every switch draws its objects again. The dense 192² map: starting 4.9–5.3 s,
about 130 and 125 fps, switches 158–165 ms on average and 333–341 ms at worst. Every budget met.

### Phase 1: cheap wins, no digest change (about 1 week)
Every item keeps the digests, the sim self-test and the generated-map hashes; check them after each.
- [x] **AI:** P1 without the registry (walk `ObjectsOf<T>` for the kinds with value, guard list once, top-K), P2, P6, P7, and the 68
      literals into `AiWeights` at their current values (no behaviour change).
  - Done (ADR-436). The value judgments became 37 weights; the loot rules' chances and averages and the formulas' shapes stay inline.
    `Explore` still asks the threat map once where it first did, as the enemies' reach is worked out at the first question of a turn.
- [x] **Turn:** P4 caravan reach, P5 town lines.
  - Done (ADR-436). A caravan already on its way keeps its unbounded route search (a bound would be a rule change). Caravan searches on
    the baseline game 726 → 576; the turn time does not show it (about three searches a turn).
- [x] **Battle:** P8 creature flags, P10 cover and placements, P11 the controlling side.
  - Done (ADR-436). Capabilities as bits (at most five a creature, so no value array or sets); no unit index (tests and rules change the
    unit list directly). Spell-heavy battles 10–15 % faster. Caching `ApproachSteps` stays in Phase 2.
- [x] **Generation:** P12 zone tiles once. The hashes must stay; if they change, the cause is a draw order and the change is wrong.
  - Done (ADR-436). Fillable ground is also updated pile by pile. Every generated map byte-identical; a 256² ffa-8 25–40 % faster
    (about 11 → 8 s), still above the 5 s target (P13, P14 in Phase 2).
- [x] **UI:** P18 hero list and HUD on a scheduler, P20 editor panels `OnlyWhileShown` and `PlayersPanel` in place, P21.
  - Done (ADR-438). The hero list and the HUD share one event set on a scheduler; the list keeps its entries by hero. Seven editor tabs
    wait while hidden (History and the inspector too); `PlayersPanel` keeps its rows, `ConditionsPanel` rebuilds only on a change. The
    question card refreshes once a frame. Fairness, Problems, Overlays and the minimap already coalesced and stay as they are.
- [x] **Godot:** P23 selection overlays, P24 dispose chunk meshes, P25 pick range, P26 hidden levels, `HeroView`'s double
      subscription, a `WhileInTree(add, remove)` helper for the 24 C# event blocks.
  - Done (ADR-439). The overlays upload through `RenderingServer.MultimeshSetBuffer`; a hidden level's first clutter build stays at Bind
    (the editor's piece count and build time). `OverlaysPanel` keeps its own subscription (it moves to a new context), as do the apps'
    two that live as long as the app.
- [x] **Editor:** `FindObject` in `EditorContext`, `HashSet`s in `MapMover` and `Select All`.
  - Done (ADR-438). Also the selection's event names in a set and a move's object indexes in one pass. On a 252² map with 6,889 chests
    selected: Select All 1.1–1.6 s → 0.1 s, a drop about 1 s → 0.3 s. `GameState.RemoveObject`'s scan per moved object stays (once a drop).
- [x] Checked with the smoke scenarios that cover the touched views (`game-town-open`, editor tools and heights, battle, hero list).
  - Done: 13 scenarios' frames against the commit before differ only by the frames' rim shimmer and the pickups' new models; 17 more
    (question cards, replay play-on, selection, move and paste, resize, layers, minimap, settings, texts) run clean.

### Phase 2: algorithms (1–2 weeks)
- [x] **Object memory:** P3 per-object refresh and the gone set, plus a per-player cell index that P29 (cursor, info sheet) and the
      captions share. Memory is not in the digest; the existing "full refresh finds nothing the step missed" tests guard it.
  - Done (ADR-440). Full refreshes only at the start and for an area shown for good (481 → 1 in a fogged 45-day ffa-4). The captions
    keep the map view's own index (the editor has no viewer). A new test checks memory after every turn of three AI games.
- [x] **Battle AI look-ahead:** P9, with `ApproachSteps` cached like reach. Sim A/B if any choice moves.
  - Done (ADR-440). No choice moved. Searches are kept by their whole key and shared with the look-ahead's copies; that was the cost
    (5.3 of 9.5 s), not the hero with nothing to cast (about 10 ms), so that memo was left out. Spell battles 27–39 % faster.
- [x] **Generator:** P13 flags grid, P14 distance field and scenery buckets. If the maps change, bump `MapGenerator.Version` and
      re-pin the hashes (ADR-174), and run the 600-seed fairness check.
  - Done (ADR-440). Maps byte-identical, so no version bump or fairness run. The distance field was not needed (the per-mouth search
    runs at most 17 times a map); the treasure stage's per-pile rescans were the cost and are now incremental. A 256² ffa-8's stages
    about 3.6–4.2 s; what is left: settlements, fairness, `ZonePaths.Lay`, roads, mirrored zones' copy (0.2–0.6 s each), and the JIT.
- [x] **Network:** P15 dirty sets, P16 codec caches (`LanGameTests` and the codec round trips cover it), P17 one-pass record load.
  - Done (ADR-440). A test compares every update with a feed that looks at everything; heroes share the move count, so a move still
    re-sends every shown hero (a protocol change would be needed to avoid it). Feed polls 2–3.3×, codec about 2×, a 6 MB record
    164 → 108 ms.
- [x] **Godot:** P22 buffer fill on viewer change, P19 town screen windows as sections, P28 minimap cells, P27 nothing blocking on
      the main thread (connect, map list, previews, autosave).
  - Done (ADR-440). A move elsewhere no longer rebuilds the town screen; a minimap step 4.4 → 0.04 ms; a viewer change 1–20 → 1 ms;
    connecting 2 s → 5 ms on the frame, a map's size 135–257 → 10–62 ms, the autosave 121–232 → 39–71 ms (its serialising stays on
    the frame). The fog still redoes every tile on a viewer change (it can differ anywhere).

### Phase 3: correctness and structure that change rules or events (1–2 weeks; an ADR each)
- [x] S2 owner changes: one step and one event. Fixes the garrison flag view and the editor's owner copies and check.
  - Done (ADR-442). `TownOwnerChanged` went too (its listeners filter on the kind); the editor checks a missing owner for all five kinds.
    Open: a garrison changing hands reveals nothing around it, unlike the other kinds ([MAP-38](../../memory-bank/open-questions.md#map-38)).
- [x] S4 one passability rule. It changes the AI's threat reach: sim A/B.
  - Done (ADR-443). Routes as before; the threat map now passes own garrisons and gates and reaches monsters, the explorer no longer sees
    hidden heroes. 13 of 24 A/B digests changed, 2 endings (a win 3 days earlier, a win that became unfinished); fewer heroes lost.
- [x] `ArtifactService.Remove` publishes one common event set; `HeroSection` listens to it.
  - Done (ADR-444) for every path that changes a hero's artifacts; the hero screen, HUD, hero list, exchange screens, spell book and town
    growth listen to `HeroArtifactsChanged` only.
- [x] S6 `Hero.Bonus` lazy behind a version stamp.
  - Done (ADR-445). `RefreshArtifacts` and its 24 calls are gone; the hero reaches the catalogs through the game that took it in.
- [x] `EventBus` failure policy (keep dispatching and aggregate, or log what was dropped); `UndoHistory` moves its position only after
      success.
  - Done (ADR-446): keep dispatching and aggregate. A view failing on an undo step's events still leaves history and map apart.
- [x] Network: per-direction message lists, the listener cap, the client's shape errors, discovery caps.
  - Done (ADR-447). No wire change. Discovery answers private networks only (a LAN on public addresses types the address).
- [x] Duplication: `EconomyService.Spend`, the guard helper, the `ArmyChanged` helper, `PlacementRules.Fits`, `MapFlood`,
      `PandorasBoxService` on the reward handlers.
  - Done (ADR-448). `SceneryTurner.Check` and the hand-built `GarrisonChanged` events are left (not on the list).

### Phase 4: large classes (ongoing, one per PR)
- [x] **S1 AI target valuers per kind** (reopens part of ADR-166's closing choice; a new ADR). `TargetValuer.Targets` goes from
      complexity 150 to a loop. Same digests expected; prove it with the traces.
  - Done (ADR-449). `ListTargets` 143 → 8 (CA1502's count). The traces (`sim game --targets`) of 30 games are byte-identical with main's.
- [x] **S5 battle AI:** `Act` as steps, `ClosestPlacement`, a shared `TakeTurn`, second-aim and hostility facts on the handlers,
      typed options per spell kind (`SpellEffectReader.Build` from 117 to a reader per kind).
  - Done (ADR-450). `Act` 37 → 4, `Build` 117 → 26. The flat `SpellEffect` properties stay as getters over the options; moving the
    handlers onto the typed records is left for when a handler is touched.
- [x] **S3 `GameState`:** `TurnSlots`, then `MapIndex` with `MoveObject`, then `ScenarioSetup`, then the explicit acting turn. The
      riskiest item; its own sequence of PRs, digest-checked at each.
  - Done (ADR-451), four steps, the golden set identical after each. `GameState` 944 → 603 lines, 151 → 124 members, 20 → 9 fields. The
    public reads stay as forwards to the parts; the acting turn is a scope.
- [x] **S8 the game app:** composers, and `BattleView3D`'s seat policy into Core with tests.
  - Done (ADR-452). `Main` 2,239 → 235 lines over 13 composers and `GameParts`; `BattleSeats` in Core.
- [x] **S7 UI:** `DecisionPanel` builders with core prompts, `ObjectServicePanel` refusals and texts from core, `NewGameScreen`,
      `TemplateEditorPanel`, `AdventureHud`, `TownScene3D` split; retire the old hero and exchange screens once ADR-407 is done;
      `NewGameScreen.Lan` on signals; one camera base.
  - Done (ADR-453 to ADR-456) but retiring the old hero and exchange screens: ADR-407's steps 5 and 6 are still open (a roadmap item).
    P18 and P21 were already done by ADR-438.
- [x] **S9** as those areas are touched.
  - Done (ADR-457): `TownService` in three, map events on the object context, quest sites through the visit rules, the editor's
    selection hears removals. `ReliefSurface` and its kin stay in Core.Domain.

### Phase 5: lower priority
- [x] Theme tokens for font sizes, minimum sizes and dimmed colours.
  - Done (ADR-459): `UiFonts`' scale, `UiSizes` (the editor's scale one number), the dims in `UiTheme`; `ThemeTokenTests` keeps literals
    out. Which near values to unify, and whether the editor's sizes follow its smaller font, was UI-4 (answered, ADR-470).
- [x] `Hero.Create` and the `GameState` constructor on a setup record.
  - Done (ADR-467): `HeroSetup` (23 → 7 parameters); `GameState` takes one `ContentCatalogs` (13 → 6).
- [x] `GroundCheck` grouping a river through mountains into one issue; undo history capped by bytes as well as steps.
  - Done (ADR-467): one warning a stretch of touching tiles; 128 MiB as the steps tell (`IEditorCommand.Bytes`), the newest step kept.
- [x] The Sim's usage text from its command table.
  - Done (ADR-467): `SimCommand.Usage`, each command's synopsis from its options and a one-line summary.
- [x] Skills, roster heroes and town types as typed ids, and `InfoSheets` as structured lines (already in the roadmap's Code health).
  - Typed ids done (ADR-468): `SkillId`, `HeroTypeId`, `TownTypeId`. `InfoSheets` moved to after 1.0 with localisation (ADR-471).

### A guardrail so it does not grow back
The two earlier reviews broke god classes up, and new ones grew in ten days of feature work. A ratchet keeps the gains:
- Turn on CA1502 (excessive complexity) for the core and Godot projects with a `CodeMetricsConfig.txt` threshold of 40, the existing
  offenders suppressed by name. Lower the threshold as Phase 4 removes them.
- A test like `ArchitectureTests` that fails when a panel subscribes to `HeroMoved` without a `RefreshScheduler`, or when a new
  `case MapObjectKind.` appears outside the registered tables.
- Done (ADR-469): CA1502 at 40 as an error for every project under `src/`, `GameStateDigest.Describe` suppressed by name; both tests in
  `ArchitectureTests`; the dwelling, marketplace and object service panels moved onto a `RefreshScheduler`.
- Lowered to 30 (ADR-472): 14 methods between 30 and 40 suppressed by name, each split when it is next changed and then taken off the list.

## What to watch
- **Digests and hashes.** Phases 1–2 must not change random draws or tie-breaks. Run the replay, digest and generated-map pin tests
  after each item. A changed generator hash means a version bump, never a re-pin alone.
- **AI behaviour.** B3, S4 and anything in the battle AI need the sim A/B (the 18 games of the previous plan) and `sim battle` win
  rates, not only green tests.
- **Godot.** UI and view changes need the smoke scenarios. The previous plans' "not checked in Godot yet" notes took a separate pass
  to close.
- **Phase 2's review (ADR-440).** No high- or medium-severity break; three stale displays were fixed and smoke-checked (a tile two
  remembered objects share after a hot-seat switch, the town's growth with the Legion pieces, the minimap's camera frame after a town
  or battle scene). A hot-seat switch keeping the objects both players know alike (`MapObjectsView`, by `KnownObject` equality) was
  run later (`game-hot-seat-shared`, ADR-472): every switch keeps the shared objects and draws at most one again.
- **Phase 3's review (ADR-442 to ADR-448).** No high-severity break. Fixed: with the bus going on past a failure, several views failing
  on one event came out as one `AggregateException` that the LAN client's and the replay viewer's typed catches missed (another bus's
  failures now count one by one, and both treat several alike failures as one); a dwelling's edit published its change before setting its
  owner; the undo history's docs promised more than a view's failure allows. Left, by choice: a view that throws on an undo step's events
  leaves the history one step off the map (ADR-446); discovery ignores overlays such as 100.64/10 and LANs on public addresses (ADR-447);
  the threat map's `Full` view reads gate exits and garrison owners under the AI's fog, and its reach goes stale when a garrison changes
  hands mid-turn (ADR-443); a LAN client works a hero's bonus out from its own artifact data (ADR-445); a malformed hero whose keys match
  no field reads as an empty hero (well-formed nulls are not checked, ADR-447). Smoke: 37 scenarios against the commit before differ only
  by rim shimmer, hover text and tooltips, animation timing, the seed field and the export path; `game-info-windows`, `game-hero-screen`
  and `game-dwelling-caravan` fail on both sides (their scripts no longer find buttons; `game-info-windows` since before Phase 2; all
  fixed, ADR-472). A LAN game in Godot was run later (ADR-472): a client found the host by discovery, joined, opened its hero screen and
  saved through the host, and both ended their turns.
- **Phase 4's review (ADR-449, ADR-450).** No high- or medium-severity break: every target valuer matches its old switch arm (the War
  Machine Factory, Skill School and Quest Guard too, which no traced game reached), the turn steps, `ClosestPlacement`, `TakeTurn` and the
  handler facts match the old code, and every shipped spell crosses the LAN codec unchanged. Fixed: the sim's target trace is cleared
  even when a game throws, and the valuers' table cites ADR-449. Left: a spell kind no spell has throws in the facts (ADR-450).
- **Phase 4's review (ADR-451 to ADR-457).** No high- or medium-severity break. On the merged branch: the full suite, the golden set, and
  a trace of every turn read (current player, slot, battle, question, shown turn, open turns, each player's view, the replay's person,
  digests 1–3) at every event of three simultaneous-day games (two battles at once with a watched turn, a hand-over mid-battle, a
  conflict played on turn by turn), byte-identical with main's. The composers subscribe the same handlers in the same order and number.
  Fixed: the template inspector's `Show` hid Godot's `CanvasItem.Show` (now `Rebuild`); the hill fort's price reads `CostPercent`, which
  only its text read. Left: an app that subscribed to the lobby's change a frame after binding the screen would miss the first send;
  the LAN client's mirror copies an object's place past the map index (safe while no rule moves an object in a game); a command run
  from another command's event handler would act in its own turn. F5 / F9 and the saved-game screen are now run by `game-save-load`
  (ADR-472), which found a stale message in the game menu and a LAN client's save list not refreshing.
- **Test time.** The suite takes 3 min 49 s for 3,815 tests. Time the slowest tests once; the generated-map and AI-game tests are the
  likely bulk. Timed (ADR-472): 4,147 tests in about 100 s of wall time and 1,050–1,090 s summed, so the run is bound by the processor's
  cores. Generation is 57 % of it, the domain 27 % and the network 8 %; the slowest single tests take 30–42 s (the dense obstacle filler,
  the generator pin, rivers, Pandora's box, the player view feed). The generator pin now makes its maps side by side (21 → 12 s alone).

## Left as it is, by choice
- `GameStateDigest.Describe` (complexity 49, 153 lines): versioned and append-only on purpose.
- `BattleNarrator.Line`, `MapEventEvaluator.Read`: one arm per event or operator, flat and tested.
- The scenario builders (`EmberMarchScenario.Create`, `DemoScenario.Create`): content written as code.
- `IconPlaces` (453 lines): a generated table.
- `AutoInput` in Godot.Shared: test tooling, kept beside the views it drives.
- The battle unit occupancy grid: skipped by measurement in the previous plan.
