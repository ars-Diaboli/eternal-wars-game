---
name: map-design-review
description: Evaluate Eternal Wars authored maps and random templates for start fairness, route access, pacing, AI stalls and camera readability across seeds.
---
# Review a map or template

Establish the intended experience from [random maps](../../../docs/design/random-maps.md), [adventure rules](../../../docs/design/adventure-map.md) and scenario goals. Record file, template revision, size, players, difficulty, fog, seed and victory condition. Distinguish deliberate campaign asymmetry from competitive fairness.

From the root use `dotnet run --project tools/EternalWars.Tools.Sim -c Release --` followed by the applicable command in [the simulator guide](../../../docs/technical/simulator.md#headless-simulator).

- Generated maps start with `maps --template duel --maps 4 --days 14 --seed 1`. Substitute the affected template. Repeat at supported size and player boundaries. Confirm generation, reachability and deterministic output. Reproduce an outlier with matching inputs using game --template, --size, --players and --seed.
- For authored scenarios use game --map with a file path and --targets for a single run. Use gameplay-balance for matched faction and seat experiments. Keep failed seeds, caps and unresolved games visible.

| Start and seed | First income and recruitment | Movement cost to expansion | Blocking guard or gate | First contact | Objective access |
|---|---|---|---|---|---|

Compare actual legal travel costs across levels, terrain, roads, water and gates. Check key-before-lock routes, alternative paths and bottlenecks. Separate structural connectivity from what a player can discover and afford. Trace stalled heroes before blaming the layout.

Inspect starts, contested routes and dense clusters in the editor and game camera at travel and overview zoom. Apply [map readability](../../../docs/design/presentation/adventure-map.md#adventure-map-readability) under fog. Check entrances, rewards, guards, terrain seams and misleading scenery. Report coordinates and level, seed, player impact, frame paths and smallest proposed change. For requested fixes use MapEditorSession for editor operations, test command-driven cases with TestWorld and rerun affected seeds plus fresh ones.
