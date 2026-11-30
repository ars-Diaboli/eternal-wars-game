using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Objects;

namespace EternalWars.Core.Domain.Visibility;

/// <summary>What a player last saw of a map object.</summary>
public sealed record KnownObject(MapObjectId Id, MapObjectDefinition Definition, MapPosition Position, PlayerId? Owner)
{
    public static KnownObject Of(MapObject mapObject) =>
        new(mapObject.Id, mapObject.Definition, mapObject.Position, (mapObject as IFlaggable)?.Owner)
        {
            Orientation = (mapObject as Scenery)?.Orientation ?? default,
        };

    /// <summary>How a piece of scenery lay (ADR-252); none for everything else.</summary>
    public Orientation Orientation { get; init; }

    /// <summary>The object's shape as it lay on the map.</summary>
    public Footprint Footprint => Definition.Footprint.Oriented(Orientation);

    public IEnumerable<MapPosition> Cells() =>
        Footprint.OccupiedCells.Select(c => Position.Offset(c.Dx, c.Dy));
}

/// <summary>
/// Per-player knowledge of map objects (ADR-031). An object is re-read whenever any of
/// its cells is in the player's sight; out of sight, the player keeps seeing the last snapshot (old flag
/// colour, a chest someone already took). In <see cref="FogMode.PermanentReveal"/> "in sight" means
/// "explored", so memory simply tracks the live state of every explored object.
/// Views should draw objects from <see cref="Of"/> rather than from <see cref="GameState.Objects"/>.
/// Each player's memory also keeps which remembered objects are gone from the map (looked at when sight changes) and the cells each
/// remembered object covers (<see cref="At"/>).
/// </summary>
public sealed class ObjectMemory
{
    private readonly Dictionary<PlayerId, PlayerMemory> _players = [];

    public IReadOnlyCollection<KnownObject> Of(PlayerId player) =>
        _players.TryGetValue(player, out var memory) ? memory.Known.Values : [];

    public KnownObject? Get(PlayerId player, MapObjectId id) =>
        _players.TryGetValue(player, out var memory) ? memory.Known.GetValueOrDefault(id) : null;

    /// <summary>
    /// The remembered object <paramref name="player"/> has at <paramref name="cell"/>: one whose body covers the cell, else one entered from it;
    /// of several (a stale memory beside a newer one), the lowest id. Null when the player remembers nothing there.
    /// </summary>
    public KnownObject? At(PlayerId player, MapPosition cell)
    {
        if (!_players.TryGetValue(player, out var memory))
        {
            return null;
        }

        var id = Lowest(memory.Bodies, cell) ?? Lowest(memory.Entrances, cell);
        return id is { } found ? memory.Known[found] : null;
    }

    /// <summary>A LAN client (ADR-193): what the host says the player last saw of an object.</summary>
    internal void Set(PlayerId player, KnownObject known) => MemoryOf(player).Remember(known);

    /// <summary>A LAN client (ADR-193): the player knows the object is gone.</summary>
    internal void Forget(PlayerId player, MapObjectId id)
    {
        if (_players.TryGetValue(player, out var memory))
        {
            memory.Forget(id);
        }
    }

    /// <summary>The object left the map (<see cref="GameState.RemoveObject"/>): whoever remembers it notices once its place is in sight.</summary>
    internal void ObjectRemoved(MapObjectId id)
    {
        foreach (var memory in _players.Values)
        {
            if (memory.Known.ContainsKey(id))
            {
                memory.Gone.Add(id);
            }
        }
    }

    /// <summary>The object is on the map again (an undone removal): gone for no one.</summary>
    internal void ObjectAdded(MapObjectId id)
    {
        foreach (var memory in _players.Values)
        {
            memory.Gone.Remove(id);
        }
    }

