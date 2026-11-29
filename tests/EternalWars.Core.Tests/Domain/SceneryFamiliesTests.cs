using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using Xunit;

namespace EternalWars.Core.Tests.Domain;

/// <summary>Which ground family a piece of scenery is drawn in, and which family stands in for one not drawn (ADR-429).</summary>
public class SceneryFamiliesTests
{
    private static MapObjectDefinition Piece(string id, params string[] rows) => new(id, "Rock", MapObjectKind.Scenery, Footprint.Obstacle(rows));

    [Fact]
    public void EveryGround_HasAFamily_AsThePromptsGroupThem()
    {
        Assert.Equal(SceneryFamilies.Green, SceneryFamilies.Of(TerrainType.ForestFloor));
        Assert.Equal(SceneryFamilies.Cold, SceneryFamilies.Of(TerrainType.Ice));
        Assert.Equal(SceneryFamilies.Dry, SceneryFamilies.Of(TerrainType.Beach));
        Assert.Equal(SceneryFamilies.Wet, SceneryFamilies.Of(TerrainType.ShallowWater));
        Assert.Equal(SceneryFamilies.Dead, SceneryFamilies.Of(TerrainType.CursedLands));
        Assert.Equal(SceneryFamilies.Fire, SceneryFamilies.Of(TerrainType.Lava));
        Assert.Equal(SceneryFamilies.Deep, SceneryFamilies.Of(TerrainType.Subterranean));
        Assert.Equal(SceneryFamilies.Rock, SceneryFamilies.Of(TerrainType.RockyGround));
        Assert.All(Enum.GetValues<TerrainType>(), t => Assert.Contains(SceneryFamilies.Of(t), SceneryFamilies.All));
    }

    [Fact]
    public void APiece_TakesTheFamilyOfMostOfItsBlockedCells_NotItsFreeOnes()
    {
        var map = new AdventureMap(4, 4);
        map.SetTerrain(new MapPosition(1, 0, 0), TerrainType.Snow);
        map.SetTerrain(new MapPosition(1, 1, 0), TerrainType.Snow);
        map.SetTerrain(new MapPosition(0, 1, 0), TerrainType.Lava);
        var crag = Piece("scenery.rock.huge", "BB", ".B");
        Assert.Equal(SceneryFamilies.Cold, SceneryFamilies.Of(map, new MapPosition(0, 0, 0), crag.Footprint));
    }

    [Fact]
    public void APieceHalfOffTheMap_CountsOnlyItsCellsOnIt()
    {
        var map = new AdventureMap(2, 2, fill: TerrainType.Sand);
        Assert.Equal(SceneryFamilies.Dry, SceneryFamilies.Of(map, new MapPosition(1, 1, 0), Footprint.Obstacle(["BB", "BB"])));
    }

    [Fact]
    public void TheOrder_StartsWithTheFamily_ThenItsNearest_AndHoldsEveryFamilyOnce()
    {
        var order = SceneryFamilies.Order(SceneryFamilies.Fire);
        Assert.Equal([SceneryFamilies.Fire, SceneryFamilies.Dry, SceneryFamilies.Rock, SceneryFamilies.Dead], order.Take(4));
        foreach (var family in SceneryFamilies.All)
        {
            Assert.Equal(SceneryFamilies.All.OrderBy(f => f), SceneryFamilies.Order(family).OrderBy(f => f));
        }
    }

    [Fact]
    public void TheModelName_IsTheRowsIdWithItsFamily()
    {
        Assert.Equal("scenery_rock_small_cold", SceneryFamilies.ModelName(Piece("scenery.rock.small", "B"), SceneryFamilies.Cold));
        Assert.Equal("scenery_dead-tree_pair_wet", SceneryFamilies.ModelName(Piece("scenery.dead-tree.pair", "BB"), SceneryFamilies.Wet));
    }
}
