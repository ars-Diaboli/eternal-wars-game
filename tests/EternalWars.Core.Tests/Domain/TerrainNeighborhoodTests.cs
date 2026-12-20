using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Presentation;

namespace EternalWars.Core.Tests.Domain;

public class TerrainNeighborhoodTests
{
    [Fact]
    public void PaintedTexelsMatchFreshBakeIncludingGhostChannelAndAllWaterBits()
    {
        const int width = 5, height = 4;
        var tiles = Enumerable.Repeat(TerrainType.Grass, width * height).ToArray();
        var pixels = TerrainNeighborhood.Build(tiles, width, height);
        var kinds = Enum.GetValues<TerrainType>();
        Assert.All(kinds, kind => Assert.InRange((int)kind, 0, 31));
        for (var i = 0; i < tiles.Length; i++)
        {
            tiles[i] = i % 3 == 0 ? TerrainType.Water : i % 3 == 1 ? TerrainType.ShallowWater : kinds[i % kinds.Length];
            TerrainNeighborhood.Refresh(pixels, tiles, width, height, i % width, i / width);
            Assert.Equal(TerrainNeighborhood.Build(tiles, width, height), pixels);
        }

        TerrainType At(int x, int y) => tiles[Math.Clamp(y, 0, height - 1) * width + Math.Clamp(x, 0, width - 1)];
        for (var y = 0; y < height; y++)
        for (var x = 0; x < width; x++)
        {
            var p = (y * width + x) * 4;
            Assert.Equal((byte)At(x, y), pixels[p]);
            Assert.Equal((byte)At(x, y), TerrainNeighborhood.TerrainId(pixels, y * width + x));
            Assert.Equal((int)At(x + 1, y), pixels[p + 1] & 31);
            Assert.Equal((int)At(x, y + 1), pixels[p + 2] & 31);
            Assert.Equal((int)At(x + 1, y + 1), pixels[p + 3] & 31);
            for (var j = -1; j <= 1; j++)
            for (var i = -1; i <= 1; i++)
                Assert.Equal(At(x + i, y + j) is TerrainType.Water or TerrainType.ShallowWater,
                    (pixels[p + 2 + j] & (32 << (i + 1))) != 0);
        }

        Array.Fill(tiles, TerrainType.Sand);
        for (var i = 0; i < tiles.Length; i++)
            TerrainNeighborhood.Refresh(pixels, tiles, width, height, i % width, i / width);
        Assert.All(pixels, value => Assert.Equal((byte)TerrainType.Sand, value));
    }

    [Fact]
    public void AllSmallShorelinesAndApronsHaveExactCoverageWithoutOverlap()
    {
        var water = new bool[9];
        var rectangles = new List<WaterRectangle>();
        for (var bits = 0; bits < 512; bits++)
        {
            for (var i = 0; i < 9; i++) water[i] = (bits & (1 << i)) != 0;
            rectangles.Clear();
            WaterRectangle.Append(rectangles, water, 3, 3, -1, -1, 4, 4);
            var visits = new int[25];
            foreach (var rect in rectangles)
            for (var y = rect.Top; y < rect.Bottom; y++)
            for (var x = rect.Left; x < rect.Right; x++)
                visits[(y + 1) * 5 + x + 1]++;

            for (var y = -1; y <= 3; y++)
            for (var x = -1; x <= 3; x++)
            {
                var wet = false;
                for (var i = 0; i < 9; i++)
                    wet |= water[i] && Math.Abs(i % 3 - Math.Clamp(x, 0, 2)) <= 1
                        && Math.Abs(i / 3 - Math.Clamp(y, 0, 2)) <= 1;
                Assert.Equal(wet ? 1 : 0, visits[(y + 1) * 5 + x + 1]);
            }
        }
        Assert.Equal(new WaterRectangle(-1, -1, 4, 4), Assert.Single(rectangles));
    }

    [Fact]
    public void APoolCrossesChunkBoundariesAndDrainingRemovesBothSheets()
    {
        var water = new bool[65 * 3];
        var rectangles = new List<WaterRectangle>();
        void Build()
        {
            rectangles.Clear();
            for (var x = 0; x < 65; x += 32)
                WaterRectangle.Append(rectangles, water, 65, 3, x, 0, Math.Min(x + 32, 65), 3);
        }

        water[65 + 31] = true;
        Build();
        Assert.Equal([new WaterRectangle(30, 0, 32, 3), new WaterRectangle(32, 0, 33, 3)], rectangles);
        water[65 + 31] = false;
        Build();
        Assert.Empty(rectangles);
    }
}
