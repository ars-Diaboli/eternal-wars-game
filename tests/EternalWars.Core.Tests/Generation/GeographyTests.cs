using EternalWars.Core.Data.Templates;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Generation;

namespace EternalWars.Core.Tests.Generation;

public class GeographyTests
{
    private static GeneratedMap Plain()
    {
        const int size = 17;
        var map = TestWorld.Create(Enumerable.Repeat(new string('.', size), size).ToArray()).Map;
        var layout = new ZoneLayout(size, ["valley"], [new int[size * size]], []);
        return GeneratedMap.From(new GeneratedTerrain(map, layout, new Dictionary<(int, int), IReadOnlyList<MapPosition>>(),
            new Geography(map, layout, new SeedStreams(1))));
    }

    [Theory]
    [InlineData("ffa-4")]
    [InlineData("mirror-duel")]
    public void MirroredRegionsShareTheirReliefAndDrainage(string key)
    {
        var template = BuiltInTemplates.Find(key)!;
        var layout = ZoneLayouter.Layout(template, template.Sizes.Min(), 5);
        var terrain = TerrainPainter.Paint(template, layout, 5);
        Assert.NotEqual(TemplateSymmetry.None, layout.Symmetry);
        var heights = new HashSet<int>();
        for (var y = 0; y < layout.Size; y++)
        {
            for (var x = 0; x < layout.Size; x++)
            {
                var (u, v) = ZoneLayout.Image(layout.Symmetry, x, y, layout.Size);
                var land = terrain.Geography.At(new(x, y));
                Assert.Equal(land, terrain.Geography.At(new(u, v)));
                heights.Add(land.Rise);
            }
        }

        Assert.Contains(heights, h => h < -20);
        Assert.Contains(heights, h => h > 20);
    }

    [Fact]
    public void RoadsTakeAGentlePassAndStillCrossWhenNoPassExists()
    {
        foreach (var pass in new[] { true, false })
        {
            var map = Plain();
            var town = map.Definition(BuiltInMapObjects.TownId(TownIds.Haven));
            foreach (var x in new[] { 0, 10 })
            {
                map.AddTown(new GeneratedTown(null, 0, map.Add(new Town(map.NextId(), town, new(x, 2)))));
            }

            for (var y = 0; y < 17; y++)
            {
                if (!pass || y != 10) map.Map.SetTerrain(new(8, y), TerrainType.Highlands);
            }

            RoadPlacer.Place(new MapTemplate { Name = "Pass", Zones = [new TemplateZone { Id = "valley" }] }, map);
            Assert.Empty(map.Problems);
            Assert.Contains(map.Roads, p => p.X == 8);
            if (pass) Assert.Contains(new MapPosition(8, 10), map.Roads);
            Assert.All(map.Towns, t => Assert.Contains(t.Town.VisitPosition, map.Roads));
        }
    }

    [Fact]
    public void RiverFindsALowerOutletWithoutFollowingTheRoadOrCuttingThroughTheRidge()
    {
        var map = Plain();
        var open = new Dictionary<MapPosition, int>();
        var start = new MapPosition(0, 8);
        var end = new MapPosition(16, 8);
        for (var x = 0; x < 17; x++)
        {
            for (var y = 7; y <= 9; y++)
            {
                var here = new MapPosition(x, y);
                open.Add(here, open.Count);
                if (y == 8 && x is > 1 and < 15) map.AddRoad(here, RoadType.Dirt);
                if (y == 7) map.Map.SetTerrain(here, TerrainType.RockyGround);
            }
        }

        map.Map.SetTerrain(start, TerrainType.Highlands);
        map.Map.SetTerrain(end, TerrainType.Swamp);
        var river = RiverPlacer.Drain(map, open, start);
        Assert.Equal(start, river.First());
        Assert.Equal(end, river.Last());
        Assert.DoesNotContain(river, map.IsRoad);
        Assert.DoesNotContain(river, p => p.Y == 7);
        Assert.Equal(river.Count, river.Distinct().Count());
        foreach (var (a, b) in river.Zip(river.Skip(1)))
        {
            Assert.Equal(1, Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y));
        }

