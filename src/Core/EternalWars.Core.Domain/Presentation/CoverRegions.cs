using System.Numerics;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>Reusable partition of a 16-tile cover square by root position (ADR-853).
/// Each record holds three transform rows followed by the colour.</summary>
public sealed class CoverRegions
{
    public const int ChunkTiles = 16;
    public const int Groups = 4;
    private readonly Matrix4x4[][] _records = [[], [], [], []];
    private readonly int[] _counts = new int[Groups];

    public float Highest { get; private set; }

    public Span<Matrix4x4> Group(int index) => _records[index].AsSpan(0, _counts[index]);

    // Root positions can overhang the parent square. Keep them with their original
    // chunk so rebuilding one tile never changes a neighbouring chunk's membership.
    public bool Partition(ReadOnlySpan<Matrix4x4> records, int cx, int cy, float tileSize)
    {
        var midX = ((cx * ChunkTiles) + (ChunkTiles / 2) - 0.5f) * tileSize;
        var midZ = ((cy * ChunkTiles) + (ChunkTiles / 2) - 0.5f) * tileSize;
        Array.Clear(_counts);
        Highest = float.NegativeInfinity;
        var occupied = 0;
        foreach (ref readonly var record in records)
        {
            var cell = (record.M14 >= midX ? 1 : 0) + (record.M34 >= midZ ? 2 : 0);
            var slot = _counts[cell]++;
            if (slot == 0) occupied++;
            if (slot == _records[cell].Length) Array.Resize(ref _records[cell], Math.Max(4, slot * 2));
            _records[cell][slot] = record;
            Highest = Math.Max(Highest, record.M24);
        }

        return occupied > 1;
    }
}
