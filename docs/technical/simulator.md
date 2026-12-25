# Simulator

[Guide index](development.md)

## Headless simulator
`dotnet run --project tools/EternalWars.Tools.Sim -- <command>`; no Godot, drives the core through commands only. Any
command takes `--creatures path.csv`. One class per command (`Commands/`, listed in `SimCommand.All`); the sim without a command prints the
usage made from that list (each command's arguments, options and one-line summary). Options are strict (ADR-224): an unknown option, a
missing or bad value, an option given twice or a missing argument is `error: ...` naming it and listing what the command takes, exit code 2.

| Command | Does |
|---|---|
| `battle haven.pikeman:20,haven.archer:10 inferno.hell-hound:12 [--runs N] [--seed S]` | battle statistics |
| `ai [--runs N] [--level L] [--upgraded] [--spells] [--siege]` | compare the battle AI with the preceding level from both sides of each town matchup |
| `record <file> [--days N] [--seed S] [--computer]` / `replay <file>` | record a game (`--computer`: Red is a computer player, its battles fought within one command) / verify a replay and print how long reading and replaying it took (what loading it costs) |
| `selftest` | determinism + replay check (CI) |
| `game --map towns [--days N] [--runs N] [--record f]` | AI plays every slot on `towns`, `demo`, `ember`, a [shipped map file](../content/shipped-maps.md#map-files) by its key (`harvest-vale`) or a map file by its path; prints fights won/lost by kind, what is left on the map, garrison hero moves |
| `game --template duel [--size N] [--players N]` | same on a new generated map per run (as the new-game screen would) |
| `game ... --weight Name=value` | overrides one `AiWeights` number for the adventure AI (repeatable; only `game`, `maps`, `balance`, `selftest`); an unknown name, a bad value or a negative one is an error listing the names |
| `game ... --fog refog` | plays with shroud and refog instead of permanent reveal (the AI then sees only what is in sight) |
| `game ... --length L` | a tournament map lasts L days (its default, 14, otherwise; an error on any other map), and `--days` defaults to past its battle; every run that reaches the battle prints the champions' levels and army values, and the runs together the least, median and most |
| `game ... --profile` | also the time of each AI turn, its path searches and cost maps (count, routes found, tiles expanded, time; `PathFinder.Counters`), its battle estimates (asked, played, time; `BattleEstimateCounters`), its target lists, memory refreshes, caravan searches, explorations and their tiles, threat lists, enemy reaches and town rounds (`WorkCounters`, with the time spent exploring, on enemy reaches and in the towns) and battles, per player, per week and for the slowest turns, with the memory the turns allocated and the collector's pauses in them. Counts are the same on every run of a seed, times vary by about 10 %; `WorkCountPinTests` pins the counts of two short games ([below](testing.md#guardrails)). Run a Release build (`-c Release`) for timings; the latest baseline is in `docs/papers/code-health-plan-2026-12-11.md` (Phase 0) |
| `game ... --max-ms-per-turn N` | exit 1 when a game's computer turns took longer than N ms on average (CI's wide speed limit) |
| `game ... --targets <file>` | writes every target list the adventure AI makes (first run only), as it makes it (`AiTargetTrace`): a heading per list (day, player, hero, tile, movement, army power), then each target's tile, object kind and id (or hero), exact value, opponent, attack, defence, loss, siege and whether it waits for later; two builds that choose alike write the same file |
| `maps [--template t] [--maps N] [--days N] [--seed S]` | per template and size: generates without problems, deterministically, every start town reachable, no validator errors, N days of AI play with no refused command, replays to the same state. CI runs `maps --maps 6 --days 14`; a failure names the repro (`maps --template <t> --seed <s> --maps 1`) |
| `fairness [--template t] [--seeds 20] [--size N] [--verbose]` | per start: mine distance, treasure value, guard power, fairness problems (ADR-117); with `--verbose` also the map analysis's numbers and warnings (ADR-263) |
| `balance [--template duel] [--size N] [--seeds 1] [--seed S] [--days 120] [--factions a,b,...] [--mirrors] [--jobs N] [--csv f]` | AI-vs-AI balance (ADR-495): every ordered faction pairing from both seats on each seed's generated map (the template's smallest size by default), played to the end or the day limit, side by side; per faction wins, losses, undecided games (and who was ahead), the win share with its 95 % interval ("strong" / "weak" when it leaves out 50 %), the mean winning day; the first seat's share, a pairing table, the games' lengths; `--csv` a row per game; exit 1 when a game stopped with an error. Deterministic by seed whatever `--jobs` |
| `density <template\|all> [--size N] [--seeds 20] [--seed S] [--markdown]` | how full the maps are (`MapDensity`), per zone and for the whole map, as means over the seeds: fillable ground, its share under scenery, scenery pieces, objects, obelisks and guards (per 100 tiles too), the mean walk to an object; the template's middle size by default, maps made as Generate many makes them; `--markdown` prints Markdown tables |
| `layout <template> [--size N] [--seed S] [--rects] [--terrain] [--seeds N]` | zone layout as text; `--terrain` the generated map; `--seeds N` batch-checks N seeds with timing |
| `generate <template> --out <file> [--profile] [--max-seconds N]` / `export towns\|demo\|ember\|<shipped map> --out <file>` | write a generated / built-in map; `--profile` prints each attempt's time by stage (`GenerationProfile`: layout, terrain, connections, settlements, roads, rivers, free paths, treasure, obelisks, signs, path joins, obstacles, water, relief, fairness; the fairness stage runs after relief on the same worker), then each attempt's problems under the stage that met them, `--max-seconds` exits 1 when generating took longer |
| `towns [--runs N] [--upgraded]`, `lines [...]`, `creatures [--write f.csv]` | town-army round robin; creature lines vs their tier; weekly power table |
| `worth [--tiers 1,2,3,4] [--seeds 32] [--yardstick id,...]` | each playable creature line's worth across at least two seeds as ADR-507 measures it ([below](content-authoring.md#creature-worth)) |

For a quick reproduction, `maps --template duel --seed 1 --maps 1 --density 0` skips the separate density batch.
Keep that batch for validation. The `density` command exits 1 if any zone mean misses its target.
Use the default 20 seeds to assess the distribution. A single seed can fall outside the band.

Templates are named by name (`"Two against two"`), file key (`2v2`, `duel`, `ffa-4`) or path.
Debug env vars: `EW_SIM_EXPLAIN=10,25` (on those days, each hero's best targets as the AI sees them,
`AdventureAi.Explain`), `EW_SIM_GUARDS=1` (every monster stack, explored or not), `EW_SIM_TRACE=1` (battles, defeated heroes, adventure spells cast, and after each turn where every hero stands with its army power and mana).
