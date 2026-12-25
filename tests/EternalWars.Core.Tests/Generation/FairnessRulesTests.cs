using System.Globalization;
using EternalWars.Core.Data.Templates;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Generation;
using EternalWars.Tools.Sim.Commands;

namespace EternalWars.Core.Tests.Generation;

/// <summary>
/// The template's fairness rules (ADR-550: each measure enforced, advisory or off) and the repairs of small gaps before an attempt is thrown
/// away (ADR-551).
/// </summary>
public class FairnessRulesTests
{
    [Fact]
    public void RepairWalkOverwritesEveryDistanceInTheLeasedBuffers()
    {
        var map = Heaped(50000);
        var template = Duel();
        MapFairness.Check(template, map, out var reference);
        using var buffers = new MapFairness.DistanceBuffers();
        MapFairness.Check(template, map, out var first, buffers);
        foreach (var distances in first.Distances)
        {
            Array.Fill(distances, -7);
        }

        MapFairness.Check(template, map, out var second, buffers);
        for (var i = 0; i < reference.Starts.Count; i++)
        {
            Assert.Same(first.Distances[i], second.Distances[i]);
            Assert.Equal(reference.Distances[i], second.Distances[i][..second.Walk.Nodes]);
        }
    }

    private static MapTemplate Shipped(string key) => BuiltInTemplates.Find(key)!;

    private static MapTemplate Duel(TemplateFairness? fairness = null) => Shipped("duel") with { Fairness = fairness ?? new TemplateFairness() };

    private static ResourcePile GoldPile(GeneratedMap map, int amount)
    {
        var definition = MapObjectCatalog.Default.Get(BuiltInMapObjects.PileId(ResourceType.Gold));
        var town = map.Towns.First(t => t.Slot == 0).Town;
        var free = Enumerable.Range(-6, 13).SelectMany(dx => Enumerable.Range(-6, 13).Select(dy => town.VisitPosition.Offset(dx, dy))).First(p => map.Fits(definition, p));
        var pile = map.Add(new ResourcePile(map.NextId(), definition, free, amount));
        map.RecordTreasure(pile, amount);
        return pile;
    }

    /// <summary>A clean duel map whose first start gets a heap of gold: start 1's treasure is far off the alike starts'.</summary>
    private static GeneratedMap Heaped(int gold)
    {
        var map = MapGenerator.GenerateBest(Duel(), 72, 1).Map;
        Assert.Empty(map.Problems);
        GoldPile(map, gold);
        return map;
    }

    [Fact]
    public void ATemplateThatSaysNothing_EnforcesEveryMeasure()
    {
        var rules = new TemplateFairness();
        Assert.All(Enum.GetValues<FairnessMeasure>(), m => Assert.Equal(FairnessRule.Enforced, rules.Of(m)));
        Assert.Equal("", rules.Describe());
        Assert.Equal("Fairness: treasure advisory, guard way not checked.",
            rules.With(FairnessMeasure.TreasureValue, FairnessRule.Advisory).With(FairnessMeasure.GuardPower, FairnessRule.Off).Describe());
    }

    [Theory]
    [InlineData("Enforced", FairnessRule.Enforced)]
    [InlineData("Advisory", FairnessRule.Advisory)]
    [InlineData("Off", FairnessRule.Off)]
    public void EachRule_ReadsFromTheTemplateFile_ForEachMeasure(string text, FairnessRule rule)
    {
        var json = TemplateSerializer.Serialize(Duel());
        foreach (var (field, measure) in new[] { ("mines", FairnessMeasure.MineDistance), ("treasure", FairnessMeasure.TreasureValue), ("guardWay", FairnessMeasure.GuardPower) })
        {
            var edited = json.Replace($"\"{field}\": \"Enforced\"", $"\"{field}\": \"{text}\"", StringComparison.Ordinal);
            var loaded = TemplateSerializer.Deserialize(edited);
            Assert.Equal(rule, loaded.Fairness.Of(measure));
            Assert.All(Enum.GetValues<FairnessMeasure>().Where(m => m != measure), m => Assert.Equal(FairnessRule.Enforced, loaded.Fairness.Of(m)));
            Assert.Contains($"\"{field}\": \"{text}\"", TemplateSerializer.Serialize(loaded), StringComparison.Ordinal);
        }
    }

    [Fact]
    public void AnUnknownRule_IsRefused()
    {
        var json = TemplateSerializer.Serialize(Duel()).Replace("\"treasure\": \"Enforced\"", "\"treasure\": \"Sometimes\"", StringComparison.Ordinal);
        Assert.Throws<FormatException>(() => TemplateSerializer.Deserialize(json));
        var number = TemplateSerializer.Serialize(Duel()).Replace("\"treasure\": \"Enforced\"", "\"treasure\": 7", StringComparison.Ordinal);
        Assert.Throws<FormatException>(() => TemplateSerializer.Deserialize(number)); // a number the format does not define
    }

