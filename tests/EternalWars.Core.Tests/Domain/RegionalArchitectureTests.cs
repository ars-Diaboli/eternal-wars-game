using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Domain.Visibility;

namespace EternalWars.Core.Tests.Domain;

public class RegionalArchitectureTests
{
    private static AdventureMap Plain()
    {
        var rows = Enumerable.Repeat(new string('.', 36), 12).ToArray();
        rows[0] = "A" + rows[0][1..];
        return TestWorld.Create(rows).Map;
    }

    private static KnownObject Site(int id, string type, int x, int y = 7) =>
        new(new(id), MapObjectCatalog.Default.Get(type), new(x, y), null);

    private static KnownObject Town(int id, string faction, int gateX) =>
        Site(id, BuiltInMapObjects.TownId(faction), gateX - 3, 0);

    [Fact]
    public void GateInfluenceFollowsMemoryAndDoesNotCrossLevelsOrChangeWithOwnership()
    {
        var region = new RegionalArchitecture(Plain(), CreatureCatalog.Default);
        var inn = Site(1, BuiltInMapObjects.MapTavern, 10);
        var market = Site(2, BuiltInMapObjects.Marketplace, 30);
        var town = Town(3, TownIds.Dungeon, 10);
        Assert.Equal(TownIds.Haven, region.Record(inn));
        Assert.Equal(TownIds.Haven, region.Record(market));
        Assert.False(region.Observe(town.Id, town with { Look = new() { IsRandom = true } }));
        Assert.True(region.Observe(town.Id, town with { Position = town.Position with { Level = 1 } }));
        Assert.Empty(region.AffectedSites());

        Assert.True(region.Observe(town.Id, town));
        Assert.Equal(inn.Id, Assert.Single(region.AffectedSites()));
        Assert.Equal(TownIds.Dungeon, region.Record(inn));
        Assert.False(region.Observe(town.Id, town with { Owner = TestWorld.Red }));
        Assert.Empty(region.AffectedSites());

        region.Reset([inn, market]); // hot-seat handoff to a player who has never seen the town
        Assert.True(region.Changed(inn));
        Assert.False(region.Changed(market));
        region.Reset([inn, market, town]);
        Assert.Empty(region.AffectedSites());
        Assert.True(region.Observe(town.Id, Town(3, TownIds.Dungeon, 30)));
        Assert.True(region.Changed(inn));
        Assert.Equal(TownIds.Dungeon, region.Record(market));
        region.Forget(inn.Id);
        Assert.True(region.Observe(town.Id, null));
        Assert.Equal(market.Id, Assert.Single(region.AffectedSites()));
    }

    [Fact]
    public void NearestEntranceWinsWithStableTiesAndABoundedReach()
    {
        var region = new RegionalArchitecture(Plain(), CreatureCatalog.Default);
        var west = Town(1, TownIds.Sylvan, 5);
        var east = Town(2, TownIds.Inferno, 17);
        var market = Site(3, BuiltInMapObjects.Marketplace, 10);
        region.Reset([east, market, west]);
        Assert.Equal(TownIds.Sylvan, region.Variant(market));
        region.Reset([west, market, east]);
        Assert.Equal(TownIds.Sylvan, region.Variant(market));
        Assert.Equal(TownIds.Inferno, region.Variant(Site(4, BuiltInMapObjects.MapTavern, 11)));
        Assert.Equal(TownIds.Inferno, region.Variant(Site(5, BuiltInMapObjects.MapTavern, 27)));
        Assert.Equal(TownIds.Haven, region.Variant(Site(6, BuiltInMapObjects.MapTavern, 28)));
        Assert.Null(region.Variant(east));
    }

    [Theory]
    [InlineData(TerrainType.Snow, TownIds.Academy)]
    [InlineData(TerrainType.Sand, TownIds.Stronghold)]
    [InlineData(TerrainType.Swamp, TownIds.SwampBestiary)]
    [InlineData(TerrainType.CursedLands, TownIds.Necropolis)]
    [InlineData(TerrainType.ForestFloor, TownIds.Sylvan)]
    [InlineData(TerrainType.Subterranean, TownIds.Dungeon)]
    [InlineData(TerrainType.Lava, TownIds.Inferno)]
    public void PaintingTheDoorChangesTheLocalBuildingStyle(TerrainType terrain, string expected)
    {
        var map = Plain();
        var region = new RegionalArchitecture(map, CreatureCatalog.Default);
        var market = Site(1, BuiltInMapObjects.Marketplace, 10);
        Assert.Equal(TownIds.Haven, region.Record(market));
        map.SetTerrain(market.VisitPosition, terrain);
        Assert.True(region.Changed(market));
        Assert.Equal(expected, region.Record(market));
        Assert.Contains(expected, RegionalArchitecture.Styles(market.Definition.Id));
    }

    [Theory]
    [InlineData("mine.ore", "mine.abandoned.ore")]
    [InlineData("mine.lumber", "mine.abandoned.lumber")]
    public void ReopeningADistrictMineKeepsTheLocalStyleAndRespectsEachViewersMemory(string open, string closed)
    {
        var map = Plain();
        var region = new RegionalArchitecture(map, CreatureCatalog.Default);
        var abandoned = Site(1, closed, 7);
        var working = Site(1, open, 7) with { Owner = TestWorld.Red };
        var town = Town(2, TownIds.Inferno, 8);
        Assert.Equal(abandoned.VisitPosition, working.VisitPosition);
        map.SetTerrain(working.VisitPosition, TerrainType.Ice);
        Assert.Equal(TownIds.Academy, region.Record(abandoned));
        Assert.True(region.Observe(town.Id, town));
        Assert.Equal(abandoned.Id, Assert.Single(region.AffectedSites()));
        Assert.Equal(TownIds.Inferno, region.Record(abandoned));
        Assert.Equal(TownIds.Inferno, region.Record(working));
        region.Reset([working]);
        Assert.True(region.Changed(working));
        Assert.Equal(TownIds.Academy, region.Record(working));
        Assert.Equal(RegionalArchitecture.Styles(BuiltInMapObjects.Marketplace), RegionalArchitecture.Styles(open));
        Assert.Equal(RegionalArchitecture.Styles(open), RegionalArchitecture.Styles(closed));
        Assert.Null(region.Variant(Site(3, "mine.gold", 12)));
    }

    [Theory]
    [InlineData("academy.gremlin", TownIds.Academy)]
    [InlineData("conflux.wisp", TownIds.Conflux)]
    [InlineData("dragon-utopia.haspid", TownIds.DragonUtopia)]
    [InlineData("neutral.wolf", null)]
    [InlineData("missing", null)]
    public void DwellingsFollowRecruitsEvenInAForeignTown(string creature, string? expected)
    {
        var region = new RegionalArchitecture(Plain(), CreatureCatalog.Default);
        var dwelling = Site(1, BuiltInMapObjects.Dwelling, 10);
        region.Reset([Town(2, TownIds.Necropolis, 11)]);
        Assert.Null(region.Variant(dwelling));
        var known = dwelling with { Look = new() { Creature = new CreatureId(creature) } };
        Assert.Equal(expected, region.Record(known));
        if (expected is not null) Assert.Contains(expected, RegionalArchitecture.Styles(known.Definition.Id));
        Assert.Empty(region.AffectedSites());
    }
}
