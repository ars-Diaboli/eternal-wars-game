using System.Globalization;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Economy;

namespace EternalWars.Core.Domain.Creatures;

/// <summary>Battlefield footprint of a creature stack (ADR-005): the value is the side length in cells.</summary>
public enum CreatureSize
{
    Small = 2,
    Medium = 3,
    Large = 4,
}

public static class CreatureSizeExtensions
{
    /// <summary>Side length of the square footprint in battlefield cells.</summary>
    public static int Cells(this CreatureSize size) => (int)size;

    /// <summary>Ranged cover a stack of this size gives when it stands in the line of fire (ADR-035).</summary>
    public static int CoverEighths(this CreatureSize size) => size == CreatureSize.Large ? 2 : 1;
}

/// <summary>
/// Special rules a creature can have, HoMM4-style; at most <see cref="CreatureDefinition.MaxCapabilities"/> per
/// creature (ADR-042). Capabilities key off creature properties only, never off town or group identity (ADR-029).
/// <see cref="CreatureCapability.Value"/> and <see cref="CreatureCapability.Parameter"/> parameterise some of them.
/// </summary>
public enum CapabilityKind
{
    /// <summary>Moves to any free spot within its speed, ignoring units and obstacles on the way.</summary>
    Flying,

    /// <summary>Strikes twice per melee attack (the second strike after the retaliation).</summary>
    DoubleStrike,

    /// <summary>Shoots twice per ranged attack (the second shot after a ranged retaliation); one shot of ammunition each.</summary>
    ShootsTwice,

    /// <summary>Its attacks, melee or ranged, provoke no retaliation.</summary>
    NoEnemyRetaliation,

    /// <summary>Retaliates against every attack, not just the first one each round.</summary>
    UnlimitedRetaliation,

    /// <summary>Retaliates before the attacker strikes (normal order if the attacker has it too).</summary>
    FirstStrike,

    /// <summary>Shooter that shoots back when shot at, if it could shoot the attacker right now.</summary>
    RangedRetaliation,

    /// <summary>Shooter that deals only 50 % damage in melee (shooters without it fight at full strength).</summary>
    MeleePenalty,

    /// <summary>Melee attack also hits every unit (friend or foe) in the target-sized area behind the target.</summary>
    Breath,

    /// <summary>Melee attack also hits up to two other enemies adjacent to both attacker and target.</summary>
    Cleave,

    /// <summary>Melee attack also hits every other enemy adjacent to the attacker.</summary>
    MultiHead,

    /// <summary>+Value % damage for every other friendly unit already engaging the target (engagement hook).</summary>
    PackHunter,

    /// <summary>+Value % damage for every time the target was already hit this round (hit-history hook).</summary>
    Relentless,

    /// <summary>
    /// Unaffected by spells carrying the tag in <see cref="CreatureCapability.Parameter"/> (<see cref="SpellTags"/>).
    /// Data and query only until magic exists (Phase 5).
    /// </summary>
    SpellImmunity,

    /// <summary>
    /// Unaffected by spells of level <see cref="CreatureCapability.Value"/> and below; a spell upgraded twice counts as
    /// one level higher (<see cref="CreatureDefinition.ResistsSpell"/>). Data and query only until magic exists (Phase 5).
    /// </summary>
    SpellResistance,

    /// <summary>
    /// Can cast the spell <see cref="CreatureCapability.Parameter"/> <see cref="CreatureCapability.Value"/> times per
    /// battle. Data and casts-left bookkeeping only until magic exists (Phase 5).
    /// </summary>
    Caster,

    /// <summary>Teleports: moves like <see cref="Flying"/> (to any free spot within its speed, ignoring what lies between; ADR-070, CMB-4).</summary>
    Teleporting,

    /// <summary>
    /// Each of its attacks (melee or a shot, not a retaliation) takes <see cref="CreatureCapability.Value"/> mana from the enemy hero, which its own
    /// hero gains when it has a spell book (the Familiars, ADR-177).
    /// </summary>
    ManaThief,