    /// <summary>Updates everything <paramref name="player"/> can currently see; returns the ids that changed.</summary>
    internal IReadOnlyList<MapObjectId> Refresh(GameState state, PlayerId player)
    {
        WorkCounters.MemoryRefresh();
        var memory = MemoryOf(player);
        List<MapObjectId>? changed = null;
        foreach (var mapObject in state.Objects)
        {
            if (IsInSight(state, player, mapObject.Position, mapObject.Footprint))
            {
                Notice(memory, mapObject, ref changed);
            }
        }

        ForgetGone(state, player, memory, ref changed);
        return changed ?? [];
    }

    /// <summary>
    /// Updates what came into <paramref name="player"/>'s sight on <paramref name="revealed"/> and <paramref name="entered"/> tiles (a hero moved or
    /// looked around, an owner's sight changed) and re-reads <paramref name="changedObject"/> (it changed, appeared or went); returns the ids that
    /// changed. Other objects already in sight are not looked at: whatever changes a remembered part of an object (its owner or definition, its
    /// removal) publishes an event that re-reads that object (<see cref="VisibilityService"/>).
    /// </summary>
    internal IReadOnlyList<MapObjectId> Refresh(
        GameState state, PlayerId player, IReadOnlyList<MapPosition> revealed, IReadOnlyList<MapPosition> entered, MapObjectId? changedObject = null)
    {
        if (revealed.Count == 0 && entered.Count == 0 && changedObject is null)
        {
            return [];
        }

        var memory = MemoryOf(player);
        List<MapObjectId>? changed = null;
        NoticeOn(revealed);
        NoticeOn(entered);
        if (changedObject is { } id && (changed is null || !changed.Contains(id)))
        {
            if (state.FindObject(id) is { } live)
            {
                if (IsInSight(state, player, live.Position, live.Footprint))
                {
                    Notice(memory, live, ref changed);
                }
            }
            else if (memory.Known.TryGetValue(id, out var remembered) && IsInSight(state, player, remembered.Position, remembered.Footprint))
            {
                memory.Forget(id);
                (changed ??= []).Add(id);
            }
        }

        ForgetGone(state, player, memory, ref changed);
        return changed ?? [];

        void NoticeOn(IReadOnlyList<MapPosition> tiles)
        {
            foreach (var tile in tiles)
            {
                if (state.ObjectCellAt(tile) is { Object: var mapObject } && state.Fog.IsInSight(player, tile) &&
                    (changed is null || !changed.Contains(mapObject.Id)))
                {
                    Notice(memory, mapObject, ref changed);
                }
            }
        }
    }

    private PlayerMemory MemoryOf(PlayerId player)
    {
        if (!_players.TryGetValue(player, out var memory))
        {
            memory = new PlayerMemory();
            _players[player] = memory;
        }

        return memory;
    }

    /// <summary>Remembers the object as it is now, if that differs from what was remembered (a snapshot is made only then).</summary>
    private static void Notice(PlayerMemory memory, MapObject mapObject, ref List<MapObjectId>? changed)
    {
        var owner = (mapObject as IFlaggable)?.Owner;
        var orientation = (mapObject as Scenery)?.Orientation ?? default;
        if (memory.Known.TryGetValue(mapObject.Id, out var remembered) && remembered.Position == mapObject.Position && remembered.Owner == owner &&
            remembered.Orientation == orientation && Equals(remembered.Definition, mapObject.Definition))
        {
            return;
        }

        memory.Remember(KnownObject.Of(mapObject));
        (changed ??= []).Add(mapObject.Id);
    }

    /// <summary>Remembered objects that are gone, noticed only when their place is in sight again.</summary>
    private static void ForgetGone(GameState state, PlayerId player, PlayerMemory memory, ref List<MapObjectId>? changed)
    {
        if (memory.Gone.Count == 0)
        {
            return;
        }

        List<MapObjectId>? back = null;
        List<MapObjectId>? gone = null;
        foreach (var id in memory.Gone)
        {
            if (state.FindObject(id) is not null || !memory.Known.TryGetValue(id, out var remembered))
            {
                (back ??= []).Add(id);
            }
            else if (IsInSight(state, player, remembered.Position, remembered.Footprint))
            {
                (gone ??= []).Add(id);
            }
        }

        foreach (var id in back ?? [])
        {
            memory.Gone.Remove(id);
        }

        foreach (var id in gone ?? [])
        {
            memory.Forget(id);
            (changed ??= []).Add(id);
        }
    }

