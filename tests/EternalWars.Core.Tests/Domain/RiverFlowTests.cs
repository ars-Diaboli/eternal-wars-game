using System.Numerics;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;

namespace EternalWars.Core.Tests.Domain;

public class RiverFlowTests
{
    private static AdventureMap Channel()
    {
        var map = TestWorld.Create("A......", ".......", ".......", ".......", ".......", ".......", "......B").Map;
        for (var y = 1; y <= 5; y++)
        {
            map.SetRiver(new(3, y), y == 3 ? RiverType.Muddy : RiverType.Clear);
        }

        return map;
    }

    [Fact]
    public void TheFullCourseReversesOnlyWhenItsOutletChanges()
    {
        var map = Channel();
        var layout = PathCurves.Rivers(map, 0);
        // High southern source, a dip then a ridge in the middle, and a material boundary.
        for (var x = 0; x <= map.Width; x++)
        {
            map.SetCorner(0, x, 6, 24);
            map.SetCorner(0, x, 3, 18);
        }

        var flow = RiverFlow.Trace(map, 0, layout);
        Assert.All(layout.Pieces, piece => Assert.True(flow.Reversed(piece)));
        Assert.True(flow.Heading(new(3, 1)).Y < 0);
        Assert.True(flow.Heading(new(3, 5)).Y < 0);

        map.SetTerrain(new(3, 6), TerrainType.Water);
        var coastal = RiverFlow.Trace(map, 0, layout);
        Assert.All(layout.Pieces, piece => Assert.False(coastal.Reversed(piece)));
        Assert.True(coastal.Heading(new(3, 5)).Y > 0);
    }

    [Theory]
    [InlineData(TerrainType.Highlands)]
    [InlineData(TerrainType.Rock)]
    public void MountainBanksResolveFlatInlandEnds(TerrainType terrain)
    {
        var map = Channel();
        map.SetTerrain(new(3, 6), terrain);
        var layout = PathCurves.Rivers(map, 0);
        var flow = RiverFlow.Trace(map, 0, layout);
        Assert.All(layout.Pieces, p => Assert.True(flow.Reversed(p)));
    }

    [Fact]
    public void TributariesAndTheJunctionFollowOneOutletAcrossABend()
    {
        var map = Channel();
        map.SetRiver(new(2, 3), RiverType.Clear);
        map.SetRiver(new(1, 3), RiverType.Clear);
        map.SetRiver(new(4, 3), RiverType.Clear);
        map.SetRiver(new(5, 4), RiverType.Clear);
        map.SetTerrain(new(0, 3), TerrainType.ShallowWater);
        var layout = PathCurves.Rivers(map, 0);
        var flow = RiverFlow.Trace(map, 0, layout);
        Assert.True(flow.Heading(new(3, 3)).X < -.9f);
        Assert.True(flow.Heading(new(1, 3)).X < -.9f);
        Assert.True(flow.Heading(new(5, 4)).X < 0);
        Assert.True(flow.Heading(new(3, 5)).Y < 0);
        Assert.True(flow.Heading(new(3, 1)).Y > 0);
        for (var i = 0; i < layout.Pieces.Count; i += 2)
        {
            var a = layout.Pieces[i];
            var b = layout.Pieces[i + 1];
            Assert.Equal(flow.Reversed(a), flow.Reversed(b));
            var towards = new Vector2(b.X - a.X, b.Y - a.Y) * (flow.Reversed(a) ? -1 : 1);
            Assert.True(towards.X < 0 || (towards.X == 0 && towards.Y * (a.Y + b.Y - 6) < 0));
        }
    }

    [Fact]
    public void ASideShorePullsTheWholeChannelAcrossSeveralDrawingChunks()
    {
        var map = TestWorld.Create("A" + new string('.', 69), new string('.', 70), new string('.', 69) + "B").Map;
        for (var x = 1; x <= 68; x++)
        {
            map.SetRiver(new(x, 1), RiverType.Clear);
        }

        var layout = PathCurves.Rivers(map, 0);
        var inland = RiverFlow.Trace(map, 0, layout);
        Assert.All(layout.Pieces, p => Assert.False(inland.Reversed(p)));
        map.SetTerrain(new(1, 0), TerrainType.Water);
        var withShore = RiverFlow.Trace(map, 0, layout);
        Assert.All(layout.Pieces, p => Assert.True(withShore.Reversed(p)));
        Assert.Null(RiverReach.Mouth(map, new(1, 1), false));
    }

    [Fact]
    public void LoopsKeepTheirOrderAndDisconnectedRiversDrainIndependently()
    {
        var map = Channel();
        map.SetTerrain(new(3, 0), TerrainType.Water);
        for (var y = 1; y <= 5; y++)
        {
            map.SetRiver(new(0, y), RiverType.Clear);
        }

        foreach (var tile in new MapPosition[] { new(5, 1), new(6, 1), new(6, 2), new(5, 2) })
        {
            map.SetRiver(tile, RiverType.Clear);
        }

        var layout = PathCurves.Rivers(map, 0);
        var flow = RiverFlow.Trace(map, 0, layout);
        Assert.All(layout.Pieces, p => Assert.Equal(p.X == 3, flow.Reversed(p)));
    }
}
