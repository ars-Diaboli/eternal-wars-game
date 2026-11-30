using EternalWars.Core.Domain.Magic.Parsing;

namespace EternalWars.Core.Domain.Magic;

/// <summary>
/// What one kind's battle effect holds besides what every kind shares (<see cref="SpellEffect.Options"/>): the words of a <c>battle</c> column that
/// only that kind takes. Each kind's record reads them from the words read so far (<see cref="SpellEffectReader"/>) and checks they go together;
/// the head of the kind names its reader (<see cref="SpellEffectHead.Options"/>). A kind with nothing of its own (Slay) has none.
/// </summary>
public abstract record SpellOptions;

/// <summary>
/// A damage spell's own words (ADR-123, ADR-151, ADR-177): <c>splash</c>, <c>chain</c>, <c>pierce</c>, <c>stun%</c>, <c>execute</c>, <c>debt%</c>,
/// <c>drain% N</c> and <c>drain-revive</c>, <c>rubble</c>, <c>spare-own-demons</c> and <c>own%</c> (<see cref="SpellEffect"/> has each by name).
/// </summary>
public sealed record DamageOptions(
    int SplashPercent = 0, int Chain = 0, bool Pierce = false, int StunPercent = 0, int ExecutePercent = 0, int DebtPercent = 0, int DrainPercent = 0,
    bool DrainRevives = false, bool Rubble = false, bool SparesOwnDemons = false, int OwnPercent = 100) : SpellOptions
{
    /// <summary>A lasting effect needs its rounds; a drain needs at least 1 % and a stack to aim at; <c>own%</c> runs from 0 to 100.</summary>
    internal static DamageOptions Read(SpellEffectReader r)
    {
        if (!r.Modifiers.IsEmpty && !r.HasRounds)
        {
            throw r.Refused("the effect of a damage spell needs its rounds");
        }

        if ((r.Said("drain%") || r.DrainRevives) && (r.Drain < 1 || r.Reach != SpellReach.Stack))
        {
            throw r.Refused(SpellEffectReader.DrainRule);
        }

        if (r.OwnPercent is < 0 or > 100)
        {
            throw r.Refused(SpellEffectReader.RangesRule);
        }

        return new(r.Splash, r.Chain, r.Pierce, r.Stun, r.Execute, r.Debt, r.Drain, r.DrainRevives, r.Rubble, r.SparesDemons, r.OwnPercent);
    }
}

/// <summary>Healing's own words (ADR-177): <c>cure</c> and <c>revive% N</c>, 0 to 100.</summary>
public sealed record HealOptions(bool Cures = false, int RevivePercent = 0) : SpellOptions
{
    internal static HealOptions Read(SpellEffectReader r) =>
        r.RevivePercent is < 0 or > 100 ? throw r.Refused(SpellEffectReader.RangesRule) : new(r.Cures, r.RevivePercent);
}

/// <summary>
/// What a buff and a curse share besides their changes (<see cref="SpellEffect.Modifiers"/>) and rounds: <c>turns N</c> instead of rounds
/// (ADR-150; null for rounds).
/// </summary>
public abstract record EnchantOptions(int? Turns) : SpellOptions
{
    /// <summary>A buff or curse changes something for some rounds, or for <c>turns N</c> (at least 1) instead of rounds, said once.</summary>
    private protected static void CheckLength(SpellEffectReader r)
    {
        if (!r.HasRounds || r.Modifiers.IsEmpty)
        {
            throw r.Refused("a buff or curse needs what it changes and its rounds");
        }

        if (r.Turns is { } turns && (turns < 1 || r.Rounds is not null || r.CountOf("turns", "rounds") > 1))
        {
            throw r.Refused(SpellEffectReader.TurnsRule);
        }
    }
}

/// <summary>A buff's own words besides its changes: Martyrdom's <c>martyr-defense N</c> (ADR-152) for the martyr, with <c>martyr% N</c> on one stack.</summary>
public sealed record BuffOptions(int? Turns = null, int MartyrDefense = 0) : EnchantOptions(Turns)
{
    internal static BuffOptions Read(SpellEffectReader r)
    {
        CheckLength(r);
        var martyr = r.Modifiers.MartyrPercent;
        if ((martyr != 0 || r.MartyrDefense != 0) && (r.Reach != SpellReach.Stack || r.Targets > 1 || martyr is < 1 or > 100 || r.MartyrDefense < 0))
        {
            throw r.Refused(SpellEffectReader.MartyrRule);
        }

        return new(r.Turns, r.MartyrDefense);
    }
}

