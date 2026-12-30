using EternalWars.Core.Domain.Presentation;

namespace EternalWars.Core.Tests.Domain;

public class PathRegionsTests
{
    [Fact]
    public void AdjacentChunksCoverBothSidesOfEachStripBoundaryOnce()
    {
        Assert.Equal(16, PathRegions.Tiles(32));
        var paths = PathRegions.FromGround([(0, 0), (1, 0)], 32, 64, 32);
        Assert.Equal([(0, 0), (1, 0), (0, 1), (1, 1), (2, 0), (3, 0), (2, 1), (3, 1)], paths);
    }

    [Theory]
    [InlineData(33, 48, 1)]
    [InlineData(48, 49, 2)]
    [InlineData(49, 49, 4)]
    public void PartialLastChunkIncludesOnlyExistingSquares(int width, int height, int count)
    {
        var paths = PathRegions.FromGround([(1, 1)], 32, width, height);
        Assert.Equal(count, paths.Count);
        Assert.All(paths, p => Assert.True(p.X >= 2 && p.Y >= 2 && p.X * 16 < width && p.Y * 16 < height));
    }

    [Theory]
    [InlineData(8)]
    [InlineData(16)]
    [InlineData(24)]
    public void PreserveTheEditorGridAndChunksThatCannotSplitEvenly(int tiles)
    {
        (int, int)[] chunks = [(2, 1), (4, 0)];
        Assert.Equal(tiles, PathRegions.Tiles(tiles));
        Assert.Same(chunks, PathRegions.FromGround(chunks, tiles, 128, 128));
    }
}
