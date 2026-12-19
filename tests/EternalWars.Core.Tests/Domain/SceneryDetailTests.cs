using EternalWars.Core.Domain.Presentation;

namespace EternalWars.Core.Tests.Domain;

public class SceneryDetailTests
{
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
    public void LargeJumpsCrossBothBandsInOneUpdate()
    {
        Assert.Equal(SceneryDetail.Low, SceneryDetailBands.Select(44.99f, SceneryDetail.Full));
        Assert.Equal(SceneryDetail.Full, SceneryDetailBands.Select(160.01f, SceneryDetail.Low));
        Assert.Equal(SceneryDetail.Medium, SceneryDetailBands.Select(45f, SceneryDetail.Full));
        Assert.Equal(SceneryDetail.Medium, SceneryDetailBands.Select(160f, SceneryDetail.Low));
    }
}
