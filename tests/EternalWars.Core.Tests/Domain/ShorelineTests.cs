using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;

namespace EternalWars.Core.Tests.Domain;

public class ShorelineTests
{
    [Fact]
    public void FlatDiagonalBeach_TheWaterlineCutsAcrossTileCorners()
    {
        var map = new AdventureMap(18, 18, fill: TerrainType.Beach);
        foreach (var tile in map.Positions(0).Where(tile => tile.X + tile.Y >= 17))
        {
            map.SetTerrain(tile, TerrainType.ShallowWater);
        }

        // A diagonal shore should follow x + y = 16.5 even between centres.
        // Sample both sides at a finer interval than the rendered mesh.
        for (var i = 0; i <= 192; i++)
        {
            var x = 2f + (i / 16f);
            Assert.True(LandscapeSurface.HeightAt(map, 0, x, 16.35f - x) > -0.01f);
            Assert.True(LandscapeSurface.HeightAt(map, 0, x, 16.65f - x) < -0.01f);
        }
    }

    [Theory]
    [InlineData(TerrainType.Water, TerrainType.Beach)]
    [InlineData(TerrainType.Beach, TerrainType.ShallowWater)]
    public void SmoothingPreservesAnIsolatedIslandOrPondAndMatchesPartialUpdates(TerrainType field, TerrainType centre)
    {
        var map = new AdventureMap(12, 12, fill: field);
        for (var y = 1; y < 12; y += 3)
        {
            for (var x = 1; x < 12; x += 3)
            {
                map.SetTerrain(new MapPosition(x, y), centre);
            }
        }

        foreach (var tile in map.Positions(0))
        {
            Assert.Equal(map.GetTerrain(tile) == TerrainType.Beach, LandscapeSurface.HeightAt(map, 0, tile.X, tile.Y) > -0.01f);
        }

        var part = LandscapeSurface.Grid(map, 0, -0.5f, -0.5f, 0.25f, 5, 6, 12, 15);
        for (var y = 0; y < 15; y++)
        {
            for (var x = 0; x < 12; x++)
            {
                Assert.Equal(LandscapeSurface.HeightAt(map, 0, (x + 3) * 0.25f, (y + 4) * 0.25f), part[x, y], 5);
            }
        }
    }
}
