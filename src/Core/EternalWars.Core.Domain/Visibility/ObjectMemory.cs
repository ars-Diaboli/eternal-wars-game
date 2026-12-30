using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Magic;
using EternalWars.Core.Domain.MapEvents;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;

namespace EternalWars.Core.Domain.Visibility;

/// <summary>What a player last saw of a map object: all a view needs to draw it and its caption (ADR-541).</summary>
public sealed record KnownObject(MapObjectId Id, MapObjectDefinition Definition, MapPosition Position, PlayerId? Owner)
{
    /// <summary><paramref name="mapObject"/> as a player sees it now: a monster's count left out (ADR-541).</summary>
    public static KnownObject Of(MapObject mapObject) => Seen(mapObject, Appearance(mapObject), counts: false);

    /// <summary><paramref name="mapObject"/> as a view without a viewer shows it (the editor): everything known, a monster's count too.</summary>
    public static KnownObject Live(MapObject mapObject) => Seen(mapObject, Appearance(mapObject), counts: true);

    /// <summary>Remember the drawn school without revealing the spell or changing the authored site in a save.</summary>
    public static MapObjectDefinition Appearance(MapObject mapObject, GameState? state = null)
    {
        var site = mapObject.Definition;
        if (mapObject is not Shrine { Spell: { } spell } || site.Id != BuiltInMapObjects.ShrineId(site.Amount) ||
            !(state?.Spells ?? SpellCatalog.Default).TryGet(spell, out var taught) ||
            !(state?.ObjectCatalog ?? MapObjectCatalog.Default).TryGet(BuiltInMapObjects.ShrineId(site.Amount, taught.School), out var drawn))
        {
            return site;
        }

        return drawn.Footprint == site.Footprint ? drawn : drawn with { Footprint = site.Footprint };
    }

    internal static KnownObject Seen(MapObject mapObject, MapObjectDefinition appearance, bool counts) =>
        new(mapObject.Id, appearance, mapObject.Position, (mapObject as IFlaggable)?.Owner)
        {
            Orientation = mapObject.Orientation,
            Look = ObjectLook.Of(mapObject, counts),
            TeleportTarget = mapObject.TeleportTarget,
            QuestStage = (mapObject as QuestSite)?.Stage,
        };

    /// <summary>How this object lay at the last sighting.</summary>
    public Orientation Orientation { get; init; }

    /// <summary>What the map shows of the object besides its definition, place and flag: a monster's creature, a town's name (ADR-541).</summary>
    public ObjectLook Look { get; init; }

    /// <summary>Absolute day of the last sighting, used only while out of sight. A live object needs no date.</summary>
    public int? LastSeenDay { get; init; }

    /// <summary>The link last seen on a gate. The exit's position still requires separate knowledge of that object.</summary>
    public MapObjectId? TeleportTarget { get; init; }

    /// <summary>The stage number last seen at a quest site. The script stays on the host.</summary>
    public int? QuestStage { get; init; }

    /// <summary>Reconstructs the remembered geometry, link and stage for a joining client without reading the live map.</summary>
    public MapObject CreatePlaceholder()
    {
        var placeholder = MapObject.Create(Id, Definition, Position).WithOrientation(Orientation);
        switch (placeholder)
        {
            case Town town:
                town.SetLevel(BuiltInBuildings.Fort, Look.FortLevel);
                break;
            case CreatureDwelling dwelling when Look.Creature is { } recruit:
                dwelling.RecallRecruit(recruit);
                break;
            case QuestSite site:
                site.Stage = QuestStage ?? 0;
                break;
            case ArtifactPickup pickup:
                pickup.Artifact = Look.Artifact;
                break;
            case TwoWayGate gate:
                gate.LinkedGate = TeleportTarget;
                break;
            case OneWayGateEntrance entrance:
                entrance.Exit = TeleportTarget;
                break;
        }

        return placeholder;
    }

    /// <summary>The object's shape as it lay on the map.</summary>
    public Footprint Footprint => Definition.Footprint.Oriented(Orientation);

