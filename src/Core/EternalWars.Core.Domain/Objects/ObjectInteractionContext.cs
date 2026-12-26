using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Decisions;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Visibility;
using EternalWars.Core.Events;

namespace EternalWars.Core.Domain.Objects;

/// <summary>
/// What the map object services share: the state, the publisher, the economy, the fog, the decision steps (<see cref="DecisionSteps"/>) and the
/// small steps every object rule uses (collecting a limited reward, finding the hero at an object's entrance).
/// </summary>
public sealed class ObjectInteractionContext
{
    internal ObjectInteractionContext(GameState state, IEventPublisher events, EconomyService economy, IFogRevealer fog)
    {
        State = state;
        Events = events;
        Economy = economy;
        Fog = fog;
        Steps = new DecisionSteps(state, events);
    }

    internal GameState State { get; }

    internal IEventPublisher Events { get; }

    internal EconomyService Economy { get; }

    internal IFogRevealer Fog { get; }

    /// <summary>Asking, taking and resolving a decision, and removing an object from the map, in their fixed order (ADR-215).</summary>
    internal DecisionSteps Steps { get; }

    /// <summary>
    /// The hero's object shows its owner the area within <paramref name="radius"/> of <paramref name="center"/> for good (an observatory, a Magi
    /// window's eye, the Crypt, a cartographer's map; ADR-068, ADR-214): revealed, then <see cref="SurroundingsRevealed"/> published.
    /// </summary>
    internal void RevealSurroundings(Hero hero, MapObjectId mapObject, MapPosition center, int radius, bool wholeLevel = false)
    {
        Fog.RevealArea(hero.Owner, center, radius, wholeLevel);
        Events.Publish(new SurroundingsRevealed(hero.Id, mapObject, hero.Owner, center, radius));
    }

    /// <summary>
    /// Takes the reward of an object with a limited <see cref="VisitScope"/> for the hero (ADR-068): false when the hero may not collect now,
    /// else the visit is recorded and <see cref="MapObjectCollected"/> published, before the caller hands out the reward.
    /// </summary>
    internal bool TryCollect(Hero hero, MapObject mapObject)
    {
        if (!mapObject.CanCollect(hero.Id, State.Date))
        {
            return false;
        }

        mapObject.Visits.Record(hero.Id, State.Date);
        Events.Publish(new MapObjectCollected(hero.Id, mapObject.Id));
        return true;
    }

    /// <summary>The hero collects the object and its player gets the resources: <see cref="ResourcesFound"/>.</summary>
    internal void GiveResources(Hero hero, MapObject provider, ResourceSet resources)
    {
        TryCollect(hero, provider);
        Economy.Grant(hero.Owner, resources);
        Events.Publish(new ResourcesFound(hero.Id, provider.Id, resources));
    }

    /// <summary>The player's hero standing on the entrance of an object of type <typeparamref name="T"/>, with nothing pending.</summary>
    internal Hero HeroAt<T>(PlayerId player, MapObjectId id, out T mapObject)
        where T : MapObject
    {
        mapObject = State.FindObject(id) as T ?? throw new CommandRefusedException(KeyedLine.Of("refusal.not-a", ("object", id), ("kind", typeof(T).Name)));
        CommandGuard.NothingPending(State);

        var hero = State.HeroAt(mapObject.VisitPosition);
        return hero is not null && hero.Owner == player ? hero : throw new CommandRefusedException(KeyedLine.Of("refusal.hero-not-at",
            ("object", mapObject.Definition.Name)));
    }
}
