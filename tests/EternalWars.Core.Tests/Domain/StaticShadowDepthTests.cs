using System.Numerics;
using System.Runtime.InteropServices;
using EternalWars.Core.Domain.Presentation;

namespace EternalWars.Core.Tests.Domain;

public class StaticShadowDepthTests
{
    [Theory]
    [InlineData(14856, 3, true)]
    [InlineData(19884, 2, false)]
    [InlineData(12000, 3, false)]
    [InlineData(12000, 4, true)]
    [InlineData(3500, 32, false)]
    [InlineData(15000, 33, false)]
    public void AutomaticCacheRequiresRepeatedExpensiveCasters(int triangles, int copies, bool eligible) =>
        Assert.Equal(eligible, ShadowTileGrid.WorthCaching(triangles, copies));

    [Fact]
    public void TranslatedCopiesShareOneDepthRowButStillRequireRepeatedGeometry()
    {
        const int row = 3 * 512 * 512 * 2;
        Assert.Equal(row, ShadowTileGrid.Fit(3, 32, 4, row, 1)!.Value.Bytes);
        Assert.Null(ShadowTileGrid.Fit(3, 32, 4, row, 2));
        Assert.Null(ShadowTileGrid.Fit(3, 1, 4, row, 1));
        Assert.Null(ShadowTileGrid.Fit(3, 2, 4, row, 0));
        Assert.Null(ShadowTileGrid.Fit(3, 2, 4, row * 3, 3));
    }

    [Fact]
    public void OddAndEvenBatchesGiveEveryLevelAnExclusiveTileWithinBudget()
    {
        const int budget = 64 * 1024 * 1024;
        for (var copies = 2; copies <= 32; copies++)
        {
            var grid = ShadowTileGrid.Fit(4, copies, 3f, budget)!.Value;
            Assert.Equal(512, grid.Side);
            Assert.True(grid.Width * grid.Side <= 8192 && grid.Height * grid.Side <= 8192);
            var used = new HashSet<(int, int)>();
            for (var row = 0; row < copies; row++)
            for (var column = 0; column < grid.Columns; column++)
            {
                var x = grid.X(column, row);
                var y = grid.Y(row);
                Assert.InRange(x, 0, grid.Width - 1);
                Assert.InRange(y, 0, grid.Height - 1);
                Assert.True(used.Add((x, y)));
            }
            Assert.Null(ShadowTileGrid.Fit(4, copies, 3f, grid.Bytes - 1));
        }
        Assert.Equal(256, ShadowTileGrid.Fit(2, 8, 2f, budget)!.Value.Side);
        Assert.Null(ShadowTileGrid.Fit(2, 8, 8.1f, budget));
        Assert.Null(ShadowTileGrid.Fit(2, 33, 1f, budget));
    }

    [Fact]
    public void ClosestDepthWinsAtEachTexelInEitherOrderAndWinding()
    {
        var atlas = new StaticShadowDepth(2, 1, 256);
        Vector3[] points = [new(0, 0, 1), new(1, 0, 3), new(0, 1, 1), new(0, 0, 2), new(1, 0, 2), new(0, 1, 2)];
        atlas.Bake(0, 0, points, [0, 1, 2, 5, 4, 3]);
        atlas.Bake(1, 0, points, [3, 4, 5, 2, 1, 0]);
        for (var column = 0; column < 2; column++)
        {
            Assert.Equal(2f, Read(atlas, column, 12, 12));
            Assert.Equal(2.50390625f, Read(atlas, column, 192, 12));
            Assert.Equal(0f, Read(atlas, column, 192, 192));
        }
    }

    [Fact]
    public void CopiesAndLevelsDoNotBleedAcrossAtlasBoundaries()
    {
        var atlas = new StaticShadowDepth(2, 2, 256);
        atlas.Bake(1, 1, [new(-1, -1, 1), new(3, -1, 1), new(-1, 3, 1)], [0, 1, 2]);
        atlas.Bake(0, 0, [new(0, 0, 1), new(0.5f, 0.5f, 3), new(1, 1, 2)], [0, 1, 2]);
        Assert.Equal(0f, Read(atlas, 0, 100, 100));
        Assert.Equal(0f, Read(atlas, 1, 0, 255));
        Assert.Equal(0f, Read(atlas, 0, 255, 256));
        Assert.Equal(1f, Read(atlas, 1, 0, 256));
        Assert.Equal(1f, Read(atlas, 1, 255, 511));
    }

    [Fact]
    public void OnlyTravelAndOverviewWithFourCascadesCanReplay()
    {
        var view = new ShadowFrustum();
        var planes = new Plane[6];
        var sun = -Vector3.UnitY;
        foreach (var zoom in new[] { 15f, 28f, 7f, float.PositiveInfinity })
        {
            view.Set(planes, sun, 0, zoom);
            Assert.Equal(zoom is 15f or 28f ? sun : default, view.StaticLight);
        }
        view.Set(planes, sun, 0, 15, fourCascades: false);
        Assert.Equal(default, view.StaticLight);
        view.Set(planes, sun, 0, 15, sunSettled: false);
        Assert.Equal(default, view.StaticLight);
        view.Set(planes, sun, 0, 15, sunSettled: true);
        Assert.Equal(sun, view.StaticLight);
        view.Set([], sun, 0, 15);
        Assert.Equal(default, view.StaticLight);
    }

    private static float Read(StaticShadowDepth atlas, int column, int x, int y) =>
        (float)MemoryMarshal.Cast<byte, Half>(atlas.Pixels.AsSpan())[(y * 2 + column) * 256 + x];
}
