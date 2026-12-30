using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Settings;

namespace EternalWars.Core.Tests.Domain;

public class SceneryDetailTests
{
    [Theory]
    [InlineData("obstacle_curtain_willow_mesh", true, true)]
    [InlineData("obstacle_reed_crescent_mesh", true, false)]
    [InlineData("obstacle_peat_bluff_mesh", false, true)]
    [InlineData("obstacle_antler_mire_mesh", false, false)]
    [InlineData("deadtree_charred_oak_mesh", false, true)]
    [InlineData("deadtree_bleached_snag_mesh", true, false)]
    [InlineData("deadtree_shattered_chestnut_mesh", true, true)]
    [InlineData("deadtree_winter_elm_mesh", false, false)]
    [InlineData("building_turf_longhouse_mesh", true, true)]
    [InlineData("object_shrine_1_mesh", true, false)]
    [InlineData("object_mine_gold_mesh", true, true)]
    [InlineData("object_artifact_lizard-warriors-flail_mesh", false, false)]
    [InlineData("object_pile_lumber_mesh", false, false)]
    [InlineData("object_loot_travelers-wagon_mesh", false, false)]
    [InlineData("tree_scots_pine_mesh", false, false)]
    [InlineData("guard_archer_mesh", false, false)]
    public void EarlierShadowCutsAreIndependent(string mesh, bool middle, bool far)
    {
        var bands = SceneryShadowBands.For(mesh);
        Assert.Equal(middle, bands.Allows(SceneryDetail.Full, SceneryDetail.Medium));
        Assert.Equal(far, bands.Allows(SceneryDetail.Medium, SceneryDetail.Low));
        Assert.False(bands.Allows(SceneryDetail.Full, SceneryDetail.Low));
        Assert.False(bands.Allows(SceneryDetail.Medium, SceneryDetail.Medium));
    }

    [Fact]
    public void ObjectShadowHysteresisStaysWithinOneLevelOfTheCamera()
    {
        SceneryDetail? colour = null, shadow = null;
        foreach (var size in new[] { 280f, 226f, 225f, 239f, 241f, 170f, 75f, 67.5f, 67f, 74f, 75f, 20f, 300f })
        {
            colour = SceneryDetailBands.Select(size, colour);
            shadow = SceneryDetailBands.Select(size * SceneryShadowBands.Scale, shadow);
            Assert.InRange((int)shadow - (int)colour, 0, 1);
            if (size is 226f or 241f) Assert.Equal(SceneryDetail.Full, shadow);
            if (size is 225f or 239f or 67.5f or 75f) Assert.Equal(SceneryDetail.Medium, shadow);
            if (size is 67f or 74f) Assert.Equal(SceneryDetail.Low, shadow);
        }
    }

    [Theory]
    [InlineData(105f, null, SceneryDetail.Low)]
    [InlineData(110f, null, SceneryDetail.Medium)]
    [InlineData(109.99f, SceneryDetail.Medium, SceneryDetail.Low)]
    [InlineData(110f, SceneryDetail.Medium, SceneryDetail.Medium)]
    [InlineData(114.99f, SceneryDetail.Low, SceneryDetail.Low)]
    [InlineData(115f, SceneryDetail.Low, SceneryDetail.Medium)]
    [InlineData(150f, SceneryDetail.Full, SceneryDetail.Medium)]
    [InlineData(150.01f, SceneryDetail.Full, SceneryDetail.Full)]
    [InlineData(160f, SceneryDetail.Medium, SceneryDetail.Medium)]
    [InlineData(160.01f, SceneryDetail.Medium, SceneryDetail.Full)]
    [InlineData(200f, SceneryDetail.Low, SceneryDetail.Full)]
    [InlineData(40f, SceneryDetail.Full, SceneryDetail.Low)]
    public void RiderZoomTransitions(float pixels, SceneryDetail? previous, SceneryDetail expected) =>
        Assert.Equal(expected, SceneryDetailBands.SelectRider(pixels, previous));

