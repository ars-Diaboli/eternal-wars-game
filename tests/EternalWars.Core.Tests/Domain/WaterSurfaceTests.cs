using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Presentation;

namespace EternalWars.Core.Tests.Domain;

public class WaterSurfaceTests
{
    [Theory]
    [InlineData(TerrainType.Highlands, WaterSurface.Temperate)]
    [InlineData(TerrainType.Lava, WaterSurface.Lava)]
    [InlineData(TerrainType.Wasteland, WaterSurface.Acid)]
    [InlineData(TerrainType.Subterranean, WaterSurface.Subterranean)]
    [InlineData(TerrainType.CursedLands, WaterSurface.Cursed)]
    [InlineData(TerrainType.Swamp, WaterSurface.Swamp)]
    [InlineData(TerrainType.Beach, WaterSurface.Tropical)]
    [InlineData(TerrainType.ForestFloor, WaterSurface.Pond)]
    public void TheBankSelectsOneStyleThroughTheShallowsAndDryRim(TerrainType bank, WaterSurface expected)
    {
        var map = TestWorld.Create("....", ".~~.", "....").Map;
        foreach (var p in map.Positions(0).Where(p => map.GetTerrain(p) != TerrainType.Water))
        {
            map.SetTerrain(p, bank);
        }

        Assert.All(WaterSurfaces.ForLevel(map, 0, []), b => Assert.Equal((byte)expected, b));
    }

    [Fact]
    public void SceneryBreaksASplitShoreAndMovingItChangesTheChoice()
    {
        var map = TestWorld.Create("ss.", "s~.", "s..").Map;
        var reeds = new Scenery(new(1), MapObjectCatalog.Default.Get("scenery.marsh.reed-shingle"), new(0, 0));
        Assert.Equal((byte)WaterSurface.Swamp, WaterSurfaces.ForLevel(map, 0, [reeds])[4]);
        Assert.Equal((byte)WaterSurface.Temperate, WaterSurfaces.ForLevel(map, 0, [])[4]);
    }

    [Fact]
    public void AChannelJoinsTwoBodiesAndWalkableShallowsNeverLookMolten()
    {
        var map = TestWorld.Create("llllsss", "l~~l~~s", "lllllss").Map;
        var split = WaterSurfaces.ForLevel(map, 0, []);
        Assert.Equal((byte)WaterSurface.Lava, split[8]);
        Assert.Equal((byte)WaterSurface.Swamp, split[12]);
        map.SetTerrain(new(3, 1), TerrainType.Water);
        Assert.All(WaterSurfaces.ForLevel(map, 0, []), b => Assert.Equal((byte)WaterSurface.Lava, b));
        map.SetTerrain(new(3, 1), TerrainType.ShallowWater);
        Assert.DoesNotContain((byte)WaterSurface.Lava, WaterSurfaces.ForLevel(map, 0, []));
    }

    [Fact]
    public void OpenWaterUsesItsLevelAndLargeGrassLakesKeepWaves()
    {
        var map = TestWorld.CreateLevels([".~~~~~~~."], ["~~~~~~~~~"]).Map;
        Assert.All(WaterSurfaces.ForLevel(map, 0, []), b => Assert.Equal((byte)WaterSurface.Temperate, b));
        Assert.All(WaterSurfaces.ForLevel(map, 1, []), b => Assert.Equal((byte)WaterSurface.Subterranean, b));
    }
}
