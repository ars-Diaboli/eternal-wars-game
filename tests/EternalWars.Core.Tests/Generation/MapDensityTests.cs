using EternalWars.Core.Domain.Analysis;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Generation;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Generation;

/// <summary>The density measures of a map per zone (<see cref="MapDensity"/>), on a hand-made map with known counts and on generated maps.</summary>
public sealed class MapDensityTests
{
    /// <summary>West is columns 0–4 (the rock wall in column 4 too), east columns 5–9.</summary>
    private static readonly ZoneMap Halves = new(["west", "east"], p => p.X < 5 ? 0 : 1, "test");

    /// <summary>
    /// West: a pair of trees on (0, 0)–(1, 0), a rock on (0, 3), a chest on (2, 1), a monster on (3, 2), a road on (1, 3)–(3, 3).
    /// East: an obelisk on (7, 0) (its visit tile (7, 1)) and a gold pile on (9, 3). The wall keeps each half's walks to itself.
    /// </summary>
    private static GameState TwoHalves()
    {
        var state = Create(
            "....#.....",
            "....#.....",
            "....#.....",
            "....#.....");
        Add<Scenery>(state, "scenery.tree.pair", 0, 0);
        Add<Scenery>(state, "scenery.rock.small", 0, 3);
        Add<TreasureChest>(state, BuiltInMapObjects.TreasureChest, 2, 1);
        Add<MonsterGuard>(state, BuiltInMapObjects.Monster, 3, 2);
        Road(state, 3, 1, 3);
        Add<Obelisk>(state, BuiltInMapObjects.Obelisk, 7, 0);
        Add<ResourcePile>(state, BuiltInMapObjects.PileId(ResourceType.Gold), 9, 3);
        return state;
    }

    [Fact]
    public void EachZone_CountsItsTiles_TheGroundSceneryMayFill_AndWhatStandsThere()
    {
        var zones = MapDensity.Measure(TwoHalves(), Halves);

        // West: 20 tiles, 4 of them wall; the chest, the monster and three road tiles taken, so 11 fillable, 3 of them under the two pieces.
        Assert.Equal(new ZoneDensity("west", 20, 11, 3, 2, 1, 0, 1, 13, 20), zones[0]);
        Assert.Equal(20.0 / 13, zones[0].MeanWalk);

        // East: 20 tiles of open ground; the obelisk's two cells and the pile taken. The obelisk is no counted object.
        Assert.Equal(new ZoneDensity("east", 20, 17, 0, 0, 1, 1, 0, 19, 56), zones[1]);
        Assert.Equal(3 * 100.0 / 11, zones[0].SceneryShare, 6);
        Assert.Equal(55, zones[0].FillableShare, 6);
        Assert.Equal(5, zones[0].ObjectsPer100, 6);
        Assert.Equal(5, zones[0].GuardsPer100, 6);
    }

    [Fact]
    public void TheMeanWalk_IsToTheNearestCountedObject_AroundBlockedCells()
    {
        var state = Create(
            "....#.....",
            "....#.....",
            "....#.....",
            "....#.....");
        Add<Obelisk>(state, BuiltInMapObjects.Obelisk, 7, 0);
        Add<Scenery>(state, "scenery.tree.pair", 0, 0);

        var zones = MapDensity.Measure(state, Halves);

        Assert.All(zones, z => Assert.Null(z.MeanWalk)); // an obelisk is not walked to; no object, no walk
        Assert.All(zones, z => Assert.Equal(0, z.Walkable));
        Assert.Equal(1, zones[1].Obelisks);
        Assert.Equal(new ZoneDensity(MapDensity.MapName, 40, 34, 2, 1, 0, 1, 0, 0, 0), MapDensity.Total(zones));
    }

