using System.Reflection;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Domain.Visibility;
using EternalWars.Core.Events;

namespace EternalWars.Core.Network;

/// <summary>
/// The client's side of its view (ADR-193): puts what the host sent (<see cref="ViewUpdate"/>) into the client's <see cref="GameState"/> and
/// publishes the events the host let through, so the views on this computer follow the game as they do on one computer. It changes the state
/// through the session's <see cref="IViewSink"/> (ADR-218), except that a hero or object already in the view takes the host's values in place
/// (<see cref="StateCodec.CopyInto"/>), so the views that hold it follow; a hero copied so is reported to the sink (its place may have changed).
/// </summary>
/// <remarks>
/// The views know heroes from the events that bring them onto the map; a hero that comes into sight is announced with
/// <see cref="HeroPlaced"/> before the host's events, one that goes out of it with <see cref="HeroRemoved"/> after them. An event naming a hero
/// or an object the view does not hold (it was in sight only in between two updates) is left out, except for departures,
/// a town's former governor and the player's own pickup visits and rewards accompanying a removal.
/// </remarks>
internal sealed class ViewMirror(GameState state, IViewSink sink, PlayerId viewer, IEventBus bus)
{
    /// <summary>Events that tell of a hero leaving the map: the views take it away, whether or not it is still in the view.</summary>
    private static readonly HashSet<Type> Departures =
        [typeof(HeroRemoved), typeof(HeroDefeated), typeof(HeroDismissed), typeof(HeroSurrendered), typeof(HeroEnteredGarrison), typeof(MapObjectRemoved)];

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<Type, PropertyInfo[]> EventProperties = new();
    private readonly StateCodec _codec = new(state);

    /// <summary>
    /// Puts the update in place, then publishes its events. An update of another shape than the host writes (a list or a piece missing, JSON
    /// that does not read as its piece, a piece the view cannot take) throws <see cref="InvalidDataException"/>, before any of its events is
    /// published; what the views do with the events is theirs.
    /// </summary>
    public void Apply(ViewUpdate update)
    {
        if (update.Changes is null || update.Explored is null || update.Events is null)
        {
            throw new InvalidDataException("The host sent an update without its changes, explored tiles or events.");
        }

        var arrived = new List<Hero>();
        var departed = new List<HeroId>();
        var remembered = new List<MapObjectId>();
        var lines = new HostLines(); // one allowance for all that the update says
        var events = ReadEvents(update, lines);
        var pickups = RemovedPickups(events);
        try
        {
            Put(update, lines, arrived, departed, remembered);
            // A poll can cover a whole walk, with the same tile entering and leaving sight.
            // Settle all changes before even the first HeroPlaced or memory notification.
            foreach (var e in events)
            {
                if (e is SightChanged change)
                {
                    sink.ChangeSight(viewer, change.Entered, change.Left);
                }
            }
        }
        catch (Exception e) when (e is not InvalidDataException && StateCodec.IsShapeMismatch(e))
        {
            throw new InvalidDataException($"The host's update does not fit this computer's view: {e.Message}", e);
        }

        // A town lost out of sight stays as its former owner last saw it (ADR-520), but without the hero beaten in its garrison.
        foreach (var beaten in events.OfType<HeroDefeated>())
        {
            if (beaten.Town is not null && state.GarrisonOf(beaten.Hero) is { } town)
            {
                sink.RemoveGarrisonHero(town);
            }
        }

        foreach (var hero in arrived)
        {
            bus.Publish(new HeroPlaced(hero.Id, hero.Owner, hero.Position));
        }

        if (remembered.Count > 0)
        {
            bus.Publish(new KnownObjectsChanged(viewer, remembered));
        }

        foreach (var e in events)
        {
            if (Holds(e) || (pickups is not null && OwnPickup(e, pickups)))
            {
                bus.Publish(e);
            }
        }

        foreach (var hero in departed)
        {
            bus.Publish(new HeroRemoved(hero));
        }
    }

    // Validate the whole batch before changing the view. Fog renderers index their masks with these cells.
    private List<IEvent> ReadEvents(ViewUpdate update, HostLines lines)
    {
        CheckCells(update.Explored);
        if (update.Sight is { } snapshot)
        {
            CheckCells(snapshot);
        }

        var events = new List<IEvent>(update.Events.Count);
        foreach (var node in update.Events)
        {
            var e = _codec.Read<IEvent>(node, lines) ?? throw new InvalidDataException("The host sent an empty event.");
            if (e is SightChanged change)
            {
                if (change.Player != viewer || update.Sight is not null || state.Fog.Mode != FogMode.ShroudWithRefog)
                {
                    throw new InvalidDataException("Invalid sight change for this view.");
                }

                CheckCells(change.Entered);
                CheckCells(change.Left);
            }
            else if (e is TilesRevealed revealed)
            {
                CheckCells(revealed.Positions);
            }

            events.Add(e);
        }

        return events;
    }

    private void CheckCells(IReadOnlyList<MapPosition> cells)
    {
        if (cells is null)
        {
            throw new InvalidDataException("The host sent a fog change without its cells.");
        }

        for (var i = 0; i < cells.Count; i++)
        {
            if (!state.Map.Contains(cells[i]))
            {
                throw new InvalidDataException("The host sent a fog cell outside the map.");
            }
        }
    }

