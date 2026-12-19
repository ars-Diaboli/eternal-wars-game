namespace EternalWars.Core.Domain.Map;

/// <summary>
/// Final draw surface (ADR-573, ADR-609). Terrain forms over authored relief, shared by mesh, picking, paths and
/// things standing on the map. The original <see cref="ReliefSurface"/> remains available for exact relief.
/// </summary>
public static class LandscapeSurface
{
    private const float BroadRoll = 0.14f;
    private const float LocalRelief = 0.46f;
    private const float MeadowStrength = 0.30f;
    private const float DuneStrength = 0.50f;
    private const float DriftStrength = 0.70f;

    /// <summary>Maximum departure from the base surface, in tile widths.</summary>
    public const float Amplitude = BroadRoll + (LocalRelief * DriftStrength);

    public static float HeightAt(AdventureMap map, int level, float x, float y) =>
        Roll(map, level, x, y, ReliefSurface.HeightAt(map, level, x, y));

    public static float[,] Grid(AdventureMap map, int level, float left, float top, float step, int columns, int rows) =>
        Grid(map, level, left, top, step, 0, 0, columns, rows);

    public static float[,] Grid(AdventureMap map, int level, float left, float top, float step, int firstColumn, int firstRow, int columns, int rows)
    {
        var heights = ReliefSurface.Grid(map, level, left, top, step, firstColumn, firstRow, columns, rows);
        for (var j = 0; j < rows; j++)
        {
            for (var i = 0; i < columns; i++)
            {
                heights[i, j] = Roll(map, level, left + ((firstColumn + i) * step), top + ((firstRow + j) * step), heights[i, j]);
            }
        }

        return heights;
    }

    private static float Roll(AdventureMap map, int level, float x, float y, float height)
    {
        // Keep the waves in the land clear of the surf.
        const float beach = ((float)ReliefLimits.SeaLevel / ReliefLimits.StepsPerCell) + 0.35f;
        if (Math.Abs(height) < 0.45f)
        {
            height = Shore(map, level, x, y, height);
        }

        if (height <= beach)
        {
            return height;
        }

        x = Math.Clamp(x, -0.5f, map.Width - 0.5f);
        y = Math.Clamp(y, -0.5f, map.Height - 0.5f);
        var fade = Smooth(Math.Min(1f, (height - beach) / 0.65f));
        var swell = MathF.Sin((0.75f * y) + (0.16f * x) + (0.85f * MathF.Sin(x * 0.54f)));
        return height + (fade * ((BroadRoll * swell) + (LocalRelief * FormAt(map, level, x, y))));
    }

    // At sea level an unraised beach can have the same height as every corner along
    // the boundary. Give the bed a continuous slope through that band (ADR-626).
    // Quadratic B-spline weights keep the contour and its derivative continuous
    // as tiles enter the stencil. Even an isolated water cell has a wet centre.
    private static float Shore(AdventureMap map, int level, float x, float y, float height)
    {
        x = Math.Clamp(x, -0.5f, map.Width - 0.5f);
        y = Math.Clamp(y, -0.5f, map.Height - 0.5f);
        var cx = Math.Clamp((int)(x + 0.5f), 0, map.Width - 1);
        var cy = Math.Clamp((int)(y + 0.5f), 0, map.Height - 1);
        var left = Math.Max(0, cx - 1);
        var right = Math.Min(map.Width - 1, cx + 1);
        var dx = x - cx;
        var dy = y - cy;
        static float Weight(float t) => 0.5f * (t + 0.5f) * (t + 0.5f);
        static float Water(TerrainType t) => t is TerrainType.ShallowWater or TerrainType.Water ? 1f : 0f;
        float Row(int row)
        {
            var tiles = map.Terrains(level);
            var offset = row * map.Width;
            var mid = Water(tiles[offset + cx]);
            return mid + ((Water(tiles[offset + left]) - mid) * Weight(-dx)) + ((Water(tiles[offset + right]) - mid) * Weight(dx));
        }

        var middle = Row(cy);
        var share = middle + ((Row(Math.Max(0, cy - 1)) - middle) * Weight(-dy))
            + ((Row(Math.Min(map.Height - 1, cy + 1)) - middle) * Weight(dy));
        if (share <= 0f || share >= 1f)
        {
            return height;
        }

        // Leave the bed and the upper bank intact. A little long variation bends
        // straight shores without moving the shoreline across a tile centre.
        var blend = Smooth(Math.Min(1f, 3.2f * Math.Min(share, 1f - share)))
            * Smooth(Math.Min(1f, (0.45f - Math.Abs(height)) / 0.09f));
        var bend = (0.027f * MathF.Sin((1.57f * x) + (1.29f * y))) + (0.017f * MathF.Sin((2.61f * y) - (2.38f * x)));
        return float.Lerp(height, (0.455f + bend - share) * 0.22f, blend);
    }