    /// <summary>
    /// While the stack lives, its hero regains <see cref="CreatureCapability.Value"/> % of the mana the enemy hero spends on spells, when it has a
    /// spell book; several such stacks do not add up (the best counts; the Familiars, ADR-515).
    /// </summary>
    MagicChannel,

    /// <summary>
    /// Each of its melee attacks (not a retaliation) blinds the target it hits with a <see cref="CreatureCapability.Value"/> % chance: Blind at
    /// rank I with no Spell Power, unless the target is unaffected by Blind (the Unicorns, ADR-515).
    /// </summary>
    BlindOnHit,
}

/// <param name="Kind">The rule.</param>
/// <param name="Value">Percentage (pack hunter, relentless), highest resisted spell level (spell resistance) or casts per battle (caster).</param>
/// <param name="Parameter">Spell tag (spell immunity) or spell id (caster).</param>
public sealed record CreatureCapability(CapabilityKind Kind, int Value = 0, string? Parameter = null)
{
    /// <summary>Throws <see cref="FormatException"/> when the kind's value or parameter is missing.</summary>
    public void Validate(Common.CreatureId creature)
    {
        var problem = Kind switch
        {
            CapabilityKind.PackHunter or CapabilityKind.Relentless when Value <= 0 => "needs a positive percentage",
            CapabilityKind.ManaThief when Value <= 0 => "needs the mana it takes, at least 1",
            CapabilityKind.MagicChannel or CapabilityKind.BlindOnHit when Value is < 1 or > 100 => "needs a percentage from 1 to 100",
            CapabilityKind.SpellImmunity when string.IsNullOrWhiteSpace(Parameter) => "needs a spell tag",
            CapabilityKind.SpellResistance when Value is < 1 or >= SpellLevels.Max => $"needs a spell level from 1 to {SpellLevels.Max - 1}",
            CapabilityKind.Caster when string.IsNullOrWhiteSpace(Parameter) || Value < 1 => "needs a spell id and at least one cast",
            _ => null,
        };
        if (problem is not null)
        {
            throw new FormatException($"Creature '{creature}': {Kind} {problem}.");
        }
    }
}

/// <summary>
/// Well-known spell tags for <see cref="CapabilityKind.SpellImmunity"/>. Free-form strings: the magic system
/// (Phase 5) tags its spells with them and may add schools.
/// </summary>
public static class SpellTags
{
    /// <summary>Every spell.</summary>
    public const string All = "all";

    /// <summary>Mind control: fear, charm, berserk, …</summary>
    public const string Mind = "mind";

    public const string Fire = "fire";

    /// <summary>Hostile spells that weaken a stack.</summary>
    public const string Curse = "curse";
}

/// <summary>Spell levels and ranks (ADR-047): four levels, and every spell has three ranks (learned, then upgraded twice).</summary>
public static class SpellLevels
{
    public const int Max = 4;

    public const int MaxRank = 3;

    /// <summary>Level a spell counts as against resistance: a spell upgraded twice (rank 3) counts as the next level.</summary>
    public static int Effective(int level, int rank) => rank >= MaxRank ? level + 1 : level;
}

/// <summary>Well-known creature tags (free-form strings so content and mods can add more).</summary>
public static class CreatureTags
{
    public const string Human = "human";
    public const string Holy = "holy";
    public const string Demon = "demon";
    public const string Beast = "beast";
    public const string Mounted = "mounted";
    public const string Dragon = "dragon";
    public const string Undead = "undead";
    public const string Construct = "construct";
    public const string Elemental = "elemental";
    public const string Elf = "elf";
    public const string Fey = "fey";
    public const string Orc = "orc";
    public const string Giant = "giant";
    public const string Reptile = "reptile";
}

