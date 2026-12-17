using EternalWars.Core.Domain.Common;

namespace EternalWars.Core.Domain.Map;

/// <summary>
/// The ground as the 3D view shows it (ADR-209, ADR-478): a smooth surface through the shown corner heights (<see cref="ShownRelief"/>: the
/// stored ones with the rounding steps of gentle ground evened out), so hills read rounded instead of faceted; and over rock tiles a cliff that
/// rises from the edge it shares with walkable ground or water (<see cref="RockLift"/>), so even a rock wall one tile wide stands up as rock.
/// Round a cliff coast's lips (<see cref="ShownRelief.Coast"/>, ADR-483) the surface is the ground above the cliff down to the bed below it,
/// the face where the share of water round the point crosses a half (<see cref="CliffFace"/>), so the cliff runs along the coast's line.
/// Rendering only; rules sample the relief bilinearly (<see cref="AdventureMap.GroundHeightAt(int, float, float)"/>).
/// </summary>
/// <remarks>
/// Monotone bicubic: a cubic along x through each of four rows of corners, then one along y through those, each with Catmull-Rom tangents
/// limited as Fritsch and Carlson limit them. So the surface passes through every corner, is smooth across tile edges, never rises above or
/// dips below a tile's own four corners (no ripple at a cliff's foot), and flat ground stays exactly flat. Corners past the map's edge take the
/// nearest edge corner's height, as the bilinear sampling does.
/// </remarks>
public static class ReliefSurface
{
    /// <summary>How high rock stands above the surface through its corners, at most, in cells: a cliff's lip and a thin wall's ridge (ADR-478).</summary>
    public const float RockLift = 1.5f;

    /// <summary>
    /// How much of the tile-wide square round a point must be rock for the rock to stand at its full lift: from a half (the edge it shares with
    /// other ground) the cliff rises until this share, about 0.4 tile in along a straight edge.
    /// </summary>
    public const float CliffTop = 0.92f;

    /// <summary>How much the rock's lift varies from place to place, either way (a broken skyline).</summary>
    private const float LiftVariation = 0.35f;

    /// <summary>The most the rock's lift adds anywhere, in cells.</summary>
    public const float MostLift = RockLift * (1 + LiftVariation);

    /// <summary>
    /// How far either side of a half the share of water runs across a cliff coast's face (ADR-483); the share changes by about a half a tile
    /// across a coast, so the face is about a third of a tile wide.
    /// </summary>
    public const float CliffFace = 0.08f;

    /// <summary>
    /// The shown ground's height in cell widths at a point given in tile units, where tile (x, y)'s centre is (x, y) and its corners are half a
    /// tile away; points outside the map take the nearest edge.
    /// </summary>
    public static float HeightAt(AdventureMap map, int level, float x, float y)
    {
        var shown = ShownRelief.Coast(map, level) is { } coast && OnCoast(coast, map, x, y)
            ? CoastAt(coast, map, x, y)
            : Surface(ShownRelief.Corners(map, level), map, x, y);
        return (shown / ReliefLimits.StepsPerCell) + Lift(map, level, x, y);
    }

    /// <summary>The monotone bicubic through <paramref name="corners"/> (one per corner, as <see cref="ShownRelief.Corners"/>) at a point.</summary>
    private static float Surface(float[] corners, AdventureMap map, float x, float y)
    {
        var u = Math.Clamp(x + 0.5f, 0f, map.Width);
        var v = Math.Clamp(y + 0.5f, 0f, map.Height);
        var cx = Math.Min((int)MathF.Floor(u), map.Width - 1);
        var cy = Math.Min((int)MathF.Floor(v), map.Height - 1);
        var (fx, fy) = (u - cx, v - cy);
        var stride = map.Width + 1;
        float Row(int row)
        {
            var cornerY = Math.Clamp(cy + row, 0, map.Height);
            float At(int dx) => corners[(cornerY * stride) + Math.Clamp(cx + dx, 0, map.Width)];
            return Monotone(At(-1), At(0), At(1), At(2), fx);
        }

        return Monotone(Row(-1), Row(0), Row(1), Row(2), fy);
    }

