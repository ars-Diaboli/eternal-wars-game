using System.Collections.Concurrent;
using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Creatures;

namespace EternalWars.Tools.Sim.Commands;

/// <summary>
/// <c>sim worth [--tiers 1,2,3,4] [--seeds N] [--yardstick id,id,...]</c>: each creature line of the playable towns measured as ADR-507 measures
/// worth: how many of the creature win half their fights, to the end, against one creature of each yardstick (geometric mean;
/// <see cref="StackDuel.EvenCount"/>). Prints per line that count for the base and the upgrade, the count per point of growth and the
/// upgrade's worth over its base; then per tier the median count of a base line at the tier's median growth, shooters left out, and each
/// tier's worth over the tier below (the mark is 2.5).
/// </summary>
internal sealed class WorthCommand : SimCommand
{
    /// <summary>The tier-5 creatures every line is measured against unless <c>--yardstick</c> names others: a flyer and two walkers.</summary>
    public static readonly string[] DefaultYardstick = ["haven.radiant-spirit", "stronghold.behemoth", "academy.colossus"];

    public override string Name => "worth";

    public override string Summary => "each creature line's worth by fights to the end against tier-5 yardsticks (ADR-507)";

    public override IReadOnlyList<OptionSpec> Options => [OptionSpec.Text("--tiers", value: "1,2,..."), OptionSpec.Number("--seeds", min: 2), OptionSpec.Text("--yardstick", value: "id,id,...")];

    public override int Run(CommandLine line, SimContext sim)
    {
        var catalog = sim.Catalog;
        var tiers = (line.Text("--tiers") ?? "1,2,3,4").Split(',', StringSplitOptions.TrimEntries).Select(int.Parse).ToHashSet();
        var seeds = line.Number("--seeds", 32);
        var yardstick = line.Text("--yardstick")?.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries) ?? DefaultYardstick;
        foreach (var id in yardstick)
        {
            catalog.Get(id);
        }

        var lines = SimContext.PlayableTowns.SelectMany(t => catalog.BaseCreaturesOf(t)).Where(c => tiers.Contains(c.Tier) && c.UpgradesTo is not null)
            .Select(c => (Base: c, Upgrade: catalog.Get(c.UpgradesTo!.Value))).ToList();
        var counts = new ConcurrentDictionary<string, double>();
        Parallel.ForEach(lines.SelectMany(l => new[] { l.Base, l.Upgrade }), creature =>
            counts[creature.Id.Value] = Math.Exp(yardstick.Average(y => Math.Log(StackDuel.EvenCount(catalog, creature.Id, y, 1, seeds)))));

        Console.WriteLine($"Against one of {string.Join(", ", yardstick)}; {seeds} fights per count, each side attacking in half.");
        Console.WriteLine($"{"town",-15} T {"creature",-18} {"grow",4} {"count",6} {"/grow",6}  {"upgrade",-18} {"count",6} {"×base",5}");
        foreach (var (basic, upgrade) in lines)
        {
            var (b, u) = (counts[basic.Id.Value], counts[upgrade.Id.Value]);
            Console.WriteLine($"{basic.Town,-15} {basic.Tier} {basic.Name,-18} {basic.GrowthText,4} {b,6:0.00} {b / basic.AverageGrowth,6:0.00}  {upgrade.Name,-18} {u,6:0.00} {b / u,5:0.00}"
                + (basic.IsRanged ? "  (shoots)" : ""));
        }

        Console.WriteLine();
        double? below = null;
        foreach (var tier in tiers.Order())
        {
            var melee = lines.Where(l => l.Base.Tier == tier && !l.Base.IsRanged).Select(l => l.Base).ToList();
            if (melee.Count == 0)
            {
                continue;
            }

            var growth = Median(lines.Where(l => l.Base.Tier == tier).Select(l => l.Base.AverageGrowth));
            var count = Median(melee.Select(c => counts[c.Id.Value] / c.AverageGrowth * growth));
            Console.WriteLine($"Tier {tier}: {count:0.0} of a growth-{growth:0.#} line per yardstick creature" + (below is { } b ? $", worth {b / count:0.00} of tier {tier - 1}" : ""));
            below = count;
        }

        return 0;

        static double Median(IEnumerable<double> values)
        {
            var sorted = values.Order().ToList();
            return sorted.Count % 2 == 1 ? sorted[sorted.Count / 2] : (sorted[(sorted.Count / 2) - 1] + sorted[sorted.Count / 2]) / 2;
        }
    }
}
