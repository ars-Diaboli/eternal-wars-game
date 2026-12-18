using System.Numerics;
using EternalWars.Core.Domain.Common;

namespace EternalWars.Core.Domain.Map;

/// <summary>Cosmetic markers along the existing road network (ADR-632). A fork takes precedence over nearby milestones.</summary>
public static class RoadsideSites
{
    // At most three tiles to another site plus one tile to its links, within the road editor's redraw margin.
    private const int Radius = 3;
    private const int Missing = int.MaxValue;

    private static bool DryRoad(AdventureMap map, MapPosition tile, bool rivers) =>
        map.Contains(tile) && map.GetRoad(tile) != RoadType.None && (!rivers || map.GetRiver(tile) == RiverType.None)
        && map.GetTerrain(tile) is not (TerrainType.Rock or TerrainType.Water or TerrainType.ShallowWater or TerrainType.Lava or TerrainType.Ice);

    private static int Rank(AdventureMap map, MapPosition tile, bool rivers, out int links)
    {
        links = 0;
        var seed = unchecked(((uint)tile.X * 73856093u) ^ ((uint)tile.Y * 19349663u) ^ ((uint)tile.Level * 83492791u) ^ 0x85ebca6bu);
        var rank = (int)(unchecked((seed ^ (seed >> 16)) * 0x7feb352du) >> 20);
        // Of 4096 scores, 3072 can mark a fork and 384 a plain stretch. Put stones after signs in the ranking.
        if (rank >= 3072 || !DryRoad(map, tile, rivers))
        {
            return Missing;
        }

        links = PathLinks.Roads(map, tile);
        if (BitOperations.PopCount((uint)links) >= 3)
        {
            return rank;
        }

        return rank < 384 && PathLinks.IsStraight(links) ? rank + 4096 : Missing;
    }

    /// <summary>The selected sign's exits, or two opposite links for a milestone. Zero leaves the shoulder bare.</summary>
    public static int MarkedLinks(AdventureMap map, MapPosition tile, bool rivers)
    {
        ArgumentNullException.ThrowIfNull(map);
        var rank = Rank(map, tile, rivers, out var links);
        if (rank == Missing)
        {
            return 0;
        }

        for (var y = -Radius; y <= Radius; y++)
        {
            for (var x = -Radius; x <= Radius; x++)
            {
                var other = Rank(map, tile.Offset(x, y), rivers, out _);
                if (other < rank || (other == rank && (y < 0 || (y == 0 && x < 0))))
                {
                    return 0;
                }
            }
        }

        return links;
    }

    /// <summary>Uphill across a cut. At a switchback only the outside of the bend has room for masonry.</summary>
    public static Vector2 RetainingSide(AdventureMap map, MapPosition tile, bool rivers)
    {
        ArgumentNullException.ThrowIfNull(map);
        if (!DryRoad(map, tile, rivers))
        {
            return default;
        }

        var nw = map.GetCorner(tile.Level, tile.X, tile.Y);
        var ne = map.GetCorner(tile.Level, tile.X + 1, tile.Y);
        var sw = map.GetCorner(tile.Level, tile.X, tile.Y + 1);
        var se = map.GetCorner(tile.Level, tile.X + 1, tile.Y + 1);
        var rise = new Vector2(ne + se - nw - sw, sw + se - nw - ne) / (2 * ReliefLimits.StepsPerCell);
        const float steep = 0.32f;
        if (rise.LengthSquared() < steep * steep)
        {
            return default;
        }

        var links = PathLinks.Roads(map, tile);
        if (BitOperations.PopCount((uint)links) != 2)
        {
            return default;
        }

        // The chord between the adjacent controls gives the spline tangent at this tile.
        var (x, y) = PathLinks.Directions[BitOperations.TrailingZeroCount((uint)links)];
        var (u, v) = PathLinks.Directions[BitOperations.Log2((uint)links)];
        var across = Vector2.Normalize(new Vector2(y - v, u - x));
        var slope = Vector2.Dot(rise, across);
        var uphill = across * Math.Sign(slope);
        return Math.Abs(slope) >= steep && Vector2.Dot(uphill, new Vector2(x, y)) <= 0 ? uphill : default;
    }
}
