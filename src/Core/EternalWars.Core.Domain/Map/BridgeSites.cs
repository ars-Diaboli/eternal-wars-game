using System.Numerics;
using EternalWars.Core.Domain.Common;

namespace EternalWars.Core.Domain.Map;

/// <summary>A small visual crossing on an existing road. Traversal still depends on the road and river tiles.</summary>
public readonly record struct BridgeSpan(Vector2 Centre, Vector2 Along, float HalfLength);

/// <summary>Local, deterministic bridge placement for the game and editor (ADR-614). No map objects or simulation draws.</summary>
public static class BridgeSites
{
    private const int Radius = 4;
    private const int Reach = 5;
    public const int RefreshRadius = Reach + Radius;

    // Only the current viewer's known occupied cells can influence the road (ADR-669).
    public static bool Settled(MapPosition tile, IReadOnlySet<MapPosition>? homes)
    {
        if (homes is null || homes.Count == 0) return false;
        for (var y = -Reach; y <= Reach; y++)
        for (var x = -Reach; x <= Reach; x++)
        {
            if ((x * x) + (y * y) <= Reach * Reach && homes.Contains(tile.Offset(x, y))) return true;
        }

        return false;
    }

    private static uint Score(MapPosition p)
    {
        var seed = unchecked(((uint)p.X * 73856093u) ^ ((uint)p.Y * 19349663u) ^ ((uint)p.Level * 83492791u) ^ 73471u);
        return unchecked((seed ^ (seed >> 16)) * 0x7feb352du);
    }

    private static bool IsBank(TerrainType terrain) =>
        terrain is not (TerrainType.Rock or TerrainType.Lava or TerrainType.Water or TerrainType.ShallowWater);

    private static long Rank(AdventureMap map, MapPosition tile, IReadOnlySet<MapPosition>? homes)
    {
        if (!map.Contains(tile) || map.GetRoad(tile) is not (RoadType.Gravel or RoadType.Cobblestone) ||
            map.GetRiver(tile) is RiverType.None or RiverType.Lava || !IsBank(map.GetTerrain(tile)))
        {
            return long.MaxValue;
        }

        var road = PathLinks.Roads(map, tile);
        // Rotate the two opposite road links by a quarter turn, including diagonal spans.
        if (!PathLinks.IsStraight(road) || PathLinks.Rivers(map, tile) != (((road << 2) | (road >> 6)) & 255))
        {
            return long.MaxValue;
        }

        var (dx, dy) = PathLinks.Directions[BitOperations.TrailingZeroCount((uint)road)];
        var a = tile.Offset(dx, dy);
        var b = tile.Offset(-dx, -dy);
        var grade = map.GetRoad(tile);
        if (!IsBank(map.GetTerrain(a)) || !IsBank(map.GetTerrain(b)) ||
            map.GetRoad(a) < grade || map.GetRoad(b) < grade ||
            map.GetRiver(tile.Offset(-dy, dx)) == RiverType.Lava || map.GetRiver(tile.Offset(dy, -dx)) == RiverType.Lava)
            return long.MaxValue;

        // Sixteenths of eligible sites. A maintained road wins a nearby tie, then the better surface.
        var settled = Settled(tile, homes);
        var stone = grade == RoadType.Cobblestone;
        var chance = stone ? (settled ? 10 : 5) : (settled ? 6 : 2);
        var score = Score(tile);
        return (score >> 28) < chance ? ((long)(16 - chance) << 32) + score : long.MaxValue;
    }

    public static bool Selected(AdventureMap map, MapPosition tile, IReadOnlySet<MapPosition>? homes = null)
    {
        ArgumentNullException.ThrowIfNull(map);
        var rank = Rank(map, tile, homes);
        if (rank == long.MaxValue)
        {
            return false;
        }

        for (var y = -Radius; y <= Radius; y++)
        {
            for (var x = -Radius; x <= Radius; x++)
            {
                var other = tile.Offset(x, y);
                if (x == 0 && y == 0) continue;
                var score = Rank(map, other, homes);
                if (score < rank || (score == rank && (y < 0 || (y == 0 && x < 0))))
                {
                    return false;
                }
            }
        }

        return true;
    }

    // The half-link endpoint closest to the tile centre is shared by the two halves.
    // Intersect their tangents after bending the road, so a meander moves the bridge with it.
    public static BridgeSpan? Fit(AdventureMap map, MapPosition tile, PathCurves.Piece road, PathCurves.Piece river,
        IReadOnlySet<MapPosition>? homes = null)
    {
        ArgumentNullException.ThrowIfNull(road);
        ArgumentNullException.ThrowIfNull(river);
        if (!Selected(map, tile, homes))
        {
            return null;
        }

        var tileCentre = new Vector2(tile.X, tile.Y);
        int End(PathCurves.Piece path) => Vector2.DistanceSquared(path.Points[0], tileCentre) <
            Vector2.DistanceSquared(path.Points[^1], tileCentre) ? 0 : path.Points.Count - 1;
        var i = End(road);
        var j = End(river);
        var p = road.Points[i];
        var step = road.Tangents[i] * 0.25f;
        var along = Vector2.Normalize(PathCurves.BendRoad(p + step) - PathCurves.BendRoad(p - step));
        var across = new Vector2(-river.Tangents[j].Y, river.Tangents[j].X);
        var dot = Vector2.Dot(along, across);
        if (Math.Abs(dot) < 0.86f)
        {
            return null;
        }

        var start = PathCurves.BendRoad(p);
        var centre = start + (along * (Vector2.Dot(river.Points[j] - start, across) / dot));
        var half = 0.44f / Math.Abs(dot);
        if (Vector2.DistanceSquared(centre, tileCentre) > 0.16f)
        {
            return null;
        }

        var a = centre - (half * along);
        var b = centre + (half * along);
        float Height(Vector2 at) => LandscapeSurface.HeightAt(map, tile.Level, at.X, at.Y);
        var left = Height(a);
        var right = Height(b);
        var side = new Vector2(-along.Y, along.X) * 0.22f;
        return Math.Abs(right - left) <= 0.28f && Math.Abs(Height(centre) - ((left + right) * 0.5f)) <= 0.08f &&
            Math.Abs(Height(centre + side) - Height(centre - side)) <= 0.14f
            ? new BridgeSpan(centre, along, half) : null;
    }
}