    /// <summary>Whether the point lies in a tile round a cliff coast's lip.</summary>
    private static bool OnCoast(CliffCoast coast, AdventureMap map, float x, float y)
    {
        var tx = Math.Clamp((int)MathF.Floor(x + 0.5f), 0, map.Width - 1);
        var ty = Math.Clamp((int)MathF.Floor(y + 0.5f), 0, map.Height - 1);
        return coast.Tiles[(ty * map.Width) + tx];
    }

    /// <summary>Carry the continuous shore position and dry lip into the cliff material (ADR-622).
    /// A triangle can span the whole drop, so its slope alone cannot place the rim.</summary>
    public static (float Water, float Lip) CoastProfile(CliffCoast coast, AdventureMap map, float x, float y)
    {
        if (!OnCoast(coast, map, x, y))
        {
            return default;
        }

        return (Surface(coast.Share, map, x, y), Math.Max(0, Surface(coast.Upper, map, x, y) - ReliefLimits.SeaLevel) / ReliefLimits.StepsPerCell);
    }

    /// <summary>A cliff coast's surface at a point, in eighths: the ground above where little water lies round it, the bed where much does.</summary>
    private static float CoastAt(CliffCoast coast, AdventureMap map, float x, float y)
    {
        var t = Math.Clamp(((Surface(coast.Share, map, x, y) - 0.5f) / (2 * CliffFace)) + 0.5f, 0f, 1f);
        var (upper, lower) = (Surface(coast.Upper, map, x, y), Surface(coast.Lower, map, x, y));
        return upper + ((lower - upper) * t * t * (3 - (2 * t)));
    }

    /// <summary>
    /// How far rock stands above the surface through the corners at a point (tile units, as <see cref="HeightAt"/>), in cells: 0 off rock; it
    /// follows the share of rock in the tile-wide square round the point, rising smoothly from a half (on the edge rock shares with walkable
    /// ground or water) to <see cref="CliffTop"/>, where it is the full <see cref="RockLift"/> (give or take <see cref="LiftVariation"/>, from a
    /// noise). So a rock wall one tile wide stands up along its middle, and the rock's corners are rounded instead of square. Past the map's edge
    /// the edge tiles go on.
    /// </summary>
    public static float Lift(AdventureMap map, int level, float x, float y)
    {
        x = Math.Clamp(x, -0.5f, map.Width - 0.5f);
        y = Math.Clamp(y, -0.5f, map.Height - 0.5f);
        var (tx, ty) = (Math.Clamp((int)MathF.Round(x), 0, map.Width - 1), Math.Clamp((int)MathF.Round(y), 0, map.Height - 1));

        // The square from x - ½ to x + ½ overlaps the tile column at tx + d by this much (d = -1, 0, 1); likewise the rows.
        static float Overlap(float at, int tile, int d) => Math.Max(0, Math.Min(at + 0.5f, tile + d + 0.5f) - Math.Max(at - 0.5f, tile + d - 0.5f));
        var share = 0f;
        for (var dy = -1; dy <= 1; dy++)
        {
            var down = Overlap(y, ty, dy);
            if (down <= 0)
            {
                continue;
            }

            for (var dx = -1; dx <= 1; dx++)
            {
                var across = Overlap(x, tx, dx);
                if (across > 0 && map.GetTerrain(new(Math.Clamp(tx + dx, 0, map.Width - 1), Math.Clamp(ty + dy, 0, map.Height - 1), level)) == TerrainType.Rock)
                {
                    share += across * down;
                }
            }
        }

        if (share <= 0.5f)
        {
            return 0;
        }

        var t = Math.Min((share - 0.5f) / (CliffTop - 0.5f), 1f);
        var rise = t * t * (3 - (2 * t));
        return RockLift * rise * (1 + (LiftVariation * ((2 * Noise(x * 1.7f, y * 1.7f)) - 1)));
    }