    // Blend continuous profiles between tile centres. Anchoring the waves to the map keeps them
    // identical in adjacent mesh chunks, on a brush repaint and in individual ground queries.
    private static float FormAt(AdventureMap map, int level, float x, float y)
    {
        var ix = (int)MathF.Floor(x);
        var iy = (int)MathF.Floor(y);
        var left = Math.Max(ix, 0);
        var right = Math.Min(ix + 1, map.Width - 1);
        var top = Math.Max(iy, 0) * map.Width;
        var bottom = Math.Min(iy + 1, map.Height - 1) * map.Width;
        var tiles = map.Terrains(level);
        var a = tiles[top + left];
        var b = tiles[top + right];
        var c = tiles[bottom + left];
        var d = tiles[bottom + right];
        var first = Form(a, x, y);
        if (a == b && a == c && a == d)
        {
            return first;
        }

        var across = Smooth(x - ix);
        var upper = float.Lerp(first, Form(b, x, y), across);
        var lower = float.Lerp(Form(c, x, y), Form(d, x, y), across);
        return float.Lerp(upper, lower, Smooth(y - iy));
    }

    private static float Smooth(float t) => t * t * (3 - (2 * t));

    // Only the added forms are scaled by terrain. Keep the low, long swell underneath them.
    private static float Form(TerrainType terrain, float x, float y)
    {
        if (terrain == TerrainType.Sand)
        {
            // Bend a dune front along the wind. The second harmonic shortens the lee slope.
            var along = (0.58f * x) - (0.34f * y);
            var phase = (0.82f * x) + (1.16f * y) + (1.38f * MathF.Sin(along)) + MathF.Sin(0.39f * x);
            var crest = MathF.Sin(phase) - (0.16f * MathF.Sin(2 * phase));
            var dune = (0.68f + (0.26f * MathF.Sin((0.49f * x) + (0.34f * y)))) * crest;
            return DuneStrength * float.Lerp(dune, Channel(x, y), 0.56f * Outcrop(x, y));
        }

        if (terrain == TerrainType.Snow)
        {
            var folds = MathF.Sin((0.88f * x) + (0.47f * y));
            var drift = MathF.Cos((1.31f * y) - (0.64f * x) + (1.2f * folds));
            var bank = MathF.Sin((0.43f * x) - (1.67f * y) + folds);
            return DriftStrength * float.Lerp((0.68f * drift) + (0.32f * folds),
                (0.78f * bank) - (0.21f * MathF.Sin(2.62f * y - 1.28f * x + folds)), 0.56f * Outcrop(x, y));
        }

        var hills = MathF.Sin((1.13f * x) + (0.56f * y)) * MathF.Cos((0.85f * y) - (0.34f * x));
        if (terrain is TerrainType.Ice or TerrainType.Lava or TerrainType.Subterranean or TerrainType.Rough or TerrainType.Wasteland)
        {
            var form = terrain switch
            {
                TerrainType.Ice => 1f - (2f * Math.Abs(MathF.Sin((1.52f * x) + (0.44f * y) + (0.4f * hills)))),
                TerrainType.Lava or TerrainType.Subterranean => Math.Clamp(hills * 2.8f, -1f, 1f),
                _ => Channel(x, y),
            };
            return 0.40f * float.Lerp(hills, form, 0.32f + (0.68f * Outcrop(x, y)));
        }

        return (terrain == TerrainType.Grass ? MeadowStrength : 0.40f) * hills;
    }

    private static float Outcrop(float x, float y) =>
        Smooth(0.5f + (0.5f * MathF.Sin((0.31f * x) + (0.23f * y) + MathF.Cos(0.48f * y))));

    private static float Channel(float x, float y)
    {
        var cut = MathF.Sin((0.8f * x) + (0.37f * y) + (0.76f * MathF.Sin(0.89f * y)));
        return 0.62f - (1.62f * Smooth(Math.Max(0f, 1f - (cut * cut * 3f))));
    }
}
