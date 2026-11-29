namespace EternalWars.Core.Domain.Cursors;

/// <summary>One pixel of the days badge (<see cref="DaysBadge"/>).</summary>
public enum BadgePixel : byte
{
    /// <summary>Outside the badge: the cursor's own image shows.</summary>
    Clear,

    /// <summary>The dark plate behind the digits.</summary>
    Plate,

    /// <summary>The plate's light rim.</summary>
    Rim,

    /// <summary>A digit's light stroke.</summary>
    Digit,
}

/// <summary>
/// The badge with the days a move takes, which the game draws at the bottom right of the adventure map's route cursors (the horse and the
/// others that carry <see cref="CursorChoice.Days"/>) from the second day on (ADR-204; the cursor art has no numbers): light digits on a dark
/// plate with a light rim and cut corners. Laid out as pixels here so every front-end draws the same badge; the digits are a 5 × 7 pixel
/// font drawn at <see cref="Scale"/> times its size.
/// </summary>
public static class DaysBadge
{
    /// <summary>How many screen pixels one font pixel takes.</summary>
    public const int Scale = 2;

    /// <summary>The most days the badge shows; a longer route shows this.</summary>
    public const int MaxDays = 99;

    private const int GlyphWidth = 5;
    private const int GlyphHeight = 7;
    private const int Gap = 1;
    private const int Padding = 2; // plate pixels between the rim and the digits
    private const int Rim = 1;

    private static readonly string[][] Glyphs =
    [
        [".###.", "#...#", "#...#", "#...#", "#...#", "#...#", ".###."],
        ["..#..", ".##..", "..#..", "..#..", "..#..", "..#..", ".###."],
        [".###.", "#...#", "....#", "...#.", "..#..", ".#...", "#####"],
        [".###.", "#...#", "....#", "..##.", "....#", "#...#", ".###."],
        ["...#.", "..##.", ".#.#.", "#..#.", "#####", "...#.", "...#."],
        ["#####", "#....", "####.", "....#", "....#", "#...#", ".###."],
        ["..##.", ".#...", "#....", "####.", "#...#", "#...#", ".###."],
        ["#####", "....#", "...#.", "..#..", ".#...", ".#...", ".#..."],
        [".###.", "#...#", "#...#", ".###.", "#...#", "#...#", ".###."],
        [".###.", "#...#", "#...#", ".####", "....#", "...#.", ".##.."],
    ];

    /// <summary>Whether <paramref name="choice"/>'s cursor carries the badge: a route of two days or more.</summary>
    public static bool Shows(CursorChoice choice) => choice.Days >= 2;

    /// <summary>The number the badge shows for <paramref name="days"/>: at most <see cref="MaxDays"/>.</summary>
    public static int Shown(int days) => Math.Clamp(days, 0, MaxDays);

    /// <summary>The badge for <paramref name="days"/> (clamped by <see cref="Shown"/>) as pixels, indexed <c>[y, x]</c> from the top left.</summary>
    public static BadgePixel[,] Layout(int days)
    {
        var text = Shown(days).ToString(System.Globalization.CultureInfo.InvariantCulture);
        var inner = Rim + Padding;
        var width = (text.Length * GlyphWidth + (text.Length - 1) * Gap) * Scale + 2 * inner;
        var height = GlyphHeight * Scale + 2 * inner;
        var pixels = new BadgePixel[height, width];
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                var edgeX = x < Rim || x >= width - Rim;
                var edgeY = y < Rim || y >= height - Rim;
                pixels[y, x] = edgeX && edgeY ? BadgePixel.Clear : edgeX || edgeY ? BadgePixel.Rim : BadgePixel.Plate;
            }
        }

        for (var i = 0; i < text.Length; i++)
        {
            var glyph = Glyphs[text[i] - '0'];
            var left = inner + i * (GlyphWidth + Gap) * Scale;
            for (var gy = 0; gy < GlyphHeight; gy++)
            {
                for (var gx = 0; gx < GlyphWidth; gx++)
                {
                    if (glyph[gy][gx] != '#')
                    {
                        continue;
                    }

                    for (var s = 0; s < Scale * Scale; s++)
                    {
                        pixels[inner + gy * Scale + s / Scale, left + gx * Scale + s % Scale] = BadgePixel.Digit;
                    }
                }
            }
        }

        return pixels;
    }
}
