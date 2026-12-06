using EternalWars.Core.Generation;

namespace EternalWars.Tools.Sim.Commands;

/// <summary>
/// <c>sim balance [--template T] [--size N] [--seeds N] [--seed S] [--days D] [--factions a,b,...] [--mirrors] [--jobs N] [--csv F]</c>: automated
/// AI-vs-AI balance (ADR-495). Every ordered pairing of the factions (all playable ones by default), each from both seats, on N maps generated
/// from the template (Duel by default, its smallest size), the adventure AI playing both seats to the end or day D; prints each game as it ends, then the win
/// rates per faction and per seat with 95 % intervals ("strong" or "weak" when the interval leaves out 50 %), the faction-against-faction
/// table and the games' lengths; <c>--csv</c> writes every game's row. Games run side by side (<c>--jobs</c>); the results do not depend on it.
/// Exit code 1 when a game stopped with an error (the AI stuck).
/// </summary>
internal sealed class BalanceCommand : SimCommand
{
    public override string Name => "balance";

    public override string Summary => "AI-vs-AI games of every faction pairing from both seats: win rates per faction and seat, the pairing table";

    public override IReadOnlyList<OptionSpec> Options =>
    [
        OptionSpec.Text("--template", value: "name|file"), OptionSpec.Number("--size", min: 1), OptionSpec.Number("--seeds", min: 1), OptionSpec.Seed("--seed"),
        OptionSpec.Number("--days", min: 1), OptionSpec.Text("--factions", value: "a,b,..."), OptionSpec.Flag("--mirrors"), OptionSpec.Number("--jobs", min: 1),
        OptionSpec.Text("--csv", value: "file"),
    ];

    public override bool TakesWeights => true;

    public override int Run(CommandLine line, SimContext sim)
    {
        var template = SimContext.LoadTemplate(line.Text("--template") ?? "duel");
        if (template.MaxPlayers < 2)
        {
            throw new UsageException($"balance: {template.Name} has room for {template.MaxPlayers} player; it needs two.");
        }

        var size = line.Number("--size", 0) is > 0 and var given ? given : template.Sizes.Min();
        if (!template.Sizes.Contains(size))
        {
            throw new UsageException($"balance: {template.Name} comes in {string.Join(", ", template.Sizes)}, not {size}.");
        }

        var factions = Factions(line.Text("--factions"));
        var days = line.Number("--days", 120);
        var games = Balance.Schedule(factions, line.Number("--seeds", 1), line.Seed("--seed", 1), line.Has("--mirrors"));
        var jobs = line.Number("--jobs", TemplateBatch.DefaultParallel);
        Console.WriteLine($"Balance: {template.Name} {size}×{size}, {factions.Count} factions, {games.Count} games (each pairing from both seats), up to day {days}, {jobs} at once"
            + (sim.WeightOptions.Count > 0 ? $"; AI weights: {string.Join(", ", sim.WeightOptions)}" : ""));

        var results = new BalanceResult[games.Count];
        var done = 0;
        var gate = new object();
        Parallel.ForEach(games, new ParallelOptions { MaxDegreeOfParallelism = jobs }, game =>
        {
            var result = results[game.Index] = Balance.Play(sim, template, size, game, days);
            lock (gate)
            {
                done++;
                var end = result.Error is { } error ? $"error: {error}"
                    : result.Winner is { } winner ? $"{Balance.Name(game.FactionIn(winner))} won on day {result.Day}"
                    : result.Ahead is { } ahead ? $"undecided on day {result.Day}, {Balance.Name(game.FactionIn(ahead))} ahead"
                    : $"undecided on day {result.Day}";
                Console.WriteLine($"  {done,4}/{games.Count}  seed {game.Seed}  {Balance.Name(game.First)} vs {Balance.Name(game.Second)}: {end}");
            }
        });

        Console.WriteLine();
        Console.Write(Balance.Report(results, factions));
        if (line.Text("--csv") is { } csv)
        {
            File.WriteAllText(csv, Balance.Csv(results));
            Console.WriteLine($"games written to {csv}");
        }

        return results.Any(r => r.Error is not null) ? 1 : 0;
    }

    /// <summary>The factions of <c>--factions</c> (ids, in the order given), or every playable one.</summary>
    public static IReadOnlyList<string> Factions(string? list)
    {
        if (list is null or "all")
        {
            return SimContext.PlayableTowns;
        }

        var factions = list.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(f => f.ToLowerInvariant()).Distinct().ToList();
        var unknown = factions.Where(f => !SimContext.PlayableTowns.Contains(f)).ToList();
        if (unknown.Count > 0)
        {
            throw new UsageException($"balance: no faction {string.Join(", ", unknown)} (factions: {string.Join(", ", SimContext.PlayableTowns)}).");
        }

        return factions.Count >= 1 ? factions : throw new UsageException("balance: --factions names none.");
    }
}
