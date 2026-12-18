using EternalWars.Core.Data.Templates;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Generation;

namespace EternalWars.Core.Tests.Generation;

/// <summary>
/// The piles beside a mine's entrance (RMG-23, ADR-557): none, one, two or three (20, 40, 30, 10 %) of the mine's own resource, each a day of its
/// output, on free tiles beside its entrance with the way in kept open; treasure, but no pile of a band; off by the template's switch.
/// </summary>
public class MinePileTests
{
    private static MapTemplate Shipped(string key) => BuiltInTemplates.Find(key)!;

    /// <summary>The map up to the settlements (stage 4), as <c>SettlementPlacerTests</c> makes it.</summary>
    private static GeneratedMap Settled(MapTemplate template, int size = 96, ulong seed = 3)
    {
        var layout = ZoneLayouter.Layout(template, size, seed);
        var map = GeneratedMap.From(TerrainPainter.Paint(template, layout, seed));
        ConnectionPlacer.Place(template, map, seed);
        SettlementPlacer.Place(template, map, seed);
        return map;
    }

    /// <summary>A mine swap turns its piles into the new mine's resource in place (ADR-557), which holds only while every pile has one footprint.</summary>
    [Fact]
    public void EveryResourcesPile_HasTheSameFootprint_SoAMineSwapTurnsEveryPile()
    {
        var footprints = Enum.GetValues<ResourceType>()
            .Select(r => MapObjectCatalog.Default.Get(BuiltInMapObjects.PileId(r)).Footprint.OccupiedCells)
            .ToList();

        Assert.All(footprints, f => Assert.Equal(footprints[0], f));
    }

    private static List<ResourcePile> PilesOf(GeneratedMap map, Mine mine) =>
        [.. map.Objects.OfType<ResourcePile>().Where(p => map.MinePiles.TryGetValue(p.Id, out var owner) && owner == mine.Id)];

    [Fact]
    public void TheCount_IsRolledAsTheOwnerAsked()
    {
        Assert.Equal([20, 40, 30, 10], SettlementPlacer.MinePileChances);
        var random = new GameRandom(7);
        var counts = new int[4];
        const int Rolls = 20_000;
        for (var i = 0; i < Rolls; i++)
        {
            counts[SettlementPlacer.MinePileCount(random)]++;
        }

        for (var count = 0; count < counts.Length; count++)
        {
            Assert.InRange(counts[count] * 100.0 / Rolls, SettlementPlacer.MinePileChances[count] - 1.5, SettlementPlacer.MinePileChances[count] + 1.5);
        }
    }

    [Fact]
    public void ThePlaces_AreBesideTheEntrance_NearestFirst_AndKeepTheWayIn()
    {
        var mine = MapObjectCatalog.Default.Get(BuiltInMapObjects.MineId(ResourceType.Gold));
        var topLeft = new MapPosition(10, 10);
        var entrance = topLeft.Offset(mine.Footprint.VisitOffset.Dx, mine.Footprint.VisitOffset.Dy);

        var tiles = SettlementPlacer.MinePileTiles(mine, topLeft);

        // The two tiles beside the doorstep first, then the mine's flanks and the corners below them.
        Assert.Equal([entrance.Offset(-1, 0), entrance.Offset(1, 0)], tiles.Take(2).OrderBy(t => t.X));
        Assert.Equal(14, tiles.Count);
        Assert.Equal(tiles.Count, tiles.Distinct().Count());
        Assert.All(tiles, t => Assert.InRange(Math.Max(Math.Abs(t.X - entrance.X), Math.Abs(t.Y - entrance.Y)), 1, 2));
        Assert.All(tiles, t => Assert.True(t.Y >= topLeft.Y, $"{t} is behind the mine"));
        var cells = mine.Footprint.OccupiedCells.Select(c => topLeft.Offset(c.Dx, c.Dy)).ToHashSet();
        Assert.DoesNotContain(tiles, cells.Contains);
        // The doorstep and the three tiles in front of it stay open.
        Assert.DoesNotContain(entrance.Offset(0, 1), tiles);
        Assert.DoesNotContain(tiles, t => t.Y == entrance.Y + 2 && Math.Abs(t.X - entrance.X) <= 1);
    }

    [Theory]
    [InlineData("duel", 96, 1UL)]
    [InlineData("duel", 96, 2UL)]
    [InlineData("ffa-4", 128, 1UL)]
    [InlineData("three-crowns", 128, 3UL)]
    public void EveryMine_GetsUpToThreePilesOfItsOwnResource_BesideItsEntrance_EachADayOfItsOutput(string key, int size, ulong seed)
    {
        var map = Settled(Shipped(key), size, seed);
        var mines = map.Objects.OfType<Mine>().ToList();
        var piles = map.Objects.OfType<ResourcePile>().Where(p => map.MinePiles.ContainsKey(p.Id)).ToList();

        Assert.NotEmpty(piles);
        Assert.Equal(map.MinePiles.Count, piles.Count);
        foreach (var mine in mines)
        {
            var own = PilesOf(map, mine);
            Assert.InRange(own.Count, 0, 3);
            var places = SettlementPlacer.MinePileTiles(mine.Definition, mine.Position);
            Assert.All(own, pile =>
            {
                Assert.Equal(mine.Resource, pile.Resource);
                Assert.Equal(mine.DailyYield, pile.Amount);
                Assert.Contains(pile.Position, places);
                Assert.Equal(map.Layout.ZoneAt(mine.VisitPosition.X, mine.VisitPosition.Y, mine.VisitPosition.Level), map.Layout.ZoneAt(pile.Position.X, pile.Position.Y, pile.Position.Level));
                Assert.Equal(pile.Amount!.Value * TreasurePlacer.GoldValue(pile.Resource), map.TreasureValues[pile.Id]);
            });

            // Nothing stands in front of the entrance.
            Assert.Null(map.CellAt(mine.VisitPosition.Offset(0, 1)));
        }

        // Treasure, but no pile of a band.
        Assert.Empty(map.Piles);
    }

