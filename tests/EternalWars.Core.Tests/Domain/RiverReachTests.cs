using System.Numerics;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;

namespace EternalWars.Core.Tests.Domain;

public class RiverReachTests
{
    private static AdventureMap Map()
    {
        var map = TestWorld.Create("A......", ".......", ".......", ".......", ".......", ".......", "......B").Map;
        for (var y = 0; y <= map.Height; y++)
        {
            for (var x = 0; x <= map.Width; x++)
            {
                map.SetCorner(0, x, y, 8);
            }
        }

        map.SetRiver(new(3, 2), RiverType.Clear);
        map.SetRiver(new(3, 3), RiverType.Clear);
        return map;
    }

    private static RiverReach OnlyLink(AdventureMap map)
    {
        var pieces = PathCurves.Rivers(map, 0).Pieces;
        Assert.Equal(2, pieces.Count);
        return RiverReach.Between(0, pieces[0], pieces[1]);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheCurrentAndFallFollowTheHigherBankInEitherDrawingDirection(bool highNorth)
    {
        var map = Map();
        var link = OnlyLink(map);
        Assert.Equal(0f, link.Whitewater(link.Descent(map)));
        Assert.Null(link.Cascade(map, true));
        for (var x = 0; x <= map.Width; x++)
        {
            map.SetCorner(0, x, highNorth ? 2 : 4, 28);
        }

        var drop = Assert.IsType<RiverDrop>(link.Cascade(map, true));
        Assert.False(drop.Coastal);
        Assert.True(drop.Falling);
        Assert.Equal(highNorth, link.Descent(map) > 0);
        Assert.Equal(highNorth ? link.Start : link.End, drop.Head);
        Assert.Equal(1f, link.Whitewater(link.Descent(map)));
        Assert.True(drop.High > drop.Low);
        Assert.Equal(RiverType.Clear, map.GetRiver(link.A));
    }

    [Fact]
    public void KeepFordsOpenAndAvoidAFallAtAMaterialBoundary()
    {
        var map = Map();
        var link = OnlyLink(map);
        for (var x = 0; x <= map.Width; x++)
        {
            map.SetCorner(0, x, 2, 28);
        }

        map.SetRoad(link.B, RoadType.Dirt);
        Assert.Null(link.Cascade(map, true));
        Assert.NotNull(link.Cascade(map, false));
        map.SetRiver(link.A, RiverType.Icy);
        Assert.Null(link.Cascade(map, false));
        map.SetRiver(link.B, RiverType.Icy);
        Assert.NotNull(link.Cascade(map, false));
        map.SetRiver(link.A, RiverType.Lava);
        map.SetRiver(link.B, RiverType.Lava);
        Assert.Null(link.Cascade(map, false));
    }

    [Theory]
    [InlineData(TerrainType.Water)]
    [InlineData(TerrainType.ShallowWater)]
    public void AnOutletSpansJustTheLastBankAndDoesNotPaintAnotherRiverTile(TerrainType sea)
    {
        var map = Map();
        var mouth = new MapPosition(3, 3);
        var water = new MapPosition(3, 4);
        map.SetTerrain(water, sea);
        var drop = Assert.IsType<RiverDrop>(RiverReach.Mouth(map, mouth, true));
        Assert.True(drop.Coastal);
        Assert.Equal(new Vector2(3, 3), drop.Head);
        Assert.Equal(new Vector2(3, 4), drop.Foot);
        Assert.Equal(0f, drop.Low);
        Assert.Equal(RiverType.None, map.GetRiver(water));
        map.SetRoad(mouth, RoadType.Gravel);
        Assert.Null(RiverReach.Mouth(map, mouth, true));
        Assert.NotNull(RiverReach.Mouth(map, mouth, false));
        map.SetRiver(mouth, RiverType.Lava);
        Assert.Null(RiverReach.Mouth(map, mouth, false));
    }

    [Fact]
    public void ABeachGetsALowOutletInsteadOfAFallingSheet()
    {
        var map = Map();
        map.SetTerrain(new(3, 4), TerrainType.Water);
        for (var y = 0; y <= map.Height; y++)
        {
            for (var x = 0; x <= map.Width; x++)
            {
                map.SetCorner(0, x, y, 0);
            }
        }

        var outlet = Assert.IsType<RiverDrop>(RiverReach.Mouth(map, new(3, 3), true));
        Assert.False(outlet.Falling);
    }

    [Fact]
    public void APoolOrForkDoesNotDrillThroughAnAdjacentHeadland()
    {
        var map = Map();
        var p = new MapPosition(3, 3);
        map.SetTerrain(new(4, 4), TerrainType.Water);
        Assert.Null(RiverReach.Mouth(map, p, true));
        map.SetTerrain(new(3, 4), TerrainType.Water);
        map.SetRiver(new(2, 3), RiverType.Clear);
        Assert.Null(RiverReach.Mouth(map, p, true));
        map.SetRiver(new(2, 3), RiverType.None);
        map.SetRiver(new(3, 2), RiverType.None);
        Assert.Null(RiverReach.Mouth(map, p, true));
    }

    [Fact]
    public void TributariesWidenTheChannelMoreThanABend()
    {
        var map = Map();
        var p = new MapPosition(3, 3);
        float Width() => RiverReach.Widening(PathLinks.Rivers(map, p));
        Assert.Equal(0f, Width());
        map.SetRiver(new(3, 4), RiverType.Clear);
        Assert.Equal(0f, Width());
        map.SetRiver(new(3, 4), RiverType.None);
        map.SetRiver(new(2, 3), RiverType.Clear);
        var bend = Width();
        Assert.True(bend > 0);
        map.SetRiver(new(3, 4), RiverType.Clear);
        Assert.True(Width() > bend);
    }
}
