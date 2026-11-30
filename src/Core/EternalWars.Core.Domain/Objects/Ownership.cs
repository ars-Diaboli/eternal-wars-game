using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Events;

namespace EternalWars.Core.Domain.Objects;

/// <summary>
/// The one way a town, mine, map dwelling, resource provider or map garrison changes hands, in a game and in the editor alike: it takes the new
/// owner, then <see cref="ObjectOwnerChanged"/> tells everyone.
/// </summary>
internal static class Ownership
{
    /// <summary>
    /// Gives <paramref name="flagged"/> to <paramref name="owner"/> (null: neutral) and publishes <see cref="ObjectOwnerChanged"/>; nothing
    /// happens when it has that owner already. Whether it changed hands.
    /// </summary>
    internal static bool SetOwner(IFlaggable flagged, PlayerId? owner, IEventPublisher events)
    {
        var previous = flagged.Owner;
        if (previous == owner)
        {
            return false;
        }

        flagged.Owner = owner;
        Announce(flagged, previous, events);
        return true;
    }

    /// <summary>
    /// Publishes that <paramref name="flagged"/>, which has its owner already, had <paramref name="previous"/> before: an object made flagged in
    /// the place of another (a bought deposit's mine, ADR-070).
    /// </summary>
    internal static void Announce(IFlaggable flagged, PlayerId? previous, IEventPublisher events)
    {
        var mapObject = (MapObject)flagged;
        events.Publish(new ObjectOwnerChanged(mapObject.Id, mapObject.Kind, previous, flagged.Owner));
    }
}
