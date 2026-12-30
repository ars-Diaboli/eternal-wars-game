# AGENTS.md

HoMM3-like 3D turn-based strategy. Godot 4.8 .NET, C# on .NET 10. Read `docs/technical/architecture.md` and
`docs/technical/event-system.md` before changing structure or events.

## Commands
- Start with the [task map](memory-bank/context-map.md). Use `./tools/doctor.ps1` for prerequisites,
  `./tools/verify-change.ps1 -Plan` for checks and `./tools/adr.ps1 check` for documentation.
  Follow [parallel integration](docs/technical/agent-workflows.md#parallel-work-and-handoffs) for shared changes.
- Choose a [project skill](docs/technical/agent-workflows.md#working-with-agents) from `.agents/skills/` for gameplay,
  content, maps, LAN, art, UI, rendered checks, profiling, project memory or releases.
- Build: `dotnet build EternalWars.sln`
- Test: `dotnet test --solution EternalWars.sln` (xUnit v3 on Microsoft.Testing.Platform)
- Link shared assets into apps (once per clone): `./tools/link-shared-assets.ps1`
- Godot is needed only to run the apps. Import assets per app before the first run and after asset changes.
- After source or build edits run `sh tools/guard.sh` manually. The hook in `.claude/settings.json` is Claude-specific.
  Before a commit, run the `invariant-reviewer` agent (`.codex/agents/invariant-reviewer.toml`) using the shared
  checklist in `.claude/agents/invariant-reviewer.md`. Supply results of checks that require writes.
- See [Choosing checks](docs/technical/testing.md#choosing-checks) for Windows commands, focused tests,
  simulator runs and a rendered smoke check of all three apps. Inspect frames even when the script passes.
- Release build (tests, Windows export, launch check, zip): `./tools/build-release.ps1 -Godot <console exe>` (skill `release-build`)
- Model packs, catalog rows and simplified-model checks (`tools/nature-models.py`, `tools/scenery-rows.py`, `tools/simplify-models.py`,
  `tools/compare-models.py`), what lies outside the repository and notes for agents: `docs/technical/development.md`.

## Cleanup before handoff
- Give each task its own folder under `.shots/` or `.perf/`. Put deliverables in `artifacts/`.
  After inspecting each run, discard superseded frames, recordings, model copies, exports and caches.
- Before finishing, including after a failed run, [clean up your own outputs](docs/technical/agent-workflows.md#temporary-files-and-deliverables).
  Keep requested deliverables, cited evidence and anything needed to resume work. Check remaining sizes
  and report large leftovers with their paths and reasons.
- Never sweep a whole shared folder, follow links, or delete work based on age alone. Preserve other
  tasks, source assets, active worktrees and uncommitted changes.

## Rules
- Keep [UI controls compact](docs/design/presentation/controls-and-navigation.md#compact-controls). Prefer clear, recognisable icons and
  images for buttons and controls. Show names and shortcuts in the status bar on hover or focus. During UI reviews,
  never flag a missing permanent caption alone. Improve unclear icons first. Reserve descriptive labels for detail
  views and information players need to read or compare together. Use grouped icon buttons for exclusive game
  choices, with the selected button visibly pressed. Avoid radio buttons. Check adjacent headings and status
  text for repeated titles, command names and shortcuts. Separate groups with space. Avoid double borders
  and crowded edges. Check that icons distinguish the target as well as the action before hovering.
- For adventure map visuals, from art prompts and placement through lighting, effects and UI, follow the
  [map readability guidelines](docs/design/presentation/adventure-map.md#adventure-map-readability). For changes visible in play,
  inspect the affected scene from the game camera and report what you checked.
- Before generating a 3D model, set its [triangle budget](docs/technical/geometry.md#authoring-limits) at normal
  travel zoom at 2560 × 1440. Aim for 50–100% more geometry and visible detail on interactables than on
  similarly sized scenery. Keep the 2 px² triangle threshold and current intake caps. Include the fitted
  size and cap in the brief, then run `dotnet run --file tools/geometry-audit.cs`.
- `src/Core/**` must never use Godot (build fails if it does). Put any logic that can be engine-free there.
- State changes happen only in Domain services, which publish past-tense `sealed record` events *after*
  mutating. Views subscribe via `node.SubscribeWhileInTree<T>(...)`; they never poll.
- Godot node classes must be `partial`. Library nodes are created in code and configured via `Bind(...)`.
- Apps (`src/Apps/*`) contain composition and input mapping only.
- Add/adjust tests in `tests/EternalWars.Core.Tests` for every core rule change. Use `TestWorld`
  ASCII maps for adventure-map scenarios.
- Player choices go through `GameState.PendingDecision` + `DecisionRequested` (never callbacks).
- Front-ends, AI, tools and tests change a running game only via `session.Execute(command)` (ADR-036); rules
  draw randomness only from `GameState.Random` (never `System.Random`).
- Editor changes go through `MapEditorSession` so they are undoable and publish events.
- Bump `MapDocument.CurrentFormatVersion` when the map format changes, and keep older versions loading: add a sample in
  `tests/.../Data/FormatSamples`, and an `IMapMigration` step (`MapMigrations`) when older files need upgrading (ADR-174).
- Start at `memory-bank/README.md` (project brief, active context, then only what the task needs). Human docs are in `docs/`
  (design, content, technical, papers); the memory bank points into them and never restates them.
- Before work is complete or handed off, record any new game mechanic, substantial multi-system feature, game or art-direction
  change, or project-wide architecture/build/agent-workflow change in the memory bank. Add an ADR (reuse an existing decision when
  unchanged; supersede it with a later ADR when changed), keep current rules in the owning human doc, update `memory-bank/roadmap.md`
  and refresh `memory-bank/active-context.md`. Routine fixes and internal details that change no rule or direction need no ADR.
  See ADR-671 and `memory-bank/README.md`; code cites decisions by number (`ADR-024`), never by file.
- Owner notes in `memory-bank/ideas.md` become an ADR or a `memory-bank/open-questions.md` question, then leave `ideas.md`.
- Docs state the current rules once; no change history in them (ADRs and git keep it).
