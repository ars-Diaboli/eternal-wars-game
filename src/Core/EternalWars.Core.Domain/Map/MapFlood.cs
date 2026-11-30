using System.Collections;
using EternalWars.Core.Domain.Common;

namespace EternalWars.Core.Domain.Map;

/// <summary>
/// A breadth-first flood over a map's cells: which cells it reached (a flag a cell, on every level) and the queue of cells still to spread
/// from. The caller decides where it spreads: it <see cref="Add"/>s the starts, then takes each cell with <see cref="TryNext"/> and adds the
/// neighbours a step may enter. Cells come out in the order they were added, and enumerate in that order. Cells off the map are never reached.
/// </summary>
public sealed class MapFlood : IReadOnlyCollection<MapPosition>
{
    private readonly int _width;
    private readonly int _height;
    private readonly int _levels;
    private readonly bool[] _reached;
    private readonly List<MapPosition> _cells = [];
    private readonly Queue<MapPosition> _open = new();

    /// <summary>An empty flood over <paramref name="map"/>'s cells.</summary>
    public MapFlood(AdventureMap map)
        : this(map?.Width ?? throw new ArgumentNullException(nameof(map)), map.Height, map.Levels)
    {
    }

    /// <summary>An empty flood over a grid of <paramref name="width"/> × <paramref name="height"/> cells on <paramref name="levels"/> levels.</summary>
    public MapFlood(int width, int height, int levels)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(width);
        ArgumentOutOfRangeException.ThrowIfNegative(height);
        ArgumentOutOfRangeException.ThrowIfNegative(levels);
        (_width, _height, _levels) = (width, height, levels);
        _reached = new bool[width * height * levels];
    }

    /// <summary>The cells reached so far.</summary>
    public int Count => _cells.Count;

    /// <summary>Whether the flood reached <paramref name="position"/> (false off the map).</summary>
    public bool Contains(MapPosition position) => OnGrid(position) && _reached[Index(position)];

    /// <summary>
    /// Reaches <paramref name="position"/> and queues it to spread from; false (and nothing changes) when it is off the map or reached
    /// already.
    /// </summary>
    public bool Add(MapPosition position)
    {
        if (!OnGrid(position) || _reached[Index(position)])
        {
            return false;
        }

        _reached[Index(position)] = true;
        _cells.Add(position);
        _open.Enqueue(position);
        return true;
    }

    /// <summary>
    /// Queues <paramref name="position"/> to spread from even when it was reached already (a cell that spreads further the second time, such
    /// as a gate's exit a hero lands on); reaches it first when it was not. Nothing happens off the map.
    /// </summary>
    public void AddAgain(MapPosition position)
    {
        if (!Add(position) && OnGrid(position))
        {
            _open.Enqueue(position);
        }
    }

    /// <summary>The next queued cell to spread from, in the order they were queued; false when none is left.</summary>
    public bool TryNext(out MapPosition position) => _open.TryDequeue(out position);

    /// <summary>The cells reached, in the order they were reached.</summary>
    public IEnumerator<MapPosition> GetEnumerator() => _cells.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private bool OnGrid(MapPosition position) =>
        position.X >= 0 && position.X < _width && position.Y >= 0 && position.Y < _height && position.Level >= 0 && position.Level < _levels;

    private int Index(MapPosition position) => (((position.Level * _height) + position.Y) * _width) + position.X;
}
