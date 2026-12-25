using EternalWars.Core.Data.Templates;
using EternalWars.Core.Domain.Analysis;
using EternalWars.Core.Generation;

namespace EternalWars.Tools.Sim.Commands;

/// <summary>
/// <c>sim fairness [--template T] [--seeds N] [--seed S] [--size N] [--verbose]</c>: the whole-map check (ADR-071, ADR-117) over N seeds per
/// template and size (a size given is measured even when the template does not list it): how many first attempts pass unrepaired, how many seeds
/// <see cref="MapGenerator.GenerateBest"/> gets a map without problems for, the attempts a seed and its time, how many attempts the fairness
/// repairs ran on and mended (ADR-551), the advisory notes (ADR-550), and which check fails the attempts made. With --verbose, every attempt's
/// measures, problems, repairs and notes, and each seed's map measured by the map analysis (ADR-263), every slot taken.
/// </summary>
internal sealed class FairnessCommand : SimCommand
{
    public override string Name => "fairness";

    public override string Summary => "per start of generated maps: mines, treasure, guards, and the fairness problems";

    public override IReadOnlyList<OptionSpec> Options =>
        [OptionSpec.Text("--template", value: "name|file"), OptionSpec.Number("--seeds", min: 1), OptionSpec.Seed("--seed"), OptionSpec.Flag("--verbose"), OptionSpec.Number("--size", min: 1)];

    public override int Run(CommandLine line, SimContext sim)
    {
        var (only, seeds, first, verbose) = (line.Text("--template"), line.Number("--seeds", 20), line.Seed("--seed", 1), line.Has("--verbose"));
        int? onlySize = line.Number("--size", 0) is > 0 and var size ? size : null;
        var templates = only is null ? BuiltInTemplates.All : [SimContext.LoadTemplate(only)];
        var failedSeeds = 0;
        foreach (var template in templates)
        {
            // A size given is measured even when the template does not list it (the 256² benchmark map, ADR-537).
            foreach (var templateSize in onlySize is { } given ? [given] : template.Sizes)
            {
                var firstTry = 0;
                var best = 0;
                var attempts = 0;
                var mostAttempts = 0;
                var times = new List<double>();
                var reasons = new Dictionary<string, int>();
                var (repaired, mended, advisories) = (0, 0, 0);
                for (var i = 0; i < seeds; i++)
                {
                    var seed = first + (ulong)i;
                    var clock = System.Diagnostics.Stopwatch.StartNew();
                    var result = MapGenerator.GenerateBest(template, templateSize, seed, content: sim.Content);
                    times.Add(clock.Elapsed.TotalMilliseconds);
                    best += result.Problems.Count == 0 ? 1 : 0;
                    attempts += result.Attempt + 1;
                    mostAttempts = Math.Max(mostAttempts, result.Attempt + 1);
                    failedSeeds += result.Problems.Count == 0 ? 0 : 1;

                    // Every attempt the generator made, one after another, for what failed them (not timed).
                    for (var attempt = 0; attempt <= result.Attempt; attempt++)
                    {
                        var single = attempt == result.Attempt ? result.Map : MapGenerator.Generate(template, templateSize, MapGenerator.AttemptSeed(seed, attempt), content: sim.Content);
                        firstTry += attempt == 0 && single.Problems.Count == 0 && single.Repairs.Count == 0 ? 1 : 0;
                        repaired += single.Repairs.Count > 0 ? 1 : 0;
                        mended += single.Repairs.Count > 0 && single.Problems.Count == 0 ? 1 : 0;
                        advisories += single.Advisories.Count;
                        foreach (var reason in Reasons(single.Problems, single.Fairness))
                        {
                            reasons[reason] = reasons.GetValueOrDefault(reason) + 1;
                        }

                        if (verbose)
                        {
                            Console.WriteLine($"  seed {seed} attempt {attempt}: {string.Join(" | ", single.Fairness!.Starts.Select(s => $"{s.Zone} mines {s.MineDistance} treasure {s.TreasureValue} guard {s.GuardPower}"))}");
                            single.Problems.ToList().ForEach(p => Console.WriteLine($"    {p}"));
                            single.Repairs.ToList().ForEach(r => Console.WriteLine($"    repaired: {r}"));
                            single.Advisories.ToList().ForEach(a => Console.WriteLine($"    advisory: {a}"));
                            if (attempt == 0)
                            {
                                PrintAnalysis(sim, template, templateSize, seed);
                            }
                        }
                    }
                }

                times.Sort();
                Console.WriteLine($"{template.Name} {templateSize}×{templateSize}: first try {firstTry}/{seeds}, with retries {best}/{seeds}, {(double)attempts / seeds:0.00} attempts a seed (at most {mostAttempts}), "
                    + $"{times.Average():0} ms a seed (median {times[times.Count / 2]:0}, at most {times[^1]:0}); repairs on {repaired} attempts, {mended} mended; {advisories} advisory notes");
                foreach (var (reason, count) in reasons.OrderByDescending(r => r.Value).ThenBy(r => r.Key, StringComparer.Ordinal).Take(8))
                {
                    Console.WriteLine($"    {count,4} × {reason}");
                }
            }
        }

        return failedSeeds == 0 ? 0 : 1;
    }

    /// <summary>
    /// The kind of each of an attempt's problems, told by where it comes from and never by its words (they are a text table's, ADR-756): a stage's
    /// own problem as it is written, then those of the whole-map check, which a map lists last: its connectivity and the measures unfair starts failed on.
    /// </summary>
    internal static IReadOnlyList<string> Reasons(IReadOnlyList<string> problems, FairnessReport? check)
    {
        var gaps = check?.Gaps.Where(g => !g.Advisory).ToList() ?? [];
        var found = check?.Problems.Count ?? 0;
        return
        [
            .. problems.SkipLast(found).Select(p => $"other: {p}"),
            .. Enumerable.Repeat("connectivity", found - gaps.Count),
            .. gaps.Select(g => $"unfair: {TemplateFairness.NameOf(g.Measure)}"),
        ];
    }

    /// <summary>
    /// The map analysis's numbers (EDIT-9, ADR-263) for the game of <paramref name="seed"/> with every slot taken (built as the new-game
    /// screen builds it, so it may be another attempt than the single map measured above): days to the nearest town, mines and provider; treasure and guards within 3 and 7 days; its warnings.
    /// </summary>
    private static void PrintAnalysis(SimContext sim, MapTemplate template, int size, ulong seed)
    {
        var state = SimGames.GeneratedGame(sim, template, size, template.MaxPlayers, seed).State;
        var fairness = new MapAnalysis(state).Fairness();
        foreach (var start in fairness.Starts)
        {
            static string Days(int? days) => days is { } d ? $"{d}d" : "-";
            Console.WriteLine($"    analysis player {start.Player.Value + 1}: town {Days(start.DaysToTown)}, mines "
                + $"{string.Join(" ", start.DaysToMine.Select(m => $"{m.Key.ToString().ToLowerInvariant()} {Days(m.Value)}"))}, provider {Days(start.DaysToProvider)}, "
                + $"treasure {start.TreasureWithin3}/{start.TreasureWithin7}, guards {start.GuardsWithin3}/{start.GuardsWithin7} (within {MapAnalysis.NearDays}/{MapAnalysis.FarDays} days)");
        }

        fairness.Warnings.ToList().ForEach(w => Console.WriteLine($"    analysis: {w}"));
    }
}
