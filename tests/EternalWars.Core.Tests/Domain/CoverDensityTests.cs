using EternalWars.Core.Domain.Presentation;

namespace EternalWars.Core.Tests.Domain;

public class CoverDensityTests
{
    [Theory]
    [InlineData(6, 1)]
    [InlineData(17, 1)]
    [InlineData(21, 0.5f)]
    [InlineData(25, 0)]
    [InlineData(40, 0)]
    public void GrassFollowsTheExistingFlatteningRange(float height, float expected) =>
        Assert.Equal(expected, CoverDensity.GrassExtent(height));

    [Fact]
    public void RanksBelongToIndividualRootsAndScaleWithTheirSize()
    {
        var first = CoverDensity.Threshold(15.1f, 4, 0, 3, 0.25f);
        Assert.NotEqual(first, CoverDensity.Threshold(15.2f, 4, 0, 3, 0.25f));
        Assert.NotEqual(first, CoverDensity.Threshold(15.1f, 4, 0, 4, 0.25f));
        Assert.NotEqual(first, CoverDensity.Threshold(15.1f, 4, 1, 3, 0.25f));
        Assert.Equal(first / 2, CoverDensity.Threshold(15.1f, 4, 0, 3, 0.5f));
        Assert.Equal(first, CoverDensity.Threshold(15.1f, 4, 0, 3, 0.25f));
    }

    [Fact]
    public void ZoomReversalsRestoreTheSameSubsetEvenAfterRevealingNeighbours()
    {
        var initial = Enumerable.Range(0, 128).Select(x => CoverDensity.Threshold(x, 8, 0, 1, 0.25f)).Order().ToArray();
        var revealed = initial.Append(CoverDensity.Threshold(128, 8, 0, 1, 0.25f)).Order().ToArray();
        Assert.Equal(0, CoverDensity.Visible(initial, 11.99f)); // under 3 px
        Assert.Equal(initial.Length, CoverDensity.Visible(initial, 64f)); // 16 px
        var travel = CoverDensity.Visible(initial, 32);
        Assert.InRange(travel, 1, initial.Length - 1);
        Assert.True(CoverDensity.Visible(initial, 24) < travel);
        Assert.Equal(travel, CoverDensity.Visible(initial, 32));
        Assert.Equal(initial[..travel], revealed[..CoverDensity.Visible(revealed, 32)].Intersect(initial));
    }

    [Fact]
    public void EmptyAndEqualThresholdsAreHandledTogether()
    {
        Assert.Equal(0, CoverDensity.Visible([], 20));
        Assert.Equal(3, CoverDensity.Visible([8, 10, 10, 12], 10));
    }
}
