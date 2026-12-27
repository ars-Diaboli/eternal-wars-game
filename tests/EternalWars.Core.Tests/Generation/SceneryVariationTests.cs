using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Generation;

namespace EternalWars.Core.Tests.Generation;

public class SceneryVariationTests
{
    private static MapObjectDefinition Piece(string name) => MapObjectCatalog.Default.Get("scenery." + name);

    [Fact]
    public void OnlyNearbyRepeatsOnTheSameLevelChange()
    {
        var map = new AdventureMap(16, 8, 2);
        var trees = Piece("tree.pair");
        var coppice = Piece("thicket.authored-woodlot-coppice");
        var variety = new SceneryVariation(map, [trees, coppice], 1);

        Assert.Same(trees, variety.Choose(trees, new(1, 1)));
        Assert.Same(trees, variety.Choose(trees, new(4, 4, 1)));
        Assert.Same(coppice, variety.Choose(trees, new(4, 4)));
        Assert.Same(trees, variety.Choose(trees, new(8, 4)));
        // There is no third look available, so keep the drawn piece.
        Assert.Same(trees, variety.Choose(trees, new(6, 4)));
    }

    [Fact]
    public void TheBrambleBarrierInFrontOfTreasureStaysLow()
    {
        var map = new AdventureMap(12, 4, fill: TerrainType.Dirt);
        var hedge = Piece("thicket.bramble-wall");
        var shrub = Piece("bush.small");
        var pine = Piece("tree.pine-1");
        var variety = new SceneryVariation(map, [pine, hedge, shrub], 2);
        variety.Keep(hedge, new(1, 1));
        Assert.Same(shrub, variety.Choose(hedge, new(2, 1)));
        Assert.Same(hedge, variety.Choose(hedge, new(3, 1)));
        Assert.Same(shrub, variety.Choose(shrub, new(4, 1)));
    }

    [Fact]
    public void EveryCellMustFitAndEqualAreaIsNotEnough()
    {
        var map = new AdventureMap(12, 8);
        var trees = Piece("tree.pair");
        var coppice = Piece("thicket.authored-woodlot-coppice");
        var vertical = coppice with { Id = "scenery.thicket.vertical", Footprint = Footprint.Obstacle(["B", "B"]) };
        var variety = new SceneryVariation(map, [trees, coppice, vertical], 7);
        map.SetTerrain(new(5, 1), TerrainType.Snow);
        variety.Keep(trees, new(1, 1));

        Assert.Same(trees, variety.Choose(trees, new(4, 1)));
        Assert.Same(coppice, variety.Choose(trees, new(7, 1)));
    }

    [Fact]
    public void ARegionalAccentNeedsItsHomeTerrainEvenAcrossATurnedMirror()
    {
        var map = new AdventureMap(15, 8, fill: TerrainType.Ice);
        var ridge = Piece("tor.blue-fissure");
        var crack = Piece("outcrop.authored-regional-ice-lead");
        var variety = new SceneryVariation(map, [crack, ridge], 2);
        var source = new Scenery(default, ridge, new(3, 0));
        variety.Keep(ridge, new(0, 0));
        Assert.Same(crack, variety.Choose(ridge, source.Position));
        Assert.Same(crack, variety.Image(source, ridge, new(7, 0), [new(7, 0), new(7, 1)]));

        map.SetTerrain(new(10, 1), TerrainType.Snow);
        Assert.Same(ridge, variety.Image(source, ridge, new(10, 0), [new(10, 0), new(10, 1)]));
        map.SetTerrain(new(14, 0), TerrainType.Snow);
        variety.Keep(ridge, new(11, 0));
        Assert.Same(ridge, variety.Choose(ridge, new(13, 0)));
    }

    [Theory]
    [InlineData("lake.medium")]
    [InlineData("relic.authored-regional-moot-avenue")]
    [InlineData("hamlet.faction-haven")]
    [InlineData("farmyard.harvest-wheat")]
    [InlineData("skeleton.elder-dragon")]
    [InlineData("forest.medium")]
    public void FixedScenesWaterAndLandmarksDoNotJoinTheChoice(string name)
    {
        var original = Piece(name);
        var map = new AdventureMap(16, 16, fill: original.Terrains[0]);
        var alternative = original with { Id = original.Id + "-second" };
        var variety = new SceneryVariation(map, [original, alternative], 5);
        variety.Keep(original, new(0, 0));
        Assert.Same(original, variety.Choose(original, new(3, 3)));
    }

    [Fact]
    public void CatalogueOrderDoesNotChangeTheSequenceOrAllowConsecutiveDuplicates()
    {
        var map = new AdventureMap(20, 2);
        var rock = Piece("rock.small");
        MapObjectDefinition[] pool = [rock, Piece("outcrop.moss-twins"), Piece("outcrop.fern-ledge"), Piece("outcrop.lichen-wall")];
        string[] Run(IEnumerable<MapObjectDefinition> rows)
        {
            var choice = new SceneryVariation(map, rows, 17);
            return [.. Enumerable.Range(0, 10).Select(i => choice.Choose(rock, new(2 * i, 0)).Id)];
        }

        var first = Run(pool);
        Assert.Equal(first, Run(pool.Reverse()));
        Assert.All(first.Zip(first.Skip(1)), pair => Assert.NotEqual(pair.First, pair.Second));
    }
}
