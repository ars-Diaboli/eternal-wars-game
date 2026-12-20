using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Settings;

namespace EternalWars.Core.Tests.Domain;

public class MapResolutionTests
{
    private static void Frames(MapResolution resolution, double gpu, int count = 180)
    {
        for (var i = 0; i < count; i++) resolution.Observe(gpu);
    }

    [Theory]
    [InlineData(MapScaling.Auto, true, 0.5f)]
    [InlineData(MapScaling.Auto, false, 0.75f)]
    [InlineData(MapScaling.Fixed, true, 0.75f)]
    [InlineData(MapScaling.Dynamic, false, 0.5f)]
    [InlineData(MapScaling.Fsr2, true, 0.5f)]
    public void LowAt1080pUsesTheRequestedPolicy(MapScaling setting, bool integrated, float floor)
    {
        var resolution = new MapResolution();
        resolution.Configure(setting, GraphicsLevel.Low, integrated, 1080, 0);
        Assert.Equal(0.75f, resolution.Scale);
        Frames(resolution, 80);
        Assert.Equal(floor, resolution.Scale);
        Frames(resolution, 8, 320);
        Assert.Equal(0.75f, resolution.Scale);
    }

    [Fact]
    public void ASpikeAndInvalidGpuSamplesLeaveThePresetAlone()
    {
        var resolution = new MapResolution();
        resolution.Configure(MapScaling.Dynamic, GraphicsLevel.High, false, 1440, 30);
        Assert.Equal(1000d / 30, resolution.TargetMs);
        Frames(resolution, 28);
        Assert.False(resolution.Observe(2500));
        Frames(resolution, double.NaN);
        Frames(resolution, double.PositiveInfinity);
        Frames(resolution, 0);
        Assert.Equal(1, resolution.Scale);
    }

    [Fact]
    public void RecoveryWaitsForRoomForTheNextPixelCount()
    {
        var resolution = new MapResolution();
        resolution.Configure(MapScaling.Dynamic, GraphicsLevel.Medium, false, 1080, 120);
        Frames(resolution, 20, 40);
        Assert.Equal(0.875f, resolution.Scale);
        Frames(resolution, 13, 420);
        Assert.Equal(0.875f, resolution.Scale);
        Frames(resolution, 8, 120);
        Assert.Equal(0.875f, resolution.Scale);
        Frames(resolution, 8, 120);
        Assert.Equal(1, resolution.Scale);
    }

    [Fact]
    public void HighAndSmallWindowsKeepTheirMinimumDetail()
    {
        var resolution = new MapResolution();
        resolution.Configure(MapScaling.Fsr2, GraphicsLevel.High, true, 1440, 0);
        Assert.Equal(0.75f, resolution.Scale);
        Frames(resolution, 90);
        Assert.Equal(2f / 3, resolution.Scale);
        resolution.Configure(MapScaling.Dynamic, GraphicsLevel.Low, true, 720, 0);
        Frames(resolution, 90);
        Assert.Equal(0.75f, resolution.Scale);
    }
}
