using System.Numerics;
using System.Runtime.InteropServices;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>One tile per distinct orientation and scale at each native mesh level.</summary>
public readonly record struct ShadowTileGrid(int Columns, int Rows, int Side)
{
    public int Width => Columns * (Rows > 16 ? 2 : 1);
    public int Height => Rows > 16 ? (Rows + 1) / 2 : Rows;
    public int Bytes => Width * Height * Side * Side * sizeof(ushort);
    public int X(int column, int row) => column + row / Height * Columns;
    public int Y(int row) => row % Height;

    // At least three settlement-sized casters. Small forest clutter is cheaper to redraw.
    public static bool WorthCaching(int triangles, int copies) =>
        copies is >= 3 and <= 32 && triangles >= 12000 && (long)triangles * copies >= 44000;

    public static ShadowTileGrid? Fit(int levels, int copies, float span, int available, int? distinct = null)
    {
        if (levels is < 1 or > 8 || copies is < 2 or > 32 || !(span is > 0 and <= 8)) return null;
        var rows = distinct ?? copies;
        if (rows < 1 || rows > copies) return null;
        var grid = new ShadowTileGrid(levels, rows, span > 2 ? 512 : 256);
        return grid.Bytes <= available ? grid : null;
    }
}

/// <summary>Light-space depth tiles for opaque, two-sided scenery. Positive Z faces the sun.</summary>
public sealed class StaticShadowDepth(int columns, int rows, int side)
{
    public int Width { get; } = columns * side;
    public int Height { get; } = rows * side;
    public byte[] Pixels { get; } = new byte[columns * rows * side * side * sizeof(ushort)];
    private readonly float[] _tile = new float[side * side];

    // One row per copy, one column per native LOD. Coordinates are normalized to the
    // tile in XY. Z is metres relative to the replay plane, with zero reserved for sky.
    public void Bake(int column, int row, ReadOnlySpan<Vector3> projected, ReadOnlySpan<int> indices)
    {
        if ((uint)column >= columns || (uint)row >= rows) throw new ArgumentOutOfRangeException();
        Array.Clear(_tile);
        for (var i = 0; i < indices.Length; i += 3)
        {
            Draw(_tile, side, projected[indices[i]], projected[indices[i + 1]], projected[indices[i + 2]]);
        }

        var pixels = MemoryMarshal.Cast<byte, Half>(Pixels.AsSpan());
        for (var y = 0; y < side; y++)
        {
            var start = (row * side + y) * Width + column * side;
            for (var x = 0; x < side; x++) pixels[start + x] = (Half)_tile[y * side + x];
        }
    }

    private static void Draw(Span<float> pixels, int side, Vector3 a, Vector3 b, Vector3 c)
    {
        // Walk between the long edge and the two short edges. Thin, diagonal
        // roof and timber triangles can cover a tiny fraction of their box.
        if (a.Y > b.Y) (a, b) = (b, a);
        if (b.Y > c.Y) (b, c) = (c, b);
        if (a.Y > b.Y) (a, b) = (b, a);
        var ab = b - a;
        var ac = c - a;
        var area = ab.X * ac.Y - ab.Y * ac.X;
        if (area == 0) return;
        var top = Math.Max(0, (int)MathF.Ceiling(a.Y * side - 0.5f));
        var bottom = Math.Min(side - 1, (int)MathF.Floor(c.Y * side - 0.5f));
        var slope = (ab.Z * ac.Y - ab.Y * ac.Z) / area;
        for (var y = top; y <= bottom; y++)
        {
            var scan = (y + 0.5f) / side;
            var t = (scan - a.Y) / ac.Y;
            var first = a.X + ac.X * t;
            var last = scan < b.Y || b.Y == c.Y
                ? a.X + ab.X * ((scan - a.Y) / ab.Y)
                : b.X + (c.X - b.X) * ((scan - b.Y) / (c.Y - b.Y));
            var left = Math.Max(0, (int)MathF.Ceiling(Math.Min(first, last) * side - 0.5f));
            var right = Math.Min(side - 1, (int)MathF.Floor(Math.Max(first, last) * side - 0.5f));
            var from = a.Z + ac.Z * t;
            for (var x = left; x <= right; x++)
            {
                var depth = from + ((x + 0.5f) / side - first) * slope;
                ref var pixel = ref pixels[y * side + x];
                if (depth > pixel) pixel = depth;
            }
        }
    }
}
