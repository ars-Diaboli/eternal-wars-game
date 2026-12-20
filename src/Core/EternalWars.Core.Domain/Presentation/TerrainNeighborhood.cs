using EternalWars.Core.Domain.Map;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>One RGBA8 texel per tile. The red channel is also the editor's ghost terrain.</summary>
public static class TerrainNeighborhood
{
    /// <summary>Contact tint and ghost terrain use only the red channel, never packed neighbour flags.</summary>
    public static byte TerrainId(ReadOnlySpan<byte> pixels, int tile) => pixels[tile * 4];

    public static byte[] Build(ReadOnlySpan<TerrainType> terrain, int width, int height)
    {
        var result = new byte[width * height * 4];
        for (var y = 0; y < height; y++)
        for (var x = 0; x < width; x++)
            Write(result, terrain, width, height, x, y);
        return result;
    }

    /// <summary>A paint changes up to nine water masks and four sets of blend neighbours.</summary>
    public static void Refresh(Span<byte> result, ReadOnlySpan<TerrainType> terrain, int width, int height, int x, int y)
    {
        for (var j = Math.Max(0, y - 1); j <= Math.Min(height - 1, y + 1); j++)
        for (var i = Math.Max(0, x - 1); i <= Math.Min(width - 1, x + 1); i++)
            Write(result, terrain, width, height, i, j);
    }

    private static void Write(Span<byte> result, ReadOnlySpan<TerrainType> terrain, int width, int height, int x, int y)
    {
        var at = y * width + x;
        var right = Math.Min(x + 1, width - 1);
        var below = Math.Min(y + 1, height - 1) * width;
        var texel = result.Slice(at * 4, 4);
        // Five bits per terrain ID (TerrainSplat.MaxTerrains). GBA also hold
        // three rows of three water flags, from top left to bottom right.
        texel[0] = (byte)terrain[at];
        texel[1] = (byte)terrain[y * width + right];
        texel[2] = (byte)terrain[below + x];
        texel[3] = (byte)terrain[below + right];
        for (var row = 0; row < 3; row++)
        {
            var start = Math.Clamp(y + row - 1, 0, height - 1) * width;
            for (var column = 0; column < 3; column++)
            {
                var tile = terrain[start + Math.Clamp(x + column - 1, 0, width - 1)];
                if (tile is TerrainType.Water or TerrainType.ShallowWater)
                    texel[row + 1] |= (byte)(32 << column);
            }
        }
    }
}
