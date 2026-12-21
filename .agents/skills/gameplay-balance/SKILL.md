---
name: gameplay-balance
description: Implement and test Eternal Wars gameplay, AI, combat, economy and generation rules. Diagnose AI stalls, replay drift and fog bugs or run seeded faction and creature balance experiments.
---
# Gameplay and balance

For tuning or investigating stalled games, use the [experiment guide](references/experiments.md). Route map layout evaluation to map-design-review and network visibility or rejoin checks to multiplayer-verification.

Work from the repository root. Read the relevant rule in docs/design and use docs/technical/architecture.md to locate the owning service. Check the decision index before changing a design assumption.

- Express the player outcome as an observable result. Cover a legal action, a refused action with unchanged state, and the important boundary (e.g. last movement point, turn rollover, visibility change). For regressions, reproduce first with a minimal TestWorld or battle fixture. Drive the session through commands.
- Compare the same seed, map, build configuration, content and AI weights before and after. Use the simulator in docs/technical/simulator.md. Start with `dotnet run --project tools/EternalWars.Tools.Sim -c Release -- selftest`. Use record/replay for command divergence, game --targets for AI choices, maps for generator changes and battle --trace for combat ordering.
- For balance, define the comparison before tuning. Swap seats and include several seeds. Track unresolved games, win shares, intervals and game lengths. Separate strength from pathing or AI failures. Use worth for unit changes, towns for army matchups and balance for campaign-map play. Keep trial overrides outside production tables.
- For fog or multiplayer, compare the player's known state and legal actions under different hidden states. Check host and client views. Investigate digest and work-count drift before changing pins.
- Run the guard and relevant tests, then the full suite for rules. Report the seed, command, effect size and what remains uncertain.
