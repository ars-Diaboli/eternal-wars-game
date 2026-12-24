# Ci

[Guide index](development.md)

## Continuous integration

[CI](../../.github/workflows/ci.yml) builds and runs the tests and simulator self-test on Linux and Windows.
Windows runs the suite in Swedish and plays a seeded eight-player map. To repeat the culture check after a Debug build,
run `dotnet tests/EternalWars.Core.Tests/bin/Debug/net10.0/EternalWars.Core.Tests.dll -culture sv-SE`.
Linux plays every template and checks the turn and generation speed limits.

The documentation job runs the check behind `./tools/adr.ps1 check` and the tests of the documentation tools. Among others it fails
on a broken link in the root `README.md`, `docs/`, the memory bank or a skill, on a decision index that needs a reindex, and on a
skill or rule that Codex and Claude Code do not share (ADR-753). Linux tells upper and lower case apart in file names, so a link can
pass on Windows and fail there.

The Godot job checks out LFS objects, links shared assets and imports each app in sequence with
`tools/import-ci.ps1`. The smoke suite uses Xvfb and software Vulkan for real input and rendering.
Budget scenarios require nonzero triangle counts and fail on excess triangles, draw calls or video memory.
Movie capture timings depend on the runner.

[Nightly budgets](../../.github/workflows/render-budgets.yml) run the game and editor probes on the default branch.
Give one self-hosted Windows runner a unique label and set the repository variable `EW_PERF_RUNNER` to that label.
Use a fixed GPU and an interactive desktop with PowerShell 7, Git LFS and `GODOT` pointing to the Godot .NET console
executable. The job skips when the label is unset.
