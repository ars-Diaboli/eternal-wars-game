using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Visibility;

namespace EternalWars.Godot.Shared.Map;

/// <summary>Which drawn object to point at. A neutral stack covers an entrance until it leaves, in either draw order (ADR-599).</summary>
internal sealed class DrawnObjectTiles
{
    private readonly Dictionary<MapPosition, MapObjectId> _objects = [];
    private readonly Dictionary<MapPosition, MapObjectId> _entrances = [];

    public MapObjectId? At(MapPosition tile) =>
        _objects.TryGetValue(tile, out var id) || _entrances.TryGetValue(tile, out id) ? id : null;

    public MapObjectId? CoveredEntrance(MapPosition tile) =>
        _objects.ContainsKey(tile) && _entrances.TryGetValue(tile, out var id) ? id : null;

    public void Add(MapPosition tile, KnownObject known)
    {
        var site = MapObjectKinds.Get(known.Definition.Kind).Entrance == MapObjectKinds.EntranceRole.ResourceSite && tile == known.VisitPosition;
        (site ? _entrances : _objects)[tile] = known.Id;
    }

    public void Remove(MapPosition tile, MapObjectId id)
    {
        if (_objects.TryGetValue(tile, out var top) && top == id)
        {
            _objects.Remove(tile);
        }
        else if (_entrances.TryGetValue(tile, out var site) && site == id)
        {
            _entrances.Remove(tile);
        }
    }
}
