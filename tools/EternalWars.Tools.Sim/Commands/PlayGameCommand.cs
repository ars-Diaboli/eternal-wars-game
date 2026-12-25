using EternalWars.Core.Data.Records;
using EternalWars.Core.Domain.AI;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;

namespace EternalWars.Tools.Sim.Commands;

/// <summary>
/// <c>sim game [--map M | --template T [--size N] [--players N]] [--days D] [--length L] [--seed S] [--runs N] [--record F] [--difficulty C]
/// [--fog reveal|refog] [--profile] [--max-ms-per-turn N] [--targets F]</c>: the adventure AI plays every slot of a map to the end or the day limit; prints how each game went.
/// <c>--max-ms-per-turn</c> fails the run (exit code 1) when a game's turns took longer than that on average: a wide limit for CI (ADR-521), the times being the machine's. A
/// tournament (ADR-366) lasts <c>--length</c> days (its default when left out); each run prints the champions as they came to its battle, and
/// the runs together the spread of their armies: the check that the computer arrives with an army worth the battle.
/// </summary>
internal sealed class PlayGameCommand : SimCommand
{
    public override string Name => "game";

    public override string Summary => "the adventure AI plays every slot of a map (--map) or of one generated per run (--template)";

    public override IReadOnlyList<OptionSpec> Options =>
    [
        OptionSpec.Text("--map", value: "towns|demo|ember|shipped map|file"), OptionSpec.Text("--template", value: "name|file"), OptionSpec.Number("--size", min: 1), OptionSpec.Number("--players", min: 1),
        OptionSpec.Number("--days", min: 0), OptionSpec.Seed("--seed"), OptionSpec.Number("--runs", min: 1), OptionSpec.Text("--record", value: "file"),
        OptionSpec.Choice("--difficulty", [.. Enum.GetNames<Difficulty>().Select(n => n.ToLowerInvariant())]), OptionSpec.Choice("--fog", "reveal", "refog"),
        OptionSpec.Flag("--profile"), OptionSpec.Number("--max-ms-per-turn", min: 1), OptionSpec.Number("--length", min: 1), OptionSpec.Text("--targets", value: "file"),
    ];

    public override bool TakesWeights => true;

    public override int Run(CommandLine line, SimContext sim) =>
        Game(sim, GameMaker(sim, line), line.Number("--days", Math.Max(40, line.Number("--length", 0) + 1)), line.Seed("--seed", 1), line.Number("--runs", 1), line.Text("--record"), line.Has("--profile"), line.Text("--targets"),
            line.Has("--max-ms-per-turn") ? line.Number("--max-ms-per-turn", 0) : null);