/// <summary>
/// A town line's category (ADR-135): each playable town splits its eight tier 1–4 lines into class A and class B; an upgrade has its base's
/// category. Tier 5, Conflux, Dragon Utopia and neutrals have none. Necromancy and the Undead Transformer map a creature to the undead line of
/// the same category.
/// </summary>
public enum CreatureCategory
{
    None,
    A,
    B,
}

/// <summary>
/// Data definition of a creature type (one per base and per upgraded form). Two speeds on purpose:
/// <see cref="Speed"/> is battlefield cells per turn, <see cref="MapSpeed"/> is the HoMM3-scale value the
/// adventure-map movement table uses (ADR-037).
/// </summary>
public sealed record CreatureDefinition(Common.CreatureId Id, string Name, int Tier, CreatureSize Size)
{
    public const int MinTier = 1;
    public const int MaxTier = 5;

    /// <summary>HoMM4-style limit on special rules per creature (ADR-042).</summary>
    public const int MaxCapabilities = 5;

    /// <summary>Town the creature belongs to (<c>TownIds</c>); null for neutrals.</summary>
    public Common.TownTypeId? Town { get; init; }

    /// <summary>Id of the upgraded form; null when the creature has no upgrade (or is the upgrade).</summary>
    public Common.CreatureId? UpgradesTo { get; init; }

    /// <summary>The line's class A or B (ADR-135); <see cref="CreatureCategory.None"/> for uncategorised creatures.</summary>
    public CreatureCategory Category { get; init; }

    public int Attack { get; init; }

    public int Defense { get; init; }

    public int MinDamage { get; init; }

    public int MaxDamage { get; init; }

    /// <summary>Hit points of one creature.</summary>
    public int Health { get; init; }

    /// <summary>Battlefield movement in cells per turn.</summary>
    public int Speed { get; init; }

    /// <summary>Adventure-map speed on the HoMM3 scale (≤3 … ≥11), used by <c>MovementAllowance</c>.</summary>
    public int MapSpeed { get; init; }

    /// <summary>Turn order within a battle round (ADR-009).</summary>
    public int Initiative { get; init; }

    /// <summary>Ammunition per battle; greater than zero makes the creature a shooter.</summary>
    public int Shots { get; init; }

    /// <summary>Base morale, −5…+5; the hero's is added in battle (ADR-053).</summary>
    public int Morale { get; init; }

    /// <summary>Base luck, −5…+5; the hero's is added in battle (ADR-053).</summary>
    public int Luck { get; init; }

    /// <summary>The whole creatures a dwelling adds every week; <see cref="HalfGrowth"/> adds one more every other week (ADR-509).</summary>
    public int WeeklyGrowth { get; init; }

    /// <summary>A growth of a half more than <see cref="WeeklyGrowth"/> (2.5): one more creature in the even weeks of the game (ADR-509).</summary>
    public bool HalfGrowth { get; init; }

    /// <summary>Whether a dwelling of the creature grows at all.</summary>
    public bool Grows => WeeklyGrowth > 0 || HalfGrowth;

    /// <summary>The growth a week on average: <see cref="WeeklyGrowth"/>, plus 0.5 with <see cref="HalfGrowth"/>.</summary>
    public double AverageGrowth => WeeklyGrowth + (HalfGrowth ? 0.5 : 0);

    /// <summary>The growth as the table and the screens write it: "18", "2.5".</summary>
    public string GrowthText => HalfGrowth ? string.Create(CultureInfo.InvariantCulture, $"{WeeklyGrowth}.5") : WeeklyGrowth.ToString(CultureInfo.InvariantCulture);

    /// <summary>
    /// The creatures a dwelling adds in the week of <paramref name="date"/> (and opens with in it): <see cref="WeeklyGrowth"/>, one more in the
    /// game's even weeks with <see cref="HalfGrowth"/>, so the weeks add up to the average (ADR-509).
    /// </summary>
    public int GrowthIn(GameDate date) => WeeklyGrowth + (HalfGrowth && date.AbsoluteWeek % 2 == 0 ? 1 : 0);

