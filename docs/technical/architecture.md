# Architecture

## 1. Goals
- **Game logic is engine-independent**: rules run and are tested without Godot (headless sim, AI, tools).
- **Three front-ends, one core**: the 3D game, the map editor and the 2D harness drive the same core services.
- **Event-driven presentation**: core publishes facts on a custom bus ([event-system.md](event-system.md)); views
  subscribe and render, never poll. A view may spread one build of its own over frames (`PictureWarmup`, the editor's hidden levels):
  that is work it was handed, not a look for changes. On large editor maps, opening and per-level background work is visible-area-first
  and resumable (ADR-670).

## 2. Tiers

```
Tier 3 · Apps (Godot projects)       EternalWars.Game (3D, Forward+), EternalWars.MapEditor (3D, Forward+),
                                     EternalWars.Harness2D (2D debug, Compatibility)
Tier 2 · Godot libraries             EternalWars.Godot.UI      HUD, panels, editor and setup screens, debug overlays
         (GodotSharp)                EternalWars.Godot.Shared  map/hero/battle views, cameras, input, event glue, GameContent
                                     EternalWars.Godot.Assets  models, textures, shaders, prefabs (no code, no csproj)
Tier 1 · Core (plain .NET 10)        EternalWars.Core.Network     LAN games: messages, TCP links, discovery, lobby, host and client, each player's view, chat, pause, saves, simultaneous days (ADR-192 to ADR-197)
                                     EternalWars.Core.Data        file formats: maps, saves/replays, settings, templates
                                     EternalWars.Core.Generation  random maps: template model, validator, generator stages
                                     EternalWars.Core.Domain      model + rules, commands, events, AI, editing
                                     EternalWars.Core.Events      pub/sub primitives
tests/EternalWars.Core.Tests   xUnit v3, covers Tier 1
tools/EternalWars.Tools.Sim    headless console app over Tier 1 (see development.md)
tools/EternalWars.Tools.Maps   composes the shipped map files from recipes, over Tier 1 (see map-composing.md)
```

### Dependency rules

| From \ To | Core.Events | Core.Domain | Core.Generation | Core.Data | Core.Network | Godot.Shared | Godot.UI |
|---|---|---|---|---|---|---|---|
| Core.Domain | ✓ | — | ✗ | ✗ | ✗ | ✗ | ✗ |
| Core.Generation | ✓ | ✓ | — | ✗ | ✗ | ✗ | ✗ |
| Core.Data | ✓ | ✓ | ✓ (template format) | — | ✗ | ✗ | ✗ |
| Core.Network | ✓ | ✓ | ✓ | ✓ (records, commands) | — | ✗ | ✗ |
| Godot.Shared | ✓ | ✓ | (avoid) | (avoid) | ✗ | — | ✗ |
| Godot.UI | ✓ | ✓ | ✓ (template editor) | (avoid) | ✗ | ✓ | — |
| Apps | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ |

Core.Events depends on nothing; apps never reference each other. Enforced by `Directory.Build.targets` (build fails if a
`src/Core` project uses `Godot.NET.Sdk` or references `GodotSharp` or a `*Godot*` project) and by `ArchitectureTests` (every project's
references against this table); `Directory.Build.props` sets `TreatWarningsAsErrors` for every project.

### Guardrails against regrowth (ADR-469, ADR-521)
- **Complexity**: every project under `src/` runs CA1502 as an error with the threshold in `CodeMetricsConfig.txt` (30, ADR-472), through
  `complexity.globalconfig`. A method above it is split; the ones that stay are suppressed by name, with why, in the project's
  `ComplexitySuppressions.cs`: the 14 that were above 30 when the threshold came down from 40, each split when it is next changed and then
  taken off the list. The threshold only goes down.
- **Kind switches**: only the files in `ArchitectureTests.KindTables` (each a table with an arm per kind: the editor's browser catalog and
  layers, the map's colours and placeholder shapes, the generator's density count) may `switch` on `MapObjectKind`. A kind's behaviour goes on
  its object class or in a table registered by kind.
- **Refresh on a burst**: a view refreshes on `HeroMoved`, `UndoHistoryChanged`, `TemplateChanged`, `TurnStarted` or `ResourcesChanged`
  through a `RefreshScheduler` (`.On<T>`, once at the end of the frame), never by calling a `Refresh…` or `Rebuild…` method from its
  handler (`UiSourceScanTests`, with the few that may listed; ADR-546). The same class holds the UI tier's other scans
  ([development.md](development.md#guardrails)).
- **Size**: a file under `src/` holds at most 800 lines and a partial class 1,500 over its files (`SizeRatchetTests`). The ones above are
  listed in the test, each with the size it may not pass; one that shrinks has its allowance lowered, one under the limit leaves the
  list. The count of complexity suppressions is pinned there too and only goes down, with the threshold, and CA1502 is named nowhere
  but in the suppression files.
- **Banned APIs**: the core's build refuses (RS0030) the console and files written in place in every core project, and `System.Random`,
  the system's random numbers, the clocks (`Stopwatch` too) and new GUIDs in Core.Domain and Core.Generation
  (`BannedSymbols.Core.txt`, `BannedSymbols.Rules.txt`), so the rules and the generator stay a function of the seed and the commands
  (ADR-036). They time their own work for a profile through `WorkClock`, the one place the clock is read; the files that may switch
  the error off are listed in `SizeRatchetTests` (`WorkClock`, `DemoScenario`).
- **The guard**: the tests that check a written rule carry `[Trait("Category", "Guard")]`; `tools/guard.sh` builds and runs them in
  about a minute, and Claude Code runs it after an agent's every edit of a source or build file
  ([development.md](development.md#guardrails)).

## 3. Runtime composition

```
Player input ──► App (Main.cs) ──session.Execute(cmd)──► GameSession (Core.Domain)
                                                           │ services validate, mutate GameState, publish
Godot views ◄──subscribe── session.Events (EventBus) ◄─────┘
```

Front-ends read through `GameSession.Queries` and submit commands through `Execute`. Starting a game freezes its map.

- **`GameSession`**: composition root of a running game: one `GameState`, one `IEventBus`, the services
  (`TurnService`, `HeroMovementService` + `PathFinder`, the map object services, `EconomyService`,
  `VisibilityService`, `ArmyService`, `ProgressionService`, `ArtifactService`, `BattleService`, `GuardService`,
  `TownService` (the town's commands), `TownArmyService` (recruit, upgrade, transform, move stacks), `TownCalendar` (game-start
  dwellings and guild draws, plague, weekly growth, turn-start appointments), `TownVisitService`, `CaravanService`,
  `AdventureMagicService`, `GameFlowService`). The map object services and `MapEventService` (its handlers as
  `MapEventActionContext.Objects`) share one `ObjectInteractionContext` (state, publisher, economy and the common steps: `Ask`, `RemoveFromMap`, `TryCollect`,
  `GiveResources`, `HeroAt<T>`): `MapObjectInteractionService` (visits via `VisitRules`, the reward objects' rules in
  `MapObjectRewardVisits`; hero meetings), `ObjectDecisionService` (the answers to the decisions visits open),
  `ObjectShopService` (what a hero does at an object from its panel: recruit, buy, upgrade, hire, sacrifice, lessons,
  garrison troops; why it refuses in `ObjectShopRules`, which the panel shares, and the panel's words in `ObjectShopText`),
  `ObjectLifecycleService` (game-start rolls and prisoners, the weekly refugees / merchant stock),
  `GrailService` (burying the Grail, obelisk visits, digging; the rules in `GrailRules`) and `PandorasBoxService` (opening a box,
  after a yes or a won guard battle). `TownVisitService` is every hero's arrival in a town (governor, Grail building, unique
  buildings' bonuses, guild spells, mana after a night) and every capture; the movement, decision, battle, map event and
  adventure-magic services all go through it. `TownConstruction` raises a building or dwelling level for both the day's build and
  a map event's free build (a guild, war lodge, school or unique building lets the town's heroes take it at once). A hero joining a
  player (town or map tavern, prison, map event) goes through `HeroRecruitment`; an artifact taken away (Grail building, altar, map
  event) through `ArtifactService.Remove`. Game start: `PlaceholderService` draws the placeholders, then the Grail, the
  prisoners, the objects' rolls and the guild spells (`TownCalendar.DrawGuilds`) are drawn in that order.
- **`*Rules` classes are pure**: static `*Rules` classes hold constants and queries (checks, costs, odds, offers) and never
  change the state or publish; the changes they lead to belong to a service. `RulesPurityTests` fails on a `*Rules` method that
  takes an `IEventPublisher` or returns nothing.
- **Commands only** (ADR-036): front-ends, AI, tools and tests change the game with `session.Execute(GameCommand)`;
  service mutators are `internal`. Accepted commands go to `session.CommandLog`; map + seed + log replay the game
  (`GameReplay`).
- **Executing a command**: `Execute` authorizes it, then hands it to its handler (`CommandHandlers`, one
  `ICommandHandler<T>` per concrete command type; adding a second throws). Authorization: an `IBattleCommand` needs a running
  battle, whoever's turn it is (the battle checks the side; on a simultaneous day one the player fights); `SetAutoCombatCommand` is allowed any time; everything else only in
  the player's turn, and an `IHeroCommand` only for an own hero on the map (`Hero`; `MoveStackCommand` maps it to `FromHero` and
  also needs its `ToHero` on the map). Other commands that name a hero (artifacts, governors) leave that check to their service.
- **Adding a command**: a `sealed record … : GameCommand(Player)` in `Commands/GameCommands.cs`, marked `IBattleCommand` or
  `IHeroCommand` when it is one; one line in the area's registration (`AdventureCommandHandlers`, `ObjectCommandHandlers`,
  `TownCommandHandlers`, `ArtifactCommandHandlers`, `BattleCommandHandlers`): `handlers.Add<T>(c => service.Method(...))`, or
  `AddWithOutcome<T>` when the result goes back in `CommandResult.Outcome`; and its replay name in `GameRecordSerializer.CommandTypes`
  (Core.Data). `CommandHandlerTests` fails for a command without a handler, `RecordCommandTypesTests` for one without a replay name (or a name used twice).
- **Turns**: `TurnService` moves the calendar (players, days, weeks; on a simultaneous day every person's turn at once, ADR-197 (the first week, or a tournament's every day before its battle, ADR-366), whose open
  turns, ended turns, conflict watch and start in the command log are `SimultaneousDayCoordinator`'s alone, ADR-217), publishes `GameStarted` / `DayStarted` / `WeekStarted` /
  `WeekEventAnnounced` / `TurnStarted` / `TurnEnded` and rolls the week's events. **Turn slots** (ADR-366): a battle, a question and the
  map events' runs are a `TurnSlot`'s; a day played turn by turn has one, shared, and on a simultaneous day each open turn has its own, so
  `GameState.Battle` / `PendingDecision` / `DecisionPlayer` and `MapEventState`'s runs are the slot of the acting turn (ADR-451): on a
  simultaneous day the open turn a command, a turn's start or the day's end runs in (an `ActingTurn` scope,
  `SimultaneousDayCoordinator.TurnOf`: a command's player's, a battle command's the turn whose battle its player fights), else the turn
  the game shows (`TurnSlots.Shown`); `CurrentPlayerIndex` is the turn order only. The slots, open turns and who is done today are
  `TurnSlots`, which only the coordinator and its watch change. `OpenBattles`, `BattleOf` and
  `DecisionFor` read across the slots; a slot left with something open when its turn closes (a conflict, the computer taking over) waits
  for its person's turn, then goes (of two battles against one foe, the conflict's, the later person's goes unfought). A battle between two
  people's armies is a conflict (`SimultaneousDayWatch.BattleStarted`), so a person fights only in their own turn's slot. Settlement runs in the acting or host slot. Between commands the display defaults to the host's turn (`TurnSlots.HostTurn`) unless a view watches
  another (`GameSession.Watch`, the replay viewer); `GameSession.InShownTurn` tells views whether the battle and question events coming
  in are the shown turn's. The rest of the calendar:
  everything else happens in the `ITurnPhaseParticipant`s the session gives it, called hook by hook (`SetUpGame`, `StockFirstWeek`, `StartDay`, `StartWeek`,
  `ApplyWeekEvent`, `StockWeek`, `OpenDay`, `PrepareTurn`, `OpenTurn`) in list order: map events, progression, movement, mana
  (`ManaRestoration`), towns, caravans, economy, guards, map objects. The order fixes the events and the random draws, so it is
  part of the rules. The deciding battle's day of an arena or a tournament replaces the day (`DecidingBattleService.StartBattle`).
- **Core subscriptions**: services that react to events list them in their own `SubscribeTo(IEventSubscriber)`
  (`VisibilityService`, `MapEventService`, `AdventureMagicService`); the session calls them, visibility first, before any view
  subscribes.
- **Services** validate, mutate `GameState`, then publish past-tense events. They depend on `IEventPublisher` only.
  `BattleEngine` returns a nullable reason for actions such as casting. Null means success. At the command boundary,
  `BattleCommandHandler` passes that result to `CommandGuard.Refuse`, which throws for a non-null reason.
  A rule refuses a command by throwing `CommandRefusedException` with its reason as a `KeyedLine` (ADR-756; an unknown id from
  `GameState.GetHero` / `GetObject` / `GetPlayer` does too) before it changes anything; `Execute` turns only that into a rejected `CommandResult`, so any other
  exception of the rules is a bug and goes on up, the command unlogged. What a subscriber of `GameSession.Events` throws is held until
  the command is logged and the game settled, then thrown (ADR-524). The tests turn on `GameSession.CheckRefusals` (the runtime switch
  `EternalWars.CheckRefusals` in the test project), which fails a refusal that changed the digest (ADR-165, ADR-239). A command that
  would change nothing (a setting to the value it has, a swap of two equal armies, a stack placed where it stands) is refused too, so
  the log holds no command that does nothing (ADR-525); a step into a wall and a move with no way are outcomes, not refusals.
- **Content tables** travel together as `ContentCatalogs` (creatures, heroes, buildings, artifacts and their spells, map
  objects, terrains; each left out is the built-in table, `ContentCatalogs.Default` all of them). Everything that builds a
  game takes one record and no separate tables: the scenarios, `MapConverter.ToGameState(document, content, options)`,
  `GameSaves.Load` / `GameReplay.Replay` / `ReplayPlayer.Open`, `MapGenerator`, `EditorMapGenerator` and the `GameState` constructor
  (map, players, heroes, objects, options, content). A map hero is `Hero.Create` from its roster entry and a `HeroSetup` (what the map sets). Each app builds one
  record (the Godot apps `GameContent.All` from the `--creatures=`-style flags, the Sim tool from `--creatures`) and passes it on.
- **`GameState`** is plain data with `internal` setters, with parts (ADR-451): `TurnSlots`, a private `MapIndex` (the lookups) and
  `ScenarioSetup` (`state.Setup`, the setters allowed before the start). It carries `GameOptions` (fog mode, refog margin, seed, difficulty, the players' colours; game
  rules, not map data, so passed to `MapConverter.ToGameState(document, content, options)`) and `GameState.Random`
  (`GameRandom`), the only randomness rules may use.
- **Pending decisions**: outcomes needing a choice (chest, exchange, guard offer, level-up, battle, ...) set
  `GameState.PendingDecision` and publish `DecisionRequested`; movement and End Turn are refused until the matching
  command resolves it. A battle is a `BattleDecision` resolved when the battle ends. Core never waits; UI or AI answers
  whenever it wants. Every service asks, takes and resolves through `DecisionSteps` (ADR-215), which also removes objects from
  the map: take the decision, check the answer (a refusal changes nothing), resolve, then apply the answer.
- **Settle**: after `Start()` and every accepted command `GameSession` runs `GameFlowService.Evaluate()` (eliminations,
  winner, passing the turn of a just-defeated player), then publishes `CommandExecuted`. Once `GameState.Outcome` is set,
  `Execute` refuses everything. `TurnService` skips defeated players; `GameState.Rules` (`ScenarioRules`) says what counts and
  `GameState.Tracking` (`ScenarioTracking`, ADR-213) holds what the rules remember from the start (teams, heroes, prisoners).
- **Click-to-move**: `Execute(MoveHeroCommand)` → `MoveTo` → `PathFinder` → per step `TryStep` (validated by
  `MovementRules`) → on an entrance `MapObjectInteractionService.Visit` → outcome events /
  `DecisionRequested`. Entering a tile publishes `HeroMoved`. An adjacent pickup publishes a negative
  `HeroMovementGained` before the visit and ends the route without a stride (ADR-801).
  A step towards a monster or into its guarded area goes to `GuardService`; onto an enemy hero to
  `BattleService`. `RouteFollower` says which step comes next and when the walk ends.
- **A person's walk** (ADR-761): the game's screen sends a route as one `StepHeroCommand` per tile, the next a frame before the last one
  has been walked, so what a step brings comes when the hero is there and a new order takes over from the tile it has reached.
  `HeroWalks` (`Core.Domain/Presentation`) holds the orders and asks the same `RouteFollower`, so both ways end alike. A step in the middle of
  a route is `Passing`: a deposit there is not offered, while a mine or a garrison is visited as ever. `MoveHeroCommand` remains the whole
  route at once, for the computer's heroes, instant speed and tools.
- **Routes**: `PathFinder.FindPath` is A* (a distance estimate that never counts more than the cheapest steps, so routes are the cheapest),
  allowing any known gate entrance to connect to any exit for its lower bound. On a two-level map, a route to the other level
  requires a known crossing in that direction. A* and the forward cost map reject the trip before expanding tiles if none exists.
  The cursor gets travel days from one lazy cost map per selected hero and change stamp. Drawing the route uses A*.
  `HeroMovementService.FindPath` gives its last route again while
  `GameSession.ChangeStamp` (commands accepted + events published + its own heroes' moves + a LAN client's view writes) stays the same, so a move right after a check does not search
  again. For many targets at once, `PathFinder.CostsFrom` (from one tile) and `CostsTo` (to one tile, from many) are Dijkstra searches that
  run only as far as the questions need and answer exactly what `FindPath` would give as the route's cost; the AI weighs its targets, its
  exploring and its Dimension Door landings with them and searches the full route only for the target it picks (by moving). Where a route
  may go is one rule, `RouteRules` (Pathfinding): what a route may stand on, end on (a bump into a hero or a barring quest object) and
  do on a tile (walk on, end at a guarded tile or an entrance, jump through a gate), in one of two modes of what it knows (`RouteView.Owner`:
  explored ground, the map's objects as the owner remembers them and the heroes the owner can see, the game's `respectFog`;
  `RouteView.Full`: everything as it is). The objects a route reads are a `RouteMap`, made once a search: the live map, or the owner's
  `ObjectMemory.Recall` (the remembered object on each cell, the tiles remembered monsters guard), so a route never shows what changed out of
  sight. Terrain, fog, heroes and keys are read as they are. Teleports use the link on the object with that id (ADR-542).
  For [quest routes](../design/adventure-map.md#pathfinding), the host retains the last observed stage for planning.
  The LAN view carries the last seen number in `KnownObject.QuestStage` and eligible gate and hero pairs in `GameView.QuestPasses`
  (ADR-686). The client uses these answers without receiving event definitions.
  The hero that walks a route meets the map as it is (`RouteFollower`: a cell blocked in truth stops it before, a guarded
  tile starts the encounter, an entrance the route walked over is visited and ends the walk), and the walk stops where the rest no longer
  holds when the memory changes on the way (`RouteRules.Holds`). `FindPath`, both cost maps,
  the AI's exploring (Owner) and its threat map (an enemy hero's day of reach, `PathFinder.DayReach`, Full) all ask it; what they do with the
  tiles (a frontier, a day's reach) is theirs. A search asks a tile's rule (stands, in the way, shut) and its guards (`RouteRules.GuardsOf`,
  by id) once and keeps them for the search, since the game does not change while its answers count (ADR-538).
- **Views** subscribe with `node.SubscribeWhileInTree<T>(...)`. Code-built forms use `FormBuilder` (Godot.Shared/Controls:
  `AddRow`, `AddSpin`, `AddOptions`, `AddChoice<T>`, `AddOwnerChoice`) and empty a container with `node.ClearChildren()`. A view that rebuilds on many
  events uses a `RefreshScheduler` (Godot.Shared/Events: `.On<T>(events)`), which refreshes once at the end of the frame however many
  asked; with `.OnlyWhileShown()` a hidden view (a tab not shown, the editor's events panel, the town and hero lists of a closed screen or
  behind one) waits and refreshes once when it shows. A large screen is made of sections (`ScreenSection<TSubject>`, ADR-223: the town screen's in `Hud/TownScreen`, the hero
  screen's in `Hud/HeroScreen`), each with its own scheduler and events, rebuilding only itself; the screen rebuilds them all when it
  opens and on the few events that change what it shows at all (the town screen: its town and owner, a decision, the turn). An event
  that several sections read is in each one's list, never in the screen's as well, so a section is rebuilt once a frame however many
  of its events came, and twice only in a frame that also refreshes the whole screen (a week's start brings the turn and the growth) (the town's buildings and governor are every town section's and window's, `TownScreenEvents.OnBuildings`, ADR-545); the town screen's sections take an `ITownSectionHost`, so the game's
  `TownScreenPanel` and the 2D harness's `TownPanel` hold the same ones; the hero screen's take an `IHeroSectionHost`, so the game's
  `HeroScreenPanel` (ADR-407) and the exchange screen's `ExchangeHeroPanel`s, one per hero, share them. `TownScreenPanel` owns the frame and routes each window to a section
  for the Hall, recruitment, shops or defences (ADR-567). The shops and HUD share `MarketplaceView`. The hero, exchange and tavern
  screens share `HeroIdentity`. The town windows use `FortOverview` for defence gains and `MarketplaceRules.TradeLimit` for trade amounts.
  The open window is rebuilt whole on its kind's events and the town's buildings, and closed at once by a build whose construction scene will play. Its main area shows the town's `TownScene3D` (Godot.Shared/Towns, ADR-297)
  where the town type has a layout, the key painting elsewhere and in the harness: the screen hands the scene the pointer (`Hover`,
  `Pick`) and opens a window on its `BuildingPicked`; the game app hides the adventure world, its light, its camera and the HUD's map
  parts on the scene's `Opened` (`GameScreens.ShowTown`). The numbers they show come from core read models: `TownOverview` (income, each
  line's growth by part, built today, the governor's discounts, each plot's state) and `TownPlans` (what Recruit all and Upgrade all
  would do), which `RecruitManyCommand` and `UpgradeAllCommand` carry out. Widgets shared by several screens are in `Widgets/` (ADR-294,
  ADR-296): the army row (`ArmyBar`, its moves given by the screen through an `ArmyBarGroup`, whose `Arrange` and `Dismiss` build the
  commands with the core's refusal and note from `ArmyArrangementPreview` and `StackDismissal`, ADR-407), `ArmyActionStrip` (the buttons
  for the group's picked stack), `CostLabel`, `SliderDialog` (with an optional choice beside the count, a typed number and quick
  buttons), `ConfirmDialog`, `CreatureCard`, `BuildingTile`, `WindowFrame` and `FocusOrder`; for the hero and exchange screens
  (ADR-407) `ArtifactTile` (an artifact with its rarity's tint, rim and `RarityMark`, the colours `ArtifactLook`'s from `UiTheme`'s
  tokens), `PaperDoll`, `BackpackGrid` (the view through `ArtifactOrder`) and `HeroPortraitCard` (the numbers' sources from
  `HeroStatSources`), whose tiles stay from one `Show` to the next so a screen binds their clicks once and reads a tile's place with `PlaceOf`;
  a tile takes one shared box per rim colour, sets a style only when it changes, and works out its tooltip's details (what it gives, the
  compare line) the first time the pointer or the focus comes to it (ADR-544). The battle's timeline is built at most once a frame, and only
  when its order changed, however many steps the battle view shows in the frame (ADR-544). The editor's inspector has one `InspectorSection<T>` per map object
  type in the `InspectorSections` registry (`Editor/Inspector`). The map editor's actions are commands in a `CommandRegistry` (`Editor/Shell`), from which its menus and toolbar are built and which
  runs the shortcuts. Its tools are classes (`IEditorTool`, `Editor/Tools`): the app routes
  the pointer to the one in use, and the tool edits through the session. The editor's
  Problems panel validates a copy of the map (the map document) on a task and takes the result back on the main thread; the validator
  marks each `MapIssue` with the `IssueKind` of the check that found it. The Events tab and the save's message read the panel's last result
  and never validate on the main thread (ADR-540). A random map (the new-game screen, the editor's Generate tab) is made on a task through a
  `BackgroundJob<T>` (Core.Domain.Editing): one request at a time, its inputs taken by value on the main thread, its outcome (the result or
  the exception) waiting in an inbox the screen reads each frame while one runs; a request given up is dropped when it arrives. The editor app's `Main` builds each map's views and panels and
  maps the input; its commands, menus and windows are composers, one per area (`FileComposer`, `EditComposer`, `ViewComposer`, …),
  sharing an `EditorParts` that holds the lasting parts and the open map's (ADR-288). **Apps** hold composition and input mapping only.
- **The game app** (ADR-222, ADR-231): `Main` keeps the lifecycle and maps input; composers over `GameParts` wire each area (Session with
  World, Hud, Battle and Town; Setup, Settings, Audio, Save, Network, Replay, Campaign, PlayTest), moves across areas going through `IGameFlow`
  (ADR-452), as the editor's (ADR-288); the policy it runs lives elsewhere. Who commands the open battle at a screen is Core's
  `BattleSeats` (`session.Battles.Seats(playsHere, watching)`); `BattleView3D` adds only its view's conditions. `GameDirector` (Core.Domain/Game)
  runs a shown game once a frame: the colours played here (`PlaysHere`, `PlaysElsewhere`, `Viewer`), the turn timer's clock and when it
  may end a turn (`RunClock`), a person's turn that waits for the computer's moves to be shown (`TurnStarted`, `TakeTurnToShow`) and the
  computer players' turns (`PlayComputer`), changing the game only through the AI's and the timer's commands. What it is told about the
  computer it runs on is a `LocalSeats` (one computer by default; a LAN host's or client's from `LanSeats` in Core.Network). The replay
  viewer's stepping is `ReplayController` (Core.Data/Records) over a `ReplayPlayer`: play and pause, speed, the eyes the map is seen
  through, the moments at a turn's start and on a battle's result, what holds a frame (`ReplayViews`), putting a diverged game back,
  skipping a battle, playing one on. When to autosave is `AutosaveSchedule` and where the map's camera goes and which hero is selected is
  `MapFocus` (both Core.Domain/Game); a rematch is `GameRematch` and a loaded save's colours `SavedGameStart` (Core.Data/Records); a typed
  address, the games found and a lobby's colours read through `LanAddress` and `LanListing`, and `LanAccept` routes a host's new
  connection (Core.Network). Which screen shows (the screens before a game, the F10 menu and its button, the map or the battle scene) is
  `GameScreens` (Godot.UI).

### Feature map (Core.Domain unless noted)

| Area | Key types and rules |
|---|---|
| Artifacts (ADR-061, ADR-121) | `ArtifactCatalog` (from `artifacts.csv`), `HeroArtifacts`, `ArtifactBonuses` read via `Hero.TotalAttack` / `SkillLevelOf` / `Bonus`. `Bonus` is worked out when read after a change: `HeroArtifacts.Version` goes up with every change, a change of `Hero.Definition` / `PreferredCreature` or of `Hero.JoinedGame` (whose catalog and roster it reads, set by `GameState.AddHero`) forgets it; nothing refreshes it by hand. `ArtifactService` equips, gives, picks up, loots, `Draw(tier)` (relics from `GameState.DrawnRelics`); whatever changes a hero's artifacts publishes its own events, then one `HeroArtifactsChanged` per hero changed, which every view of a hero's artifacts refreshes on. |
| Marketplace (ADR-067) | `MarketplaceRules` rates; `TradeResourceCommand` → `EconomyService.Trade`. The AI trades for a building, and a player with no hero for a hero (`TownManager.Market.cs`, ADR-189, ADR-475). |
| Tavern (ADR-060) | `TavernRules` (offer = stateless weekly shuffle; hire allowed?), `TownService.HireHero`. Tavern is a building level in `buildings.csv`. |
| Hero limit (ADR-068) | `ScenarioRules.MaxHeroes`, `Player.MaxHeroes`; `GameState.HeroLimitReached` is the one check. `GameSession.Start` removes surplus heroes. |
| Adventure AI (ADR-059, ADR-119, ADR-220) | `AdventureAi` (`AI/`) plays only through `Execute`, a coordinator of parts sharing an `AiContext`: `ThreatMap` (enemy heroes' danger), `TargetValuer` (a hero's targets: each map object kind valued by its own `IAiTargetValuer`, listed once in `AiTargetValuers` with a valuer or as passed over, over the helpers a list shares in `TargetScan`: the plausibility filter, the tile's guards, a target behind them, what depends on the hero alone; the list is a loop over them, then the Grail, the main hero to carry an army to and enemy heroes), `TownManager` (building, recruiting, garrisons, trades) and `DecisionResponder` (pending decisions); every number they are tuned with is an `AiWeights` (`Default` is the shipped AI; the sim's `--weight Name=value` overrides one, never below 0; ADR-232); `BattleEstimator` plays the real engine on battles of its own, outside the game, through `BattleFlow.PlayComputer`, and keeps its estimates from turn to turn (bounded); `Explain` for debugging; an arena's preparation day in `AdventureAi.Arena.cs` and `TownManager.Arena.cs` (ADR-160), which a tournament's last days share (ADR-366: `AiContext.DaysLeft`, `Careful`, `Arming`, `TargetValuer.Homecoming` keeping its hero within a walk of home); the adventure spells it casts in `AdventureAi.Spells.cs` (ADR-184). Its own routes, cost maps and exploring plan over what its player remembers (`RouteView.Owner`, ADR-542), and so do its targets and the monsters it weighs around them (`ObjectMemory.Recollection`: `Remembers`, and `SightingOf` for a monster's count last seen; ADR-549);
its estimate of where an enemy hero can go over the map as it is (`RouteView.Full`). The game app's `GameDirector` advances a computer turn by up to one hero per frame (ADR-655). |
| Magic (ADR-110, ADR-120, ADR-122) | `Magic/`: `Spells` (from `spells.csv`), `MagicRules`, `AdventureMagic` / `AdventureMagicService`; battle casting in `Battles/BattleMagic`, effect kinds in `Battles/Spells/` (see Battles). |
| Campaigns (ADR-241) | Core.Domain `Campaigns`: `Campaign` / `CampaignMap` (the maps in order and what each carries in), `CampaignProgress` (the next map, difficulty, variables, heroes, days), `CampaignRules` (a map's options, `Finish`: what a won map carries on), `CarriedHeroService` (puts `GameOptions.CarriedHeroes` on the map at game start, before the placeholders). Core.Data: `CampaignSerializer` (`*.ewcampaign.json`), the record's `CampaignRecord` (save v6). The shipped campaign is built in code (`Scenarios/BorderWatchCampaign`). The game app's `Main.Campaign` runs the screens between maps. |
| Content ids (ADR-243, ADR-468) | `CreatureId`, `SpellId`, `ArtifactId`, `BuildingId`, `SkillId`, `HeroTypeId` (a roster hero), `TownTypeId` (`Common/ContentIds.cs`): one type per kind, a string converts to one without a cast, one converts back only through `.Value`. Files and LAN messages write them as plain strings (`ContentIdJsonConverterFactory`, `StateCodec`). `FirstOrDefault()` over ids gives an empty id, never null; a map event node with an id left out is refused when the editor reads its text and when a map file is read. Constants (`BuiltInSkills`, `TownIds`), skill group ids and values that may be `"random"` or `"neutral"` stay strings. |
| Map format (ADR-174) | `MapDocument` is the current format only; `MapSerializer` / `GameRecordSerializer` upgrade an older file's JSON first through `MapMigrations` (`IMapMigration` steps by version). Pinned in tests: a sample per version with a step and the current one, the JSON shape of maps and saves, and generated maps per `MapGenerator.Version`. Maps, saves, replays, templates, stamps and campaigns are read with their nullable annotations respected (`JsonDefaults.ReadOptions`, ADR-526; zone presets, the settings, the profile's records and the ranking are read leniently, a damaged one giving its defaults): a value left out or null that its type does not allow, a null in a list, a map of no map size or a hero off the map is a `FormatException` (a newer file's version a `NotSupportedException` for maps), and a folder's list leaves that one file out. A name or path a file holds is followed only through `SafePath` (a plain file name in the folder; a campaign only from its two folders). `HostileFileTests` mutates every sample under `Data/*Samples` (`EW_HOSTILE_FULL=1` for every mutant). |
| LAN games (ADR-192 to ADR-199, ADR-202, ADR-203, ADR-228 to ADR-230) | Core.Network: before the game, `LobbyHost` takes the joining clients into the colours the host's setup leaves to LAN players (`LobbyState`: the map, the settings and the seats' details as `KeyedLine`s, the colours and who plays them, never the seed) and passes the chat on; `StartGame` hands the seated clients to a `GameHost`. `LanAnnouncer` answers the UDP probes of `LanBrowser`s with the host's game (`LanGameInfo`; `LanAnnouncer.Describe`: the lobby's game and open colours, or the started game's remote colours without a player); it answers only the probe itself, from this computer or a private or link-local network (the answer is bigger than the probe), and a browser keeps only such answers, at most 64 waiting and 64 games, their names cut to 200 characters. `GameHost` runs the one real session, seats clients in the remote human colours and runs their commands; it coordinates `SeatManager` (colours, links, who left), `PausePolicy` (the pause), `ChatRelay` (the chat) and `SimultaneousDayRewinder` (a conflicting day played again) (ADR-221). Each client holds only its player's view: a `PlayerViewFeed` on the host sends, once a `Poll`, the pieces of the game the player may see that changed (its own heroes and possessions, the heroes it sees, the objects in its sight, its memory and fog, the date and turn, its own question and battle; never another's resources) and the events whose declared audience it is in (`[SeenBy]`, ADR-202) (`ViewUpdate`); out of sight an object stays as last sent. See [LAN views](#lan-views) for how the feed tracks changes. `StateCodec` writes those pieces field by field (explicit Domain member lists in `ViewMembers` for pieces, nested values, commands, battles and events, reflection only to bind the named Domain members, definitions by id, only the game's own types read back; a `[NonSerialized]` field is a cache the reader works out again, such as `Hero.Bonus`'s, never written and cleared by a copy). The client's `GameSession.FollowingHost` runs no rules; its `ViewMirror` copies each piece into the objects the views already hold, changing the state only through the session's `IViewSink` (`GameSession.ViewSink`, which only such a session has; Core.Network sees no Domain internals, ADR-218), and publishes the events, with `HeroPlaced` / `HeroRemoved` for heroes coming into and out of sight. An update of another shape than the host writes (JSON that does not read as its piece, a piece missing, one the view cannot take) throws `InvalidDataException` (`StateCodec.Read`, `ViewMirror.Apply`) before any of its events is published, and the client drops the link. The host's refusals, pauses, notices and lobby go as `KeyedLine`s, so each computer writes them in its own language. A line this build's tables lack gives way to a plainer one, and a notice or a part of the lobby is left out; the lines of a message share one allowance, and an update whose lines take more than it, or lie too deep in each other, counts as one of another shape (`HostLines`, ADR-756). A client joins with the protocol version and `NetSerializer.Schema` (`StateCodec.SchemaHash`, a hash of the fields the views carry and of enum numbers, runtime base types by name only) and the `ContentDigest` of the tables it plays with (`GameState.Content`: creatures, heroes, buildings, artifacts, spells, map objects and terrains, a designer's file counting like the shipped table; shown texts, looks and row order left out, `ContentDigest.LeftOut`; ADR-780); a host or lobby refuses any of the three differing. Rules written in code are in no table, so both still need the same build. The protocol reserves an empty frame for the heartbeat and gives the client a rotating seat token (ADR-638). A client may save the host's whole record after the game ends or with the host's opt-in during play. It asks for it (`RecordRequest`) and the host answers with `GameHost.RecordOf` (`RecordSent`); a save hosted again is a loaded session handed to the lobby like a new one. The simultaneous first week (`GameOptions.SimultaneousFirstWeek`, `HostPlayer`): `SimultaneousDayCoordinator` opens every person's turn at once (`GameState.OpenTurns`, `IsTurnOf`; `TurnService` begins each through it, once a day, `TurnSlots.BegunToday`), runs each command as its own player's, each open turn with its own battle, question and map events (`TurnSlot`, ADR-366; a client is sent its own, `GameView.Of` reading `BattleOf` / `DecisionFor`), and between commands the game is in the host's open turn unless a view watches another (ADR-451); its `SimultaneousDayWatch` flags the day's conflict (start zones from `AdventureMap.GetStartZone`, objects visited, heroes seen), after which `GameHost` replays its record up to `GameSession.SimultaneousDayStart` plus a `PlayTurnByTurnCommand` and hands the new session out (`SessionReplaced`; each client gets a new `JoinAccepted`); an arena's "Play again" hands out a new game the same way (`GameHost.PlayAgain`). Both plug into `GameSession.Route` (`ICommandRoute`): the host refuses a remote colour's command given on its screen, quick combat in a battle between two computers, and every command while it is paused; it refuses a client the commands only the host gives though the session takes them for any colour, some at any time (`GameSession.AnyTimeCommands`): the computer taking a colour over, a day played again turn by turn, a person taking a computer's colour (`GameHost.HostOnly`, ADR-525); a client sends its own colour's to the host (`CommandResult.Sent`). `GameHost.Waiting` lists the remote colours without a player that hold the game up (one whose player left, one nobody joined whose turn or battle it is); while there is one the game is paused (`GamePaused` to the clients) until a player joins it or `HandToComputer` runs the core's `HandToComputerCommand` (the player and its battle side become the computer's). The turn timer is the host's alone (`LanSeats.Of(host)` for its `GameDirector`): its `TurnTimer` runs the commands through `GameHost.ExecuteAsHost` (any colour) and `GameHost.ShowClock` sends its `TurnClock` when it changes (`ClockUpdate`), which a client shows (`GameClient.Clock`); on a simultaneous day the clock is the day's and at zero ends every open turn. `NetMessage`s are JSON with the save files' settings (`GameRecordSerializer.CreateOptions`), framed by length over TCP (`TcpConnection`, `TcpGameListener`) or in memory (`LoopbackConnection`); each side reads only the other side's messages (`NetSerializer`: a client's to its host, the host's to its clients), one of the wrong way refused by its leading `type` before its body is read; everything runs on the game's thread in `Poll`. What a link may cost the host is bounded (`NetLimits`, ADR-203, ADR-228): a client's messages are at most 64 KB with at most 256 waiting, a link joins within 10 seconds, at most 8 accepted links wait for the host's next `Poll` (`TcpGameListener`: one more is refused at once, before any thread starts for it), at most 8 wait to join, at most 8 joined players wait in a lobby with no colour open, a `Poll` takes at most 16 messages a link, a player writes at most 5 chat lines in 10 seconds (`ChatAllowance`), a colour's commands are taken at most 100 in 20 seconds, not counting steps that spend a hero's movement (`CommandAllowance`, ADR-525, ADR-761), and a colour gets the record at most every 5 seconds; a link's close reason reaches the chat cleaned and cut as a chat line, and a message that cannot be read is never quoted in it. A client's link to its host holds at most 65,536 messages or 128 MB waiting for its `Poll`. `TcpConnection.Send` never waits: a thread of the link's own writes the queue (another reads), closing the link when a 64 KB piece does not go out within 30 seconds or more than 128 MB wait, and a closed link still writes what waits, each message within 2 seconds. The HUD asks `MapViewContext.PlaysElsewhere` / `PlaysHere` / `ListedPlayer` whose turn shows and whose lists it shows. Godot.UI takes plain records (`LanSetup`, `LobbyView`, `LanGameListing`): `MultiplayerScreen`, the new-game screen as the host's lobby (`NewGameScreen.Lan`, which sends its setup when a control's signal changes it, once a frame, ADR-454), `LobbyScreen`, `ChatPanel`, `PausePanel`, `SavedGameScreen` (a save and how its people's colours are played from now on, on one computer or as a LAN host's lobby); the game app's `Main.Network` connects them. `BattleView3D.PlaysHere` opens only the battles of this computer's players and lets them command only their own side; the scene hears only the events of the turn whose battle it opened (`GameState.SlotPlayer`), and the HUD's question panels only those of the shown turn (`GameSession.InShownTurn`). |
| Saves (ADR-058) | `GameSaves` (Core.Data): initial map + options + command log, digest-checked on load with the record's `DigestVersion` (a record written before version 4 passes over the refusal of a command that changes nothing, which older builds logged, ADR-525; ADR-213: a record checks with the version it was written with, each version's text kept as it was; version 9 selects tier-sized dwellings, version 8 selects adjacent dwelling visits with compact sites for the first two Haven tiers (ADR-863), version 7 selects adjacent pickup movement (ADR-801), version 6 includes elapsed caravan days, version 5 formats nested values invariantly, version 4 writes a pending decision whole, and `DecisionDigestTests` fails for a decision's field that does not change the text, ADR-523); works mid-battle since battle actions are commands. The digest (`GameStateDigest.Compute`) is the SHA-256 of the UTF-8 of a canonical text written straight into an incremental hash through a pooled buffer, never built whole; `Describe` gives that text from the same writer (`DigestWriter`, ADR-536). Autosave hooks `CommandExecuted` (ADR-532): the game's thread takes only an `AutosaveSnapshot` (the commands copied, the digest, the label; immutable), and `AutosaveWriter` serializes and writes it on a task, one write at a time in the order taken, keeping the newest two waiting per folder (what the two slots would hold); a failed write is reported on the status line once a frame, and every write is waited for before the save folder is read, a game begins or the app quits. Manual saves, replays and the ranking's record are written on the game's thread (the player waits for them). Game app builds its nodes under one `Game` node (freed on load); `BattleView3D.Restore` shows a running battle. |
| Arena (ADR-097, ADR-158) | `ScenarioRules.Arena`; `ArenaRules` (preparation day: `MovementAllowance.Daily(state, hero)`, `TownRules.HasBuiltToday`; `Plan` chooses sides and champions); the battle is the deciding battle it shares with the tournament (`Game/DecidingBattle.cs`: `DecidingBattles` (`Decides`, `Day`, `IsDue`, `Champion`), `DecidingBattleService.StartBattle` runs from `TurnService` on its day instead of a turn; `BattleService` records the result in `GameState.DecidingBattle` (no experience, no AI retreat); `GameFlowService` ends the game from it). The tournament (ADR-366): `ScenarioRules.Tournament`, `GameOptions.TournamentDays`, `TournamentRules` (lengths, `BattleDay`, what a tournament must be; `Plan` with the coin toss, the neutral `Battlefield`, `Reaches` for the start zone that sight (`FogOfWar.Reach`), the adventure spells and `AdventureIntel` keep to), `BattleState.NoLeaving`, the per-player `TavernRules.Taken`, `GrailState.Zones` and `GameState.DrawnRelicsOf`, `Editing/Checks/TournamentCheck.cs` (also a start zone each, `Joined` for a way between them, a much richer zone by `MapAnalysis.AlikePercent`, the generator's tolerance); in the generator `MapTemplate.Tournament` and `Reach` (a player's part), the validator's per-part checks, `ScenarioAssembler` and `MapFairness`; the shipped Twin Vales templates. `CombatPlace` object. The editor's checks in `Editing/Checks/ArenaCheck.cs`, the contents shown on day 1 in `AdventureIntel.ArenaContents` (ADR-161). |
| Shader warm-up (ADR-494) | `ShaderWarmup` (Godot.Shared/Effects), started by the game's `SessionComposer` two frames after the world is built: a hidden `SubViewport` with its own world draws one copy of every distinct surface, multimesh, particle system, fog volume, label and sprite the world holds (by material, vertex format and flags) plus one of each `Vfx` effect and of the map's piece, sparkle and smoke batches, lit by a copy of the sun through the map's environment, for three frames, so Godot compiles their pipelines before play. `PipelineWatch` (`--pipelines`) logs compilations per frame. |
| Localisation (ADR-496, ADR-756, ADR-773) | Core.Domain `Localisation`: `TextTable` (one language's lines from a CSV, keys checked), `PluralRules`, `TextCatalog` (the embedded tables, English fallback, a designer's tables over them, the generated pseudo-language), `ContentTexts` (a language's words for the shipped content, by its English wording; `ShippedTexts` in Core.Data lists the wordings), `Texts` (the language in use; `Key`, `Line`, `Plural`, `Shown`), `KeyedLine` (a rule's line, not written out yet: key, arguments and count), `EnumNames` (an enum value's name, `name.<type>.<value>`). Godot.Shared `TextTranslation` feeds the chosen language to the `TranslationServer`; `AutoInput` matches buttons, tabs and items by their shown text, and `ShownKeys` fails a smoke run that shows a raw key or an unfilled argument. |
| Presentation (ADR-485 … ADR-489, ADR-530, ADR-552) | Engine-free looks in `Core.Domain/Presentation`, which no rule reads: `StepEasing` (a walk's ease, bob and turn), `WeekLight` (the sun and sky of a day of the week), `TerrainMix` (the terrains round a point, by share), `ColourGrade` (a small grade per terrain, mixed by a `TerrainMix`, applied to a colour for the LUT), `GraphicsLevel` (what a graphics level draws: occlusion, bloom, the mist's kind, fireflies, the fog's nebula, the sun's shadows, the render scale, the models' texture set), `MemoryPolicy` (ADR-558: how many of a kind of thing, a `MemoryUse` in `MemoryUses`, the memory setting keeps loaded, by its mode, the graphics level and the machine's free memory, `MachineMemory`, and whether the video memory in use leaves room for one more under the town scene's budget; the town layouts its one use), `ModelTextureSets` (the models' full and light texture sets and the files a model is read from at each, ADR-552), `FogReach` (what the fog of war's blurred mask can be near each tile), `MapCaptions` (the caption over a map object, from what is known of it, ADR-541), `Ambience` (the ambient beds' loudness), `SoundCues` (an event → the cue a screen plays, by what the screen's players may hear; music moods; file names), `WalkPlayback`, `ArrivingQuestion` and `NoticeQueue` (the clock the walks play on, when a question or a notice card may open and how long a card holds the map, ADR-754), `HeroWalks` (the walks this screen's player orders, a step at a time, ADR-761; the one class here that gives the session commands), `NoticeText` (the cards' words, and what is only a status line), `StatusLines` (when those lines are told, and as one, ADR-762), `UnreadNews` (the status line's news that waits for its reader to take a shared screen), `FallenGarrisonHero` (the hero that the line of its lost town names). Godot.Shared draws them: `HeroView` (eased walk, dust), `MapCamera.GlideTo`, `AtmosphereView` (the strategy camera's `Environment`: glow, GTAO with a native SSAO fallback (ADR-719), adjustment LUT, volumetric fog for a `FogVolume` mist or height fog by the graphics level; the sun's week light; fireflies; birds; the `cloud_shadow` and `wind_strength` shader globals, declared in each app's `project.godot`; a child of the world, so it is hidden and stops with it behind a town scene or a battle, ADR-530), `Effects/GraphicsLevels` (a `GraphicsLevel` on the renderer: the 3D render scale, the sun's shadow map and filter, the `fog_nebula` shader global; on the map's sun; on a town layout's authored environment), `Effects/MemoryPolicies` (the memory setting's policy on what Godot reports of the machine, `OS.get_memory_info()`), `Effects/Vfx` (particle builders), `Audio/` (`AudioDirector` node with its buses, voices, music crossfade and ambient beds; `SoundLibrary` loads `audio/` files or wraps `Synth` stand-ins, a music piece read or made on another thread and the mood's music starting once it is ready, the other level's mood asked for when a two-level game begins, ADR-531). The game app's `AudioComposer` turns the session's events into cues. The battle view raises `Played` as each event's animation starts, so its sounds and effects keep time with it. |
| Spell book (ADR-493) | `SpellBookView` (Godot.UI `Books/`) draws any `SpellBookContent` (an owner, mana, the category tabs, the chapters of `SpellBookEntry` lines) as an open book; `HeroSpellBook` builds a hero's (the adventure map's `SpellBookPanel`, the hero screen's `SpellBookSection`) and the battle's `BattleSpellBookWindow` its own from `BattleSpellBook`. A line's category is `SpellCategories.Of` (Core.Domain/Magic). `SpellBookArt` loads the optional painted pieces; the leather and parchment are `shaders/ui_spellbook.gdshader`. |
| Chronicle and records (ADR-490, ADR-491) | `GameState.Chronicle` (`GameChronicle`, Core.Domain/Game) holds each player's `PlayerChronicle`: a `WeekRecord` standing (army fight value, gold, territory, towns, heroes) at the start, each week and the end, and its tallies. `ChronicleService` keeps it from the rules' events (subscribed in `GameSession` on every computer, so saves and replays rebuild it from the command log). `ChronicleSeries` makes a graph's lines and axes for the result screen's `ChronicleChart` (Godot.UI). `Achievements/`: `FinishedGame`, `LifetimeStatistics`, `AchievementCatalog`, `ProfileRecords` (counted once per game key); `ProfileRecordsFile` (Core.Data/Records) reads and writes `records.json` (`GameParts.RecordsPath`); a game is added only to a file read whole (`LoadToUpdate`): one locked or a newer game's is left alone, a corrupt one kept as `records.json.bak`. |

### LAN views

A continuous flight publishes one `HeroMoved` at touchdown. Its intermediate tiles drive scouting and animation,
including travel to the first legal landing ahead after an interruption (ADR-768, ADR-769).
A remote opponent receives the route only when all those tiles are in sight (ADR-767).

The host keeps each seat's planned destinations for saves (ADR-772). A client sends changes for heroes
it controls. Joining restores that seat's plans with the first view. Replay exports omit plans.

The host sends the saved game's travel version on join so route previews use the same pickup rules on every machine.
The host and client must both use protocol 18, the same view schema and the same content tables (ADR-666, ADR-690, ADR-756, ADR-761,
ADR-772, ADR-780). `ContentDigest.Describe` gives the text behind a digest, a line per definition, to find what two tables differ in. With refog, the first
`ViewUpdate` on each connection carries the player's full sight. Later updates carry changes in the player's ordered
`SightChanged` events. `ViewMirror` applies all entries and exits through `IViewSink` before notifying subscribers,
so even the first movement handler sees the final sight of the batch.

`PlayerViewFeed` rechecks the heroes, garrison towns and objects named by localised commands and events, new pieces,
changed memories and objects on tiles entering or leaving sight. Leaving sight can change a last-seen date even when
the object itself stayed the same. An own object the player has seen under another flag, but sees no more (a garrison
taken from it, ADR-520, or a mine lost unseen and passed later), is sent once more as the player remembers it. A player
always hears that its own hero was beaten or dismissed. A hero beaten in a town's garrison also leaves the former
owner's copy of a town that it goes on showing as last seen. Turn boundaries, battle aftermath and unclassified events
refresh visible and owned pieces. Battle actions that concern only other players leave the feed alone. The codec
writes each candidate in its viewer's projection and reuses the bytes used for hashing when a piece changes.

### Battles
- `BattleState` (`GameState.Battle`): field (width × 24 cells), units with footprints, obstacles, round, queue, own
  forked RNG. `BattleGrid`: pure geometry, split into placement, reach and shooting (line of fire and cover); a unit's reach (`BattleGrid.Reach.cs`) is kept beside its battle and handed out again until something the search reads changes, as a `ReachMap` over the field's cells (no hashing; a kept reach, a stack's threat, a blow's expected damage and the moat test allocate nothing, `BattleAllocationTests`, ADR-539). `BattleEngine`: rules for the active
  unit's actions and blows; it builds one `BattleWounds` (damage, deaths, healing, Martyrdom shares, blind wake-ups; shared per action),
  `BattleSpellResolver` (casting; each effect kind's handler does the rest) and `BattleRounds` (turn order, round start, end of battle) per instance. `BattleAi`: computer
  sides. `BattleValuation` scores stacks and lasting effects. `BattleAiCasting` selects hero and creature spells. `BattleAi.TakeTurn` plays one computer turn for the game (`BattleFlow.PlayComputer`) and the cast look-ahead's copies alike (a
  frenzied or confused stack, a lost battle's retreat, else `Act`); `Act` is an ordered list of turn steps (siege engine, warcry, cast,
  creature cast, shoot, melee, gather, break the gate, wait for the enemy, block a way in, advance; the first that acts ends the turn, else
  the unit defends), each checking its own `BattleAiLevel`; every "walk closer" picks its placement with `ClosestPlacement`. `BattleService`: the session's facade for map ↔ battle, composed of `BattleStarter` (sides, battlefield, siege, width choice),
  `BattleCommandHandler` (players' battle commands, auto combat preview), `BattleFlow` (deployment, AI play until a person acts) and
  `BattleAftermath` (mana, survivors, `NecromancyRules.Raise` after survivors and before experience, defeated heroes). A guarded map object
  implements `IBattleGuard`: it only describes what the battle's end does to it (a `GuardOutcome`: keeps its survivors, or is removed, flagged,
  plundered, opened, captured), and `BattleGuardService` applies the description (ADR-216).
  `Siege`, `WarMachines`,
  `PrimalFury` (rage, warcries via `BattleWarcryCommand`), `SurrenderRules`, `AutoCombat` beside them.
- Battle spells: each `SpellEffectKind` has one `ISpellEffectHandler` (`Battles/Spells/`, registered in `SpellEffectHandlers`,
  looked up with `For(kind)`) holding that kind's rule and its AI value side by side: its facts (`IsHostile`, `EitherSide`, `SecondAim`:
  a move's cell, a drain's or Martyrdom's own stack; `SpellEffect`'s properties of those names ask the handler), its own aim checks
  (`CastRefusal`, `AimRefusal` with a curse's health limit and split, `AffectedRefusal`, `SecondRefusal` for the second stack), how a
  cast works (`Apply`), what the AI thinks it is worth (`Value(CastContext)`), where the AI aims a hero's cast (`Aims`) and the second
  stack it picks (`ChooseSecond`: a drain's drinker, a martyr). `CastContext` bundles the battle, side, spell at its rank, target, cell, second aim and a creature caster's
  Spell Power. The checks and numbers every kind shares stay in `BattleMagic` (aim legality, reach and area, `Affects`, the damage
  plan used by the damage handler and the AI, amounts and durations); `BattleSpellResolver` pays and reports the cast and keeps the
  shared frames (`OnReach`: resisting stacks, Earthquake, wake-ups; Raise Dead's `Rise`); `BattleAi` only dispatches. A `SpellEffect`
  holds what every kind shares (amount, reach and area, filter, changes, rounds, walls, targets) and its kind's typed options
  (`SpellEffect.Options`: `DamageOptions`, `HealOptions`, `BuffOptions` and `CurseOptions` on `EnchantOptions`, `SummonOptions`,
  `ReviveOptions`, `DispelOptions`, `ZoneEffect`, `MoveOptions`, `CopyOptions`, `RaiseOptions`, `SacrificeOptions`; none for a slay),
  which its properties read by name. Reading a `battle` column: the kind's head, then each word's parser into the `SpellEffectReader`,
  whose `Build` checks the shared words and refuses another kind's (`KindWords`), and the kind's options record reads and checks its own
  (`Read`, named by the head). A new effect kind is its head in `Magic/Parsing/SpellEffectHeads` (and any new words in
  `SpellEffectWords`, its options record in `Magic/SpellOptions`) plus one handler class registered in `SpellEffectHandlers`
  (`SpellEffectHandlersTests` checks every kind has exactly one); every shipped effect and the refusals of bad columns are pinned
  (`SpellEffectsPinnedTests`). The same pattern (ADR-219) holds map event actions
  (`MapEvents/Actions/MapEventActionHandlers`: running, a message's reward, what the action holds, its editor line and its worth to the AI,
  ADR-237), adventure spells (`Magic/AdventureSpells/AdventureSpellHandlers`), scenario conditions
  (`Game/Conditions/ScenarioConditionHandlers`) and the editor's checks (`Editing/Checks/MapChecks`, run in order); a test per registry
  fails while one is missing or doubled.
- Creature special rules are data (`CreatureCapability`, max `CreatureDefinition.MaxCapabilities` = 5, ADR-042); code
  asks `creature.Has(kind)`.
- Battle commands are authorized per side, not per map turn (hot-seat defender acts during the attacker's turn).
- Morale per stack at round start (`BattleUnit.RoundMorale`), luck per hit; values from `BattleState.MoraleOf` /
  `LuckOf` / `InitiativeOf` (creature + hero + timed `BattleSideEffect`s). **Nothing is rolled at 0**, so other battles'
  random sequence is unchanged.
- War machines (ADR-056) are `BattleUnit`s with `Machine` set: speed 0, no melee/retaliation/morale; only the offensive
  one is queued; one-column footprint (`WarMachines.Footprint`); `BattleState.LivingArmyOf` (creatures only) decides the
  end.
- Deployment (ADR-072, ADR-076): `BattlePhase.Deploying` for a human side with higher Tactics; `BattleDeployCommand` →
  `Redeploy` (checked by `BattleSetup.DeploymentRefusal`), `BattleStartCommand` → `EndDeployment`.
- Front-ends map a pointed cell to an action with `BattleTargeting.ActionAt` / `DeploymentPlacement`, and an action to its command
  with `BattleTargeting.CommandFor` (`CommandAt` does both).
- The end of a battle is read once into a `BattleOutcome` (winner, reason, losses, the winning hero's experience: none in an arena
  battle, the defeated hero's artifacts). `BattleAftermath.Finish` applies it and auto combat's `Preview` shows it, with the undead raised
  into the army the hero fought with (a held town's garrison for a garrison hero) from a copy of the random numbers.
- Presentation (ADR-052): `BattleView3D` (Godot.Shared/Battle) builds from `BattleStarted` and plays later events as
  one sequential animation queue (a whole AI turn resolves inside one command); it takes input only once the queue has
  caught up. It subscribes and coordinates: `BattleStage` (the field's live pieces and the step each event becomes),
  `BattleFieldBuilder` (field nodes; each material made once per builder),
  `BattleAnimationQueue` (the sequenced tween playback), `BattleAnimations` (tween recipes) and the engine-free
  `BattleNarrator` (Core `Battles/`: the combat-log line of each battle event, usable headless). `BattleHud`
  (Godot.UI/Battle) overlays it. The harness's `BattleBoard2D` redraws from live state.
- Town scene (ADR-297): `TownScene3D` (Godot.Shared/Towns) loads a town type's layout scene, keeps the layouts the memory setting allows
  built (`KeptLayouts` from `MemoryPolicy`, ADR-558: the one used last and the others out of the tree, so their environments and lights
  leave with them; the one used longest ago goes first, past the count or when the video memory has no room for one more: `KeptTownLayouts`) and shows each plot (`TownPlot`) as `TownOverview.PlotsOf` has it: the
  building's model for its level, the layout's own `Model`, or a `PlotBlock`. It refreshes its plots on the building events and the new
  day. Picking is a ray against the plots' hover boxes, not physics, so it works in the frame a plot appears. A layout missing a
  plot reports an error when it loads. `TownSky` combines the town's cloud lighting with its atmospheric colours and
  backlight (`town_sky.gdshader`, ADR-830). `TownDressing` builds the surrounding landscape when loading the layout.
  The core's `TownScenery` supplies the settlement level and town owner (ADR-301, ADR-809).
  The fort's plot shows its upgrade level and [ownership banners](../design/presentation/towns.md#town-screen).
  Siege geometry stays in battle. `TownPlot` adds scaffolding the day
  a building goes up and places citizens' homes on closed plots at Capitol level. The camera
  (ADR-302) rests at the hero shot, turns and zooms (`Turn`, `Zoom`, by the town screen's keys and wheel) and eases toward a building
  behind its window (`FocusOn`, `Unfocus`). Hover and pick (ADR-304): the hovered building's meshes get `town_outline.gdshader` as their
  material overlay; plots the core marks `PlotInfo.Buildable` pick too and show a ghost (`TownPlot.ShowGhost`, also "Show in town",
  `TownScene3D.ShowGhost`); `Step` and `PickHovered` are the ring of plots. The scene composes `TownLayoutLoader`, `TownLayout`, `TownSky`, `TownCamera`, `TownHover` and `ConstructionScene` (ADR-456). The
  construction scene (`ConstructionScene`) is advanced by the scene's `_Process` on
  `TownBuilt` / `DwellingBuilt` for the town shown (`TownPlot.BeginRise`, a `CpuParticles3D` of dust), timed by `Speed`, which the game
  app sets to the own heroes' speed setting. `Prepare` (ADR-306) loads a town's layout on the resource loader's threads and builds it out
  of the tree while the scene is closed, its plots dressed in the next frame; `PrepareLater` (ADR-558) queues one more to keep behind it
  (`TownLayoutLoader` keeps a queue while more than one layout is kept, and lets the older load go while one is); the UI's `TownArrival`
  calls `Prepare` for a route shown ending at an own town and at the turn's start, `PrepareLater` then for the towns of every person at
  this screen while more than one layout is kept, and fades through black when the scene opens. `Open` of a town whose layout is neither
  built nor in from the loader says `TownSceneShow.Loading`: the town screen shows `TownLoadingPanel` over its backdrop, the scene builds
  the layout on the game's thread in its next frame but one (the loader's threads finish a layout a frame at a time) and raises
  `LayoutLoaded`, and the screen opens the town again. What the scene loads or makes in C# (the layout's packed scene, the
  sky's cloud texture and material) is disposed once the scene holds it, so a replaced layout's resources go at once rather than at a garbage
  collection (ADR-308). The game app's `BudgetOverlay` (F3) reads the renderer's counts against `TownSceneBudget`.

### Map objects
- **Definition** (`MapObjectDefinition`, data: id, `Kind`, footprint, kind parameters) vs **instance** (`MapObject`
  subclass per kind: id, top-left position, mutable state). Built-in definitions in `BuiltInMapObjects`; JSON
  additions via `MapObjectDefinitionSerializer` + `MapObjectCatalog.With(...)`. An object may turn into another
  definition of `GameState.ObjectCatalog` (same id). Owned objects implement `IFlaggable`.
- **Footprint** rows use `B` for blocked cells and `.` for free space. Interactables have exactly one
  `V` (walk-on entrance) or `A` (blocked interaction from a neighbouring cell). Both share the visit
  offset. Scenery allows neither. The footprint determines movement and the visit handler determines
  removal (ADR-802). `MapIndex` indexes occupied cells for constant-time lookup. Objects move through
  `GameState.MoveObjects` (ADR-451).
- Map format 53 (ADR-803) stores optional turns and mirroring for sites and scenery. The
  loader marks changed pre-53 sites with `legacySite` so they retain the same cells after saving.
  The map index, copies and remembered objects apply the instance orientation to the definition.
  The LAN view keeps a hero's paid service private and rechecks remembered visit logs on hero hire.
- Behaviour the rules ask of any object is declared on the instance (`EndsRoute`, `TeleportTarget`, `IsPickup`,
  `IsDefendedAgainst`, `DigestState`), so pathfinding, movement and the digest have no per-kind code. What depends on the kind alone sits in
  the kind's `MapObjectKinds.Entry` (`EndsRoute`: whether stepping onto its entrance ends a route, read of a remembered object too, ADR-542).
- **New kind** (ADR-166) = enum value + subclass (the compiler asks for its `DigestState`) + entry in `MapObjectKinds` + rule in
  `MapObjectInteractionService.VisitRules` + document type and codec in `MapConverter.ObjectCodecs`; `MapObjectKindsTests` fails
  until all of them exist. Listed, or a test fails: AI targets (an `IAiTargetValuer` in `AiTargetValuers`, or the kind listed as passed over; `AiTargetValuersTests`). Optional, with safe defaults: validator checks, info sheet, editor inspector
  fields (an `InspectorSection<T>` in `InspectorSections`). Kind-specific rules sit in `*Rules` classes (`LootRules`, `BuffRules`, `CreatureBankRules`, ...).
- **Rewards (ADR-068)**: definition `VisitScope` + instance `VisitLog` (`MapObject.Visits`, game state only), checked and
  recorded by `ObjectInteractionContext.TryCollect`. Temporary `HeroStatus`es live on the hero, granted/expired via
  `ProgressionService`. Random rewards use `WeightedRoll.Pick`.

### Terrain, roads, teams, knowledge
- Terrain rules are data (`GameState.Terrains`, `TerrainCatalog`, ADR-045). **All movement cost goes through
  `MovementRules.StepCost`** (road → road, else terrain being left, ×1.41 diagonal; `ArmyTown` native-terrain rule);
  `PathFinder` uses it too, so a planned route costs what walking it costs.
- Roads and rivers are extra per-tile layers on `AdventureMap`. The ground's height is a per-corner layer beside them (ADR-182,
  `ReliefShaper`, `GroundHeightAt`), for looks only: no rule reads it. The 3D view shows it as the smooth surface `ReliefSurface` lays
  through the shown corners (ADR-209; `ShownRelief` evens out the eighths' terraces, the banks and the beds and rounds the shoreline, kept per
  `AdventureMap.Revision` and read without a lock once worked out, ADR-534, a change of the map worked out again only over the corners it reaches, exactly as the whole level would be, ADR-533; round a cliff coast's lips `ShownRelief.Coast` gives the ground above and the bed below, the face where the share of
  water crosses a half, ADR-483)
  with rock lifted (`ReliefSurface.Lift`). `LandscapeSurface` adds the rolling ground shared by mesh chunks, picking,
  paths and placement (ADR-573). The terrain shader varies meadows, blends boundaries and shades wet banks.
  The view draws sea-level water rectangles in 32 × 32 tile chunks (`WaterView`, ADR-478 and ADR-731).
  Views put things on the ground with `MapSpace.ToGround` (and `OnSlope` for flat markers) and pick tiles with
  `MapSpace.PickTile(camera, point, map, level)`, which follows the slopes. The editor shapes it through `MapEditorSession.Heights`
  (`HeightEditor`); terrain painting (Auto height) and object placement shape it inside their own commands. Every change publishes
  `GroundHeightsChanged(level, area)` and the views re-place what stands on tiles touching `ReliefSurface.Reach(area)`.
- Teams: `Player.Team`; `AreAllies` / `AreEnemies` drive encounters (own → exchange, enemy → battle, ally → blocked).
- `FogOfWar` and `ObjectMemory` (last known object state per player) are maintained by `VisibilityService`: from movement and
  ownership events, and through `IFogRevealer.RevealArea` for the rules that reveal an area on purpose (observatories, Magi windows, the
  Ruins, cartographers, View Terrain, map events), which call it before publishing `SurroundingsRevealed` / `AreaRevealed`. **Player
  views draw objects from memory, never live state.** A `KnownObject` carries all a view draws: the definition, place, flag and lie, and
  its `ObjectLook` (a monster's creature or a random monster's tier, a town's name and whether it is random, a dwelling's creature; a
  monster's count only in `KnownObject.Live`, what a view without a viewer, the editor, draws), worked out from the live object when it is
  noticed; the caption's text is `Presentation/MapCaptions`' from it, and a remembered object's information window and hover card are titled
  with `MapCaptions.Name` (ADR-541). Neither the save (a command log, replayed) nor the state digest holds the memory; a LAN client gets it
  whole from the host's `PlayerViewFeed`. An object's event re-reads only that object (`TownRenamed` too, a town's name being remembered); a sight change only the tiles that
  came into sight; under refog a `RevealArea` also reads every object with a cell in the revealed circle (`ObjectMemory.Shown`: what a reveal
  shows, the player has seen at that moment) and forgets a remembered one gone from there; a remembered object gone from the map waits in a set
  until its place is in sight or shown; `ObjectMemory.At` gives what a
  player remembers on a cell (a body before an entrance), and `ObjectMemory.Recall` what a route asks of it (ADR-542): indexes derived from the
  memory and kept with it, so neither the save nor the digest holds them. Under refog, `FogOfWar.UpdateSight` remembers the observers it last worked from
  and works out again only the circles of those that moved, came, went or changed their radius; `GameState.Flaggables` keeps the
  objects that can fly a flag.

### Random map generation (ADR-064)
- `MapGenerator.Generate` runs static stages in order on a `GeneratedMap`: `ZoneLayouter` → `TerrainPainter` →
  `ConnectionPlacer` (+ `GuardPicker`) → `SettlementPlacer` → `RoadPlacer` → `RiverPlacer` → `ZonePaths.Lay` →
  `TreasurePlacer` → `ZonePaths.Join` → `ObstacleFiller` (with `SceneryPlacer` as its piece picker). Each stage draws from its own
  `SeedStreams` stream: same inputs → same map on every platform. `GeneratedMap` keeps what the stages reserve: passages, roads, free
  paths and towns' clearings.
- The stages' searches (ADR-537) work on flat arrays of tile numbers, never on sets of positions in an inner loop; a search whose ties
  decide the map (the roads' Dijkstra, by cost, row, column) keeps its order exactly (the roads wait in cost buckets, each emptied in tile
  order), and a search whose answer has no ties (the fairness walks) may take any exact method (Dial's buckets). `MapFairness` runs on the attempt worker
  after relief, with parallel walks from the starts. `Neighbours.Eight`
  is the eight steps in the directions' order, for loops whose result depends on it. `GenerateBest` runs its attempts in waves of two,
  then four, an attempt giving up between stages once an earlier one of its wave passed. `GeneratorPinTests` and `GeneratorHotPathTests`
  hold the maps, the attempt picked and the road search's work.
- The stages take every table (objects, terrain, creatures, artifacts) from the `ContentCatalogs` the generator was given,
  which `GeneratedMap.Content` carries; none uses a built-in table directly. The scenario's game gets the same record.
- `ScenarioAssembler.Build` / `MapGenerator.Build` produce the scenario `GameState` (`PlayerSetup`); Core.Generation
  cannot see `MapDocument`. The editor uses `EditorMapGenerator.Generate`; `MapConverter.ToDocument` saves a map.
- Templates: model `MapTemplate` (Core.Generation), file `*.ewtemplate.json` via `TemplateSerializer` /
  `BuiltInTemplates` (Core.Data), `TemplateValidator` (errors, fairness), `MapFairness`, `MapDensity` (how full each zone is, for
  Generate many and `sim density`). `TemplateEditorSession`
  edits a template, one undo step a change (an `UndoHistory` of whole templates, `IUndoSession` like the map's session), and publishes
  `TemplateChanged`, `UndoHistoryChanged` and `UnsavedWorkChanged`. The graph's geometry (snap, align, spread) is `TemplateGraph` and
  its clipboard `TemplateFragment`, the mirror tools' rules `TemplateMirrors` and the zone presets `ZonePresets`
  (Core.Generation), the user's preset files `ZonePresetFolder` (Core.Data) behind the app's `IZonePresetFiles`; the preview's
  `ZonePicture` and Generate many's `TemplateBatch` (Core.Generation), run off the main thread by the panel; `TemplateGraphView` (Godot.UI) draws and edits through the session. Its files are `TemplateFileService` (Godot.UI) over the app's
  `ITemplateFiles`; both editors' autosaves are an `AutosaveFolder` (Core.Data).
- Generation touches no shared state and must stay fast (target < 5 s for 256×256×2).

### Map editor
`MapEditorSession` (`Editing/`) wraps a scenario `GameState` that never starts. Every edit is an `IEditorCommand`
(execute/undo) in `UndoHistory` (its steps' descriptions oldest first, and the position: how many are applied; `UndoTo(step)` jumps
there by single undos or redos; `UndoHistoryChanged` follows every record, undo, redo and jump; the history remembers the step the front-end saved at, `MarkSaved`,
so `IsDirty` is exact and `UnsavedWorkChanged` tells when it flips; `FileService` and `TemplateFileService` share `DocumentFileService<T>` (Godot.UI) for dialogs, recent files, save and autosave. `FileService` owns the map's file, the
dialogs, the recent files (`RecentFiles`, kept in `EditorSettingsFile`), the questions over unsaved work (`QuestionBox`), the autosave
timer and the recovery offer, and reads and writes through the app's `IMapFiles` (the map format, and `MapAutosaves` in Core.Data:
the autosave folder and its session marker); `CommandPalette` searches the `CommandRegistry` with `CommandSearch`; the user's
`EditorPreferences` are edited in `PreferencesWindow`, kept by `PreferencesStore` and applied by the app, and the user's shortcuts
in its `ShortcutEditor` (the rules in `ShortcutBindings`, Core.Domain.Editing; kept by `ShortcutStore`, put over the defaults by
`CommandRegistry.UseShortcuts`); the F1 help's `HelpWindow` shows the `HelpBook` (Core.Domain.Editing) that `EditorHelp` makes from the
design documents built into Godot.UI, at the page for the hovered control; `EditorWorkspace` holds the
Map and Template pages) and publishes the same kind of events as the game, so editor views are ordinary
subscribers. The session is a facade: edits live in per-area editors (`Terrain`, `Objects`, `Contents`, `Monsters`, `Towns`,
`Heroes`, `MapEvents`, `Players`, `Map`, `Selecting`) over one internal `EditorContext` (scenario, catalog, bus, history, open stroke,
selection). The session owns the `MapSelection` (tiles, objects, heroes, event names); only `SelectionEditor` changes it, publishing
`SelectionChanged`, and it is no undo step; it hears `MapObjectRemoved` / `HeroRemoved` and lets go of what left the map (ADR-457). `MapMover` moves objects and heroes together under placement's rules (`ObjectEditor.Move`,
`HeroEditor.Move`, `SelectionEditor.Move`; `MapObjectMoved`, `HeroRepositioned`). The editor's `SelectionView` draws the selection,
the marquee, the ghost of a move or a paste, and the outline of the brush. `FragmentEditor` (`session.Fragments`) copies the selection
into a `MapFragment` (tiles, corner heights, objects) and pastes fragments with new ids and remapped links; objects are copied
through `IMapObjectCopier`, which the data layer implements with the map format's own codecs (`MapObjectCopier`), so a copy has what
a saved object has. `TerrainEditor` paints sets of tiles (`Brush`: size, shape, line) and flood-fills; `EraseEditor`
(`session.Erasing`) erases by kind. An editor operation made of several edits runs through `EditorContext.AsOneStep` (a refused edit
in it changes nothing and the step is what was done; an operation that must be whole uses `AllOrNothing`). Hero and object ids are given once
in a scenario (ADR-522, ADR-568). `GameState.HighestObjectId` and `HighestHeroId` persist when the newest entity is removed.
Only undoing placement (`EditorContext.RunPlacement`) gives those ids back. Map format 50 defaults a missing hero counter
to the largest id present.
`MapEditorSession.Resize`, `Crop` and `Shift` (ADR-251) give the map a new frame in place: `MapResizer` removes what would be outside
through the other editors, then `GameState.Reframe` makes the same `AdventureMap` object a copy of the reframed one
(`AdventureMap.Reframed`, `TakeFrom`) and moves every object and hero; `CheckResize` / `CheckCrop` / `CheckShift` say beforehand what
would be removed. A map's `Width` and `Height` therefore change only there, before a game starts; on `MapResized` the editor app
builds the map's views again. Stamps are `MapFragment`s in files of their own versioned format (`StampDocument`, `StampSerializer`,
`StampFolder` in Core.Data; the objects are written as the map format writes them).
Scenery has an `Orientation` (ADR-252: mirrored, then 0 to 3 quarter turns clockwise). `MapObject.Footprint` is the shape as the
object lies (`Footprint.Oriented`), and the cell index, the fog's memory (`KnownObject`) and the map view read that, not the
definition's footprint; `ObjectEditor.Rotate` / `Mirror` (`SceneryTurner`) change it, `SelectionEditor.Rotate` / `Mirror` for the
selected scenery. `ScatterEditor` (Core.Generation, beside `EditorMapGenerator`) scatters scenery over an area through the session,
with `SceneryPlacer`'s choice of pieces; it draws from the scenario's random numbers inside
`MapEditorSession.AsOneStep(description, random => …)`, whose undo also puts the generator back.
The object browser's data is `BrowserCatalog` (ADR-253; Core.Domain.Editing), built from the object, creature and artifact catalogs:
`BrowserEntry`s with a `BrowserCategory` (`CategoryOf(MapObjectKind)`, which a test holds against every kind), a group, search words,
terrains and a one-line rule; `Search` ranks them. `EntryEditor` (`session.Placing`) places an entry through the other editors and
`Check` gives the cells for the ghost. The panel is `ObjectBrowser` (Godot.UI); it and the Object tool share a `BrowserChoice`, and
`BrowserLists` holds the rules of the Favourites and Recent lists the editor's settings file keeps.
An object's stand-in model is `PlaceholderModel` (Godot.Shared, ADR-254): a list of `ModelPart`s (boxes, cones, cylinders, spheres,
pyramids and gable roofs, each turned and standing on a tile of the footprint) that `MapObjectsView` batches by shape (each shape's
unit mesh sized by its instance's transform, `PieceMeshes`, lit by `shaders/map_pieces.gdshader`, ADR-529; the look worked out once for a
definition and the way it lies) and
`ThumbnailRenderer` (Godot.UI) renders for the browser in hidden `SubViewport`s, kept as PNG files under the parts' hash. The look of each
kind (a walled town, a mine's hill and adit, the buildings, the scenery kinds) is dispatched by `PlaceholderLooks` to `TownLooks`, `SiteLooks` and `SceneryLooks` (ADR-492); a town's pieces
are scaled to 93 % about its middle (`Kit.ScaleAbout`, ADR-497) so they stay on its footprint.
A creature's or hero's stand-in is `PlaceholderFigure` (Godot.Shared/Art, ADR-466): `FigurePart`s by the creature's tags and role, built
as nodes by `BattleUnitView` and `HeroView` and batched by `MapObjectsView` for a monster with a known creature (a unit mesh per shape
and proportion, ADR-529).
The inspector's forms put their rows into `InspectorPart`s through `InspectorForm.In(part)` (ADR-254); its jump links are
`MapLinks.Of(scenario, thing)` (Core.Domain.Editing), computed from the scenario each time and never stored.
Multi-edit (ADR-255): `ObjectProperty<TObject, TValue>` is one field of one object type, read from an object and written through
the session's editors; `ObjectProperties` lists the fields edited over several objects; `MapEditorSession.EditAll` writes to a
list of objects as one undo step, all or none, and `ObjectsOfOneKind` gives the objects the inspector may edit together. The
inspector's sections take a list of objects (`IInspectorSection.Show`), and `InspectorForm` binds controls to properties with "—"
for values that differ. `PicturePicker` (Godot.UI) is the searchable picture grid that replaces the drop-downs for creatures,
heroes, artifacts, spells and skills; `PickerItems` builds its lists.
Map settings (ADR-256): `MapSettingsWindow` (Godot.UI, Editor.Shell) is an overlay with one tab per settings panel
(`GeneralSettingsPanel`, `PlayersPanel`, `ConditionsPanel`, `BansPanel`, `WeekEventsPanel`, `RumoursPanel`, `TextsPanel`); each panel
edits through the session, so the window adds no rule of its own.
Map content (ADR-257): rumours are `ScenarioRules.Rumours` (`TavernRules.Rumour` picks the week's, the rumour table's `Rumours.OfWeek` on a
map without them, ADR-296), a player's factions `Player.Factions`
(`PlayerFactions`: what the new-game screen offers and what a random choice draws among), an object's name `MapObject.Name` (a town's is
its own name; `ObjectNames` finds an object or a hero by id or name), a hero's `Biography` and `Portrait`. The map format reads an object's
name through `MapObject.WithName`, since `Core.Data` sees only the domain's public members.
Map texts (ADR-258): `MapTexts.List` lists every text of a map with an id; `MapTextEditor.Set` (the session's `Texts`) sets one by
calling the editor that owns it, so the Texts tab adds no rule of its own. `MapTextsTests` checks every string the map file writes.
New maps (ADR-259): the wizard (`NewMapWizard`, Godot.UI) collects a `NewMapSettings` (Core.Domain) for `BlankScenario.Create`, or presets
the `GeneratePanel`; the app opens the result through `FileService.OpenNew`. The empty state
and the Help menu offer the maps of the app's `FileComposer.Samples`: those built in code (`SampleMaps`) and the shipped files (`BuiltInMaps`).
The editor's camera (ADR-260) is `EditorCamera` (Godot.Shared/Cameras), which shares the `MapCamera` base with the game's
`StrategyCamera`, and every camera the math of `CameraOrbit` (ADR-456): it frames an area into the map
view's rectangle (`Frame`); the selection's cells come from `MapSelection.Cells` (Core.Domain); bookmarks are `CameraBookmarks` (Godot.UI).
The editor's minimap (ADR-261) is the HUD's `MinimapWidget` inside `MinimapPanel` (Godot.UI), a footer of the right region; Go to is
`GoToBox` over `MapGoTo` (Core.Domain), whose results are the inspector's `MapLink`s.
The editor's layers (ADR-262) are `MapLayers` in the session (Core.Domain), which the selection and the eraser consult; the shared map
views leave out what `MapViewContext.Hidden` names, and `LayersPanel` (Godot.UI) is the tab that sets them.
The map analysis (ADR-263) is `MapAnalysis` (Core.Domain/Analysis): reach in days through `PathFinder.CostsFor` for a scout that is not
on the map, guard strength, treasure value and the fairness numbers per start; the generator's `MapFairness` takes its guard power
from it.
The editor's overlays (ADR-264) are computed by `MapOverlays` (Core.Domain/Analysis) as tinted tiles or lines with a legend; a generated
map's zones come from `GeneratedZones` (Core.Generation), which lays the zones out again from the map's description. `OverlayView`
(Godot.Shared) draws one as a multimesh, and `OverlaysPanel` (Godot.UI) chooses it, computes it again after edits and shows the legend.
The fairness report (ADR-266) is laid out by `MapReport` (Core.Domain/Analysis: the table and the Markdown with the problems);
`FairnessPanel` (Godot.UI) shows the table, and `MapPicture` (Godot.UI) renders the map top-down in a viewport that shares the map's world
for File > Export.
A play-test (ADR-267) is `PlayTestArguments` (Core.Domain/Game: the game's launch arguments and the setup) with `PlayTestRules` in
`GameOptions.PlayTest`, which `GameSession.Start` and `GameDirector` apply; its cheats are commands. The editor's Test builds the game's
command with `PlayTestLaunch` (Core.Domain/Editing) and starts it from the app; `PlayTestWindow` (Godot.UI) chooses the options.
Single-value edits are `PropertyEdit<T>` commands; an edit to the value already there records no undo step and publishes
nothing. The three tile layers paint through `PaintLayer<TValue, TEvent>`. `BeginStroke`/`EndStroke` merge a drag into
one undo step. `MapValidator` reports what single edits cannot prevent; an issue with a clear answer carries a `MapFix` (ADR-265), data
naming the objects it changes, which `MapEditorSession.Fix` runs on the live map as one undo step. `MapConnectivity` tells where a hero can walk on a fresh
map (through guards and pickups, via gates); the Sim's generated-map check reports the rival towns a player cannot reach.

### Content tables (ADR-071)
`src/Core/data/*.csv` (creatures, heroes, buildings, artifacts, artifact sets, spells, riddles, scenery) are embedded
into Core.Domain; `data/templates` into Core.Data. Apps use the embedded copy (`GameContent`), or designer files via
`--creatures=`-style flags. CSV for flat tables, JSON for nested data. `DataTableSchemaTests` checks each table.

## 4. Godot libraries: constraints
- When a game ends or is replaced, `SessionComposer` disables the retiring scene. `AdventureWorldView.ReleaseResources`
  detaches and disposes each level's generated meshes, instance buffers, private materials and textures before the
  scene is queued for deletion. Shared models and terrain arrays stay available to other scenes. Collection starts
  after tree exit. Temporary editor detachment retains the map (ADR-660).
- Tier 2 projects use `Godot.NET.Sdk` 4.8.0 so source generators and node overrides work.
- Godot attaches scripts by `res://` path, and `[GlobalClass]` types in referenced assemblies are not registered
  (ADR-043). So **library nodes are created from code** (`new HeroView()`) and configured with `Bind(...)`; classes that
  must be attachable in the editor (`[GlobalClass]`, `[Export]`) live in the app project.
- App `.csproj` files state `<TargetFramework>net10.0</TargetFramework>` explicitly (Godot cannot see
  `Directory.Build.props` and would insert `net8.0`).
- View composition (`Godot.Shared/Map`): `MapViewContext` (viewing player, shown level; raises a C# event) →
  `AdventureWorldView` composes per level `AdventureMapView` (the ground uses meshes of 32 × 32 tiles, ADR-207, 8 × 8 in the editor so a stroke rebuilds less, `MapViewContext.GroundChunkTiles`, ADR-693, each tile 3 × 3 squares on the smooth surface, ADR-209, ADR-430, splat-shaded by `TerrainSplat` /
  `shaders/terrain_splat.gdshader`, the tile grid as its overlay, `MapViewContext.ShowGrid`; ADR-183, height blend ADR-200, adventure-only pictures and normal / roughness / occlusion maps ADR-240, glow maps and the pictures shown as painted ADR-473; the layers built side by side on the thread pool from the pictures' imported files, and the shadow cast only by a child mesh of each piece holding its slopes steeper than the week's lowest sun, ADR-534, and in the editor, whose sun casts none, no casters, `MapViewContext.CastsShadows`, ADR-533; a change of heights or terrain rebuilds the chunks, roads, water bed and clutter it reaches once a frame, ADR-533), `MapObjectsView` (viewer's `ObjectMemory`, or live objects
  without a viewer, each drawn from its `KnownObject` alone, a monster's figure and the caption too, ADR-541; object cells grouped by shape or model mesh in squares of 32 × 32 tiles (ADR-425, ADR-529), with bounds fitted to live scenery and wind travel on upload and fixed region bounds for effects and other objects (ADR-588). In play, `SceneryVisibility` supplies the camera and sun to `RegionBatches`. `SceneryCasters` submits the copies whose geometry or shadows can reach the view, using one `MultiMesh` per batch or up to four for close, crowded trees (ADR-703); a pickup's sparkles and a chimney's smoke as instances of such batches too, moved by their shaders (`LastingEffects`), so an object has no node but its caption; the scenery models loaded once for both levels (`SceneryModels`; a tree, forest, bush, dead-tree, mushroom, bones or flower piece and every row with a model of its own drawn from the nature catalog's models as `SceneryDressing` in Core.Domain places, turns, sizes and tints them from the tiles alone, ADR-554), in the texture set `MapViewContext.ModelTextures` asks for (the light copy in a folder's `256/`, the full file where it has none or the copy fails to load, ADR-552), models, the procedural road shader and river textures loaded on demand after terrain setup, ADR-572, and the model files and separate albedos needed by a new viewer or a reveal requested together in groups of up to twelve, ADR-531, ADR-628; captions nearby or under the pointer, `MapViewContext.Pointed`, ADR-208), `GroundClutterView` (`GroundClutter` and `GroundCover` in Core.Domain determine local scatter, grass roots and vine paths from the terrain and known occupancy. The view fits each to the surface and batches by model and 16 × 16 square near the camera. `ClutterModels` shares the baked pack with scenery, ADR-425, ADR-554, ADR-623), `FogView` (a new viewer's mask on the level not shown worked out when that level shows, ADR-531; with the mask it uploads the mask's reach, `FogReach` in Core.Domain, so the fog shader draws nothing on clear ground and reads its blur and its sky only where they show. The terrain shader skips surface shading where that same fading mask guarantees opaque fog and preserves depth there, ADR-530), `HeroView`s, `PathPreview`. Game and editor both use it; the editor builds the shown level before its first frame and the other one a few milliseconds a frame after it (`MapViewContext.BuildsHiddenLevelsLater`, finished at once when that level is shown, ADR-533). Panels live in `Godot.UI`
  (`Hud`, `Setup`, `Editor`, `Battle`, `Debugging`). The game's adventure HUD is `AdventureHud` with its parts (`AdventureMinimap`, `AdventureActionButtons`, `EndTurnQuestionPanel`, its
  screens on `AdventureScreenLayer`; ADR-455; `PictureWarmup` reads and caches the pictures the HUD shows of every person at this screen, a few
  milliseconds a frame after the first frame, so a hot-seat turn handed over reads none, ADR-531); the template editor's parts are in `Editor/Template` (ADR-455); the question card fills
  itself through one `IDecisionBuilder` per decision type (`Hud/Decisions`, ADR-453); the map's and the
  battle scene's clicks and keys are `AdventureInputController` and `BattleInputController` (deployment drags: `DeploymentDragController`);
  the screens before a game share a `SetupScreenHost`. Their texts come from core (`MoveOutcomeText`, `AdventureSpellPrompt`, `DecisionText`,
  `ObjectShopText` in Core.Domain; `SaveSlotText`, `RankingText` in Core.Data, which the app maps onto the panels' view records).
- Assets cannot live in a class library: `EternalWars.Godot.Assets` is mounted into each app as `res://shared/` by
  `tools/link-shared-assets.ps1` (junction, git-ignored).
- **Spacing** (ADR-163): every app calls `UiTheme.Apply()` first, which merges the shared gaps and margins (`UiSpacing`) and the look into Godot's default theme; the map editor calls `Apply(compact: true)` for a smaller font and tighter spacing (ADR-250) (a
  theme on the root window would not reach controls under a `CanvasLayer`). Panels take the theme's spacing instead of their own numbers:
  `AddHeading` for a section, `WithCellGap` for a row of slots, `Screens.UseOpaqueBackground` / `CenterAsScreen` for a screen over the map,
  `Screens.UseMenuPanel` for one over the main menu's picture; code that places controls itself uses `UiSpacing.ScreenEdge`. Least sizes
  come from `UiSizes` (ADR-459): a role's size by name, any size through `UiSizes.Width` / `Height` / `Size` / `Square`, which scale by
  `CompactScale` in the editor's compact variant; font sizes from `UiFonts`' scale by role.
- **Texts** (ADR-471, ADR-496, ADR-756, ADR-773): the lines the screens write come from text tables in Core (`TextTable`, `TextCatalog`; one CSV per language
  in `src/Core/data/text`, English the fallback; CLDR plural forms by `PluralRules`). `Texts.Key("…")` hands a key to a Godot control,
  which `TextTranslation` (Godot.Shared: one `Translation` of keys to the chosen language's lines, the engine's locale kept `en`) shows
  and redraws when the language changes; `Texts.Line` / `Texts.Plural` make a finished line with arguments. A control that stays and
  shows more than one key writes its text again through `Rewritten` (a button's label: `WithLabel`), and a view that is never opened anew
  (the map's and the battle's HUD, the game menu) refreshes on a language change (`RefreshScheduler.OnLanguage`, `WhenLanguageChanges`);
  a window's lines change when it is next opened. The language is a setting
  (`InterfaceSettings.Language`); rules never read it, and the sim and the tests run in English. A rule gives its reason as a `KeyedLine`,
  which the screen writes out. A new sentence is a key with arguments, whole in one line, with no plural made by adding an "s".
  The shipped content stays English in the state, in files and on the wire. A line's arguments, the engine and `Texts.Shown` look its
  names and texts up in [the language's words](content-authoring.md#languages) where they are shown.
  [What stays English](content-authoring.md#text-tables) is listed with its reasons in `UiSourceScanTests`.
- **Look** (ADR-191, ADR-223): `UiTheme` holds the colours (panels, frames, buttons, text tints such as `TextCaution` or `IssueError`) and
  one dim behind every window (`WindowDim`) and the dimmed modulates (`Dimmed…`); panels name a token instead of a literal, and `ThemeTokenTests`
  fails on a literal font size, dimmed white or least size in a panel (ADR-459). Drawing code (the battle board, the template graph's zones and connections) keeps its own palette. The editor's high contrast
  (ADR-277) switches a running UI through `UiTheme.Apply`: editor panels take their frames and quiet text from the theme's variations
  (`RegionPanel`, `DialogPanel`, `CardPanel`, `TilePanel`, `PagePanel`, `QuietLabel`), never from stylebox or colour overrides, so they
  follow the switch.
- **Frames** (ADR-310, ADR-543): a `BevelFrame` draws the bevel behind its control with `shaders/ui_bevel.gdshader`. Every frame of a kind
  (panel, slot, button) shares one material; a frame's size, fill, state and seed are the shader's instance uniforms, set on its canvas
  item only when they change, so a redraw that changes nothing sets nothing. Godot keeps a block of its
  global shader buffer for every canvas item with instance uniforms: 4,096 frames alive at the buffer's default size
  (`rendering/limits/global_shader_variables/buffer_size`; the game holds about 550, the editor under 50), and past that it logs an
  error, which fails a smoke scenario, and draws the frame with the shader's defaults. `ThemedBevels` gives the controls drawn with a themed box
  their frames: it looks at a control once at the end of a frame however often its theme changed in it, and passes over a control whose box
  has not changed. A part that looks at every node entering the tree registers with `TreeWatch` (Godot.Shared) for the type it wants, and
  leaves it on leaving the tree, instead of handling the tree's `node_added` itself (`UiSourceScanTests` holds it to that): the bevels, the click under every button and the
  status bar's short tooltips.

## 5. Threading model
Single-threaded on Godot's main thread; `EventBus` is deliberately not thread-safe. Heavy work may later run on a
background thread against a **copy** of the state, returning commands to apply on the main thread.

## 6. Solution layout
```
global.json                     .NET SDK 10, Godot.NET.Sdk 4.8.0, MTP test runner
Directory.Build.props/.targets  shared settings + architecture guard
src/Core/data/                  content tables, templates and shipped map files, embedded at build time
src/Core/EternalWars.Core.*/    Tier 1; namespaces follow folders
src/Godot/EternalWars.Godot.*/  Tier 2
src/Apps/EternalWars.*/         Tier 3: project.godot + Main.tscn/Main.cs
tests/EternalWars.Core.Tests/   TestWorld, TestBattle, SessionCommands helpers
tools/                          link-shared-assets.ps1, smoke-godot.ps1, smoke/ maps, perf-editor.ps1, perf-game.ps1, build-release.ps1, map-pictures.ps1, EternalWars.Tools.Sim, EternalWars.Tools.Maps
.github/workflows/ci.yml        checks on main and on pull requests; the jobs are described in docs/technical/ci.md
```
