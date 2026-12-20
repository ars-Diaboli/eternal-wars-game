using EternalWars.Core.Domain.Presentation;

namespace EternalWars.Core.Tests.Domain;

public class CoverLayersTests
{
    [Theory]
    [InlineData(0, 0, "100000")]
    [InlineData(1, 1, "110110")]
    [InlineData(2, 2, "110110")]
    [InlineData(3, 0, "011000")]
    [InlineData(5, 3, "000001")]
    public void IncludeSharedBordersAndClipOuterEdges(int x, int y, string expected)
    {
        var dirty = new bool[6];
        CoverLayers.Mark(dirty, 3, 2, x, y, 16);
        Assert.Equal(expected.Select(value => value == '1'), dirty);
    }

    [Fact]
    public void DisjointEditsLeaveTheMiddleLayerAlone()
    {
        var dirty = new bool[3];
        CoverLayers.Mark(dirty, 3, 1, 0, 0, 16);
        CoverLayers.Mark(dirty, 3, 1, 5, 0, 16);
        Assert.Equal([true, false, true], dirty);
    }
}
