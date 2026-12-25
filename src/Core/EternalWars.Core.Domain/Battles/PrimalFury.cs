using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Localisation;

namespace EternalWars.Core.Domain.Battles;

/// <summary>The warcries of Stronghold heroes (ADR-067), learned with the Warcry skill: Rally at Basic, Intimidate at Advanced, Terror at Expert.</summary>
public enum Warcry
{
    /// <summary>Own stacks get +1 morale for 3 rounds.</summary>
    Rally,

    /// <summary>Enemy stacks get −1 morale and −20 % initiative for 2 rounds.</summary>
    Intimidate,

    /// <summary>Each enemy creature stack loses its next action with 30 % chance.</summary>
    Terror,
}

/// <summary>
/// A morale and initiative change on every creature stack of a side for some rounds, from a warcry. It counts in the rounds after the one it
/// was used in: the morale and the order of a round are decided when the round starts.
/// </summary>
public sealed record BattleSideEffect(BattleSide Side, int Morale, int InitiativePercent, int UntilRound);

/// <summary>Primal Fury, the group of Stronghold and Bestiary (ADR-067, ADR-069, draft numbers): Blood Rage, Warcry and Interference.</summary>
public static class PrimalFury
{
    public const int RallyMorale = 1;

    public const int RallyRounds = 3;

    public const int IntimidateMorale = -1;

    public const int IntimidateInitiativePercent = -20;

    public const int IntimidateRounds = 2;

    public const int TerrorChancePercent = 30;

    /// <summary>A Warcry specialist's Terror never takes an action with more than this chance (proposal, ADR-114).</summary>
    public const int MaxTerrorChancePercent = 60;

    /// <summary>Blood Rage: the most Attack a stack gains from kills, +2 per level (Master 8).</summary>
    public static int BloodRageMaxAttack(SkillLevel level) => 2 * (int)level;

    /// <summary>The warcries a Warcry level offers.</summary>
    public static bool Knows(SkillLevel level, Warcry warcry) => (int)level >= LevelOf(warcry);

    /// <summary>The warcries <paramref name="hero"/> brings to battle (<see cref="WarcryLevel"/>), in their order.</summary>
    public static IReadOnlyList<Warcry> KnownBy(Hero hero) => [.. Enum.GetValues<Warcry>().Where(w => Knows(WarcryLevel(hero), w))];

    /// <summary>What a warcry does, as the spell book says it (ADR-067, ADR-493).</summary>
    public static string Describe(Warcry warcry) => warcry switch
    {
        Warcry.Rally => Texts.Line("warcry.rally", ("morale", RallyMorale), ("rounds", RallyRounds)),
        Warcry.Intimidate => Texts.Line("warcry.intimidate",
            ("morale", IntimidateMorale), ("initiative", IntimidateInitiativePercent), ("rounds", IntimidateRounds)),
        _ => Texts.Line("warcry.terror", ("chance", TerrorChancePercent)),
    };

    /// <summary>A warcry's level, 1 to 3: the Warcry skill level and the war lodge level it needs (ADR-067, ADR-071).</summary>
    public static int LevelOf(Warcry warcry) => warcry switch
    {
        Warcry.Rally => 1,
        Warcry.Intimidate => 2,
        _ => 3,
    };

    /// <summary>
    /// The warcry level a hero brings to battle: its Warcry skill, at most the war lodge level it learned at (<see cref="Hero.WarcriesLearned"/>;
    /// ADR-071, placeholder).
    /// </summary>
    public static SkillLevel WarcryLevel(Hero hero) =>
        (SkillLevel)Math.Min((int)hero.SkillLevelOf(BuiltInSkills.Warcry), hero.WarcriesLearned);

    /// <summary>Interference: Spell Power the enemy hero's spells lose, 2 per level. <see cref="BattleMagic"/> reads it.</summary>
    public static int SpellPowerPenalty(SkillLevel level) => 2 * Math.Min(3, (int)level);

    /// <summary>Interference: mana the enemy hero's spells cost more, 1 per level (ADR-072, MAG-9). <see cref="BattleMagic"/> reads it.</summary>
    public static int SpellCostPenalty(SkillLevel level) => Math.Min(3, (int)level);
}
