using System.Runtime.InteropServices;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>Cloud noise and a mask of lattice points sensitive to GPU rounding (ADR-716).</summary>
public static class CloudShadowField
{
    // At 256 tiles and 3,600 seconds, the highest octave reaches lattice point 229.
    // Store negative neighbours at the far edge for the strip outside the map.
    public const int Side = 256;

    public static byte[] Build()
    {
        var data = new byte[Side * Side * 2 * sizeof(ushort)];
        var field = MemoryMarshal.Cast<byte, Half>(data.AsSpan());
        for (var y = 0; y < Side; y++)
        {
            for (var x = 0; x < Side; x++)
            {
                var raw = HashProduct(x == Side - 1 ? -1 : x, y == Side - 1 ? -1 : y);
                var value = Fract(raw);
                var index = ((y * Side) + x) * 2;
                field[index] = (Half)value;
                // A reordered or fused dot can push the final product over an integer.
                // From the same positive dot inputs, each factor accumulates up to
                // 3 roundoffs in the dot and 1 in the offset. The sum and product add
                // 2 more, so allow just over 20 float roundoffs for both paths.
                var error = raw * 0.00000125f;
                field[index + 1] = raw > 0 && Math.Min(value, 1f - value) <= error ? Half.One : Half.Zero;
            }
        }

        return data;
    }

    // Scalar form of cloud_hash in cloud_shadows.gdshaderinc. Keep the order of the dot product.
    private static float HashProduct(int x, int y)
    {
        var a = Fract(x * 0.1031f);
        var b = Fract(y * 0.1031f);
        var dot = (a * (b + 33.33f)) + (b * (a + 33.33f)) + (a * (a + 33.33f));
        return ((a + dot) + (b + dot)) * (a + dot);
    }

    private static float Fract(float value) => value - MathF.Floor(value);
}
