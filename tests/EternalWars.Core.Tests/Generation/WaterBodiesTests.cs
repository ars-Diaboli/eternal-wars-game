using EternalWars.Core.Data.Templates;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Generation;

namespace EternalWars.Core.Tests.Generation;

/// <summary>Stage 6c of the generator (ADR-478): the scenery's lakes become deep water, except on snow, where the frozen model stays.</summary>
public class WaterBodiesTests
{
    [Theory]
    [InlineData("duel", 72, 4UL)]
    [InlineData("frostheart", 96, 3UL)]
    [InlineData("twin-vales", 96, 3UL)]
    public void ALakeBecomesWater_UnlessItLiesOnSnow(string key, int size, ulong seed)
    {
        var generated = MapGenerator.Generate(BuiltInTemplates.Find(key)!, size, seed);
        var map = generated.Map;

        foreach (var lake in generated.Objects.Where(o => o.Kind == MapObjectKind.Scenery && WaterBodies.IsWater(o.Definition)))
        {
            Assert.Contains(lake.OccupiedCells(), c => c.Cell == FootprintCell.Blocked && map.Contains(c.Position) && map.GetTerrain(c.Position) == TerrainType.Snow);
        }
    }

    [Fact]
    public void TheLakes_AreWaterOnTheMap_WithTheirBedsShaped()
    {
        var lakes = 0;
        foreach (var seed in Enumerable.Range(1, 6).Select(s => (ulong)s))
        {
            var map = MapGenerator.Generate(BuiltInTemplates.Find("duel")!, 72, seed).Map;
            var water = map.Positions(0).Where(p => map.GetTerrain(p) == TerrainType.Water).ToList();
            lakes += water.Count;

            // Deep water's corners lie under the surface, the waterline at it.
            foreach (var tile in water)
            {
                foreach (var (cx, cy) in new[] { (tile.X, tile.Y), (tile.X + 1, tile.Y), (tile.X, tile.Y + 1), (tile.X + 1, tile.Y + 1) })
                {
                    Assert.True(map.GetCorner(0, cx, cy) <= ReliefLimits.SeaLevel);
                }
            }
        }

        Assert.True(lakes > 0, "no lake on six duel maps");
    }
}