    [Fact]
    public void TheTotal_AddsTheZonesUp_AndAveragesTheWalkOverEveryWalkableTile()
    {
        var total = MapDensity.Total(MapDensity.Measure(TwoHalves(), Halves));

        Assert.Equal(new ZoneDensity(MapDensity.MapName, 40, 28, 3, 2, 2, 1, 1, 32, 76), total);
        Assert.Equal(76.0 / 32, total.MeanWalk);
    }

    [Fact]
    public void TheSpread_IsPerZone_OverTheMaps()
    {
        var one = MapDensity.Measure(TwoHalves(), Halves);
        var bare = MapDensity.Measure(Create("....#.....", "....#.....", "....#.....", "....#....."), Halves);

        var spread = MapDensity.Spread([one, bare]);

        Assert.Equal(["west", "east"], spread.Select(z => z.Zone));
        Assert.Equal(2, spread[0].Maps);
        Assert.Equal(new Spread(0, 1, 2), spread[0].SceneryPieces);
        Assert.Equal(new Spread(0, 0.5, 1), spread[1].Obelisks);
        Assert.Equal(new Spread(20.0 / 13, 20.0 / 13, 20.0 / 13), spread[0].MeanWalk); // the bare map reaches no object
        Assert.Equal(1, spread[0].WalkMaps);
    }

    [Fact]
    public void TheWholeMap_IsSpreadOnItsOwn_EvenBesideAZoneCalledMap()
    {
        var zones = MapDensity.Measure(TwoHalves(), Halves with { Names = ["west", MapDensity.MapName] });

        var spread = MapDensity.SpreadAndTotal([zones, zones]);

        Assert.Equal(["west", MapDensity.MapName, MapDensity.MapName], spread.Select(z => z.Zone));
        Assert.Equal([2, 2, 2], spread.Select(z => z.Maps));
        Assert.Equal(20, spread[1].Tiles.Mean); // the zone
        Assert.Equal(40, spread[2].Tiles.Mean); // the whole map
        Assert.Empty(MapDensity.SpreadAndTotal([]));
    }

    [Fact]
    public void AGeneratedMap_IsMeasuredByItsLayout()
    {
        var map = MapGenerator.Generate(TemplateEditorSession.Blank(), 72, 7);

        var zones = MapDensity.Measure(map);

        Assert.Equal(map.Layout.ZoneIds, zones.Select(z => z.Zone));
        Assert.Equal(Enumerable.Range(0, zones.Count).Select(map.Layout.Area), zones.Select(z => z.Tiles));
        var total = MapDensity.Total(zones);
        Assert.Equal(72 * 72, total.Tiles);
        Assert.Equal(map.Objects.Count(o => o.Kind == MapObjectKind.Scenery), total.SceneryPieces);
        Assert.Equal(map.Objects.Count(o => o.Kind == MapObjectKind.Monster), total.Guards);
        Assert.Equal(map.Objects.Count(o => o.Kind is not (MapObjectKind.Scenery or MapObjectKind.Monster or MapObjectKind.Obelisk)), total.Objects);
        Assert.All(zones, z => Assert.InRange(z.SceneryTiles, 0, z.Fillable));
        Assert.All(zones, z => Assert.NotNull(z.MeanWalk));
    }

    [Fact]
    public void ABatch_MeasuresEveryMap_AndSpreadsEachZoneAndTheWholeMap()
    {
        var template = TemplateEditorSession.Blank();
        var maps = new[] { TemplateBatch.Check(template, 72, 7), TemplateBatch.Check(template, 72, 8) };

        Assert.All(maps, m => Assert.Equal(MapDensity.Measure(m.Map.Generation.Map), m.Density));
        var summary = TemplateBatch.Summarize(maps);
        Assert.Equal([.. template.Zones.Select(z => z.Id), MapDensity.MapName], summary.Density.Select(z => z.Zone));
        Assert.Equal(72 * 72, summary.Density[^1].Tiles.Mean);
        Assert.Equal(maps.Average(m => MapDensity.Total(m.Density).ObjectsPer100), summary.Density[^1].ObjectsPer100.Mean, 6);
    }
}
