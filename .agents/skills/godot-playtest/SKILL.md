---
name: godot-playtest
description: Run, author or debug Eternal Wars Godot smoke scenarios, AutoInput scripts, rendered regressions, controller flows, stalls and leaks. Inspect captured frames and logs.
---
# Godot playtesting and profiling

For scenario selection, new regressions and capture review, use the [fixture guide](references/fixtures.md). Use game-ui-review for design judgments and rendering-performance for controlled benchmarks.

For adventure map visuals, use the [map readability checks](../../../docs/design/presentation/adventure-map.md#adventure-map-readability)
to choose views and judge the rendered frames.

For UI reviews, apply [Compact controls](../../../docs/design/presentation/controls-and-navigation.md#compact-controls). Inspect icons and images
at play size beside their neighbours before hovering, then check the name and any shortcut in the status bar on hover
or focus. Report what looks ambiguous and how to clarify the icon. Before suggesting a permanent caption, explain
what the player needs to read together, as in a detail view or comparison table.

Use docs/technical/testing.md, setup.md and godot-playtesting.md. Select scenarios with tools/find-smoke.ps1 before launching. Build before launch. Verify LFS, shared links and per-app imports when resources fail. Finish builds and imports before concurrent playtests.

1. Choose a reproducible action and expected screen. Use the action frames and expectations from the catalog to select captures. Use a fresh -Out path under .shots, -Jobs 1 for isolation, and -NoBuild only on a current build. Check the selected count. For the full suite omit -Only and use parallel workers after a small concurrent run.
2. Inspect frames before and after input. Verify the intended state changed, including focus, readable text, overlaps, controller or keyboard navigation where applicable. Test a second resolution or UI scale for layout changes. Check for unexpected fog reveals. Review godot.log even on exit 0.
3. For a stall, record scenario, seed, frame and worker count. Capture thread stacks of the affected test process before stopping it. Compare serial and parallel runs. For leaks, repeat with Godot --verbose and identify orphan nodes, reference cycles and pending jobs. Fix ownership or synchronization at the source. Preserve errors and verify repeated entry and exit.
4. For performance, compare identical maps, graphics settings, resolution and hardware without competing jobs. Use tools/perf-game.ps1 or tools/perf-editor.ps1 and separate first-run shader costs from steady-state frames. Record frame times, draws, primitives and memory against the existing budgets. Use tools/probes.ps1 -DryRun to inspect the combined plan.
5. Report pass and failure counts, warnings, frames inspected and any untested interactions. Keep captures out of source control.
