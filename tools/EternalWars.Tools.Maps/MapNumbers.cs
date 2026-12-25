using EternalWars.Core.Domain.Analysis;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Generation;

namespace EternalWars.Tools.Maps;

/// <summary>What is wrong with a map, and its numbers: how full it is and how alike its starts are.</summary>
internal static class MapNumbers
{
    public static string Of(GameState state, List<string> problems)
    {
        problems.AddRange(MapValidator.Validate(state).Select(i => $"{i.Severity}: {i.Message} {i.Position}"));
        problems.AddRange(Misplaced(state));
        var text = new List<string>();
        var total = MapDensity.Total(MapDensity.Measure(state.Map, state.Objects, state.Terrains, ["map"], _ => 0));
        text.Add($"   {state.Map.Name}: {state.Map.Width} x {state.Map.Height} x {state.Map.Levels}, {state.Players.Count} players, {state.Objects.Count} objects");
        text.Add($"   scenery {total.SceneryShare:0} of the free ground in {total.SceneryPieces} pieces; finds {total.Objects} ({total.ObjectsPer100:0.0} per 100), guards {total.Guards} ({total.GuardsPer100:0.0}), mean walk {total.MeanWalk:0.0}");
        text.Add($"   bridges {Enumerable.Range(0, state.Map.Levels).Sum(l => state.Map.Positions(l).Count(p => BridgeSites.Selected(state.Map, p)))}, towns {state.Objects.OfType<Core.Domain.Towns.Town>().Count()}, mines {state.Objects.OfType<Mine>().Count()}, kinds of scenery {state.Objects.Where(o => o.Kind == MapObjectKind.Scenery).Select(o => o.Definition.Id).Distinct().Count()}, kinds of finds {state.Objects.Where(o => o.Kind != MapObjectKind.Scenery).Select(o => o.Definition.Id).Distinct().Count()}");
        var scenery = state.Objects.Where(o => o.Kind == MapObjectKind.Scenery).ToList();
        var covered = Math.Max(1, scenery.Sum(o => o.Definition.Footprint.OccupiedCells.Count));
        text.Add($"   covered by {string.Join(", ", scenery.GroupBy(o => SceneryPlacer.KindOf(o.Definition)).Select(g => (Kind: g.Key, Share: 100.0 * g.Sum(o => o.Definition.Footprint.OccupiedCells.Count) / covered)).OrderByDescending(k => k.Share).Take(8).Select(k => $"{k.Kind} {k.Share:0} %"))}");
        var fairness = new MapAnalysis(state).Fairness();
        foreach (var s in fairness.Starts)
        {
            text.Add($"   {state.GetPlayer(s.Player).Name,-7} town {s.DaysToTown} days, treasure {s.TreasureWithin3} / {s.TreasureWithin7}, guards {s.GuardsWithin3} / {s.GuardsWithin7} ({100.0 * s.GuardsWithin7 / Math.Max(1, s.TreasureWithin7):0} % of it), mines {string.Join(' ', s.DaysToMine.Select(m => $"{m.Key.ToString()[..2]}{m.Value}"))}, provider {s.DaysToProvider}");
        }

        foreach (var warning in fairness.Warnings)
        {
            text.Add($"   fairness: {warning}");
        }

        foreach (var problem in problems)
        {
            text.Add($"   PROBLEM {problem}");
        }

        return string.Join(Environment.NewLine, text);
    }

    /// <summary>How unlike the starts are: the shares by which their treasure, guards and days to a gold mine differ from the mean, counted beyond a tenth. 0 is even.</summary>
    public static double Uneven(GameState state)
    {
        var fairness = new MapAnalysis(state).Fairness();
        double Off(Func<StartAnalysis, double> number, double weight)
        {
            var mean = Math.Max(1, fairness.Starts.Average(number));
            return weight * fairness.Starts.Sum(s => Math.Max(0, (Math.Abs(number(s) - mean) / mean) - 0.1));
        }

        return Off(s => s.TreasureWithin3, 3) + Off(s => s.TreasureWithin7, 1) + Off(s => s.GuardsWithin3, 1) + Off(s => s.GuardsWithin7, 0.5)
               + Off(s => s.DaysToMine.GetValueOrDefault(ResourceType.Gold) ?? 9, 1) + (0.3 * fairness.Warnings.Count);
    }

    /// <summary>Scenery on ground its row does not name.</summary>
    private static IEnumerable<string> Misplaced(GameState state) =>
        from o in state.Objects
        where o.Kind == MapObjectKind.Scenery && o.Definition.Terrains.Count > 0
        where o.OccupiedCells().Any(c => !o.Definition.Terrains.Contains(state.Map.GetTerrain(c.Position)))
        select $"{o.Definition.Id} at {o.Position} stands on ground it is not made for.";
}
