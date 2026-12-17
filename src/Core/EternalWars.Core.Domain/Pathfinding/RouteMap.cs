using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Visibility;

namespace EternalWars.Core.Domain.Pathfinding;

/// <summary>
/// What a route reads of the map's objects (ADR-542): with <see cref="RouteView.Full"/> the objects as they are; with
/// <see cref="RouteView.Owner"/> the objects as the hero's owner last saw them (<see cref="ObjectMemory.Recall"/>): a monster beaten out of sight
/// still guards, a pile taken still lies there, an object never seen is not there, a garrison flies the flag it was seen with. Terrain, the
/// fog, heroes and the players' keys are not objects and are read as they are. Made once per search; it allocates nothing.
/// </summary>
internal readonly struct RouteMap
{
    private readonly ObjectMemory.Recollection? _memory; // null: the live map

    private RouteMap(GameState state, RouteView view, ObjectMemory.Recollection? memory) => (State, View, _memory) = (state, view, memory);

    public GameState State { get; }

    public RouteView View { get; }

    /// <summary>The map a route of <paramref name="owner"/>'s hero reads in <paramref name="view"/>.</summary>
    public static RouteMap Of(GameState state, PlayerId owner, RouteView view) =>
        new(state, view, view == RouteView.Owner ? state.Memory.Recall(owner) : null);

    /// <summary>The live map: <see cref="RouteView.Full"/>, and what a step meets (<see cref="Heroes.HeroMovementService"/>).</summary>
    public static RouteMap Live(GameState state) => new(state, RouteView.Full, null);

    /// <summary>The object on <paramref name="position"/> and its cell there, as this map knows it; null when none is.</summary>
    public RouteCell? CellAt(MapPosition position)
    {
        if (_memory is null)
        {
            return State.ObjectCellAt(position) is { } live ? new RouteCell(live.Object, null, live.Cell) : null;
        }

        return _memory.CellAt(position) is { } remembered ? new RouteCell(null, remembered.Known, remembered.Cell) : null;
    }

    /// <summary>Whether a monster this map knows of guards <paramref name="position"/> (ADR-040).</summary>
    public bool IsGuarded(MapPosition position) =>
        _memory is null ? State.IsGuarded(position) : State.Map.Contains(position) && _memory.IsGuarded(position);
}

/// <summary>
/// An object's cell as a route reads it (<see cref="RouteMap.CellAt"/>): the live object, or what the player remembers of it. A route asks a
/// remembered object only what was seen (its kind, colour, flag and place); what it is rather than what stands there (a gate's link, a quest's
/// stage) is the map's, read from the object with its id (<see cref="Object"/>).
/// </summary>
internal readonly struct RouteCell(MapObject? live, KnownObject? known, FootprintCell cell)
{
    public FootprintCell Cell => cell;

    public MapObjectId Id => live?.Id ?? known!.Id;

    public MapObjectDefinition Definition => live?.Definition ?? known!.Definition;

    public MapObjectKind Kind => Definition.Kind;

    /// <summary>The flag it flies, or was seen flying.</summary>
    public PlayerId? Owner => live is not null ? (live as IFlaggable)?.Owner : known!.Owner;

    public bool MineGuarded => live is not null ? live is Mine { Guard: not null } : known!.Look.MineGuarded;

    public MapPosition VisitPosition => live?.VisitPosition ?? known!.VisitPosition;

    /// <summary>The object with this id on the map now, if any: for what it is (a gate's link, a quest's stage), never for what stands where.</summary>
    public MapObject? Object(GameState state) => live ?? state.FindObject(known!.Id);
}
