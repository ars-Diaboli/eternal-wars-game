---
name: rendering-performance
description: Diagnose Eternal Wars frame time, draw calls, rendering memory, load and cleanup costs. Benchmark graphics changes against hardware budgets and visual quality.
---
# Rendering performance

Start with the exact slow interaction, adapter and target preset. Search the [decision index](../../../memory-bank/decisions/README.md) for the subsystem and read the matching experiment in [geometry](../../../docs/technical/geometry.md) or the [battle plan](../../../docs/papers/battle-scene-plan.md). Identify the assumption that changed before retrying a rejected optimization.

## Choose a measurement

From the repository root with GODOT set to the .NET console executable, choose one starting point. Inspect the script parameters for supported combinations. Use a fresh output directory per variant.

| Symptom | Probe | Read separately |
|---|---|---|
| Startup, pan, turn changes | `./tools/perf-game.ps1 -Runs 3` and a separate `-Dense` run | generation, opening, idle, pan, handover |
| Integrated GPU at travel zoom | `./tools/perf-game.ps1 -Profile Zen4Low -Zoom 15 -GpuIndex 1` | confirm adapter index locally, output and internal resolution |
| Geometry or shadows | `./tools/geometry-baseline.ps1 -CompareShadows` | compare with the same view and caster coverage |
| LOD, streaming or presets | separate geometry-baseline runs with `-CompareImported`, `-CompareResidency` or `-ComparePresets` | submitted primitives, resident buffers, transition spikes |
| Editor | `./tools/perf-editor.ps1` | idle, painting worst frame, retained resources |
| Battle | `./tools/perf-game.ps1 -Battle Siege -Restarts 3 -BattleExit Entry` then repeat with Return | entry batch, actors, warmed menu rows and growth per restart |

See [battle timing](../../../docs/technical/performance.md#battle-timing) for intermediate exits and [scheduled probes](../../../docs/technical/performance.md#scheduled-probes) for existing comparisons. Use real-time runs for timing. Use godot-playtest for matched captures.

## Test a cause

1. Record revision and local changes, seed/map, build, driver, GPU, quality, adaptive scale, frame cap, camera path and cache state. Finish imports and builds before sampling. Run alone. Repeat the unchanged baseline to measure scatter.
2. Change one variable. At fixed scene and detail, lower internal resolution to test pixel cost. Compare GPU time with main/render thread time where available. If scaling barely helps, examine submission counts, simulation, loading and waits. Fewer triangles alone cannot establish a speedup.
3. For spikes, align log timestamps with first use, streaming boundaries and shader warmup. For leaks, compare the same settled phase across restarts, including nodes, objects and video memory. Separate retained caches that plateau from continued growth.
4. Alternate baseline and candidate when practical. Keep cold results separate. Record sample counts, median and range, and tails only when frame samples support them. Treat differences inside repeat noise as inconclusive.
5. Inspect matched game-camera frames for popping, shadow gaps, shimmer, silhouettes and readable interactables. Recheck the target preset with normal adaptation enabled.

| Phase and metric (unit) | Baseline | Candidate | Delta | Budget | Visual cost |
|---|---|---|---|---|---|

Include raw report and frame paths, remaining uncertainties and a keep/revert recommendation. Mark hardware targets unverified when measured elsewhere.
