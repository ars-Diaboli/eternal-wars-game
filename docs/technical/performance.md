# Performance

[Guide index](development.md)

## Editor timing
`./tools/perf-editor.ps1 -Godot <Godot .NET console exe> [-NoBuild] [-Runs N] [-Map <file>] [-Size N] [-Seed S] [-Template T] [-Obstacles none|sparse|normal|dense] [-Dense] [-TimeoutSeconds N] [-Quality High|Medium] [-GpuIndex N] [-Profile Standard|Rx7900Xt] [-LodRollout] [-ImportedGeometry] [-Sound]`
times the map editor on a large map (ADR-278): it generates a 256 × 256 two-level map from `ffa-8` into `.perf/` (once; `-Dense` a
192 × 192 one with every zone's obstacles dense, about 20000 scenery pieces, ADR-425; `sim generate --obstacles`; named by the generator
version, so a new generator makes a new map; one saved with problems is timed with a warning), then runs the editor in a real window with
vsync off and `--map=<file> --perf=<report>`. `EditorPerfProbe` opens the map as File → Open does, times idle frames, paints a Terrain
stroke of real mouse events that crosses new ground every frame, waits for the Problems panel's check, and writes `EditorTimings` to
`.perf/run<N>/report.txt`. For LOD rollout, use `-Profile Rx7900Xt -LodRollout` and the RX 7900 XT adapter.
Both profiles target a mean of **30 FPS while painting** and **90 FPS during animated standby** (ADR-776).
The probe checks whether the visible map is advancing its animation clock when the idle sample starts.
With animation off, it still reports idle frames and checks resource use. It skips the standby speed check.
These are minimum benchmark targets. They do not cap the editor's frame rate.

