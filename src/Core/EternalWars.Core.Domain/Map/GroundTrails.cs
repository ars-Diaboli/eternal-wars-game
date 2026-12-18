using System.Numerics;
using EternalWars.Core.Domain.Common;
using static EternalWars.Core.Domain.Map.GroundClutter;

namespace EternalWars.Core.Domain.Map;

/// <summary>Broken, walkable shapes that follow a line on the ground.</summary>
public enum TrailKind { Root, Branch, Leaves, Ivy, Gravel, Wrack, Straw, Moss, Thorn, Timber, DeadRoot }

/// <summary>
/// Draw the path from its source only. The same source on the other side of a chunk boundary, after an
/// edit or as the fog lifts, keeps the same bends until it encounters the first incompatible cell.
/// </summary>
public static class GroundTrails
{
    public const int MaxPoints = 16;

    // At most 15 steps of 0.30 plus the origin's offset of 0.33 and the half width of the trail.
    public const int Reach = 5;

    /// <summary>Count of map-space joints written to points, or zero. Occupancy and explored cells belong to one viewer.</summary>
    public static int Trace(AdventureMap map, MapPosition tile, CoverSite site, Community community,
        IReadOnlyDictionary<MapPosition, int> occupied, Span<Vector2> points, out TrailKind kind, Func<MapPosition, bool>? explored = null)
    {
        kind = default;
        if (!map.Contains(tile) || explored?.Invoke(tile) == false || !Open(map, tile, occupied.ContainsKey(tile)))
        {
            return 0;
        }

        var seed = Seed(tile) ^ 0x3C6EF372FE94F82BUL;
        var terrain = map.GetTerrain(tile);
        var choice = Pick(terrain, site, community, Unit(seed, 1));
        if (Unit(seed, 0) >= choice.Chance)
        {
            return 0;
        }

        kind = choice.Kind;
        var (start, direction) = Source(tile, site, kind, seed);
        points[0] = start;
        var limit = kind switch
        {
            TrailKind.Timber or TrailKind.DeadRoot or TrailKind.Branch => 7,
            TrailKind.Root or TrailKind.Thorn => 10,
            _ => MaxPoints,
        };
        var joints = 5 + (int)(Unit(seed, 2) * (limit - 4));
        var bend = kind switch
        {
            TrailKind.Timber or TrailKind.Branch => 0.13f,
            TrailKind.Gravel or TrailKind.Wrack or TrailKind.Straw => 0.32f,
            TrailKind.Ivy or TrailKind.Thorn => 0.95f,
            _ => 0.61f,
        };
        var phase = Unit(seed, 3) * MathF.Tau;
        var count = 1;
        var height = map.GroundHeightAt(tile.Level, start.X, start.Y);
        for (; count < joints; count++)
        {
            var draw = Mix(seed + (uint)count);
            var turn = (MathF.Sin(phase + (count * 0.91f)) * 0.78f) + ((Unit(draw, 1) - 0.5f) * 0.74f);
            var (sin, cos) = MathF.SinCos(direction + (bend * turn));
            var step = 0.24f + (0.06f * Unit(draw, 2));
            var next = points[count - 1] + (new Vector2(cos, sin) * step);
            if (!Clear(map, tile.Level, terrain, occupied, explored, points[count - 1], next))
            {
                break;
            }

            var rise = map.GroundHeightAt(tile.Level, next.X, next.Y);
            if (MathF.Abs(rise - height) > step * 0.7f || (kind == TrailKind.Gravel && rise - height > 0.025f))
            {
                break;
            }

            points[count] = next;
            height = rise;
        }

        return count >= 4 ? count : 0;
    }

    private static (TrailKind Kind, float Chance) Pick(TerrainType terrain, CoverSite site, Community community, float variety)
    {
        var strong = community.Strength;
        return terrain switch
        {
            TerrainType.Beach when (site.Edges & CoverEdge.Shore) != 0 => (TrailKind.Wrack, 0.23f),
            TerrainType.CursedLands => (TrailKind.Thorn, 0.084f),
            TerrainType.Subterranean => (TrailKind.DeadRoot, 0.043f),
            TerrainType.CoalMine => (TrailKind.Timber, 0.046f),
            TerrainType.Sand or TerrainType.Wasteland => (variety < 0.42f ? TrailKind.DeadRoot : TrailKind.Straw,
                0.025f + (community.Habitat == Habitat.Dry ? 0.053f * strong : 0f)),
            TerrainType.RockyGround or TerrainType.Rough or TerrainType.StoneCircles =>
                (TrailKind.Gravel, (site.Edges & CoverEdge.Stone) != 0 ? 0.19f : 0.031f + (0.069f * strong)),
            TerrainType.Grass or TerrainType.Dirt or TerrainType.ForestFloor or TerrainType.Swamp or TerrainType.Highlands
                or TerrainType.Tundra => Vegetation(terrain, site, community, variety),
            _ => default,
        };
    }

