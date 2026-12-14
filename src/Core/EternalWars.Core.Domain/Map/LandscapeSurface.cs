namespace EternalWars.Core.Domain.Map;

/// <summary>
/// Final draw surface (ADR-573). Smooth swells over authored relief, shared by mesh, picking, paths and
/// things standing on the map. The original <see cref="ReliefSurface"/> remains available for exact relief.
/// </summary>
public static class LandscapeSurface
{
    /// <summary>Maximum departure from the base surface, in tile widths.</summary>
    public const float Amplitude = 0.28f;

    public static float HeightAt(AdventureMap map, int level, float x, float y) =>
        Roll(map, x, y, ReliefSurface.HeightAt(map, level, x, y));

    public static float[,] Grid(AdventureMap map, int level, float left, float top, float step, int columns, int rows) =>
        Grid(map, level, left, top, step, 0, 0, columns, rows);

    public static float[,] Grid(AdventureMap map, int level, float left, float top, float step, int firstColumn, int firstRow, int columns, int rows)
    {
        var heights = ReliefSurface.Grid(map, level, left, top, step, firstColumn, firstRow, columns, rows);
        for (var j = 0; j < rows; j++)
        {
            for (var i = 0; i < columns; i++)
            {
                heights[i, j] = Roll(map, left + ((firstColumn + i) * step), top + ((firstRow + j) * step), heights[i, j]);
            }
        }

        return heights;
    }

    private static float Roll(AdventureMap map, float x, float y, float height)
    {
        // Keep the water bed and surf still. Fade in over the bank with zero derivative at both ends.
        const float beach = ((float)ReliefLimits.SeaLevel / ReliefLimits.StepsPerCell) + 0.35f;
        if (height <= beach)
        {
            return height;
        }

        x = Math.Clamp(x, -0.5f, map.Width - 0.5f);
        y = Math.Clamp(y, -0.5f, map.Height - 0.5f);
        var t = Math.Min(1f, (height - beach) / 0.65f);
        var fade = t * t * (3 - (2 * t));
        var ridges = MathF.Sin((1.13f * x) + (0.56f * y)) * MathF.Cos((0.85f * y) - (0.34f * x));
        var swells = MathF.Sin((0.75f * y) + (0.16f * x));
        return height + (Amplitude * fade * ((0.65f * ridges) + (0.35f * swells)));
    }
}