    /// <summary>Puts the update's pieces, explored tiles and sight into the view; the heroes that came and went and the memories changed are noted.</summary>
    private void Put(ViewUpdate update, HostLines lines, List<Hero> arrived, List<HeroId> departed, List<MapObjectId> remembered)
    {
        foreach (var change in update.Changes)
        {
            if (change?.Kind is null)
            {
                throw new InvalidDataException("The host sent a piece of the game without its kind.");
            }

            switch (change.Kind)
            {
                case "game":
                    sink.ShowGame(Required(_codec.Read<GameView>(change.Value, lines), change));
                    break;
                case "player":
                    sink.ShowPlayer(new PlayerId(change.Id), Required(_codec.Read<PlayerView>(change.Value, lines), change));
                    break;
                case "hero":
                    PutHero(new HeroId(change.Id), change.Value is null ? null : _codec.Read<Hero>(change.Value, lines), arrived, departed);
                    break;
                case "object":
                    PutObject(new MapObjectId(change.Id), change.Value is null ? null : _codec.Read<MapObject>(change.Value, lines));
                    break;
                case "memory":
                    if (change.Value is null)
                    {
                        sink.Forget(viewer, new MapObjectId(change.Id));
                    }
                    else
                    {
                        sink.Remember(viewer, Required(_codec.Read<KnownObject>(change.Value, lines), change));
                    }

                    remembered.Add(new MapObjectId(change.Id));
                    break;
                case "retired":
                    sink.ReplaceRetiredHeroes(viewer, _codec.Read<List<Hero>>(change.Value, lines) ?? []);
                    break;
                case "caravans":
                    sink.ReplaceCaravans(viewer, _codec.Read<List<Caravan>>(change.Value, lines) ?? []);
                    break;
                default:
                    throw new InvalidDataException($"The host sent a piece of the game this computer does not know: {change.Kind}.");
            }
        }

        if (update.Explored.Count > 0)
        {
            sink.MarkExplored(viewer, update.Explored);
        }
        if (update.Sight is { } sight)
        {
            sink.SetSight(viewer, sight);
        }
    }

    private static T Required<T>(T? value, ViewChange change)
        where T : class =>
        value ?? throw new InvalidDataException($"The host sent no value for the {change.Kind} {change.Id}.");

    /// <summary>A hero already in the view takes the new values in place, so the views that hold it follow; a new one is added.</summary>
    private void PutHero(HeroId id, Hero? hero, List<Hero> arrived, List<HeroId> departed)
    {
        var old = state.MapHero(id);
        if (hero is null)
        {
            if (old is not null)
            {
                sink.RemoveHero(old);
            }

            departed.Add(id);
        }
        else if (old is not null)
        {
            StateCodec.CopyInto(old, hero);
            sink.HeroChanged(old);
        }
        else
        {
            sink.AddHero(hero);
            arrived.Add(hero);
        }
    }

    /// <summary>An object already in the view takes the new values in place (an object of another kind replaces it); a new one is added.</summary>
    private void PutObject(MapObjectId id, MapObject? mapObject)
    {
        var old = state.FindObject(id);
        if (mapObject is not null && old is not null && old.GetType() == mapObject.GetType() && old.Position == mapObject.Position
            && old.Definition == mapObject.Definition)
        {
            StateCodec.CopyInto(old, mapObject);
            return;
        }

        var index = old is not null ? sink.RemoveObject(old) : -1;
        if (mapObject is null)
        {
            return;
        }

        // What stood there as last seen and is gone now (a mine turned into another object) makes room for what the host shows.
        foreach (var (position, _) in mapObject.OccupiedCells())
        {
            if (state.ObjectCellAt(position) is { } stale)
            {
                sink.RemoveObject(stale.Object);
            }
        }

        sink.AddObject(mapObject, index >= 0 ? Math.Min(index, state.Objects.Count) : null);
    }

    // The host can send the visit, reward and removal together. By delivery the pickup is gone,
    // but its owner still needs the visit to finish the route and the reward to show the result.
    private HashSet<MapObjectId>? RemovedPickups(List<IEvent> events)
    {
        HashSet<MapObjectId>? pickups = null;
        foreach (var e in events)
        {
            if (e is MapObjectRemoved gone && state.FindObject(gone.Object) is { IsPickup: true })
            {
                (pickups ??= []).Add(gone.Object);
            }
        }

        return pickups;
    }

    private bool OwnPickup(IEvent e, HashSet<MapObjectId> pickups)
    {
        return e switch
        {
            MapObjectVisited visit => Removed(visit.Hero, visit.Object),
            ResourcePileCollected pile => Removed(pile.Hero, pile.Object),
            LootFound loot => Removed(loot.Hero, loot.Object),
            _ => false,
        };

        bool Removed(HeroId hero, MapObjectId id) => state.MapHero(hero)?.Owner == viewer && pickups.Contains(id);
    }

    /// <summary>Whether the view holds every hero and object the event names, a former governor aside (or the event takes one away).</summary>
    private bool Holds(IEvent e)
    {
        if (Departures.Contains(e.GetType()))
        {
            return true;
        }

        foreach (var property in EventProperties.GetOrAdd(e.GetType(), static type => ViewFields.Properties(type).ToArray()))
        {
            if (property.GetIndexParameters().Length > 0)
            {
                continue;
            }

            var missing = property.GetValue(e) switch
            {
                // A governor beaten or dismissed: the post is vacant all the same.
                HeroId when e is GovernorChanged && property.Name == nameof(GovernorChanged.Previous) => false,
                HeroId hero => !HoldsHero(hero),
                MapObjectId mapObject => state.FindObject(mapObject) is null && state.Memory.Get(viewer, mapObject) is null,
                _ => false,
            };
            if (missing)
            {
                return false;
            }
        }

        return true;
    }

    private bool HoldsHero(HeroId id) =>
        (state.MapHero(id) is not null) || state.GarrisonHeroes.Any(h => h.Id == id) || state.RetiredHeroes.Any(h => h.Id == id);
}
