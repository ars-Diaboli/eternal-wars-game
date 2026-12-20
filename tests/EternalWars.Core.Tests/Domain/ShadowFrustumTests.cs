using System.Numerics;
using EternalWars.Core.Domain.Presentation;

namespace EternalWars.Core.Tests.Domain;

public class ShadowFrustumTests
{
    // Two metres across, looking straight down at the level.
    private static readonly Plane[] View =
    [
        new(Vector3.UnitX, -1), new(-Vector3.UnitX, -1),
        new(Vector3.UnitZ, -1), new(-Vector3.UnitZ, -1),
        new(Vector3.UnitY, -10), new(-Vector3.UnitY, 0),
    ];

    [Fact]
    public void TreeShadowDetailTracksZoomAndKeepsAMetreOfHysteresis()
    {
        var view = new ShadowFrustum();
        foreach (var (distance, expected) in new (float Distance, int Level)[]
        {
            (7, 0), (12.5f, 0), (13, 1), (15, 1), (23.5f, 1), (24, 2), (28, 2),
            (23, 2), (22.9f, 1), (12, 1), (11.9f, 0), (28, 2), (7, 0),
        })
        {
            view.Set(View, -Vector3.UnitY, 0, distance);
            Assert.Equal(expected, view.TreeLod);
        }
    }

    [Fact]
    public void TwoCascadeViewsStillSelectTreeDetailAndUnavailableViewsRestoreOriginalShadows()
    {
        var view = new ShadowFrustum();
        view.Set(View, -Vector3.UnitY, 0, 15, fourCascades: false);
        Assert.Equal(1, view.TreeLod);
        view.Set(View, -Vector3.UnitY, 0);
        Assert.Equal(0, view.TreeLod);
        view.Set(View, -Vector3.UnitY, 0, 28, fourCascades: false);
        Assert.Equal(2, view.TreeLod);
        view.Set([], -Vector3.UnitY, 0, 28);
        Assert.Equal(0, view.TreeLod);
        view.Set(View, Vector3.UnitX, 0, 28);
        Assert.Equal(0, view.TreeLod);
    }

    [Fact]
    public void KeepVisibleBoxesEvenWhenSunCastsAwayFromCamera()
    {
        var view = new ShadowFrustum();
        view.Set(View, new(1, -1, 0), -2);
        Assert.True(view.CanReach(new(0, 1, 0), Vector3.Zero));
        Assert.True(view.CanReach(new(3, 1, 0), new(2, 1, 1)));
        Assert.False(view.CanReach(new(3, 1, 0), Vector3.One));
    }

    [Fact]
    public void OffscreenCasterDependsOnSunDirectionAndTopOfBox()
    {
        var view = new ShadowFrustum();
        var tree = new Vector3(-5, 2, 0);
        view.Set(View, new(1, -1, 0), 0);
        Assert.False(view.CanReach(tree, Vector3.Zero));
        Assert.True(view.CanReach(tree, new(0, 2, 0)));
        view.Set(View, new(-1, -1, 0), 0);
        Assert.False(view.CanReach(tree, new(0, 2, 0)));
    }

    [Fact]
    public void RejectWhenRayEntersOneSideAfterExitingAnother()
    {
        var view = new ShadowFrustum();
        view.Set(View, new(1, -1, 1), -2);
        Assert.True(view.CanReach(new(-5, 6, -5), Vector3.Zero));
        Assert.False(view.CanReach(new(-5, 6, 0), Vector3.Zero));
    }

    [Fact]
    public void LowSunKeepsTheLongEdgeOfASoftShadow()
    {
        var view = new ShadowFrustum();
        view.Set(View, new(2.2f, -1, 0), 0);
        Assert.True(view.CanReach(new(-10.6f, 4, 0), Vector3.Zero));
        Assert.False(view.CanReach(new(-11, 4, 0), Vector3.Zero));
    }

    [Fact]
    public void ParallelRayKeepsSoftEdgesAndRejectsClearMisses()
    {
        var view = new ShadowFrustum();
        view.Set(View, -Vector3.UnitY, 0);
        Assert.True(view.CanReach(new(1.3f, 1, 0), Vector3.Zero));
        Assert.False(view.CanReach(new(2, 1, 0), Vector3.Zero));
    }

    [Fact]
    public void LowestReceiverLimitsTravelOnEachLevel()
    {
        var view = new ShadowFrustum();
        var below = View.Select(p => new Plane(p.Normal, p.D + (20 * p.Normal.Y))).ToArray();
        var tree = new Vector3(-9, -18, 0);
        view.Set(below, new(1, -1, 0), -22);
        Assert.False(view.CanReach(tree, Vector3.Zero));
        view.Set(below, new(2, -1, 0), -22);
        // The camera must also reach the water bed at -22.
        Assert.False(view.CanReach(tree, Vector3.Zero));
        below[5] = new(-Vector3.UnitY, -22);
        view.Set(below, new(2, -1, 0), -22);
        Assert.True(view.CanReach(tree, Vector3.Zero));
    }

