# Find the owning rule and test

Start with the task row. Read specific sections with `./tools/memory.ps1 section docs/technical/architecture.md "LAN views"`.
Look up one rationale with `./tools/memory.ps1 adr 741`. For cross-tier changes read the [architecture](../docs/technical/architecture.md) and [event contract](../docs/technical/event-system.md).

| Task | Current rules | Entry point or test | Skill |
|---|---|---|---|
| Combat | [Combat](../docs/design/combat.md), [battle architecture](../docs/technical/architecture.md#battles) | Battles tests, battle --trace | gameplay-balance |
| AI and economy | [Towns](../docs/design/towns-and-economy.md), [simulator](../docs/technical/simulator.md#headless-simulator) | AI, WorkCountPinTests, game --targets | gameplay-balance |
| Map objects and fog | [Map](../docs/design/adventure-map.md), [objects](../docs/technical/architecture.md#map-objects) | TestWorld, FogInvarianceTests | gameplay-balance |
| LAN and saves | [Views](../docs/technical/architecture.md#lan-views), [files](../docs/technical/setup.md#files-and-locations) | PlayerViewFeedTests, LanSavesTests, ReplayTests | multiplayer-verification |
| Generation and editor | [Pipeline](../docs/design/random-maps.md#pipeline), [editor](../docs/technical/architecture.md#map-editor) | MapEditorSession, EditorMapGeneratorTests, maps | map-design-review |
| Shipped maps | [List](../docs/content/shipped-maps.md), [composer](../docs/technical/map-composing.md#map-composer) | ShippedMapFilesTests, map-pictures.ps1, lots | map-composing |
| Data and localization | [Tables](../docs/technical/content-authoring.md#content-tables) | [data](../src/Core/data/), Data tests | game-content-authoring |
| Models and textures | [Geometry](../docs/technical/geometry.md), [reuse](../docs/papers/asset-reuse-production.md) | geometry-audit.cs, test_model_parts.py | game-asset-pipeline |
| Rendering | [Map](../docs/design/presentation/adventure-map.md#adventure-map-readability), [timing](../docs/technical/performance.md#game-timing) | perf-game.ps1, perf-editor.ps1 | rendering-performance |
| HUD and menus | [Controls](../docs/design/presentation/controls-and-navigation.md#compact-controls) | AutoInput, game-battle-pad | game-ui-review |
| Smoke and input | [Scenarios](../docs/technical/godot-playtesting.md#godot-smoke-tests) | smoke-godot.ps1 | godot-playtest |
| Release | [Build](../docs/technical/release.md#release-build) | build-release.ps1 | release-build |
| Decisions and handoff | [Memory rules](README.md) | adr.ps1 check | project-memory |

Use [the test tree](../tests/EternalWars.Core.Tests/), [tools](../tools/) and the [feature map](../docs/technical/architecture.md#feature-map-coredomain-unless-noted) for file locations.
