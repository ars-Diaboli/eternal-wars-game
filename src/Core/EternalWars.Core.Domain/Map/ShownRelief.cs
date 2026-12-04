using System.Runtime.CompilerServices;

namespace EternalWars.Core.Domain.Map;

/// <summary>
/// The corner heights the 3D view draws the ground through (ADR-478), in eighths of a cell: the stored ones, with the steps of gentle dry ground
/// evened out. Heights are stored in steps of 1/8 cell, so a gentle slope or the generator's noise rounds into flat terraces a step apart with
/// edges along the tile grid, which light picks out as many small ledges. Each corner whose tiles are all dry ground takes a weighted mean of
/// the dry corners within <see cref="Radius"/> that lie within <see cref="Threshold"/> of it; a larger step (a slope the map maker made, a cliff's
/// foot, a levelled footprint's edge), water and rock keep their stored heights. The shoreline, stored at the sea level along the tiles' edges,
/// is rounded: a shore corner sits above the water where little water lies round it (a point of water poking into the land) and below it where
/// much does (a point of land poking into the water), by <see cref="ShoreSlope"/> for its share of water among the 4 × 4 tiles round it, so the
/// waterline curves instead of running in steps. Rendering only: no rule reads it.
/// </summary>
/// <remarks>
/// Worked out for a whole level when first asked after the map changed (<see cref="AdventureMap.Revision"/>), and kept with the map; safe to read
/// from several threads at once (the ground's chunks are worked out side by side).
/// </remarks>
public static class ShownRelief
{
    /// <summary>How far, in corners, a dry corner reads its neighbours.</summary>
    public const int Radius = 2;

    /// <summary>The largest difference, in eighths, still taken for a rounding step rather than a slope of its own.</summary>
    public const int Threshold = 2;

    /// <summary>How far a shore corner moves, in eighths, for each whole share of water round it away from a half (a straight shore).</summary>
    public const float ShoreSlope = 8f;

    /// <summary>The weights of the neighbours at −2 … 2 along each axis (binomial).</summary>
    private static readonly int[] Weights = [1, 4, 6, 4, 1];

    private static readonly ConditionalWeakTable<AdventureMap, Kept> KeptLevels = new();

    /// <summary>The shown height of corner (<paramref name="cx"/>, <paramref name="cy"/>), held to the map's corners.</summary>
    public static float At(AdventureMap map, int level, int cx, int cy)
    {
        var corners = Corners(map, level);
        return corners[(Math.Clamp(cy, 0, map.Height) * (map.Width + 1)) + Math.Clamp(cx, 0, map.Width)];
    }

    /// <summary>Every shown corner height of the level, row by row (<see cref="AdventureMap.Width"/> + 1 a row).</summary>
    public static float[] Corners(AdventureMap map, int level)
    {
        var kept = KeptLevels.GetOrCreateValue(map);
        lock (kept)
        {
            if (kept.Revision != map.Revision || kept.Levels.Length != map.Levels)
            {
                kept.Revision = map.Revision;
                kept.Levels = new float[]?[map.Levels];
            }

            return kept.Levels[level] ??= Work(map, level);
        }
    }

    private static float[] Work(AdventureMap map, int level)
    {
        var (stride, rows) = (map.Width + 1, map.Height + 1);
        var stored = map.Corners(level);
        var dry = new bool[stored.Length];
        var shore = new bool[stored.Length];
        for (var cy = 0; cy < rows; cy++)
        {
            for (var cx = 0; cx < stride; cx++)
            {
                var kinds = GroundKinds.Around(map, level, cx, cy);
                dry[(cy * stride) + cx] = kinds.IsDry;
                shore[(cy * stride) + cx] = kinds.HasWater && !kinds.IsWater;
            }
        }

        var shown = new float[stored.Length];
        for (var cy = 0; cy < rows; cy++)
        {
            for (var cx = 0; cx < stride; cx++)
            {
                var i = (cy * stride) + cx;
                var own = stored[i];
                if (shore[i] && own == ReliefLimits.SeaLevel)
                {
                    shown[i] = own + (ShoreSlope * (0.5f - WaterShare(map, level, cx, cy)));
                    continue;
                }

                if (!dry[i])
                {
                    shown[i] = own;
                    continue;
                }

                var (sum, total) = (0, 0);
                for (var dy = -Radius; dy <= Radius; dy++)
                {
                    var y = cy + dy;
                    if (y < 0 || y >= rows)
                    {
                        continue;
                    }

                    for (var dx = -Radius; dx <= Radius; dx++)
                    {
                        var x = cx + dx;
                        var n = (y * stride) + x;
                        if (x < 0 || x >= stride || !dry[n] || Math.Abs(stored[n] - own) > Threshold)
                        {
                            continue;
                        }

                        var weight = Weights[dx + Radius] * Weights[dy + Radius];
                        sum += weight * stored[n];
                        total += weight;
                    }
                }

                shown[i] = (float)sum / total;
            }
        }

        return shown;
    }

    /// <summary>The share of deep or shallow water among the map's tiles in the 4 × 4 round corner (<paramref name="cx"/>, <paramref name="cy"/>).</summary>
    private static float WaterShare(AdventureMap map, int level, int cx, int cy)
    {
        var (water, tiles) = (0, 0);
        for (var y = Math.Max(cy - 2, 0); y <= Math.Min(cy + 1, map.Height - 1); y++)
        {
            for (var x = Math.Max(cx - 2, 0); x <= Math.Min(cx + 1, map.Width - 1); x++)
            {
                tiles++;
                if (map.GetTerrain(new(x, y, level)) is TerrainType.Water or TerrainType.ShallowWater)
                {
                    water++;
                }
            }
        }

        return (float)water / tiles;
    }

    private sealed class Kept
    {
        public int Revision { get; set; } = -1;

        public float[]?[] Levels { get; set; } = [];
    }
}
