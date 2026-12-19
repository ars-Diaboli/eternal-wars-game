using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>Two small stamps shared across all steps and encounters of a map.</summary>
internal static class GroundMarks
{
    public static ImageTexture Hooves() => Make(64, 160, (x, y, grain) =>
    {
        var index = Mathf.FloorToInt(y * 4f);
        var u = (x - (index % 2 == 0 ? .29f : .71f)) * 5.3f;
        var v = ((y * 4 - index) - .5f) * 2.64f;
        var r = MathF.Sqrt(u * u + v * v) + grain * .06f;
        var edge = 1 - Mathf.SmoothStep(.68f, .98f, r);
        var opening = Mathf.SmoothStep(-.75f, -.26f, v);
        var rim = Mathf.SmoothStep(.28f, .59f, r) * opening;
        var shade = new Color("374e70", edge * (.26f + rim * .58f));
        return r > .84f && v < .16f
            ? new Color("f6fbff", .66f * (1 - Mathf.SmoothStep(.84f, 1.04f, r))) : shade;
    });

    public static ImageTexture Scuffs() => Make(128, 128, (x, y, grain) =>
    {
        var point = new Vector2(x, y);
        var wear = 0f;
        foreach (var (centre, angle, length, width) in Strokes)
        {
            var p = (point - centre).Rotated(angle);
            var u = p.X / length;
            var v = (p.Y + .016f * u * u) / width;
            var r = u * u + v * v + .28f * grain + .13f * Mathf.Sin(92 * p.X);
            wear = Math.Max(wear, 1 - Mathf.SmoothStep(.05f, 1f, r));
        }

        return new Color("503522", wear * (.48f + grain * .14f));
    });

    private static readonly (Vector2 Centre, float Angle, float Length, float Width)[] Strokes =
    [
        (new(.30f, .32f), .48f, .26f, .066f), (new(.34f, .38f), .56f, .19f, .036f),
        (new(.66f, .71f), -.28f, .25f, .084f), (new(.71f, .62f), -.35f, .21f, .041f),
        (new(.29f, .69f), 1.04f, .12f, .059f), (new(.73f, .33f), .72f, .14f, .065f),
    ];

    private static ImageTexture Make(int width, int height, Func<float, float, float, Color> pixel)
    {
        using var image = Image.CreateEmpty(width, height, false, Image.Format.Rgba8);
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                var grain = ((x * 313 + y * 557 + x * y * 103) % 251) / 125f - 1f;
                image.SetPixel(x, y, pixel((x + .5f) / width, (y + .5f) / height, grain));
            }
        }

        image.GenerateMipmaps();
        return ImageTexture.CreateFromImage(image);
    }
}
