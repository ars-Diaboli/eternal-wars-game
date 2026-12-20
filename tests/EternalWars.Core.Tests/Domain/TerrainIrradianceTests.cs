using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Presentation;

namespace EternalWars.Core.Tests.Domain;

public class TerrainIrradianceTests
{
    private static readonly Rgb[] Colours = [new(0, 1, 0), new(1, 0, 0)];

    [Fact]
    public void FlatGroundReturnsItsColourWithAnOpenSkyEvenAtEdges()
    {
        var map = TestWorld.Create(".....", ".....", ".....").Map;
        var grid = new TerrainIrradiance(map, Colours);
        grid.Update(0, _ => true, CornerArea.Whole(map));
        Assert.Equal(3, grid.Width);
        Assert.Equal(2, grid.Height);
        Assert.All(grid.Rgba.Chunk(4), probe => Assert.Equal(new byte[] { 0, 255, 0, 0 }, probe));
    }

    [Fact]
    public void ARevealAddsBounceAndScreensSkyWithoutLeavingLightForTheNextViewer()
    {
        var map = TestWorld.Create("..d..").Map;
        map.SetCorner(0, 3, 0, 16);
        map.SetCorner(0, 3, 1, 16);
        var grid = new TerrainIrradiance(map, Colours);
        grid.Update(0, p => p.X < 2, CornerArea.Whole(map));
        var before = grid.Rgba.ToArray();
        Assert.Equal(0, before[0]);
        Assert.Equal(0, before[3]);
        Assert.All(before.Skip(4), value => Assert.Equal(0, value));

        grid.Update(0, p => p.X <= 2, CornerArea.Of([new MapPosition(2, 0)]));
        Assert.True(grid.Rgba[0] > 0);
        Assert.True(grid.Rgba[3] > 0);
        grid.Update(0, p => p.X < 2, CornerArea.Whole(map));
        Assert.Equal(before, grid.Rgba);
    }

    [Fact]
    public void LocalPaintAndReliefMatchFreshProbesAndRespectTheActiveLevel()
    {
        var map = TestWorld.CreateLevels([".........."], ["dddddddddd"]).Map;
        var grid = new TerrainIrradiance(map, Colours);
        grid.Update(0, _ => true, CornerArea.Whole(map));
        map.SetTerrain(new MapPosition(4, 0), TerrainType.Dirt);
        map.SetCorner(0, 5, 1, 12);
        grid.Update(0, _ => true, new CornerArea(4, 0, 5, 1));
        var fresh = new TerrainIrradiance(map, Colours);
        fresh.Update(0, _ => true, CornerArea.Whole(map));
        Assert.Equal(fresh.Rgba, grid.Rgba);
        grid.Update(1, _ => true, CornerArea.Whole(map));
        Assert.All(grid.Rgba.Chunk(4), probe => Assert.Equal(new byte[] { 255, 0, 0, 0 }, probe));
    }

    [Fact]
    public void LowSunLeavesTheSkyContributionAndLessDirectLightToBounce()
    {
        var light = MapLighting.For(WeekLight.Day, Atmospheres.Neutral, false);
        var horizon = TerrainIrradiance.Incident(light, 0f);
        Assert.Equal(light.Sky.Times(0.24f * light.SkyEnergy), horizon);
        Assert.True(TerrainIrradiance.Incident(light, 55f).R > horizon.R);
    }
}
