using System.Numerics;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;

namespace EternalWars.Core.Tests.Domain;

public class RoadsideSitesTests
{
    private static AdventureMap Road()
    {
        var state = TestWorld.Create("A..........", "...........", "...........", "...........", "...........", "...........", "..........B");
        TestWorld.Road(state, 4, 0, 10, RoadType.Gravel);
        return state.Map;
    }

    [Fact]
    public void ForksUseActualExitsAndSuppressNearbyMilestonesUntilErased()
    {
        var map = Road();
        var stone = new MapPosition(5, 4);
        var fork = new MapPosition(7, 4);
        Assert.True(PathLinks.IsStraight(RoadsideSites.MarkedLinks(map, stone, true)));
        map.SetRoad(fork.Offset(0, -1), RoadType.Dirt);
        Assert.Equal((1 << 0) | (1 << 2) | (1 << 6), RoadsideSites.MarkedLinks(map, fork, true));
        Assert.Equal(0, RoadsideSites.MarkedLinks(map, stone, true));
        map.SetRoad(fork.Offset(0, -1), RoadType.None);
        Assert.Equal(0, RoadsideSites.MarkedLinks(map, fork, true));
        Assert.True(PathLinks.IsStraight(RoadsideSites.MarkedLinks(map, stone, true)));
    }

    [Fact]
    public void WaterAndRockStayClearAndHidingRiversRestoresTheMarker()
    {
        var map = Road();
        var tile = new MapPosition(5, 4);
        map.SetRiver(tile, RiverType.Clear);
        Assert.Equal(0, RoadsideSites.MarkedLinks(map, tile, true));
        Assert.NotEqual(0, RoadsideSites.MarkedLinks(map, tile, false));
        map.SetRiver(tile, RiverType.None);
        map.SetTerrain(tile, TerrainType.ShallowWater);
        Assert.Equal(0, RoadsideSites.MarkedLinks(map, tile, true));
        map.SetTerrain(tile, TerrainType.Rock);
        Assert.Equal(0, RoadsideSites.MarkedLinks(map, tile, true));
    }

    [Fact]
    public void TheOutsideOfASwitchbackCanCarryStoneButTheInsideStaysClear()
    {
        var map = Road();
        var turn = new MapPosition(10, 4);
        map.SetRoad(turn.Offset(0, 1), RoadType.Gravel);
        map.SetRoad(turn.Offset(0, 2), RoadType.Gravel);
        map.SetRoad(turn.Offset(-1, 2), RoadType.Gravel);
        map.SetCorner(0, 11, 4, 12);
        map.SetCorner(0, 10, 4, 8);
        map.SetCorner(0, 11, 5, 8);
        map.SetCorner(0, 10, 5, 4);
        Assert.Equal(Vector2.Normalize(new Vector2(1, -1)), RoadsideSites.RetainingSide(map, turn, true));

        map.SetCorner(0, 11, 4, 4);
        map.SetCorner(0, 10, 5, 12);
        Assert.Equal(Vector2.Zero, RoadsideSites.RetainingSide(map, turn, true));
    }

    [Theory]
    [InlineData(0, 4, 1)]
    [InlineData(0, -4, -1)]
    [InlineData(4, 0, 0)]
    [InlineData(0, 1, 0)]
    public void RetainingCoursesFollowOnlyTheUphillSideOfSteepCuts(int east, int south, int expected)
    {
        var map = Road();
        var tile = new MapPosition(5, 4);
        for (var y = 0; y <= 1; y++)
        {
            for (var x = 0; x <= 1; x++)
            {
                map.SetCorner(0, tile.X + x, tile.Y + y, 10 + (x * east) + (y * south));
            }
        }

        Assert.Equal(new Vector2(0, expected), RoadsideSites.RetainingSide(map, tile, true));
        map.SetRiver(tile, RiverType.Muddy);
        Assert.Equal(Vector2.Zero, RoadsideSites.RetainingSide(map, tile, true));
        map.SetRoad(tile.Offset(0, 1), RoadType.Dirt);
        Assert.Equal(Vector2.Zero, RoadsideSites.RetainingSide(map, tile, false));
    }
}
