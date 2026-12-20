using System.Numerics;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>Large two-sided triangles shared by every native mesh level (ADR-719).</summary>
public static class OccludingFaces
{
    // Reject fine ornament and long slivers. Never bridge a hole or fill in a doorway.
    public static int[] Shared(Vector3[] vertices, int[] full, IReadOnlyList<int[]> levels)
    {
        if (vertices.Length == 0) return [];
        var low = vertices[0];
        var high = low;
        foreach (var point in vertices)
        {
            low = Vector3.Min(low, point);
            high = Vector3.Max(high, point);
        }

        var threshold = (high - low).LengthSquared() * 0.0005f;
        var faces = new Dictionary<(int, int, int), float>();
        for (var i = 0; i + 2 < full.Length; i += 3)
        {
            var key = Key(full, i);
            var (a, b, c) = key;
            var ab = vertices[b] - vertices[a];
            var ac = vertices[c] - vertices[a];
            var area = Vector3.Cross(ab, ac).LengthSquared();
            if (area > threshold * threshold) faces[key] = area;
        }

        foreach (var indices in levels)
        {
            if (faces.Count == 0) return [];
            var retained = new Dictionary<(int, int, int), float>();
            for (var i = 0; i + 2 < indices.Length; i += 3)
            {
                var key = Key(indices, i);
                if (faces.TryGetValue(key, out var area)) retained[key] = area;
            }
            faces = retained;
        }

        var result = new List<int>();
        foreach (var (a, b, c) in faces.OrderByDescending(x => x.Value).Take(512).Select(x => x.Key))
        {
            result.Add(a);
            result.Add(b);
            result.Add(c);
        }
        return result.ToArray();
    }

    private static (int, int, int) Key(int[] indices, int i)
    {
        var (a, b, c) = (indices[i], indices[i + 1], indices[i + 2]);
        if (a > b) (a, b) = (b, a);
        if (b > c) (b, c) = (c, b);
        return a > b ? (b, a, c) : (a, b, c);
    }
}
