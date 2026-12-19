using System.Numerics;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;

namespace EternalWars.Core.Tests.Domain;

public class BridgeSitesTests
{
    private static AdventureMap Cross(int x, int y, RoadType road = RoadType.Cobblestone, RiverType river = RiverType.Clear)
    {
        var state = TestWorld.Create("A......", ".......", ".......", ".......", ".......", ".......", "......B");
        TestWorld.Road(state, y, 0, 6, road);
        for (var j = 0; j < 7; j++)
        {
            state.Map.SetRiver(new(x, j), river);
        }

        return state.Map;
    }

    [Theory]
    [InlineData(RoadType.Cobblestone, RiverType.Clear)]
    [InlineData(RoadType.Gravel, RiverType.Icy)]
    [InlineData(RoadType.Cobblestone, RiverType.Muddy)]
    public void TheSameSmallDeckJoinsBothHalfLinks(RoadType kind, RiverType water)
    {
        var tile = new MapPosition(3, 3);
        var map = Cross(3, 3, kind, water);
        var roads = PathCurves.Roads(map, 0).Pieces.Where(p => p.X == 3 && p.Y == 3).ToArray();
        var rivers = PathCurves.Rivers(map, 0).Pieces.Where(p => p.X == 3 && p.Y == 3).ToArray();
        var homes = new HashSet<MapPosition> { new(1, 1) };
        var span = BridgeSites.Fit(map, tile, roads[0], rivers[0], homes);
        Assert.NotNull(span);
        Assert.Equal(span, BridgeSites.Fit(map, tile, roads[1], rivers[1], homes));
        Assert.InRange(span.Value.HalfLength, 0.43f, 0.52f);
        Assert.InRange(Vector2.Distance(span.Value.Centre, new Vector2(3, 3)), 0, 0.4f);
        Assert.True(Math.Abs(span.Value.Along.X) > 0.9f);
    }

    [Fact]
    public void DiagonalRoadsCanSpanAChannelBetweenTwoDryBanks()
    {
        var map = TestWorld.Create("A......", ".......", ".......", ".......", ".......", ".......", "......B").Map;
        var tile = new MapPosition(3, 3);
        for (var i = 0; i < 7; i++)
        {
            map.SetRoad(new(i, i), RoadType.Cobblestone);
            map.SetRiver(new(i, 6 - i), RiverType.Clear);
        }

        Assert.True(BridgeSites.Selected(map, tile));
        map.SetTerrain(new(4, 4), TerrainType.Rock);
        Assert.False(BridgeSites.Selected(map, tile));
        map.SetTerrain(new(4, 4), TerrainType.Grass);
        map.SetRiver(new(4, 2), RiverType.Lava);
        Assert.False(BridgeSites.Selected(map, tile));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SteepSlopesAlongOrAcrossTheRoadStayOpen(bool along)
    {
        var map = Cross(3, 3);
        var tile = new MapPosition(3, 3);
        for (var x = 0; x <= map.Width; x++)
        {
            for (var y = 0; y <= map.Height; y++)
            {
                map.SetCorner(0, x, y, Math.Min(ReliefLimits.WalkableMax, (along ? x : y) * ReliefLimits.StepsPerCell));
            }
        }

        Assert.True(BridgeSites.Selected(map, tile));
        var road = PathCurves.Roads(map, 0).Pieces.First(p => p.X == 3 && p.Y == 3);
        var river = PathCurves.Rivers(map, 0).Pieces.First(p => p.X == 3 && p.Y == 3);
        Assert.Null(BridgeSites.Fit(map, tile, road, river));
    }

    [Fact]
    public void BendsForksEndsAndLavaKeepTheOriginalCrossing()
    {
        var tile = new MapPosition(3, 3);
        var map = Cross(3, 3);
        Assert.True(BridgeSites.Selected(map, tile));
        map.SetRoad(tile.Offset(0, -1), RoadType.Dirt);
        Assert.False(BridgeSites.Selected(map, tile));
        map.SetRoad(tile.Offset(1, 0), RoadType.None);
        Assert.False(BridgeSites.Selected(map, tile));
        map.SetRoad(tile.Offset(0, -1), RoadType.None);
        Assert.False(BridgeSites.Selected(map, tile));
        Assert.False(BridgeSites.Selected(Cross(3, 3, river: RiverType.Lava), tile));
        map.SetRoad(tile.Offset(1, 0), RoadType.Cobblestone);
        map.SetTerrain(tile, TerrainType.Water);
        Assert.False(BridgeSites.Selected(map, tile));
    }

    [Fact]
    public void CloseCrossingsLeaveOnlyOneBridgeAndReevaluateAfterErasingIt()
    {
        var west = new MapPosition(3, 4);
        var east = new MapPosition(6, 4);
        // Keep both roads through the tile, including the eastern bank.
        var wide = TestWorld.Create("A........", ".........", ".........", ".........", ".........", ".........", "........B");
        TestWorld.Road(wide, 4, 0, 8, RoadType.Cobblestone);
        var map = wide.Map;
        for (var j = 0; j < map.Height; j++)
        {
            map.SetRiver(new(3, j), RiverType.Clear);
            map.SetRiver(new(6, j), RiverType.Clear);
        }

        Assert.NotEqual(BridgeSites.Selected(map, west), BridgeSites.Selected(map, east));
        var selected = BridgeSites.Selected(map, west) ? west : east;
        map.SetRiver(selected, RiverType.None);
        Assert.True(BridgeSites.Selected(map, selected == west ? east : west));
    }

    [Fact]
    public void OnlyKnownNearbyHomesOnThisLevelEncourageTimberAndDirtAlwaysFords()
    {
        var tile = new MapPosition(3, 3);
        var map = Cross(3, 3, RoadType.Gravel);
        var homes = new HashSet<MapPosition> { new(1, 1, 1) };
        Assert.False(BridgeSites.Selected(map, tile, homes));
        homes.Add(new(1, 1));
        Assert.True(BridgeSites.Selected(map, tile, homes));
        Assert.False(BridgeSites.Selected(Cross(3, 3, RoadType.Dirt), tile, homes));
        map.SetRoad(tile.Offset(-1, 0), RoadType.Dirt);
        Assert.False(BridgeSites.Selected(map, tile, homes));
        homes.Clear();
        Assert.False(BridgeSites.Settled(tile, homes));
    }

    [Theory]
    [InlineData(RoadType.Dirt, false, 0, 0)]
    [InlineData(RoadType.Dirt, true, 0, 0)]
    [InlineData(RoadType.Gravel, false, 25, 75)]
    [InlineData(RoadType.Gravel, true, 120, 180)]
    [InlineData(RoadType.Cobblestone, false, 95, 155)]
    [InlineData(RoadType.Cobblestone, true, 220, 280)]
    public void SurfaceAndSettlementControlTheShareOfSpans(RoadType kind, bool settled, int min, int max)
    {
        var map = new AdventureMap(122, 122);
        var homes = new HashSet<MapPosition>();
        for (var i = 3; i < 120; i += 6)
        {
            for (var j = 0; j < map.Width; j++)
            {
                map.SetRoad(new(i, j), kind);
                if (settled && j % 6 == 3) homes.Add(new(i + 1, j + 1));
                map.SetRiver(new(j, i), RiverType.Clear);
            }
        }

        var count = 0;
        for (var x = 3; x < 120; x += 6)
        {
            for (var y = 3; y < 120; y += 6)
            {
                if (BridgeSites.Selected(map, new(x, y), homes))
                {
                    count++;
                }
            }
        }

        Assert.InRange(count, min, max);
    }
}
