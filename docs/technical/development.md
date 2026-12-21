# Development guide

Start with the root `AGENTS.md` (Codex) or `CLAUDE.md` (Claude Code).

## Choosing checks

Run from the repository root. Build once with `dotnet build EternalWars.sln` before using the Debug shortcuts below.
Rebuild after edits. Finish builds before launching Godot and wait for it to exit before rebuilding.

| Change | Check |
|---|---|
| Source or build files | Run [the guard](#guardrails) manually outside Claude Code. In PowerShell with Git for Windows and no `sh` on PATH, use `& "$env:ProgramFiles/Git/bin/sh.exe" tools/guard.sh`. Confirm a nonzero test count in `tests/EternalWars.Core.Tests/obj/guard.log`. |
| One rule or event | For example, `dotnet test --solution EternalWars.sln --no-build --filter-class "*EventBusTests"`. Replace the class pattern and verify tests were selected. Run the full suite for rule changes or broad edits with `dotnet test --solution EternalWars.sln`. |
| Commands, AI, saves or replays | `dotnet run --project tools/EternalWars.Tools.Sim --no-build -- selftest`. Use [record and replay](#headless-simulator) to reproduce a particular game. Investigate changed pins before regenerating any baseline. |
| Generator or templates | Start with `maps --template duel --seed 1 --maps 1 --days 14` in the simulator. Use the Release commands in [CI](../../.github/workflows/ci.yml) for all templates and speed limits. |
| UI, input or assets | Pick affected [smoke scenarios](#godot-smoke-tests) by name in `tools/smoke-godot.ps1`. The 2D harness exercises the shared rules without the 3D map. See the example below. |
| Frame time or memory | Use [game timing](#game-timing), [editor timing](#editor-timing) or [probes](#scheduled-probes) on an idle machine. |
| Art or packaging | Check [external inputs](#outside-the-repository) before the [model pipeline](#nature-models). For a [release](#release-build), the `release-build` skill packages a committed ref. |

For a quick check of all three apps, set `$env:GODOT` to the .NET console executable in the current PowerShell session.
On Windows, check `$HOME/Desktop/Godot_v4.8-stable_mono_win64/` if it is unset. Follow [Running the apps](#running-the-apps)
for the initial import. Use a fresh output directory to keep earlier captures.

```powershell
$out = Join-Path $PWD ".shots/check-$(Get-Date -Format yyyyMMdd-HHmmss)"
./tools/smoke-godot.ps1 -NoBuild -Jobs 1 -Only 'game-ridges,editor-ridges,harness-guard-battle' -Out $out
```

Check each `godot.log` and inspect the map, editor and battle frames. Missing `res://.godot/imported/` files
can mean that only some apps have imported recent assets. Check LFS files and the shared links, then import the
affected apps one at a time because they share the same source assets and import metadata.

## Toolchain
- .NET SDK 10 (pinned in `global.json`, `rollForward: latestFeature`).
- NuGet packages and the vulnerability audit come from nuget.org alone (`nuget.config`, `RestoreSources` in
  `Directory.Build.props`), whatever feeds the machine's own NuGet settings add.
- Godot 4.8 **.NET edition** (https://godotengine.org/download/windows/), needed only to run the apps.
- gltfpack (meshoptimizer's, `npm install -g gltfpack`), needed only to simplify new models (`tools/simplify-models.py`).
- Python 3.10+ with Pillow (`pip install Pillow`), for the model tools (`tools/*-models.py`, `tools/model-textures.py`,
  `tools/scenery-rows.py`). What these need that the repository does not hold is listed under
  [Outside the repository](#outside-the-repository).
- Binary assets (`*.png`, `*.glb`, `*.wav`, fonts, ...) go through **Git LFS** (`.gitattributes`; `git lfs install`
  once); `*.import` sidecars stay text.

## Running the apps
Apps are standalone Godot projects: `src/Apps/EternalWars.Game`, `src/Apps/EternalWars.MapEditor`,
`src/Apps/EternalWars.Harness2D`. Import `project.godot` in the editor and press F5 (an app-local `.sln` it generates
may be committed), or:
```powershell
godot --path src/Apps/EternalWars.Game [-- --map=<file.ewmap.json>]
```
On a fresh clone, fetch Git LFS assets, build the solution and populate each app's own cache. Repeat the import
for affected apps after an asset update. Set `$env:GODOT` first as described in [Choosing checks](#choosing-checks).

```powershell
git status --porcelain
./tools/link-shared-assets.ps1
foreach ($app in 'Game', 'MapEditor', 'Harness2D') {
    & $env:GODOT --headless --audio-driver Dummy --path "src/Apps/EternalWars.$app" --import
    if ($LASTEXITCODE -ne 0) { throw "Import failed for $app" }
}
git status --porcelain
```

Keep the 4.8 importer defaults in tracked sidecars. Removing them forces a bulk reimport. If a bulk import
logs `get_multiple_md5` failures, compare changed UIDs, compression and mipmaps against the original settings.
Restore unexpected changes and rerun each import until clean. Inspect import logs for errors even on exit 0. Import assigns new resources their `.uid` files. A smoke run does not.
Compare status before and after. Godot can rewrite hundreds of tracked `.import` files for line endings, change
`models/objects/textures/object_antique.png.import` to uncompressed with a new UID, and create sidecars for
another session's untracked pictures. Preserve pre-existing changes and intended metadata. Revert only verified import noise.

App arguments (after `--`): `--map=`, `--new-game` (game opens on the new-game screen, not the main menu), `--replay=<file>` (the
replay viewer on a replay or save),
`--scenario=`, `--settings=`, `--saves=<folder>` (the game's saves and autosaves go there), `--autoinput=` (smoke tests), LAN games (ADR-194): `--host[=<port>]` (opens the host's lobby, default port
47820, discovery on the next port), `--join=<address>[:<port>]` (joins that host's lobby or game), `--name=<player>`, and content overrides `--creatures=`, `--heroes=`,
`--buildings=`, `--artifacts=`, `--artifact-sets=` (a bad file is reported with line and column; the embedded copy
is used instead), `--language=<tag>` (the screens' language for the run, over the setting; `pseudo` for the pseudo-language) and
`--texts=<folder>` (a designer's text tables, a `<language>.csv` each, over the built-in ones; ADR-496), `--no-warmup` (no shader warm-up
when a game begins) and `--pipelines` (logs each frame's render pipeline compilations and the warm-up's; ADR-494). A play-test (the editor's Test, ADR-267): `--player=N` with the map, and `--others=ai|off`, `--reveal`,
`--start=x,y[,level]`, `--day=N`, `--cheats`; the game starts the map at once.

## Files and locations

| What | Format / where |
|---|---|
| Maps | `*.ewmap.json`, `MapDocument` (version history in its doc comment); editor saves to `user://maps/` (`%APPDATA%\Godot\app_userdata\Eternal Wars Map Editor\maps`) |
| Saves | `*.ewsave.json` (ADR-058) in `user://saves` (`%APPDATA%\Godot\app_userdata\Eternal Wars\saves`): game record + label (+ the campaign, ADR-241); load replays commands and checks the digest |
| Campaigns | `*.ewcampaign.json` (ADR-241) in `user://campaigns` or beside their maps in the map editor's `maps` folder (one elsewhere is not opened); each map names a map file in the campaign file's folder (a plain file name, `SafePath`) |
| Replays | `*.ewreplay.json` (`GameRecord`) |
| Ranking (ADR-101) | `ranking.json` in the user data folder (`RankingFile`), each row's record in `ranking/*.ewreplay.json` (a row naming any other file is never read or deleted) |
| Templates | `*.ewtemplate.json`; shipped ones in `src/Core/data/templates` |
| Stamps | `*.ewstamp.json`, `StampDocument` with its own format version. Objects upgrade with the map format recorded in the document. See `tests/.../Data/StampSamples` and `vNN-mapMM` for older map formats. Personal stamps live in `user://stamps/`. Built-in [landscapes](../design/tools.md#editor-stamps) are embedded from `src/Core/data/stamps/`. Pair each with a 320 × 180 game-camera capture at `res://shared/textures/ui/landscapes/<key>.webp` using the same file stem. Check `LandscapeStampTests` and the `editor-landscape-stamps` smoke. |
| Content tables | `src/Core/data/*.csv`, embedded at build time (see below) |
| JSON overrides | `CreatureDefinitionSerializer`, `TerrainDefinitionSerializer`, `MapObjectDefinitionSerializer` (ids in `BuiltInMapObjects`) |

## Headless simulator
`dotnet run --project tools/EternalWars.Tools.Sim -- <command>`; no Godot, drives the core through commands only. Any
command takes `--creatures path.csv`. One class per command (`Commands/`, listed in `SimCommand.All`); the sim without a command prints the
usage made from that list (each command's arguments, options and one-line summary). Options are strict (ADR-224): an unknown option, a
missing or bad value, an option given twice or a missing argument is `error: ...` naming it and listing what the command takes, exit code 2.

| Command | Does |
|---|---|
| `battle haven.pikeman:20,haven.archer:10 inferno.hell-hound:12 [--runs N] [--seed S]` | battle statistics |
| `ai [--runs N] [--level L] [--upgraded] [--spells] [--siege]` | compare the battle AI with the preceding level from both sides of each town matchup |
| `record <file> [--days N] [--seed S] [--computer]` / `replay <file>` | record a game (`--computer`: Red is a computer player, its battles fought within one command) / verify a replay and print how long reading and replaying it took (what loading it costs) |
| `selftest` | determinism + replay check (CI) |
| `game --map towns [--days N] [--runs N] [--record f]` | AI plays every slot; prints fights won/lost by kind, what is left on the map, garrison hero moves |
| `game --template duel [--size N] [--players N]` | same on a new generated map per run (as the new-game screen would) |
| `game ... --weight Name=value` | overrides one `AiWeights` number for the adventure AI (repeatable; only `game`, `maps`, `balance`, `selftest`); an unknown name, a bad value or a negative one is an error listing the names |
| `game ... --fog refog` | plays with shroud and refog instead of permanent reveal (the AI then sees only what is in sight) |
| `game ... --length L` | a tournament map lasts L days (its default, 14, otherwise; an error on any other map), and `--days` defaults to past its battle; every run that reaches the battle prints the champions' levels and army values, and the runs together the least, median and most |
| `game ... --profile` | also the time of each AI turn, its path searches and cost maps (count, routes found, tiles expanded, time; `PathFinder.Counters`), its battle estimates (asked, played, time; `BattleEstimateCounters`), its target lists, memory refreshes, caravan searches, explorations and their tiles, threat lists, enemy reaches and town rounds (`WorkCounters`, with the time spent exploring, on enemy reaches and in the towns) and battles, per player, per week and for the slowest turns, with the memory the turns allocated and the collector's pauses in them. Counts are the same on every run of a seed, times vary by about 10 %; `WorkCountPinTests` pins the counts of two short games ([below](#guardrails)). Run a Release build (`-c Release`) for timings; the latest baseline is in `docs/papers/code-health-plan-2026-12-11.md` (Phase 0) |
| `game ... --max-ms-per-turn N` | exit 1 when a game's computer turns took longer than N ms on average (CI's wide speed limit) |
| `game ... --targets <file>` | writes every target list the adventure AI makes (first run only), as it makes it (`AiTargetTrace`): a heading per list (day, player, hero, tile, movement, army power), then each target's tile, object kind and id (or hero), exact value, opponent, attack, defence, loss, siege and whether it waits for later; two builds that choose alike write the same file |
| `maps [--template t] [--maps N] [--days N] [--seed S]` | per template and size: generates without problems, deterministically, every start town reachable, no validator errors, N days of AI play with no refused command, replays to the same state. CI runs `maps --maps 6 --days 14`; a failure names the repro (`maps --template <t> --seed <s> --maps 1`) |
| `fairness [--template t] [--seeds 20] [--size N] [--verbose]` | per start: mine distance, treasure value, guard power, fairness problems (ADR-117); with `--verbose` also the map analysis's numbers and warnings (ADR-263) |
| `balance [--template duel] [--size N] [--seeds 1] [--seed S] [--days 120] [--factions a,b,...] [--mirrors] [--jobs N] [--csv f]` | AI-vs-AI balance (ADR-495): every ordered faction pairing from both seats on each seed's generated map (the template's smallest size by default), played to the end or the day limit, side by side; per faction wins, losses, undecided games (and who was ahead), the win share with its 95 % interval ("strong" / "weak" when it leaves out 50 %), the mean winning day; the first seat's share, a pairing table, the games' lengths; `--csv` a row per game; exit 1 when a game stopped with an error. Deterministic by seed whatever `--jobs` |
| `density <template\|all> [--size N] [--seeds 20] [--seed S] [--markdown]` | how full the maps are (`MapDensity`), per zone and for the whole map, as means over the seeds: fillable ground, its share under scenery, scenery pieces, objects, obelisks and guards (per 100 tiles too), the mean walk to an object; the template's middle size by default, maps made as Generate many makes them; `--markdown` prints Markdown tables |
| `layout <template> [--size N] [--seed S] [--rects] [--terrain] [--seeds N]` | zone layout as text; `--terrain` the generated map; `--seeds N` batch-checks N seeds with timing |
| `generate <template> --out <file> [--profile] [--max-seconds N]` / `export towns\|demo\|ember --out <file>` | write a generated / built-in map; `--profile` prints each attempt's time by stage (`GenerationProfile`: layout, terrain, connections, settlements, roads, rivers, free paths, treasure, obelisks, signs, path joins, obstacles, water, relief, fairness; the fairness stage runs after relief on the same worker), then each attempt's problems under the stage that met them, `--max-seconds` exits 1 when generating took longer |
| `towns [--runs N] [--upgraded]`, `lines [...]`, `creatures [--write f.csv]` | town-army round robin; creature lines vs their tier; weekly power table |
| `worth [--tiers 1,2,3,4] [--seeds 32] [--yardstick id,...]` | each playable creature line's worth across at least two seeds as ADR-507 measures it ([below](#creature-worth)) |

For a quick reproduction, `maps --template duel --seed 1 --maps 1 --density 0` skips the separate density batch.
Keep that batch for validation. The `density` command exits 1 if any zone mean misses its target.
Use the default 20 seeds to assess the distribution. A single seed can fall outside the band.

Templates are named by name (`"Two against two"`), file key (`2v2`, `duel`, `ffa-4`) or path.
Debug env vars: `EW_SIM_EXPLAIN=10,25` (on those days, each hero's best targets as the AI sees them,
`AdventureAi.Explain`), `EW_SIM_GUARDS=1` (every monster stack, explored or not), `EW_SIM_TRACE=1` (battles, defeated heroes, adventure spells cast, and after each turn where every hero stands with its army power and mana).

## Godot smoke tests
`./tools/smoke-godot.ps1 -Godot <Godot .NET console exe> [-Only 'game-*,editor-minimap'] [-Jobs 8] [-TimeoutSeconds 300] [-NoBuild] [-Png] [-Seed <n>] [-Sound]` runs the scenarios listed in
the script under Movie Maker and saves frames to `.shots/<scenario>/` (`-Only` takes one wildcard or several separated by commas). **Check the frames even on a pass.**
- Each launch has its own timeout. A timeout stops that process tree, records the seed in `godot.log` and fails the scenario.
  Engine errors, unhandled exceptions, nonzero exits and leaked-object or RID warnings also fail the run (ADR-566).
  On Windows and Linux each scenario keeps Godot's user data, including the Vulkan cache, in its own `engine-data/`.
  For intermittent loading problems repeat the same mix with the original worker count and capture stacks before the timeout.
- The game stops playback before a fixed frame limit so the audio mixer can release its streams. For sound checks
  allow two extra frames at the end. Interactive quit and game timing probes give the mixer a short interval before exiting.
- The scenarios run silent (Godot's `--audio-driver Dummy`), as do `perf-editor.ps1`, `perf-game.ps1` and the release script's launch
  check; `-Sound` on the three scripts plays the apps' sound, for checking audio.
- Frames are `frame00000000.jpg`, … (zero-based), cut out of the scenario's `frame.avi` (Motion JPEG). `-Png` writes lossless
  `frame00000000.png`, … instead, for comparing frames exactly; compressing PNGs takes most of such a run (several times slower).
- Scenarios run side by side (`-Jobs`, default half the logical processors, at most 8; more gains nothing), the longest first; each
  is its own Godot process with its own settings file and save folder (`--settings=`, `--saves=`) in its `.shots` folder, next to
  its `godot.log`. Under Movie Maker the apps' windows take no focus (`window/size/no_focus.movie` in each `project.godot`): a
  window taking the focus closes the other windows' drop-down lists and loses their clicks.
  Explicit `move` scenarios run individually after the parallel group at each resolution. Scripted mouse events
  stay local to the game window so the desktop cursor cannot redirect a drag. Use `-Jobs 1` when a frame must be exact.
- A scenario runs at 10 frames a second; `Fps = <n>` in its entry changes that (the turn timer runs at 2, so its minute is 120 frames).
- Game smoke tests default to 1600 × 900 for scripted clicks and material review crops. Set `Resolution = ''`
  to use the game's startup size, as in `game-start-settings`.
- `Settings = '<json>'` starts a game scenario from that settings file (a UI scale, the mirror). `Resolution = '<w>x<h>'` records it at
  that window size: Movie Maker ignores `--resolution`, so such scenarios run in groups of one size with an `override.cfg` beside the app's
  `project.godot`, removed after them; the window must fit on the desktop to be recorded whole. The `hud-*` scenarios shoot the adventure
  HUD at each target size, UI scale and mirror; the `battle-hud-*` ones the battle HUD at each size and UI scale, the timeline at the
  bottom and on top.
- Script entries are `frame:kind:argument`: `click` / `rclick` / `dclick` (`x,y`; `dclick` a double click over four frames), `key` (Godot key name, modifiers before it: `Ctrl+Shift+P`), `hold` (`Key,frames`),
  `wheel` (`up|down,count`), `drag` / `rdrag` (`x1,y1,x2,y2`, over three frames), `text` (letters typed into the focused field),
  `press` (a button by its text), `choose` (an item of the open drop-down list). A click or a drag may name a button instead of a
  point (`click:@Close`), so a layout change does not move it. `expect:<words>` is a check: the scenario fails unless a visible label,
  text field or button holds those words at that frame. `wait:<words>` holds the script from that frame while a visible text holds those
  words (a random map being made, ADR-540): its frames do not count, so the entries after it keep their order however long the work takes;
  give the scenario's `Frames` room for the wait, since a run that ends while waiting fails. `dump` prints the visible buttons, tabs and text fields with their places, for
  writing a script. Replayed by `AutoInput`, whose comment lists every kind.
- Game scenarios start with `--new-game` and `key:Enter` (Start has focus), so they do not depend on the screen layout;
  all start from default settings.
- Every scenario passes `--seed=<n>`, which the new-game screen uses instead of a new seed, so its games and battles are the same every
  run: the entry's `Seed = <n>`, else a seed made from the scenario's name (renaming a scenario changes its seed). `-Seed <n>` plays
  every scenario with that seed instead, to look for a failure under other battles; a failed scenario's line names its seed.
- In a scripted run the battle log's lines also go to the scenario's `godot.log` as `battle log: …`; search them rather than reading
  the log off the frames.
- Maps live in `tools/smoke/` (or come from `sim generate` / `sim export`); `SmokeMapTests` checks they still do what
  the scripts expect.

### Landscape comparisons

After building and importing the game, run the following in PowerShell on Windows.

```powershell
dotnet test --solution EternalWars.sln --no-build --filter-class "*ModelTextureFilesTests" --filter-class "*ReliefSurfaceTests"
./tools/check-landscapes.ps1 -Godot $godot -Out .shots/landscapes
```

Use the Godot .NET console executable for `$godot`. The tests check site and artifact coverage,
surface maps, entrance clearance, architectural scale and both texture tiers. Fetch the LFS models
first since mesh checks skip pointer files. The renderer uses the real game, a fixed seed, day,
camera and isolated preferences. It writes 800×450 PNGs and logs in each preset folder. The atlas
includes every code in TerrainCodes, with the same bent cliff on each dry surface. The original
Willow Ford, The Blue Seam and The Sunken Crown fixtures are under `tools/smoke/landscapes`.
The forest and settlement use deliberately dense repeated groups with open approaches.

Review `comparison.csv` and inspect the images, including changes below the thresholds.
Medium and Low are compared with High at 64×36. The mean absolute RGB error limit is 12%
of full range and luminance contrast must retain 55% of the reference standard deviation
with a two-level minimum. For regression checks add `-Reference .shots/approved` pointing
at a previous capture with the same folder structure and renderer. The same-preset error
limit is 3.5%. Use `-Scenes mill,pass,oasis` for a subset. Rerun just the comparison with
`./tools/compare-landscapes.ps1 -Out .shots/landscapes`.

The density checks request the 2560×1440 map budget and fail on excess triangles, draw
calls or video memory. Inspect the logged CPU and GPU samples separately. Each density
log also gives mean elapsed milliseconds per frame over 60 draws after warm-up, before
readback. Fixed simulation time makes this an unsuitable test of sustained frame rate.

## Editor timing
`./tools/perf-editor.ps1 -Godot <Godot .NET console exe> [-NoBuild] [-Runs N] [-Map <file>] [-Size N] [-Seed S] [-Template T] [-Obstacles none|sparse|normal|dense] [-Dense] [-TimeoutSeconds N] [-ModelTextures 1024|256] [-GpuIndex N] [-Profile Standard|Rx7900Xt] [-LodRollout] [-ImportedGeometry] [-Sound]`
times the map editor on a large map (ADR-278): it generates a 256 × 256 two-level map from `ffa-8` into `.perf/` (once; `-Dense` a
192 × 192 one with every zone's obstacles dense, about 20000 scenery pieces, ADR-425; `sim generate --obstacles`; named by the generator
version, so a new generator makes a new map; one saved with problems is timed with a warning), then runs the editor in a real window with
vsync off and `--map=<file> --perf=<report>`. `EditorPerfProbe` opens the map as File → Open does, times idle frames, paints a Terrain
stroke of real mouse events that crosses new ground every frame, waits for the Problems panel's check, and writes `EditorTimings` to
`.perf/run<N>/report.txt`. For LOD rollout, use `-Profile Rx7900Xt -LodRollout` and the RX 7900 XT adapter.
The switch reports slow painting as advisory (ADR-713). Missing samples, opening, validation and resource
failures still block rollout. Without the switch the RX profile enforces the target of 120 FPS
mean while painting on both High (`-ModelTextures 1024`) and Medium (`-ModelTextures 256`) at the editor's
1600 × 900 default. The script checks the adapter and the loaded texture tier. The editor has no Low tier or
low-end hardware support (ADR-705). The default `Standard` probe keeps a 60 FPS diagnostic threshold.
The RX profile rebuilds with C# optimizations enabled. When reusing a build with `-NoBuild`,
first run `dotnet build EternalWars.sln -t:Rebuild -p:Optimize=true`. Rebuild without the property
to return to ordinary stepping in the debugger.
Both require opening within 3 s (from the command to the first frame that shows the map), and no frame over
50 ms while the map is validated (nor the validation's copy on the main thread). A missed budget or an error
in the log fails the script, as does a map that did not open or a run past the timeout (300 s). The report's first line names what the
map holds: its objects, the scenery among them and the ground clutter pieces with the time building them took. The times are this
computer's: compare runs on one machine. The report also has the renderer's load (`RenderLoad`, ADR-521) on the last idle frame and at
the end: draw calls, primitives, video memory, nodes alive (and outside the tree) and the batches the map's objects are drawn with.
These are counts: they do not depend on how fast the machine is (the draw calls and primitives are the same on every run; the video
memory moves by a few per cent). On both Medium and High the idle frame and the frame after the stroke must each
stay within 3,550 draw calls, 11 million primitives and **5,500 MB of video memory**. The editor probe counts
1,024² bytes per MB (`EditorTimings.FrameBudget`, ADR-563 and ADR-724). These limits still apply with
`-LodRollout`. Record any increase in an ADR.
The report also has what drawing the idle frames and the stroke's frames took on the GPU and on the CPU (`idle render`, `paint render`,
ADR-533: a GPU time near the frame time says the picture holds the frame up, not the stroke's work), the frames after the first that built
the level not shown and the dearest of them (`built later`), and two switches of the level shown, to the other level and back
(`level switch`), so building that level later is seen not to slow the switch. `-ModelTextures 256` times the editor with the models'
light texture set (its preference written into the run's folder, ADR-552).
Use `-GpuIndex N` in either timing script and verify the selected adapter in each `godot.log`.
Both reports give nearest-rank p50 and p95 for frame intervals and renderer CPU and GPU samples.
For a same-build control with imported levels and full ground cover, pass `-ImportedGeometry` to the editor
or `-GameArguments '--geometry-imported-lods','--geometry-full-cover'` to the game in a debug build.
See the [geometry checks](geometry-plan.md#step-10--verify-and-roll-out-by-family) for paired runs.

## Adventure terrain arrays

With the Godot .NET editor binary, set `$env:EW_BAKE_TERRAIN = '1'` in PowerShell, run
`./tools/smoke-godot.ps1 -Godot <console exe> -Only game-map-budget` and clear the flag with
`Remove-Item Env:EW_BAKE_TERRAIN`. Inspect the frames and include all three Git LFS resources under
`src/Godot/EternalWars.Godot.Assets/textures/terrain/adventure/` when changing terrain art or packing.
The layout check detects renamed, added or removed inputs. Replacing a picture in place requires a rebake.
The battlefield still reads the source textures.

## Nature models

Preserve UV2 (glTF `TEXCOORD_1`) on both texture tiers of the post windmill and brook mill.
Fixed vertices carry zero. Each moving triangle carries its axle in local XY (sails) or YZ (wheel) on all
three vertices. Keep the axle more than half a unit from the origin so `mill.gdshader` can distinguish it
from compressed zeroes. After re-export, run `ModelTextureFilesTests` with LFS files and inspect `game-mills` in motion.
Set the [screen-space triangle budget](geometry.md) in the brief at the shared 1440p reference.
Run the role-specific intake check on the finished GLBs and baked pack, then measure the imported LOD.
This applies to every model family, including guards, sites and pickups.

For original procedural packs use Python 3.11+ with NumPy. The landmark generator also needs SciPy for rock fractures and Pillow to sample the terrain textures. Generate in staging first.

```powershell
python tools/landscapes.py .shots/landscapes
python tools/landmarks.py .shots/landmarks
python tools/mine-models.py .shots/mines/objects
python tools/site-models.py .shots/sites/objects
python tools/ground-scatter.py .shots/scatter
```

The site generator builds the visitable buildings, gates and towns from the `site_*.py` workshops.
Use `--group towns` for the eight playable towns or `--group inns --group markets --group lodges`
for the 26 regional buildings. Compare them with [the faction paintings](../content/faction-art.md).
Copy the generated GLBs into `models/objects/`
beside the mine pack's shared textures. Import all three apps and check `game-map-sites`,
`game-object-services`, `game-placeholders` and `editor-towns`. The guard checks the fitted approach
and material slots for each variant. `RegionalArchitectureTests` checks style selection and viewer changes.

### Shared object finishes

The site and mine workshops use [one recipe source](../../tools/object_finishes.py) for Weathered
stone, Timber and Alloy (ADR-743). The GLBs retain their original material descriptions. Godot
binds each structural slot to a shared `models/objects/finishes/*.tres` through the GLB import
settings. Keep site and mine normal strength separate. Preserve vertex colour, the original UVs,
the packed occlusion, roughness and metallic channels and each effect or product slot.

1. After adding a workshop GLB, import it once for the sidecar. From the repository root run
   `python tools/object_finishes.py --write`, inspect the changed bindings, then import all three apps.
   The command checks the source recipes and refuses unrelated material overrides. Keep custom
   finishes in their own named slots.
2. Run `python tools/object_finishes.py` to check the generated resources and bindings without writing.
   Run `python tools/test_model_parts.py` for assembly and rejection tests. Both need LFS content,
   and the second needs NumPy.
3. Use [geometry verification](geometry.md) for `site`, `town`, `mine` and `pickup`. The last group
   includes the Eyes of the Magi. The check compares the actual imported material with the shared
   resource. Check the [camera comparisons](../papers/asset-reuse-production.md#shared-object-finishes)
   before expanding the set.

### Landscape and landmark models

Copy the landscape and landmark GLBs and their shared textures into `models/scenery/`. Concatenate
`terrain.csv` followed by the headerless `landmarks.csv` to make `src/Core/data/scenery-variants.csv`.
Keep variant keys even when several rows use the same GLB. `WallArt` places one wall segment on each
blocked cell. `TerrainArt` selects a mesh, finish and orientation for shared landmarks. The landmark
generator reads those bindings into the staging file `landmark-materials.csv` for the preview.
`ScreeArt` fits shared meshes to different original bounds, including the tor, cypress and gravel pairs.
Keep their separate texture sets in both resolutions. Generate both procedural packs together.
The landmark generator calls `habitats.py` for compact natural formations, mushroom colonies and wells.
These meshes share a normal and roughness map per family, with separate albedos per variant.
All three maps use 1024 × 1024 pixels with mipmaps. Run `tools/model-textures.py` to refresh their 256 px light copies.
Their four atlas regions hold ground, structure, secondary material and accents. Use the per-family budgets in
`habitats.py` (5,186–8,710 triangles). The generator refines exposed edges and bakes sky visibility into vertex colours.
The terrain and clutter families use the same generator and atlas layout. Keep the models covered by `ReviewedOriginalsUseTheirOwnMeshes` as standalone GLBs when regenerating packs. Some families have a single remaining variant after review. `conifers.py` generates species-specific needle albedos for three retained conifer meshes. Keep the original bark, cutout coverage and wind shader. The canopy overrides live with the scenery textures in both resolutions.
The outcrop and adit textures store ground, rock, mineral inclusions and wood in four quadrants.
Shared ruins also sample the wood quadrant for rafters. Fissure textures reserve the top 24 rows
for the channel. The cypress uses backwater, bark and foliage
surfaces in that order and retains the waterline origin.
After Game import run Godot with `--path src/Apps/EternalWars.Game --script "$PWD/tools/landmark-preview.gd" --resolution 1200x1200 -- "$PWD/.shots/landmarks"`
to verify imported bounds and triangle counts and render the contact sheets.
The mine pack goes in `models/objects/`. The scatter GLBs go
in `models/clutter/` and its six rows belong in `scenery-models.csv` once. Preserve existing sidecars.
Use compressed mipmapped textures with normal-map import for normals. The 256 px sets need no smaller
copy. Run the per-app imports, the scenery tests and both `*-landmarks` smoke scenarios. Check entrance
clearance, wall gaps, rotations and the light graphics setting. The editor offers named models directly.
The generator chooses the base rows only, preserving their weights. See ADR-571.

`python tools/nature-models.py <folder> [--check]` (Python 3.10+) takes the supplied Godot packs, unzipped each into a folder of its own
under `<folder>`, into `models/nature/` (trees, dead trees, shrubs, obstacles, remains, buildings, farmyard props) and `models/clutter/` (walkable
clutter), under this project's names (`tree_<species>`, `deadtree_<name>`, `shrub_<species>`, `obstacle_<name>`, `building_<name>`,
`rural_<name>`, `clutter_<name>`; its `PACKS` table maps a pack's folder to its prefix, `RENAMED` tells apart a name two packs share). It leaves out the
packs' collision hulls, takes the embedded pictures out into the folder's `textures/` (a picture with the same bytes written once) and
gives each a `.import`; it also keeps each pack's notes (its footprint and bounds JSON, its index CSV, its readme) in
`tools/model-packs/<pack>/` (ADR-565). Then list each model in `src/Core/data/scenery-models.csv` (its role, the grounds it suits, two or more, what it
stands for, its facing and weight; an obstacle its own row in `scenery.csv`, a large one its `scale` and its outline as the footprint, a
model made for shallow water its `seat` `waterline`, one a pack made at another size than the rest its own `scale`; stony clutter dresses
`pebbles`, and each ground a clutter piece lists must draw its kind, `GroundClutter.Look`). A pack's ground or theme in a name (`clutter_tundra_`,
`obstacle_cursed-lands_`, `clutter_shallows_`, `obstacle_wasteland_`, `obstacle_blight_`…) is dropped: the catalog lists the grounds, and a `clutter_<terrain>_` file it does not list
is that ground's earlier stony piece. A name an earlier pack's model already has is refused: add the new one to `RENAMED` (`--replace` lets
a changed pack replace its own file). `python tools/scenery-rows.py <spec.csv> [--check]` writes those rows from a spec (`model,kind,name,terrains,facing,scale,seat,dresses,footprint`,
one line a model): an obstacle's footprint is worked out from its pack's outline at its scale (the cells the outline covers two fifths
of, drawn at the scale times `SceneryModels.LargeGrowth`), or given; it refuses a model already listed, one without its GLB, a row id in
use and fewer than two grounds. `--footprints <pack> --scale 0.2` prints a pack's footprints at a scale, to choose one: about 0.32 for
pieces of 2–5 m, 0.2 for 8–14 m; a piece of six cells or more joins the large pieces the filler draws first (ADR-416), so a kind of
big set pieces may need a rarer kind of its own (the butte, ADR-564). Then run `tools/simplify-models.py`, `tools/model-textures.py`
and import the apps (ADR-554). Running it again changes nothing (a model the simplifier made from the pack's file counts as the pack's own); `--check` writes nothing and exits 1
when a model or picture would change.

### Walkable ground cover

After changing a clutter source, its albedo or a shared gravel binding in `ScreeArt`, run
`python tools/ground-cover.py` with NumPy and Pillow. Check in `models/ground_cover.glb` and import the apps.
The game and editor share these named meshes, including plants in flower beds. Each source supplies a single opaque
mesh with vertex colours. The baker samples the albedo, thins small disconnected parts and collapses short edges
within each remaining part. `python tools/ground-cover.py --check --report` checks the catalogue, reports source
and runtime triangles, enforces fewer than 1,000 per mesh and verifies the pack byte for byte (ADR-623).
Check the result at play distance in `game-nature` and `editor-nature`.

## Model simplification
The simplifier's goals guide the first pass. The [geometry check](geometry.md) enforces the final intake
limits independently. Rework the source or author LODs if the error limit prevents a safe reduction.

`python tools/simplify-models.py [--check] [--report] [model…]` (Python 3.10+, gltfpack on the PATH) simplifies, in place, each nature,
clutter and map-object model with more triangles than its size on the map calls for (ADR-563): a goal by what it is (`target`: an
obstacle 8,000 triangles on one cell, 10,000 on two, 12,000 up to four, 16,000 up to nine, 20,000 beyond; a dead tree 8,000, a tree
10,000, a shrub 6,000, a catalog clutter piece 2,000, a map object 8,000), with gltfpack's simplifier held to an error of half a percent
of the model's size (normals, colours and texture coordinates weighed too), so a model whose shape would suffer stops short of its goal
and keeps more. A mesh whose triangles share almost no vertices is tried again across its seams, at the same limit, unless it is clutter.
Left alone: a model with a cut-out (alpha) material, whose leaf cards make a coarser crown when fewer, and the models in `KEPT`. The
limits were set by rendering each model beside its original; check a new pack's models the same way before trusting them: run it with
`--keep .compare/originals` from the repository root (each model it changes is copied there first), then `python tools/compare-models.py --godot <Godot .NET
console exe> [model…]`, which renders each original (left) beside its model (right) close up, in a bare Godot project copied from
`tools/model-compare/`, to `.compare/shots/` and eight to a page to `.compare/sheets/` with their triangle counts. Play-distance smoke
shots hide the losses; thin grass blades, leaf cards, cactus spines, roof tufts and seed heads are the first to go. The goals are soft:
a model whose look suffers keeps its triangles (the owner, ADR-563). A simplified
model keeps in its `asset.extras.simplifiedFrom` the hash of the file it was made from: running it again changes nothing, and
`nature-models.py` takes it for its pack's own. Run it after the intake and before `model-textures.py`; `--check` exits 1 when a model would
change, `--report` also names the models it kept.

## Model texture sets
`python tools/model-textures.py [--check]` (Python 3.10+ with Pillow) builds the two model texture sets (ADR-552).
Full images are at most 1024 px per side. The light set uses at most 256 px under `256/textures/`.
Guards, catalog finishes and [tiered nature imports](#nature-texture-tiers) select images separately.
Other models with at least one large image still need a second GLB in `256/`. It has the same bytes
for external pictures, or embeds the reduced images for a self-contained model.
Normal maps are scaled as vectors and made unit length again, colour with alpha
premultiplied, and a picture a material cuts out by alpha keeps its share of texels over the cut-off. A new light file usually gets its full
file's `.import` settings. [Guard paint](#guard-paint) has separate settings for each use. The full run removes unused light files. Run it after adding or changing a
model, then import the apps; `--check` writes nothing and exits 1 when a set is out of date, and the guard test `ModelTextureFilesTests`
fails then too. Which set is drawn: `ModelTextureSets` (the game's graphics level, the editor's Model textures preference); the ground clutter
always draws the light set (ADR-562).

### Nature texture tiers

For a single-mesh nature model with external maps, set `import_script/path` in the full
`.glb.import` to `res://shared/models/nature_tiers.gd` (ADR-740). Keep the original material
and PNG references in the GLB. The [importer](../../src/Godot/EternalWars.Godot.Assets/models/nature_tiers.gd)
records each surface's texture slots in order as `nature_maps` on the root and clears the imported
texture references. Keep unpainted Stillwater and Ghostfire surfaces in the same order.
The [map loader](../../src/Godot/EternalWars.Godot.Shared/Map/SceneryModels.Nature.cs) reads these
names during prefetch, binds the selected textures on private materials and then applies wind and
other effects. Preserve both PNG sets, including small images shared by both resolutions.

The [foliage table](../../src/Godot/EternalWars.Godot.Assets/models/nature_foliage.json)
maps each original obstacle filename to its full and light filenames, in that order (ADR-742).
Keep the full URI in the GLB. The importer stores a pair only when the two filenames differ.
Trees use their own names. Keep distinct 256 px albedos for the 0.38 obstacle and 0.39 tree
cutoffs. The full willow normal stays separate from the birch normal. If their reduced maps
diverge, split that entry before regenerating. Reimport affected GLBs after a table change.
Check the source paths with `tools/model-textures.py --check` and regenerate leaf coverage
with `tools/leaf-mips.gd`. Compare the [texture audit](../papers/asset-reuse-production.md#shared-texture-imports)
before removing any original.

Leave the catalog finishes and the reviewed Cotton Hummock, Roped Lava and Sea Cobbles pairs
on their own bindings. Before retiring a duplicate, compare the two GLBs and all imported
material slots, reimport each app and verify both texture sets and every packed LOD.
See the [package and residency checks](../papers/asset-reuse-production.md#nature-geometry).

### Guard paint

[Guard generation](../../tools/guards/generate.py) writes one geometry-only `models/creatures/guard_<id>.glb`
per creature, replacing dots with underscores in the mesh name. Keep the single `Paint` slot, the original
UVs and the UV2 motion weights. Edit only the 512 × 512 RGBA portrait under `textures/ui/creatures/`
(ADR-744). [ModelTextureSets.Guard](../../src/Core/EternalWars.Core.Domain/Presentation/ModelTextureSets.cs)
uses the original dotted catalog ID for both world files. Each path keeps its own Godot UID.

| Imp texture under the shared asset root | Pixels | Compression | Mipmaps |
|---|---:|---|---|
| `textures/ui/creatures/icon_creature_inferno.imp.png` | 512 | Lossless | Off |
| `models/creatures/textures/icon_creature_inferno.imp.png` | 512 | High quality VRAM | On |
| `models/creatures/256/textures/icon_creature_inferno.imp.png` | 256 | Lossless | On |

For paint-only edits run `python tools/model-textures.py --guards-only` from the repository root.
The [texture tool](../../tools/model-textures.py) reads the creature catalog, copies the source
bytes to Full and downsamples the portrait with premultiplied alpha for Light. It seeds missing
world import files and preserves existing ones. Keep both generated PNGs and their sidecars in
version control so a fresh clone can import without Python. If the outline or pose changes,
follow the [depth and geometry workflow](../../tools/guards/README.md#regenerate) as well.

Run `python tools/model-textures.py --guards-only --check` for a read-only comparison and
`python tools/test_guard_paint.py` for regeneration tests. Import all three apps. With each app as the Godot project,
run [geometry-index.gd](../../tools/geometry-index.gd) with `-- verify <absolute models/lods directory> guard`.
This checks the portrait, both paints and the shared visible and shadow indices. Run [preview.gd](../../tools/guards/preview.gd)
twice with the Game project and `-- <output directory> idle full` or `idle light`. Use separate output folders.
Check the exported pack for both sets of PNG imports and a single imported scene per creature.

### Deadwood finish

The [deadwood models](../papers/material-closeout.md) each have one geometry-only GLB (ADR-584, ADR-585).
`src/Core/data/material-bindings.csv` lists art variant, resolved mesh, ordered source material,
slot and finish. The imported name is `ew_<slot>`. A variant can change the finish while keeping the
source layout. `material-finishes.csv` lists the map stems, including any used only by overrides.
Use one static opaque part with UV0, normals and vertex colours. Keep green roughness, blue metallic,
normal strength 0.84 and vertex tint. The original does not use red for ambient occlusion.
The converter checks accessor ranges and actual UV coordinates. Each surface needs at least one
triangle with UV area. Inspect grain direction and local stretches in the rendered model as well.

Use Python 3.10+ with Pillow and gltfpack on PATH for over-budget inputs. Use fresh staging directories.
Keep proposed table edits in a separate directory and pass `--catalog <directory>` to stage and apply
so the backup captures the previous tables. Omit it to reproduce the checked-in catalog.

```powershell
python tools/material-build.py --packs $packs --stage .perf/review
python tools/material-build.py --packs $packs --stage .perf/publish --apply .perf/prior
python tools/material-build.py --packs $packs --stage .perf/repeat --check
python tools/nature-models.py $packs --check
python tools/model-textures.py --check
python tools/test_material_pipeline.py
```

Intake normalizes embedded PNGs, applies the usual simplification budget and checks the ordered
surfaces before conversion. GLB extras retain the normalized SHA-1 and the SHA-256 of the input to
conversion. Keep the simplifier's source SHA-1 when present. Generate both finishes and light images
in staging before publication. Review any stale paired GLB separately. The second build must report
zero differences. Restore with `python tools/material-build.py --restore .perf/prior`, then rebuild
and reimport. Restoration refuses to overwrite subsequent edits.

Build and import Game and MapEditor sequentially. In a separate linked and imported copy, run
`./tools/material-probe/run.ps1 -CopyRoot $copy -Godot $godot` to exercise both orders, wind,
preview reuse and light/full/light transitions. The probe also checks mirrored scenery, including
double reflections, shadow meshes and levels of detail. The game exits through its audio director
so the mixer can release playback even with the Dummy driver. ObjectDB and RID leak warnings
fail the probe. It temporarily instruments the copy. Rebuild before
exporting. Launch the standalone release from its output directory with `--verbose --log-file <file>`
at High and Low on each fixture below. Use a fresh process for each. Check the pack against the
current audit with `python tools/material-export.py $pack --audit $audit` and the log flags below.
Each declared finish must load in its own tier, at most once per process. Cover new variants in a fixture.

For the [paired environment trials](../papers/material-waves.md) use the same commands with all converted packs.
Each recipe in `material-finishes.csv` defines the source layout. A dash in both detail columns means
albedo only. Bark keeps its original uncoloured vertices. Canopy and understory require two-sided
masked cards and a 0.39 cutoff in both tiers. The converter works from original packs each time.
Keep the editor closed on the publication tree so it cannot recreate invalid sidecars between writes.
An identical light pair for a newly enrolled model is included in rollback. Verify removal of both
the light GLB and its sidecar. A divergent light model stops publication.

After both imports, rerun `python tools/test_material_pipeline.py` and the texture check.
Compare any changed import settings with the reviewed sidecars, especially normal compression,
mipmaps and UIDs. An incremental scan may still reference retired textures. Reimport affected
scenes in the disposable copy and require clean scans and resource logs before release.

Run `*-materials*,*-material-grove*,*-material-quarry*,*-material-deadwood*` at seed 1. The optional
`hold:Q,6,camera` event keeps the camera key down without opening the quest log. For each of
`materials`, `material-grove`, `material-quarry` and `material-deadwood`, append one
`--full-log $high --light-log $low` pair to the export check. Generate the paired review with
`python tools/material-sheets.py $before $after .shots/review.html` using the two smoke directories.
Add `--deadwood` for the six production trees or `--range` for the five grove camera positions.

After reimport, run the `*-materials*` smoke cases at seed 1 and compare frames 10 and 21. For a slot-only
intake test, generate `python tools/deadwood-stump.py .shots/stump.glb`. In a disposable copy replace
the split ash GLB with this file, reimport both apps sequentially and repeat the cases. Keep staging files
out of the shipping folders. See the [pilot comparison](../papers/master-material-library-plan.md#2-prove-the-binding-path-with-deadwood).

## Battle timing

Run the [field and siege probe](../../src/Godot/EternalWars.Godot.UI/Hud/BattlePerfProbe.cs)
on a quiet GPU with the game's assets imported (ADR-741). Pick the local GPU index for the
[hardware profile](#game-timing). Use separate output folders. The script reuses the numbered run folders.

```powershell
dotnet build EternalWars.sln
foreach ($scene in 'Field','Siege') {
    ./tools/perf-game.ps1 -NoBuild -Battle $scene -Restarts 3 -Profile Rx7900XtHigh -GpuIndex 0 -Out ".perf/battle-$scene"
}
```

`-Battle` selects the field or Stonewatch smoke map and defaults to seed 42. The siege requires
a successful gate shot. Standard uses 2560 × 1440 and accepts a settings file. Named profiles
fix output, adapter and preset as below. Use `-Restarts 10` to repeat the complete sequence in
one process and `-Runs` for fresh processes. Keep the memory policy fixed within a comparison.

Each row covers one phase of one cycle. Frame time runs from one process frame to the next,
including the triggering command. Entry covers the first battle frame. Add opening time for the
automatic turns before the player can act. The zoom sweep moves in, out and back. The shot includes
the ensuing responses. Restore rebuilds the open view from the current battle after damage. It
does not round-trip a save file. Resolve finishes by quick combat. Return measures the first frame
after closing the report. Compare settled map and menu counts across cycles for retained objects.

Use `-BattleExit` with `-Battle` and several restarts to leave at a particular point. `Map` stops
before the encounter. `Entry` includes the automatic opening and idle sample. `Shot` includes
the responses. `Restore` includes the rebuilt field. `Result` leaves the report up. `Return`
(default) closes it and waits on the map. Compare the menu rows from the second cycle onward.
For a real save and load after breaking the gate, run the `game-siege-reload` smoke scenario.
The Godot log splits field preparation into the opening batch, dressing assembly, ground
including that dressing, structures and actors. Compare the total command frame in the report
separately. The batch shares the twelve-request cap (ADR-628). Only ground images and
standalone scenery imports without dependencies can join it. A debug run with scripted
input can use `--battle-missing-guards` to exercise the placeholder figures without asset edits.

CPU and GPU columns give recent viewport render times in milliseconds and can lag by several
frames. Use whole-frame times for transitions. Counts and memory are independent phase maxima.
The probe checks commands, restoration, the gate breach and camera return. Review the
[proposed budgets](../papers/battle-scene-plan.md#performance-gates) against the report separately.

## Game timing
`./tools/perf-game.ps1 -Godot <Godot .NET console exe> [-NoBuild] [-Runs N] [-Map <file>] [-Size N] [-Seed S] [-Template T] [-Obstacles none|sparse|normal|dense] [-Dense] [-TimeoutSeconds N] [-GpuIndex N] [-Profile Standard|Zen4Low|Rx7900XtHigh] [-Zoom 7|15|28] [-Settings <file>] [-Memory KeepLess|Auto|KeepMore] [-Switches N] [-Seconds N] [-Restarts N] [-Reveal] [-GameArguments ...] [-Sound]`
times the game on a large map played hot-seat (ADR-472), on the same generated maps as `perf-editor.ps1` (`.perf/`). It runs the game in a
real window with vsync off and `--map=<file> --perf=<report>`: `PerfComposer` starts the map with every colour played by a person here, and
`GamePerfProbe` times the start (to the first frame that shows the map), idle frames once the town layouts asked for are built, a slow pan
of the camera round the map, then eight turns ended one after another (`-Switches 16`, `--perf-switches=16`, a second round): each switch from End turn to the end of the frame that shows the next person's map, and the frames after it.
The probe then leaves play and starts the same map again. Use `-Restarts 3` to repeat this cycle three times in one process.
The report includes video memory after each transition (ADR-660). Use `-Seconds 15` for at least 15 seconds each of idle and
panning. Check the count over the profile's frame budget as well as mean FPS. Use `-Dense -Reveal` as a separate stress test with every
player's map revealed by the play-test rules. Inspect the run's Godot log for renderer errors before accepting timings.

Use the two hardware profiles for [scenery rollout](geometry-plan.md#step-10--verify-and-roll-out-by-family) (ADR-705, ADR-728).
Each fixes the output including the HUD even on a smaller desktop. Select the local adapter with `-GpuIndex`.
The script checks its reported name, quality, output size, profile and requested zoom. Verify the host CPU as several integrated
adapters report the same name. Use the default `Standard` probe for other hardware or custom `-Settings`.

| Profile | GPU | Graphics | Output | Minimum mean FPS, idle and pan separately |
|---|---|---|---|---:|
| `Zen4Low` | Ryzen 7 7700X integrated Radeon | Low | 1280 × 720 | 20 |
| `Rx7900XtHigh` | Radeon RX 7900 XT | High | 1920 × 1080 | 120 |
| `Standard` | General check | High by default | Follows the window | 60 |

Run `Zen4Low` separately at `-Zoom 7`, `-Zoom 15` (default) and `-Zoom 28` metres on both maps.
Check each distance independently against 50 ms per frame on average. At 720p, Low renders
the 3D scene at 75% (960 × 540). This already reaches Auto's 540-line minimum, so the scale
should stay at 75% throughout the run. The report gives the end-of-idle scale and panning range.
If a Full HD estimate is useful, label it separately and interpolate frame times from measurements
bracketing that size at the same scale and camera. Only direct measurements count toward rollout.

`GameTimings` goes to `.perf/game-run<N>/report.txt`, with how many objects the switches kept and drew again (the map view's
`LastRebuild`); `godot.log` (and the script's output) has a line a switch with the part spent in End turn and its events, and under it
what the views' handlers took of it, the eight dearest by view class and what each heard (`HandlerTimes`, ADR-521): a slow switch names
its handlers. All profiles require a start within 7 s and no switch over 400 ms. The report also has the
renderer's load (`RenderLoad`) on the last idle frame, the dearest frame of the pan and at the end, the shadow passes' share of the
draw calls and primitives last (`shadows N / M`), and what drawing idle and moving frames took on the GPU and CPU (`idle render`, `pan render`,
ADR-529): a GPU time near the frame time says the GPU holds the frame up, and then the counts say which pass.
The idle frame and pan peak must stay within 1,000 draw calls and 2 million primitives. The active graphics
preset sets the video memory limit, including for custom settings. High allows **3,700 MB**, Medium
**1,900 MB** and Low **900 MB**. The probe counts 1,024² bytes per MB (`GameTimings.FrameBudget`, ADR-563 and ADR-724).
After eight switches the frame draws every person's view of the objects. The final frame is exempt from
the rendering limits, but the run fails when more than
1,500 more nodes are alive after the switches than before, or any more outside the tree. `-Map tools/smoke/quests.ewmap.json` times a map whose two people know the same objects, so the
switches keep them. `-Settings <file>` starts every run from that settings file (`{"interface":{"atmosphere":false}}` to time the map
without its mood, `{"interface":{"graphics":"Low"}}` at the cheapest graphics level, ADR-530). `-Memory` is the memory setting the runs play with
(ADR-558), Keep less by default (also put into a `-Settings` file that has none): one town layout kept, so the budgets hold the map's own
video memory and a switch that builds the next person's layout; `-Memory KeepMore -Switches 16` times the switches with every person's
layout kept (the log has a line for each layout built, with the video memory then). `-GameArguments '--pipelines'` passes the game more arguments (the pipelines each frame compiled are printed with
the switches). The times are this computer's and vary with its state (a laptop's switches by several times from run to run): compare
runs made one after another on one machine, and trust the counts and the handlers' shares before the milliseconds.

## Scheduled probes
`./tools/probes.ps1 -Godot <Godot .NET console exe> [-Smoke] [-SmokeOnly <wildcards>] [-SmokeJobs N] [-SkipAtmosphereOff] [-NoBuild] [-NoRestore] [-TimeMarginPercent 100] [-VideoMarginPercent 5] [-NodeSlack 2] [-DryRun]`
(ADR-535) builds the solution once, then runs `perf-game.ps1` on the benchmark map, again with the atmosphere off, `perf-editor.ps1`
and with `-Smoke` the whole smoke suite: one after another, silent, a failing probe not stopping the next; one run at a time (a
lock in the history folder). `-DryRun` (or `-WhatIf`) prints the commands without running them.
- **The history**: each run in `.perf/history/<yyyy-MM-dd_HHmm>_<short commit>[-dirty]/` (git-ignored): `run.txt` (machine, user, graphics
  cards, on mains power at the start and the end, the commit and the tree's changes, Godot processes already running), `build.txt`,
  a folder a probe (`game`, `noatm`, `editor`, `smoke`) with the report, `godot.log`, the script's `output.txt` and `exit.txt`, and
  `probes.txt` with the comparison. The apps' saves and caches are deleted; the smoke frames stay in `.shots/`, and only the failed
  scenarios' logs are copied.
- **The index**: `.perf/history/index.csv`, a line a run: `date`, `machine`, `commit`, `dirty`, `on_mains`, `map` (the generated map's
  name, with the generator version), then a status column a probe (`build`, `game`, `noatm`, `editor`, `smoke`: `ok`, `missed` a
  budget, `failed`, `skipped`, or empty when not run) followed by its numbers: the game's start in seconds, idle and pan fps, the
  switch's mean and worst ms, and its idle frame's draw calls, primitives, video MB, nodes, orphan nodes and batches with the nodes and
  batches after the switches (`game_end_*`); the same times and two counts with the atmosphere off (`noatm_*`); the editor's open
  seconds, idle and paint fps, the paint's worst frame and its idle frame's counts; the smoke scenarios passed and failed; the run's
  folder. `-ParseOnly <report>` prints the numbers it reads from one report; `-CompareOnly` compares the last two lines again.
- **A regression** is a count that grew against the previous line of the same machine: draw calls, primitives, batches, orphan nodes
  and failed smoke scenarios exactly, nodes by more than `-NodeSlack`, video memory by more than `-VideoMarginPercent`. A time worse by
  more than `-TimeMarginPercent` (100 %: twice as slow) is listed as slower and fails nothing. Counts and times are not compared when the
  map changed, times not when the power source did. Exit 1 when the build or a probe failed, a probe missed a budget, or a count
  regressed. A count that is meant to grow (more on the map, on purpose) is a regression once: the next run compares with it.
- **The timer**: `./tools/schedule-probes.ps1 -Register -At HH:mm -Godot <exe> [-DaysOfWeek Monday,Thursday] [-Smoke] [-ProbeArguments ...] [-TimeLimitHours 4] [-Force]`
  creates the current user's scheduled task `EternalWars probes`: it runs only while the user is logged on (the probes open real windows
  on the GPU) and on mains power, never wakes the computer, skips a missed time, runs at normal priority and stops after the time
  limit. It says what it will create and asks first (`-WhatIf` only says it). `-Status` (the default) shows the task, its last and next
  run, the index's last line and its comparison; `-Unregister` removes the task and keeps the history. The times are the machine's own:
  read a column down the index on one machine, never across machines.

## Town scene budget
F3 in the game shows the rendering budget overlay (ADR-308) on every screen: the frame's triangles, draw calls (the shadow passes'
share beside them), the game's video memory and the frame time (CPU and GPU), each against the town scene's budget (`TownSceneBudget`:
1.5 M triangles, 2,000 draw calls with the depth pass and the shadow cascades counted, 1 GB, 60 fps, or 40 on a Steam Deck), and the town
scene's opening time (a second). `--budget` starts with it shown and logs a `Budget [<town type>]: …` line every ten frames, and an
error the first time a scene (the map, a battle, a town) is over the triangles, the draw calls or the video memory, which fails a smoke
scenario (ADR-521);
`--budget=2560x1440` also renders the 3D that wide whatever the window. `./tools/smoke-godot.ps1 -Only game-town-budget` goes round the
eight fully built greybox towns twice that way with the memory setting's Keep less (one layout kept), `game-town-budget-kept` with Auto
(the layouts kept while the video memory leaves room, ADR-558; a `Town layout built in … ms` line for each layout built): read the numbers in
its `godot.log`. `game-map-budget` does the same for the adventure map with its HUD (Ember
March at 2560×1440), `game-battle-budget` for a siege battle (`Budget [battle]`); Godot's draw call count is the 3D scene's, the 2D HUD's canvas is not in it. The times are the machine's own.

## Release build
`./tools/build-release.ps1 -Godot <Godot .NET console exe> [-Ref <commit|branch|tag>] [-Smoke] [-SkipTests] [-InstallTemplates] [-KeepWorktree] [-NoZip] [-KeepOld]`
makes a Windows x64 release of the game from a commit (`HEAD` by default), never from the working tree: uncommitted changes are not in it.
It checks the commit out into a temporary git worktree, runs `dotnet test` (with `-Smoke` the smoke suite too), exports `EternalWars.Game`
with the "Windows Desktop" preset in its `export_presets.cfg`, starts the exported game into a new game and fails on an error in its log,
and zips it: `build/release/EternalWars-windows-x64-<sha>/` and `.zip`, the logs and the launch's frames in `<name>-logs/`. A successful build
deletes the earlier releases there, so only the latest is left (`-KeepOld` keeps them; a failed build deletes nothing). Ship
`EternalWars.exe`, `EternalWars.pck` and the `data_EternalWars.Game_windows_x86_64` folder together. The Godot .NET export templates
of the editor's exact version must be installed (`%APPDATA%\Godot\export_templates\<version>.stable.mono\`); `-InstallTemplates`
downloads them (about 1.2 GB) and verifies the archive against the reviewed SHA-512 before extraction.
The `release-build` skill uses this script. Release builds require the same locked restore and dependency audit as CI.

## Continuous integration

[CI](../../.github/workflows/ci.yml) builds and runs the tests and simulator self-test on Linux and Windows.
Windows runs the suite in Swedish and plays a seeded eight-player map. To repeat the culture check after a Debug build,
run `dotnet tests/EternalWars.Core.Tests/bin/Debug/net10.0/EternalWars.Core.Tests.dll -culture sv-SE`.
Linux plays every template and checks the turn and generation speed limits.

The Godot job checks out LFS objects, links shared assets and imports each app in sequence with
`tools/import-ci.ps1`. The smoke suite uses Xvfb and software Vulkan for real input and rendering.
Budget scenarios require nonzero triangle counts and fail on excess triangles, draw calls or video memory.
Movie capture timings depend on the runner.

[Nightly budgets](../../.github/workflows/render-budgets.yml) run the game and editor probes on the default branch.
Give one self-hosted Windows runner a unique label and set the repository variable `EW_PERF_RUNNER` to that label.
Use a fixed GPU and an interactive desktop with PowerShell 7, Git LFS and `GODOT` pointing to the Godot .NET console
executable. The job skips when the label is unset.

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
    not seen. New text goes in the text table (`Texts.Key`, `Texts.Line`), and a file moved to it has its count lowered.
- **Pinned work** (`WorkCountPinTests`, `Tools/WorkCounts.*.txt`): every work counter and the state's digest of two short computer
  games (a duel of four weeks, in which the two meet, and four players for two). A change that makes the AI search more, or play differently, fails with the old and new numbers. When the change is meant
  (a rule, a creature's numbers, an AI weight), rewrite the files with `EW_UPDATE_PINNED=1 dotnet test …` and read the difference
  before committing it. The variable is refused where `CI` is set, so a build server never rewrites a pin; an agent's shell sets
  `CI` too, and there `CI= EW_UPDATE_PINNED=1 …` is the deliberate way.
- **Budgets** in the timing probes and the budget overlay (above): counts that fail a run.
- **The reviewer**: the Claude Code agent `invariant-reviewer` (`.claude/agents/`) reads a finished change against the written rules,
  runs the guard and the area's tests, and reports what breaks a rule, what weakens a guardrail and what no test enforces. Run it on a
  change of any size before committing it.

## Outside the repository
What a machine needs beyond a clone, and what only the owner holds:
- **The model packs**: the owner's ChatGPT-made Godot packs, as zips grouped in sets (their machine, `Downloads/New folder/3d models
  set <n>`). The repository holds what was made of them (the models and pictures in `models/nature/` and `models/clutter/`) and each
  pack's notes in `tools/model-packs/<pack>/`, enough to work out footprints again; `nature-models.py --check` and a re-intake need the
  unzipped packs. The other art (icons, portraits, terrain, scenery) came the same way, as zips in that folder.
- **Tools to install**: Godot 4.8 .NET, gltfpack, Python 3.10+ with Pillow ([Toolchain](#toolchain)). The scripts take the Godot
  console executable as `-Godot` (or the `GODOT` variable) and `--godot`.
- **Local output** git ignores: `.shots/` (smoke frames), `.perf/` (the timing probes' maps; delete the generated one when the generator
  changes), `.compare/` (model comparisons), `.claude/worktrees/` (agents' worktrees, about 0.7 GB each; removing them is the owner's call).

## Working with agents
Notes for a Claude Code session or its agents:
- **Fan-out agents** (an audit, parallel reviewers) run with `model: opus`: larger models use up the session's limit before the
  agents finish. Keep the count and the briefs tight.
- **Agents' worktrees** leave their changes uncommitted; bring each in as a patch: in the worktree `git add -A` and
  `git diff --cached HEAD --binary > agent.patch`; in the main tree `git add -A`, then `git apply --3way --whitespace=nowarn agent.patch`
  (unmerged files: `git diff --name-only --diff-filter=U`; `git reset -q` after if nothing is to be committed). Give each agent its ADR
  number in advance; use `git -C <worktree>` rather than `cd` into one; give each agent a scratch folder of its own. Under the parallel
  load three or four network timing tests (`LobbyTests`, `NetLimitsTests`, `LanGameTests`) can fail; they pass alone.
- **Long runs**: the whole smoke suite takes about 40 minutes at `-Jobs 8`, prints nothing until the end and wants no Godot build while
  it runs (count the new `.shots/*/godot.log` for progress); about 25 scenarios take 5–6 minutes. Scripts run Godot silent
  ([Godot smoke tests](#godot-smoke-tests)).
- **A LAN check in Godot** is two Movie Maker processes (`-- --host=<port>` and `-- --join=127.0.0.1:<port>`, each its own
  `--settings=`, `--saves=`, `--autoinput=`, the same `--seed=`). Movie Maker runs about twice real time and ignores `--max-fps`, so the
  two drift: start the client about 300 ms after the host and press the host's Start late (about frame 300); repeat each step a few
  times 40 frames apart; the client trails by about 65 frames, more after battles. Never send a bare Enter on a LAN map (it focuses the
  chat line): answer End turn's question with `press:End the turn`. Q (quick combat) works only against the computer; a guard offering
  to join wants `press:Fight`. A "forcibly closed" on the client is usually the host having quit.
- **Flat bright grass** in shots is the painted grass texture (ADR-473: `textures/terrain/grass.png` is nearly one green), not a
  rendering fault; compare with shots made after it.

## Conventions
- Rules from `CLAUDE.md` apply (Tier 1 if it compiles without `using Godot;`, `partial` nodes, `Bind(...)`,
  commands only, `GameState.Random`). Events: [event-system.md](event-system.md).
- Namespaces follow folders (`EternalWars.Core.Domain.Heroes`).
- All projects build with warnings as errors. After changing dependencies, run `dotnet restore EternalWars.sln` and include
  the changed `packages.lock.json` files. CI runs `dotnet restore EternalWars.sln --locked-mode -p:NuGetAudit=true -p:NuGetAuditMode=all -warnaserror`
  before building. Dependabot checks NuGet packages and pinned GitHub Actions weekly.
- The core writes a file whole or not at all: through `AtomicFile` (a part file beside the target, moved over it), never
  `File.WriteAll*` in place (`AtomicFileTests` checks).
- Tests: `MethodUnderTest_Scenario[_Expected]`. Adventure-map tests use `TestWorld` ASCII maps (legend in its doc
  comment; `TestWorld.Road(...)`; `TestWorld.Start(state)` pre-reveals the map unless the test is about fog; heroes
  carry `DefaultArmy()`, 1500 MP) and issue commands with `SessionCommands` helpers (`session.Step`, `MoveTo`,
  `EndTurn`, `AutoResolve`, ...). Rule-level battle tests place units with `TestBattle`.
- Commits: imperative mood, small and focused.

## Controls (placeholder)
| | Game | Editor | Harness |
|---|---|---|---|
| Select hero | Click, Tab, hero list | Select tool | Click |
| Hero / town screen | H / T, hero or town list, entering an own town; Escape closes | — | Click the town |
| Move hero | Click tile (preview), click again; arrows / numpad | Move tool (M), or drag a selected hero | Same |
| Level | L or button | L or button | — |
| Camera | WASD pan, Q/E rotate, wheel zoom | same | — |
| [Capture](../design/presentation.md#camera-and-ui) | F7 flyover, F8 cinematic, F11 clean view, F12 screenshot, Esc return | F11 hide panels | — |
| Edit | — | LMB with the active tool (Shift + click: a line); Ctrl+Z / Ctrl+Y; Ctrl+X / C / V / D | — |
| Battle | Point to preview, click move / attack (from the pointer's side) / shoot; W wait, D defend, R retreat, Q quick combat (`BattleHotkeys`); wheel zoom; Enter / Esc leave the result | — | Click; same keys |
| Save / load | F10 or Menu; F5 quick save, F9 quick load; autosave at turn start (two slots) | — | — |

## Content tables
Every table in `src/Core/data` (ADR-071) is a CSV with columns matched by header name (Excel's semicolon CSV works;
extra columns such as `notes` are ignored). Ids are referenced by maps, saves and code: rename with care. Apps,
tests and the default catalog use the copy embedded at build time; to try an edit without rebuilding, pass the
matching `--creatures=`-style flag (apps) or `--creatures path.csv` (sim). `DataTableSchemaTests` checks every table's
columns, ids and references; other tests check balance rules (e.g. nine upgradeable lines per town, tiers getting
stronger, no copy-pasted stat lines).

### Text tables
The lines the screens show (ADR-496) are in `src/Core/data/text/<language>.csv`, one table per language, embedded at build time:
columns `key` and `other`, plus `zero`, `one`, `two`, `few`, `many` where the language's plural needs them; `#` rows are comments. A key
is lower-case words joined by dots (`menu.new-game`), and a line's arguments are written `{name}` (`{{` for a brace); every language keeps
English's arguments. Code names a key through `Texts.Key("…")` (a control's text, which Godot's translation shows and redraws) or
`Texts.Line("…", ("name", value))` / `Texts.Plural("…", count, …)` (a finished line). A key a table lacks falls back to English. A new
language is a new CSV with `language.name` in its own words; it appears in the game menu's Language setting. `LocalisationTests` checks
that every key the code names is in `en.csv` and that every table's arguments match; `--language=pseudo` (or the `game-pseudo` smoke
scenario) shows which lines are keyed. To try an edit without rebuilding, pass `--texts=<folder>`.

### Editing creature stats
`creatures.csv` (ADR-044), one row per creature.

| Column | Meaning |
|---|---|
| `id` | `town.kebab-name` |
| `name`, `town`, `tier` | display name; town id (empty for neutrals); tier 1–5 |
| `size` | `Small` (2×2 cells), `Medium` (3×3), `Large` (4×4) |
| `upgrade` | id of the upgraded form (same town and tier) |
| `attack`, `defense`, `min_damage`, `max_damage`, `health` | per creature |
| `speed`, `map_speed`, `initiative` | battle cells per turn; HoMM3-scale adventure speed; turn order |
| `shots` | ammunition; empty or 0 = melee |
| `morale`, `luck` | −5…+5, empty = 0; the hero's are added in battle |
| `fight_value` | how dangerous one creature is (ADR-187), read by the battle AI and wherever army strength is weighed; empty = derived from the stats (`DerivedFightValue`) |
| `growth`, `gold`, `resources` | weekly growth, a whole number or one and a half (`2.5`: one more in the even weeks, ADR-509); gold cost; other costs like `mercury 1` |
| `tags` | words separated by `;` (`human; holy`) |
| `capabilities` | up to five, `;`-separated: `Flying`, `PackHunter 20`, `SpellImmunity mind`, `Caster chaos.fireball 1` (a spell table id, or `rebirth`), … (`CapabilityKind`) |

### Creature worth
`sim worth` measures what ADR-507's rules ([towns-and-economy.md](../design/towns-and-economy.md#creature-worth)) are about: for each line
of the playable towns, how many of the base and of the upgrade win half their fights against one creature of each yardstick (Radiant
Spirit, Behemoth, Colossus by default), fought to the end by `StackDuel` (Core.Domain/Battles: bare sides, no retreat, the battle AI on
grass, a seed per fight, each side attacking in half), as the geometric mean over the yardsticks. A smaller count is a stronger creature;
"/grow" divides it by the weekly growth (equal for lines of equal weekly worth), "×base" is the upgrade's worth over its base, and the
summary gives each tier's median line (shooters left out) and its worth over the tier below (the mark is 2.5, tier 4 the anchor). With
`--creatures` it measures an edited table. To retune a creature, scale its health and damage together (worth goes with √(health ×
damage)), measure again, and move its `fight_value` by the same worth ratio; an upgrade never goes below its base's stats. Tier 5 is the
yardstick, so its row says nothing. The four tiers take about a minute.

### Editing artifacts
`artifacts.csv` (ADR-061) and `artifact_sets.csv` (`id, name, effects, notes`; a set needs two or more pieces).

| Column | Meaning |
|---|---|
| `id`, `name` | kebab-case id, display name |
| `slot` | `Head`, `Neck`, `Cloak`, `Body`, `Weapon`, `Shield`, `Ring` (two fit), `Boots`, `Misc` (three fit) |
| `tier` | `Minor`, `Major`, `Relic`: what a map pickup of that tier can roll |
| `set` | id in `artifact_sets.csv`, or empty |
| `effects` | `;`-separated, e.g. `attack 2`, `income gold 100`, `skill machines.ballistics 1`, `spells 1-2`; the words and units are `ArtifactEffect`'s table and `ArtifactEffectKind`'s doc comments (`Artifacts/ArtifactTypes.cs`); negatives work |
| `notes` | effects the game cannot apply yet are marked "Not yet" |
| `pieces` | for an **assembled relic** (ADR-121): `;`-separated ordinary artifacts (two or more, each in one relic only); the relic's `slot` is its first piece's and blocks the others' slots; relics never drop, only pieces |

Pickups `artifact.minor` / `.major` / `.relic` roll at game start; the editor can fix one (`SetArtifactPickup`).

### Editing town buildings
`buildings.csv` (ADR-046, ADR-050), one row per building level.

| Column | Meaning |
|---|---|
| `id`, `level`, `name` | building id (`town-hall`, `fort`, …); level 1, 2, … without gaps; display name |
| `town` | empty: shared by every town. A town type: that town's rows replace all shared levels of the building, or add a town-only building (ADR-074); level `0` removes the shared building from that town (ADR-112) |
| `gold`, `resources` | cost (`lumber 5; ore 5`) |
| `requires` | `blacksmith 1; fort 2`; `dwelling-3 1` is met by any tier-3 dwelling |
| `income` | daily while this is the highest level built: `gold 500` |
| `growth` | flat weekly bonus for every dwelling of a tier: `dwelling-1 5` (ADR-112) |
| `kind` | the town screen Hall's column: `core`, `military`, `magic`, `dwelling` or `unique` (empty: unique); the first level's counts (ADR-296) |

`dwelling-1` … `dwelling-5` price the dwellings of a tier (level 1 builds, 2 upgrades) for every line of that tier; the
lines come from the creature table. The 7-of-9 rule (ADR-030) is in code.

`rumours.csv` (ADR-296) holds the taverns' rumours for maps without their own: `id, text, notes`, one line each. A text may name
`{strongest}`, `{richest}`, `{mosttowns}` with `{towns}`, and `{treasure}` with `{where}`; the game fills them, and does not tell a line
naming something it has not got.

### Town layouts
The town screen's 3D scene (ADR-297) reads one Godot scene per town type: `scenes/towns/<town>.tscn` in `EternalWars.Godot.Assets`
(`res://shared/scenes/towns/`), its root a `Node3D`. It holds the diorama (ground, water, trees, mountains) and a `Marker3D` plot for every
building and dwelling line of the town type, anywhere under the root, named `plot_` and the plot's id with dots as underscores
(`TownOverview.PlotNode`): `plot_town-hall`, `plot_mage-guild`, `plot_dwelling-haven_footman`. A plot may have these children:

| Child | Meaning |
|---|---|
| `Model` (`Node3D`) | the layout's own greybox of the building, shown while it is built |
| `Hover` (`Area3D`) | its `CollisionShape3D`s are what the pointer picks (as boxes around each shape); without it, a box around what the plot shows |
| `Focus` (`Marker3D`) | where the camera looks at the building; without it, 3 m above the plot |

A built plot shows `models/towns/<town>/<plot id>_<level>.glb` (or the nearest lower level's) when there is one, else its `Model`, else a
block sized by the building's kind with a roof and a sign. The root's `Camera` is the scene's hero shot, and its `WorldEnvironment` and
`DirectionalLight3D` its light; a layout without them gets defaults. Moving a plot moves the building: no code changes.
`TownLayoutTests` fails when a layout lacks a plot for a building or line of its town type, or has one for something the town has not;
in the game, `TownScene3D` reports an error when it loads a layout without a plot for one of the town's buildings or lines (smoke
`game-town-layouts`, which opens a fully built town of each type). Every playable town type has a layout (ADR-300); a town type without
one shows the key painting.

The town type's painting `textures/ui/backgrounds/towns/bg_town_<town>.jpg`, once it exists, is the sky of a layout whose
`WorldEnvironment` has a sky (`shaders/town_sky.gdshader`): its middle where the hero shot looks and its horizon on the horizon. The root's
metadata `sky_span` (the painting's width in radians, 2.1) and `sky_horizon` (its horizon's height from the bottom, 0.35) adjust the fit.
Without the painting the layout's own sky shows.

Besides the plots a layout holds the town's scenery (ADR-301), shown as the town has it (`TownScenery`); every piece is a marker that
`TownDressing` builds in the town's siege look, unless the marker has children of its own (the layout's art):

| Node | Meaning |
|---|---|
| `Walls` with `Post0`, `Post1`, … and `Gate` (`Marker3D`s) | the wall's line in order and its gate: sections, gatehouse, moat outside (away from the plots) and towers, as the siege has them |
| `Streets/Village`, `Streets/Town`, `Streets/City` | shown from that settlement on (the town hall's level 1, 2, 3) |
| `Street*` in a street group | a strip of paving; metadata `size` (`Vector2`, width × length along the marker's Z) |
| `House*` in a street group | a house; metadata `size` (`Vector3`) |
| `Banner*` in a street group | a banner in the owner's colour with the faction's charge |
| `HeroBanner` | where the garrison hero's banner flies; without it, on top of the town hall's plot |
| a plot's `Land` | shown while the plot is not built or its line is closed |
| a plot's `Homes` | the citizens' homes on a closed line once the town has the Capitol; without it, a few greybox houses |

`TownLayoutTests` fails on a layout without a `Walls` line (two posts and a gate) or without houses for each settlement.

### Editing heroes
`heroes.csv` (ADR-048).

| Column | Meaning |
|---|---|
| `id`, `name`, `town` | `town.name`; display name; town id |
| `class` | `Warrior` or `Mage` |
| `preferred` | base id of a tier 1–4 line of the same town (a campaign hero's may be tier 5); each tier 1–4 line has one standard mage and one standard warrior |
| `specialty` | `skill <id>`, `spell <id>` or `resource <resource> <amount a day>` |
| `skills` | `offense.melee Basic; tactics.tactics Advanced` (ids in `BuiltInSkills`) |
| `spell` | the spell a mage with a spell book starts with when its specialty is not a spell (ADR-511): a level-1 spell of its school; empty otherwise |
| `attack`, `defense`, `spell_power`, `knowledge` | starting primary stats (empty = 0) |
| `campaign` | `yes` for a campaign hero (ADR-298): never drawn at random, in play only where a map places it; empty otherwise |
| `figure` | `Male` or `Female` costume cut for this portrait (ADR-701). Set it for every shipped hero. Older tables and heroes without a roster portrait use the male cut for their class. |
