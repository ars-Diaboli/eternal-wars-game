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
    public void RepeatedIceUsesEachFittingDetailBeforeRepeatingAndIgnoresCatalogueOrder()
    {
        var map = new AdventureMap(12, 4, 2, fill: TerrainType.Ice);
        var quartz = Piece("outcrop.milky-quartz");
        MapObjectDefinition[] pool = [quartz, Piece("outcrop.authored-wild-ice-table"), Piece("outcrop.authored-wild-ice-fault")];
        string[] Run(IEnumerable<MapObjectDefinition> rows)
        {
            var variety = new SceneryVariation(map, rows, 17);
            variety.Keep(quartz, new(1, 0, 1));
            Assert.Same(quartz, variety.Choose(quartz, new(2, 0)));
            var picks = new[] { variety.Choose(quartz, new(3, 1)), variety.Choose(quartz, new(4, 1)) };
            Assert.Equal(3, picks.Append(quartz).Distinct().Count());
            Assert.Same(quartz, variety.Choose(quartz, new(8, 1)));
            return [.. picks.Select(p => p.Id)];
        }

        Assert.Equal(Run(pool), Run(pool.Reverse()));
    }

    [Fact]
    public void TheFaultKeepsBothOpenCornersAndChecksOnlyTheOccupiedCellsOfItsImage()
    {
        var map = new AdventureMap(16, 8, fill: TerrainType.Subterranean);
        var diagonal = Piece("fissure.down");
        var gap = Piece("fissure.authored-wild-rift-sink");
        var across = Piece("fissure.authored-wild-rift-wash");
        var variety = new SceneryVariation(map, [diagonal, across, gap], 7);
        var source = new Scenery(default, diagonal, new(3, 0));
        map.SetTerrain(new(4, 0), TerrainType.Grass);
        variety.Keep(diagonal, new(0, 0));
        Assert.Same(gap, variety.Choose(diagonal, source.Position));
        Assert.Same(gap, variety.Image(source, diagonal, new(7, 0), [new(8, 0), new(7, 1)]));
        map.SetTerrain(new(10, 1), TerrainType.Lava);
        Assert.Same(diagonal, variety.Image(source, diagonal, new(10, 0), [new(11, 0), new(10, 1)]));
    }

    [Fact]
    public void RepeatedTerrainSubstitutesUseTheTransformedCellsAndStayOnTheirGround()
    {
        var map = new AdventureMap(16, 8, fill: TerrainType.Lava);
        var original = Piece("fissure.long");
        var cleft = Piece("fissure.authored-wild-rift-cleft");
        var variety = new SceneryVariation(map, [original, cleft], 5);
        var source = new Scenery(default, Piece("wall.h3"), new(1, 0));
        variety.Keep(original, new(4, 0));
        map.SetTerrain(new(8, 0), TerrainType.Grass);
        Assert.Same(cleft, variety.Image(source, original, new(7, 0), [new(7, 0), new(7, 1), new(7, 2)]));
        variety.Keep(original, new(11, 0));
        map.SetTerrain(new(14, 2), TerrainType.Wasteland);
        Assert.Same(original, variety.Image(source, original, new(14, 0), [new(14, 0), new(14, 1), new(14, 2)]));
    }

    [Fact]
    public void PineRowsShareOneStandButTheAdjacentBrambleNeverGrowsACanopy()
    {
        var map = new AdventureMap(8, 4);
        var pine = Piece("tree.pine-1");
        var other = Piece("tree.pine-3");
        var spruce = Piece("treeline.authored-wild-pine-black");
        var bramble = Piece("thicket.bramble-wall");
        var fern = Piece("thicket.authored-wild-under-fern");
        var variety = new SceneryVariation(map, [pine, other, spruce, bramble, fern], 1);
        variety.Keep(pine, new(1, 1));
        Assert.Same(spruce, variety.Choose(other, new(2, 1)));
        variety.Keep(bramble, new(1, 2));
        Assert.Same(fern, variety.Choose(bramble, new(2, 2)));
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
