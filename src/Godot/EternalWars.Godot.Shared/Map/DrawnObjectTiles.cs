using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Visibility;

namespace EternalWars.Godot.Shared.Map;

/// <summary>Which drawn object to point at. A neutral stack covers an entrance until it leaves, in either draw order (ADR-599).</summary>
internal sealed class DrawnObjectTiles
{
    private readonly Dictionary<MapPosition, MapObjectId> _objects = [];
    private readonly Dictionary<MapPosition, MapObjectId> _entrances = [];
    private readonly Dictionary<(int X, int Y), HashSet<MapObjectId>> _inBucket = [];

    private static int Bucket(int tile) => tile >> 3; // squares of 8 tiles, rounded down below zero

    // A reshape touches tiles on either side of a corner. Visit only nearby buckets and
    // check the actual footprint, including any parts hidden under a guarding stack.
    public void CollectTouched(CornerArea reach, Dictionary<MapObjectId, List<MapPosition>> footprints, HashSet<MapObjectId> pending)
    {
        for (var by = Bucket(reach.Top - 1); by <= Bucket(reach.Bottom); by++)
        {
            for (var bx = Bucket(reach.Left - 1); bx <= Bucket(reach.Right); bx++)
            {
                if (!_inBucket.TryGetValue((bx, by), out var bucket)) continue;
                foreach (var id in bucket)
                {
                    if (!pending.Contains(id) && footprints[id].Any(reach.Touches)) pending.Add(id);
                }
            }
        }
    }

    public MapObjectId? At(MapPosition tile) =>
        _objects.TryGetValue(tile, out var id) || _entrances.TryGetValue(tile, out id) ? id : null;

    public MapObjectId? CoveredEntrance(MapPosition tile) =>
        _objects.ContainsKey(tile) && _entrances.TryGetValue(tile, out var id) ? id : null;

    public void Add(MapPosition tile, KnownObject known)
    {
        var site = MapObjectKinds.Get(known.Definition.Kind).Entrance == MapObjectKinds.EntranceRole.ResourceSite && tile == known.VisitPosition;
        (site ? _entrances : _objects)[tile] = known.Id;
        var square = (Bucket(tile.X), Bucket(tile.Y));
        if (!_inBucket.TryGetValue(square, out var bucket))
        {
            _inBucket[square] = bucket = [];
        }

        bucket.Add(known.Id);
    }

    public void Remove(MapPosition tile, MapObjectId id)
    {
        _inBucket.GetValueOrDefault((Bucket(tile.X), Bucket(tile.Y)))?.Remove(id);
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
