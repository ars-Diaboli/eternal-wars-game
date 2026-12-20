namespace EternalWars.Core.Domain.Presentation;

/// <summary>Half-open tile bounds for a horizontal sheet at sea level, including the one-tile shore.</summary>
public readonly record struct WaterRectangle(int Left, int Top, int Right, int Bottom)
{
    /// <summary>Join equal runs on consecutive rows within one chunk or apron strip.</summary>
    public static void Append(List<WaterRectangle> output, ReadOnlySpan<bool> water, int width, int height,
        int left, int top, int right, int bottom)
    {
        var runs = new Dictionary<(int Left, int Right), int>();
        for (var y = top; y < bottom; y++)
        {
            var start = left;
            for (var x = left; x <= right; x++)
            {
                if (x != right && Covered(water, width, height, x, y)) continue;
                if (start < x)
                {
                    if (runs.TryGetValue((start, x), out var prior) && output[prior].Bottom == y)
                        output[prior] = output[prior] with { Bottom = y + 1 };
                    else
                    {
                        runs[(start, x)] = output.Count;
                        output.Add(new(start, y, x, y + 1));
                    }
                }
                start = x + 1;
            }
        }
    }

    private static bool Covered(ReadOnlySpan<bool> water, int width, int height, int x, int y)
    {
        // Continue the entire rim of covered tiles over the apron, including its corners.
        x = Math.Clamp(x, 0, width - 1);
        y = Math.Clamp(y, 0, height - 1);
        var left = Math.Max(0, x - 1);
        var right = Math.Min(width - 1, x + 1);
        for (var row = Math.Max(0, y - 1); row <= Math.Min(height - 1, y + 1); row++)
        for (var column = left; column <= right; column++)
            if (water[row * width + column]) return true;
        return false;
    }
}
