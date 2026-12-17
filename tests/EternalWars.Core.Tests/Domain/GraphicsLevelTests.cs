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
    [InlineData(16f, 36f)]
    [InlineData(40f, 90f)]
    [InlineData(50f, 100f)]
    public void FourShadowCascades_FollowTheStrategyZoom_WithinTheQualityLimit(float distance, float range)
    {
        Assert.Equal(range, GraphicsLevel.High.MapShadowRange(distance));
        Assert.Equal(range, GraphicsLevel.Medium.MapShadowRange(distance));
        Assert.Equal(60f, GraphicsLevel.Low.MapShadowRange(distance));
    }

    [Fact]
    public void ALevelTheGameDoesNotKnow_DrawsTheWholeLook() => Assert.Same(GraphicsLevel.High, GraphicsLevel.Of((GraphicsQuality)7));
}
