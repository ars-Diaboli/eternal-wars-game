using System.Numerics;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;

namespace EternalWars.Core.Tests.Domain;

public class GroundTrailTests
{
    private static (TrailKind Kind, Vector2[] Points) Trace(AdventureMap map, MapPosition tile,
        CoverSite site = default, Community community = default, Dictionary<MapPosition, int>? occupied = null,
        Func<MapPosition, bool>? explored = null)
    {
        Span<Vector2> points = stackalloc Vector2[GroundTrails.MaxPoints];
        var count = GroundTrails.Trace(map, tile, site, community, occupied ?? [], points, out var kind, explored);
        return (kind, points[..count].ToArray());
    }

    [Fact]
    public void AGravelFan_FollowsTheSlopeAcrossAChunkAndStopsAtTheFirstEdit()
    {
        var map = TestWorld.Create(Enumerable.Repeat(new string('r', 48), 32).ToArray()).Map;
        var site = new CoverSite { Slope = 0.18f, DownX = 1 };
        var community = new Community(Habitat.Gravel, 1);
        var fan = map.Positions(0).Where(tile => tile.X < 16)
            .Select(tile => (Tile: tile, Path: Trace(map, tile, site, community).Points))
            .First(f => f.Path.Length > 0 && f.Path[^1].X > 16.5f);
        var (origin, path) = fan;
        var last = new MapPosition((int)MathF.Floor(path[^1].X + 0.5f), (int)MathF.Floor(path[^1].Y + 0.5f));
        Assert.All(path.Zip(path.Skip(1)), pair => Assert.True(pair.First.X < pair.Second.X));
        Assert.InRange(path.Length, 4, GroundTrails.MaxPoints);
        Assert.InRange(last.X - origin.X, 2, GroundTrails.Reach);
        Assert.Equal(path, Trace(map, origin, site, community).Points);
        Assert.Empty(Trace(map, origin, site, community, new() { [origin] = 1 }).Points);

        var clipped = Trace(map, origin, site, community, new() { [last] = 1 }).Points;
        Assert.True(clipped.Length < path.Length);
        Assert.Equal(path[..clipped.Length], clipped);
        Assert.Equal(clipped, Trace(map, origin, site, community, explored: p => p != last).Points);
        map.SetRoad(last, RoadType.Dirt);
        Assert.Equal(clipped, Trace(map, origin, site, community).Points);
        map.SetRoad(last, RoadType.None);
        map.SetRiver(last, RiverType.Muddy);
        Assert.Equal(clipped, Trace(map, origin, site, community).Points);
        map.SetRiver(last, RiverType.None);
        map.SetTerrain(last, TerrainType.Lava);
        Assert.Equal(clipped, Trace(map, origin, site, community).Points);
        map.SetTerrain(last, TerrainType.Rough);
        Assert.Equal(path, Trace(map, origin, site, community).Points);

        // A bank rising by one eighth of a tile per cell is gentle enough for plants.
        // Loose gravel still stops at the foot of the bank instead of running uphill.
        for (var y = 0; y <= map.Height; y++)
        {
            map.SetCorner(0, last.X, y, 1);
            map.SetCorner(0, last.X + 1, y, 1);
        }

        var uphill = Trace(map, origin, site, community).Points;
        Assert.True(uphill.Length < path.Length);
        Assert.Equal(path[..uphill.Length], uphill);
    }

    [Fact]
    public void Roots_StartAgainstKnownWoodsAndGrowOutIntoTheClearing()
    {
        var map = TestWorld.Create(Enumerable.Repeat("............", 48).ToArray()).Map;
        var count = 0;
        foreach (var tile in map.Positions(0).Where(p => p.X == 1))
        {
            var woods = tile.Offset(-1, 0);
            var scenery = new Dictionary<MapPosition, CoverEdge> { [woods] = CoverEdge.Woods };
            var occupied = new Dictionary<MapPosition, int> { [woods] = 1 };
            var site = CoverSite.At(map, tile, occupied, scenery);
            var (kind, path) = Trace(map, tile, site, occupied: occupied);
            if (kind == TrailKind.Root && path.Length > 0)
            {
                count++;
                Assert.InRange(path[0].X, 0.65f, 0.75f);
                Assert.All(path.Zip(path.Skip(1)), pair => Assert.True(pair.First.X < pair.Second.X));
                var hidden = CoverSite.At(map, tile, occupied, scenery, p => p != woods);
                Assert.Empty(Trace(map, tile, hidden, explored: p => p != woods).Points);
            }
        }

        Assert.True(count > 0);
    }

    [Fact]
    public void Wrack_FollowsTheWaterlineAndLeavesAnInlandBeachClear()
    {
        var map = new AdventureMap(64, 6, fill: TerrainType.Beach);
        for (var x = 0; x < map.Width; x++)
        {
            map.SetTerrain(new MapPosition(x, 0), TerrainType.Water);
        }

        var occupied = new Dictionary<MapPosition, int>();
        var scenery = new Dictionary<MapPosition, CoverEdge>();
        var wrack = 0;
        foreach (var tile in map.Positions(0))
        {
            var site = CoverSite.At(map, tile, occupied, scenery);
            var (kind, path) = Trace(map, tile, site);
            if (path.Length == 0)
            {
                continue;
            }

            wrack++;
            Assert.Equal(1, tile.Y);
            Assert.Equal(TrailKind.Wrack, kind);
            Assert.All(path, point => Assert.True(point.Y > 0.65f));
            Assert.True(MathF.Abs(path[^1].X - path[0].X) > MathF.Abs(path[^1].Y - path[0].Y));
            Assert.Empty(Trace(map, tile, site, explored: _ => false).Points);
        }

        Assert.True(wrack > 0);
    }

    [Theory]
    [InlineData(TerrainType.CursedLands, TrailKind.Thorn, null)]
    [InlineData(TerrainType.CoalMine, TrailKind.Timber, null)]
    [InlineData(TerrainType.Subterranean, TrailKind.DeadRoot, null)]
    [InlineData(TerrainType.Sand, TrailKind.DeadRoot, TrailKind.Straw)]
    [InlineData(TerrainType.Wasteland, TrailKind.DeadRoot, TrailKind.Straw)]
    public void SpecialistGround_UsesItsOwnSparseDebris(TerrainType terrain, TrailKind first, TrailKind? second)
    {
        var map = new AdventureMap(32, 32, fill: terrain);
        var paths = map.Positions(0).Select(p => Trace(map, p)).Where(t => t.Points.Length > 0).ToArray();
        Assert.InRange(paths.Length, 1, 150);
        TrailKind[] expected = second is { } another ? [first, another] : [first];
        Assert.Equal(expected.Order(), paths.Select(t => t.Kind).Distinct().Order());
    }
}
