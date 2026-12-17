using EternalWars.Core.Domain.Common;

namespace EternalWars.Core.Domain.Objects;

/// <summary>Checks a group of objects in a move or a stamp, in either placement order (ADR-599).</summary>
public sealed class ObjectCellClaims
{
    private readonly Dictionary<MapPosition, (MapObjectKind Kind, FootprintCell Cell)> _taken = [];

    internal static bool CanShare(MapObjectKind a, FootprintCell first, MapObjectKind b, FootprintCell second) =>
        first == FootprintCell.Visit && second == FootprintCell.Visit && (MapObjectKinds.Get(a).Entrance, MapObjectKinds.Get(b).Entrance) is
            (MapObjectKinds.EntranceRole.Guard, MapObjectKinds.EntranceRole.ResourceSite) or
            (MapObjectKinds.EntranceRole.ResourceSite, MapObjectKinds.EntranceRole.Guard);

    /// <summary>Reserves one occupied cell. Only a resource entrance and a neutral guard may share a tile.</summary>
    public bool TryAdd(MapPosition position, MapObjectKind kind, FootprintCell cell)
    {
        if (_taken.TryAdd(position, (kind, cell)))
        {
            return true;
        }

        var previous = _taken[position];
        if (!CanShare(kind, cell, previous.Kind, previous.Cell))
        {
            return false;
        }

        _taken[position] = (kind, FootprintCell.Blocked); // Both slots are taken.
        return true;
    }
}
