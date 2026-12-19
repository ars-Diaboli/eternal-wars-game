# Code review (2026-12-18)

## Summary

Eternal Wars is in strong shape for a 250k-line codebase: the build and the tests enforce its tier rules, command log, event bus and determinism, and I found no shortcut that breaks them. The risks left sit where those guardrails do not reach. They are LAN robustness and fog-of-war leaks, path search cost on gated maps, video memory kept after a game, and a few latent paths where a refused or re-entrant command leaves the state and the command log out of step.

The review found 5 high, 25 medium and 32 low findings, plus 14 smaller gaps. The rules engine itself has no high-severity bug; the two high bugs are in LAN play.

| Area | Verdict | Most important finding |
| --- | --- | --- |
| Rules engine (session, paths, fog, AI) | Sound; no hash-order, culture or clock leak found in the rules | C1: path search falls back to plain Dijkstra on every gated map |
| Gameplay rules (battles, towns, objects, editing) | Careful 64-bit arithmetic, deterministic tie-breaks, budgets on map events and undo | B8: the AI hero stops casting while one of its faster stacks is held |
| Generation and file formats | Atomic writes, raw-JSON migrations, fuzzed readers | B11: a briefly locked ranking file wipes the hall of fame |
| LAN | Strict message reading, frame and rate caps, no game state off the main thread | B1: a dropped player freezes the game for everyone |
| 3D rendering | Region MultiMeshes, chunked ground built off-thread, budgets tracked | M1: the old map's video memory waits for the garbage collector |
| UI and apps | Lifetime rules enforced by source scans, background analysis done right | B7: F9 silently leaves a LAN game, even mid-battle |
| Build, tests and CI | 3,336 test methods, size and complexity ratchets, pinned AI work counts | Q1: CI never runs the Godot apps |

