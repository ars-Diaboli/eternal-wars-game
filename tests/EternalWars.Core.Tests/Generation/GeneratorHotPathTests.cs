using EternalWars.Core.Data.Templates;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Generation;

namespace EternalWars.Core.Tests.Generation;

/// <summary>
/// The generator's hot paths (ADR-537): what they do is the same as the plain searches they stand for, and the road search's work stays
/// pinned. The maps themselves are pinned by <see cref="GeneratorPinTests"/>.
/// </summary>
public class GeneratorHotPathTests
{
    private static MapTemplate Duel() => BuiltInTemplates.Find("duel")!;

    [Fact]
    public void LiveProfileReportsCompletedStagesDuringGeneration()
    {
        var profile = new GenerationProfile();
        profile.Measure(() =>
        {
            MapGenerator.Generate(Duel(), 96, 1);
            Assert.Equal("layout", profile.Stages[0].Stage);
            Assert.Equal("fairness", profile.Stages[^1].Stage);
        });
    }

    private static GeneratedMap Settled(ulong seed)
    {
        var template = Duel();
        var layout = ZoneLayouter.Layout(template, 96, seed);
        var map = GeneratedMap.From(TerrainPainter.Paint(template, layout, seed));
        ConnectionPlacer.Place(template, map, seed);
        SettlementPlacer.Place(template, map, seed);
        return map;
    }

    /// <summary>What <see cref="SettlementPlacer.Find"/> picks, worked out the plain way: every tile tested, then the nearest kept.</summary>
    private static MapPosition? PlainFind(GeneratedMap map, MapObjectDefinition definition, List<MapPosition> tiles, GameRandom random, MapPosition? near,
        bool closest, List<MapPosition> avoid, int spacing, int radius = int.MaxValue)
    {
        var (vx, vy) = definition.Footprint.VisitOffset;
        int Distance(MapPosition t, MapPosition n) => ((t.X + vx - n.X) * (t.X + vx - n.X)) + ((t.Y + vy - n.Y) * (t.Y + vy - n.Y));
        var candidates = tiles.Where(t => map.Fits(definition, t) && ConnectionPlacer.Margin(map, definition, t)
                && !avoid.Any(a => a.Level == t.Level && Math.Max(Math.Abs(a.X - t.X - vx), Math.Abs(a.Y - t.Y - vy)) < spacing)
                && (near is not { } n || Math.Max(Math.Abs(n.X - t.X - vx), Math.Abs(n.Y - t.Y - vy)) <= radius))
            .ToList();
        if (candidates.Count > 0 && closest && near is { } target)
        {
            var best = candidates.Min(c => Distance(c, target));
            candidates = candidates.Where(c => Distance(c, target) == best).ToList();
        }

        return candidates.Count == 0 ? null : candidates[random.Next(candidates.Count)];
    }

    [Theory]
    [InlineData(1UL)]
    [InlineData(2UL)]
    [InlineData(3UL)]
    public void Find_TestingTheNearestPlacesFirst_PicksWhatTestingEveryPlaceWould(ulong seed)
    {
        var map = Settled(seed);
        var town = map.Definition(BuiltInMapObjects.TownId(TownIds.Haven));
        var mine = map.Definition(BuiltInMapObjects.MineId(ResourceType.Ore));
        for (var zone = 0; zone < map.Layout.ZoneIds.Count; zone++)
        {
            var tiles = map.Layout.Tiles(zone).Select(t => new MapPosition(t.X, t.Y, t.Level)).ToList();
            var middle = new MapPosition((int)tiles.Average(t => t.X), (int)tiles.Average(t => t.Y), tiles[0].Level);
            var avoid = map.Towns.Select(t => t.Town.VisitPosition).ToList();
            foreach (var (definition, closest, radius) in new[] { (town, true, int.MaxValue), (town, false, int.MaxValue), (mine, false, 9), (mine, true, 9) })
            {
                var found = SettlementPlacer.Find(map, definition, tiles, new GameRandom(seed + (ulong)zone), middle, closest, avoid, 6, radius);
                var plain = PlainFind(map, definition, tiles, new GameRandom(seed + (ulong)zone), middle, closest, avoid, 6, radius);

                Assert.Equal(plain, found);
            }
        }
    }

    [Fact]
    public void TheRoadSearch_SettlesThePinnedNumberOfTiles()
    {
        // A search that settles more tiles than this for the same roads has lost its way to stop early; one that settles fewer may lay other
        // roads (GeneratorPinTests would say so): re-pin only with both in view.
        var template = Duel();
        var (searches, settled) = (RoadPlacer.Counters.Searches, RoadPlacer.Counters.Settled);

        MapGenerator.Generate(template, 72, 1);

        // v39 has different town and mine sites and guides each grade-aware search towards its destination (ADR-637).
        Assert.Equal((16L, 7_839L), (RoadPlacer.Counters.Searches - searches, RoadPlacer.Counters.Settled - settled));
    }

    [Fact]
    public void TheBestOfSeveral_PicksTheAttemptThatTryingOneAfterAnotherWould()
    {
        // The attempts run side by side, and those after one that passed give up: the attempt picked is still the first without problems,
        // else the one with the fewest (the earliest of those).
        // The small Duel also exercises a gap too large to repair (ADR-551).
        var template = Duel();
        var kept = new List<int>();
        foreach (var (size, seed) in ProfileCases())
        {
            var best = MapGenerator.GenerateBest(template, size, seed);
            var plain = new List<(int Attempt, int Count)>();
            for (var a = 0; a < MapGenerator.Attempts && (plain.Count == 0 || plain[^1].Count > 0); a++)
            {
                plain.Add((a, MapGenerator.Generate(template, size, MapGenerator.AttemptSeed(seed, a)).Problems.Count));
            }

            var first = plain[^1].Count == 0 ? plain[^1] : plain.MinBy(a => a.Count);

            Assert.Equal(first.Attempt, best.Attempt);
            Assert.Equal(first.Count, best.Problems.Count);
            kept.Add(best.Attempt);
        }

        Assert.Contains(kept, a => a > 0);
    }

    private static IEnumerable<(int Size, ulong Seed)> ProfileCases() =>
        Enumerable.Range(1, 12).Select(s => (96, (ulong)s)).Append((72, 3UL));

    [Fact]
    public void TheProfile_ListsEachAttemptsProblems_UnderTheStageThatMetThem()
    {
        var template = Duel();
        var withProblems = 0;
        foreach (var (size, seed) in ProfileCases())
        {
            GeneratedMap? map = null;

            var profile = GenerationProfile.Collect(() => map = MapGenerator.Generate(template, size, seed));

            Assert.Equal(map!.Problems, profile.Stages.SelectMany(s => s.Problems));
            Assert.All(profile.Stages.Where(s => s.Problems.Count > 0), s => Assert.NotEqual("layout", s.Stage));
            withProblems += map.Problems.Count > 0 ? 1 : 0;
        }

        Assert.NotEqual(0, withProblems);
    }
}
