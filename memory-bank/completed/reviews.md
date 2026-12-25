# Reviews delivery history

## Code health (ADR-226; what the refactoring plan left, [plan](../../docs/papers/refactoring-plan-2026-11.md))
- [x] LAN hardening (ADR-228): at most 8 joined players wait in a lobby without a colour; 5 chat lines in 10 seconds a link; sends
      queued and written in the background (closed after 30 seconds without progress or 128 MB waiting); the record interval per colour
- [x] Schema hash (ADR-229): the field walk stops at the first base type outside Domain, named only; enums hash their names and numbers.
      Found on the way: a TCP link idle for 30 seconds was dropped on its next send; a link now reads and writes on threads of its own (ADR-230)
- [x] `GameSession.ChangeStamp` counts a LAN client's view writes; `FogOfWar.SightOf` hands out a copy (ADR-236)
- [x] Game app `Main` policy moved out (ADR-231): `AutosaveSchedule`, `GameRematch` (the seed a parameter), `SavedGameStart`,
      `LanAddress` / `LanListing` / `LanAccept`, `ReplayViews` and the diverged replay's recovery in `ReplayController`, `MapFocus`
- [x] Main-menu "Continue" falls back to the newest save that loads and names the ones passed over (ADR-232)
- [x] `EventsPanel` refreshes through a `RefreshScheduler`, once for a burst and not while its tab is hidden (`OnlyWhileShown`, ADR-232)
- [x] Every smoke scenario plays with a seed of its own (its entry's, else one made from its name; `-Seed` overrides); `game-battle-control`
      passes with it and with seeds 1–6 (ADR-239)
- [x] AI tuning numbers left inline are `AiWeights` (15 more, ADR-232); `AiWeights.With` refuses negative values
- [x] The map-event action type switches in Domain moved into the handlers; a test checks a reward with an amount overrides `Fix` (ADR-237)
- [x] Map-event `Answer` / `ChooseArmy` through `DecisionSteps.TakeDecision`; `PandorasBoxOpened` no longer carries the box's event
      for `MapEventService` to run (an event used as a request, ADR-214; ADR-238)
- [x] `CheckRefusals` read once from a runtime switch; `Cartographer.Buyers`, `ArtifactMerchant.Stock`, `SkillSchool.Lessons` read-only,
      and a test for every map object (ADR-239)
- [x] Typed content ids (ADR-243): creature, spell, artifact and building ids are types of their own; the file formats are unchanged
- [x] Skills, roster heroes and town types as typed ids too (the pattern of ADR-243; ADR-468)
- [x] Small (ADR-232): the views hold the game's `GameDirector`; the map chat's place as `UiTheme` tokens; a prison tracked by the
      "release hero" handler (`Track`); `IScenarioConditionHandler`'s comment
- [x] `InfoSheets` returns structured lines, each number named by its `InfoStat`, from the text tables (ADR-471, ADR-756)

## Code health, third review ([plan](../../docs/papers/code-health-plan-2026-11-29.md))
- [x] Phase 0 bugs B1, B2, B3, B5 (ADR-431): a defeated player's garrison heroes leave; undoing a hero type keeps its spells; the battle
      AI's return-blow estimate is the engine's and never waits for a free hit on a blinded stack; user files written whole (`AtomicFile`)
- [x] B4 and the reported items (ADR-432): the LAN host reads only messages that hold what their type says, cleans a joining name and
      closes only the link a failure comes from; undo, the object checks, placing an entry, the altar's events, the editor's flags and
      Players tab, the threat map's reach (border posts, Quest Gates, a guard beaten)
- [x] A speed baseline on a dense map (the plan's Baseline): AI turns on 144² two-level maps, generation at 256², the editor at 256²
- [x] The game's frame time with hot-seat switching on a dense map: `tools/perf-game.ps1`, a real-time run like `perf-editor` (ADR-472)
- [x] A hot-seat smoke scenario where both players know the same objects, so a switch keeps and reuses them (`game-hot-seat-shared`;
      `perf-game.ps1 -Map tools/smoke/quests.ewmap.json` counts the objects kept, ADR-472)
- [x] Phase 1, the core (ADR-436): the AI's target list and exploring, hero and object lookups, caravan reach, town lines, creature
      capabilities, cover and placements, a stack's controlling side, zone tiles; every digest, battle and generated map as before
- [x] Phase 1, UI and editor (ADR-438): the hero list, HUD, question card and editor panels refresh once a frame and not while hidden,
      the editor's selection and moves by id and in sets
- [x] Phase 1, Godot (ADR-439): selection overlays on kept MultiMeshes, replaced chunk meshes freed, the pick range kept, hidden
      levels wait, map view events while in the tree; checked with the smoke scenarios
- [x] Phase 2 (ADR-440): memory by object with a cell index, battle searches kept by what they read, the generator's flags grid,
      the LAN feed by dirty pieces, the town screen by parts, minimap cells, nothing blocking the frame; every output as before
- [x] Phase 3 (ADR-442 to ADR-448): owner changes as one step and event, one passability rule (the AI plays differently), one
      artifacts event and a lazy bonus, the bus dispatching on past a failure, the LAN's directions, caps and shape errors, six helpers
- [x] Phase 4 of the plan (the large classes): S1 the AI's target valuers (ADR-449), S5 the battle AI (ADR-450), S3 `GameState` in
      parts with an explicit acting turn (ADR-451), S8 the game app's composers and the battle's seats (ADR-452), S7 the UI's builders
      and parts (ADR-453 to ADR-456), S9 (ADR-457); every digest as before
- [x] Phase 5 of the plan: theme tokens for font sizes, least sizes and dimmed colours, with a ratchet test (ADR-459); near values unified (ADR-470)
- [x] Phase 5 of the plan, the rest (ADR-467): `HeroSetup` and `GameState` on `ContentCatalogs`, a ground problem a stretch, the undo
      history capped by bytes, the sim's usage from its commands; typed skill, hero and town ids (ADR-468); `InfoSheets` waits for
      localisation after 1.0 (ADR-471)
- [x] The complexity guardrail (CA1502 with a threshold, an architecture test for panels and kind switches; ADR-469)
- [x] Retire the old hero and exchange screens (S7; ADR-460)
- [x] A save and load smoke scenario (F5 / F9, the saved-game screen, Continue): `game-save-load` (ADR-472)
- [x] Smoke scripts that no longer found their buttons ("End turn"): game-dwelling-caravan, game-random-map, game-ember-march (ADR-472)
- [x] A LAN game in Godot after Phase 3 (the hero's bonus worked out on the client, messages by direction, discovery; ADR-445, ADR-447):
      host and client on one computer, the host found from the Multiplayer list, a walk, both turns,
      the client's hero screen and its save of the host's record (ADR-472)
- [x] The complexity ratchet lowered to 30 once Phase 4 was done; the 14 methods above it suppressed by name, split when next changed
      (ADR-472). The plan is closed: `InfoSheets` as structured lines goes with the localisation after 1.0 (ADR-471)

## Code health, fourth review ([plan](../../docs/papers/code-health-plan-2026-12-11.md); six phases delivered, follow-ups below)
- [x] Phase 0, instruments (ADR-521): the exit leaks that failed the smoke suite; draw calls, memory and node counts in the perf
      reports with budgets; the simulator's counts pinned; the size ratchet, banned APIs in core, the guard and the agent's hook; the
      switch profiled by handler; the baselines in the plan
- [x] Phase 1, bugs and security (ADR-522 … ADR-528): B1 … B8 (the Undead Transformer, garrison heroes in conditions, the cursor
      under fog, object ids given once, typing kept in the Events panel), S1 … S6 (a client's host-only and no-op commands, paths
      from files, hostile files read strictly with `HostileFileTests`, template ceilings); a view's failure thrown after the log
      and the settle; digest version 4; the terrain swatches; finalizers run at quit
- [x] Phase 2, the frame (ADR-529 … ADR-536): on the 256² map 109–113 fps with the default settings (43 on 2026-12-11) and
      123–139 with the atmosphere off, a start of 5.4–7.1 s (10.8), a hot-seat switch of 222–279 ms at worst (1,840; the budget is
      400 ms); the objects from one unit mesh a shape, steep ground alone casting the sun's shadow, the splat shader's 2×2 tiles,
      the fog's reach, a graphics level (High, Medium, Low), the autosave a snapshot written on a task, the digest written into its
      hash, the editor's stroke redoing what it touches (1.5 → 32–42 fps), `tools/probes.ps1` and its timer
- [x] Phase 3, the core's hot paths (ADR-537 … ADR-542): `sim generate ffa-8 --size 256` in 2.4–3.6 s (5–9 s) with every map
      byte for byte as it was (searches on flat arrays, fairness beside the relief, the first two attempts side by side); a cost
      map asks a tile's rule once, no caravan search for a fetch the rules refuse; the battle's reach on arrays (24 battles
      allocate 136 MB, 600 before), an event publish that allocates nothing; G6's allocation tests; random maps made on a task
      with "Generating the map…" and Cancel, the validator only in the Problems panel; a player's memory of an object carries
      its look (`ObjectLook`); routes planned over what the owner remembers, the walk meeting the real map (`RouteMap`), the
      one rule change: the AI no longer plans through the fog
- [x] Phase 4, the UI's allocations (ADR-543 … ADR-546): one bevel material a kind with instance uniforms and a themed control
      looked at once a frame (opening the hero screen about 100 ms → 3–8 ms, an exchange action up to 529 ms → under 10 ms),
      one `NodeAdded` handler (`TreeWatch`); artifact tiles sharing their boxes with tooltips worked out when asked, the battle
      timeline built once a frame; the town screen's parts taking the town's buildings themselves (a build with the Hall open
      fills it once, or not at all when the construction scene plays), the town and hero lists waiting while hidden; G8's source
      scans (`UiSourceScanTests`: direct subscriptions, refreshes in burst handlers, styles made where they run again, the whole
      validator, literal English by file), nine offenders fixed, the rest listed
- [x] Phase 5, structure (ADR-567). Town windows, placeholders and battles split by responsibility. Shared editor and screen
      components, core read models, stricter scans, event contracts, analyzers and locked CI restores.
- [x] Review follow-ups (ADR-568). Hero ids in map format 50, initial garrison tracking, dig movement, save names,
      release archive checks, ordinal AI ties, numeric bans, compact seed gallery, reusable minimap and hidden drag handling.
- [x] Godot 4.8 .NET and SDK 4.8.0 across the three apps and shared libraries (ADR-569).
- [x] Correct resource overflow, Legion first stock and host command accounting (ADR-570). Verify backpack refusal and chronicle loss handling.
- [x] Preserve remembered gate links on LAN join and verify unseen exits remain hidden (ADR-570).
- [x] Verify quest routes and stages under fog (ADR-686). See the [review register](../../docs/papers/code-health-plan-2026-12-11.md#quest-routes-under-fog).
- [x] Evaluate [full terrain materials](../../docs/papers/map-detail-2026-12-21.md#terrain-materials) and retain live shading (ADR-734).
- [x] The UI text ratchet finished: every line the screens write is in the text tables, and the scan covers the core too (ADR-756).
## Code health, fifth review ([report](../../docs/papers/code-review-2026-12-18.md))
- [x] LAN liveness, client saves and visibility, discovery and quick load (B1–B3, B7, B10, ADR-638)
- [x] LAN browser identity: collapse this computer's replies by game port without merging same-name remote games.
- [x] Command log, refusal checks, decision ordering and digest compatibility (B4–B6, B16, B17)
- [x] Battle casting and threat reach, artifact validation, arithmetic, ranking and record versions (B8, B9, B11, B13–B15, B18)
- [x] Editor gestures and the fourteen smaller correctness gaps (B12)
- [x] Path search on gated maps and hover from a cost map (C1, ADR-655), map video memory on leaving a game (M1, ADR-660)
- [x] Per-viewer projections and incremental view updates (A2, C2, ADR-666, ADR-690)
- [x] Rendering (R1–R3) and editor performance (M5, R4) (ADR-660, ADR-663), Godot in CI (Q1, Q2, ADR-652) and structure (A1, A3, A4, ADR-640)