    [Fact]
    public void AnEnforcedGap_IsAProblem()
    {
        var report = MapFairness.Check(Duel(), Heaped(50000));
        Assert.Contains(report.Problems, p => p.StartsWith("Unfair start 'start-1'", StringComparison.Ordinal) && p.Contains("treasure", StringComparison.Ordinal));
        Assert.Empty(report.Advisories);
        Assert.True(report.OnlyGaps);
    }

    [Fact]
    public void TheSimulator_GroupsProblemsByTheirKind()
    {
        var report = MapFairness.Check(Duel(), Heaped(50000));
        var unreached = report with { Problems = ["a place nobody reaches", .. report.Problems] };

        Assert.Equal(
            ["other: no room for a mine", "connectivity", .. report.Gaps.Select(_ => "unfair: treasure")],
            FairnessCommand.Reasons(["no room for a mine", .. unreached.Problems], unreached));
        Assert.Equal(["other: no room for a mine"], FairnessCommand.Reasons(["no room for a mine"], null));
    }

    [Fact]
    public void AnAdvisoryGap_IsReported_ButIsNoProblem()
    {
        var report = MapFairness.Check(Duel(new TemplateFairness { Treasure = FairnessRule.Advisory }), Heaped(50000));
        Assert.DoesNotContain(report.Problems, p => p.Contains("treasure", StringComparison.Ordinal));
        Assert.Contains(report.Advisories, p => p.StartsWith("Unfair start 'start-1'", StringComparison.Ordinal) && p.Contains("treasure", StringComparison.Ordinal));
        Assert.All(report.Gaps.Where(g => g.Measure == FairnessMeasure.TreasureValue), g => Assert.True(g.Advisory));
    }

    [Fact]
    public void AnAdvisoryGap_FailsNoAttempt_AndTheMapCarriesTheNote()
    {
        // Treasure advisory: the generator keeps the first attempt that has no other problem, with the treasure gap as a note.
        var template = Shipped("three-crowns") with { Fairness = new TemplateFairness { Treasure = FairnessRule.Advisory } };
        var noted = Enumerable.Range(1, 12).Select(seed => MapGenerator.Generate(template, 96, (ulong)seed))
            .FirstOrDefault(m => m.Advisories.Count > 0 && m.Problems.Count == 0);
        Assert.NotNull(noted);
        Assert.All(noted.Advisories, a => Assert.Contains("treasure", a, StringComparison.Ordinal));
    }

    [Fact]
    public void AnOffMeasure_IsNotMeasured_NorReported()
    {
        var report = MapFairness.Check(Duel(new TemplateFairness { Treasure = FairnessRule.Off, GuardWay = FairnessRule.Off }), Heaped(50000));
        Assert.DoesNotContain(report.Problems, p => p.Contains("treasure", StringComparison.Ordinal));
        Assert.Empty(report.Advisories);
        Assert.DoesNotContain(report.Gaps, g => g.Measure is FairnessMeasure.TreasureValue or FairnessMeasure.GuardPower);
        Assert.All(report.Starts, s => Assert.Equal((0, 0), (s.TreasureValue, s.GuardPower)));
        Assert.All(report.Starts, s => Assert.True(s.MineDistance > 0));
    }

    [Fact]
    public void ALargeGap_IsNotRepaired_NorIsATreasureGapOnAMirroredTemplate()
    {
        var report = MapFairness.Check(Duel(), Heaped(50000));
        Assert.DoesNotContain(report.Gaps, FairnessRepairs.IsSmall);
        Assert.False(FairnessRepairs.Mendable(Duel(), report));

        var small = new FairnessGap(FairnessMeasure.TreasureValue, "'start-1'", [0], 11800, 10000, 1500, Advisory: false);
        Assert.True(FairnessRepairs.IsSmall(small));
        var gaps = new FairnessReport([], [small.Message]) { Gaps = [small] };
        Assert.True(FairnessRepairs.Mendable(Duel(), gaps));
        Assert.False(FairnessRepairs.Mendable(Shipped("mirror-duel"), gaps)); // its zones hold the same on every side
        var mines = small with { Measure = FairnessMeasure.MineDistance };
        Assert.True(FairnessRepairs.Mendable(Shipped("mirror-duel"), new FairnessReport([], [mines.Message]) { Gaps = [mines] })); // a swap keeps each zone's content
    }

