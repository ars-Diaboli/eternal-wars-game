using System.Collections;
using System.Diagnostics.CodeAnalysis;

namespace EternalWars.Core.Domain.Battles;

/// <summary>
/// A unit's reach as <see cref="BattleGrid.Reachable"/> hands it out (placement → path length): the search's own arrays over the field's cells,
/// so building it hashes nothing and a lookup is an index (ADR-539). It is enumerated where the unit stands first, then in the order the
/// placements were first reached; a walker's also gives each placement's parent on its path. Shared by every asker, never changed.
/// </summary>
internal sealed class ReachMap : IReadOnlyDictionary<CellPosition, int>
{
    private readonly CellPosition _start;
    private readonly int _width;
    private readonly int[] _lengths; // by cell (y × width + x): the path's length, -1 where the unit cannot go; empty for a unit held in place
    private readonly int[] _order; // the cells reached, in the order first reached, where the unit stands left out
    private readonly int[]? _parents; // by cell: the cell the path comes straight from (a walker's)

    public ReachMap(CellPosition start, int width, int[] lengths, int[] order, int[]? parents)
    {
        (_start, _width, _lengths, _order, _parents) = (start, width, lengths, order, parents);
    }

    public int Count => _order.Length + 1;

    public IEnumerable<CellPosition> Keys
    {
        get
        {
            yield return _start;
            foreach (var cell in _order)
            {
                yield return At(cell);
            }
        }
    }

    public IEnumerable<int> Values
    {
        get
        {
            yield return 0;
            foreach (var cell in _order)
            {
                yield return _lengths[cell];
            }
        }
    }

    public int this[CellPosition key] => TryGetValue(key, out var length) ? length : throw new KeyNotFoundException($"{key} is out of reach.");

    public bool ContainsKey(CellPosition key) => TryGetValue(key, out _);

    public bool TryGetValue(CellPosition key, [MaybeNullWhen(false)] out int value)
    {
        if (key == _start)
        {
            value = 0;
            return true;
        }

        var cell = (key.Y * _width) + key.X;
        value = key.X >= 0 && key.X < _width && key.Y >= 0 && cell < _lengths.Length ? _lengths[cell] : -1;
        return value >= 0;
    }

    /// <summary>The placement a walker's path to <paramref name="placement"/> (a reached one) comes straight from; where it stands for itself.</summary>
    public CellPosition ParentOf(CellPosition placement) =>
        placement == _start || _parents is null ? _start : At(_parents[(placement.Y * _width) + placement.X]);

    public IEnumerator<KeyValuePair<CellPosition, int>> GetEnumerator()
    {
        yield return new(_start, 0);
        foreach (var cell in _order)
        {
            yield return new(At(cell), _lengths[cell]);
        }
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private CellPosition At(int cell) => new(cell % _width, cell / _width);
}
