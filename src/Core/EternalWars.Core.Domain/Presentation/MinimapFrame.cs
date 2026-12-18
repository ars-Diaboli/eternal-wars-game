using System.Numerics;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>The visible portion of the camera's ground quadrilateral. Clipping keeps the slope of each edge at the map border.</summary>
public static class MinimapFrame
{
    // Each of the four cuts can add one corner.
    public const int MaxCorners = 8;

    /// <summary>Clips the first four points in place to the rectangle from zero to <paramref name="size"/>.</summary>
    public static int Clip(Span<Vector2> corners, Vector2 size)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(corners.Length, MaxCorners);
        Span<Vector2> work = stackalloc Vector2[MaxCorners];
        var count = Cut(corners[..4], work, Vector2.UnitX, 0);
        count = Cut(work[..count], corners, -Vector2.UnitX, -size.X);
        count = Cut(corners[..count], work, Vector2.UnitY, 0);
        return Cut(work[..count], corners, -Vector2.UnitY, -size.Y);
    }

    private static int Cut(ReadOnlySpan<Vector2> from, Span<Vector2> to, Vector2 normal, float edge)
    {
        if (from.IsEmpty)
        {
            return 0;
        }

        var count = 0;
        var previous = from[^1];
        var before = Vector2.Dot(previous, normal) - edge;
        foreach (var point in from)
        {
            var after = Vector2.Dot(point, normal) - edge;
            if (before * after < 0)
            {
                // Set the clipped coordinate exactly so roundoff cannot introduce another corner along the rim.
                var cross = previous + ((point - previous) * (before / (before - after)));
                to[count++] = normal.X != 0 ? new Vector2(edge * normal.X, cross.Y) : new Vector2(cross.X, edge * normal.Y);
            }

            if (after >= 0)
            {
                to[count++] = point;
            }

            previous = point;
            before = after;
        }

        return count;
    }
}
