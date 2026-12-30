using System.Numerics;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>Conservative visibility from a fixed directional light, once per rigid town building.</summary>
public static class TownShadowFaces
{
    // This grid proves occlusion only. Never use its resolution to simplify a silhouette.
    private const int Size = 128;

    /// <summary>
    /// Compact a private triangle list in place, returning the number of retained indices.
    /// Input points are in light space in metres, +Z toward the sun, clockwise fronts.
    /// </summary>
    public static int Compact(ReadOnlySpan<Vector3> points, Span<int> indices)
    {
        if (points.IsEmpty) return 0;
        var min = points[0];
        var max = min;
        foreach (var p in points)
        {
            min = Vector3.Min(min, p);
            max = Vector3.Max(max, p);
        }
        var scale = new Vector3((Size - 1) / Math.Max(max.X - min.X, .01f),
            (Size - 1) / Math.Max(max.Y - min.Y, .01f), 1);
        var grid = new Vector3[points.Length];
        for (int i = 0; i < grid.Length; i++) grid[i] = (points[i] - min) * scale;

        // Only a cell entirely inside one solid face can hide another. Its
        // farthest corner gives a lower bound on depth over the whole cell.
        var depth = new float[Size * Size];
        int front = 0;
        for (int i = 0; i < indices.Length; i += 3)
        {
            var a = grid[indices[i]];
            var b = grid[indices[i + 1]];
            var c = grid[indices[i + 2]];
            var normal = Vector3.Cross(c - a, b - a);
            if (normal.Z < 0) continue;
            indices[front++] = indices[i];
            indices[front++] = indices[i + 1];
            indices[front++] = indices[i + 2];
            if (normal.Z <= 2) continue; // Too small to contain even one cell.

            var low = Vector3.Min(a, Vector3.Min(b, c));
            var high = Vector3.Max(a, Vector3.Max(b, c));
            float dx = -normal.X / normal.Z, dy = -normal.Y / normal.Z;
            float corner = a.Z + Math.Min(dx, 0) + Math.Min(dy, 0);
            for (int y = (int)low.Y; y < (int)high.Y; y++)
            for (int x = (int)low.X; x < (int)high.X; x++)
            {
                if (!Inside(x, y, a, b) || !Inside(x, y, b, c) || !Inside(x, y, c, a)) continue;
                ref float d = ref depth[y * Size + x];
                d = Math.Max(d, corner + (x - a.X) * dx + (y - a.Y) * dy);
            }
        }

        // A single open cell anywhere in the bounding rectangle keeps the
        // original triangle. Thin trim, cracks and nearly coplanar faces survive.
        int count = 0;
        for (int i = 0; i < front; i += 3)
        {
            var a = grid[indices[i]];
            var b = grid[indices[i + 1]];
            var c = grid[indices[i + 2]];
            if (Covered(Vector3.Min(a, Vector3.Min(b, c)), Vector3.Max(a, Vector3.Max(b, c)), depth)) continue;
            indices[count++] = indices[i];
            indices[count++] = indices[i + 1];
            indices[count++] = indices[i + 2];
        }
        return count;
    }

    // Test the least favourable corner of the cell against a clockwise edge.
    private static bool Inside(int x, int y, Vector3 a, Vector3 b) =>
        ((b.Y < a.Y ? x + 1 : x) - a.X) * (b.Y - a.Y) > ((b.X > a.X ? y + 1 : y) - a.Y) * (b.X - a.X);

    private static bool Covered(Vector3 low, Vector3 high, float[] depth)
    {
        for (int y = (int)low.Y; y <= (int)high.Y; y++)
        for (int x = (int)low.X; x <= (int)high.X; x++)
        {
            if (high.Z + .05f >= depth[y * Size + x]) return false;
        }
        return true;
    }
}