        Assert.Empty(RiverPlacer.Drain(map, open, end));
    }

    [Fact]
    public void NearbyFeaturesFavourMatchingSceneryWithoutTakingAnyGround()
    {
        var map = Plain();
        var saw = map.Add(new Mine(map.NextId(), map.Definition(BuiltInMapObjects.MineId(ResourceType.Lumber)), new(2, 4)));
        var ore = map.Add(new Mine(map.NextId(), map.Definition(BuiltInMapObjects.MineId(ResourceType.Ore)), new(11, 4)));
        var mill = saw.Position.Offset(1, -1);
        var pit = ore.Position.Offset(1, -1);
        var local = map.Landscape;
        Assert.True(local.Weight(mill, "tree") > local.Weight(mill, "rock"));
        Assert.True(local.Weight(pit, "outcrop") > local.Weight(pit, "tree"));
        Assert.True(map.IsFillable(mill));
        Assert.True(map.IsFillable(pit));

        var p = new MapPosition(8, 13);
        var ruins = local.Weight(p, "ruins");
        map.AddRoad(p.Offset(2, 0), RoadType.Dirt);
        Assert.True(local.Weight(p, "ruins") > ruins);
        var wheel = map.Definition(BuiltInMapObjects.WaterWheel);
        var bank = Landscape.Preference(wheel.Id);
        map.AddRiver(p.Offset(-1, 0), RiverType.Lava);
        Assert.False(local.Beside(wheel.Footprint, p, bank));
        map.AddRiver(p.Offset(0, -1), RiverType.Clear);
        Assert.True(local.Beside(wheel.Footprint, p, bank));
        Assert.True(map.Fits(wheel, p));
        Assert.True(local.Weight(p, "scrub") > local.Weight(new(0, 0), "scrub"));
    }

    [Fact]
    public void WaterWheelFollowsTheBankButKeepsItsGuardAndValueEvenOnDryGround()
    {
        var template = new MapTemplate
        {
            Name = "Mill",
            Zones = [new TemplateZone { Id = "valley", Monsters = MonsterStrength.Average, Treasure = [new TreasureBand(1500, 1500, 1)] }],
        };
        foreach (var row in new[] { 2, 14, -1 })
        {
            var map = Plain();
            if (row >= 0)
            {
                for (var x = 0; x < 17; x++) map.AddRiver(new(x, row), RiverType.Clear);
            }

            TreasurePlacer.Place(template, map, 65); // The first treasure roll gives a water wheel.
            var pile = Assert.Single(map.Piles);
            var wheel = Assert.Single(map.Objects, o => o.Definition.Id == BuiltInMapObjects.WaterWheel);
            Assert.Equal(1500, pile.Value);
            Assert.NotNull(pile.Guard);
            Assert.Contains(wheel.Id, pile.Objects);
            Assert.DoesNotContain(wheel.OccupiedCells(), c => map.Rivers.Contains(c.Position));
            if (row >= 0)
            {
                Assert.Contains(wheel.OccupiedCells(), c => Math.Abs(c.Position.Y - row) == 1);
            }
            else
            {
                Assert.True(map.Landscape.Weight(wheel.Position, "pond") > map.Landscape.Weight(wheel.Position, "tree"));
            }
        }
    }

    [Fact]
    public void ALevelTownSiteBeatsOneAcrossAScarp()
    {
        var map = Plain();
        var town = map.Definition(BuiltInMapObjects.TownId(TownIds.Haven));
        var site = new MapPosition(3, 4);
        var terrace = map.Geography.Site(town, site);
        map.Map.SetTerrain(site.Offset(3, 1), TerrainType.Highlands);
        Assert.True(terrace > map.Geography.Site(town, site));
    }
}