    [Theory]
    [InlineData(0f, SceneryDetail.Low)]
    [InlineData(44.99f, SceneryDetail.Low)]
    [InlineData(45f, SceneryDetail.Medium)]
    [InlineData(49.99f, SceneryDetail.Medium)]
    [InlineData(50f, SceneryDetail.Medium)]
    [InlineData(150f, SceneryDetail.Medium)]
    [InlineData(150.01f, SceneryDetail.Full)]
    [InlineData(160f, SceneryDetail.Full)]
    public void FirstAppearancePrefersMoreDetail(float pixels, SceneryDetail expected) =>
        Assert.Equal(expected, SceneryDetailBands.Select(pixels, null));

    [Fact]
    public void ZoomReversalsMustCrossTheOppositeBoundary()
    {
        SceneryDetail? previous = null;
        Check(SceneryDetail.Full, 170, 150.01f);
        Check(SceneryDetail.Medium, 150, 150.01f, 149.99f, 160, 159.99f);
        Check(SceneryDetail.Full, 160.01f, 160, 159.99f);
        Check(SceneryDetail.Medium, 150, 45, 45.01f);
        Check(SceneryDetail.Low, 44.99f, 45, 45.01f, 49.99f);
        Check(SceneryDetail.Medium, 50, 49.99f, 50.01f);

        void Check(SceneryDetail expected, params float[] sizes)
        {
            foreach (var size in sizes)
            {
                var selected = SceneryDetailBands.Select(size, previous);
                Assert.Equal(expected, selected);
                previous = selected;
            }
        }
    }

    [Fact]
    public void NativeCutsStayOnTheSelectedSideThroughoutAReversingZoom()
    {
        SceneryDetail? previous = null;
        for (var step = 1; step < 400; step++)
        {
            var pixels = Math.Min(step, 400 - step);
            var detail = SceneryDetailBands.Select(pixels, previous);
            var effective = pixels * SceneryDetailBands.NativeBias(detail, pixels);
            var native = effective > 150f ? SceneryDetail.Full
                : effective > 150f / 3.5f ? SceneryDetail.Medium : SceneryDetail.Low;
            Assert.Equal(detail, native);
            previous = detail;
        }
    }

    [Fact]
    public void LargeJumpsCrossBothBandsInOneUpdate()
    {
        Assert.Equal(SceneryDetail.Low, SceneryDetailBands.Select(44.99f, SceneryDetail.Full));
        Assert.Equal(SceneryDetail.Full, SceneryDetailBands.Select(160.01f, SceneryDetail.Low));
        Assert.Equal(SceneryDetail.Medium, SceneryDetailBands.Select(45f, SceneryDetail.Full));
        Assert.Equal(SceneryDetail.Medium, SceneryDetailBands.Select(160f, SceneryDetail.Low));
    }

    [Theory]
    [InlineData(120f, SceneryLodQuality.High, SceneryDetail.Full)]
    [InlineData(120f, SceneryLodQuality.Medium, SceneryDetail.Medium)]
    [InlineData(59.99f, SceneryLodQuality.Low, SceneryDetail.Low)]
    public void SceneryQualityAdjustsTheGeometryBands(float pixels, SceneryLodQuality quality, SceneryDetail expected) =>
        Assert.Equal(expected, SceneryDetailBands.Select(pixels, null, quality));

    [Fact]
    public void SceneryQualityKeepsTheExistingHysteresisOverlaps()
    {
        Assert.Equal(SceneryDetail.Full, SceneryDetailBands.Select(112f, SceneryDetail.Full, SceneryLodQuality.High));
        Assert.Equal(SceneryDetail.Medium, SceneryDetailBands.Select(112f, SceneryDetail.Medium, SceneryLodQuality.High));
        Assert.Equal(SceneryDetail.Low, SceneryDetailBands.Select(62f, SceneryDetail.Low, SceneryLodQuality.Low));
        Assert.Equal(SceneryDetail.Medium, SceneryDetailBands.Select(62f, SceneryDetail.Medium, SceneryLodQuality.Low));
    }
}