    [Fact]
    public void Mines_GetNoneOneTwoOrThree_AboutAsOftenAsRolled()
    {
        var counts = new int[4];
        foreach (var seed in Enumerable.Range(1, 6))
        {
            var map = Settled(Shipped("ffa-4"), 128, (ulong)seed);
            foreach (var mine in map.Objects.OfType<Mine>())
            {
                counts[PilesOf(map, mine).Count]++;
            }
        }

        var total = counts.Sum();
        Assert.True(total > 100, $"{total} mines");
        // A mine in a crowded corner may get fewer than it rolled, so the shares are loose.
        Assert.InRange(counts[0] * 100.0 / total, 10, 35);
        Assert.InRange(counts[1] * 100.0 / total, 28, 52);
        Assert.InRange(counts[2] * 100.0 / total, 18, 40);
        Assert.InRange(counts[3] * 100.0 / total, 3, 18);
    }

    [Fact]
    public void TheTemplatesSwitch_LeavesThemOut_AndEverythingElseWhereItWas()
    {
        var on = Settled(Shipped("duel"));
        var off = Settled(Shipped("duel") with { MinePiles = false });

        Assert.Empty(off.MinePiles);
        Assert.Empty(off.TreasureValues);
        // The piles take their own streams, so the mines and towns stand where they did.
        string Places(GeneratedMap map) => string.Join(";", map.Objects.Where(o => o is Mine or EternalWars.Core.Domain.Towns.Town).Select(o => $"{o.Definition.Id}@{o.Position}"));
        Assert.Equal(Places(on), Places(off));
    }

    [Theory]
    [InlineData("mirror-duel", 96, 1UL)]
    [InlineData("mirror-duel", 128, 2UL)]
    [InlineData("ffa-8", 128, 1UL)]
    public void MirroredZones_RollTheSameCounts(string key, int size, ulong seed)
    {
        var template = Shipped(key);
        var map = Settled(template, size, seed);
        var mirror = template.MirrorOf();
        string Piles(int zone) => string.Join(",", map.Objects.OfType<Mine>().Where(m => map.Layout.ZoneAt(m.VisitPosition.X, m.VisitPosition.Y, m.VisitPosition.Level) == zone)
            .Select(m => $"{m.Resource}:{PilesOf(map, m).Count}"));

        for (var zone = 0; zone < template.Zones.Count; zone++)
        {
            Assert.Equal(Piles(zone), Piles(mirror[zone]));
        }
    }

    /// <summary>A fairness repair that swaps two mines (ADR-551) gives the piles beside each place to the mine that took it: its resource, a day of its output.</summary>
    [Fact]
    public void AMineSwap_GivesThePilesBesideAPlace_ToTheMineThatTookIt()
    {
        var map = MapGenerator.Generate(Shipped("duel"), 72, 16); // v39 swaps mines with piles
        var swaps = map.Repairs.Where(r => r.StartsWith("Mines:", StringComparison.Ordinal)).ToList();
        Assert.NotEmpty(swaps);
        var swapped = map.Objects.OfType<Mine>().Where(m => swaps.Any(s => s.Contains($" at {m.VisitPosition} ", StringComparison.Ordinal))).ToList();
        Assert.NotEmpty(swapped.SelectMany(m => PilesOf(map, m)));

        Assert.All(map.Objects.OfType<Mine>(), mine => Assert.All(PilesOf(map, mine), pile =>
        {
            Assert.Equal(mine.Resource, pile.Resource);
            Assert.Equal(mine.DailyYield, pile.Amount);
            Assert.Equal(pile.Amount!.Value * TreasurePlacer.GoldValue(pile.Resource), map.TreasureValues[pile.Id]);
        }));
    }

    [Theory]
    [InlineData("duel", 96, 1UL)]
    [InlineData("ffa-4", 128, 2UL)]
    public void OnTheFinishedMap_ThePilesStand_AsTreasureOfNoBand(string key, int size, ulong seed)
    {
        var map = MapGenerator.Generate(Shipped(key), size, seed);
        var byId = map.Objects.ToDictionary(o => o.Id);

        Assert.NotEmpty(map.MinePiles);
        Assert.All(map.MinePiles, pair =>
        {
            var pile = Assert.IsType<ResourcePile>(byId[pair.Key]);
            Assert.Equal(Assert.IsType<Mine>(byId[pair.Value]).Resource, pile.Resource);
            Assert.True(map.TreasureValues.ContainsKey(pair.Key)); // what the fairness check's treasure reads
        });
        Assert.DoesNotContain(map.Piles.SelectMany(p => p.Objects), map.MinePiles.ContainsKey);
        Assert.DoesNotContain(map.Problems, p => p.Contains("cannot be reached", StringComparison.Ordinal));
    }
}
