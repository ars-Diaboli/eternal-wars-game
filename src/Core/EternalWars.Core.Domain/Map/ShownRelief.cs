using System.Runtime.CompilerServices;

namespace EternalWars.Core.Domain.Map;

/// <summary>
/// The corner heights the 3D view draws the ground through (ADR-478, ADR-483), in eighths of a cell: the stored ones, evened out where the tile
/// grid shows. Heights are stored in steps of 1/8 cell, so a gentle slope or the generator's noise rounds into flat terraces a step apart with
/// edges along the tile grid, which light picks out as many small ledges; and a shore or bank stored corner by corner runs in steps along a
/// diagonal coast. So:
/// <list type="bullet">
/// <item>A beach's shore corner (stored at the sea level) sits above the water where little water lies round it (a point of water poking into the
/// land) and below it where much does (a point of land poking into the water), by <see cref="ShoreSlope"/> for its share of water among the
/// 4 × 4 tiles round it, weighted to the nearer ones, so the waterline follows the coast's line instead of its tiles' edges.</item>
/// <item>A cliff coast's lip (a shore corner stored above the sea level, ADR-483) keeps its height; where the coast is a cliff the surface does
/// not follow these corners but <see cref="Coast"/>: the ground above the cliff and the bed below it, the face between them where the share
/// of water round a point crosses a half, so the cliff's edge runs along the coast's line instead of its tiles' steps.</item>
/// <item>Each corner whose tiles are all dry ground takes a weighted mean of the dry corners within <see cref="Radius"/> that lie within
/// <see cref="Threshold"/> of it (a larger step: a slope the map maker made, a cliff's foot, a levelled footprint's edge, stays) and of every
/// beach's shore corner there, so the bank down to the water is one even slope along a diagonal coast.</item>
/// <item>Each corner with only water round it takes a weighted mean of the water and beach shore corners within <see cref="Radius"/>, so the
/// bed's slope is even too, and stays under the surface.</item>
/// </list>
/// Rock keeps its stored heights. Rendering only: no rule reads it.
/// </summary>
/// <remarks>
/// Worked out for a whole level when first asked after the map changed (<see cref="AdventureMap.Revision"/>), and kept with the map; safe to read
/// from several threads at once (the ground's chunks are worked out side by side).
/// </remarks>
public static class ShownRelief
{
    /// <summary>How far, in corners, a dry or water corner reads its neighbours.</summary>
    public const int Radius = 2;

    /// <summary>The largest difference, in eighths, between two dry corners still taken for a rounding step rather than a slope of its own.</summary>
    public const int Threshold = 2;

    /// <summary>How far a beach's shore corner moves, in eighths, for each whole share of water round it away from a half (a straight shore).</summary>
    public const float ShoreSlope = 8f;

    /// <summary>The foot of a cliff coast where no bed is near, in eighths: half a cell under the surface.</summary>
    public const float CliffFoot = -4f;

    /// <summary>The highest a water corner is shown, in eighths: just under the surface.</summary>
    private const float Under = -0.5f;

    /// <summary>The weights of the neighbours at −2 … 2 along each axis (binomial).</summary>
    private static readonly int[] Weights = [1, 4, 6, 4, 1];

    /// <summary>The weights of the tiles round a corner, two either side along each axis (binomial).</summary>
    private static readonly int[] ShareWeights = [1, 3, 3, 1];

    private static readonly ConditionalWeakTable<AdventureMap, Kept> KeptLevels = new();

    /// <summary>The shown height of corner (<paramref name="cx"/>, <paramref name="cy"/>), held to the map's corners.</summary>
    public static float At(AdventureMap map, int level, int cx, int cy)
    {
        var corners = Corners(map, level);
        return corners[(Math.Clamp(cy, 0, map.Height) * (map.Width + 1)) + Math.Clamp(cx, 0, map.Width)];
    }

    /// <summary>Every shown corner height of the level, row by row (<see cref="AdventureMap.Width"/> + 1 a row).</summary>
    public static float[] Corners(AdventureMap map, int level) => Shown(map, level).Corners;

