namespace EternalWars.Core.Domain.Cursors;

/// <summary>
/// The small number a cursor carries at its bottom right, which the cursor art does not have: a route's days from the second on
/// (<see cref="DaysBadge"/>, ADR-204) or the share of its damage a shot keeps, below one (<see cref="Battles.ShotFactor"/>, ADR-553: 1/2, 7/8). Light
/// digits on a dark plate with a light rim and cut corners, laid out as pixels here so every front-end draws the same badge; the digits and
/// the fraction's slash are a 5 × 7 pixel font drawn at <see cref="Scale"/> times its size.
/// </summary>
public static class CursorBadge
{
    /// <summary>How many screen pixels one font pixel takes.</summary>
    public const int Scale = 2;

    private const int GlyphWidth = 5;
    private const int GlyphHeight = 7;
    private const int Gap = 1;
    private const int Padding = 2; // plate pixels between the rim and the digits
    private const int Rim = 1;

    private static readonly string[][] Digits =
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

    private static readonly string[] Slash = ["....#", "...#.", "...#.", "..#..", ".#...", ".#...", "#...."];

    /// <summary>
    /// What <paramref name="choice"/>'s cursor carries on its badge: the route's days from the second on, else a shot's factor while the shot
    /// loses damage; null for none.
    /// </summary>
    public static string? Text(CursorChoice choice) =>
        DaysBadge.Shows(choice) ? DaysBadge.Shown(choice.Days).ToString(System.Globalization.CultureInfo.InvariantCulture)
        : choice.Shot is { IsPenalty: true } shot ? shot.ToString()
        : null;

    /// <summary>
    /// The badge for <paramref name="text"/> (digits and slashes; any other character is drawn as a gap) as pixels, indexed <c>[y, x]</c> from the
    /// top left.
    /// </summary>
    public static BadgePixel[,] Layout(string text)
    {
        var inner = Rim + Padding;
        var width = (text.Length * GlyphWidth + (Math.Max(1, text.Length) - 1) * Gap) * Scale + 2 * inner;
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
            if (Glyph(text[i]) is not { } glyph)
            {
                continue;
            }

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

    private static string[]? Glyph(char c) => c switch
    {
        >= '0' and <= '9' => Digits[c - '0'],
        '/' => Slash,
        _ => null,
    };
}
