using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Events;

namespace EternalWars.Core.Domain.Events;

/// <summary>A hero's army changed (exchange, battle casualties, joining neutrals, editor). Carries all seven slots.</summary>
[SeenBy(Audience.Witnesses)]
public sealed record ArmyChanged(HeroId Hero, IReadOnlyList<CreatureStack?> Slots) : IEvent
{
    /// <summary>The event for <paramref name="hero"/>'s army as it is now: what a service publishes after it changed one.</summary>
    public static ArmyChanged Of(Hero hero)
    {
        ArgumentNullException.ThrowIfNull(hero);
        return new ArmyChanged(hero.Id, hero.Army.Slots.ToList());
    }
}

/// <summary>
/// A hero lost a battle (or fled from it) and left the map. <paramref name="Retreated"/>: it retreated or surrendered, and a roster hero now
/// waits in its player's taverns (ADR-081). It is gone from the state by now, so the event has its <paramref name="Name"/>, and the
/// <paramref name="Town"/> whose garrison it was in (ADR-112; null: it was on the map), whose <see cref="ObjectOwnerChanged"/> follows. Its
/// owner, and whoever saw the hero or the town, are told.
/// </summary>
[SeenBy(Audience.Special)]
public sealed record HeroDefeated(HeroId Hero, PlayerId Owner, string Name, bool Retreated, MapObjectId? Town) : IEvent;

/// <summary>A hero surrendered (ADR-081): its owner paid <paramref name="Gold"/> to <paramref name="To"/>; <c>BattleEnded</c> follows.</summary>
[SeenBy(Audience.Witnesses)]
public sealed record HeroSurrendered(HeroId Hero, PlayerId Owner, PlayerId To, int Gold) : IEvent;

/// <summary>Editor: primary stats or Tactics of a hero changed.</summary>
[SeenBy(Audience.Witnesses)]
public sealed record HeroStatsChanged(HeroId Hero, int Attack, int Defense, SkillLevel Tactics) : IEvent;

/// <summary>A stack was dismissed for good (ADR-296): from the hero <paramref name="Hero"/>'s army, or from the town <paramref name="Town"/>'s garrison.</summary>
[SeenBy(Audience.Witnesses)]
public sealed record StackDismissed(HeroId? Hero, MapObjectId? Town, int Slot, CreatureStack Stack) : IEvent;
