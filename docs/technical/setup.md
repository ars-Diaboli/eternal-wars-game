# Setup

[Guide index](development.md)

## Toolchain
- .NET SDK 10 (pinned in `global.json`, `rollForward: latestFeature`).
- NuGet packages and the vulnerability audit come from nuget.org alone (`nuget.config`, `RestoreSources` in
  `Directory.Build.props`), whatever feeds the machine's own NuGet settings add.
- Godot 4.8 **.NET edition** (https://godotengine.org/download/windows/), needed only to run the apps.
- gltfpack (meshoptimizer's, `npm install -g gltfpack`), needed only to simplify new models (`tools/simplify-models.py`).
- Python 3.10+ with Pillow (`pip install Pillow`), for the model tools (`tools/*-models.py`, `tools/model-textures.py`,
  `tools/scenery-rows.py`). What these need that the repository does not hold is listed under
  [Outside the repository](setup.md#outside-the-repository).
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
for affected apps after an asset update. Set `$env:GODOT` first as described in [Choosing checks](testing.md#choosing-checks).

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
is used instead; in a LAN game every computer needs the same files, ADR-780), `--language=<tag>` (the screens' language for the run, over the setting; `pseudo` for the pseudo-language) and
`--texts=<folder>` (a designer's text tables, a `<language>.csv` and a `content/<language>.csv` each, over the built-in ones; ADR-496, ADR-773), `--no-warmup` (no shader warm-up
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

## Outside the repository
What a machine needs beyond a clone, and what only the owner holds:
- **The model packs**: the owner's ChatGPT-made Godot packs, as zips grouped in sets (their machine, `Downloads/New folder/3d models
  set <n>`). The repository holds what was made of them (the models and pictures in `models/nature/` and `models/clutter/`) and each
  pack's notes in `tools/model-packs/<pack>/`, enough to work out footprints again; `nature-models.py --check` and a re-intake need the
  unzipped packs. The other art (icons, portraits, terrain, scenery) came the same way, as zips in that folder.
- **Tools to install**: Godot 4.8 .NET, gltfpack, Python 3.10+ with Pillow ([Toolchain](setup.md#toolchain)). The scripts take the Godot
  console executable as `-Godot` (or the `GODOT` variable) and `--godot`.
- **Local output** git ignores: `.shots/` (smoke frames), `.perf/` (the timing probes' maps; delete the generated one when the generator
  changes), `.compare/` (model comparisons), `.claude/worktrees/` (agents' worktrees, about 0.7 GB each; removing them is the owner's call).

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
