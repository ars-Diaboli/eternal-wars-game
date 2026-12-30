using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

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
/// <item>Rock-only corners show three quarters of their rise over the nearby cliff foot. Shared corners stay in place.</item>
/// </list>
/// Rendering only: no rule reads it.
/// </summary>
/// <remarks>
/// Worked out for a whole level when first asked, and kept with the map. Asked after the map changed (<see cref="AdventureMap.Revision"/>), it
/// finds the tiles and corners that changed by comparing the level with what it was worked out from, and works out again only the corners they
/// reach (ADR-533): an editor's stroke costs what it touches, and the result is exactly what working out the whole level gives. Safe to read
/// from several threads at once without a lock (the ground's chunks are worked out side by side): a level once worked out never changes, a
/// change of the map makes a new one.
/// </remarks>
public static class ShownRelief
{
    /// <summary>How far, in corners, a dry, water or rock corner reads its neighbours.</summary>
    public const int Radius = 2;

    /// <summary>Proportion of both the stored rise over the foot and the extra lift shown on impassable rock (ADR-847).</summary>
    internal const float RockScale = 0.75f;

    private static readonly int DeepFoot = ReliefTable.Of(TerrainType.Grass).Base;

    /// <summary>
    /// Conservative lower bound in eighths for a dry region including the smoothing radius. The foot at the edge comes
    /// from that region, but deep inside rock the fallback foot can be lower than every stored corner.
    /// </summary>
    public static float MinimumWithRock(int lowest)
    {
        var rock = Math.Max(lowest, ReliefLimits.WalkableMax + 1);
        return Math.Min(lowest, float.Lerp(DeepFoot, rock, RockScale));
    }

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

    /// <summary>
    /// The level's shown heights: read without a lock while the map has not changed (the ground's chunks and strips ask for every point, side
    /// by side on the thread pool), brought up to date under the map's lock the first time after a change.
    /// </summary>
    private static Level Shown(AdventureMap map, int level)
    {
        var kept = KeptLevels.GetOrCreateValue(map);
        if (Volatile.Read(ref kept.Levels) is var levels && levels.Length == map.Levels && Volatile.Read(ref levels[level]) is { } done
            && done.Revision == map.Revision)
        {
            return done;
        }

        // A terrain worker can be the first reader after an edit. Finish the corner passes on
        // that thread: queuing more work while the other workers wait here can starve the pool.
        lock (kept)
        {
            levels = kept.Levels;
            if (levels.Length != map.Levels)
            {
                Volatile.Write(ref kept.Levels, levels = new Level?[map.Levels]);
            }

            var before = levels[level];
            if (before is not null && before.Revision == map.Revision)
            {
                return before;
            }

            var shown = before is not null && before.Width == map.Width && before.Height == map.Height ? Update(map, level, before) : Work(map, level);
            Volatile.Write(ref levels[level], shown);
            return shown;
        }
    }

    private enum Kind : byte
    {
        Foot,
        Rock,
        Dry,
        Beach,
        Cliff,
        Water,
    }

    /// <summary>The whole level worked out.</summary>
    private static Level Work(AdventureMap map, int level)
    {
        var revision = map.Revision;
        var stored = map.Corners(level).ToArray();
        var kinds = new Kind[stored.Length];
        var first = new float[stored.Length];
        var corners = new float[stored.Length];
        var all = CornerArea.Whole(map);
        Classify(map, level, stored, kinds, first, all);
        Even(map, level, stored, kinds, first, corners, all);
        var cliffs = Count(map, kinds, all, Kind.Cliff);
        var (coast, lips) = cliffs > 0 ? CoastOf(map, level, kinds, corners) : (null, null);
        return new Level(revision, map.Width, map.Height, map.Terrains(level).ToArray(), stored, kinds, first, corners, cliffs, coast, lips);
    }