The default `Standard` probe and standalone RX runs enforce the applicable targets. With `-LodRollout`
slow frame rates are advisory (ADR-713, ADR-776). Missing or invalid required samples, opening, validation
and resource failures still block rollout. Check High (`-Quality High`) and Medium (`-Quality Medium`)
at the editor's 1600 × 900 default. The RX profile checks the adapter, selected budget and loaded texture size.
The editor has no Low tier or low-end hardware support (ADR-705).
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
memory moves by a few per cent). The idle frame and the frame after the stroke must each
stay within 3,550 draw calls and 11 million primitives. Video memory is limited to **5,700 MB** on Medium
(normal) and **7,700 MB** on High. Both use 1024 px model textures. Both probes count 1,024² bytes per MB
(`EditorTimings.FrameBudget`, ADR-563 and ADR-748). These limits still apply with
`-LodRollout`. Record any increase in an ADR.
The report also has what drawing the idle frames and the stroke's frames took on the GPU and on the CPU (`idle render`, `paint render`,
ADR-533: a GPU time near the frame time says the picture holds the frame up, not the stroke's work), the frames after the first that built
the level not shown and the dearest of them (`built later`), and two switches of the level shown, to the other level and back
(`level switch`), so building that level later is seen not to slow the switch. Legacy `-ModelTextures 256` and `1024` select Medium and High respectively (ADR-750).
Use `-GpuIndex N` in either timing script and verify the selected adapter in each `godot.log`.
Both reports give nearest-rank p50 and p95 for frame intervals and renderer CPU and GPU samples.
For a same-build control with imported levels and full ground cover, pass `-ImportedGeometry` to the editor
or `-GameArguments '--geometry-imported-lods','--geometry-full-cover'` to the game in a debug build.
See the [geometry checks](geometry-plan.md#step-10--verify-and-roll-out-by-family) for paired runs.

## Battle timing

Run the [field and siege probe](../../src/Godot/EternalWars.Godot.UI/Hud/BattlePerfProbe.cs)
on a quiet GPU with the game's assets imported (ADR-741). Pick the local GPU index for the
[hardware profile](performance.md#game-timing). Use separate output folders. The script reuses the numbered run folders.
Battle launches through this script queue behind each other in the same login session,
even on different adapters. Keep other games, smoke tests and builds idle while sampling.

```powershell
dotnet build EternalWars.sln
foreach ($scene in 'Field','Siege') {
    ./tools/perf-game.ps1 -NoBuild -Battle $scene -Restarts 3 -Profile Rx7900XtHigh -GpuIndex 0 -Out ".perf/battle-$scene"
}
```

`-Battle` selects a fixed encounter and defaults to seed 42. `-Battle Siege` requires
a successful gate shot. Standard uses 2560 × 1440 and accepts a settings file. Named profiles
fix output, adapter and preset as below. Use `-Restarts 10` to repeat the complete sequence in
one process and `-Runs` for fresh processes. Keep the memory policy fixed within a comparison.

`-Battle Deployment` gives the field hero Expert Tactics. It measures the step to the
width prompt (`prompt`), a half-second pause (`choice`), and the command choosing 34 columns
(`entry`). It exits after the idle sample. Compare fresh processes with and without
`-GameArguments '--no-battle-prefetch'`. Check the prompt and the worst frame during
the choice as well as entry. While the local player chooses, the view requests at most one
eligible source per frame after the prompt, up to 12 in total. Choosing immediately cancels
unsent work. The view collects submitted requests on entry or exit and always uses the
selected width to place scenery.

`-Battle Spells -Seconds 10 -Runs 3` plays five rounds of a crowded Stonewatch siege.
Use normal battle speed and the acting player camera. Each round measures the command
frame (`*-cast`) and at least one second from the command through playback. The hero casts
Meteor Shower on an occupied square, Call the Herd, Fire Wall, Thornwall and Darkness.
Only the intervening Defend commands use Instant playback. The `advance` rows include
those commands and their automatic responses. The `zones` sample holds the camera for
at least 180 frames and the requested number of seconds with all three zones and a live
summon. The probe checks their visibility again after restore. `-BattleExit Shot` stops
after the sustained sample. Use `-GameArguments '--spell-frames'` in a separate run to
inspect the casts, first damage, zones and restored field. PNG encoding distorts timing.

Each row covers one phase of one cycle. Frame time runs from one process frame to the next,
including the triggering command. Entry covers the first battle frame. Add opening time for the
automatic turns before the player can act. The zoom sweep moves in, out and back. The shot includes
the ensuing responses. Restore rebuilds the open view from the current battle after damage. It
does not round-trip a save file. Resolve finishes by quick combat. Return measures the first frame
after closing the report. Compare settled map and menu counts across cycles for retained objects.

`frames.csv` beside each battle report records the measured frames in order. Match `cycle`,
`phase` and `frame` to the worst frame in `report.txt`. The five pipeline columns count
compilations since the previous process tick. Unmeasured ticks reset the baseline too.
A nonzero `draw` means compilation during drawing. Surface creation can
also stall a frame. Counts alone cannot tell how much of a stall came from compilation.
`first_damage=1` marks the first matching spell damage played for a measured cast.
Compare its whole-frame `ms` with the command frame and the intervening animation.
The elapsed time from cast to damage includes intentional travel time.
The `command` value on each spell line measures synchronous execution, including
event handlers. For a newly arriving stack, the Godot log splits guard lookup and
loading (`guard`) from building, binding and attaching the stack (`mount`). Both
are part of command execution. Avoid adding them to the whole-frame time.

Use `-BattleExit` with `-Battle` and several restarts to leave at a particular point. `Map` stops
before the encounter. `Entry` includes the automatic opening and idle sample. `Shot` includes
the responses. `Restore` includes the rebuilt field. `Result` leaves the report up. `Return`
(default) closes it and waits on the map. Compare the menu rows from the second cycle onward.
For a real save and load after breaking the gate, run the `game-siege-reload` smoke scenario.

For a separate camera check add `-BattleViews` to a full field or siege run with animated combat.
The local script supplies the commands. The visible view uses the replay viewer's read-only seats
on the live session. Another view has neither side at this computer. The probe checks the shot,
control permissions, hidden field attachments (including during restore) and return to the original
map camera. Inspect `view-<cycle>-<phase>.png` beside each report. Frame readback and PNG encoding
distort timings. Keep these reports out of performance comparisons. LAN clients still receive
only their own battles (ADR-195).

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

Use the two hardware profiles for [scenery rollout](geometry-plan.md#step-10--verify-and-roll-out-by-family) (ADR-705, ADR-748).
Each fixes the output including the HUD even on a smaller desktop. Select the local adapter with `-GpuIndex`.
The script checks its reported name, quality, output size, profile and requested zoom. Verify the host CPU as several integrated
adapters report the same name. Use the default `Standard` probe for other hardware or custom `-Settings`.

| Profile | GPU | Graphics | Output | Minimum mean FPS, idle and pan separately |
|---|---|---|---|---:|
| `Zen4Low` | Ryzen 7 7700X integrated Radeon | Low | 1280 × 720 | 6 |
| `Rx7900XtHigh` | Radeon RX 7900 XT | High | 1920 × 1080 | 120 |
| `Standard` | General check | High by default | Follows the window | 60 |

For routine integrated checks (ADR-748), run one normal-sight `Zen4Low` pass at 15 m
(166.67 ms mean per phase) and one revealed forest pass at **4 FPS** (250 ms mean).
The forest fixture is distinct from the generated `-Dense` map. Use the local integrated adapter index
in these commands and a fresh output directory for each run.

```powershell
./tools/smoke-godot.ps1 -Integrated -GpuIndex 1 -Out .shots/zen-smoke
./tools/perf-game.ps1 -Profile Zen4Low -GpuIndex 1 -Zoom 15 -Out .perf/zen-normal
./tools/check-landscapes.ps1 -Godot $env:GODOT -IntegratedGpuIndex 1 -Out .shots/zen-forest
```

The smoke subset runs the Low map and siege scenarios serially. Inspect their frames and
`Zen4Low/15.png` from the forest run. The latter times 48 settled frames by wall clock.
Reserve other zooms, repeated runs and additional integrated scenarios for targeted investigations.
At 720p, expect integrated Low Auto to start at 1280 × 720 and allow a fallback to
960 × 540 under [sustained GPU pressure](geometry.md#map-lighting-and-adaptive-rendering).
Check the end-of-idle scale and panning range in the report. Fixed Low uses 960 × 540.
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
preset sets the video memory limit, including for custom settings. High allows **5,700 MB**, Medium
**3,800 MB** and Low **1,900 MB**. Reserve **7,700 MB** for a future Ultra preset. Ultra is unimplemented.
The probe counts 1,024² bytes per MB (`GameTimings.FrameBudget`, ADR-563 and ADR-748).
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
3.2 M triangles in a town and 1.5 M elsewhere, 2,000 draw calls with the depth pass and the shadow cascades counted, the [active game preset memory limit](#game-timing), 60 fps, or 40 on a Steam Deck), and the town
scene's opening time (a second). `--budget` starts with it shown and logs a `Budget [<town type>]: …` line every ten frames, and an
error the first time a scene (the map, a battle, a town) is over the triangles, the draw calls or the video memory, which fails a smoke
scenario (ADR-521);
`--budget=2560x1440` also renders the 3D that wide whatever the window. `./tools/smoke-godot.ps1 -Only game-town-budget` goes round the
eight fully built towns with upgraded dwellings twice that way with the memory setting's Keep less (one layout kept), `game-town-budget-kept` with Auto
(the layouts kept while the video memory leaves room, ADR-558; a `Town layout built in … ms` line for each layout built): read the numbers in
its `godot.log`. `game-map-budget` does the same for the adventure map with its HUD (Ember
March at 2560×1440), `game-battle-budget` for a siege battle (`Budget [battle]`); Godot's draw call count is the 3D scene's, the 2D HUD's canvas is not in it. The times are the machine's own.