    public ResourceSet Cost { get; init; }

    public IReadOnlyList<string> Tags { get; init; } = [];

    public IReadOnlyList<CreatureCapability> Capabilities
    {
        get => _capabilities;
        init
        {
            _capabilities = value;
            _capabilityKinds = KindsOf(value);
        }
    }

    private readonly IReadOnlyList<CreatureCapability> _capabilities = [];

    /// <summary>
    /// One bit per <see cref="CapabilityKind"/> in <see cref="Capabilities"/>, set with them, so <see cref="Has"/> asks no list (it sits under every
    /// reach key, damage estimate and spell aim). A <c>with</c> copy that gives new capabilities sets new bits; a value worked out from the
    /// capabilities alone, it never makes two records with the same capabilities differ.
    /// </summary>
    private readonly ulong _capabilityKinds;

    public bool IsRanged => Shots > 0;

    public bool IsFlying => Has(CapabilityKind.Flying);

    public bool IsTeleporting => Has(CapabilityKind.Teleporting);

    /// <summary>Flyers and teleporters reach any free spot within their speed, whatever stands between (ADR-070).</summary>
    public bool MovesFreely => IsFlying || IsTeleporting;

    public bool Has(CapabilityKind kind) => IsKnownKind(kind) ? (_capabilityKinds & (1UL << (int)kind)) != 0 : First(kind) is not null;

    public int CapabilityValue(CapabilityKind kind) => Has(kind) ? First(kind)!.Value : 0;