    [Fact]
    public void MissingCameraOrInvalidSunRestoresAllCopies()
    {
        var view = new ShadowFrustum();
        var far = new Vector3(80, 2, 75);
        Assert.True(view.CanReach(far, Vector3.One));
        view.Set(View, -Vector3.UnitY, -2);
        Assert.False(view.CanReach(far, Vector3.One));
        view.Set([], -Vector3.UnitY, -2);
        Assert.True(view.CanReach(far, Vector3.One));
        view.Set(View, Vector3.UnitX, -2);
        Assert.True(view.CanReach(far, Vector3.One));
    }

    [Fact]
    public void CloseTreesSplitAroundRetainedCentresAndMergeWithoutLosingSlots()
    {
        var view = new ShadowFrustum();
        var group = new ShadowGroup(trees: true);
        group.Reset(10);
        var size = new Vector3(0.25f);
        for (var i = 0; i < 8; i++)
        {
            group.Add(i + 1, new(i % 2 - 0.5f, 1, i / 2 % 2 - 0.5f), size);
        }

        group.Add(9, new(5, 1, 0), size);
        view.Set(View, -Vector3.UnitY, 0, 7);
        Assert.True(group.Update(view, Vector3.One, new(5)));
        Assert.False(group.Update(view, Vector3.One, new(5)));
        Assert.Equal(8, group.Visible);
        Assert.Equal(4, group.Parts);
        var slots = new int[10];
        for (var i = 0; i < 4; i++)
        {
            Assert.Equal(2, group.Gather(i, slots, out var low, out var high));
            Assert.Equal(i + 1, slots[0]);
            Assert.Equal(i + 5, slots[1]);
            Assert.Equal(2 * size, high - low);
        }

        view.Set(View, -Vector3.UnitY, 0, 12);
        Assert.True(group.Update(view, Vector3.One, new(5)));
        Assert.Equal(1, group.Parts);
        Assert.Equal(8, group.Gather(0, slots, out _, out _));
        Assert.Equal(Enumerable.Range(1, 8), slots.Take(8));
    }

    [Fact]
    public void ReturningToAChangedGroveRestoresOnlyLiveCopies()
    {
        var group = new ShadowGroup(trees: true);
        var view = new ShadowFrustum();
        var tree = new Vector3(0, 1, 0);
        group.Reset(10);
        group.Add(5, tree, Vector3.One);
        group.Add(8, tree, Vector3.One);
        view.Set(View, -Vector3.UnitY, 0, 7);
        Assert.True(group.Update(view, tree, Vector3.One));
        Assert.Equal(1, group.Parts);
        var away = View.Select(p => new Plane(p.Normal, p.D - (50 * p.Normal.X))).ToArray();
        view.Set(away, -Vector3.UnitY, 0, 7);
        Assert.True(group.Update(view, tree, Vector3.One));
        Assert.Equal(0, group.Visible);
        Assert.False(group.Update(view, tree, Vector3.One));
        group.Reset(10);
        group.Add(8, tree, Vector3.One);
        group.Update(view, tree, Vector3.One);
        view.Set(View, -Vector3.UnitY, 0, 7);
        Assert.True(group.Update(view, tree, Vector3.One));
        Span<int> slots = stackalloc int[2];
        Assert.Equal(1, group.Gather(0, slots, out _, out _));
        Assert.Equal(8, slots[0]);
    }

    [Fact]
    public void NonTreesStayTogetherAndChangingSunReplacesASlotEvenWithTheSameCount()
    {
        var group = new ShadowGroup(trees: false);
        var view = new ShadowFrustum();
        group.Reset(8);
        for (var i = 0; i < 6; i++) group.Add(i, Vector3.UnitY, Vector3.Zero);
        group.Add(6, new(-4, 4, 0), Vector3.Zero);
        group.Add(7, new(4, 4, 0), Vector3.Zero);
        Span<int> slots = stackalloc int[8];
        foreach (var direction in new[] { 1, -1 })
        {
            view.Set(View, new(direction, -1, 0), 0, 7);
            Assert.True(group.Update(view, Vector3.One, new(5)));
            Assert.Equal(1, group.Parts);
            Assert.Equal(7, group.Gather(0, slots, out _, out _));
            Assert.Equal(direction == 1 ? 6 : 7, slots[6]);
        }
    }
}