    /// <summary>Where the object was entered (for scenery, its first blocked cell), as <see cref="MapObject.VisitPosition"/> says of the live one.</summary>
    public MapPosition VisitPosition => Position.Offset(Footprint.VisitOffset.Dx, Footprint.VisitOffset.Dy);

    public IEnumerable<MapPosition> Cells() =>
        Footprint.OccupiedCells.Select(c => Position.Offset(c.Dx, c.Dy));
}

/// <summary>
/// Per-player knowledge of map objects (ADR-031). An object is re-read whenever any of
/// its cells is in the player's sight, and when a reveal shows one of its cells (<see cref="Shown"/>); out of sight, the player keeps seeing the last snapshot (old flag
/// colour, a chest someone already took, a monster beaten since, a town's old name). In <see cref="FogMode.PermanentReveal"/> "in sight" means
/// "explored", so memory simply tracks the live state of every explored object.
/// Views draw objects from <see cref="Of"/> rather than from <see cref="GameState.Objects"/>, and read nothing of a remembered object but its
/// <see cref="KnownObject"/> (ADR-541).
/// Each player's memory also keeps which remembered objects are gone from the map (looked at when sight changes), the cells each
/// remembered object covers (<see cref="At"/>), and what a route asks of them (<see cref="Recall"/>: the object on each cell and the tiles the
/// remembered monsters guard), which the path finder plans a player's routes over (ADR-542).
/// </summary>
public sealed class ObjectMemory
{
    private readonly Dictionary<PlayerId, PlayerMemory> _players = [];

    /// <summary>Only on a LAN client. The host supplies the results for this player's heroes instead of the stage definitions.</summary>
    internal HashSet<QuestPass>? HostPasses { get; set; }

    public IReadOnlyCollection<KnownObject> Of(PlayerId player) =>
        _players.TryGetValue(player, out var memory) ? memory.Known.Values : [];

    public KnownObject? Get(PlayerId player, MapObjectId id) =>
        _players.TryGetValue(player, out var memory) ? memory.Known.GetValueOrDefault(id) : null;

    /// <summary>Quest Guards gone from the map but still candidates for a player who remembers them (ADR-686).</summary>
    internal IEnumerable<KnownObject> RemovedQuestSites()
    {
        foreach (var memory in _players.Values)
        {
            foreach (var id in memory.Gone)
            {
                if (memory.Known.TryGetValue(id, out var known) && known.QuestStage is not null)
                {
                    yield return known;
                }
            }
        }
    }

    /// <summary>
    /// The remembered object <paramref name="player"/> has at <paramref name="cell"/>: one whose body covers the cell, else one entered from it;
    /// a guard before its site, otherwise the lowest id. Null when the player remembers nothing there.
    /// </summary>
    public KnownObject? At(PlayerId player, MapPosition cell)
    {
        if (!_players.TryGetValue(player, out var memory))
        {
            return null;
        }

        var id = memory.CellAt(cell)?.Known.Id ?? Lowest(memory.Entrances, cell);
        return id is { } found ? memory.Known[found] : null;
    }

    /// <summary>What <paramref name="player"/> remembers of the map, as a route asks it (ADR-542): kept up to date with the memory.</summary>
    internal Recollection Recall(PlayerId player) => MemoryOf(player);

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

    /// <summary>
    /// Date the snapshot when sight ends, even if the object was unchanged for many days.
    /// Read the player's remembered footprints only, including a site underneath a guard.
    /// SightChanged announces the transition. No geometry or route changes with the date.
    /// </summary>
    internal void LeftSight(GameState state, PlayerId player, IReadOnlyList<MapPosition> left)
    {
        if (left.Count == 0 || !_players.TryGetValue(player, out var memory))
        {
            return;
        }

        VisitBodies(player, left, Stamp);

        void Stamp(MapObjectId id)
        {
            var known = memory.Known[id];
            if (known.LastSeenDay != state.Date.AbsoluteDay && !IsInSight(state, player, known.Position, known.Footprint))
            {
                memory.DateSighting(known, state.Date.AbsoluteDay);
            }
        }
    }

