namespace EternalWars.Core.Domain.Presentation;

/// <summary>Road and river drawing squares within each terrain chunk (ADR-854).</summary>
public static class PathRegions
{
    private const int RegionTiles = 16;

    // Keep smaller editor chunks and never straddle a terrain chunk boundary.
    public static int Tiles(int groundTiles) => groundTiles % RegionTiles == 0 ? RegionTiles : groundTiles;

    public static IReadOnlyList<(int X, int Y)> FromGround(
        IReadOnlyList<(int X, int Y)> chunks, int groundTiles, int width, int height)
    {
        var size = Tiles(groundTiles);
        if (size == groundTiles || chunks.Count == 0) return chunks;

        var ratio = groundTiles / size;
        var regions = new List<(int, int)>(chunks.Count * ratio * ratio);
        foreach (var (cx, cy) in chunks)
        {
            for (var y = cy * ratio; y < (cy + 1) * ratio && y * size < height; y++)
            for (var x = cx * ratio; x < (cx + 1) * ratio && x * size < width; x++)
            {
                regions.Add((x, y));
            }
        }

        return regions;
    }
}
