using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Presentation;

namespace EternalWars.Core.Tests.Battles;

public class BattleGroundPatternTests
{
    private static readonly MapPosition Location = new(7, 9);
    private const int Columns = 30;

    [Fact]
    public void HaulRutsLeadOutOfThePithead()
    {
        var mine = new BattleLandscape(TerrainType.CoalMine, Location, Columns, false, null);
        var ground = mine.Ground;
        var (start, slope) = ground.LandmarkTrail;
        Assert.Equal(mine.LandmarkZ, start + BattleLandscape.LandmarkX * slope, 5);
        var pixels = ground.Raster();
        var x = BattleLandscape.LandmarkX + 1.1f;
        var centre = start + x * slope;
        foreach (var rut in new[] { -0.31f, 0.31f })
            Assert.True(pixels[Pixel(ground, x, centre + rut) + 2] > 170);
    }

    [Fact]
    public void BareBeachCollectsLoosePebblesAlongTheWaterline()
    {
        var beach = new BattleLandscape(TerrainType.Beach, Location, Columns, false, null);
        Assert.Contains(beach.Surround(true), p => p.Pressed);
        foreach (var prop in beach.Surround(false).Where(p => p.Pressed))
        {
            Assert.Equal(beach.Art.Litter, prop.Model);
            Assert.InRange(prop.Z, -1f, 0.75f);
        }
    }

    [Theory]
    [InlineData(TerrainType.Snow)]
    [InlineData(TerrainType.Ice)]
    [InlineData(TerrainType.Sand)]
    public void DriftsReachPastTheRockWithoutStretchingItsContactShadow(TerrainType terrain)
    {
        var rock = new BattleObstacle(1, new(8, 6), ObstacleClass.Small);
        var ground = new BattleLandscape(terrain, Location, Columns, false, null, [rock]).Ground;
        var pixels = ground.Raster();
        Assert.True(pixels[Pixel(ground, 4.5f, 3.5f)] > 240);
        for (var z = 2f; z <= 5; z += 0.125f)
            Assert.Equal(0, pixels[Pixel(ground, 7, z)]);

        // The direction of the wind can vary from field to field.
        Assert.Contains(Enumerable.Range(0, 25), i => pixels[Pixel(ground, 7, 2 + i * 0.125f) + 1] > 100);
    }

    [Theory]
    [InlineData(TerrainType.Swamp)]
    [InlineData(TerrainType.ShallowWater)]
    [InlineData(TerrainType.Tundra)]
    [InlineData(TerrainType.Lava)]
    [InlineData(TerrainType.Dirt)]
    public void PressedPlantsFollowTheCurvingShelterAtBothDensities(TerrainType terrain)
    {
        var land = new BattleLandscape(terrain, Location, Columns, false, null);
        var pixels = land.Ground.Raster();
        var full = land.Surround(false).Where(p => p.Pressed).ToHashSet();
        var sparse = land.Surround(true).Where(p => p.Pressed).ToHashSet();
        Assert.True(sparse.IsProperSubsetOf(full));
        Assert.Contains(sparse, p => p.Model == land.Art.Tuft);
        foreach (var prop in full.Where(p => p.Model == land.Art.Tuft))
            Assert.True(pixels[Pixel(land.Ground, prop.X, prop.Z) + 1] > 0);
    }

    private static int Pixel(BattleGroundPattern ground, float x, float z)
    {
        const float margin = BattleGroundPattern.Margin;
        var u = (int)((x + margin) * ground.Width / (Columns * BattleLandscape.CellSize + 2 * margin));
        var v = (int)((z + margin) * ground.Height / (BattleState.Height * BattleLandscape.CellSize + 2 * margin));
        return (v * ground.Width + u) * 3;
    }
}
