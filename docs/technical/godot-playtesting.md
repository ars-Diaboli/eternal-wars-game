# Godot playtesting

[Guide index](development.md)

## Godot smoke tests

Run `./tools/find-smoke.ps1 -Feature battle -Input controller` for fixture, seed, inputs, expectations
and action frames. Filter with `-Only 'game-hero-*'` or `-Resolution 1280x720`. Add `-History .shots/run`
to read recorded duration. The underlying `smoke-godot.ps1 -List` expands the actual scenario definitions
without generating fixtures, importing, building or launching the game. Generated map names refer to base fixtures.

On Windows compare matching captures with
`./tools/compare-shots.ps1 -Before .shots/base -After .shots/new -Only game-battle-pad -Frames 31,44,55`.
Omit Frames for first, middle and last common frames. Use `-Crop 100,100,400,240` to enlarge a region.
Open the labeled sheets, full-resolution absolute RGB differences and summary.csv under the new output
directory. Check seeds, resolution and action timing before interpreting differences. JPEG compression can
change pixels. Movie Maker measurements help diagnose captures. Use live probes for performance decisions.

For a Vulkan surface error, keep the failing `godot.log` and repeat the same seed at `-Jobs 1`.
Both `smoke-godot.ps1` and `perf-game.ps1` accept `-RenderingDriver vulkan -GpuIndex 0`.
Check the device name in the log. On a second pass select another Vulkan adapter, or try
`-RenderingDriver d3d12` on Windows. Device numbering can differ between drivers. The runners
fail if Godot falls back from an explicit selection. A recorded movie can still contain all
frames when swap-chain resize fails. Preserve that failure and check the active display session
before comparing another driver. The game and both runners keep Godot's defaults without flags.

`./tools/smoke-godot.ps1 -Godot <Godot .NET console exe> [-Only 'game-*,editor-minimap'] [-Jobs 8] [-TimeoutSeconds 300] [-NoBuild] [-Png] [-Seed <n>] [-Sound]` runs the scenarios listed in
the script under Movie Maker and saves frames to `.shots/<scenario>/` (`-Only` takes one wildcard or several separated by commas). **Check the frames even on a pass.**
- Each launch has its own timeout. A timeout stops that process tree, records the seed in `godot.log` and fails the scenario.
  Engine errors, unhandled exceptions, nonzero exits and leaked-object or RID warnings also fail the run (ADR-566), as does a text-table
  key or an unfilled `{argument}` on a visible control, menu or 3D label: `ShownKeys` looks every five frames (ADR-756). It does not see
  text that a control draws itself.
  A stale actor LOD also fails the run, even when the original mesh still renders. Reimport the affected
  app and [verify its actor packs](geometry.md#map-pilot-levels) before changing any index buffers.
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
  text field or button holds those words at that frame. `expect-no:<words>` fails it when one does. `expect-focus:<words>` requires a visible, enabled button
  with those words in its label to own focus. Use it after `joy:DpadDown` and again after `joy:B` to check
  where focus returns. `wait:<words>` holds the script from that frame while a visible text holds those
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