    /// <summary>
    /// The level worked out again where it changed since <paramref name="before"/>, on copies of its arrays: the corners a changed tile or corner
    /// reaches (the kinds and the shores one corner past it, the evening <see cref="Radius"/> more, the coast's two grounds one more, and the
    /// tiles round those corners).
    /// </summary>
    private static Level Update(AdventureMap map, int level, Level before)
    {
        var revision = map.Revision;
        var terrain = map.Terrains(level);
        var stored = map.Corners(level);
        if (Changed(map, before, terrain, stored) is not { } changed)
        {
            return before with { Revision = revision };
        }

        var classified = changed.Grow(1).Clip(map);
        var evened = classified.Grow(Radius).Clip(map);
        if ((long)(evened.Right - evened.Left + 1) * (evened.Bottom - evened.Top + 1) * 2 > (long)(map.Width + 1) * (map.Height + 1))
        {
            return Work(map, level); // most of the level: copying it first gains nothing
        }

        var storedNow = stored.ToArray();
        var (kinds, first, corners) = ((Kind[])before.Kinds.Clone(), (float[])before.First.Clone(), (float[])before.Corners.Clone());
        var cliffs = before.Cliffs - Count(map, kinds, classified, Kind.Cliff);
        Classify(map, level, storedNow, kinds, first, classified);
        cliffs += Count(map, kinds, classified, Kind.Cliff);
        Even(map, level, storedNow, kinds, first, corners, evened);

        var (coast, lips) = (default(CliffCoast), default(bool[]));
        if (cliffs > 0 && before is { Coast: { } was, Lips: { } wasLips })
        {
            coast = new CliffCoast((float[])was.Upper.Clone(), (float[])was.Lower.Clone(), (float[])was.Share.Clone(), (bool[])was.Tiles.Clone());
            lips = (bool[])wasLips.Clone();
            CoastCorners(map, level, kinds, corners, coast, evened.Grow(1).Clip(map));
            Lips(map, kinds, lips, classified.Grow(1) with { Right = classified.Right, Bottom = classified.Bottom });
            Grown(map, lips, coast.Tiles, classified.Grow(2) with { Right = classified.Right + 1, Bottom = classified.Bottom + 1 });
        }
        else if (cliffs > 0)
        {
            (coast, lips) = CoastOf(map, level, kinds, corners);
        }

        return new Level(revision, map.Width, map.Height, terrain.ToArray(), storedNow, kinds, first, corners, cliffs, coast, lips);
    }

    /// <summary>
    /// The corners whose own inputs changed since <paramref name="before"/> was worked out, as one area: the corners of every tile whose terrain
    /// changed and every corner whose stored height did; null when nothing changed.
    /// </summary>
    private static CornerArea? Changed(AdventureMap map, Level before, ReadOnlySpan<TerrainType> terrain, ReadOnlySpan<sbyte> stored)
    {
        var (left, top, right, bottom) = (int.MaxValue, int.MaxValue, int.MinValue, int.MinValue);
        var (width, stride) = (map.Width, map.Width + 1);
        for (var y = 0; y < map.Height; y++)
        {
            var now = MemoryMarshal.AsBytes(terrain.Slice(y * width, width));
            var was = MemoryMarshal.AsBytes(before.Terrain.AsSpan(y * width, width));
            if (Differ(now, was, Unsafe.SizeOf<TerrainType>()) is var (from, to))
            {
                (left, right, top, bottom) = (Math.Min(left, from), Math.Max(right, to + 1), Math.Min(top, y), Math.Max(bottom, y + 1));
            }
        }

        for (var cy = 0; cy <= map.Height; cy++)
        {
            var now = MemoryMarshal.AsBytes(stored.Slice(cy * stride, stride));
            var was = MemoryMarshal.AsBytes(before.Stored.AsSpan(cy * stride, stride));
            if (Differ(now, was, sizeof(sbyte)) is var (from, to))
            {
                (left, right, top, bottom) = (Math.Min(left, from), Math.Max(right, to), Math.Min(top, cy), Math.Max(bottom, cy));
            }
        }

        return left == int.MaxValue ? null : new CornerArea(left, top, right, bottom);
    }

    /// <summary>The first and the last element (of <paramref name="size"/> bytes) at which two rows differ; null when they are the same.</summary>
    private static (int From, int To)? Differ(ReadOnlySpan<byte> now, ReadOnlySpan<byte> was, int size)
    {
        if (now.SequenceEqual(was))
        {
            return null;
        }

        var last = now.Length - 1;
        while (now[last] == was[last])
        {
            last--;
        }

        return (now.CommonPrefixLength(was) / size, last / size);
    }

    private static int Count(AdventureMap map, Kind[] kinds, CornerArea area, Kind kind)
    {
        var (stride, count) = (map.Width + 1, 0);
        for (var cy = area.Top; cy <= area.Bottom; cy++)
        {
            foreach (var k in kinds.AsSpan((cy * stride) + area.Left, area.Right - area.Left + 1))
            {
                count += k == kind ? 1 : 0;
            }
        }

        return count;
    }