**Scope and method.** I read all of `src/` (about 180k lines of C#, 41 shaders) and the build, CI and tests at commit `dc222a04`. Five reviewers worked in parallel, one per area, and I re-checked the high findings and most medium ones against the code. Nothing was built, run or profiled: costs are estimates from code paths and data sizes, and "plausible" in the text marks what needs a measurement. Paths below are under `src/`, without the `EternalWars.` prefix. Four earlier reviews are in `docs/papers` (`code-review-2026-11.md`, `refactoring-plan-2026-11.md`, `code-health-plan-2026-11-29.md`, `code-health-plan-2026-12-11.md`). Their fixed items do not come back here; four findings touch items still open in the fourth review, and the text says so (B1, C3, M2, R1).

## Architecture and SOLID

**Disposition, 2026-12-18.** The table records the reviewed revision. [ADR-640](../../memory-bank/decisions/architecture.md#adr-640-review-boundaries-for-rules-and-views-2026-12-18) records the implementation decisions.

| Findings | Implementation and checks |
| --- | --- |
| A1, A5–A7 | The architecture guard inspects compiled calls from AI, presentation, cursors and settings. The Domain analyzer bans parallel loops outside the two rendering calls. Starting play freezes map edits. Front-ends read through `SessionQueries`. Tests pin calendar order and compare simultaneous turns under different watches. |
| A2 | Protocol 10 uses one streaming writer for payloads and hashes. Pieces, nested values, commands, battles and events have explicit member lists and logical wire keys. Foreign heroes and towns use restricted views. Peers must match schemas. See [follow-up checks](#follow-up-checks). |
| A3 | The v39 relief algorithm and v52 footprint table are snapshots with golden tests. Unknown custom sites reserve their origin. The old file cannot supply their full shape. The v48 shallow bed uses the historical height. |
| A4, A9 | `RegionBatches` owns the deferred uploads. Woods and yards own their dressing state. The scenery table supplies wood and tussock roles. Game and editor install named camera actions. `SpellAiming` and `StepAudio` have engine-free tests. |
| A8, A10 | An ordered building effect registry handles visits and construction. Map event handlers receive operations instead of services. A guard checks shader terrain indices. The architecture guide explains battle refusals, and adventure analysis now returns `AdventureReachMap`. |

**Verification.** The solution built cleanly. The review changes passed 5,315 tests, including 129 guard checks, in an isolated snapshot based on `4b7d7952`. Rendered checks covered the map and editor cameras, nature, 3D battle and battle zoom.

**Original assessment**

The architecture holds. Core never sees Godot, commands are the only way to change a game, events are past-tense records published after the change, and the November god classes are split behind registries with completeness tests. What remains are boundaries the build does not enforce: the AI and presentation code compile inside the rules assembly, the LAN wire format is the Domain's private field layout, and old-map migrations call today's code. Single-responsibility pressure has moved to the views (A4, A9); open/closed gaps are in building effects (A8).

| ID | Finding and impact | Where | Severity | Fix |
| --- | --- | --- | --- | --- |
| A1 | The AI, presentation, cursors and settings compile into `Core.Domain`, so they can reach `internal` mutators (`MoveTo`, setters, `state.Random`). "Change the game only through `Execute`" holds by discipline; the AI complies today. `Parallel` is not banned there either (`ShownRelief` uses it, safely, for rendering only). | `Core.Domain/AI/*`, `Presentation/*`, `Map/ShownRelief.cs:241,271` | Medium | Move the AI to `Core.Ai` and presentation to `Core.Presentation` on Domain's public API, or add an `ArchitectureTests` rule; ban `System.Threading.Tasks.Parallel` for the rules |
| A2 | `StateCodec` serialises every field by reflection (`BindingFlags.NonPublic`), with `[NonSerialized]` as the only opt-out, so the LAN protocol is the Domain's private layout: renaming a field changes the wire. Its two writers (`Write` builds the payload, `Stream` feeds the change hash) must stay byte-identical. | `Core.Network/StateCodec.cs:296-470`, `:774` | Medium | Opt-in view types per viewer (foreign hero, foreign object, own piece), as `GameView` and `PlayerView` already are; keep only the streaming writer |
| A3 | Map migrations call live code: the v39 step rebuilds heights with today's `ReliefShaper`; the v52 step compares against today's mine footprint and the built-in catalog, so modded content is ignored. A later change to either silently changes how old maps upgrade. | `Core.Data/Maps/MapMigrations.cs:116-172`, `:265`, `:287` | Medium | Freeze each step: copy the constants and tables it needs into it; add a golden-output test per step |
| A4 | `MapObjectsView` is 1,491 lines in 6 partials that share all state, and the most-changed Godot file (47 of the last 400 source commits). It handles object lifecycle, region batches and uploads, captions, canopy, river banks, yards, bedrock, banners, smoke and glows. Kinds are recognised by id prefix (`IsWood`, `IsTussock`). | `Godot.Shared/Map/MapObjectsView*.cs`; `AdventureMapView.cs:291-382` | Medium | Extract `RegionBatches` (the keyed `CellBatch` set and deferred upload) and per-dressing drawers behind `Add(KnownObject, cells)`; read roles from the catalog, not from id strings |
| A5 | `AdventureMap.SetTerrain`, `SetRoad`, `SetRiver`, `SetCorner` and `SetStartZone` are public (Data and Generation need them), so `session.State.Map` can change with no command, event or `ChangeStamp` bump. `SetRoad` and `SetRiver` do not bump `Revision` either. | `Core.Domain/Map/AdventureMap.cs:92-169` | Low | Make them `internal` with `InternalsVisibleTo` for Data and Generation, or freeze the map after `Start()` |
| A6 | The watched turn, a view setting that is not logged, lives in `TurnSlots`. Outside an acting scope it decides which slot `CurrentPlayer`, `Battle` and `PendingDecision` mean, and `Pump`/`Settle` after `StopActing()` in `EndTurn` run on it. No divergent case found. | `Core.Domain/Game/TurnSlots.cs:45-48`; `Turns/SimultaneousDayCoordinator.cs:90-96` | Low | Keep `Watched` in the session or the view; make rules code outside an acting scope name its slot |
| A7 | `GameState` has about 60 members, and the "queries" given to front-ends are whole services, mixing command and query surfaces. The `ITurnPhaseParticipant` order, which fixes the random draws, is an anonymous array literal guarded only by pinned digests. | `Core.Domain/Game/GameState.cs`; `GameSession.cs:216-266` | Low | Read-model facades for front-ends; a named participant list with a test that pins its type order |
| A8 | Building side effects dispatch on id strings (`MageGuild`, `WarLodge`, schools, unique buildings) in 2–3 places, while spells, map event actions and checks use ADR-219 registries with completeness tests. The map event handler context gives every handler six services. | `Core.Domain/Towns/TownConstruction.cs`; `TownVisitService.cs`; `MapEvents/MapEventService.cs` | Low | An `IBuildingEffect` registry keyed by building id, with a completeness test; narrow contexts for new handlers |
| A9 | Input and rules sit in views. Shared cameras and the battle view read keys directly (`Key.W`, `Key.Q`, the wheel) and never use `InputMap`, so keys cannot be rebound. `BattleHud` (845 lines) holds the spell-aiming state machine beside layout and log. The game app's `AudioComposer` holds the hearing radius and falloff rules. | `Godot.Shared/Cameras/MapCamera.cs:136-185`; `Godot.UI/Battle/BattleHud.cs`; `Apps/EternalWars.Game/AudioComposer.cs` | Low | Named actions from the app, or `Pan`/`Turn`/`Zoom` methods the app calls; an engine-free `SpellAiming`; audio rules in a tested service |
| A10 | Unchecked duplication: the ground shader repeats the `TerrainType` numbering as constants (`DIRT = 1` … `COAL_MINE = 20`) with no test. Battles use two refusal conventions (`string?` in `BattleEngine`, `CommandRefusedException` elsewhere). Two public `ReachMap` types exist. | `shaders/terrain_splat.gdshader:261-279`; `Core.Domain/Battles/BattleEngine.cs`; `Analysis/ReachMap`, `Battles/ReachMap` | Low | Upload per-terrain tables as uniforms, or test the shader against the enum; document the refusal boundary; rename one `ReachMap` |

## Bugs and correctness risks

**Disposition, 2026-12-18.** The findings below describe the reviewed revision. The implementation addresses B1–B18 and the fourteen smaller gaps. The owner selected the full [MP-5 proposal](../../memory-bank/decisions/multiplayer.md#adr-638-lan-reconnection-and-client-saves-2026-12-18).

| Findings | Implementation and limits |
| --- | --- |
| B1–B3, B7, B10 | Protocol 10 uses empty heartbeat frames every five idle seconds and a twenty-second receive timeout. A fresh token lets a running client reclaim its seat at the same address. Hosts opt in to live saves. Finished games permit client saves. The feed removes movement counters, box contents, hidden guard details and other heroes' visit histories. F9 checks play state and asks before leaving a LAN game. Transient resets no longer end acceptance or announcements. See A2 for the view contracts and C2 for the remaining feed work. |
| B4–B6, B16, B17 | The session rejects nested commands and treats refusal after an event as a rule failure. The extended refusal check includes fog, memory, player and turn flags, and box collections. Digest 5 uses invariant formatting throughout. Versions 1–4 retain their original formatting. A second question cannot replace a pending one and battle completion closes only a battle question. |
| B8, B18 | Battle copies preserve the round in which each side considered a cast. Enemy reach expires on a session change. The two generator v39 benchmarks kept their command counts and digests. Correctly rechecking routes after moves added 43 enemy reach calculations in Duel and 37 in Free for all. |
| B9, B13, B14 | Artifact commands reject unknown IDs. Campaign handoff filters missing creatures, spells and artifacts. Stack counts, experience and resource arithmetic saturate. A failed planned swap is an invariant failure. |
| B11, B15 | Ranking updates skip unreadable and newer files and preserve damaged files separately. The record loader and the streaming label reader reject newer saves and replays. |
| B12 | Inspector and event variable numbers commit on submission, focus loss or a pause in stepping. A held arrow stays active until release. Refused edits show their reason on the status bar and refresh from the model. The panels still rebuild after a committed edit. |

**Smaller gaps.** Building requirements must succeed before construction continues. A missing caravan source loses the caravan. Failed editor groups undo their edits and restore randomness. A second start fails, logged lists are snapshots, and unsafe mirror coordinates are refused. Autosave rotation replaces the current file with a backup in one operation. Editor settings use atomic writes, background autosave reports failures, and inaccessible save deletion refreshes the list. An invalid reward leaves its chest pending. Tree subscriptions reconnect on re-entry. Discovery probes individual LAN subnets. The simultaneous rewind verifies the record against the live state and replays the full history before truncating it. End-turn refusals reach the HUD and hidden hints are acknowledged through deferred app input.

**Verification.** The solution built without warnings. All 5,300 tests passed, including socket heartbeat, rejoin, save policy, stale reach, casting, refusal, file-version and rollback cases. The invariant review and project guard ran. Five rendered scenarios passed. Inspected the LAN save option before and after toggling, quick load, the prologue with hints disabled, inspector selection and event form typing. A physical Wi-Fi dropout, multi-adapter discovery and LAN quick-load confirmation still need a two-machine playtest.

### Original findings

The two high-severity bugs are both in LAN play: a dropped player freezes the game (B1), and any client can read the whole game from its own save (B2). On the rules side the important risks are latent: paths where a refused or re-entrant command leaves the state and the command log out of step (B4, B5). That would break saves, replays and LAN sync, and today the check for it runs only in tests (B6).

| ID | Finding and impact | Where | Severity | Fix |
| --- | --- | --- | --- | --- |
| B1 | Dead LAN links are never detected: there is no ping, keepalive or read timeout. `ReadExactly` blocks for ever, and the send timeout fires only once the kernel buffer fills. A half-open link keeps its seat, so the player cannot rejoin ("every colour of this game is taken"), the game does not pause, and the host cannot hand the colour to the computer. A Wi-Fi drop or a laptop going to sleep hangs everyone. The fix goes against ADR-203 (a seated client has no timeout) and ADR-230 (an idle link is never timed) and meets the fourth review's open owner choice on idle-link limits: MP-5 asks. | `Core.Network/Connections.cs:240-280`; `SeatManager.cs:80-84`; `PausePolicy.cs:25` | High | An application ping every \~5 s and close after \~15–20 s of silence (or `SO_KEEPALIVE` with short intervals); a per-seat rejoin token that replaces a stale link |
| B2 | Any LAN client can see through the fog. `RecordRequest` returns the host's full record (start map, seed, every player's commands) every 5 s, and the client stores it as a normal save that loads locally. That makes the fog filtering in `PlayerViewFeed` and `StateCodec` moot against anyone who presses F5 and loads. ADR-196 accepts it as fine on a LAN; MP-5 asks again. | `Core.Network/GameHost.cs:392-394`, `:453-470` | High | Make client saves a host option, off by default, or allow them after the game ends; or keep the record on the host and give the client a resume token |
| B3 | The view feed leaks hidden data. Visible objects go out whole: `PandorasBox.Contents`, exact guard counts and dispositions, visit logs. The hero's internal `MoveCounter` goes out too, so any step by any hero, even one in fog, re-sends every visible hero to every client. A client can count enemy steps; a modded one reads box contents. | `Core.Network/StateCodec.cs:774`; `PlayerViewFeed.cs:152-169`; `Core.Domain/Heroes/Hero.cs:51` | Medium | Now: `[field: NonSerialized]` on `MoveCounter` and similar fields; then per-viewer projections (A2) |
| B4 | A refusal after a change is caught only under the test switch. Rule handlers look up event ids with `GetHero`/`GetObject`, which throw `CommandRefusedException`; the bus rethrows it as itself, and `Execute` returns Rejected without logging the command. The live state then holds a change the log does not, so the save or replay fails its digest and LAN clients diverge. No current trigger found. | `Core.Domain/Game/GameSession.cs:370-385`; `Core.Events/EventBus.cs:63-66`; `Visibility/VisibilityService.cs:73-143` | Medium | Count the events published during the handler: a refusal after any of them is an `InvalidOperationException` (cheap enough for production); use `Find*` in handlers |
| B5 | `Execute` from inside a view handler is explicitly allowed (`ViewFailures`), but the inner command is logged before the outer one. Its events queue behind the outer event, so fog is not revealed during its walk, and its `Settle` runs before the rules hear its events. Replaying the log at top level gives a different game. No current caller found. | `Core.Domain/Game/ViewFailures.cs:15`; `GameSession.cs:375-395` | Medium | Refuse a re-entrant `Execute` while a command runs or the bus dispatches, or queue it after the outer command; fix the comment |
| B6 | The refusal check sees only digested state, and the digest leaves out rule inputs: fog (explored and in sight), `ObjectMemory`, `Player.IsHuman`/`TookPart`/`HadTown` and the day's done and begun turns. `BoxContents` prints type names for its collections. A refusal that changes fog or memory passes `CheckRefusals`, and a real desync shows only once it reaches digested state. | `Core.Domain/Game/GameStateDigest.cs:57-133`; `Objects/PandorasBox.cs:123` | Medium | A fuller debug description for `CheckRefusals` (fog bitset hashes, memory ids and looks, player flags), or these in digest v5; a real `PrintMembers` for `BoxContents` |
| B7 | F9 quick load has no guard (F5 has one): it stops the network and loads, so one key press ends a LAN game for everyone without a prompt, and it also fires mid-battle, in the replay viewer and on setup screens. ADR-196 chose no question on a quick load; MP-5 asks again for a LAN game. | `Apps/EternalWars.Game/Main.cs:267-272`; `SaveComposer.cs:111-120` | Medium | The same guard as F5, plus a confirmation while a network session is active or progress since the last save would be lost |
| B8 | The AI hero skips casting. The look-ahead cast is weighed only on the side's first turn of a round, tested as "every other own stack is still queued". A stack whose turn passes (blind, stasis, terror, bad morale) leaves the queue, so when it is faster than the side's first actor the hero weighs no spell that round, for as long as the spell lasts. A stack summoned or raised mid-round does the same for that round. Affects the strongest AI level, quick combat and the auto-combat preview. | `Core.Domain/Battles/BattleAiCasting.cs:44`, `:131-133`; `BattleRounds.cs:100-128` | Medium | Record `CastWeighedRound[side]` explicitly (copied in `Copy()`); tests with a blinded first stack and a summon |
| B9 | Unknown artifact ids crash `Execute` instead of being refused: `Assemble`, `TakeApart`, `Equip` and `Give` call `ArtifactCatalog.Get` first, which throws `KeyNotFoundException`. A stale id from a LAN peer on other content, a replay or a tool takes the host down. Carried campaign heroes are not checked against the next map's catalogs either (plausible crash at scenario start). | `Core.Domain/Artifacts/ArtifactService.cs:273`, `:301`, `:343`, `:439`; `Campaigns/CarriedHeroService.cs` | Medium | A `RequireArtifact` helper that refuses; a test running every artifact command with an unknown id; filter carried items by the new catalogs |
| B10 | One transient socket error stops the host accepting players for good: the `catch` for `SocketException` wraps the whole accept loop, and Windows throws `ConnectionReset` when a client resets before the accept completes. The loop is fire-and-forget, so nobody is told. The discovery announcer stops the same way. | `Core.Network/Connections.cs:332-363`; `LanDiscovery.cs:139-146` | Medium | Catch `ConnectionReset`/`ConnectionAborted` per accept and go on; stop only when stopped; report a fault to the host |
| B11 | A briefly unreadable ranking file wipes the table. `Load` returns an empty ranking on an I/O, access or JSON error; `AddGame` inserts the new rows into that and saves, orphaning every old replay. A file from a newer build loses its unknown fields the same way. `ProfileRecordsFile.LoadToUpdate` already guards this; the ranking does not. | `Core.Data/Records/Ranking.cs:78-129`, `:193-212` | Medium | `LoadToUpdate` semantics: skip the write when the file is unreadable or newer, move a corrupt file aside |
| B12 | Editor fields fight the user. Every spin-box step or toggle in the inspector and events panel is one undo step and a full panel rebuild that frees the control mid-gesture, so holding an arrow, scrolling or typing "150" floods the history and drops focus. A refused edit only reaches the Godot console, and the control keeps the refused value. | `Godot.UI/Editor/Inspector/InspectorForm.cs:235`, `:322-326`; `InspectorPanel.cs:55`; `EventsPanel.cs:570-618` | Medium | Commit on Enter or focus loss (or one `AsOneStep` per gesture); update controls in place with `SetValueNoSignal`; show refusals in the status bar and restore the old value |
| B13 | Some integer sums do not saturate: `Army.TryAdd`, hero experience, `ResourceSet` `-` and `*` (while `+` clamps). A map event can pass `int.MaxValue` into `TryAdd`; the stack count wraps and the constructor throws inside `MapEvents.Pump()`, after the command is logged, so replaying the save fails the same way. | `Core.Domain/Armies/Army.cs:79`; `Heroes/ProgressionService.cs:33`; `Economy/ResourceSet.cs:61-65` | Low | Saturating adds through `long`, the same clamping in all three operators |
| B14 | `PutOn` refuses after it has changed state: in a swap it unequips and publishes `ArtifactUnequipped`, then throws "does not fit" if `Wear` fails. Reachable only when `Fit` and `Wear` disagree; `WearPlanned` treats the same case as a bug. | `Core.Domain/Artifacts/ArtifactService.cs:380-396` | Low | Throw `InvalidOperationException` as `WearPlanned` does, or check fully before the swap |
| B15 | Saves and replays have no newer-version guard (maps, templates and campaigns do), and unknown members are ignored. A save from a newer build loads with fields dropped and fails later as "replay diverged", pointing the user the wrong way. | `Core.Data/Records/GameRecord.cs:26`, `:304-311` | Low | Refuse `FormatVersion > CurrentFormatVersion`, also when listing saves |
| B16 | The digest depends on the machine's culture in places: nested interpolations and some `ToString()` overrides format with the current culture (a test pins this), and no app pins the culture. A negative number there written on an sv-SE machine uses U+2212, so the same save digests differently elsewhere. | `Core.Domain/Game/GameStateDigest.cs` (nested strings, lines 129-195); `tests/.../Domain/DigestStreamTests.cs:87` | Low | Format nested parts with `FormattableString.Invariant` or pin `CultureInfo.DefaultThreadCurrentCulture` in the apps |
| B17 | `DecisionSteps.Ask` overwrites a pending decision without a check, and `BattleAftermath.Finish` resolves whatever decision is pending. A decision raised while a battle ends would be dropped or resolved in place of the battle's. | `Core.Domain/Decisions/DecisionSteps.cs:25`; `Battles/BattleAftermath.cs:129` | Low | Throw when a decision is already pending; resolve only a `BattleDecision` in `Finish` |
| B18 | The AI's threat cache goes stale within a turn: it is keyed on the enemy's id and position and cleared only when the object count changes, but its reach treats every hero as a wall, so the AI's own moves change it. A long-lived AI and a fresh one (after loading) can play the same state differently. | `Core.Domain/AI/ThreatMap.cs:24-28`, `:71-91` | Low | Key the cache on `ChangeStamp` |

**Smaller gaps**, each low severity:

- `BuildHandler` stops at depth 32 on the requirement but still raises the building (`MapEvents/Actions/BuildHandler.cs:25`).
- A caravan's missing source throws a refusal inside the end-of-day phase (`Towns/CaravanService.cs:87-88`).
- `EditorContext.AsOneStep` records a partial step on an exception, without the random state.
- `GameSession.Start()` draws placeholders, the Grail and rolls again if called twice (`Game/GameSession.cs:286`).
- Logged commands keep caller-owned lists (`TransformCreaturesCommand.Orders` and others, `Commands/GameCommands.cs:83,194,240`).
- `ArrangeMirror` loops for ever on a template coordinate of 2^53 or more (`Core.Generation/TemplateEditorSession.cs:546-549`).
- Autosave rotation is two moves, so a crash between them leaves no current autosave (`Core.Data/Records/GameSaves.cs:64-116`).
- The editor's background autosave catches only some exceptions, and its settings file is rewritten in place on every placement (`Godot.UI/Editor/Shell/DocumentFileService.cs:236-250`, `EditorSettingsFile.cs:29`).
- `ResolveTreasureChest` accepts an undefined reward value, grants nothing and still removes the chest.
- Deleting a save catches only `IOException`, so an access error skips the list refresh (`Godot.UI/Hud/GameMenuPanel.cs:322-335`).
- Seven views unsubscribe on `TreeExiting` but subscribe only in `Bind`, so a reparented panel goes deaf (`Editor/OutputPanel.cs`, `Hud/AdventureMinimap.cs:70`, others).
- Discovery sends only to 255.255.255.255, which Windows routes out of one interface, so Hyper-V, WSL or VPN adapters hide hosts (`Core.Network/LanDiscovery.cs:184`).
- A replayed simultaneous day is never compared with the live state (`Core.Network/SimultaneousDayRewinder.cs:16-21`).
- `TurnPanel.EndTurnNow` ignores its `CommandResult`, and `DecisionPanel` answers hint decisions from the view when hints are off (`Godot.UI/Hud/TurnPanel.cs:100`, `DecisionPanel.cs:213`).

## Code quality and maintainability

**Disposition, 2026-12-19.** The findings below describe the reviewed revision. See
[ADR-652](../../memory-bank/decisions/architecture.md#adr-652-rendered-ci-and-deterministic-checks-2026-12-19).

- **Q1–Q2.** CI now runs rendered smoke scenarios for all three apps and checks scene budgets. Windows runs
  the suite in Swedish, the simulator self-test and a seeded map. The nightly probes require a
  [configured GPU runner](../technical/development.md#continuous-integration).
- **Q3.** A controllable clock drives heartbeat and stalled-write tests. Generation tests check work counts.
  The simulator retains speed limits.
- **Q4.** Both mill meshes and their light variants carry the axle in UV2. A dedicated shader rotates only
  marked triangles. Mesh tests and the `game-mills` scene cover the contract.
- **Q5–Q6.** Movement, caravans and AI share integer diagonal rounding with midpoint tests. The editor checks
  artifact loadouts through the same validation path as equipment changes without catching unrelated exceptions.
- **Q7.** The inspector uses catalogue names and translated templates. Its literal-text allowance is gone.
  LAN setup, lobbies, chat, pause, joining, saved games and save status also use the catalogue. Other screens remain on the localisation roadmap.
- **Q8.** CA1854, CA2016, CA1849 and CA1310 are enabled with no new suppressions.

Day-to-day quality is high, and it is enforced rather than hoped for. Warnings are errors, there are no TODO, HACK or FIXME markers, no `async void`, and the core's two blocking waits are deliberate (C7 covers one). Catch-alls are narrow or record the exception, every user file is written atomically, and file, class and method sizes only go down (5 files still above 800 lines, 13 complexity suppressions). The gaps are in what these checks cannot see: Godot code that never runs in CI, a few hard-coded art details, and tests that lean on timing.

| ID | Finding and impact | Where | Severity | Fix |
| --- | --- | --- | --- | --- |
| Q1 | CI builds the Godot projects but never runs them. The smoke scenarios, `perf-game.ps1`, `perf-editor.ps1` and the budget overlay run on a developer's machine, and the active context lists more than a dozen scenes still to check by hand. About 74k lines of Godot code are covered only by source scans, so rendering, UI and input regressions can reach `main` unseen. | `.github/workflows/ci.yml`; `tools/smoke-godot.ps1` | Medium | A CI job that runs a few smoke scenarios headless (failing on script errors and the budget lines), and the perf counts nightly on a fixed machine |
| Q2 | CI is Linux-only, while the game ships on Windows and LAN games mix machines. The determinism self-test and the generated-map plays never run on Windows or under another culture (see B16). | `.github/workflows/ci.yml` | Low | A Windows leg for the tests and `sim selftest`; one test run under `sv-SE` |
| Q3 | Some tests depend on time: network tests poll with `Thread.Sleep` and assert on `Stopwatch` (200 frames sent in under 2 s, 600 ms sleeps for send timeouts), and a generation test asserts under 30 s. The margins are generous, but shared CI runners are noisy. | `tests/.../Network/NetLimitsTests.cs:240-269`, `:741`; `LanGameTests.cs:585`; `Generation/ObstacleFillerTests.cs:360` | Low | Inject a clock into `TcpConnection`'s timeouts; keep tests count-based like `WorkCountPinTests` and leave speed limits to the CI sim steps |
| Q4 | The windmill and watermill animation keys on vertex coordinates of two specific models (`VERTEX.z > 3.96 && VERTEX.z < 4.42`, `hub = vec2(0.0, 5.691)`). Re-exporting or simplifying those GLBs breaks the sails silently, and the branch runs for every foliage vertex. | `Godot.Assets/shaders/foliage.gdshader:50-79` | Low | Split the moving parts into their own surface, or mark them with vertex colour or UV2 |
| Q5 | The diagonal move cost is `(int)Math.Round(cost * 1.41)`: banker's rounding on an inexact double (50 becomes 70, 250 becomes 352). It is copied in three places, two of them AI estimates that can drift from the real cost. | `Core.Domain/Heroes/MoveResult.cs:107`; `Towns/CaravanRules.cs:369`; `AI/AdventureAi.Spells.cs:138` | Low | One integer helper or table that reproduces today's values, pinned by a test |
| Q6 | `HeroEditor` validates by catching `InvalidOperationException`, which also catches `CommandRefusedException` (it derives from it) and real bugs. | `Core.Domain/Editing/HeroEditor.cs:206` | Low | A `TryValidate` path |
| Q7 | UI text is mostly not ready for translation: about 445 literal `Text = "…"` assignments, 132 literal tooltips and 153 interpolated status lines; 36 of 279 UI files use `Texts.*`. The inspector shows a C# type name to users. Already on the roadmap (ADR-496). | `Godot.UI/**`; `Editor/InspectorPanel.cs:149` | Low | Continue screen by screen and tighten the `LiteralEnglishFiles` ratchet; fix the type name first |
| Q8 | The analyser set is curated for performance and culture, but leaves out a few cheap rules: CA1854 (89 `ContainsKey` calls to review for double lookups), CA2016 (pass cancellation tokens on), CA1849 (sync calls in async code) and CA1310 (string comparison). | `.editorconfig` | Low | Turn them on as warnings and fix or suppress |

The tests are a strength in their own right: `TestWorld` ASCII maps, `CheckRefusals` on every test game, fuzzed hostile files, pinned format samples and generated-map hashes, and AI work counts that fail exactly when a search is added or a cache is lost.

## Algorithmic complexity

**Disposition, 2026-12-19.** The tables below describe the reviewed revision. See
[ADR-655](../../memory-bank/decisions/architecture.md#adr-655-bounded-searches-and-frame-work-2026-12-19).

- **C1.** A* considers the direct walk and an optimistic chain of gates. Both search types cache tile rules.
  The hover cursor gets travel days from one lazy flood per selected hero and change stamp. Drawing a route still uses A*.
- **C2.** The host updates remembered and visible objects from events, including last-seen dates, and retains
  a full-scan comparison in tests. Other players’ battle actions avoid broad refreshes. Battle aftermath still
  refreshes visible pieces. Changed pieces reuse the bytes produced for hashing.
- **C3.** Exploration reads the cost map’s cached rules in breadth-first order. Fully explored maps skip the walk.
  After a large fruitless search, an ungated map can cache the absence of a terrain frontier until exploration
  or terrain changes. Temporary blockers cannot establish that absence. The director yields between heroes.
- **C4 and C8.** New saves put the version and label before map and command data. The old label order still reads.
  The map version probe stops at the root version and leaves validation to the deserializer.
- **C5.** The preview simulates a private battle copy on a worker. In one local Release run the seven-stack-per-side
  castle siege preview took 170 ms. Its winner and casualties matched quick combat and the original digest did not change.
  This is a measurement of one fixture, not a time limit.
- **C6.** A detour beyond reach triggers the blocked-route return. Longer open routes credit travel already completed.
  Old records retain earlier travel rules, including gate tie order. On `ffa-8` at 128, seed 1, 14 days,
  legacy travel produced 683 commands and current travel produced 704. The new game replayed successfully.
- **C7.** Each attempt runs fairness inline after relief. The Release simulator generated `ffa-8` at 256,
  seed 2, in 4.1 s on the local machine. Parallel attempts and independent start walks remain enabled.

Two searches carry the real risk at 256 × 256 two-level scale: the hero path search on maps with gates, and the LAN host's per-client view feed. Both grow with the whole map and run per pointer move or per frame. The AI's own search work is pinned by `WorkCountPinTests` and timed in CI on a 144-tile map, so its remaining risk is in the largest late-game maps.

| ID | Finding and impact | Where | Severity | Fix |
| --- | --- | --- | --- | --- |
| C1 | A\* runs as plain Dijkstra on any map with a linked gate (every generated two-level map) and whenever the target is on the other level: the heuristic is switched off or returns 0. Each expanded node checks `RouteRules.Passable` for 8 neighbours (about 4 hash lookups each) with no per-search cache. The HUD searches again for every new hovered cell, so an unreachable target floods up to 131k tiles per cell crossed. | `Core.Domain/Pathfinding/PathFinder.cs:89`, `:178-188`; `Godot.UI/Hud/AdventureInputController.cs:183` | High | A gate-aware admissible heuristic (direct octile, or octile to the nearest entrance plus exit to target); reuse the stamped `TileRule` cache that `Flood` has; answer hover reachability from one `CostMap` per hero per `ChangeStamp` and run `FindPath` only for the drawn path |
| C2 | `PlayerViewFeed` rebuilds its known, memory, take-away and sight sets by walking every map object (scenery included) per client per frame with events. Any battle event, even an AI fight the viewer cannot see, switches it to "everything": each piece is then serialised three times (hash stream, `JsonNode`, wire) and hashed with SHA-256. | `Core.Network/PlayerViewFeed.cs:147-192`, `:493-547` | High | Set "everything" only for the viewer's own battles; keep an incremental known-and-in-sight index; serialise once to bytes and hash those; skip scenery after its first send |
| C3 | AI exploring stops after 8 frontier tiles, so once nothing reachable is unexplored it walks every reachable tile, per hero, per move (up to 24), per computer player. The whole AI turn runs synchronously in one frame. The fourth review (its C4) measured exploring at 3 % of a computer turn, so the risk is late games on the largest maps. | `Core.Domain/AI/TargetValuer.cs:599-691`; `Core.Domain/Game/GameDirector.cs:227` | Low | Take the frontier from the `CostMap` the valuer already holds; cache "no frontier" while the explored count is unchanged; spread an AI turn over frames |
| C4 | Listing saves reads every byte of every save: the label (`Save`) is declared after `Map` and `Commands`, so it sits near the end of each file and the label reader tokenises everything before it. | `Core.Data/Records/GameRecord.cs:15-59`; `GameRecordLabel.cs` | Medium | `[JsonPropertyOrder(-1)]` on `Save`, `Generated` and `Campaign`; old files still read, slowly |
| C5 | Battle AI look-ahead plays each candidate cast to the end of the next round on a battle copy, and the auto-combat preview plays a whole copy with look-ahead on both sides. Not measured; fixing B8 makes it slower. | `Core.Domain/Battles/BattleAiCasting.cs` (`Outlook`); `BattleCommandHandler.cs` (preview) | Medium | Measure on a large siege; cap playouts or run the preview off the main thread |
| C6 | A caravan whose route is gone searches the whole map every day (`FindRoute` with an `int.MaxValue` limit); a travelling caravan keeps its `DaysLeft` when the route gets longer. | `Core.Domain/Towns/CaravanRules.cs` (`FindRoute`); `CaravanService.cs:87` | Low | Cap the search at `MaxReach`; check the new length against the days left |
| C7 | The generator nests parallelism: up to 4 attempts in `Parallel.For`, each starting the fairness check with `Task.Run` and blocking on it, which runs its own `Parallel.For`; `TemplateBatch` wraps it all in `ForEachAsync`. Blocked pool threads stall batches while the pool grows. | `Core.Generation/MapGenerator.cs:93-191`; `MapFairness.cs:112`; `TemplateBatch.cs:183` | Low | Run the fairness check inline on the attempt's thread, or give the run one shared parallelism budget |
| C8 | A current-format map is parsed twice on load: a `JsonDocument` for the migration check, then the deserializer. | `Core.Data/Maps/MapMigrations.cs` (`Upgrade`) | Low | Peek the version with `Utf8JsonReader`, as records already do |

**Hot paths at 256 × 256 × 2 (131k tiles), 8 players, about 10 heroes each:**

| Path | Runs | Cost |
| --- | --- | --- |
| `PathFinder.FindPath` on a gated map | each hovered cell, each move | up to 262k nodes (tile × teleported), O(N log N), about 8 rule checks per node |
| `PlayerViewFeed` update | each frame with events, per client | O(clients × (objects + remembered + in sight)); three serialisations per piece in "everything" mode |
| `TargetValuer.Explore` | each move of each AI hero | up to 131k tiles late in the game |
| `MapFairness.Check` | up to 3 per attempt, 4 attempts at once | O(starts × N log N); about 40–48 MiB allocated per check |
| Save list | opening Load or Continue | every byte of every save |

Already bounded and fine: `CostMap` and `ReverseCostMap` settle lazily, AI battle simulations are capped at 40 per choice and cached, map event loops have round, depth and action limits, and `ZonePaths.JoinPieces` provably terminates.

## Memory allocations and GC pressure

**Disposition, 2026-12-19.** The findings below describe the reviewed revision. See
[ADR-660](../../memory-bank/decisions/architecture.md#adr-660-map-resource-lifetime-and-buffer-ownership-2026-12-19).

- **M1.** The app and screen host drop references to a retired game. Collection runs after its queued
  nodes leave the tree. The game probe reports video memory after Leave and after starting the same map.
- **M2.** [Baked arrays](../technical/development.md#adventure-terrain-arrays) occupy about 41 MiB.
  BC7 retains all four packed channels in each colour and lighting layer. Glow uses BC1.
  The shader handles missing layers. The source path remains available on devices without desktop compression.
- **M3.** Single-surface variants share geometry through batch material overrides. Winter foliage uses a
  batch uniform. Mine air and heat have separate surfaces with a per-level fog material. Multi-surface
  bindings reuse their private copy when adding wind. Different multi-surface finishes and reversed
  winding still require separate geometry. The first mirrored use builds and caches the reversed indices.
- **M4.** Each parallel attempt leases distance arrays across repairs. Guard searches pool separate
  power, distance and optional predecessor arrays and reuse a queue on each thread.
- **M5.** The browser compares filtered results, reuses entry buttons by section and ID, caches stamp
  names and thumbnail keys, reads cached files off-thread and coalesces writes of recent placements.
- **M6.** Cover updates use 32-tile layers with a shared edge sample. Water beds use half precision.
  Object marks use a byte buffer. Fog skips uploads when no quantized sample changes.
- **M7.** Each atmosphere view reuses its grade slices and byte buffer and releases the slices on exit.
- **M8.** Hover, portrait, equipment and market controls share read-only styles. The UI scan checks
  both style factories in repeated methods and the slot and resource picker helpers.
- **M9.** Valuation reuses resource types. Movement checks adjacent guards and compares enemies with
  the route’s initial sightings. AI floods recycle reach sets. Open battles reuse an unchanged snapshot.
- **M10.** LAN writers lease a prefixed frame through the last write. Lobby polling sends on changes
  or a requested correction. View checks cache reflected properties by type.
- **M11.** Problems and Fairness share a document until the editor history moves. Each worker builds
  its own scenario. A town plot holds the preview scene between hovers.

**Measurement, 2026-12-19.** Godot 4.8 .NET, Vulkan on a Radeon RX 7900 XT, High graphics,
KeepLess, Eight kingdoms seed 2, 256 × 256, two levels, eight local players. The same map had
18,557 objects in both runs. Concurrent rendering work changed the scene slightly, so these are
whole-game observations. They do not isolate the effect of any single change.

| Measure | Before | After |
| --- | ---: | ---: |
| Idle and peak pan video memory | 847 MiB | 720 MiB |
| After eight handovers | 1,120 MiB | 971 MiB |
| After Leave | unmeasured | 639.6 MiB |
| After starting the map again | unmeasured | 959.9 MiB |
| Start | 5,428 ms | 4,490 ms |
| Slowest handover | 488 ms | 328 ms |

The final run met the existing budgets. The 800 MiB limit applies to idle and pan. The first restart
remained above initial idle. A separate three-restart check gave 951, 830 and 747 MiB in sequence.
Another run had a 463 ms handover, so the 400 ms target remains sensitive to timing.

**Verification.** A source snapshot based on `689a7251` with the memory changes built cleanly and
passed all 139 guard checks and 5,389 solution tests. The shared checkout had eight failures across
architecture checks, generator results, AI work counts and LAN discovery during concurrent edits.
Godot passed 13 distinct smoke scenarios in the shared checkout. Frame inspection covered terrain,
coasts, fog around sites, hero movement and windows, scenery, the marketplace, town previews,
editor placement and fairness.

The rules allocate little where it matters: a publish on the event bus allocates nothing (pinned by a test), search buffers reset by stamp, and the ground is built from `ArrayPool` buffers. The memory risks are in video memory and in large one-off buffers. The biggest is that a finished game's map stays in GPU memory until the .NET garbage collector happens to run.

| ID | Finding and impact | Where | Severity | Fix |
| --- | --- | --- | --- | --- |
| M1 | Leaving a game only queues the game node for freeing. The map views keep C# wrappers of ground chunks, terrain and fog textures, the 4 MiB water bed, the cover field and every model mesh in `SceneryModels._loaded`; each holds its native resource until finalised, and `GC.Collect` runs only at engine exit. Starting another game can load the new map beside the old one: about 130 MB of ground meshes on a 256 × 256 two-level map, plus models and textures, against the 1 GB budget. The town scene got this fix (ADR-308); the map did not. Plausible: not measured. | `Apps/EternalWars.Game/SessionComposer.cs:181-192`; `Godot.Shared/Map/CellBatch.cs`; `SceneryModels.cs:507` | High | Dispose batches, models and textures in `_ExitTree`, or `GC.Collect()` and `GC.WaitForPendingFinalizers()` after `LeaveGame`; add video memory after Leave and New game to the perf report |
| M2 | The terrain texture arrays are uncompressed RGBA8 and static: albedo 23 × 1024² ≈ 123 MiB with mips, detail 22 × 640² ≈ 46 MiB, glow ≈ 11 MiB. That is about 180 MiB, resident in town, battle and menu too; layer 0 is a full white placeholder. All 112 terrain imports use `compress/mode=0`, and every ground pixel reads up to about 10 uncompressed samples. Still open as R7 of the fourth review, waiting on a measurement on the new engine. | `Godot.Shared/Map/TerrainSplat.cs:37-303` | Medium | Bake compressed `Texture2DArray`s offline (BC7 or BC3 for colour and height, BC5 for normals, BC1 for glow; ASTC on Steam Deck), about 44 MiB; a sentinel instead of placeholder layers |
| M3 | Changing a material duplicates the whole mesh and keeps the original. `Foliage.Swaying` copies each model with a new `ShaderMaterial` per surface, and `SnowCovered`, `WithFogMask` (per level) and `Reversed` copy again. Swaying and bound models sit in video memory two or more times. `Reversed` runs lazily the first time an object is drawn mirrored, which can hitch. | `Godot.Shared/Map/Foliage.cs:48,76`; `SceneryModels.cs:349,507`; `SceneryModels.Winding.cs:24,48` | Medium | One mesh, with the material varied per region batch (`SetSurfaceOverrideMaterial`) or by instance uniforms; bake the sway weight into vertex colour so swaying meshes share a material |
| M4 | Fairness walks allocate large arrays per start: `int[2N]` (1 MiB) and `(long, int)[2N]` (4 MiB) plus a growing queue, more during repairs. With 8 starts, up to 3 checks and 4 attempts in parallel, that is about 100–200 MiB of large-object-heap churn per generated map. | `Core.Generation/MapFairness.Walk.cs:95`, `:146-149` | Medium | `ArrayPool` buffers; separate `int` arrays for guard and distance; reuse per thread |
| M5 | The editor's object browser rebuilds its whole list when the pointer crosses a terrain border (with the terrain filter on) and on every placement. Each entry button gets five closures and two SHA-256 thumbnail keys, cold thumbnails probe the disk on the main thread, `Directory.GetFiles` runs each time, and each placement also writes the settings file. With 50–400 entries, painting with the filter on stutters. | `Godot.UI/Editor/ObjectBrowser.cs:160-247`, `:396`; `Apps/EternalWars.MapEditor/Main.cs:268` | Medium | Cache `KeyOf` per definition and the stamp names; rebuild only when the filtered set changes and reconcile rows by key as `HeroListPanel` does; defer the settings write |
| M6 | Whole textures are uploaded for small changes. The 768² cover field (2.25 MiB) is copied and re-uploaded on each clutter rebuild, which is most hero steps that reveal tiles. The water bed (4 MiB of floats per level) goes up on every editor stroke near water, `ObjectGround` makes two interop calls per dirty tile, and the fog mask goes up every frame of a fade. | `Godot.Shared/Map/CoverSurface.cs:21-33`; `WaterView.cs:316,350`; `ObjectGround.cs:58-61`; `FogView.cs` | Low | Per-chunk cover textures or `Texture2DRD` sub-region updates; an R16F water bed; write `ObjectGround` into a `byte[]` and upload once |
| M7 | The colour-grade lookup table is rebuilt every frame while it eases (its target is recomputed every 0.4 s, so through most of a pan): 17 new `Image`s, a new `Godot.Collections.Array` and a full 3D texture update, none disposed. | `Godot.Shared/Map/AtmosphereView.cs:178-233` | Low | One reused buffer and image set, or blend two fixed tables in the shader by a uniform |
| M8 | StyleBox factories (`UiTheme.Box`, `UiFrames.Themed`) create new resources on every hover and refresh: the hero hover card makes 7 slots per hover, the marketplace new boxes per resource button on each `ResourcesChanged`. The guard scan looks only for a literal `new StyleBox`, so these pass it. | `Godot.UI/UiTheme.cs:202-204`; `UiFrames.Bevel.cs:42-49`; `Hud/HeroHoverCard.cs:91`; `Hud/MarketplaceView.cs:108-109` | Low | Cache boxes by kind, colour and padding; extend the scan to the factory calls |
| M9 | Small per-step allocations in the rules: `Enum.GetValues<ResourceType>()` on every AI valuation, a LINQ `GuardsOf(...).OrderBy` and a new `HashSet` of visible enemies on every hero step, a `HashSet` per `DayReach`, a list per `OpenBattles` access. | `Core.Domain/AI/AiContext.cs:218`; `Heroes/HeroMovementService.cs:126,233,313`; `Game/GameState.cs:263` | Low | Static enum arrays; a span-based `GuardsOf` as in `RouteRules`; reused sets |
| M10 | LAN copies: a frame allocates its body and then a second body-plus-4 array (twice on the large-object heap for records); the lobby serialises each peer's update every frame just to compare it; `ViewMirror.Holds` reflects over properties per event with no cache. | `Core.Network/Connections.cs:177-184`; `LobbyHost.cs`; `ViewMirror.cs` | Low | A pooled buffer with the length prefix; a dirty flag in the lobby; cached property lists as `EventShape` has |
| M11 | Editor and town copies on the main thread: Problems and Fairness each serialise a full map document per edit burst, and hovering an empty town plot reloads the building model from disk each time (the resource cache drops it in between). | `Apps/EternalWars.MapEditor/Main.cs:424-444`; `Godot.Shared/Towns/TownPlot.cs:172-190` | Low | One snapshot per undo stamp shared by both panels; keep the ghost's scene per plot while the town is open |

## Rendering performance

**Disposition, 2026-12-19.** The findings below describe the reviewed revision. See
[ADR-663](../../memory-bank/decisions/presentation.md#adr-663-map-rendering-and-editor-refresh-costs-2026-12-19).

- **R1.** Each rigid figure uses one vertex-coloured mesh, cached primitive data and per-instance
  paint and selection. Wall sections batch their merlons. The first siege sample in
  `game-battle-budget` went from 421 draws (166 shadow) to 205 (58 shadow) at 65,282 triangles.
- **R2.** A repeatable RGBA lattice supplies filtered noise and cell offsets. The two fields that
  match grass placement retain their original coordinates and hashes. Low skips terrain patterns,
  woodland and meadow detail, cover soil and beach shingle.
- **R3.** Roads, rivers, water, contact shadows, glows and distorted mine heat share the opaque
  pass's colour and haze functions. The screen copy excludes transparency, so changing only the
  quad priority would overwrite those surfaces. Fog and route signs keep their own colours.
- **R4.** The minimap follows edit events without a second rebuild on undo history changes.
  Overlay workers use the editor snapshot, coalesce requests and drop stale results.
- **R5–R6.** Clutter and shrubs up to one tile tall at base scale use shadowless, distance-limited
  batches. Grass fades beyond the 25-unit flattening distance plus half a chunk diagonal.
- **R7.** Only the graph redraws on drag steps. The scheduler refreshes tools, issues and preview
  status after release. New previews cancel prior attempts and discard any late result.

The first 2560 × 1440 `game-map-budget` sample went from 530 draws (215 shadow) to 444 (153 shadow).
These are whole-scene samples in a shared checkout. Recorded CPU frame times exceeded 16.7 ms.
They do not establish a sustained frame rate or isolate the cost of the terrain shader.

### Reviewed rendering findings

The adventure map batches well: one MultiMesh per look per 32 × 32 region, uploaded once a frame; ground in 32-tile chunks built off the main thread; shadow casters made only from steep triangles; and one full-screen fog pass. Draw calls, primitives and video memory are budgeted and tracked. The costs left are figures that bypass the batching, a ground shader that recomputes static noise for every pixel, draw order around the colour grade, and editor panels that redo whole-map work per stroke.

| ID | Finding and impact | Where | Severity | Fix |
| --- | --- | --- | --- | --- |
| R1 | Heroes and battle units are 20–30 `MeshInstance3D` nodes each, every one with a new primitive mesh (`new BoxMesh`, `new SphereMesh` …) and per-hero materials so selection can change emission; all cast shadows. A hero is about 25 draws, repeated in the depth prepass and up to 4 shadow cascades, so six heroes on screen cost about 900 draw calls. Battles add about 20 units × 15–25 parts, plus one node and one new `BoxMesh` per wall merlon. Still open as R9 of the fourth review, waiting on a measurement of battle figures. | `Godot.Shared/Art/PlaceholderFigure.cs:209-230`; `Map/HeroView.cs:95-96`; `Battle/BattleUnitView.cs:66-84`; `Battle/BattleFieldBuilder.cs:402-408` | Medium | Merge each figure into one vertex-coloured `ArrayMesh` when it is built (one draw); selection through an instance uniform; share primitives through `MeshCache`; merlons as a MultiMesh |
| R2 | The ground shader recomputes static procedural noise per pixel per frame: about 20 value-noise calls (about 80 hashes) on a plain tile, 7–9 more plus 9 `hash32` calls on patterned terrain, beside 4 `texelFetch` reads and 6–10 other samples. Everything except clouds and gusts depends only on world position, and no graphics level reduces it. That is roughly 1–1.5k ALU per ground pixel over most of the screen, worst on Steam Deck and at 1440p. Plausible magnitude. | `Godot.Assets/shaders/terrain_splat.gdshader:420-496`, `:627-753`; `landscape_regions.gdshaderinc`; `cover_soil.gdshaderinc` | Medium | Bake the static fields into one or two tiling RGBA noise textures (or a map-sized one at 4 texels per tile); a low graphics-level variant without the patch, cover and shingle work |
| R3 | The colour grade and aerial haze is a transparent full-screen quad at render priority −128, so it draws first among transparent objects. Roads and rivers (`ALPHA`), water (`blend_mix`), contact shadows and glows draw after it and miss the grade and the distance haze; `mine_heat` writes the ungraded screen texture back over the graded frame. Expect crisp, ungraded strips and lakes against a hazed horizon. Plausible: check from the game camera. | `Godot.Shared/Map/AtmosphereView.cs:46`; `shaders/map_grade.gdshader:4`; `Map/WaterView.cs:27`; `shaders/mine_heat.gdshader` | Medium | Put the grade above the map's transparent objects and below the fog (raise the fog's priority), or apply it in a `CompositorEffect` after the transparent pass |
| R4 | Editor panels redo whole-map work on every stroke. The editor minimap rebuilds in full on each `UndoHistoryChanged` (65k cells per level, doubled with the ghost level) on top of its incremental per-edit updates. The active overlay recomputes the whole level on the main thread: Reach is a Dijkstra, Guard strength visits every tile. Tens of milliseconds per stroke on a 256 × 256 level, against the 60 fps paint budget. | `Godot.UI/Editor/MinimapPanel.cs:76`; `Editor/OverlaysPanel.cs:110-172` | Medium | Rebuild the minimap in full only on load, resize or level change; run overlays with the snapshot, background task and stale-drop pattern Problems and Fairness use, or only on the stroke's dirty rectangle |
| R5 | Small nature pieces placed as map objects (flowers, mushrooms, bones and tussocks dressed with clutter meshes) go through the default batch, which casts shadows and has no visibility range. The same meshes in `GroundClutterView` have shadows off and a 26–34 unit range. | `Godot.Shared/Map/SceneryModels.cs:245-247`; `MapObjectsView.cs:637-716` | Low | Shadows off and a visibility range for `SceneryRole.Clutter` and small shrubs |
| R6 | Grass chunks are 16 tiles, and Godot measures the visibility range from the chunk centre (half a diagonal is about 11.3 units) with a hard cut at 26, while the shader flattens blades between 17 and 25 units from their root. Whole chunks of upright grass about 15 units from the camera pop in and out while panning. Plausible: check while panning. | `Godot.Shared/Map/GroundClutterView.cs:29-32`, `:513-514`; `shaders/ground_cover.gdshader:20` | Low | Smaller grass chunks, or a range of flatten distance plus half the diagonal with `VisibilityRangeFadeMode.Self` |
| R7 | Each template-graph drag step rebuilds the issues list and the tools as well as the graph (only the graph is on the direct-refresh allow-list), and a template generation started again cannot be cancelled, so repeated clicks queue several 256 × 256 generations. | `Godot.UI/Editor/TemplateEditorPanel.cs:93`; `Editor/Template/TemplateViews.cs:179-203` | Low | Refresh only the graph per drag step and the rest through a `RefreshScheduler`; pass a `CancellationToken` through `TemplateBatch.Generate` |

**Draw-call model for map objects.** The cost is the sum, over visible 32 × 32 regions, of the distinct looks there (mesh × finish × winding × snow × glow), times surfaces, times passes (colour, depth prepass and up to 4 cascades for casters). Four visible regions with about 60 looks and 1.5 surfaces give about 360 colour draws, and up to about 2,000 with shadows on a varied area. Mirrored variants (ADR-594) and per-region keys multiply the looks. The 1,000-call benchmark budget suggests real maps sit below this, so the risk is dense, varied maps and late-game screens full of heroes (R1).

No per-frame LINQ or string formatting turned up in the map views; idle frames do a clock tick, about 15 environment property writes in `AtmosphereView` and camera key polling.

## Follow-up checks

[ADR-666](../../memory-bank/decisions/architecture.md#adr-666-explicit-lan-views-and-hot-seat-resource-lifetime-2026-12-19)
covers the generator v40 fixtures, LAN contracts, localisation and hot-seat handovers.

- On Duel 96, Wasteland seed 2 covers 293 tiles in craters and 212 each in dead trees and rocks.
  Check the dominant terrain kind on every layout and compare small kinds across seeds 1–3.
  Six Banners 128 seed 40 exercises six guard adjustments, including repeated repairs.
  The tests preserve the guard limits and verify reproduction. No generator rules or replay pins changed.
- LAN protocol 10 binds only named Domain members. An unlisted object, missing member or unexpected
  member fails decoding. Active spells travel as a sequence and rebuild their modifier and control caches.
  Protocol 9 peers must upgrade together. The catalogue supplies the LAN screens and save messages.
  Host-authored strings and content names can still appear in the host's language.
- Hot-seat play with one town layout kept prepares files for the next two local starting areas.
  A retiring world releases its instance batches and model caches. The game and editor reserve
  262,144 global shader slots for large revealed maps. The default 65,536 exhausted the instance
  buffer during the fully revealed dense check.

### Sustained rendering and restarts

Godot 4.8 .NET Debug, Vulkan on RX 7900 XT, 1920 × 1080, VSync off.
One run per row with Eight Kingdoms, seed 1, two levels, eight local players and one town
layout kept. Use `tools/perf-game.ps1 -Seconds 15 -Restarts 3` for standard and add
`-Dense` for dense. The stress runs add `-Reveal` and use one restart. Each idle and pan
phase lasts at least 15 seconds. The last column gives the slowest of eight handovers.

| Map and visibility | Start (s) | Idle FPS | Pan FPS | Pan p95 (ms) | Pan frames over 16.67 ms | Peak pan VRAM (MiB) | Handover (ms) |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 256² standard, normal sight, High | 3.84 | 384.0 | 376.7 | 5.0 | 3/5651 | 687 | 227.3 |
| 192² dense, normal sight, High | 3.55 | 360.1 | 387.2 | 4.3 | 4/5809 | 647 | 320.2 |
| 192² dense, revealed, High | 8.09 | 130.8 | 66.9 | 25.1 | 384/1005 | 1964 | 217.3 |
| 192² dense, revealed, Low | 19.89 | 99.1 | 91.8 | 17.6 | 129/1378 | 1080 | 204.1 |

Both normal-sight runs met all budgets, with occasional slow frames. On successive restarts
the standard game used 758, 745 and 745 MiB of video memory and the dense game used 699,
702 and 695 MiB. The 800 MiB limit covers idle and pan. Memory can exceed it after switching
viewers, reaching 938 MiB on the dense map.

Full visibility still exceeds the start, draw, primitive, video memory and node growth budgets.
Pan peaks reached 4,436 draws on High and 5,917 on Low. Frames immediately after handovers
averaged 44.7 and 58.8 FPS respectively. Neither setting sustained a 60 FPS frame time in this case.

## Prioritised recommendations

Fix LAN liveness and the command-log holes first: they are small changes that protect saves, replays and multiplayer. Then take the two performance items players will notice, path search on gated maps and the map's video memory. Leave the refactors for last, done as their areas are touched. Effort is a rough guess: small is under a day, medium a few days, large a week or more.

| | Small effort | Larger effort |
| --- | --- | --- |
| Higher impact | Do first: 1–4 | Plan: 5–7 |
| Lower impact | Fit in: 8 | Schedule: 9–12 |

The four small fixes protect saves, replays and LAN games; items 5 to 7 are the larger work players will feel, and the rest fits in around them.

1. **Keep LAN games alive** (B1, B10): a ping and a silence timeout per link, a rejoin token that replaces a stale link, and an accept loop that survives a reset. Small to medium.
2. **Close the command-log holes** (B4, B5, smaller gaps): treat a refusal after any published event as a bug in production, refuse a re-entrant `Execute`, guard `Start()` and copy command lists when they are made. Small.
3. **Protect the player's files** (B11, B15, B7): `LoadToUpdate` for the ranking, a newer-version guard for saves and replays, and a guarded, confirmed F9. Small.
4. **Refuse instead of crashing** (B9, B13, B14): a refusing lookup for artifact ids and carried heroes, saturating sums, and no refusal after a swap. Small.
5. **Make path search scale** (C1): a gate-aware heuristic, the per-search tile cache, and hover answered from one cost map per hero. Medium.
6. **Release and shrink video memory** (M1, M2, M3): deterministic teardown of the map's resources, compressed terrain arrays, and one mesh per model. Medium.
7. **Decide what a LAN client may know** (B2, B3, A2, C2): an owner decision on client saves first; then stop sending private fields, and move to per-viewer projections with an incremental feed. Medium to large.
8. **Sharpen the AI** (B8, B18, C3): an explicit cast-weighed flag, a threat cache keyed on `ChangeStamp`, the frontier from the cost map, and AI turns spread over frames. Small to medium.
9. **Cut draw calls and shader work** (R1, R2, R3): merged figures, baked ground noise, and the grade's order checked from the game camera. Medium.
10. **Make the editor responsive on large maps** (B12, M5, R4): one undo step per field gesture with in-place refresh, a cached object browser that reconciles rows, an incremental minimap and background overlays. Medium.
11. **Run the Godot apps in CI** (Q1, Q2): a headless smoke job and a Windows leg. Medium.
12. **Move the boundaries as areas are touched** (A1, A3, A4): AI and presentation assemblies, frozen migration steps, and a split `MapObjectsView`. Large, done bit by bit.

The owner resolved MP-5 for items 1, 3 and 7 in ADR-638. See the [correctness disposition](#bugs-and-correctness-risks) for implementation and verification.
