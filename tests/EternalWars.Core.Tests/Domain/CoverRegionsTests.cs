using System.Numerics;
using EternalWars.Core.Domain.Presentation;

namespace EternalWars.Core.Tests.Domain;

public class CoverRegionsTests
{
    private static Matrix4x4 Piece(float x, float y, float z, float shade) =>
        Matrix4x4.Identity with { M14 = x, M24 = y, M34 = z, M41 = shade };

    [Fact]
    public void MidpointsKeepCompleteRecordsAndTheHeightOfTheParentChunk()
    {
        var regions = new CoverRegions();
        var a = Piece(15.4f, 0, 0, 1);
        var b = Piece(23.5f, 3, 0, 2);
        var c = Piece(23.49f, 1, 7.5f, 3);
        var d = Piece(32, 0, 16, 4);
        var e = Piece(16, 0, 7.49f, 5);
        Assert.True(regions.Partition([a, b, c, d, e], 1, 0, 1));
        Assert.Equal([a, e], regions.Group(0).ToArray());
        Assert.Equal([b], regions.Group(1).ToArray());
        Assert.Equal([c], regions.Group(2).ToArray());
        Assert.Equal([d], regions.Group(3).ToArray());
        Assert.Equal(3f, regions.Highest);
    }

    [Fact]
    public void RebuildClearsVacatedGroupsAndSharesAnUnsplitDraw()
    {
        var regions = new CoverRegions();
        var a = Piece(0, -2, 0, 1);
        var b = Piece(8, 3, 8, 2);
        Assert.True(regions.Partition([a, b], 0, 0, 1));
        var single = Enumerable.Repeat(a, 12).ToArray();
        Assert.False(regions.Partition(single, 0, 0, 1));
        Assert.Equal(single, regions.Group(0).ToArray());
        Assert.True(regions.Group(3).IsEmpty);
        Assert.Equal(-2f, regions.Highest);
        Assert.False(regions.Partition([], 0, 0, 1));
        Assert.True(regions.Group(0).IsEmpty);
    }
}
