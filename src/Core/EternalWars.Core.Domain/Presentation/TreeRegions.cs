namespace EternalWars.Core.Domain.Presentation;

/// <summary>Living tree slots in one normal map region. Group by the trunk's placement
/// in tile coordinates, independently of sway, visibility or the pivot of a mesh part (ADR-848).</summary>
public sealed class TreeRegions
{
    public const int RegionTiles = 32;
    private const int CloseTiles = 8;
    private const int Across = RegionTiles / CloseTiles;
    private readonly int[] _counts = new int[Across * Across];
    private byte[] _cells = [];
    private int _occupied;

    public bool Split => _occupied > 1;

    public void Add(int slot, float x, float z)
    {
        if (slot >= _cells.Length) Array.Resize(ref _cells, Math.Max(slot + 1, _cells.Length * 2));
        // Tile zero spans [-0.5, 0.5). Wrap the global index into the containing region.
        static int Local(float at) => (int)MathF.Floor((at + 0.5f) / CloseTiles) & (Across - 1);
        var cell = Local(x) + (Across * Local(z));
        _cells[slot] = (byte)cell;
        if (_counts[cell]++ == 0) _occupied++;
    }

    public void Remove(int slot)
    {
        if (--_counts[_cells[slot]] == 0) _occupied--;
    }

    public (int Cell, int Count) At(int slot) => (_cells[slot], _counts[_cells[slot]]);
}
