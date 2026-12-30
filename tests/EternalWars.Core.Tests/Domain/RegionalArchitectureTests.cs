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

    [Theory]
    [InlineData(BuiltInMapObjects.MapTavern)]
    [InlineData(BuiltInMapObjects.Marketplace)]
    public void RoadsideServicesKeepTheirSingleDesign(string id)
    {
        var map = Plain();
        var region = new RegionalArchitecture(map, CreatureCatalog.Default);
        var service = Site(1, id, 10);
        Assert.Empty(RegionalArchitecture.Styles(id));
        Assert.Null(region.Record(service));
        map.SetTerrain(service.VisitPosition, TerrainType.Lava);
        var town = Town(2, TownIds.Academy, 10);
        Assert.True(region.Observe(town.Id, town));
        Assert.Empty(region.AffectedSites());
        Assert.Null(region.Variant(service));
    }

    [Fact]
    public void GateInfluenceFollowsMemoryAndDoesNotCrossLevelsOrChangeWithOwnership()
    {
        var region = new RegionalArchitecture(Plain(), CreatureCatalog.Default);
        var mill = Site(1, "mine.lumber", 10);
        var mine = Site(2, "mine.ore", 30);
        var town = Town(3, TownIds.Dungeon, 10);
        Assert.Equal(TownIds.Haven, region.Record(mill));
        Assert.Equal(TownIds.Haven, region.Record(mine));
        Assert.False(region.Observe(town.Id, town with { Look = new() { IsRandom = true } }));
        Assert.True(region.Observe(town.Id, town with { Position = town.Position with { Level = 1 } }));
        Assert.Empty(region.AffectedSites());

        Assert.True(region.Observe(town.Id, town));
        Assert.Equal(mill.Id, Assert.Single(region.AffectedSites()));
        Assert.Equal(TownIds.Dungeon, region.Record(mill));
        Assert.False(region.Observe(town.Id, town with { Owner = TestWorld.Red }));
        Assert.Empty(region.AffectedSites());

        region.Reset([mill, mine]); // hot-seat handoff to a player who has never seen the town
        Assert.True(region.Changed(mill));
        Assert.False(region.Changed(mine));
        region.Reset([mill, mine, town]);
        Assert.Empty(region.AffectedSites());
        Assert.True(region.Observe(town.Id, Town(3, TownIds.Dungeon, 30)));
        Assert.True(region.Changed(mill));
        Assert.Equal(TownIds.Dungeon, region.Record(mine));
        region.Forget(mill.Id);
        Assert.True(region.Observe(town.Id, null));
        Assert.Equal(mine.Id, Assert.Single(region.AffectedSites()));
    }

    [Fact]
    public void NearestEntranceWinsWithStableTiesAndABoundedReach()
    {
        var region = new RegionalArchitecture(Plain(), CreatureCatalog.Default);
        var west = Town(1, TownIds.Sylvan, 5);
        var east = Town(2, TownIds.Inferno, 17);
        var mine = Site(3, "mine.ore", 10);
        region.Reset([east, mine, west]);
        Assert.Equal(TownIds.Sylvan, region.Variant(mine));
        region.Reset([west, mine, east]);
        Assert.Equal(TownIds.Sylvan, region.Variant(mine));
        Assert.Equal(TownIds.Inferno, region.Variant(Site(4, "mine.lumber", 11)));
        Assert.Equal(TownIds.Inferno, region.Variant(Site(5, "mine.lumber", 27)));
        Assert.Equal(TownIds.Haven, region.Variant(Site(6, "mine.lumber", 28)));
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
        var mine = Site(1, "mine.ore", 10);
        Assert.Equal(TownIds.Haven, region.Record(mine));
        map.SetTerrain(mine.VisitPosition, terrain);
        Assert.True(region.Changed(mine));
        Assert.Equal(expected, region.Record(mine));
        Assert.Contains(expected, RegionalArchitecture.Styles(mine.Definition.Id));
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
        Assert.Equal(BuiltInMapObjects.PlayableTowns.Select(t => t.Value), RegionalArchitecture.Styles(open));
        Assert.Equal(RegionalArchitecture.Styles(open), RegionalArchitecture.Styles(closed));
        Assert.Null(region.Variant(Site(3, "mine.gold", 12)));
    }

    [Fact]
    public void EachBaseRecruitHasItsOwnDwellingAndUpgradesHaveNone()
    {
        var catalog = CreatureCatalog.Default;
        var region = new RegionalArchitecture(Plain(), catalog);
        var dwelling = Site(1, BuiltInMapObjects.Dwelling, 10);
        var styles = RegionalArchitecture.Styles(BuiltInMapObjects.Dwelling);
        region.Reset([Town(2, TownIds.Necropolis, 11)]);
        var variants = RegionalArchitecture.VariantsOf(dwelling.Definition).ToDictionary(v => v.Style, v => v.Site);
        Assert.Equal(styles.Count, variants.Count);
        foreach (var line in catalog.All.Where(c => !catalog.IsUpgrade(c.Id)))
        {
            var known = dwelling with { Look = new() { Creature = line.Id } };
            var style = line.Id.Value.Replace('.', '_');
            Assert.Contains(style, styles);
            Assert.Equal(line.Tier <= 2 ? 2 : 3, variants[style].Footprint.Width);
            Assert.True(variants[style].Footprint.IsAdjacent);
            Assert.Equal(style, region.Record(known));
            Assert.Equal(style, region.Variant(known with { Owner = TestWorld.Red }));
            if (line.UpgradesTo is not { } upgrade) continue;
            Assert.DoesNotContain(upgrade.Value.Replace('.', '_'), styles);
            Assert.Null(region.Variant(dwelling with { Look = new() { Creature = upgrade } }));
        }
    }

    [Fact]
    public void CustomHavenRecruitKeepsTheFactionLodge()
    {
        var custom = CreatureCatalog.Default.Get(BuiltInCreatures.Footman) with { Id = "haven.sellsword", UpgradesTo = null };
        var region = new RegionalArchitecture(Plain(), CreatureCatalog.Default.With([custom]));
        var dwelling = Site(1, BuiltInMapObjects.Dwelling, 10) with { Look = new() { Creature = custom.Id } };
        Assert.Equal(TownIds.Haven, region.Variant(dwelling));
    }

    [Theory]
    [InlineData("academy.gremlin", "academy_gremlin")]
    [InlineData("conflux.wisp", "conflux_wisp")]
    [InlineData("dragon-utopia.haspid", "dragon-utopia_haspid")]
    [InlineData("neutral.wolf", "neutral_wolf")]
    [InlineData("neutral.bandit", "neutral_bandit")]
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