    private static bool IsInSight(GameState state, PlayerId player, MapPosition position, Footprint footprint)
    {
        foreach (var (dx, dy, _) in footprint.OccupiedCells)
        {
            if (state.Fog.IsInSight(player, position.Offset(dx, dy)))
            {
                return true;
            }
        }

        return false;
    }

    private static MapObjectId? Lowest(Dictionary<MapPosition, CellObjects> index, MapPosition cell)
    {
        if (!index.TryGetValue(cell, out var at))
        {
            return null;
        }

        var lowest = at.First;
        foreach (var other in at.More ?? [])
        {
            if (other.Value < lowest.Value)
            {
                lowest = other;
            }
        }

        return lowest;
    }

    /// <summary>The objects remembered on one cell: nearly always one.</summary>
    private struct CellObjects
    {
        public MapObjectId First;
        public List<MapObjectId>? More;
    }

    /// <summary>One player's memory: the objects, those of them gone from the map, and the cells they cover.</summary>
    private sealed class PlayerMemory
    {
        public Dictionary<MapObjectId, KnownObject> Known { get; } = [];

        /// <summary>Remembered objects removed from the map that the player has not seen gone yet.</summary>
        public HashSet<MapObjectId> Gone { get; } = [];

        public Dictionary<MapPosition, CellObjects> Bodies { get; } = [];

        public Dictionary<MapPosition, CellObjects> Entrances { get; } = [];

        public void Remember(KnownObject known)
        {
            if (Known.TryGetValue(known.Id, out var before))
            {
                Unindex(before);
            }

            Known[known.Id] = known;
            Index(known);
        }

        public void Forget(MapObjectId id)
        {
            if (Known.Remove(id, out var before))
            {
                Unindex(before);
            }

            Gone.Remove(id);
        }

        private void Index(KnownObject known)
        {
            var footprint = known.Footprint;
            foreach (var (dx, dy, _) in footprint.OccupiedCells)
            {
                Add(Bodies, known.Position.Offset(dx, dy), known.Id);
            }

            if (footprint.HasVisit)
            {
                Add(Entrances, known.Position.Offset(footprint.VisitOffset.Dx, footprint.VisitOffset.Dy), known.Id);
            }
        }

        private void Unindex(KnownObject known)
        {
            var footprint = known.Footprint;
            foreach (var (dx, dy, _) in footprint.OccupiedCells)
            {
                Remove(Bodies, known.Position.Offset(dx, dy), known.Id);
            }

            if (footprint.HasVisit)
            {
                Remove(Entrances, known.Position.Offset(footprint.VisitOffset.Dx, footprint.VisitOffset.Dy), known.Id);
            }
        }

        private static void Add(Dictionary<MapPosition, CellObjects> index, MapPosition cell, MapObjectId id)
        {
            ref var at = ref CollectionsMarshal.GetValueRefOrAddDefault(index, cell, out var exists);
            if (!exists)
            {
                at.First = id;
            }
            else
            {
                (at.More ??= []).Add(id);
            }
        }

        private static void Remove(Dictionary<MapPosition, CellObjects> index, MapPosition cell, MapObjectId id)
        {
            ref var at = ref CollectionsMarshal.GetValueRefOrNullRef(index, cell);
            if (Unsafe.IsNullRef(ref at))
            {
                return;
            }

            if (at.First != id)
            {
                at.More?.Remove(id);
            }
            else if (at.More is { Count: > 0 } more)
            {
                at.First = more[^1];
                more.RemoveAt(more.Count - 1);
            }
            else
            {
                index.Remove(cell);
            }
        }
    }
}
