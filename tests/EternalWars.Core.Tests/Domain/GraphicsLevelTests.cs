using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Settings;

namespace EternalWars.Core.Tests.Domain;

/// <summary>The graphics levels (ADR-530): the default draws the whole look, and each lower level draws nothing a higher one does not.</summary>
public class GraphicsLevelTests
{
    [Fact]
    public void TheDefaultLevel_DrawsTheWholeLook()
    {
        var level = GraphicsLevel.Of(InterfaceSettings.Default.Graphics);

        Assert.Same(GraphicsLevel.High, level);
        Assert.True(level is { Occlusion: true, Bloom: true, VolumetricMist: true, Fireflies: 1f, Nebula: true, SoftShadows: true, RenderScale: 1f });
        Assert.Equal((4096, 4, 100f), (level.ShadowAtlas, level.ShadowSplits, level.ShadowDistance)); // the renderer's and the sun's own
        Assert.Equal(ModelTextureSets.Full, level.ModelTextures); // the models' full textures (ADR-552)
    }

    [Theory]
    [InlineData(GraphicsQuality.High, GraphicsQuality.Medium)]
    [InlineData(GraphicsQuality.Medium, GraphicsQuality.Low)]
    public void ALowerLevel_DrawsNothingTheHigherOneDoesNot_AndLeavesSomethingOut(GraphicsQuality higher, GraphicsQuality lower)
    {
        var (a, b) = (GraphicsLevel.Of(higher), GraphicsLevel.Of(lower));

        Assert.True(!b.Occlusion || a.Occlusion);
        Assert.True(!b.Bloom || a.Bloom);
        Assert.True(!b.VolumetricMist || a.VolumetricMist);
        Assert.True(!b.Nebula || a.Nebula);
        Assert.True(!b.SoftShadows || a.SoftShadows);
        Assert.True(b.Fireflies <= a.Fireflies && b.ShadowAtlas <= a.ShadowAtlas && b.ShadowSplits <= a.ShadowSplits);
        Assert.True(b.ShadowDistance <= a.ShadowDistance && b.RenderScale <= a.RenderScale && b.ModelTextures <= a.ModelTextures);
        Assert.NotEqual(a, b);
    }

    [Theory]
    [InlineData(6f, 24f)]
    [InlineData(16f, 32f)]
    [InlineData(40f, 80f)]
    [InlineData(50f, 100f)]
    public void FourShadowCascades_FollowTheStrategyZoom_WithinTheQualityLimit(float distance, float range)
    {
        Assert.Equal((range, 0.5f), GraphicsLevel.High.SunCoverage(distance, null, fitOverview: false));
        Assert.Equal((range, 0.5f), GraphicsLevel.Medium.SunCoverage(distance, null, fitOverview: false));
        Assert.Equal((60f, 0.5f), GraphicsLevel.Low.SunCoverage(distance, null, fitOverview: false));
    }

    [Theory]
    [InlineData(7f, 24f, 0.5f)]
    [InlineData(15f, 30f, 0.5f)]
    [InlineData(20f, 40f, 0.5f)]
    [InlineData(22f, 44f, 0.4734375f)]
    [InlineData(24f, 48f, 0.415f)]
    [InlineData(26f, 48f, 0.3565625f)]
    [InlineData(28f, 48f, 0.33f)]
    public void OnlyFourCascadePlayViewsEaseIntoTheOverview(float distance, float range, float split)
    {
        foreach (var level in new[] { GraphicsLevel.High, GraphicsLevel.Medium })
        {
            var coverage = level.SunCoverage(distance, null, fitOverview: true);
            Assert.Equal(range, coverage.Range);
            Assert.Equal(split, coverage.LastSplit, tolerance: 0.000001f);
        }

        Assert.Equal((60f, 0.5f), GraphicsLevel.Low.SunCoverage(distance, null, fitOverview: true));
    }

    [Fact]
    public void LeavingTheOverviewRestoresTheOtherViewsCoverage()
    {
        var level = GraphicsLevel.High;
        Assert.Equal((56f, 0.5f), level.SunCoverage(28f, null, fitOverview: false));
        Assert.Equal((level.ShadowDistance, 0.5f), level.SunCoverage(null, null, fitOverview: false));
        Assert.Equal((level.BattleShadowRange(44f), 0.5f), level.SunCoverage(28f, 44f, fitOverview: true));
    }

    [Theory]
    [InlineData(12f)]
    [InlineData(28f)]
    [InlineData(44f)]
    public void BattleShadowFadeStartsBeyondTheFarRankOnAllPresets(float depth)
    {
        foreach (var preset in new[] { GraphicsLevel.High, GraphicsLevel.Medium, GraphicsLevel.Low })
        {
            Assert.Equal(depth + 2, preset.BattleShadowRange(depth) * GraphicsLevel.ShadowFadeStart, 4);
            Assert.Equal(preset.ShadowDistance, preset.BattleShadowRange(120));
        }
    }

    [Fact]
    public void ALevelTheGameDoesNotKnow_DrawsTheWholeLook() => Assert.Same(GraphicsLevel.High, GraphicsLevel.Of((GraphicsQuality)7));
}
