using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;

namespace EternalWars.Core.Tests.Domain;

/// <summary>The corner heights the 3D view draws (ADR-478): gentle steps evened out, larger ones kept, the shoreline rounded.</summary>
public class ShownReliefTests
{
    [Fact]
    public void AGentleSlope_StoredInTerraces_IsShownEven()
    {
        // 8, 8, 9, 9, 10, 10, …: the stored steps of a slope of half an eighth a corner.
        var map = new AdventureMap(12, 4);
        for (var cy = 0; cy <= 4; cy++)
        {
            for (var cx = 0; cx <= 12; cx++)
            {
                map.SetCorner(0, cx, cy, 8 + (cx / 2));
            }
        }

        var shown = Enumerable.Range(0, 13).Select(cx => ShownRelief.At(map, 0, cx, 2)).ToList();

        // Inside (away from the map's edges) each corner rises by half an eighth: no flats and steps.
        for (var cx = 3; cx <= 10; cx++)
        {
            Assert.Equal(0.5f, shown[cx] - shown[cx - 1], 3);
        }
    }

    [Fact]
    public void AStepLargerThanTheThreshold_IsKept()
    {
        var map = new AdventureMap(8, 3);
        for (var cy = 0; cy <= 3; cy++)
        {
            for (var cx = 4; cx <= 8; cx++)
            {
                map.SetCorner(0, cx, cy, ShownRelief.Threshold + 1);
            }
        }

        for (var cx = 0; cx <= 8; cx++)
        {
            Assert.Equal(map.GetCorner(0, cx, 1), ShownRelief.At(map, 0, cx, 1));
        }
    }

    [Fact]
    public void WaterAndRock_KeepTheirStoredHeights()
    {
        var map = new AdventureMap(9, 3);
        for (var y = 0; y < 3; y++)
        {
            for (var x = 0; x < 3; x++)
            {
                map.SetTerrain(new MapPosition(x, y), TerrainType.Water);
                map.SetTerrain(new MapPosition(x + 6, y), TerrainType.Rock);
            }
        }

        ReliefShaper.FromTerrain(map);

        foreach (var cx in new[] { 0, 1, 2, 7, 8, 9 })
        {
            Assert.Equal(map.GetCorner(0, cx, 1), ShownRelief.At(map, 0, cx, 1));
        }
    }

    [Fact]
    public void TheShoreline_BulgesIntoTheWaterAtAPointOfLand_AndIntoTheLandAtABay()
    {
        // A bay of water poking into the land from the left, and land poking into the water on the right.
        var map = Sketch(
            "........~~~~~~~~",
            "~~~.....~~~~~~~~",
            "........~~~.....",
            "........~~~~~~~~",
            "........~~~~~~~~");
        ReliefShaper.FromTerrain(map);

        Assert.Equal(ReliefLimits.SeaLevel, map.GetCorner(0, 3, 2)); // stored on the sea level, both
        Assert.Equal(ReliefLimits.SeaLevel, map.GetCorner(0, 11, 3));
        Assert.True(ShownRelief.At(map, 0, 3, 2) > 0); // the bay's tip: little water round it, the waterline curves inside it
        Assert.True(ShownRelief.At(map, 0, 11, 3) < 0); // the point's tip: much water round it, the land rounds off under the surface
    }

    [Fact]
    public void AChange_IsShownAtOnce()
    {
        var map = new AdventureMap(4, 4);
        Assert.Equal(0f, ShownRelief.At(map, 0, 2, 2));

        map.SetCorner(0, 2, 2, 24);

        Assert.Equal(24f, ShownRelief.At(map, 0, 2, 2));
    }

    private static AdventureMap Sketch(params string[] rows)
    {
        var map = new AdventureMap(rows[0].Length, rows.Length);
        for (var y = 0; y < rows.Length; y++)
        {
            for (var x = 0; x < rows[y].Length; x++)
            {
                map.SetTerrain(new MapPosition(x, y), rows[y][x] == '~' ? TerrainType.Water : TerrainType.Grass);
            }
        }

        return map;
    }
}
