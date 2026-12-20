using System.Numerics;
using System.Runtime.InteropServices;
using EternalWars.Core.Domain.Presentation;

namespace EternalWars.Core.Tests.Domain;

public class LeafShadowLodTests
{
    private static readonly Vector3[] Flat =
    [
        new(0, 0, 0), new(1, 0.5f, 0), new(0, 0.5f, 0),
        new(1, 0, 0), new(1, 1, 0), new(0, 1, 0),
    ];
    private static readonly Vector2[] Uv = Array.ConvertAll(Flat, p => new Vector2(p.X, p.Y));
    private static readonly int[] Card = [0, 1, 2, 0, 3, 1, 2, 1, 4, 2, 4, 5];

    [Fact]
    public void BudgetTracksDepthProjectionScaleAndLight()
    {
        var down = -Vector3.UnitY;
        var screen = new LeafProjection(Vector3.Zero, down, down, 2560, 1440, 1000);
        var point = 20 * down;
        Assert.Equal(0.01f, screen.Budget(point, Vector3.Zero, 1), 6);
        Assert.Equal(0.005f, screen.Budget(point, Vector3.Zero, 2), 6);
        Assert.Equal(0.005f, screen.Budget(point / 2, Vector3.Zero, 1), 6);
        Assert.True(screen.Budget(point, Vector3.One, 1) < 0.01f);
        Assert.True(screen.Budget(point + (10 * Vector3.UnitX), Vector3.Zero, 1) < 0.01f);
        var high = new LeafProjection(Vector3.Zero, down, down, 5120, 2880, 2000);
        Assert.Equal(0.005f, high.Budget(point, Vector3.Zero, 1), 6);
        var slanted = new LeafProjection(Vector3.Zero, down, new(1, -1, 0), 2560, 1440, 1000);
        Assert.True(slanted.Budget(point, Vector3.Zero, 1) < 0.01f);
        Assert.Equal(0, screen.Budget(point, new(20), 1));
        Assert.Equal(0, screen.Budget(point, Vector3.Zero, 0));
        Assert.Equal(0, default(LeafProjection).Budget(point, Vector3.Zero, 1));
    }

    [Fact]
    public void CloseAndCinematicRestoreFullDetailAndSplitDrawsUseTheirOwnWorstCopy()
    {
        Plane[] planes = [new(Vector3.UnitX, -5), new(-Vector3.UnitX, -5), new(Vector3.UnitZ, -5),
            new(-Vector3.UnitZ, -5), new(Vector3.UnitY, -20), new(-Vector3.UnitY, 0)];
        var screen = new LeafProjection(new(0, 20, 0), -Vector3.UnitY, -Vector3.UnitY, 2560, 1440, 1000);
        var group = new ShadowGroup(true);
        var view = new ShadowFrustum();
        group.Reset(11);
        for (var i = 0; i < 8; i++) group.Add(i, new(0, 2, 0), Vector3.Zero);
        group.Add(8, new(0, 12, 0), Vector3.Zero);
        group.Add(9, new(0, 10, 0), Vector3.Zero, 2);
        group.Add(10, new(100, 19, 0), Vector3.Zero); // Filtered copies cannot force a finer level.

        (float Near, float Far) Budgets(float distance)
        {
            view.Set(planes, -Vector3.UnitY, 0, distance, true, new(-Vector3.UnitY, 5), screen);
            group.Update(view, new(0, 10, 0), new(110));
            group.UpdateShadowSplit(view, trianglesPerTree: 2_000);
            return group.LeafBudgets(view);
        }

        var (near, far) = Budgets(15);
        Assert.Equal(0.0025f, near, 6);
        Assert.Equal(0.009f, far, 6);
        Assert.Equal((0f, 0f), Budgets(7));
        Assert.Equal((near, far), Budgets(28));
        Assert.Equal((0f, 0f), Budgets(float.PositiveInfinity));
    }

    [Fact]
    public void HysteresisNeverLetsTheBendReachHalfAPixel()
    {
        var bent = Flat.ToArray();
        bent[1].Z = bent[2].Z = 0.125f;
        var lod = new LeafShadowLod(bent, Uv, Card, 0, 1, 0);
        Assert.Equal(0, lod.Select(0.13f, 0));
        Assert.Equal(1, lod.Select(0.14f, 0));
        Assert.Equal(1, lod.Select(0.13f, 1));
        Assert.Equal(0, lod.Select(0.125f, 1));
        Assert.Equal(0, lod.Select(float.NaN, 1));
    }

    [Fact]
    public void WindAndTheNewDiagonalCanEachPreventFlattening()
    {
        var moving = new LeafShadowLod(Flat, Uv, Card, 0, 1, 1);
        Assert.Equal(0, moving.Select(0.2f, 0));
        Assert.Equal(1, moving.Select(0.3f, 0));
        var twist = Flat.ToArray();
        twist[4].Z = 1;
        twist[1].Z = 0.5f; // Both sides are straight but the middle edge misses the new diagonal.
        Assert.Equal(0, new LeafShadowLod(twist, Uv, Card, 0, 1, 0).Select(0.2f, 0));
    }

    [Theory]
    [InlineData(2)]
    [InlineData(4)]
    public void CompactPreservesTheOuterCornersWindingAndUnqualifiedCards(int width)
    {
        var bent = Flat.ToArray();
        bent[2].Z = 1;
        int[] source = [.. Card, .. Card.Select(i => i + 6), .. Card];
        var lod = new LeafShadowLod([.. Flat, .. bent], [.. Uv, .. Uv], source, 0, 1, 0);
        byte[] Bytes(int[] values) => width == 2
            ? MemoryMarshal.AsBytes(Array.ConvertAll(values, i => (ushort)i).AsSpan()).ToArray()
            : MemoryMarshal.AsBytes(values.AsSpan()).ToArray();
        var data = Bytes(source);
        Assert.Equal(data.Length, lod.Compact(data, width, lod.Select(0, 0)));
        Assert.Equal(Bytes(source), data);
        var kept = lod.Compact(data, width, lod.Select(0.1f, 0));
        int[] quad = [0, 4, 5, 0, 3, 4];
        Assert.Equal(Bytes([.. quad, .. Card.Select(i => i + 6), .. quad]), data[..kept]);
    }

    [Fact]
    public void UnknownTopologyAndUvSeamsKeepOriginalIndices()
    {
        var seam = Uv.ToArray();
        seam[1].X = 0.9f;
        Assert.Equal(0, new LeafShadowLod(Flat, seam, Card, 0, 1, 0).Select(5, 0));
        Assert.Equal(0, new LeafShadowLod(Flat, Uv, Card.AsSpan(3), 0, 1, 0).Select(5, 0));
        Assert.Equal(0, new LeafShadowLod(Flat, Uv, Card.Reverse().ToArray(), 0, 1, 0).Select(5, 0));
    }
}
