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

    [Theory]
    [InlineData("tree_silver_birch", 32, true)]
    [InlineData("deadtree_charred_oak", 32, true)]
    [InlineData("deadtree_windthrow", 32, true)]
    [InlineData("deadtree_charred_oak", 16, false)]
    [InlineData("deadtree_charred_oak", 8, false)]
    [InlineData("deadtree_charred_oak", null, false)]
    [InlineData("obstacle_weeping_willow_mesh", 32, false)]
    [InlineData("shrub_broom", 32, false)]
    public void OnlyFullTreeRegionsUseCloseGroups(string meshName, int? tiles, bool expected) =>
        Assert.Equal(expected, TreeRegions.SupportsCloseGroups(meshName, tiles));

    [Fact]
    public void CloseTreeRegionsFollowTileBoundariesAndReusedSlots()
    {
        var trees = new TreeRegions();
        trees.Add(0, 31.5f, 64f);
        trees.Add(1, 39.49f, 71.49f);
        Assert.False(trees.Split);
        Assert.Equal((0, 2), trees.At(1));
        trees.Add(2, 39.5f, 64f);
        trees.Add(3, 32f, 71.5f);
        Assert.True(trees.Split);
        Assert.Equal((1, 1), trees.At(2));
        Assert.Equal((4, 1), trees.At(3));
        trees.Remove(2);
        trees.Remove(3);
        Assert.False(trees.Split);
        trees.Add(2, 32f, 64f);
        Assert.Equal((0, 3), trees.At(0));
        Assert.False(trees.Split);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void CloseTreeRegionsFollowDistanceOnBothShadowPresets(bool fourCascades)
    {
        var view = new ShadowFrustum();
        foreach (var distance in new[] { 15f, 12f, 11.99f, 7f, 12f, 15f, 7f, 28f, float.PositiveInfinity })
        {
            view.Set(View, -Vector3.UnitY, 0, distance, fourCascades, treeForward: -Vector3.UnitY);
            Assert.Equal(distance < 12f, view.CloseTrees);
            if (view.CloseTrees)
            {
                Assert.Equal(0, view.TreeLod);
                Assert.Equal(fourCascades ? Vector3.Zero : -Vector3.UnitY, view.TreeForward);
            }
        }

        view.Set([], default, 0, 7f, fourCascades);
        Assert.False(view.CloseTrees);
    }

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
    public void CameraTreeOrderingRequiresAnAxisAndKeepsCloseCascadePartitions()
    {
        var view = new ShadowFrustum();
        var axis = -Vector3.UnitY;
        view.Set(View, axis, 0, 7, fourCascades: false, treeForward: axis);
        Assert.Equal(axis, view.TreeForward);
        view.Set(View, axis, 0, 7, treeForward: axis);
        Assert.Equal(Vector3.Zero, view.TreeForward);
        view.Set(View, axis, 0, 15, treeForward: axis);
        Assert.Equal(axis, view.TreeForward);
        view.Set(View, axis, 0, 28, treeForward: axis);
        Assert.Equal(axis, view.TreeForward);
        view.Set(View, axis, 0, float.PositiveInfinity, fourCascades: false, treeForward: axis);
        Assert.Equal(Vector3.Zero, view.TreeForward);
        view.Set(View, axis, 0, 28, fourCascades: false);
        Assert.Equal(Vector3.Zero, view.TreeForward);
        view.Set([], axis, 0, 28, fourCascades: false, treeForward: axis);
        Assert.Equal(Vector3.Zero, view.TreeForward);
    }

    [Theory]
    [InlineData(7, false)]
    [InlineData(15, false)]
    [InlineData(28, false)]
    [InlineData(15, true)]
    [InlineData(28, true)]
    public void OffscreenCastersSurviveEvenAnEmptyCameraPrefix(float distance, bool fourCascades)
    {
        var group = new ShadowGroup(trees: true);
        group.Reset(8);
        group.Add(2, new(-4, 5, 0), new(0.1f));
        group.AddTree(6, new(-1.5f, 4, 0), new(0.6f), 1, new(-1.5f, 4, 0), new(0.1f));
        var view = new ShadowFrustum();
        view.Set(View, new(1, -1, 0), 0, distance, fourCascades, treeForward: -Vector3.UnitY);
        var changed = group.Update(view, new(-3, 5, 0), new(3));
        Assert.True(group.UpdateCamera(view, changed));
        var slots = new int[2];
        Assert.Equal(1, group.CameraCount);
        group.GatherCamera(slots);
        Assert.Equal(6, slots[0]); // Use the full wind envelope, never the tight caster box.

        var right = View.Select(p => new Plane(p.Normal, p.D - p.Normal.X)).ToArray();
        view.Set(right, new(1, -1, 0), 0, distance, fourCascades, treeForward: -Vector3.UnitY);
        Assert.False(group.Update(view, new(-3, 5, 0), new(3)));
        Assert.True(group.UpdateCamera(view, rebuild: false));
        Assert.Equal(0, group.CameraCount);
        Assert.Equal(2, group.Gather(0, slots, out _, out _, shadow: true));
        Assert.Equal([2, 6], slots);
        Assert.False(group.UpdateCamera(view, rebuild: false));
    }

    [Fact]
    public void SunDirectionAloneCanChangeCasterMembershipWithoutRepackingTheCamera()
    {
        var view = new ShadowFrustum();
        var group = new ShadowGroup(trees: true);
        group.Reset(3);
        group.Add(0, new(0, 3, 0), new(0.1f));
        group.Add(2, new(-3, 4, 0), new(0.1f));
        view.Set(View, new(1, -1, 0), 0, 15, fourCascades: false, treeForward: -Vector3.UnitY);
        Assert.True(group.Update(view, new(-1, 3, 0), new(3)));
        Assert.True(group.UpdateCamera(view, rebuild: true));
        Assert.Equal(2, group.Visible);
        view.Set(View, new(-1, -1, 0), 0, 15, fourCascades: false, treeForward: -Vector3.UnitY);
        Assert.True(group.Update(view, new(-1, 3, 0), new(3)));
        Assert.False(group.UpdateCamera(view, rebuild: false));
        Assert.Equal(1, group.Visible);
        Assert.Equal(1, group.CameraCount);
    }

    [Fact]
    public void CameraSortChangesOnlyWhenDepthOrderChangesAndLeavesCasterSlotsStable()
    {
        var view = new ShadowFrustum();
        var group = new ShadowGroup(trees: true);
        group.Reset(8);
        group.Add(1, new(0.5f, 1, 0), new(0.1f));
        group.Add(3, new(-0.5f, 1, 0), new(0.1f));
        group.Add(7, new(0, 3, 0), new(0.1f));
        bool Rotate(float x)
        {
            view.Set(View, -Vector3.UnitY, 0, 15, fourCascades: false, treeForward: Vector3.Normalize(new(x, -1, 0)));
            return group.UpdateCamera(view, group.Update(view, new(0, 2, 0), new(2)));
        }

        var slots = new int[3];
        Assert.True(Rotate(0.2f));
        group.GatherCamera(slots);
        Assert.Equal([7, 3, 1], slots);
        Assert.False(Rotate(0.25f));
        Assert.True(Rotate(0));
        group.GatherCamera(slots);
        Assert.Equal([7, 1, 3], slots);
        Assert.False(Rotate(-0.2f));
        Assert.Equal(3, group.Gather(0, slots, out _, out _, shadow: true));
        Assert.Equal([1, 3, 7], slots);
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
    public void OnlyTheShadowSplitsAndEveryVisibleSlotIsSubmittedOnce()
    {
        var view = new ShadowFrustum();
        var group = new ShadowGroup(trees: true);
        group.Reset(12);
        for (var i = 0; i < 10; i++) group.Add(i + 1, new(0, i % 5 == 0 ? 6 : 2, 0), new(0.25f));
        group.Add(11, new(10, 2, 0), new(0.25f)); // Outside the camera and its shadow reach.
        view.Set(View, -Vector3.UnitY, 0, 15, lastSplit: new(-Vector3.UnitY, 5));
        Assert.True(group.Update(view, new(5, 4, 0), new(6)));
        Assert.True(group.UpdateShadowSplit(view, trianglesPerTree: 2_000));
        Assert.True(group.SeparateFar);
        Assert.False(group.UpdateShadowSplit(view, trianglesPerTree: 2_000));
        Assert.Equal(1, group.Parts);
        var slots = new int[12];
        Assert.Equal(10, group.Gather(0, slots, out _, out _));
        Assert.Equal(Enumerable.Range(1, 10), slots.Take(10));
        Assert.Equal(2, group.Gather(0, slots, out _, out _, shadow: true));
        Assert.Equal([1, 6], slots[..2]);
        Assert.Equal(8, group.Gather(1, slots, out var low, out var high, shadow: true));
        Assert.Equal([2, 3, 4, 5, 7, 8, 9, 10], slots[..8]);
        Assert.Equal(1.75f, low.Y);
        Assert.Equal(2.25f, high.Y);

        // A sun or projection change can merge shadows without changing visible slots.
        view.Set(View, -Vector3.UnitY, 0, 15, lastSplit: new(Vector3.UnitY, -5));
        Assert.False(group.Update(view, new(5, 4, 0), new(6)));
        Assert.True(group.UpdateShadowSplit(view, trianglesPerTree: 2_000));
        Assert.False(group.SeparateFar);
        Assert.Equal(10, group.Gather(0, slots, out _, out _, shadow: true));
    }

    [Fact]
    public void ShadowSplitUsesTheWholeWindBoxAndHysteresisInBothDirections()
    {
        var view = new ShadowFrustum();
        var group = new ShadowGroup(trees: true);
        group.Reset(10);
        for (var i = 0; i < 10; i++) group.Add(i, new(0, i + 1, 0), new(0.25f));
        bool Split(float boundary, bool four = true)
        {
            view.Set(View, -Vector3.UnitY, 0, 15, four, new(-Vector3.UnitY, boundary));
            group.Update(view, new(0, 5, 0), new(6));
            group.UpdateShadowSplit(view, trianglesPerTree: 2_000);
            return group.SeparateFar;
        }

        Assert.False(Split(8.3f));
        Assert.True(Split(8.4f));
        Assert.True(Split(8.3f));
        Assert.True(Split(6.3f));
        Assert.False(Split(6.26f));
        Assert.False(Split(7.5f));
        Assert.False(Split(11)); // Already entirely beyond the split.
        Assert.False(Split(9, four: false));
        Assert.True(Split(9));
        group.Reset(10);
        group.Add(7, new(0, 2, 0), Vector3.One);
        group.Update(view, new(0, 2, 0), Vector3.One);
        group.UpdateShadowSplit(view, trianglesPerTree: 2_000);
        Assert.False(group.SeparateFar);
    }

    [Fact]
    public void CostOfTheSelectedMeshDeterminesWhenAnExtraPairOfDrawsPaysOff()
    {
        var view = new ShadowFrustum();
        view.Set(View, -Vector3.UnitY, 0, 15, lastSplit: new(-Vector3.UnitY, 5));
        var group = new ShadowGroup(true);
        group.Reset(5);
        group.Add(0, new(0, 6, 0), new(0.1f));
        for (var i = 1; i < 5; i++) group.Add(i, new(0, 2, 0), new(0.1f));
        group.Update(view, new(0, 4, 0), new(3));

        Assert.False(group.UpdateShadowSplit(view, 3_999));
        Assert.True(group.UpdateShadowSplit(view, 4_000));
        Assert.True(group.SeparateFar);
        Assert.False(group.UpdateShadowSplit(view, 3_000));
        Assert.True(group.SeparateFar);
        Assert.True(group.UpdateShadowSplit(view, 2_999));
        Assert.False(group.SeparateFar);
        Assert.True(group.UpdateShadowSplit(view, int.MaxValue));
        Assert.True(group.UpdateShadowSplit(view, 0));
        Assert.False(group.SeparateFar);
    }

    [Fact]
    public void TightBoxesAffectOnlyShadowDrawsAndRemainTightAfterMerging()
    {
        var view = new ShadowFrustum();
        var group = new ShadowGroup(true);
        group.Reset(5);
        group.AddTree(0, new(0, 6, 0), Vector3.One, 1, new(0, 6, 0), new(0.4f));
        for (var i = 1; i < 5; i++)
            group.AddTree(i, new(0, 4.5f, 0), Vector3.One, 1, new(0, 4.5f, 0), new(0.2f));
        view.Set(View, -Vector3.UnitY, 0, 15, lastSplit: new(-Vector3.UnitY, 5));
        group.Update(view, new(0, 5, 0), new(3));
        Assert.True(group.UpdateShadowSplit(view, 4_100));
        var slots = new int[5];
        Assert.Equal(5, group.Gather(0, slots, out var low, out var high));
        Assert.Equal(3.5f, low.Y);
        Assert.Equal(7, high.Y);
        Assert.Equal(4, group.Gather(1, slots, out low, out high, shadow: true));
        Assert.Equal(4.3f, low.Y);
        Assert.Equal(4.7f, high.Y);
        Assert.True(group.UpdateShadowSplit(view, 2_000));
        Assert.Equal(5, group.Gather(0, slots, out low, out high, shadow: true));
        Assert.Equal(4.3f, low.Y);
        Assert.Equal(6.4f, high.Y);
        Assert.Equal([0, 1, 2, 3, 4], slots);
    }

    [Fact]
    public void ReturningTreeMustClearTheEntryThresholdEvenIfTheGroveStayedSplit()
    {
        var view = new ShadowFrustum();
        var wide = View.ToArray();
        wide[0] = new(Vector3.UnitX, -3);
        var group = new ShadowGroup(trees: true);
        group.Reset(10);
        for (var i = 0; i < 8; i++) group.Add(i, new(0, 3, 0), new(0.1f));
        group.Add(8, new(0, 6, 0), new(0.1f));
        group.Add(9, new(2, 4.85f, 0), new(0.1f));

        int FarCount(Plane[] planes, float boundary)
        {
            view.Set(planes, -Vector3.UnitY, 0, 15, lastSplit: new(-Vector3.UnitY, boundary));
            group.Update(view, new(1, 4, 0), new(3));
            group.UpdateShadowSplit(view, trianglesPerTree: 2_000);
            Assert.True(group.SeparateFar);
            return group.Gather(1, stackalloc int[10], out _, out _, shadow: true);
        }

        Assert.Equal(9, FarCount(wide, 5.2f));
        Assert.Equal(8, FarCount(View, 5));
        Assert.Equal(8, FarCount(wide, 5)); // Five centimetres is enough to stay, but not to rejoin.
        Assert.Equal(9, FarCount(wide, 5.2f));
    }

    [Fact]
    public void DiagonalViewRejectsAnEnclosingBoxThatWouldBringTheFarTreesBack()
    {
        var group = new ShadowGroup(trees: true);
        group.Reset(9);
        for (var i = 0; i < 8; i++) group.Add(i, new(i % 2 == 0 ? -0.8f : 0.8f, i % 2 == 0 ? 3 : 4.6f, 0), new(0.1f));
        group.Add(8, new(0, 6, 0), Vector3.One);
        var view = new ShadowFrustum();
        view.Set(View, -Vector3.UnitY, 0, 15, lastSplit: Plane.Normalize(new(new Vector3(1, -1, 0), 5)));
        group.Update(view, new(0, 4, 0), new(3));
        Assert.False(group.UpdateShadowSplit(view, trianglesPerTree: 2_000));
        Assert.False(group.SeparateFar);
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
