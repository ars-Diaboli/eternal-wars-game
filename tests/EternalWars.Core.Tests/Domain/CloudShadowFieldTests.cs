using System.Numerics;
using System.Runtime.InteropServices;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Presentation;

namespace EternalWars.Core.Tests.Domain;

public class CloudShadowFieldTests
{
    [Fact]
    public void EveryLatticePointMatchesTheCloudHashWithinHalfPrecision()
    {
        var field = MemoryMarshal.Cast<byte, Half>(CloudShadowField.Build().AsSpan());
        var side = CloudShadowField.Side;
        Assert.Equal(side * side * 2, field.Length);
        var masked = 0;
        for (var y = -1; y < side - 1; y++)
        {
            for (var x = -1; x < side - 1; x++)
            {
                var q = new Vector3(x, y, x) * 0.1031f;
                q -= new Vector3(MathF.Floor(q.X), MathF.Floor(q.Y), MathF.Floor(q.Z));
                var products = q * (new Vector3(q.Y, q.Z, q.X) + new Vector3(33.33f));
                var p = q + new Vector3(products.X + products.Y + products.Z);
                var hash = (p.X + p.Y) * p.Z;
                var i = ((y + side) % side * side) + ((x + side) % side);
                Assert.InRange(Math.Abs(hash - MathF.Floor(hash) - (float)field[2 * i]), 0, 1f / 4096);
                var mask = field[(2 * i) + 1];
                if (mask == Half.One) masked++;
                else Assert.Equal(Half.Zero, mask);
                // A GPU may fuse the multiply-adds or sum the dot product in reverse order.
                var fused = MathF.FusedMultiplyAdd(q.X, q.Y + 33.33f, MathF.FusedMultiplyAdd(q.Y, q.X + 33.33f, products.Z));
                var gpu = ((q.X + fused) + (q.Y + fused)) * (q.Z + fused);
                if (MathF.Floor(hash) != MathF.Floor(gpu)) Assert.Equal(Half.One, mask);
            }
        }

        Assert.InRange(masked, 1, side * side / 50);
    }

    [Fact]
    public void TheApronAndAllThreeLayersFitForTheWholeDrift()
    {
        // The lattice reserves its last column and row for -1. No positive
        // coordinate should wrap into that strip before shader TIME rolls over.
        var start = new Vector2(-1.5f) * 0.045f;
        var end = (new Vector2(MapSizes.MaxDimension + 0.5f) * 0.045f) + (3600 * new Vector2(0.011f, 0.004f));
        foreach (var (scale, offset) in new[] { (1f, 0f), (2.1f, 3.7f), (4.3f, 9.1f) })
        {
            Assert.True(MathF.Floor((start.X * scale) + offset) >= -1);
            Assert.True(MathF.Ceiling((Math.Max(end.X, end.Y) * scale) + offset) <= CloudShadowField.Side - 2);
        }
    }
}
