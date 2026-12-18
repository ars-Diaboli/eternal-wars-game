using System.Numerics;
using EternalWars.Core.Domain.Common;

namespace EternalWars.Core.Domain.Map;

/// <summary>Two half-curves share a direction, even when drawn in different chunks (ADR-634).</summary>
public readonly record struct RiverReach(MapPosition A, MapPosition B, Vector2 Start, Vector2 End)
{
    internal const float CascadeDescent = .48f;

    public static RiverReach Between(int level, PathCurves.Piece first, PathCurves.Piece second)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);
        return new(new(first.X, first.Y, level), new(second.X, second.Y, level), first.Points[0], second.Points[^1]);
    }

    // Sample the authored relief along the actual curve. Small wind ripples in the drawn
    // terrain must not reverse the current every few feet. A flat reach keeps its chain order.
    public float Descent(AdventureMap map)
    {
        ArgumentNullException.ThrowIfNull(map);
        return map.GroundHeightAt(A.Level, Start.X, Start.Y) - map.GroundHeightAt(B.Level, End.X, End.Y);
    }

    public float Whitewater(float descent) => Math.Clamp(((Math.Abs(descent) / Math.Max(.25f, Vector2.Distance(Start, End))) - .085f) * 2.45f, 0f, 1f);

    /// <summary>A ford or a change of river material keeps the normal channel.</summary>
    public RiverDrop? Cascade(AdventureMap map, bool roads)
    {
        var descent = Descent(map);
        if (Math.Abs(descent) < CascadeDescent || map.GetRiver(A) is RiverType.Lava or RiverType.None || map.GetRiver(A) != map.GetRiver(B)
            || (roads && (map.GetRoad(A) != RoadType.None || map.GetRoad(B) != RoadType.None))
            || !DryBank(map, A) || !DryBank(map, B))
        {
            return null;
        }

        var (head, foot) = descent < 0 ? (End, Start) : (Start, End);
        var high = LandscapeSurface.HeightAt(map, A.Level, head.X, head.Y);
        var low = LandscapeSurface.HeightAt(map, A.Level, foot.X, foot.Y);
        return high - low > .42f && Vector2.DistanceSquared(head, foot) > .27f
            ? new RiverDrop(head, foot, high, low, false) : null;
    }

    /// <summary>Carry a single open end over the bank into the adjacent lake. Leave isolated spring pools alone.</summary>
    public static RiverDrop? Mouth(AdventureMap map, MapPosition tile, bool roads)
    {
        ArgumentNullException.ThrowIfNull(map);
        if (Outlet(map, tile, roads) is not { } target)
        {
            return null;
        }

        var height = LandscapeSurface.HeightAt(map, tile.Level, tile.X, tile.Y);
        return new(new(tile.X, tile.Y), new(target.X, target.Y), height, 0, true);
    }

    // Only the eight neighbours decide the outlet. A listener can check that those
    // are explored without sampling the wider smoothing stencil of the drawn height.
    internal static MapPosition? Outlet(AdventureMap map, MapPosition tile, bool roads)
    {
        if (!map.Contains(tile) || map.GetRiver(tile) is RiverType.None or RiverType.Lava || !DryBank(map, tile)
            || (roads && map.GetRoad(tile) != RoadType.None))
        {
            return null;
        }

        var links = PathLinks.Rivers(map, tile);
        if (!BitOperations.IsPow2((uint)links))
        {
            return null;
        }

        var (x, y) = PathLinks.Directions[BitOperations.TrailingZeroCount((uint)links)];
        var outward = Vector2.Normalize(new Vector2(-x, -y));
        var score = .35f;
        MapPosition? best = null;
        foreach (var (dx, dy) in PathLinks.Directions)
        {
            var next = tile.Offset(dx, dy);
            if (!map.Contains(next) || map.GetTerrain(next) is not (TerrainType.Water or TerrainType.ShallowWater)
                || (roads && map.GetRoad(next) != RoadType.None))
            {
                continue;
            }

            // Prefer a broad opening on the same heading. Don't cut diagonally over a dry headland.
            var fit = Vector2.Dot(Vector2.Normalize(new Vector2(dx, dy)), outward);
            if (dx != 0 && dy != 0)
            {
                if (!OpenWater(tile.Offset(dx, 0)) && !OpenWater(tile.Offset(0, dy)))
                {
                    continue;
                }

                fit -= .17f;
            }

            if (fit > score)
            {
                (best, score) = (next, fit);
            }
        }

        return best;

        bool OpenWater(MapPosition p) => map.GetTerrain(p) is TerrainType.Water or TerrainType.ShallowWater;
    }

    internal static bool DryBank(AdventureMap map, MapPosition tile) =>
        map.GetTerrain(tile) is not (TerrainType.Water or TerrainType.ShallowWater or TerrainType.Rock);

    /// <summary>Open a small basin at confluences and shift the wetted edge out at bends.</summary>
    public static float Widening(int links)
    {
        var arms = BitOperations.PopCount((uint)links);
        return arms >= 3 ? .106f : arms == 2 && !PathLinks.IsStraight(links) ? .066f : 0f;
    }
}

/// <summary>Uncut centreline heights in tiles. At the coast the landing is on the water plane.</summary>
public readonly record struct RiverDrop(Vector2 Head, Vector2 Foot, float High, float Low, bool Coastal)
{
    public float Drop => High - Low;
    public bool Falling => Drop > .42f;
}