    /// <summary>All remembered bodies touching these cells, including sites covered by guards.</summary>
    public void VisitBodies(PlayerId player, IReadOnlyList<MapPosition> cells, Action<MapObjectId> visit)
    {
        if (!_players.TryGetValue(player, out var memory))
        {
            return;
        }

        foreach (var cell in cells)
        {
            if (memory.Bodies.TryGetValue(cell, out var ids))
            {
                visit(ids.First);
                foreach (var id in ids.More ?? [])
                {
                    visit(id);
                }
            }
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
                Notice(state, memory, mapObject, ref changed);
            }
        }

        ForgetGone(state, player, memory, ref changed);
        return changed ?? [];
    }

    /// <summary>
    /// Updates what came into <paramref name="player"/>'s sight on <paramref name="revealed"/> and <paramref name="entered"/> tiles (a hero moved or
    /// looked around, an owner's sight changed) and re-reads <paramref name="changedObject"/> (it changed, appeared or went); returns the ids that
    /// changed. Other objects already in sight are not looked at: whatever changes a remembered part of an object (its owner, definition or
    /// <see cref="ObjectLook"/>, its removal) publishes an event that re-reads that object (<see cref="VisibilityService"/>).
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
                    Notice(state, memory, live, ref changed);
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
                if (state.ObjectCellAt(tile) is { Object: var mapObject } && state.Fog.IsInSight(player, tile))
                {
                    if (changed is null || !changed.Contains(mapObject.Id))
                    {
                        Notice(state, memory, mapObject, ref changed);
                    }

                    if (mapObject is MonsterGuard && state.CoveredSiteAt(tile) is { } site && (changed is null || !changed.Contains(site.Id)))
                    {
                        Notice(state, memory, site, ref changed);
                    }
                }
            }
        }
    }

    /// <summary>
    /// A reveal (an Observatory, a Cartographer, View Terrain, a map event) showed <paramref name="player"/> the <paramref name="tiles"/>, which under
    /// refog are explored and not in sight: what it shows the player has seen at that moment. Every object with a cell there is remembered as it
    /// is now, and a remembered object gone from there is forgotten, as on tiles in sight; out of sight afterwards the snapshot stays, as anything
    /// seen once. Returns the ids that changed.
    /// </summary>
    internal IReadOnlyList<MapObjectId> Shown(GameState state, PlayerId player, IEnumerable<MapPosition> tiles)
    {
        var shown = tiles.ToHashSet();
        if (shown.Count == 0)
        {
            return [];
        }

        var memory = MemoryOf(player);
        List<MapObjectId>? changed = null;
        foreach (var mapObject in state.Objects)
        {
            if (Covers(shown, mapObject.Position, mapObject.Footprint))
            {
                Notice(state, memory, mapObject, ref changed, state.Date.AbsoluteDay);
            }
        }

        List<MapObjectId>? gone = null;
        foreach (var id in memory.Gone)
        {
            if (state.FindObject(id) is null && memory.Known.TryGetValue(id, out var remembered) && Covers(shown, remembered.Position, remembered.Footprint))
            {
                (gone ??= []).Add(id);
            }
        }

        foreach (var id in gone ?? [])
        {
            memory.Forget(id);
            (changed ??= []).Add(id);
        }

        return changed ?? [];
    }

    private static bool Covers(HashSet<MapPosition> tiles, MapPosition position, Footprint footprint)
    {
        foreach (var (dx, dy, _) in footprint.OccupiedCells)
        {
            if (tiles.Contains(position.Offset(dx, dy)))
            {
                return true;
            }
        }

        return false;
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
    private static void Notice(GameState state, PlayerMemory memory, MapObject mapObject, ref List<MapObjectId>? changed, int? shownOn = null)
    {
        if (mapObject is MonsterGuard monster)
        {
            memory.Sight(monster); // its count is not a part a view draws, so it is kept even when nothing drawn changed
        }

        var questChanged = mapObject is QuestSite site && memory.ObserveQuest(state, site);
        var appearance = KnownObject.Appearance(mapObject, state);
        var owner = (mapObject as IFlaggable)?.Owner;
        var orientation = mapObject.Orientation;
        if (memory.Known.TryGetValue(mapObject.Id, out var remembered) && remembered.Position == mapObject.Position && remembered.Owner == owner &&
            remembered.Orientation == orientation && remembered.Look == ObjectLook.Of(mapObject, counts: false) &&
            !questChanged && remembered.QuestStage == (mapObject as QuestSite)?.Stage && Equals(remembered.Definition, appearance))
        {
            if (shownOn is { } day && remembered.LastSeenDay != day)
            {
                memory.DateSighting(remembered, day);
                (changed ??= []).Add(mapObject.Id);
            }

            return;
        }

        var known = KnownObject.Seen(mapObject, appearance, counts: false);
        memory.Remember(shownOn is null ? known : known with { LastSeenDay = shownOn });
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

    /// <summary>
    /// What one player remembers of the map, as a route asks it (ADR-542): the remembered object on a cell and which of its cells that is, and
    /// whether a remembered monster guards a tile, each a lookup that allocates nothing, as <see cref="GameState.ObjectCellAt"/> and
    /// <see cref="GameState.IsGuarded"/> answer for the live map.
    /// </summary>
    internal abstract class Recollection
    {
        private protected Dictionary<MapPosition, (KnownObject Known, FootprintCell Cell)> Cells { get; } = [];

        private protected Dictionary<MapPosition, int> Guards { get; } = []; // per tile: remembered monster cells on its eight neighbours

        /// <summary>The remembered object on <paramref name="position"/> (guard first, otherwise the lowest id) and its cell there; null when none is.</summary>
        public (KnownObject Known, FootprintCell Cell)? CellAt(MapPosition position) => Cells.TryGetValue(position, out var cell) ? cell : null;

        /// <summary>Whether a remembered monster guards <paramref name="position"/> (stands on one of its eight neighbours).</summary>
        public bool IsGuarded(MapPosition position) => Guards.ContainsKey(position);

        /// <summary>How many times an object was remembered or forgotten: a route planned before a change may no longer hold.</summary>
        public long Changes { get; private protected set; }

        /// <summary>Per remembered monster: its count and guard mode as the player last noticed it (ADR-549).</summary>
        private protected Dictionary<MapObjectId, MonsterSighting> Sightings { get; } = [];

        // The immutable stages used by planning. Never part of the LAN view.
        private protected Dictionary<MapObjectId, QuestStage> Stages { get; } = [];

        public QuestStage? StageOf(MapObjectId site) => Stages.GetValueOrDefault(site);

        /// <summary>Whether the player remembers the object (saw it, and has not seen it gone since).</summary>
        public abstract bool Remembers(MapObjectId id);

        /// <summary>
        /// A remembered monster's count and guard mode as the player last noticed it, which the adventure AI values a guard out of sight by
        /// (ADR-549): no view reads it (a player is shown a count's word, ADR-125). Null for another object, and for one a LAN host described.
        /// </summary>
        public MonsterSighting? SightingOf(MapObjectId id) => Sightings.TryGetValue(id, out var sighting) ? sighting : null;
    }

    /// <summary>One player's memory: the objects, those of them gone from the map, the cells they cover, and what a route asks of them.</summary>
    private sealed class PlayerMemory : Recollection
    {
        public Dictionary<MapObjectId, KnownObject> Known { get; } = [];

        /// <summary>Remembered objects removed from the map that the player has not seen gone yet.</summary>
        public HashSet<MapObjectId> Gone { get; } = [];

        public Dictionary<MapPosition, CellObjects> Bodies { get; } = [];

        public Dictionary<MapPosition, CellObjects> Entrances { get; } = [];

        public override bool Remembers(MapObjectId id) => Known.ContainsKey(id);

        public void Sight(MonsterGuard monster) => Sightings[monster.Id] = new MonsterSighting(Math.Max(1, monster.Count ?? 1), monster.Mode);

        public bool ObserveQuest(GameState state, QuestSite site)
        {
            if (QuestRules.ForPlanning(state, site) is not { } stage)
            {
                return Stages.Remove(site.Id);
            }

            if (ReferenceEquals(stage, StageOf(site.Id)))
            {
                return false;
            }

            Stages[site.Id] = stage;
            return true;
        }

        public void DateSighting(KnownObject known, int day)
        {
            Known[known.Id] = known with { LastSeenDay = day };
            foreach (var cell in known.Cells())
            {
                ResolveCell(cell);
            }
        }

        public void Remember(KnownObject known)
        {
            if (Known.TryGetValue(known.Id, out var before))
            {
                Unindex(before);
            }

            Known[known.Id] = known;
            Index(known);
            Changes++;
        }

        public void Forget(MapObjectId id)
        {
            if (Known.Remove(id, out var before))
            {
                Unindex(before);
                Changes++;
            }

            Gone.Remove(id);
            Sightings.Remove(id);
            Stages.Remove(id);
        }

        private void Index(KnownObject known)
        {
            var footprint = known.Footprint;
            foreach (var (dx, dy, _) in footprint.OccupiedCells)
            {
                var cell = known.Position.Offset(dx, dy);
                Add(Bodies, cell, known.Id);
                ResolveCell(cell);
            }

            if (footprint.HasVisit)
            {
                Add(Entrances, known.Position.Offset(footprint.VisitOffset.Dx, footprint.VisitOffset.Dy), known.Id);
            }

            CountGuards(known, +1);
        }

        private void Unindex(KnownObject known)
        {
            var footprint = known.Footprint;
            foreach (var (dx, dy, _) in footprint.OccupiedCells)
            {
                var cell = known.Position.Offset(dx, dy);
                Remove(Bodies, cell, known.Id);
                ResolveCell(cell);
            }

            if (footprint.HasVisit)
            {
                Remove(Entrances, known.Position.Offset(footprint.VisitOffset.Dx, footprint.VisitOffset.Dy), known.Id);
            }

            CountGuards(known, -1);
        }

        /// <summary>The object a route reads on <paramref name="position"/>: of those remembered there, a guard before its site, otherwise lowest id.</summary>
        private void ResolveCell(MapPosition position)
        {
            if (Lowest(Bodies, position) is not { } id)
            {
                Cells.Remove(position);
                return;
            }

            var known = Known[id];
            if (Bodies[position] is { More: { } others } at && known.VisitPosition == position
                && MapObjectKinds.Get(known.Definition.Kind).Entrance == MapObjectKinds.EntranceRole.ResourceSite)
            {
                foreach (var candidate in others.Prepend(at.First))
                {
                    if (MapObjectKinds.Get(Known[candidate].Definition.Kind).Entrance == MapObjectKinds.EntranceRole.Guard)
                    {
                        known = Known[candidate];
                        break;
                    }
                }
            }

            foreach (var (dx, dy, cell) in known.Footprint.OccupiedCells)
            {
                if (known.Position.Offset(dx, dy) == position)
                {
                    Cells[position] = (known, cell);
                    return;
                }
            }
        }

        /// <summary>Counts a remembered monster's cells on (+1) or off (-1) the tiles around them, as the live map's index does.</summary>
        private void CountGuards(KnownObject known, int delta)
        {
            if (known.Definition.Kind != MapObjectKind.Monster)
            {
                return;
            }

            foreach (var (dx, dy, _) in known.Footprint.OccupiedCells)
            {
                var cell = known.Position.Offset(dx, dy);
                foreach (var direction in DirectionExtensions.All)
                {
                    var tile = cell.Step(direction);
                    var count = Guards.GetValueOrDefault(tile) + delta;
                    if (count > 0)
                    {
                        Guards[tile] = count;
                    }
                    else
                    {
                        Guards.Remove(tile);
                    }
                }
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

/// <summary>A monster's count and guard mode as a player last noticed it (<see cref="ObjectMemory.Recollection.SightingOf"/>, ADR-549).</summary>
internal readonly record struct MonsterSighting(int Count, GuardMode Mode);
