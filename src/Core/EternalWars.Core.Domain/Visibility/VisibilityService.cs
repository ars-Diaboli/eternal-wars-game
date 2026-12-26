using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Events;

namespace EternalWars.Core.Domain.Visibility;

/// <summary>
/// Keeps <see cref="FogOfWar"/> and <see cref="ObjectMemory"/> up to date by reacting to other rules'
/// events: a core-side <see cref="IEventHandler{TEvent}"/> example. Publishes <see cref="TilesRevealed"/>,
/// <see cref="SightChanged"/> (refog mode) and <see cref="KnownObjectsChanged"/>.
/// </summary>
public sealed class VisibilityService(GameState state, IEventPublisher events)
    : IFogRevealer, IEventHandler<GameStarted>, IEventHandler<HeroMoved>, IEventHandler<HeroTeleported>,
      IEventHandler<ObjectOwnerChanged>, IEventHandler<MapObjectRemoved>, IEventHandler<HeroDefeated>, IEventHandler<HeroDismissed>,
      IEventHandler<HeroHired>, IEventHandler<HeroLeftGarrison>, IEventHandler<MapObjectChanged>, IEventHandler<HeroFreed>, IEventHandler<MapEventHeroGiven>,
      IEventHandler<HeroLeveledUp>, IEventHandler<MapObjectPlaced>, IEventHandler<TownBuilt>, IEventHandler<TownRenamed>,
      IEventHandler<DwellingBuilt>, IEventHandler<TownBuildingDowngraded>, IEventHandler<QuestStageCompleted>, IEventHandler<MapEventEnabledChanged>
{
    /// <summary>
    /// Subscribes to every event that changes what a player sees. The session calls it before any other rule subscribes, so the fog is up to date
    /// (and its follow-up events queued) before other handlers and the views react.
    /// </summary>
    internal void SubscribeTo(IEventSubscriber bus)
    {
        bus.Subscribe<GameStarted>(this);
        bus.Subscribe<HeroMoved>(this);
        bus.Subscribe<HeroTeleported>(this);
        bus.Subscribe<ObjectOwnerChanged>(this);
        bus.Subscribe<MapObjectRemoved>(this);
        bus.Subscribe<HeroDefeated>(this);
        bus.Subscribe<HeroDismissed>(this);
        bus.Subscribe<HeroHired>(this);
        bus.Subscribe<HeroLeftGarrison>(this);
        bus.Subscribe<MapObjectChanged>(this);
        bus.Subscribe<MapObjectPlaced>(this);
        bus.Subscribe<HeroFreed>(this);
        bus.Subscribe<MapEventHeroGiven>(this);
        bus.Subscribe<HeroLeveledUp>(this);
        bus.Subscribe<TownBuilt>(this);
        bus.Subscribe<DwellingBuilt>(this);
        bus.Subscribe<TownBuildingDowngraded>(this);
        bus.Subscribe<TownRenamed>(this);
        bus.Subscribe<QuestStageCompleted>(this);
        bus.Subscribe<MapEventEnabledChanged>(this);
    }

    public void Handle(GameStarted @event)
    {
        foreach (var hero in state.Heroes)
        {
            Reveal(hero.Owner, hero.Position, hero.ScoutingRadius);
        }

        foreach (var flagged in Flagged())
        {
            if (flagged.Owner is { } owner)
            {
                Reveal(owner, SightCenter(flagged.Object), flagged.ScoutingRadius);
            }
        }

        // The one full look: every object in each player's sight.
        foreach (var player in state.Players)
        {
            if (state.HasPlayer(player.Id))
            {
                UpdateSight(player.Id);
                RefreshMemory(player.Id);
            }
        }
    }

    // Reveal around the event's position, not the hero's current one: when a move is made from inside
    // another handler these events are queued and delivered after the hero has already walked on.
    public void Handle(HeroMoved @event)
    {
        var hero = state.GetHero(@event.Hero);
        if (@event.FlightPath is { } flight)
        {
            foreach (var tile in flight)
            {
                OnHeroRelocated(hero, tile);
            }
        }

        OnHeroRelocated(hero, @event.To);
    }

    public void Handle(HeroTeleported @event) => OnHeroRelocated(state.GetHero(@event.Hero), @event.To);

    // The new owner sees around the object, and the flag change is news for everyone who can see it (a garrison too, ADR-520). Whoever loses a
    // garrison sees its flag fall before its sight there ends: a remembered own garrison is a pass its routes would go on counting on (ADR-542).
    public void Handle(ObjectOwnerChanged @event)
    {
        if (@event.Kind == MapObjectKind.Garrison)
        {
            ObjectChanged(@event.Object);
        }

        OnOwnerChanged(@event.Object, @event.Current);
    }

    // Whoever sees the object's place notices it is gone; the others when it comes into sight (ObjectMemory keeps it among the gone).
    public void Handle(MapObjectRemoved @event) => ObjectChanged(@event.Object);

    // An object appeared during the game (a month's monster stack, ADR-073): whoever sees the tile notices.
    public void Handle(MapObjectPlaced @event) => ObjectChanged(@event.Object);

    // An object changed in place (a cleared abandoned mine, a beaten dwelling guard): whoever sees it notices.
    public void Handle(MapObjectChanged @event) => ObjectChanged(@event.Object);

    // A town's name is part of what the map shows of it (ADR-541): whoever sees the town reads the new one; the others keep the one they saw.
    public void Handle(TownRenamed @event) => ObjectChanged(@event.Town);

    public void Handle(QuestStageCompleted @event) => ObjectChanged(@event.Site);

    public void Handle(MapEventEnabledChanged @event)
    {
        // Each quest belongs to at most one site. Only observers learn that the stage became available or closed.
        foreach (var site in state.ObjectsById<QuestSite>())
        {
            if (site.Quest == @event.Event)
            {
                ObjectChanged(site.Id);
                break;
            }
        }
    }

    // An observatory, a cartographer, View Terrain or a map event shows an area for good (explored, like any revealed terrain; ADR-068, ADR-214).
    // What it shows the player has seen at that moment: under refog its tiles are explored and not in sight, so the objects on them are noticed
    // here (ObjectMemory.Shown) and kept as seen once; under PermanentReveal explored is in sight, and the refresh notices them.
    public void RevealArea(PlayerId player, MapPosition center, int radius, bool wholeLevel = false)
    {
        Reveal(player, center, radius, wholeLevel);
        var changed = state.Memory.Refresh(state, player);
        if (state.Options.FogMode == FogMode.ShroudWithRefog)
        {
            var shown = state.Memory.Shown(state, player, state.Fog.Area(player, center, radius, wholeLevel));
            changed = shown.Count == 0 ? changed : [.. changed.Union(shown)];
        }

        Publish(player, changed);
    }

    // A freed prisoner looks around from where the prison stood.
    public void Handle(HeroFreed @event) => OnHeroRelocated(state.GetHero(@event.Hero), state.GetHero(@event.Hero).Position);

    public void Handle(MapEventHeroGiven @event) => OnHeroRelocated(state.GetHero(@event.Hero), state.GetHero(@event.Hero).Position);

    // Scouting widens the hero's sight at once (ADR-069).
    public void Handle(HeroLeveledUp @event)
    {
        if (@event.Skill is { } skill && BuiltInSkills.Resolve(skill) == BuiltInSkills.Scouting && state.MapHero(@event.Hero) is { } hero)
        {
            OnHeroRelocated(hero, hero.Position);
        }
    }

    // The Academy's Observatory widens its town's sight at once (ADR-143).
    public void Handle(TownBuilt @event)
    {
        if (@event.Building == Towns.Town.Observatory)
        {
            OnOwnerChanged(@event.Town, ((Towns.Town)state.GetObject(@event.Town)).Owner);
        }
        else
        {
            ObjectChanged(@event.Town);
        }
    }

    public void Handle(DwellingBuilt @event) => ObjectChanged(@event.Town);

    public void Handle(TownBuildingDowngraded @event) => ObjectChanged(@event.Town);

    // A hired hero stands at a town entrance and looks around from there.
    public void Handle(HeroHired @event) => OnHeroRelocated(state.GetHero(@event.Hero), state.GetHero(@event.Hero).Position);

    public void Handle(HeroLeftGarrison @event) => OnHeroRelocated(state.GetHero(@event.Hero), @event.Position);

    // The defeated hero no longer observes anything; others may notice it is gone.
    public void Handle(HeroDefeated @event) => HeroGone();

    // So does a dismissed one (HXS-10).
    public void Handle(HeroDismissed @event) => HeroGone();

    private void HeroGone()
    {
        foreach (var player in state.Players)
        {
            ObserversChanged(player.Id, [], changedObject: null);
        }
    }

    private void OnOwnerChanged(MapObjectId id, PlayerId? current)
    {
        var mapObject = state.GetObject(id);
        IReadOnlyList<MapPosition> revealed = [];
        if (current is { } owner && mapObject is IFlaggable flagged)
        {
            revealed = Reveal(owner, SightCenter(mapObject), flagged.ScoutingRadius);
        }

        // The flag change is news for everyone who can see the object; the owners' sight changes too.
        foreach (var player in state.Players)
        {
            ObserversChanged(player.Id, player.Id == current ? revealed : [], id);
        }
    }

    // One object changed, appeared or went: only it is looked at again, by every player.
    private void ObjectChanged(MapObjectId id)
    {
        foreach (var player in state.Players)
        {
            Publish(player.Id, state.Memory.Refresh(state, player.Id, [], [], id));
        }
    }

    private IEnumerable<(MapObject Object, PlayerId? Owner, int ScoutingRadius)> Flagged() =>
        state.Flaggables.Select(f => ((MapObject)f, f.Owner, f.ScoutingRadius));

    // A town sees from its middle, so the land beyond its walls is known too; other objects from their entrance.
    private static MapPosition SightCenter(MapObject mapObject) => mapObject is Towns.Town town ? town.SightCenter : mapObject.VisitPosition;

    // Only what came into sight is new to the hero's owner: objects already in sight publish their own changes (ObjectMemory.Refresh).
    private void OnHeroRelocated(Hero hero, MapPosition at)
    {
        var revealed = Reveal(hero.Owner, at, hero.ScoutingRadius);
        if (!state.HasPlayer(hero.Owner))
        {
            return;
        }

        var entered = UpdateSight(hero.Owner, hero, at);
        Publish(hero.Owner, state.Memory.Refresh(state, hero.Owner, revealed, entered));
    }

    private IReadOnlyList<MapPosition> Reveal(PlayerId player, MapPosition center, int radius, bool wholeLevel = false)
    {
        var revealed = state.Fog.Reveal(player, center, radius, wholeLevel);
        if (revealed.Count > 0)
        {
            events.Publish(new TilesRevealed(player, revealed));
        }

        return revealed;
    }

    // Only what came into sight is new to the player, besides the object whose change it was (ObjectMemory.Refresh).
    private void ObserversChanged(PlayerId player, IReadOnlyList<MapPosition> revealed, MapObjectId? changedObject)
    {
        if (!state.HasPlayer(player))
        {
            return;
        }

        var entered = UpdateSight(player);
        Publish(player, state.Memory.Refresh(state, player, revealed, entered, changedObject));
    }

    /// <summary>Sight is a pure function of current observers, so recomputing from state is always correct. Returns the tiles that came into sight.</summary>
    private IReadOnlyList<MapPosition> UpdateSight(PlayerId player, Hero? moving = null, MapPosition at = default)
    {
        if (state.Options.FogMode != FogMode.ShroudWithRefog)
        {
            return [];
        }

        var observers = new List<(MapPosition, int)>();
        foreach (var hero in state.HeroesOf(player))
        {
            observers.Add((hero == moving ? at : hero.Position, hero.ScoutingRadius));
        }

        foreach (var flagged in state.Flaggables)
        {
            if (flagged.Owner == player)
            {
                observers.Add((SightCenter((MapObject)flagged), flagged.ScoutingRadius));
            }
        }

        var (entered, left) = state.Fog.UpdateSight(player, observers, state.Options.RefogMargin);
        if (entered.Count > 0 || left.Count > 0)
        {
            state.Memory.LeftSight(state, player, left);
            events.Publish(new SightChanged(player, entered, left));
        }

        return entered;
    }

    private void RefreshMemory(PlayerId player) => Publish(player, state.Memory.Refresh(state, player));

    private void Publish(PlayerId player, IReadOnlyList<MapObjectId> changed)
    {
        if (changed.Count > 0)
        {
            events.Publish(new KnownObjectsChanged(player, changed));
        }
    }
}