    /// <summary>Hook for magic: whether a spell with these tags leaves the creature unaffected.</summary>
    public bool IsImmuneTo(IEnumerable<string> spellTags)
    {
        if (!Has(CapabilityKind.SpellImmunity))
        {
            return false;
        }

        if (IsImmuneToTag(SpellTags.All))
        {
            return true;
        }

        foreach (var tag in spellTags)
        {
            if (IsImmuneToTag(tag))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Whether a <see cref="CapabilityKind.SpellImmunity"/> names the tag (ordinal).</summary>
    private bool IsImmuneToTag(string tag)
    {
        var capabilities = _capabilities;
        for (var i = 0; i < capabilities.Count; i++)
        {
            if (capabilities[i].Kind == CapabilityKind.SpellImmunity && string.Equals(capabilities[i].Parameter, tag, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The first capability of the kind, or null.</summary>
    private CreatureCapability? First(CapabilityKind kind)
    {
        var capabilities = _capabilities;
        for (var i = 0; i < capabilities.Count; i++)
        {
            if (capabilities[i].Kind == kind)
            {
                return capabilities[i];
            }
        }

        return null;
    }

    /// <summary>Whether the kind has a bit in <see cref="_capabilityKinds"/> (an undefined number read from a file does not).</summary>
    private static bool IsKnownKind(CapabilityKind kind) => (uint)kind < 64;

    private static ulong KindsOf(IReadOnlyList<CreatureCapability>? capabilities)
    {
        var kinds = 0UL;
        for (var i = 0; i < (capabilities?.Count ?? 0); i++)
        {
            if (IsKnownKind(capabilities![i].Kind))
            {
                kinds |= 1UL << (int)capabilities[i].Kind;
            }
        }

        return kinds;
    }

    /// <summary>
    /// Hook for magic: whether <see cref="CapabilityKind.SpellResistance"/> stops a spell of this level and rank
    /// (1 learned … 3 upgraded twice); a twice-upgraded spell counts as the next level (<see cref="SpellLevels.Effective"/>).
    /// </summary>
    public bool ResistsSpell(int level, int rank) => SpellLevels.Effective(level, rank) <= CapabilityValue(CapabilityKind.SpellResistance);

    /// <summary>Spells the creature can cast, with casts per battle (hook for magic).</summary>
    public IReadOnlyDictionary<string, int> SpellCasts =>
        Capabilities.Where(c => c.Kind == CapabilityKind.Caster).ToDictionary(c => c.Parameter!, c => c.Value, StringComparer.Ordinal);

    public bool HasTag(string tag)
    {
        var tags = Tags;
        for (var i = 0; i < tags.Count; i++)
        {
            if (string.Equals(tags[i], tag, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private readonly int _fightValue;

    /// <summary>
    /// How dangerous one creature is in battle (ADR-187): the <c>fight_value</c> column, read wherever a creature's or a stack's strength
    /// is weighed (the battle AI, neutral dispositions, guard and army strength). A creature without one (0) gets
    /// <see cref="DerivedFightValue"/>.
    /// </summary>
    public int FightValue
    {
        get => _fightValue > 0 ? _fightValue : DerivedFightValue;
        init => _fightValue = value;
    }

    /// <summary>Whether <see cref="FightValue"/> comes from the data rather than <see cref="DerivedFightValue"/>.</summary>
    public bool HasOwnFightValue => _fightValue > 0;

    /// <summary>
    /// The fallback Fight Value from the stats (the placeholders in the table came from it):
    /// health × average damage × (20 + Attack + Defense) / 40, ×1.5 for shooters, ×1.2 for flyers and teleporters.
    /// </summary>
    public int DerivedFightValue
    {
        get
        {
            var value = (long)Health * (MinDamage + MaxDamage) * (20 + Attack + Defense) / 80;
            if (IsRanged)
            {
                value = value * 3 / 2;
            }

            if (MovesFreely)
            {
                value = value * 6 / 5;
            }

            return (int)Math.Max(1, value);
        }
    }

    /// <summary>Throws <see cref="FormatException"/> for values the rules cannot work with.</summary>
    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(Id.Value))
        {
            throw new FormatException("Creature definition needs an id.");
        }

        if (Tier is < MinTier or > MaxTier)
        {
            throw new FormatException($"Creature '{Id}' has tier {Tier}; tiers are {MinTier}–{MaxTier}.");
        }

        if (!Enum.IsDefined(Size))
        {
            throw new FormatException($"Creature '{Id}' has an unknown size {Size}.");
        }

        if (!Enum.IsDefined(Category))
        {
            throw new FormatException($"Creature '{Id}' has an unknown category {Category}.");
        }

        if (Health < 1 || MinDamage < 1 || MaxDamage < MinDamage || Speed < 1 || MapSpeed < 1 || Initiative < 1)
        {
            throw new FormatException($"Creature '{Id}' needs health, damage (min ≤ max), speeds and initiative of at least 1.");
        }

        if (Attack < 0 || Defense < 0 || Shots < 0 || _fightValue < 0)
        {
            throw new FormatException($"Creature '{Id}' has negative attack, defense, shots or fight value.");
        }

        if (Math.Abs(Morale) > Battles.MoraleAndLuck.Limit || Math.Abs(Luck) > Battles.MoraleAndLuck.Limit)
        {
            throw new FormatException($"Creature '{Id}' has morale or luck outside ±{Battles.MoraleAndLuck.Limit}.");
        }

        if (Capabilities.Count > MaxCapabilities)
        {
            throw new FormatException($"Creature '{Id}' has {Capabilities.Count} capabilities; at most {MaxCapabilities} are allowed.");
        }

        foreach (var capability in Capabilities)
        {
            capability.Validate(Id);
        }

        if (Capabilities.GroupBy(c => (c.Kind, c.Parameter)).Any(g => g.Count() > 1))
        {
            throw new FormatException($"Creature '{Id}' lists a capability twice.");
        }

        if (!IsRanged && Capabilities.Any(c => c.Kind is CapabilityKind.ShootsTwice or CapabilityKind.RangedRetaliation or CapabilityKind.MeleePenalty))
        {
            throw new FormatException($"Creature '{Id}' has a shooter capability but no shots.");
        }
    }
}
