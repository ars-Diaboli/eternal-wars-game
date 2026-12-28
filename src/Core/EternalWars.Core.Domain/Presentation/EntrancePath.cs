using System.Numerics;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>A worn approach in tile units. Ground wear never adds a road to the map (ADR-632).</summary>
public readonly record struct EntrancePath(Vector2 Start, Vector2 Control, Vector2 End, float StartRadius, float EndRadius, bool Wheels)
{
    public const int Samples = 8;
    private const int Steps = 10;

    // At a second door we also need the arrival tangent so the path avoids both front walls.
    public Vector2? Arrival { get; init; }
    public bool Fades { get; init; }

    // The full curve is inside the convex hull of its control points.
    public (Vector2 Low, Vector2 High) Bounds()
    {
        var padding = new Vector2(Math.Max(StartRadius, EndRadius));
        return (Vector2.Min(Vector2.Min(Start, Control), Vector2.Min(Arrival ?? End, End)) - padding,
            Vector2.Max(Vector2.Max(Start, Control), Vector2.Max(Arrival ?? End, End)) + padding);
    }

    public Vector2 At(float t)
    {
        var a = Vector2.Lerp(Start, Control, t);
        if (Arrival is not { } arrive)
        {
            return Vector2.Lerp(a, Vector2.Lerp(Control, End, t), t);
        }

        var b = Vector2.Lerp(Control, arrive, t);
        return Vector2.Lerp(Vector2.Lerp(a, b, t), Vector2.Lerp(b, Vector2.Lerp(arrive, End, t), t), t);
    }

    /// <summary>Maximum wear at each sample makes shared approaches independent of the order of reveals.</summary>
    public void Paint(Span<byte> pixels, int width, int stride = 1, bool site = false)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfLessThan(stride, site ? 2 : 1);
        var height = pixels.Length / width / stride;
        var (min, max) = Bounds();
        var offset = new Vector2(.5f);
        var low = (min + offset) * Samples;
        var high = (max + offset) * Samples;
        Span<Vector2> points = stackalloc Vector2[Steps + 1];
        for (var i = 0; i <= Steps; i++)
        {
            points[i] = At((float)i / Steps);
        }

        for (var y = Math.Max(0, (int)low.Y); y < Math.Min(height, (int)high.Y + 1); y++)
        {
            for (var x = Math.Max(0, (int)low.X); x < Math.Min(width, (int)high.X + 1); x++)
            {
                var point = (new Vector2(x + .5f, y + .5f) / Samples) - new Vector2(.5f);
                var index = ((y * width) + x) * stride;
                var wear = Wear(point, points);
                pixels[index] = Math.Max(pixels[index], wear);
                if (site) pixels[index + 1] = Math.Max(pixels[index + 1], wear);
            }
        }
    }

    private byte Wear(Vector2 point, ReadOnlySpan<Vector2> line)
    {
        var nearest = float.MaxValue;
        var along = 0f;
        for (var i = 0; i < Steps; i++)
        {
            var segment = line[i + 1] - line[i];
            var t = Math.Clamp(Vector2.Dot(point - line[i], segment) / Math.Max(.000001f, segment.LengthSquared()), 0f, 1f);
            var distance = Vector2.DistanceSquared(point, line[i] + (segment * t));
            if (distance < nearest)
            {
                nearest = distance;
                along = (i + t) / Steps;
            }
        }

        var radius = float.Lerp(StartRadius, EndRadius, along);
        var lateral = MathF.Sqrt(nearest);
        var edge = Math.Clamp((radius - lateral) / (radius * .69f), 0, 1);
        var wear = edge * edge * (3 - (2 * edge));
        if (Wheels)
        {
            // Centre each wheel on a separate texel even on an axis-aligned track.
            var rut = 1 - Math.Clamp(Math.Abs(lateral - .1875f) / .13f, 0, 1);
            wear = Math.Max(.46f * wear, rut);
        }

        if (Fades) wear *= 1f - (along * along);
        return (byte)(255 * wear);
    }
}
