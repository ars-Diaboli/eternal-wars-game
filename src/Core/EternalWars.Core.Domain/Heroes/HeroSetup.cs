using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Common;

namespace EternalWars.Core.Domain.Heroes;

/// <summary>
/// What a map sets on a hero on top of its roster entry (ADR-467), for <see cref="Hero.Create"/>: each value left null keeps the roster's (or,
/// without a roster entry, a new hero's). Morale, luck, the placeholder mark, the biography and the portrait are the map's alone.
/// </summary>
public sealed record HeroSetup
{
    /// <summary>Nothing set: the roster entry as it is.</summary>
    public static HeroSetup None { get; } = new();

    public string? Name { get; init; }

    public int? Attack { get; init; }

    public int? Defense { get; init; }

    public int? SpellPower { get; init; }

    public int? Knowledge { get; init; }

    /// <summary>Replaces the roster's starting skills.</summary>
    public IReadOnlyDictionary<SkillId, SkillLevel>? Skills { get; init; }

    public int Morale { get; init; }

    public int Luck { get; init; }

    public IEnumerable<WarMachineSlot>? WarMachines { get; init; }

    /// <summary>The worn artifacts; with <see cref="Backpack"/>, replaces whatever the hero has.</summary>
    public IEnumerable<ArtifactId>? Artifacts { get; init; }

    public IEnumerable<ArtifactId>? Backpack { get; init; }

    /// <summary>The map's spell book (map format v29, ADR-120); null keeps the roster's.</summary>
    public bool? SpellBook { get; init; }

    /// <summary>Replaces the roster's spells.</summary>
    public IEnumerable<SpellId>? Spells { get; init; }

    /// <summary>A hero placeholder (ADR-133), filled at game start.</summary>
    public bool Placeholder { get; init; }

    public string? Biography { get; init; }

    /// <summary>The roster hero whose portrait it shows.</summary>
    public HeroTypeId? Portrait { get; init; }
}
