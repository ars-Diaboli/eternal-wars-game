using System.Numerics;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;

namespace EternalWars.Core.Tests.Domain;

public class GroundCoverTests
{
    private static GrassPatch[] Grass(AdventureMap map, MapPosition tile, bool occupied = false)
    {
        Span<GrassPatch> output = stackalloc GrassPatch[GroundCover.MaxGrass];
        return output[..GroundCover.Grass(map, tile, occupied, output)].ToArray();
    }

    private static Vector2[] Vine(AdventureMap map, MapPosition tile, Dictionary<MapPosition, int>? occupied = null)
    {
        Span<Vector2> output = stackalloc Vector2[GroundCover.MaxPoints];
        return output[..GroundCover.Vine(map, tile, occupied ?? [], output)].ToArray();
    }

    [Fact]
    public void Meadows_HaveQuietAndDensePatchesWithRepeatableRoots()
    {
        var map = new AdventureMap(32, 32, levels: 2);
        var counts = new List<int>();
        foreach (var tile in map.Positions(0))
        {
            var patches = Grass(map, tile);
            counts.Add(patches.Length);
            Assert.Equal(patches, Grass(map, tile));
            Assert.All(patches, patch =>
            {
                Assert.InRange(patch.X - tile.X, -0.5f, 0.5f);
                Assert.InRange(patch.Y - tile.Y, -0.5f, 0.5f);
                Assert.InRange(patch.Shade, 0f, 1f);
                Assert.InRange(patch.Size, 0.45f, 1.35f);
            });
        }

        Assert.Contains(0, counts);
        Assert.True(counts.Max() >= 12);
        Assert.InRange(counts.Average(), 4, 9);
        Assert.NotEqual(map.Positions(0).SelectMany(p => Grass(map, p)), map.Positions(1).SelectMany(p => Grass(map, p)));
        var dry = new AdventureMap(32, 32, fill: TerrainType.Rough);
        Assert.InRange(dry.Positions(0).Sum(p => Grass(dry, p).Length), 1, counts.Sum() / 3);
    }

    [Theory]
    [InlineData(TerrainType.Water)]
    [InlineData(TerrainType.ShallowWater)]
    [InlineData(TerrainType.Rock)]
    [InlineData(TerrainType.Sand)]
    [InlineData(TerrainType.Snow)]
    [InlineData(TerrainType.Ice)]
    [InlineData(TerrainType.Lava)]
    [InlineData(TerrainType.CoalMine)]
    [InlineData(TerrainType.Subterranean)]
    public void UnsuitableGround_GrowsNeitherGrassNorVines(TerrainType terrain)
    {
        var map = new AdventureMap(16, 16, fill: terrain);
        Assert.All(map.Positions(0), tile =>
        {
            Assert.Empty(Grass(map, tile));
            Assert.Empty(Vine(map, tile));
        });
    }

    [Fact]
    public void RoadsRiversAndKnownObjects_ClearTheGrass()
    {
        var map = TestWorld.Create("A..........B", "............", "............").Map;
        var full = map.Positions(0).Where(tile => Grass(map, tile).Length > 0).Take(3).ToArray();
        map.SetRoad(full[0], RoadType.Dirt);
        map.SetRiver(full[1], RiverType.Clear);
        Assert.Empty(Grass(map, full[0]));
        Assert.Empty(Grass(map, full[1]));
        Assert.Empty(Grass(map, full[2], true));
        Assert.NotEmpty(Grass(map, full[2]));
        Assert.Empty(Grass(map, new MapPosition(-1, 0)));
    }

    [Fact]
    public void Runners_CrossChunkBoundariesAndStopAtAnEditOrRememberedObject()
    {
        var map = new AdventureMap(48, 48, fill: TerrainType.ForestFloor);
        static MapPosition Tile(Vector2 p) => new((int)MathF.Floor(p.X + 0.5f), (int)MathF.Floor(p.Y + 0.5f));
        var runners = map.Positions(0).Select(p => (Root: p, Points: Vine(map, p))).Where(r => r.Points.Length > 0).ToArray();
        Assert.All(runners, r => Assert.All(r.Points, point =>
        {
            var tile = Tile(point);
            Assert.True(map.Contains(tile));
            Assert.InRange(Math.Abs(tile.X - r.Root.X), 0, GroundCover.Reach);
            Assert.InRange(Math.Abs(tile.Y - r.Root.Y), 0, GroundCover.Reach);
        }));

        var (root, path) = runners.First(r => r.Points.Select(Tile).Distinct().Count() >= 3 && Tile(r.Points[^1]).X / 16 != r.Root.X / 16);
        var end = Tile(path[^1]);
        var clipped = Vine(map, root, new() { [end] = 1 });
        Assert.True(clipped.Length < path.Length);
        Assert.Equal(path[..clipped.Length], clipped);
        Assert.DoesNotContain(end, clipped.Select(Tile));
        Assert.Empty(Vine(map, root, new() { [root] = 1 }));
        Assert.Equal(path, Vine(map, root));

        map.SetRoad(end, RoadType.Dirt);
        Assert.Equal(clipped, Vine(map, root));
        map.SetRoad(end, RoadType.None);
        map.SetRiver(end, RiverType.Clear);
        Assert.Equal(clipped, Vine(map, root));
        map.SetRiver(end, RiverType.None);
        map.SetTerrain(end, TerrainType.Lava);
        Assert.Equal(clipped, Vine(map, root));
        map.SetTerrain(end, TerrainType.ForestFloor);
        Assert.Equal(path, Vine(map, root));
    }

    [Fact]
    public void AmbientPlants_FitTheGroundAndLeaveCutTimberOut()
    {
        foreach (var terrain in Enum.GetValues<TerrainType>())
        {
            if (GroundClutter.Look(terrain) is not { } look)
            {
                continue;
            }

            foreach (var (kind, _) in look.Kinds)
            {
                if (kind != ClutterKind.Pebbles)
                {
                    Assert.NotEmpty(GroundCover.Models(terrain, kind));
                }
            }
        }

        Assert.DoesNotContain("clutter_split_firewood", GroundCover.Models(TerrainType.ForestFloor, ClutterKind.Tuft));
        Assert.DoesNotContain("clutter_white_water_lily", GroundCover.Models(TerrainType.Swamp, ClutterKind.Reed));
        Assert.Contains("clutter_white_water_lily", GroundCover.Models(TerrainType.ShallowWater, ClutterKind.Reed));
        Assert.DoesNotContain("clutter_fox_skull", GroundCover.Models(TerrainType.Dirt, ClutterKind.Pebbles));
        Assert.DoesNotContain("clutter_frost_ridge", GroundCover.Models(TerrainType.RockyGround, ClutterKind.Pebbles));
        Assert.DoesNotContain("clutter_sand_shells", GroundCover.Models(TerrainType.Sand, ClutterKind.Pebbles));
        Assert.Contains("clutter_sand_shells", GroundCover.Models(TerrainType.Beach, ClutterKind.Pebbles));
        Assert.DoesNotContain(GroundClutter.Look(TerrainType.Beach)!.Value.Kinds, k => k.Kind == ClutterKind.Reed);
        Assert.All(GroundClutter.Look(TerrainType.Lava)!.Value.Kinds, k => Assert.Equal(ClutterKind.Pebbles, k.Kind));
    }
}
