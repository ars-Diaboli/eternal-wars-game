using EternalWars.Core.Data.Templates;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Generation;

namespace EternalWars.Core.Tests.Generation;

/// <summary>
/// Stage 6c of the generator (ADR-478): the scenery's lakes become deep water, except on snow, where the frozen model stays; some are ringed by
/// cliffs, the others by beaches (ADR-483).
/// </summary>
public class WaterBodiesTests
{
    [Fact]
    public void GeneratedWaterVariesByRegionAndIgnoresSceneryOrder()
    {
        var styles = new HashSet<byte>();
        foreach (var key in new[] { "ffa-4", "deep-roots", "twin-vales" })
        {
            var template = BuiltInTemplates.Find(key)!;
            var generated = MapGenerator.Generate(template, template.Sizes.Min(), 1);
            var map = generated.Map;
            var scenery = generated.Objects.OfType<Scenery>();
            for (var level = 0; level < map.Levels; level++)
            {
                var result = WaterSurfaces.ForLevel(map, level, scenery);
                Assert.Equal(result, WaterSurfaces.ForLevel(map, level, scenery.Reverse()));
                foreach (var p in map.Positions(level).Where(p => map.GetTerrain(p) == TerrainType.Water))
                {
                    styles.Add(result[(p.Y * map.Width) + p.X]);
                }
            }
        }

        Assert.True(styles.Count >= 3, $"Only {styles.Count} styles on three templates");
    }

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
    public void TheLakes_AreWaterOnTheMap_WithTheirBedsShaped_UnderBeachesOrCliffs()
    {
        var (lakes, beaches, cliffs) = (0, 0, 0);
        foreach (var seed in Enumerable.Range(1, 6).Select(s => (ulong)s))
        {
            var generated = MapGenerator.Generate(BuiltInTemplates.Find("duel")!, 72, seed);
            var map = generated.Map;
            var water = map.Positions(0).Where(p => map.GetTerrain(p) == TerrainType.Water).ToList();
            lakes += water.Count;

            // Deep water's own corners lie under the surface; its shore is at it (a beach) or, round a cliff coast's water, above it (the lip).
            foreach (var tile in water)
            {
                foreach (var (cx, cy) in new[] { (tile.X, tile.Y), (tile.X + 1, tile.Y), (tile.X, tile.Y + 1), (tile.X + 1, tile.Y + 1) })
                {
                    var corner = map.GetCorner(0, cx, cy);
                    var kinds = GroundKinds.Around(map, 0, cx, cy);
                    var cliff = new[] { (cx - 1, cy - 1), (cx, cy - 1), (cx - 1, cy), (cx, cy) }
                        .Any(t => generated.CliffCoasts.Contains(new MapPosition(t.Item1, t.Item2)));
                    if (kinds.IsWater)
                    {
                        Assert.True(corner < ReliefLimits.SeaLevel);
                    }
                    else if (kinds.HasDry && cliff)
                    {
                        Assert.True(corner > ReliefLimits.SeaLevel);
                        cliffs++;
                    }
                    else if (!cliff)
                    {
                        Assert.Equal(ReliefLimits.SeaLevel, corner);
                        beaches++;
                    }
                }
            }
        }

        Assert.True(lakes > 0, "no lake on six duel maps");
        Assert.True(beaches > 0, "no beach on six duel maps");
        Assert.True(cliffs > 0, "no cliff coast on six duel maps");
    }
}