/// <summary>
/// A curse's own words besides its changes (ADR-150, ADR-152, ADR-177): <c>controlled</c> and <c>frenzied</c> on one stack, <c>health N</c> (the
/// most total health a <c>controlled</c> spell takes, at least 1; 0 for none) and <c>split</c> beyond it, and <c>hit N</c> (at least 1).
/// </summary>
public sealed record CurseOptions(int? Turns = null, int HealthLimit = 0, bool Split = false) : EnchantOptions(Turns)
{
    internal static CurseOptions Read(SpellEffectReader r)
    {
        CheckLength(r);
        var controlled = r.Modifiers.Has(SpellStatus.Controlled);
        if (r.HealthLimit != 0 && (r.HealthLimit < 1 || !controlled))
        {
            throw r.Refused(SpellEffectReader.HealthRule);
        }

        if (r.Modifiers.Has(SpellStatus.Controlled | SpellStatus.Frenzied) && (r.Reach != SpellReach.Stack || r.Targets > 1))
        {
            throw r.Refused(SpellEffectReader.ControlRule);
        }

        if (r.Split && (!controlled || r.HealthLimit == 0))
        {
            throw r.Refused(SpellEffectReader.SplitRule);
        }

        if (r.Hit && r.Amount < 1)
        {
            throw r.Refused(SpellEffectReader.RangesRule);
        }

        return new(r.Turns, r.HealthLimit, r.Split);
    }
}

/// <summary>
/// A summon's own words (ADR-106, ADR-120, ADR-177): the creatures it calls by id (the first kind not yet summoned this battle), <c>rooted</c>
/// (they never move), <c>stays</c> (they join the army after a won battle) and <c>kinds N</c> (N of its kinds at once). Its head reads them
/// (<see cref="SpellEffectHeads"/>).
/// </summary>
public sealed record SummonOptions(IReadOnlyList<string> Creatures, bool Rooted = false, bool Stays = false, int Kinds = 1) : SpellOptions;

/// <summary>A revive's own words (ADR-123): <c>lasting</c> (the revived stay after the battle) and <c>fallen</c> (a stack destroyed in this battle too); its amount is at least 1.</summary>
public sealed record ReviveOptions(bool Lasting = false, bool Fallen = false) : SpellOptions
{
    internal static ReviveOptions Read(SpellEffectReader r) =>
        r.Amount < 1 ? throw r.Refused(SpellEffectReader.AmountRule) : new(r.Lasting, r.Fallen);
}

/// <summary>A dispel's own words (ADR-123, ADR-177): whose spells it takes off, <c>sap-power N</c> (not negative) and <c>refund% N</c> (0 to 100).</summary>
public sealed record DispelOptions(DispelScope Dispels = DispelScope.Any, int SapPower = 0, int RefundPercent = 0) : SpellOptions
{
    internal static DispelOptions Read(SpellEffectReader r) =>
        r.Refund is < 0 or > 100 || r.SapPower < 0 ? throw r.Refused(SpellEffectReader.RangesRule) : new(r.Dispels, r.SapPower, r.Refund);
}

/// <summary>A move's own words (ADR-151): how far (0 for anywhere on the field), <c>shadow</c>, and <c>again</c> or <c>again-attack</c>; nothing else but its range.</summary>
public sealed record MoveOptions(int Range = 0, bool Shadow = false, SpellTurnAgain Again = SpellTurnAgain.None) : SpellOptions
{
    internal static MoveOptions Read(SpellEffectReader r) =>
        r.Reach != SpellReach.Stack || !r.Modifiers.IsEmpty || r.HasRounds || r.Targets > 1 || r.Filter != SpellFilter.None || r.Walls > 0
            ? throw r.Refused("a move is 'move N|field [shadow] [again|again-attack]'")
            : new(r.MoveRange, r.Shadow, r.Again);
}

/// <summary>A copy's own words (ADR-152): <c>survives N</c>, so it takes 1 + N hits before it vanishes; nothing else but at least 1 round.</summary>
public sealed record CopyOptions(int Hits = 1) : SpellOptions
{
    internal static CopyOptions Read(SpellEffectReader r) =>
        r.Rounds is not > 0 || r.Turns is not null || r.Reach != SpellReach.Stack || r.Targets > 1 || !r.Modifiers.IsEmpty
        || r.Filter != SpellFilter.None || r.Walls > 0 || r.Survives < 0
            ? throw r.Refused("a copy is 'copy rounds N [survives N]', with at least 1 round")
            : new(1 + r.Survives);
}

/// <summary>Raise Dead's own word (ADR-152): how often it raises a destroyed stack during the battle. Its head reads it (<see cref="SpellEffectHeads"/>).</summary>
public sealed record RaiseOptions(SpellRises Rises = SpellRises.None) : SpellOptions;

/// <summary>A sacrifice's own word (ADR-152): the hero gains 1 mana per this much health lost. Its head reads it (<see cref="SpellEffectHeads"/>).</summary>
public sealed record SacrificeOptions(int HealthPerMana) : SpellOptions;