    /// <summary>Each corner's kind of ground in <paramref name="area"/>, and its height before the evening (a beach's shore corner moved).</summary>
    private static void Classify(AdventureMap map, int level, sbyte[] stored, Kind[] kinds, float[] first, CornerArea area)
    {
        var stride = map.Width + 1;
        for (var cy = area.Top; cy <= area.Bottom; cy++)
        {
            for (var cx = area.Left; cx <= area.Right; cx++)
            {
                var i = (cy * stride) + cx;
                var around = GroundKinds.Around(map, level, cx, cy);
                kinds[i] = around switch
                {
                    { IsDry: true } => Kind.Dry,
                    { IsRock: true } => Kind.Rock,
                    { IsWater: true } => Kind.Water,
                    { HasWater: true } when stored[i] == ReliefLimits.SeaLevel => Kind.Beach,
                    { HasWater: true } => Kind.Cliff,
                    _ => Kind.Foot,
                };
                first[i] = kinds[i] switch
                {
                    Kind.Beach => ReliefLimits.SeaLevel + (ShoreSlope * (0.5f - WaterShare(map, level, cx, cy))),
                    _ => stored[i],
                };
            }
        }
    }

    /// <summary>
    /// Each corner's shown height in <paramref name="area"/>: a dry or water corner the weighted mean of its neighbours' heights before the
    /// evening (<paramref name="first"/>), rock scaled from the local foot, the others those heights.
    /// </summary>
    private static void Even(AdventureMap map, int level, sbyte[] stored, Kind[] kinds, float[] first, float[] shown, CornerArea area)
    {
        var (stride, rows) = (map.Width + 1, map.Height + 1);
        for (var cy = area.Top; cy <= area.Bottom; cy++)
        {
            for (var cx = area.Left; cx <= area.Right; cx++)
            {
                var i = (cy * stride) + cx;
                var rock = kinds[i] == Kind.Rock && stored[i] > ReliefLimits.WalkableMax;
                if (!rock && kinds[i] is not (Kind.Dry or Kind.Water))
                {
                    shown[i] = first[i];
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
                            Kind.Foot => rock,
                            Kind.Beach or Kind.Cliff when rock => GroundKinds.Around(map, level, x, y).HasRock,
                            Kind.Beach => true,
                            Kind.Dry or Kind.Cliff => kinds[i] == Kind.Dry && Math.Abs(stored[n] - own) <= Threshold,
                            Kind.Water => water,
                            _ => false,
                        };
                        if (counts)
                        {
                            var weight = Weights[dx + Radius] * Weights[dy + Radius];
                            sum += weight * (rock ? stored[n] : first[n]);
                            total += weight;
                        }
                    }
                }

                if (rock)
                {
                    // Use the shared edge, including the waterline. Farther in, keep the shaper's grass fallback
                    // unless the full climb still leaves a higher plateau underneath the ridge.
                    const int climb = ReliefShaper.CliffRise + ((ReliefShaper.DepthReach - 1) * ReliefShaper.RockClimb);
                    var foot = total > 0 ? sum / total : Math.Max(DeepFoot, own - climb);
                    shown[i] = float.Lerp(foot, own, RockScale);
                    continue;
                }

                // Dry ground stays out of the water, at least where it was; water's bed stays under the surface.
                var mean = sum / total;
                shown[i] = water ? Math.Min(mean, Under) : Math.Max(mean, Math.Min(own, ReliefLimits.SeaLevel + 0.5f));
            }
        }
    }

    /// <summary>The whole level's cliff coasts, and the tiles round a lip (without the ring past them that <see cref="CliffCoast.Tiles"/> adds).</summary>
    private static (CliffCoast Coast, bool[] Lips) CoastOf(AdventureMap map, int level, Kind[] kinds, float[] shown)
    {
        var tiles = new CornerArea(0, 0, map.Width - 1, map.Height - 1);
        var coast = new CliffCoast(new float[shown.Length], new float[shown.Length], new float[shown.Length], new bool[map.Width * map.Height]);
        var lips = new bool[map.Width * map.Height];
        CoastCorners(map, level, kinds, shown, coast, CornerArea.Whole(map));
        Lips(map, kinds, lips, tiles);
        Grown(map, lips, coast.Tiles, tiles);
        return (coast, lips);
    }

    /// <summary>
    /// The cliff coasts' two grounds and the share of water at the corners of <paramref name="area"/>: above, the lips and dry ground, the water
    /// corners next to a lip taking the lips' mean (the land running on over the water); below, the bed, the lips and dry corners taking the mean
    /// of the water corners next to them (or <see cref="CliffFoot"/>).
    /// </summary>
    private static void CoastCorners(AdventureMap map, int level, Kind[] kinds, float[] shown, CliffCoast coast, CornerArea area)
    {
        var (stride, rows) = (map.Width + 1, map.Height + 1);
        var (upper, lower, share) = (coast.Upper, coast.Lower, coast.Share);
        for (var cy = area.Top; cy <= area.Bottom; cy++)
        {
            for (var cx = area.Left; cx <= area.Right; cx++)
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

                (upper[i], lower[i]) = (shown[i], shown[i]);
                if (kinds[i] == Kind.Water && lipCount > 0)
                {
                    upper[i] = lips / lipCount;
                }
                else if (kinds[i] != Kind.Water)
                {
                    lower[i] = Math.Min(bedCount > 0 ? beds / bedCount : CliffFoot, CliffFoot);
                }
            }
        }
    }

    /// <summary>The tiles of <paramref name="area"/> (in tiles, held to the map) round a lip: those with a lip among their four corners.</summary>
    private static void Lips(AdventureMap map, Kind[] kinds, bool[] lips, CornerArea area)
    {
        var stride = map.Width + 1;
        for (var y = Math.Max(area.Top, 0); y <= Math.Min(area.Bottom, map.Height - 1); y++)
        {
            for (var x = Math.Max(area.Left, 0); x <= Math.Min(area.Right, map.Width - 1); x++)
            {
                var i = (y * stride) + x;
                lips[(y * map.Width) + x] = kinds[i] == Kind.Cliff || kinds[i + 1] == Kind.Cliff || kinds[i + stride] == Kind.Cliff
                    || kinds[i + stride + 1] == Kind.Cliff;
            }
        }
    }

    /// <summary>
    /// The tiles of <paramref name="area"/> (in tiles, held to the map) that take the coast's surface: round a lip or next to such a tile, so where
    /// the coast's surface meets the plain one neither reads a lip (<see cref="CliffCoast.Tiles"/>).
    /// </summary>
    private static void Grown(AdventureMap map, bool[] lips, bool[] grown, CornerArea area)
    {
        for (var y = Math.Max(area.Top, 0); y <= Math.Min(area.Bottom, map.Height - 1); y++)
        {
            for (var x = Math.Max(area.Left, 0); x <= Math.Min(area.Right, map.Width - 1); x++)
            {
                var near = false;
                for (var ny = Math.Max(y - 1, 0); ny <= Math.Min(y + 1, map.Height - 1) && !near; ny++)
                {
                    for (var nx = Math.Max(x - 1, 0); nx <= Math.Min(x + 1, map.Width - 1) && !near; nx++)
                    {
                        near = lips[(ny * map.Width) + nx];
                    }
                }

                grown[(y * map.Width) + x] = near;
            }
        }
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

    /// <summary>
    /// A level worked out at <see cref="Revision"/> of the map: what it was worked out from (the tiles' terrain and the stored corners), its
    /// steps (the corners' kinds and their heights before the evening, the count of lips, the tiles round a lip) and its results, so a change
    /// works out only what it reaches. Never changed once made.
    /// </summary>
    private sealed record Level(
        int Revision, int Width, int Height, TerrainType[] Terrain, sbyte[] Stored, Kind[] Kinds, float[] First, float[] Corners, int Cliffs,
        CliffCoast? Coast, bool[]? Lips);

    private sealed class Kept
    {
        public Level?[] Levels = []; // a field: read and written with Volatile
    }
}

/// <summary>
/// A level's cliff coasts as the surface draws them (<see cref="ShownRelief.Coast"/>, ADR-483), each array by corner as
/// <see cref="ShownRelief.Corners"/>: the ground above the cliffs (<see cref="Upper"/>), the bed below them (<see cref="Lower"/>), and the
/// share of water round each corner (<see cref="Share"/>); <see cref="Tiles"/> marks, row by row, the tiles round a lip and the ring past them,
/// whose surface they make.
/// </summary>
public sealed record CliffCoast(float[] Upper, float[] Lower, float[] Share, bool[] Tiles);
