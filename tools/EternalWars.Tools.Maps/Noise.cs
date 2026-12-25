namespace EternalWars.Tools.Maps;

/// <summary>Smooth noise over the tiles, the same on every computer: what bends a coast, clumps a wood and scatters a patch.</summary>
internal static class Noise
{
    /// <summary>A number from 0 up to 1 for a lattice point.</summary>
    public static double Hash(int x, int y, ulong seed)
    {
        var h = seed ^ ((ulong)(uint)x * 0x9E3779B97F4A7C15UL) ^ ((ulong)(uint)y * 0xC2B2AE3D27D4EB4FUL);
        h = (h ^ (h >> 30)) * 0xBF58476D1CE4E5B9UL;
        h = (h ^ (h >> 27)) * 0x94D049BB133111EBUL;
        return ((h ^ (h >> 31)) >> 11) / (double)(1UL << 53);
    }

    /// <summary>Three octaves of value noise, 0 to 1 with most of it near the middle; <paramref name="scale"/> is the largest feature in tiles.</summary>
    public static double At(double x, double y, double scale, ulong seed)
    {
        var (sum, weight, total) = (0.0, 1.0, 0.0);
        for (var octave = 0; octave < 3; octave++)
        {
            sum += weight * Lattice(x / scale, y / scale, seed + (ulong)octave);
            total += weight;
            (weight, scale) = (weight / 2, scale / 2);
        }

        return sum / total;
    }

    private static double Lattice(double x, double y, ulong seed)
    {
        var (x0, y0) = ((int)Math.Floor(x), (int)Math.Floor(y));
        var (u, v) = (Smooth(x - x0), Smooth(y - y0));
        var top = double.Lerp(Hash(x0, y0, seed), Hash(x0 + 1, y0, seed), u);
        var bottom = double.Lerp(Hash(x0, y0 + 1, seed), Hash(x0 + 1, y0 + 1, seed), u);
        return double.Lerp(top, bottom, v);
    }

    private static double Smooth(double t) => t * t * (3 - (2 * t));
}

/// <summary>A small seeded draw for the composer (the maps' own draws belong to the game).</summary>
internal sealed class Draw(ulong seed)
{
    private ulong _state = seed;

    public ulong Next()
    {
        _state += 0x9E3779B97F4A7C15UL;
        var z = _state;
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
        return z ^ (z >> 31);
    }

    public int Below(int limit) => (int)(Next() % (ulong)limit);

    public int Between(int low, int high) => low + Below(high - low + 1);

    public double Share() => (Next() >> 11) / (double)(1UL << 53);

    public T Of<T>(IReadOnlyList<T> list) => list[Below(list.Count)];

    /// <summary>One of <paramref name="list"/>, each as often as its weight says.</summary>
    public T Weighted<T>(IReadOnlyList<T> list, Func<T, double> weight)
    {
        var left = Share() * list.Sum(weight);
        foreach (var item in list)
        {
            left -= weight(item);
            if (left < 0)
            {
                return item;
            }
        }

        return list[^1];
    }

    /// <summary>The seed of a named part of a map, so that adding a part leaves the others as they were.</summary>
    public static ulong Named(string name)
    {
        var hash = 14695981039346656037UL;
        foreach (var letter in name)
        {
            hash = (hash ^ letter) * 1099511628211UL;
        }

        return hash;
    }
}
