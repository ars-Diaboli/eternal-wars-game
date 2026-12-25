# Testing

[Guide index](development.md)

## Choosing checks

Use `./tools/doctor.ps1` for a read-only capability report. A populated import cache indicates a previous
import. Check freshness separately. Use `EW_PYTHON` for a specific interpreter and `EW_MODEL_PACKS` for
an extracted pack directory. Confirm GPU order in the renderer log.

Run `./tools/verify-change.ps1 -Plan` for tracked and new paths against HEAD. Supply `-Base` for another
revision or `-Paths 'src/Core/...','docs/...'` for a scoped review. Quick mode (`-Quick`) runs mapped checks
including the suite for Core changes. Full mode (`-Full`) includes a build, full suite, applicable geometry
audit and selected rendered fixtures. Prepare imports and set GODOT or pass `-Godot` before rendered checks.
Use the table below to add feature-specific tests, inspect frames and verify timing. The planner uses path
heuristics and cannot determine semantic coverage.

Run from the repository root. Build once with `dotnet build EternalWars.sln` before using the Debug shortcuts below.
Rebuild after edits. Finish builds before launching Godot and wait for it to exit before rebuilding.

| Change | Check |
|---|---|
| Source or build files | Run [the guard](testing.md#guardrails) manually outside Claude Code. In PowerShell with Git for Windows and no `sh` on PATH, use `& "$env:ProgramFiles/Git/bin/sh.exe" tools/guard.sh`. Confirm a nonzero test count in `tests/EternalWars.Core.Tests/obj/guard.log`. |
| One rule or event | For example, `dotnet test --solution EternalWars.sln --no-build --filter-class "*EventBusTests"`. Replace the class pattern and verify tests were selected. Run the full suite for rule changes or broad edits with `dotnet test --solution EternalWars.sln`. |
| Commands, AI, saves or replays | `dotnet run --project tools/EternalWars.Tools.Sim --no-build -- selftest`. Use [record and replay](simulator.md#headless-simulator) to reproduce a particular game. Investigate changed pins before regenerating any baseline. |
| Generator or templates | Start with `maps --template duel --seed 1 --maps 1 --days 14` in the simulator. Use the Release commands in [CI](../../.github/workflows/ci.yml) for all templates and speed limits. |
| UI, input or assets | Pick affected [smoke scenarios](godot-playtesting.md#godot-smoke-tests) by name in `tools/smoke-godot.ps1`. The 2D harness exercises the shared rules without the 3D map. See the example below. |
| Frame time or memory | Use [game timing](performance.md#game-timing), [editor timing](performance.md#editor-timing) or [probes](performance.md#scheduled-probes) on an idle machine. |
| Art or packaging | Check [external inputs](setup.md#outside-the-repository) before the [model pipeline](asset-pipeline.md#nature-models). For a [release](release.md#release-build), the `release-build` skill packages a committed ref. |

For a quick check of all three apps, set `$env:GODOT` to the .NET console executable in the current PowerShell session.
On Windows, check `$HOME/Desktop/Godot_v4.8-stable_mono_win64/` if it is unset. Follow [Running the apps](setup.md#running-the-apps)
for the initial import. Use a fresh output directory to keep earlier captures.

```powershell
$out = Join-Path $PWD ".shots/check-$(Get-Date -Format yyyyMMdd-HHmmss)"
./tools/smoke-godot.ps1 -NoBuild -Jobs 1 -Only 'game-ridges,editor-ridges,harness-guard-battle' -Out $out
```

Check each `godot.log` and inspect the map, editor and battle frames. Missing `res://.godot/imported/` files
can mean that only some apps have imported recent assets. Check LFS files and the shared links, then import the
affected apps one at a time because they share the same source assets and import metadata.

## Guardrails
What keeps the written rules true without a reviewer (ADR-469, ADR-521; the structure's are in
[architecture.md](architecture.md#guardrails-against-regrowth-adr-469-adr-521)):
- **The guard**: `sh tools/guard.sh` builds the tests and runs the ones that check a written rule, marked
  `[Trait("Category", "Guard")]` (`ArchitectureTests`, `RulesPurityTests`, `SizeRatchetTests`, `AtomicFileTests`, `ThemeTokenTests`,
  `IconPlacesTests`, `LocalisationTests`, `UiSourceScanTests`): about a minute. Give a new test of a written rule the trait. In Claude Code
  `.claude/settings.json` runs the guard after every edit of a source or build file made with the Edit or Write tool (a file changed
  from a shell is checked by the next such edit, or by hand), in the background, one run at a time. A broken rule or build comes
  back a little later, as a message of its own with the first errors or failed tests; so does a run that could not check because
  another build held the files for a minute. The message goes to the session that started the work, so the hook leaves an edit inside
  an agent's worktree (`.claude/worktrees/`) alone: an agent working there runs the guard by hand before it reports (`sh tools/guard.sh < /dev/null` from a script: it reads a hook's
  message from its input when that is not a terminal). Only those tests:
  `dotnet <tests dll> -trait "Category=Guard"`.
- **Banned APIs in the core** (RS0030, an error): `BannedSymbols.Core.txt` for every core project (the console, files written in
  place), `BannedSymbols.Rules.txt` for Core.Domain and Core.Generation (`System.Random` and the system's random numbers, the clocks
  with `Stopwatch`, new GUIDs). A line is `<symbol id>;<what to use instead>`. The rules time their own work for a profile through
  `WorkClock`, the one place the clock is read. An exception is a `#pragma warning disable RS0030` with its reason beside it, in a
  file listed in `SizeRatchetTests.BannedApiExceptions` (two today: `WorkClock`, `DemoScenario`).
- **The size ratchet** (`SizeRatchetTests`): a file under `src/` holds at most 800 lines and a partial class 1,500 over its files; the
  ones above are listed in the test with the size they may not pass; one that shrinks by more than 25 lines has its allowance
  lowered, and one under the limit leaves the list (the test says which). The same class pins the complexity ratchet's ways round:
  the count of suppressions, no `CA1502` outside the `ComplexitySuppressions.cs` files, the threshold in `CodeMetricsConfig.txt`.
- **Analyzers and contracts** (ADR-567). `CodeMetricsConfig.txt` caps CA1506 coupling by symbol kind. The root `.editorconfig`
  enforces performance, formatting and disposal checks. CA2000 is advisory where the Godot tree or a test fixture owns disposal,
  as is CA1861 for inline test data. `ArchitectureTests` pins existing kind comparisons per file, including `is` patterns
  and equality in either direction. `EventContractTests` checks sealed records and payload types. Scenario tests exercise
  the [event order](event-system.md) through commands.
- **The UI's source scans** (`UiSourceScanTests`, ADR-546): the Godot tiers' sources, read once a run (`SourceTree`, which blanks comments and
  the text of literals, so a scan of code never matches either). Each scan's allow-list names a file, how many places it may hold and why,
  and only shrinks: more places than the count fail, fewer ask for the count to be lowered. The scans:
  - no `.Subscribe(` / `.Subscribe<T>(` on the event bus but in `SubscribeWhileInTree` itself;
  - no `Refresh…` / `Rebuild…` call in the handler of `HeroMoved`, `UndoHistoryChanged`, `TemplateChanged`, `TurnStarted` or
    `ResourcesChanged` (the lambda, or the body of the same file's method named as the handler): a `RefreshScheduler` asks instead. A
    refresh reached through another method, or in another file of a partial class, is not seen;
  - no `new ShaderMaterial` / `new StyleBox…` in Godot.UI inside a constructor, `_Draw`, `_Process`, `_PhysicsProcess` or a `Show…`,
    `Refresh…`, `Rebuild…` method: shared styles are made once in a static field on first use. A helper that makes one when called from
    there (`UiTheme.Box`), a field's initialiser, a target-typed `new()` and an expression-bodied property are not seen;
  - no whole map validator (`MapValidator.Validate`, `ProblemsPanel.Validate`) but in the Problems panel's check, the report's export and
    Test play (ADR-540);
  - literal English a player reads only in the listed UI files, each with its count: a literal given to a control's text property
    (`Text`, `TooltipText`, `PlaceholderText`, `Title`, a dialog's texts, a spin box's `Prefix` / `Suffix`) holding a word, or holding two
    words with a space wherever it is passed; not keys, patterns, paths, log lines, exceptions, attributes or node names, and not the
    developers' own screens (the timing probes, the budget overlay, the style sample, the 2D harness). A single word handed to a helper is
    not seen. The same scan reads the core with a list of its own, `CoreEnglishFiles`: text kept in a save, a map or the command log, a
    content file's faults, and what developers read (ADR-756). New text goes in the text table (`Texts.Key`, `Texts.Line`, a rule's
    `KeyedLine`), and a file moved to it has its count lowered;
  - how a line is handed on (ADR-756): a control's text without arguments is its key (`Texts.Key`), no key stands inside a longer text or
    another line, and no static field keeps a finished line. A line that reaches a control through a helper is not seen.
- **Pinned work** (`WorkCountPinTests`, `Tools/WorkCounts.*.txt`): every work counter and the state's digest of two short computer
  games (a duel of four weeks, in which the two meet, and four players for two). A change that makes the AI search more, or play differently, fails with the old and new numbers. When the change is meant
  (a rule, a creature's numbers, an AI weight), rewrite the files with `EW_UPDATE_PINNED=1 dotnet test …` and read the difference
  before committing it. The variable is refused where `CI` is set, so a build server never rewrites a pin; an agent's shell sets
  `CI` too, and there `CI= EW_UPDATE_PINNED=1 …` is the deliberate way.
- **Budgets** in the timing probes and the budget overlay (above): counts that fail a run.
- **The reviewer**: the Claude Code agent `invariant-reviewer` (`.claude/agents/`) reads a finished change against the written rules,
  runs the guard and the area's tests, and reports what breaks a rule, what weakens a guardrail and what no test enforces. Run it on a
  change of any size before committing it.
