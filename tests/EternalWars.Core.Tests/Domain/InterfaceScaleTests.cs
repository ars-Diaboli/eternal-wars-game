using EternalWars.Core.Domain.Settings;

namespace EternalWars.Core.Tests.Domain;

/// <summary>The UI scale on a window (ADR-309, ADR-672): the chosen scale, lowered so the HUD keeps 960 by 540 of its own pixels, never below 100 %.</summary>
public class InterfaceScaleTests
{
    [Theory]
    [InlineData(125, 1600, 900, 1.25f)]
    [InlineData(100, 1920, 1080, 1f)]
    [InlineData(150, 1920, 1080, 1.5f)]
    [InlineData(200, 1920, 1080, 1.5f)] // a 1080p window offers at most 150 %
    [InlineData(200, 2560, 1440, 2f)]
    [InlineData(200, 2560, 1080, 1.5f)] // 21:9
    public void ABigEnoughWindow_KeepsTheChosenScale(int percent, int width, int height, float expected) =>
        Assert.Equal(expected, new InterfaceSettings(UiScalePercent: percent).ScaleFor(width, height), 3);

    [Theory]
    [InlineData(150, 1280, 720, 1f)]
    [InlineData(200, 1280, 720, 1f)]
    [InlineData(200, 1280, 800, 1f)]
    [InlineData(200, 1600, 900, 1.25f)]
    [InlineData(125, 1599, 900, 1f)]
    [InlineData(125, 1600, 899, 1f)]
    public void ASmallWindow_LowersTheScaleToFit(int percent, int width, int height, float expected) =>
        Assert.Equal(expected, new InterfaceSettings(UiScalePercent: percent).ScaleFor(width, height), 3);

    [Theory]
    [InlineData(719, new[] { 100 })]
    [InlineData(720, new[] { 100 })]
    [InlineData(899, new[] { 100 })]
    [InlineData(900, new[] { 100, 125 })]
    [InlineData(1079, new[] { 100, 125 })]
    [InlineData(1080, new[] { 100, 125, 150 })]
    [InlineData(1439, new[] { 100, 125, 150 })]
    [InlineData(1440, new[] { 100, 125, 150, 200 })]
    [InlineData(2560, new[] { 100, 125, 150, 200 })]
    public void AvailableScales_StartAtTheirMinimumVerticalResolution(int height, int[] expected) =>
        Assert.Equal(expected, InterfaceSettings.UiScalesForWindow(1600, height));

    [Fact]
    public void WindowedHeightBounds_Are720Through2560Pixels() =>
        Assert.Equal((720, 2560), (InterfaceSettings.MinWindowHeight, InterfaceSettings.MaxWindowHeight));

    [Theory]
    [InlineData(200, 1920, 720, 1f)]
    [InlineData(200, 1920, 1080, 1.5f)]
    [InlineData(200, 1920, 1440, 2f)]
    [InlineData(150, 1280, 1080, 4f / 3)] // the width remains the limit
    public void TheEffectiveScale_UsesAvailableHeightWithoutBreakingWidthSafety(int percent, int width, int height, float expected) =>
        Assert.Equal(expected, new InterfaceSettings(UiScalePercent: percent).ScaleFor(width, height), 3);

    [Fact]
    public void ResizingDownAndBackUp_DoesNotChangeThePreferredScale()
    {
        var settings = new InterfaceSettings(UiScalePercent: 200);

        Assert.Equal(1f, settings.ScaleFor(1920, 720));
        Assert.Equal(1.25f, settings.ScaleFor(1600, 900));
        Assert.Equal([100, 150], InterfaceSettings.UiScalesForWindow(1599, 1080));
        Assert.Equal([100, 150, 200], InterfaceSettings.UiScalesForWindow(1599, 1440));
        Assert.Equal(1.5f, settings.ScaleFor(1920, 1080));
        Assert.Equal(2f, settings.ScaleFor(1920, 1440));
        Assert.Equal(200, settings.UiScalePercent);
    }

    [Fact]
    public void AWindowSmallerThanTheHud_StaysAt100Percent() =>
        Assert.Equal(1f, new InterfaceSettings(UiScalePercent: 200).ScaleFor(800, 450));

    [Fact]
    public void AScaleOutsideTheRange_IsNormalizedFirst() =>
        Assert.Equal(2f, new InterfaceSettings(UiScalePercent: 400).ScaleFor(3840, 2160));

    [Fact]
    public void EditorScales_MatchTheGameAndLegacyValuesNormalizeToTheNearestSupportedScale()
    {
        Assert.Equal(InterfaceSettings.UiScales, EternalWars.Core.Domain.Editing.EditorPreferences.UiScales);
        Assert.Equal(150, new EternalWars.Core.Domain.Editing.EditorPreferences { UiScalePercent = 175 }.Normalized().UiScalePercent);
        Assert.Equal(125, new EternalWars.Core.Domain.Editing.EditorPreferences { UiScalePercent = 125 }.Normalized().UiScalePercent);
    }
}
