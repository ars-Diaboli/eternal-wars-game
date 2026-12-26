using System.Globalization;

namespace EternalWars.Core.Domain.Heroes;

/// <summary>What a temporary hero status changes (ADR-068).</summary>
public enum HeroStatusKind
{
    /// <summary>Added to the hero's morale (<see cref="Hero.TotalMorale"/>); battles still keep −5…+5.</summary>
    Morale,

    /// <summary>Added to the hero's luck (<see cref="Hero.TotalLuck"/>).</summary>
    Luck,

    /// <summary>Flat movement points added to the daily allowance (<see cref="MovementAllowance"/>), e.g. the Stables for the rest of the week.</summary>
    Movement,

    /// <summary>The terrains whose bit is set in the value are native to the hero's army (Pathfinder's Call, Ashwalk; ADR-120).</summary>
    NativeTerrain,

    /// <summary>Changes nothing: the source (a spell) was used and waits until the status ends (Dimension Door once a day; ADR-120).</summary>
    Cast,

    /// <summary>Veil: the hero's army shows to other players only as amounts; the value is the spell's rank (II hides the artifacts, III the hero).</summary>
    Veil,

    /// <summary>Grave Whisper: the value is added, in percent, to the hero's Necromancy share in its next victory that raises undead.</summary>
    Necromancy,

    /// <summary>Fly permits crossing obstacles with enough movement to land (ADR-767).</summary>
    Flight,
}

/// <summary>When a temporary hero status ends (ADR-068).</summary>
public enum StatusExpiry
{
    /// <summary>When the hero's next battle ends, won, lost or fled.</summary>
    NextBattle,

    /// <summary>At the start of the owner's next turn.</summary>
    EndOfDay,

    /// <summary>When a new week starts.</summary>
    EndOfWeek,
}

/// <summary>
/// A temporary effect on a hero from a map object (Faerie Ring, Temple, Stables, Warrior's Tomb, ADR-068). <see cref="Source"/> is the
/// definition id of what gave it: a second status of the same source and kind replaces the first instead of adding to it (how
/// different sources stack is MAP-10).
/// </summary>
public sealed record HeroStatus(string Source, HeroStatusKind Kind, int Value, StatusExpiry Expires)
{
    public override string ToString() => string.Create(CultureInfo.InvariantCulture, $"{Source}:{Kind}{Value:+0;-0;0}/{Expires}");
}