    /// <summary>The level's cliff coasts as the surface draws them (ADR-483); null when it has none.</summary>
    public static CliffCoast? Coast(AdventureMap map, int level) => Shown(map, level).Coast;

    private static Level Shown(AdventureMap map, int level)
    {
        var kept = KeptLevels.GetOrCreateValue(map);
        lock (kept)
        {
            if (kept.Revision != map.Revision || kept.Levels.Length != map.Levels)
            {
                kept.Revision = map.Revision;
                kept.Levels = new Level?[map.Levels];
            }

            return kept.Levels[level] ??= Work(map, level);
        }
    }

    private enum Kind
    {
        Other,
        Dry,
        Beach,
        Cliff,
        Water,
    }

    private static Level Work(AdventureMap map, int level)
    {
        var (stride, rows) = (map.Width + 1, map.Height + 1);
        var stored = map.Corners(level);
        var kinds = new Kind[stored.Length];
        var shown = new float[stored.Length];
        for (var cy = 0; cy < rows; cy++)
        {
            for (var cx = 0; cx < stride; cx++)
            {
                var i = (cy * stride) + cx;
                var around = GroundKinds.Around(map, level, cx, cy);
                kinds[i] = around switch
                {
                    { IsDry: true } => Kind.Dry,
                    { IsWater: true } => Kind.Water,
                    { HasWater: true } when stored[i] == ReliefLimits.SeaLevel => Kind.Beach,
                    { HasWater: true } => Kind.Cliff,
                    _ => Kind.Other,
                };
                shown[i] = kinds[i] switch
                {
                    Kind.Beach => ReliefLimits.SeaLevel + (ShoreSlope * (0.5f - WaterShare(map, level, cx, cy))),
                    _ => stored[i],
                };
            }
        }

        var result = (float[])shown.Clone();
        for (var cy = 0; cy < rows; cy++)
        {
            for (var cx = 0; cx < stride; cx++)
            {
                var i = (cy * stride) + cx;
                if (kinds[i] is not (Kind.Dry or Kind.Water))
                {
                    continue;
                }

                var (own, water) = (stored[i], kinds[i] == Kind.Water);
                var (sum, total) = (0f, 0);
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
                        if (x < 0 || x >= stride)
                        {
                            continue;
                        }

                        var counts = kinds[n] switch
                        {
                            Kind.Beach => true,
                            Kind.Dry or Kind.Cliff => !water && Math.Abs(stored[n] - own) <= Threshold,
                            Kind.Water => water,
                            _ => false,
                        };
                        if (counts)
                        {
                            var weight = Weights[dx + Radius] * Weights[dy + Radius];
                            sum += weight * shown[n];
                            total += weight;
                        }
                    }
                }

                // Dry ground stays out of the water, at least where it was; water's bed stays under the surface.
                var mean = sum / total;
                result[i] = water ? Math.Min(mean, Under) : Math.Max(mean, Math.Min(own, ReliefLimits.SeaLevel + 0.5f));
            }
        }

        return new Level(result, kinds.Contains(Kind.Cliff) ? CoastOf(map, level, kinds, result) : null);
    }

    /// <summary>
    /// The cliff coasts' two grounds and the share of water: above, the lips and dry ground, the water corners next to a lip taking the lips'
    /// mean (the land running on over the water); below, the bed, the lips and dry corners taking the mean of the water corners next to them
    /// (or <see cref="CliffFoot"/>).
    /// </summary>
    private static CliffCoast CoastOf(AdventureMap map, int level, Kind[] kinds, float[] shown)
    {
        var (stride, rows) = (map.Width + 1, map.Height + 1);
        var (upper, lower, share) = ((float[])shown.Clone(), (float[])shown.Clone(), new float[shown.Length]);
        var tiles = new bool[map.Width * map.Height];
        for (var cy = 0; cy < rows; cy++)
        {
            for (var cx = 0; cx < stride; cx++)
            {
                var i = (cy * stride) + cx;
                share[i] = WaterShare(map, level, cx, cy);
                var (lips, lipCount, beds, bedCount) = (0f, 0, 0f, 0);
                for (var dy = -1; dy <= 1; dy++)
                {
                    for (var dx = -1; dx <= 1; dx++)
                    {
                        var (x, y) = (cx + dx, cy + dy);
                        if (x < 0 || y < 0 || x >= stride || y >= rows)
                        {
                            continue;
                        }

                        var n = (y * stride) + x;
                        if (kinds[n] == Kind.Cliff)
                        {
                            (lips, lipCount) = (lips + shown[n], lipCount + 1);
                        }
                        else if (kinds[n] == Kind.Water)
                        {
                            (beds, bedCount) = (beds + shown[n], bedCount + 1);
                        }
                    }
                }

                if (kinds[i] == Kind.Water && lipCount > 0)
                {
                    upper[i] = lips / lipCount;
                }
                else if (kinds[i] != Kind.Water)
                {
                    lower[i] = Math.Min(bedCount > 0 ? beds / bedCount : CliffFoot, CliffFoot);
                }

                // The tiles round a lip take the coast's surface.
                if (kinds[i] == Kind.Cliff)
                {
                    for (var y = Math.Max(cy - 1, 0); y <= Math.Min(cy, map.Height - 1); y++)
                    {
                        for (var x = Math.Max(cx - 1, 0); x <= Math.Min(cx, map.Width - 1); x++)
                        {
                            tiles[(y * map.Width) + x] = true;
                        }
                    }
                }
            }
        }

        // And the tiles next to those, so where the coast's surface meets the plain one neither reads a lip.
        var grown = (bool[])tiles.Clone();
        for (var y = 0; y < map.Height; y++)
        {
            for (var x = 0; x < map.Width; x++)
            {
                if (!tiles[(y * map.Width) + x])
                {
                    continue;
                }

                for (var ny = Math.Max(y - 1, 0); ny <= Math.Min(y + 1, map.Height - 1); ny++)
                {
                    for (var nx = Math.Max(x - 1, 0); nx <= Math.Min(x + 1, map.Width - 1); nx++)
                    {
                        grown[(ny * map.Width) + nx] = true;
                    }
                }
            }
        }

        return new CliffCoast(upper, lower, share, grown);
    }

    /// <summary>
    /// The share of deep or shallow water among the map's tiles in the 4 × 4 round corner (<paramref name="cx"/>, <paramref name="cy"/>), the
    /// four nearest counting most (<see cref="ShareWeights"/>).
    /// </summary>
    private static float WaterShare(AdventureMap map, int level, int cx, int cy)
    {
        var (water, total) = (0, 0);
        for (var dy = 0; dy < 4; dy++)
        {
            var y = cy - 2 + dy;
            if (y < 0 || y >= map.Height)
            {
                continue;
            }

            for (var dx = 0; dx < 4; dx++)
            {
                var x = cx - 2 + dx;
                if (x < 0 || x >= map.Width)
                {
                    continue;
                }

                var weight = ShareWeights[dx] * ShareWeights[dy];
                total += weight;
                if (map.GetTerrain(new(x, y, level)) is TerrainType.Water or TerrainType.ShallowWater)
                {
                    water += weight;
                }
            }
        }

        return (float)water / total;
    }

    private sealed record Level(float[] Corners, CliffCoast? Coast);

    private sealed class Kept
    {
        public int Revision { get; set; } = -1;

        public Level?[] Levels { get; set; } = [];
    }
}

/// <summary>
/// A level's cliff coasts as the surface draws them (<see cref="ShownRelief.Coast"/>, ADR-483), each array by corner as
/// <see cref="ShownRelief.Corners"/>: the ground above the cliffs (<see cref="Upper"/>), the bed below them (<see cref="Lower"/>), and the
/// share of water round each corner (<see cref="Share"/>); <see cref="Tiles"/> marks, row by row, the tiles round a lip and the ring past them,
/// whose surface they make.
/// </summary>
public sealed record CliffCoast(float[] Upper, float[] Lower, float[] Share, bool[] Tiles);
