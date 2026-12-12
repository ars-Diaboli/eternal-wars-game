namespace EternalWars.Core.Domain.Presentation;

/// <summary>
/// What the fog of war's blurred mask can be near each tile (ADR-530), so the fog shader reads its blur and draws its sky only where the answer is
/// not known already. The mask is the fog view's: two bytes a texel (hidden, out of sight; 255 is fully), the map's tiles inside a border of one
/// texel. A tile's answer looks at every tile within <see cref="Radius"/> of it, which holds every texel the shader's blur reads there (taps
/// 1.6 tiles out, the edge's sway under half a tile, the bilinear reads one tile on): <see cref="Clear"/> when every one is clear,
/// <see cref="Hidden"/> when every one is fully hidden, <see cref="Veiled"/> when every one is explored and fully out of sight, <see cref="Mixed"/>
/// otherwise. One byte a texel, laid out as the mask; the border's texels (never read) are <see cref="Mixed"/>. Looks only.
/// </summary>
public sealed class FogReach
{
    /// <summary>How far, in tiles, a tile's answer looks.</summary>
    public const int Radius = 3;

    /// <summary>The answers, as the shader reads them (a byte to a quarter: 0, 1/3, 2/3, 1).</summary>
    public const byte Clear = 0, Hidden = 85, Veiled = 170, Mixed = 255;

    // A texel's own state, as bits that are set when it is not that: OR over the tiles round a tile, a bit left clear means all of them are.
    private const byte NotClear = 1, NotHidden = 2, NotVeiled = 4;

    private readonly int _width;
    private readonly int _height;
    private readonly byte[] _rows;

    /// <summary>The answers of a mask of <paramref name="width"/> by <paramref name="height"/> texels (the map's size plus the border).</summary>
    public FogReach(int width, int height)
    {
        _width = width;
        _height = height;
        Bytes = new byte[width * height];
        _rows = new byte[width * height];
        Array.Fill(Bytes, Mixed);
    }

    /// <summary>One byte a texel, laid out as the mask.</summary>
    public byte[] Bytes { get; }

    /// <summary>Every tile's answer worked out again from <paramref name="mask"/>.</summary>
    public void UpdateAll(ReadOnlySpan<byte> mask) => Update(mask, 0, 0, _width - 1, _height - 1);

    /// <summary>
    /// The answers that the texels from (<paramref name="x0"/>, <paramref name="y0"/>) to (<paramref name="x1"/>, <paramref name="y1"/>) of
    /// <paramref name="mask"/> (inclusive) take part in, worked out again: those within <see cref="Radius"/> of them.
    /// </summary>
    public void Update(ReadOnlySpan<byte> mask, int x0, int y0, int x1, int y1)
    {
        // The map's tiles are the texels 1 .. size - 2; the answers that change, and the rows read for them.
        int left = Math.Max(1, x0 - Radius), right = Math.Min(_width - 2, x1 + Radius);
        int top = Math.Max(1, y0 - Radius), bottom = Math.Min(_height - 2, y1 + Radius);
        if (left > right || top > bottom)
        {
            return;
        }

        int readTop = Math.Max(1, top - Radius), readBottom = Math.Min(_height - 2, bottom + Radius);
        for (var y = readTop; y <= readBottom; y++)
        {
            var row = y * _width;
            for (var x = left; x <= right; x++)
            {
                byte any = 0;
                for (int from = Math.Max(1, x - Radius), to = Math.Min(_width - 2, x + Radius), i = row + from; from <= to; from++, i++)
                {
                    any |= State(mask[i * 2], mask[(i * 2) + 1]);
                }

                _rows[row + x] = any;
            }
        }

        for (var y = top; y <= bottom; y++)
        {
            int from = Math.Max(1, y - Radius), to = Math.Min(_height - 2, y + Radius);
            for (var x = left; x <= right; x++)
            {
                byte any = 0;
                for (var r = from; r <= to; r++)
                {
                    any |= _rows[(r * _width) + x];
                }

                Bytes[(y * _width) + x] = Answer(any);
            }
        }
    }

    private static byte State(byte hidden, byte unseen) => (byte)(
        (hidden != 0 || unseen != 0 ? NotClear : 0)
        | (hidden != 255 ? NotHidden : 0)
        | (hidden != 0 || unseen != 255 ? NotVeiled : 0));

    private static byte Answer(byte any) =>
        (any & NotClear) == 0 ? Clear
        : (any & NotHidden) == 0 ? Hidden
        : (any & NotVeiled) == 0 ? Veiled
        : Mixed;
}
