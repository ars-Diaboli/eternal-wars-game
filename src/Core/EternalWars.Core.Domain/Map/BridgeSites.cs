using System.Numerics;
using EternalWars.Core.Domain.Common;

namespace EternalWars.Core.Domain.Map;

/// <summary>A small visual crossing on an existing road. Traversal still depends on the road and river tiles.</summary>
public readonly record struct BridgeSpan(Vector2 Centre, Vector2 Along, float HalfLength);

/// <summary>Local, deterministic bridge placement for the game and editor (ADR-614). No map objects or simulation draws.</summary>
public static class BridgeSites
{
    // One quarter of crossings can have a span. Keep only the lowest score within four tiles.
    // The dependency on the next tile's links fits the path editor's refresh margin.
    private const int Radius = 4;
    private const uint Threshold = 1u << 30;

    private static uint Score(MapPosition p)
    {
        var seed = unchecked(((uint)p.X * 73856093u) ^ ((uint)p.Y * 19349663u) ^ ((uint)p.Level * 83492791u) ^ 73471u);
        return unchecked((seed ^ (seed >> 16)) * 0x7feb352du);
    }

    private static bool IsBank(TerrainType terrain) =>
        terrain is not (TerrainType.Rock or TerrainType.Lava or TerrainType.Water or TerrainType.ShallowWater);

    private static bool Crosses(AdventureMap map, MapPosition tile)
    {
        if (!map.Contains(tile) || map.GetRoad(tile) == RoadType.None ||
            map.GetRiver(tile) is RiverType.None or RiverType.Lava || !IsBank(map.GetTerrain(tile)))
        {
            return false;
        }

        var road = PathLinks.Roads(map, tile);
        // Rotate the two opposite road links by a quarter turn, including diagonal spans.
        if (!PathLinks.IsStraight(road) || PathLinks.Rivers(map, tile) != (((road << 2) | (road >> 6)) & 255))
        {
            return false;
        }

        var (dx, dy) = PathLinks.Directions[BitOperations.TrailingZeroCount((uint)road)];
        return IsBank(map.GetTerrain(tile.Offset(dx, dy))) && IsBank(map.GetTerrain(tile.Offset(-dx, -dy))) &&
            map.GetRiver(tile.Offset(-dy, dx)) != RiverType.Lava && map.GetRiver(tile.Offset(dy, -dx)) != RiverType.Lava;
    }

    public static bool Selected(AdventureMap map, MapPosition tile)
    {
        ArgumentNullException.ThrowIfNull(map);
        var rank = Score(tile);
        if (rank >= Threshold || !Crosses(map, tile))
        {
            return false;
        }

        for (var y = -Radius; y <= Radius; y++)
        {
            for (var x = -Radius; x <= Radius; x++)
            {
                var other = tile.Offset(x, y);
                var score = Score(other);
                if ((score < rank || (score == rank && (y < 0 || (y == 0 && x < 0)))) && Crosses(map, other))
                {
                    return false;
                }
            }
        }

        return true;
    }

    // The half-link endpoint closest to the tile centre is shared by the two halves.
    // Intersect their tangents after bending the road, so a meander moves the bridge with it.
    public static BridgeSpan? Fit(AdventureMap map, MapPosition tile, PathCurves.Piece road, PathCurves.Piece river)
    {
        ArgumentNullException.ThrowIfNull(road);
        ArgumentNullException.ThrowIfNull(river);
        if (!Selected(map, tile))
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