    /// <summary>Smooth value noise in 0 … 1 (display only, so floating point is fine).</summary>
    private static float Noise(float x, float y)
    {
        var (ix, iy) = ((int)MathF.Floor(x), (int)MathF.Floor(y));
        var (fx, fy) = (x - ix, y - iy);
        (fx, fy) = (fx * fx * (3 - (2 * fx)), fy * fy * (3 - (2 * fy)));
        static float Hash(int x, int y)
        {
            var h = unchecked((uint)((x * 374761393) + (y * 668265263)));
            h = unchecked((h ^ (h >> 13)) * 1274126177u);
            return (h ^ (h >> 16)) / (float)uint.MaxValue;
        }

        var top = Hash(ix, iy) + ((Hash(ix + 1, iy) - Hash(ix, iy)) * fx);
        var bottom = Hash(ix, iy + 1) + ((Hash(ix + 1, iy + 1) - Hash(ix, iy + 1)) * fx);
        return top + ((bottom - top) * fy);
    }

    /// <summary>
    /// <see cref="HeightAt"/> on a grid of <paramref name="columns"/> × <paramref name="rows"/> points, the first at (<paramref name="left"/>,
    /// <paramref name="top"/>) and the next <paramref name="step"/> on (tile units); indexed [column, row]. Each corner row's cubic along x is
    /// worked out once a column, so a mesh's worth of points costs about one cubic each.
    /// </summary>
    public static float[,] Grid(AdventureMap map, int level, float left, float top, float step, int columns, int rows) =>
        Grid(map, level, left, top, step, 0, 0, columns, rows);

    /// <summary>
    /// Part of a <see cref="Grid(AdventureMap, int, float, float, float, int, int)"/>: its points from column <paramref name="firstColumn"/> and row
    /// <paramref name="firstRow"/> on, each exactly as the whole grid works it out (its place is <paramref name="left"/> + column × step), so a
    /// part worked out again after an edit matches the whole (ADR-533). Indexed [column − first, row − first].
    /// </summary>
    public static float[,] Grid(AdventureMap map, int level, float left, float top, float step, int firstColumn, int firstRow, int columns, int rows)
    {
        // Where each point falls: its tile's first corner and how far across it.
        static (int Corner, float Fraction) Place(float at, int size)
        {
            var u = Math.Clamp(at + 0.5f, 0f, size);
            var corner = Math.Min((int)MathF.Floor(u), size - 1);
            return (corner, u - corner);
        }

        var across = new (int Corner, float Fraction)[columns];
        for (var i = 0; i < columns; i++)
        {
            across[i] = Place(left + ((firstColumn + i) * step), map.Width);
        }

        var down = new (int Corner, float Fraction)[rows];
        for (var j = 0; j < rows; j++)
        {
            down[j] = Place(top + ((firstRow + j) * step), map.Height);
        }

        // The corner rows the points read: one before the first point's tile to two past the last's, within the map.
        var topCorner = Math.Max(down.Min(d => d.Corner) - 1, 0);
        var bottomCorner = Math.Min(down.Max(d => d.Corner) + 2, map.Height);
        var corners = ShownRelief.Corners(map, level);
        var stride = map.Width + 1;
        var alongX = new float[columns, bottomCorner - topCorner + 1];
        for (var row = topCorner; row <= bottomCorner; row++)
        {
            for (var i = 0; i < columns; i++)
            {
                var (cx, fx) = across[i];
                float At(int dx) => corners[(row * stride) + Math.Clamp(cx + dx, 0, map.Width)];
                alongX[i, row - topCorner] = Monotone(At(-1), At(0), At(1), At(2), fx);
            }
        }

        var heights = new float[columns, rows];
        var coast = ShownRelief.Coast(map, level);
        var rock = RockNear(map, level, left + (firstColumn * step), top + (firstRow * step), left + ((firstColumn + columns - 1) * step), top + ((firstRow + rows - 1) * step));
        for (var j = 0; j < rows; j++)
        {
            var (cy, fy) = down[j];
            var (r0, r1, r2, r3) = (Math.Max(cy - 1, 0) - topCorner, cy - topCorner, cy + 1 - topCorner, Math.Min(cy + 2, map.Height) - topCorner);
            for (var i = 0; i < columns; i++)
            {
                var (x, y) = (left + ((firstColumn + i) * step), top + ((firstRow + j) * step));
                var shown = coast is not null && OnCoast(coast, map, x, y)
                    ? CoastAt(coast, map, x, y)
                    : Monotone(alongX[i, r0], alongX[i, r1], alongX[i, r2], alongX[i, r3], fy);
                heights[i, j] = (shown / ReliefLimits.StepsPerCell) + (rock ? Lift(map, level, x, y) : 0f);
            }
        }

        return heights;
    }

