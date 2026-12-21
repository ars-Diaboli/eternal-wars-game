# Reproducible experiments

From the repository root choose a primary outcome, a day cap and a disjoint confirmation seed range before tuning. Hold all inputs except the treatment constant. See [simulator options](../../../../docs/technical/simulator.md#headless-simulator).

## Faction matrix

This small discovery run automatically swaps seats. Run again with a fresh output name after the candidate change. Pass --creatures with a trial CSV for isolated stat changes. Check exit status before consuming results.

```powershell
$run = ".shots/balance-$(Get-Date -Format yyyyMMdd-HHmmss)"
New-Item -ItemType Directory -Path $run -ErrorAction Stop | Out-Null
dotnet run --project tools/EternalWars.Tools.Sim -c Release -- balance --template duel --factions haven,inferno --seed 1 --seeds 4 --days 120 --jobs 2 --csv "$run/games.csv"
```

Pair CSV rows by seed, first and second. Confirm both directions and equal coverage. Separate errors, refused commands, unfinished at cap, completed draws and winners. Check seat bias before attributing faction strength. Use the simulator's reported denominator and 95% intervals. For paired uncertainty resample whole seed groups with both seats together when enough seeds are available. Four seeds only exercise the workflow.

| Treatment | Seeds and games | Wins / denominator (95% interval) | Unfinished / errors | Median completed days | Paired change |
|---|---|---|---|---|---|

## Unit or upgrade

Run `worth --tiers 4,5 --seeds 32` after the same simulator prefix if those tiers are populated. Follow [creature worth](../../../../docs/technical/content-authoring.md#creature-worth). Hold yardsticks fixed, compare weekly and per-unit worth and upgrade ratio, then inspect an outlier with battle --trace. Isolate an ability by changing only that ability in a trial table when data-driven. Check both combat order and towns with and without --upgraded. A better duel result can still leave recruitment unaffordable.

## Stalled games and golden runs

Use `game --map towns --seed 1 --days 40 --runs 1 --targets targets.txt --record game.ewreplay.json --profile` with output paths in a fresh scratch folder. Substitute the actual map file for the prologue. Keep fog and difficulty fixed. Target files cover the first run only.

1. Find the first repeated day/hero decision or first differing command. Compare reachable routes and known targets, then loss estimates, waits, recruitment and movement left. A missing target, an unreachable target and a rejected fight require different fixes.
2. Replay the record with matching content. Inspect ReplayTests, WorkCountPinTests and the relevant scenario. Separate legal command divergence, state digest drift and extra work with equal outcomes. Reproduce the earliest difference as a command-driven test.
3. Keep pinned expectations intact during diagnosis. Retest the original seed, swapped starts where feasible and fresh seeds. State which causal explanation the observations support.