    private static int Game(SimContext sim, Func<ulong, SimGame> make, int days, ulong seed, int runs, string? recordPath, bool profile, string? targetsPath, int? maxTurnMilliseconds)
    {
        var slow = 0;
        var wins = new Dictionary<string, int>();
        var champions = new List<long>();
        var refusedTotal = 0;
        if (sim.WeightOptions.Count > 0)
        {
            Console.WriteLine($"AI weights: {string.Join(", ", sim.WeightOptions)}");
        }

        for (var run = 0; run < runs; run++)
        {
            var game = make(seed + (ulong)run);
            if (game.State.Options.TournamentDays is not null && !game.State.Rules.Tournament)
            {
                throw new UsageException($"game: --length is for a tournament map; {game.State.Map.Name} is none.");
            }

            if (game.Generated is { } generated)
            {
                Console.WriteLine($"map {game.State.Map.Name}: attempt {generated.Attempt}{string.Concat(game.Problems.Select(p => $"; problem: {p}"))}");
            }

            var fights = new FightLog();
            var turns = profile || maxTurnMilliseconds is not null ? new TurnProfile() : null;

            // --targets F: every target list the AI makes, as it makes it (AiTargetTrace), the first run only.
            using var targets = targetsPath is not null && run == 0 ? new StreamWriter(targetsPath) : null;
            AiTargetTrace.Sink = targets is null ? null : targets.WriteLine;
            GameSession session;
            AdventureAi ai;
            try
            {
                (session, ai) = SimGames.PlayAiGame(sim, game, days, fights, turns);
            }
            finally
            {
                AiTargetTrace.Sink = null; // not left pointing at a writer that is closed
            }
            var state = session.State;
            var winner = state.Outcome is { HasWinner: true } outcome ? string.Join("+", outcome.Winners.Select(w => state.GetPlayer(w).Name)) : (state.IsOver ? "nobody" : "unfinished");
            wins[winner] = wins.GetValueOrDefault(winner) + 1;
            refusedTotal += ai.Refused;
            ai.Refusals.Take(10).ToList().ForEach(r => Console.WriteLine($"  refused: {r}"));
            Console.WriteLine($"run {run + 1}: {state.Date} (day {state.Date.AbsoluteDay}), {winner}{(state.Outcome is { } o ? ": " + o.Reason : string.Empty)}");
            if (fights.Champions.Count > 0)
            {
                champions.AddRange(fights.Champions.Select(c => c.Army));
                Console.WriteLine($"  champions: {string.Join(" vs ", fights.Champions.Select(c => $"{c.Hero} ({state.GetPlayer(c.Player).Name}) level {c.Level}, army {c.Army}"))}");
            }

            Console.WriteLine($"  {session.CommandLog.Count} commands, AI refused {ai.Refused}, digest {GameStateDigest.Compute(state)}; garrison heroes in {session.CommandLog.Count(c => c is EnterGarrisonCommand)}, out {session.CommandLog.Count(c => c is LeaveGarrisonCommand)}");
            foreach (var player in state.Players)
            {
                var towns = state.ObjectsOf<Town>().Count(t => t.Owner == player.Id);
                var heroes = state.HeroesOf(player.Id).ToList();
                var power = heroes.Sum(h => h.Army.Stacks.Sum(s => (long)s.Stack.Count * state.Creatures.Get(s.Stack.Creature).FightValue));
                Console.WriteLine($"  {player.Name,-8} {(player.IsDefeated ? "defeated" : "playing "),-8} towns {towns}, heroes {heroes.Count} (levels {string.Join(",", heroes.Select(h => h.Level))}, at {string.Join(" ", heroes.Select(h => $"({h.Position.X},{h.Position.Y})"))}), army power {power}, {player.Resources}");
                Console.WriteLine($"           fights won / lost: {fights.Describe(player.Id)}");
            }

            var guards = state.ObjectsOf<MonsterGuard>().ToList();
            Console.WriteLine($"  left on the map: {guards.Count} monster stacks (power {guards.Sum(g => (long)Math.Max(1, g.Count ?? 1) * state.Creatures.Get(g.Creature).FightValue)}), {state.ObjectsOf<MapGarrison>().Count(g => g.Owner is null)} neutral garrisons, {state.ObjectsOf<Town>().Count(t => t.Owner is null)} neutral towns, {state.Objects.Count(o => o.Kind == MapObjectKind.BorderPost)} border posts; keys {string.Join(" ", state.Players.Select(p => $"{p.Name}:{p.Keys.Count}"))}");

            if (profile)
            {
                turns?.Describe(state).ForEach(line => Console.WriteLine($"  {line}"));
            }

            if (maxTurnMilliseconds is { } limit && turns is not null && turns.MeanMilliseconds > limit)
            {
                slow++;
                Console.WriteLine($"  too slow: {turns.MeanMilliseconds:0.0} ms a turn, the limit is {limit}");
            }

            if (recordPath is not null && run == 0)
            {
                GameRecordSerializer.Save(GameReplay.Record(game.Map, session, generated: game.Generated), recordPath);
                Console.WriteLine($"  recorded → {recordPath}");
            }
        }

        if (runs > 1)
        {
            Console.WriteLine($"{runs} games: {string.Join(", ", wins.OrderBy(w => w.Key).Select(w => $"{w.Key} {w.Value}"))}; AI refused {refusedTotal} commands");
            if (champions.Count > 0)
            {
                champions.Sort();
                Console.WriteLine($"champions' armies: least {champions[0]}, median {champions[champions.Count / 2]}, most {champions[^1]}");
            }
        }

        return refusedTotal == 0 && slow == 0 ? 0 : 1;
    }

    /// <summary>The games to play: a map generated from <c>--template</c> per seed, else the <c>--map</c> (default <c>towns</c>).</summary>
    private static Func<ulong, SimGame> GameMaker(SimContext sim, CommandLine line)
    {
        Difficulty? difficulty = line.Text("--difficulty") is { } level ? Enum.Parse<Difficulty>(level, ignoreCase: true) : null;
        var fog = line.Text("--fog") == "refog" ? FogMode.ShroudWithRefog : FogMode.PermanentReveal;
        int? length = line.Has("--length") ? line.Number("--length", TournamentRules.DefaultDays) : null;
        if (line.Text("--template") is not { } name)
        {
            if (line.Has("--size") || line.Has("--players"))
            {
                throw new UsageException("game: --size and --players are for a map generated with --template.");
            }

            var map = line.Text("--map") ?? "towns";
            return seed => SimGames.HandMadeGame(sim, map, seed, difficulty, fog, length);
        }

        if (line.Has("--map"))
        {
            throw new UsageException("game: --map and --template exclude each other.");
        }

        var template = SimContext.LoadTemplate(name);
        var size = line.Number("--size", template.Sizes[0]);
        var players = line.Number("--players", template.MaxPlayers);
        return seed => SimGames.GeneratedGame(sim, template, size, players, seed, difficulty, fog, length);
    }
}