    [Fact]
    public void AStartShortOfTreasureByALittle_IsRepaired_ByWhatItsPilesHold()
    {
        // A heap just big enough to put start 1 a little beyond the band: the repair makes the starts' loose treasure worth more or less until it fits.
        var template = Duel();
        var clean = MapGenerator.GenerateBest(template, 72, 1).Map;
        var (first, second) = (clean.Fairness!.Starts[0].TreasureValue, clean.Fairness.Starts[1].TreasureValue);
        // Two starts: the gap from the average is half the difference, allowed 15 % of the average; aim 3 % of the average beyond it.
        var heap = (int)Math.Ceiling((second * 1.18 / 0.82) - first);
        var map = Heaped(Math.Max(1, heap));
        var report = MapFairness.Check(template, map, out var survey);
        Assert.Contains(report.Gaps, g => g.Measure == FairnessMeasure.TreasureValue);
        Assert.True(FairnessRepairs.Mendable(template, report), string.Join(" ", report.Problems));
        var places = map.Objects.Select(o => (o.Id, o.Position, o.Definition.Id)).ToList();
        var (worth, piles) = (map.TreasureValues.ToDictionary(), map.Piles.ToList());
        var before = map.Objects.Where(o => worth.ContainsKey(o.Id) && o is ResourcePile or TreasureChest).ToDictionary(o => o.Id, Held);

        var mended = FairnessRepairs.Mend(template, map, report, survey);

        Assert.Empty(mended.Problems);
        Assert.Contains(map.Repairs, r => r.StartsWith("Treasure near start", StringComparison.Ordinal));
        Assert.Equal(places, map.Objects.Select(o => (o.Id, o.Position, o.Definition.Id))); // nothing placed, moved or taken away
        // A pile's value follows its objects' new worth.
        Assert.Equal(piles.Select(p => p.Value + p.Objects.Sum(id => map.TreasureValues[id] - worth[id])), map.Piles.Select(p => p.Value));
        Assert.All(map.Objects.OfType<ResourcePile>().Where(p => map.TreasureValues.ContainsKey(p.Id)), p => Assert.True(p.Amount >= 1));
        // Every worth the repair recorded is what the object now holds, and the object did change (no repair by bookkeeping alone).
        var repaired = map.Objects.Where(o => before.ContainsKey(o.Id) && map.TreasureValues[o.Id] != worth[o.Id]).ToList();
        Assert.NotEmpty(repaired);
        Assert.All(repaired, o =>
        {
            Assert.NotEqual(before[o.Id], Held(o));
            Assert.Equal(map.TreasureValues[o.Id], Held(o));
        });
    }

    private static int Held(MapObject item) => item switch
    {
        ResourcePile pile => pile.Amount!.Value * TreasurePlacer.GoldValue(pile.Resource),
        TreasureChest chest => chest.FixedValues!.Gold,
        _ => throw new ArgumentException(item.ToString()),
    };

    [Fact]
    public void TheLeastGuardedWay_NamesTheGuardsItsPowerAddsUp()
    {
        var template = Shipped("six-banners");
        var map = MapGenerator.GenerateBest(template, 128, 1).Map;
        MapFairness.Check(template, map, out var survey);
        var byId = map.Objects.ToDictionary(o => o.Id.Value);
        var creatures = map.Content.Creatures;
        for (var start = 0; start < survey.Starts.Count; start++)
        {
            var rivals = MapFairness.Rivals(template, survey.Starts, start);
            var from = survey.Starts[start].Town.VisitPosition;
            var way = new List<int>();
            var power = survey.Walk.LeastGuard(from, rivals, way);
            Assert.Equal(survey.Walk.LeastGuard(from, rivals), power);
            Assert.Equal(way.Count, way.Distinct().Count());
            Assert.Equal(power, way.Sum(id => (int)Math.Min(int.MaxValue, EternalWars.Core.Domain.Analysis.MapAnalysis.GuardPower(byId[id], creatures))));
        }
    }

    [Fact]
    public void AGuardWayRepair_KeepsEveryGuardWithinAQuarter_AndItsTiersCounts()
    {
        // Six Banners' ways to a rival cross one or two guards each: some attempts are repaired by changing their counts (each round at most a quarter).
        var template = Shipped("six-banners");
        var seed = 40UL; // v40 repairs multiple guards, including two in successive rounds.
        var mended = (Seed: seed, Map: MapGenerator.Generate(template, 128, seed));
        Assert.Contains(mended.Map.Repairs, r => r.StartsWith("Guard way of", StringComparison.Ordinal));
        Assert.Equal(mended.Map.Objects.Select(o => o.ToString()), MapGenerator.Generate(template, 128, mended.Seed).Objects.Select(o => o.ToString()));

        var creatures = mended.Map.Content.Creatures;
        var guards = mended.Map.Objects.OfType<MonsterGuard>().ToList();
        var last = new Dictionary<MonsterGuard, int>();
        foreach (var line in mended.Map.Repairs.Where(r => r.StartsWith("Guard way of", StringComparison.Ordinal)))
        {
            var counts = System.Text.RegularExpressions.Regex.Match(line, @" (\d+) to (\d+)\.$");
            var (was, now) = (int.Parse(counts.Groups[1].Value, CultureInfo.InvariantCulture), int.Parse(counts.Groups[2].Value, CultureInfo.InvariantCulture));
            var guard = guards.Single(g => line.Contains($" at {g.Position} ", StringComparison.Ordinal));
            last[guard] = now;
            Assert.True(Math.Abs(now - was) <= Math.Ceiling(was * FairnessRepairs.GuardChangePercent / 100.0), line);
            var (low, high) = GuardPicker.CountsFor(creatures.Get(guard.Creature).Tier);
            Assert.InRange(now, Math.Min(low, was), Math.Max(high, was));
        }

        Assert.All(last, pair => Assert.Equal(pair.Value, pair.Key.Count)); // the map holds each guard's last count
    }
}
