using EternalWars.Core.Domain.Artifacts;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Events;

namespace EternalWars.Core.Domain.Events;

/// <summary>Where a gained artifact came from.</summary>
public enum ArtifactSource
{
    /// <summary>Taken from the map.</summary>
    Pickup,

    /// <summary>Looted from a defeated hero.</summary>
    Loot,

    /// <summary>Found in a treasure chest or a loot site (ADR-068), or a sphinx's reward.</summary>
    Found,

    /// <summary>Bought from an artifact merchant (ADR-079).</summary>
    Bought,

    /// <summary>Given by a map event (ADR-115).</summary>
    MapEvent,
}

/// <summary>A hero put an artifact on (from its backpack) into <paramref name="Slot"/> (ADR-061).</summary>
[SeenBy(Audience.Witnesses)]
public sealed record ArtifactEquipped(HeroId Hero, Common.ArtifactId Artifact, ArtifactSlot Slot) : IEvent;

/// <summary>A hero took an artifact off; it is in the backpack.</summary>
[SeenBy(Audience.Witnesses)]
public sealed record ArtifactUnequipped(HeroId Hero, Common.ArtifactId Artifact) : IEvent;

/// <summary>An artifact went from one own hero's backpack or body to another's backpack (exchange).</summary>
[SeenBy(Audience.Witnesses)]
public sealed record ArtifactGiven(HeroId From, HeroId To, Common.ArtifactId Artifact) : IEvent;

/// <summary>An artifact joined a hero's backpack.</summary>
[SeenBy(Audience.Witnesses)]
public sealed record ArtifactGained(HeroId Hero, Common.ArtifactId Artifact, ArtifactSource Source) : IEvent;

/// <summary>
/// An artifact left a hero and is gone: loot that did not fit in the winner's backpack, or one sacrificed at an altar, taken by a map event or
/// built into the Grail's building.
/// </summary>
[SeenBy(Audience.Witnesses)]
public sealed record ArtifactLost(HeroId Hero, Common.ArtifactId Artifact) : IEvent;

/// <summary>A hero stepped on an artifact it has no room for; the artifact stays where it is.</summary>
[SeenBy(Audience.Witnesses)]
public sealed record ArtifactBackpackFull(HeroId Hero, Common.ArtifactId Artifact) : IEvent;

/// <summary>
/// What a hero wears and carries changed, however it changed: the one event every view of a hero's artifacts refreshes on. It comes once for each
/// hero changed, after the events that say how (<see cref="ArtifactGained"/>, <see cref="ArtifactEquipped"/>, <see cref="ArtifactUnequipped"/>,
/// <see cref="ArtifactGiven"/>, <see cref="ArtifactLost"/>, <see cref="RelicAssembled"/>, <see cref="RelicTakenApart"/>, an exchange's revert, a
/// carried hero's artifacts, the editor). Nothing changed, nothing published: a full backpack's <see cref="ArtifactBackpackFull"/> comes alone.
/// </summary>
[SeenBy(Audience.Witnesses)]
public sealed record HeroArtifactsChanged(HeroId Hero) : IEvent;

/// <summary>A hero now wears every piece of an assembled relic and may join them (ADR-121): the hero screen asks.</summary>
[SeenBy(Audience.Witnesses)]
public sealed record RelicReady(HeroId Hero, Common.ArtifactId Relic) : IEvent;

/// <summary>A hero joined the pieces it wore into an assembled relic, worn in the first piece's slot (ADR-121).</summary>
[SeenBy(Audience.Witnesses)]
public sealed record RelicAssembled(HeroId Hero, Common.ArtifactId Relic, IReadOnlyList<Common.ArtifactId> Pieces) : IEvent;

/// <summary>A hero took an assembled relic apart: the pieces are worn again (<paramref name="Worn"/>) or in the backpack (ADR-121).</summary>
[SeenBy(Audience.Witnesses)]
public sealed record RelicTakenApart(HeroId Hero, Common.ArtifactId Relic, IReadOnlyList<Common.ArtifactId> Pieces, bool Worn) : IEvent;
