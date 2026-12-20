namespace EternalWars.Core.Domain.Presentation;

/// <summary>Soil is stored in square layers. Each layer samples one extra texel on all four sides.</summary>
public static class CoverLayers
{
    public const int LayerTiles = 32;

    /// <summary>Include adjacent layers that share an edge or a corner with the rebuilt square.</summary>
    public static void Mark(Span<bool> dirty, int columns, int rows, int cx, int cy, int squareTiles)
    {
        var left = Math.Max(0, (cx * squareTiles) - 1) / LayerTiles;
        var top = Math.Max(0, (cy * squareTiles) - 1) / LayerTiles;
        var right = Math.Min(columns - 1, (cx + 1) * squareTiles / LayerTiles);
        var bottom = Math.Min(rows - 1, (cy + 1) * squareTiles / LayerTiles);
        for (var y = top; y <= bottom; y++)
        for (var x = left; x <= right; x++)
        {
            dirty[(y * columns) + x] = true;
        }
    }
}