    /// <summary>
    /// Whether a tile <see cref="Lift"/> reads for a point from (<paramref name="left"/>, <paramref name="top"/>) to (<paramref name="right"/>,
    /// <paramref name="bottom"/>) is rock: without one, rock lifts none of them (ADR-533).
    /// </summary>
    private static bool RockNear(AdventureMap map, int level, float left, float top, float right, float bottom)
    {
        static int Tile(float at, int size) => Math.Clamp((int)MathF.Round(Math.Clamp(at, -0.5f, size - 0.5f)), 0, size - 1);
        var (x0, x1) = (Math.Max(Tile(left, map.Width) - 1, 0), Math.Min(Tile(right, map.Width) + 1, map.Width - 1));
        var (y0, y1) = (Math.Max(Tile(top, map.Height) - 1, 0), Math.Min(Tile(bottom, map.Height) + 1, map.Height - 1));
        var terrain = map.Terrains(level);
        for (var y = y0; y <= y1; y++)
        {
            if (terrain.Slice((y * map.Width) + x0, x1 - x0 + 1).Contains(TerrainType.Rock))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// The corners whose tiles' shown ground moves when <paramref name="changed"/> corners change: a shown corner reads the stored ones
    /// <see cref="ShownRelief.Radius"/> around it, and the surface over a tile one corner past its own on every side, so a tile
    /// <see cref="CornerArea.Touches"/> the result when its shown ground depends on the change.
    /// </summary>
    public static CornerArea Reach(CornerArea changed) => changed.Grow(1 + ShownRelief.Radius);

    /// <summary>
    /// The corners whose tiles' shown ground moves when the terrain of <paramref name="painted"/> tiles changes (with the heights left as they are):
    /// which corners count as dry ground or shore (<see cref="ShownRelief"/>: a shore corner reads the 4 × 4 tiles round it) and where rock rises (<see cref="Lift"/>).
    /// </summary>
    public static CornerArea ReachOfPaint(IEnumerable<MapPosition> painted) => Reach(CornerArea.Of(painted).Grow(2));

    /// <summary>
    /// The cubic between <paramref name="p1"/> (at t = 0) and <paramref name="p2"/> (at t = 1), with <paramref name="p0"/> and
    /// <paramref name="p3"/> a step before and after, that stays between <paramref name="p1"/> and <paramref name="p2"/>.
    /// </summary>
    internal static float Monotone(float p0, float p1, float p2, float p3, float t)
    {
        var (before, across, after) = (p1 - p0, p2 - p1, p3 - p2);
        var (m1, m2) = (Tangent(before, across), Tangent(across, after));
        var (t2, t3) = (t * t, t * t * t);
        return (((2 * t3) - (3 * t2) + 1) * p1) + ((t3 - (2 * t2) + t) * m1) + (((-2 * t3) + (3 * t2)) * p2) + ((t3 - t2) * m2);
    }

    /// <summary>Catmull-Rom's tangent between two steps; none at a peak, a dip or a flat step, and at most three times the smaller step.</summary>
    private static float Tangent(float before, float after)
    {
        if (before * after <= 0)
        {
            return 0;
        }

        var limit = 3 * Math.Min(Math.Abs(before), Math.Abs(after));
        return Math.Sign(after) * Math.Min(Math.Abs(before + after) / 2, limit);
    }
}