    private static (TrailKind Kind, float Chance) Vegetation(TerrainType terrain, CoverSite site, Community community, float variety)
    {
        if ((site.Edges & CoverEdge.Woods) != 0)
        {
            var wood = variety switch { < 0.54f => TrailKind.Root, < 0.73f => TrailKind.Branch, _ => TrailKind.Leaves };
            return (wood, 0.29f);
        }

        if ((site.Edges & CoverEdge.Stone) != 0)
        {
            return (terrain is TerrainType.ForestFloor or TerrainType.Swamp ? TrailKind.Moss : TrailKind.Gravel, 0.17f);
        }

        var strength = community.Strength;
        return community.Habitat switch
        {
            Habitat.Litter => (variety < 0.35f ? TrailKind.Branch : TrailKind.Leaves, 0.19f * strength),
            Habitat.Gravel => (TrailKind.Gravel, 0.145f * strength),
            Habitat.Dry => (TrailKind.Straw, 0.125f * strength),
            Habitat.Ferns or Habitat.Moss or Habitat.Fungi or Habitat.Bank => (TrailKind.Moss, 0.11f * strength),
            Habitat.Brambles or Habitat.Flowers when terrain is TerrainType.Grass or TerrainType.Swamp or TerrainType.ForestFloor
                => (TrailKind.Ivy, 0.12f * strength),
            _ when terrain == TerrainType.ForestFloor => (TrailKind.Leaves, 0.064f),
            _ => default,
        };
    }

    private static (Vector2 Start, float Heading) Source(MapPosition tile, CoverSite site, TrailKind kind, ulong seed)
    {
        var start = new Vector2(tile.X, tile.Y);
        var jitter = Unit(seed, 4) - 0.5f;
        var anchor = kind switch
        {
            TrailKind.Wrack => CoverEdge.Shore,
            TrailKind.Root => CoverEdge.Woods,
            TrailKind.Gravel or TrailKind.Moss => CoverEdge.Stone,
            _ => CoverEdge.None,
        };
        var toward = Toward(site, anchor, (int)(Unit(seed, 5) * 4));
        var sideways = new Vector2(toward.Y, -toward.X);
        if (toward != Vector2.Zero)
        {
            start += (toward * (kind == TrailKind.Wrack ? 0.18f : 0.33f)) + (sideways * (0.4f * jitter));
            var course = kind == TrailKind.Wrack ? sideways * (Unit(seed, 6) < 0.5f ? -1 : 1) : -toward;
            return (start, MathF.Atan2(course.Y, course.X) + (0.34f * jitter));
        }

        start += new Vector2(jitter, Unit(seed, 5) - 0.5f) * 0.5f;
        var angle = kind switch
        {
            // A strip of loose material drifts with the same breeze as the grass shader.
            TrailKind.Straw or TrailKind.Leaves => 0.423f + (1.3f * jitter),
            TrailKind.Gravel when site.Slope > 0.025f => MathF.Atan2(site.DownY, site.DownX) + (0.49f * jitter),
            _ => MathF.Tau * Unit(seed, 6),
        };
        return (start, angle);
    }

    private static Vector2 Toward(CoverSite site, CoverEdge anchor, int first)
    {
        if ((site.Edges & anchor) == 0)
        {
            return Vector2.Zero;
        }

        ReadOnlySpan<CoverEdge> edges = [site.North, site.East, site.South, site.West];
        for (var i = 0; i < edges.Length; i++)
        {
            var side = (first + i) % edges.Length;
            if ((edges[side] & (anchor | CoverEdge.Unexplored)) == anchor)
            {
                return side switch { 0 => -Vector2.UnitY, 1 => Vector2.UnitX, 2 => Vector2.UnitY, _ => -Vector2.UnitX };
            }
        }

        return Vector2.Zero;
    }

    private static bool Clear(AdventureMap map, int level, TerrainType terrain, IReadOnlyDictionary<MapPosition, int> occupied,
        Func<MapPosition, bool>? explored, Vector2 start, Vector2 end)
    {
        // Include narrow forks and loose leaves, even at a corner grazed by the side of the strip.
        const float radius = 0.16f;
        var low = Vector2.Min(start, end) + new Vector2(0.5f - radius);
        var high = Vector2.Max(start, end) + new Vector2(0.5f + radius);
        for (var y = (int)MathF.Floor(low.Y); y <= high.Y; y++)
        {
            for (var x = (int)MathF.Floor(low.X); x <= high.X; x++)
            {
                var cell = new MapPosition(x, y, level);
                if (!map.Contains(cell) || explored?.Invoke(cell) == false || !Open(map, cell, occupied.ContainsKey(cell))
                    || map.GetTerrain(cell) != terrain)
                {
                    return false;
                }
            }
        }

        return true;
    }
}
