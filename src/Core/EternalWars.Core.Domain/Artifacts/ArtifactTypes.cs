using System.Globalization;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Map;

namespace EternalWars.Core.Domain.Artifacts;

/// <summary>Where an artifact is worn (the paper doll of ADR-061).</summary>
public enum ArtifactSlot
{
    Head,
    Neck,
    Cloak,
    Body,
    Weapon,
    Shield,
    Ring,
    Boots,
    Misc,
}

public static class ArtifactSlots
{
    /// <summary>The backpack holds this many unworn artifacts.</summary>
    public const int BackpackSize = 50;

    /// <summary>How many artifacts of a kind a hero wears: two rings, four miscellaneous (ADR-461), one of the rest.</summary>
    public static int Capacity(ArtifactSlot slot) => slot switch
    {
        ArtifactSlot.Ring => 2,
        ArtifactSlot.Misc => 4,
        _ => 1,
    };

    /// <summary>Slots with their capacity, in paper-doll order.</summary>
    public static IEnumerable<ArtifactSlot> All => Enum.GetValues<ArtifactSlot>();
}

/// <summary>How rare an artifact is, which decides what drops it (map pickups roll by tier).</summary>
public enum ArtifactTier
{
    // Keep existing serialized values and strength ordering (ADR-596).
    Treasure = -1,
    Minor,
    Major,

    /// <summary>One of each per game when rolled; named, with a story.</summary>
    Relic,
}

/// <summary>What an artifact does to its wearer. The value's unit depends on the kind.</summary>
public enum ArtifactEffectKind
{
    Attack,
    Defense,
    SpellPower,
    Knowledge,
    Morale,
    Luck,

    /// <summary>Percent of the daily movement points.</summary>
    Movement,

    /// <summary>Flat movement points.</summary>
    MovementFlat,

    /// <summary>Battlefield speed of every own stack.</summary>
    BattleSpeed,

    /// <summary>Percent more melee damage.</summary>
    MeleeDamage,

    /// <summary>Percent more ranged damage.</summary>
    RangedDamage,

    /// <summary>Percent less damage taken from everything.</summary>
    DamageTaken,

    /// <summary>Percent less damage taken from ranged attacks.</summary>
    RangedDamageTaken,

    /// <summary><c>Target</c> is a resource: a daily amount.</summary>
    Income,

    /// <summary><c>Target</c> is a terrain: the hero's army walks it as if native (no penalty).</summary>
    NativeTerrain,

    /// <summary>Percent of the non-native terrain penalty removed everywhere (adds to Pathfinding, at most all of it).</summary>
    TerrainPenalty,

    /// <summary><c>Target</c> is a skill id: levels added to it, up to its maximum.</summary>
    Skill,

    /// <summary>Levels added to every skill the hero has started.</summary>
    AllSkills,

    /// <summary>
    /// Levels added to the hero's best magic skill (the Crown of the Waning Eye, ADR-147): the "magic" skill of the school with the most learned
    /// levels, a tie going to the first school in the ring order from the hero's town; nothing while no school is started.
    /// </summary>
    BestMagicSkill,

    /// <summary>Tiles added to the hero's scouting radius (ADR-111).</summary>
    Sight,

    /// <summary>Mana the hero regains each day.</summary>
    ManaADay,

    /// <summary>Mana added to the hero's pool.</summary>
    ManaMax,

    /// <summary>Percent more health for every creature of the hero's army in battle (not war machines).</summary>
    CreatureHealth,

    /// <summary>Neither side may retreat or surrender in the hero's battles (value 1).</summary>
    NoRetreat,

    /// <summary>Percent points added to the hero's Necromancy share; nothing without the skill.</summary>
    Necromancy,

    /// <summary>Percent more weekly growth in every town of the hero's owner.</summary>
    Growth,

    /// <summary><c>Target</c> is a spell tag (<c>mind</c>, <c>poison</c>): the hero's army is immune to spells with it (value 1).</summary>
    Immune,

    /// <summary><c>Target</c> is a spell element: percent more damage and healing from the hero's spells of it, of any school.</summary>
    ElementPower,

    /// <summary>
    /// Every spell of every school from level <c>Target</c> to <see cref="ArtifactEffect.Value"/> is known while worn, for a hero with a spell book
    /// (<c>spells 1-2</c>).
    /// </summary>
    Spells,

    /// <summary>No spell above this level can be cast by either side in the hero's battles.</summary>
    NoSpellsAbove,

    /// <summary>The hero's mana is full at the start of each of its turns (value 1; the Wizard's Well, ADR-108).</summary>
    FullMana,

    /// <summary>The hero's army loses no morale for mixed factions (value 1; the Angelic Alliance, ADR-108).</summary>
    NoFactionPenalty,

    /// <summary>
    /// A spell scroll of the spell level <see cref="ArtifactEffect.Value"/> (ADR-136). <c>Target</c> is the spell written on it (none on the blank
    /// scroll of the table): while it is worn, a hero with a spell book can cast that spell at the rank its school's Mastery allows.
    /// </summary>
    Scroll,

    /// <summary>
    /// The Grail (value 1; ADR-126, ADR-140): dug up, never rolled, sold, sacrificed or traded at an object; a hero carrying it into one of its owner's
    /// towns builds that town's Grail building and gives the Grail up.
    /// </summary>
    Grail,
}

/// <param name="Kind">What changes.</param>
/// <param name="Value">By how much (see <see cref="ArtifactEffectKind"/>).</param>
/// <param name="Target">The resource, terrain or skill of the kinds that name one.</param>
public sealed record ArtifactEffect(ArtifactEffectKind Kind, int Value, string? Target = null)
{
    private static readonly Dictionary<string, ArtifactEffectKind> Words = new(StringComparer.OrdinalIgnoreCase)
    {
        ["attack"] = ArtifactEffectKind.Attack,
        ["defense"] = ArtifactEffectKind.Defense,
        ["spell-power"] = ArtifactEffectKind.SpellPower,
        ["knowledge"] = ArtifactEffectKind.Knowledge,
        ["morale"] = ArtifactEffectKind.Morale,
        ["luck"] = ArtifactEffectKind.Luck,
        ["movement"] = ArtifactEffectKind.Movement,
        ["movement-flat"] = ArtifactEffectKind.MovementFlat,
        ["battle-speed"] = ArtifactEffectKind.BattleSpeed,
        ["melee-damage"] = ArtifactEffectKind.MeleeDamage,
        ["ranged-damage"] = ArtifactEffectKind.RangedDamage,
        ["damage-taken"] = ArtifactEffectKind.DamageTaken,
        ["ranged-damage-taken"] = ArtifactEffectKind.RangedDamageTaken,
        ["income"] = ArtifactEffectKind.Income,
        ["native-terrain"] = ArtifactEffectKind.NativeTerrain,
        ["terrain-penalty"] = ArtifactEffectKind.TerrainPenalty,
        ["skill"] = ArtifactEffectKind.Skill,
        ["all-skills"] = ArtifactEffectKind.AllSkills,
        ["best-magic-skill"] = ArtifactEffectKind.BestMagicSkill,
        ["sight"] = ArtifactEffectKind.Sight,
        ["mana-a-day"] = ArtifactEffectKind.ManaADay,
        ["mana-max"] = ArtifactEffectKind.ManaMax,
        ["creature-health"] = ArtifactEffectKind.CreatureHealth,
        ["no-retreat"] = ArtifactEffectKind.NoRetreat,
        ["necromancy"] = ArtifactEffectKind.Necromancy,
        ["growth"] = ArtifactEffectKind.Growth,
        ["immune"] = ArtifactEffectKind.Immune,
        ["element-power"] = ArtifactEffectKind.ElementPower,
        ["spells"] = ArtifactEffectKind.Spells,
        ["no-spells-above"] = ArtifactEffectKind.NoSpellsAbove,
        ["full-mana"] = ArtifactEffectKind.FullMana,
        ["no-faction-penalty"] = ArtifactEffectKind.NoFactionPenalty,
        ["scroll"] = ArtifactEffectKind.Scroll,
        ["grail"] = ArtifactEffectKind.Grail,
    };

    /// <summary>The word of a kind in the table: <c>spell-power</c>.</summary>
    public static string WordOf(ArtifactEffectKind kind) => Words.First(w => w.Value == kind).Key;

    /// <summary>
    /// Parses <c>attack 2</c>, <c>income gold 100</c>, <c>native-terrain grass</c> (value 1), <c>skill machines.ballistics 1</c>,
    /// <c>all-skills 1</c>, <c>immune mind</c> (value 1), <c>element-power fire 25</c>, <c>spells 1-2</c> or <c>no-retreat</c> (value 1).
    /// Throws <see cref="FormatException"/> for anything else.
    /// </summary>
    public static ArtifactEffect Parse(string text)
    {
        var parts = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0 || !Words.TryGetValue(parts[0], out var kind))
        {
            throw new FormatException($"'{text}' does not start with an effect word ({string.Join(", ", Words.Keys)})");
        }

        return kind switch
        {
            ArtifactEffectKind.Income when parts is [_, var resource, var amount] && Enum.TryParse<ResourceType>(resource, true, out var r) && Int(amount) is { } n
                => new(kind, n, r.ToString().ToLowerInvariant()),
            ArtifactEffectKind.NativeTerrain when parts is [_, var terrain] && Enum.TryParse<TerrainType>(terrain.Replace("-", ""), true, out var t)
                => new(kind, 1, t.ToString()),
            ArtifactEffectKind.Skill when parts is [_, var skill, var levels] && BuiltInSkills.Contains(skill) && Int(levels) is { } n
                => new(kind, n, skill),
            ArtifactEffectKind.Immune when parts is [_, var tag]
                => new(kind, 1, tag.ToLowerInvariant()),
            ArtifactEffectKind.ElementPower when parts is [_, var element, var percent] && Enum.TryParse<Magic.SpellElement>(element, true, out var el)
                                                 && el <= Magic.SpellElement.Water && Int(percent) is { } n
                => new(kind, n, el.ToString().ToLowerInvariant()),
            ArtifactEffectKind.Spells when parts is [_, var range] && range.Split('-') is [var from, var to] && Int(from) is { } low && Int(to) is { } high
                                           && low >= 1 && low <= high && high <= Creatures.SpellLevels.Max
                => new(kind, high, low.ToString(CultureInfo.InvariantCulture)),
            ArtifactEffectKind.NoRetreat or ArtifactEffectKind.FullMana or ArtifactEffectKind.NoFactionPenalty or ArtifactEffectKind.Grail when parts is [_]
                => new(kind, 1),
            ArtifactEffectKind.Income or ArtifactEffectKind.NativeTerrain or ArtifactEffectKind.Skill or ArtifactEffectKind.Immune
                or ArtifactEffectKind.ElementPower or ArtifactEffectKind.Spells or ArtifactEffectKind.NoRetreat or ArtifactEffectKind.FullMana
                or ArtifactEffectKind.NoFactionPenalty or ArtifactEffectKind.Grail
                => throw new FormatException(
                    $"'{text}': {parts[0]} needs a resource/terrain/skill/tag/element (and for income, skill and element-power a number), spells a level range; no-retreat, full-mana, no-faction-penalty and grail nothing"),
            _ when parts is [_, var value] && Int(value) is { } n => new(kind, n),
            _ => throw new FormatException($"'{text}' is not '<effect> <number>'"),
        };

        static int? Int(string text) => int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) ? value : null;
    }

    public override string ToString() => Kind switch
    {
        ArtifactEffectKind.Income or ArtifactEffectKind.Skill or ArtifactEffectKind.ElementPower => $"{WordOf(Kind)} {Target} {Value.ToString(CultureInfo.InvariantCulture)}",
        ArtifactEffectKind.NativeTerrain or ArtifactEffectKind.Immune => $"{WordOf(Kind)} {Target}",
        ArtifactEffectKind.Spells => $"{WordOf(Kind)} {Target}-{Value.ToString(CultureInfo.InvariantCulture)}",
        ArtifactEffectKind.NoRetreat or ArtifactEffectKind.FullMana or ArtifactEffectKind.NoFactionPenalty or ArtifactEffectKind.Grail => WordOf(Kind),
        _ => $"{WordOf(Kind)} {Value.ToString(CultureInfo.InvariantCulture)}",
    };
}

/// <summary>
/// One artifact of the catalog (<c>data/artifacts.csv</c>). <c>Set</c> names the <see cref="ArtifactSetDefinition"/> it belongs to
/// (or null); <c>Notes</c> is free text: the story, and effects the game cannot apply yet. <c>Pieces</c> makes it an <b>assembled relic</b>
/// (ADR-100, ADR-108, ADR-121): joined from those artifacts, worn in the first piece's slot with the other pieces' slots blocked; its
/// <c>Effects</c> are what it adds to its pieces' effects.
/// </summary>
public sealed record ArtifactDefinition(
    Common.ArtifactId Id, string Name, ArtifactSlot Slot, ArtifactTier Tier, string? Set, IReadOnlyList<ArtifactEffect> Effects, string Notes = "",
    IReadOnlyList<Common.ArtifactId>? Pieces = null)
{
    /// <summary>The artifacts it is joined from; empty for an ordinary artifact.</summary>
    public IReadOnlyList<Common.ArtifactId> Pieces { get; init; } = Pieces ?? [];

    /// <summary>Whether it is an assembled relic (never dropped, only joined from its pieces).</summary>
    public bool IsAssembled => Pieces.Count > 0;

    /// <summary>The spell level of a spell scroll (its <c>scroll &lt;level&gt;</c> effect, ADR-136); null for any other artifact.</summary>
    public int? ScrollLevel => Effects.FirstOrDefault(e => e.Kind == ArtifactEffectKind.Scroll)?.Value;

    /// <summary>Whether it is a spell scroll, blank or written.</summary>
    public bool IsScroll => ScrollLevel is not null;

    /// <summary>Whether it is the Grail (its <c>grail</c> effect, ADR-140): never rolled, sold, sacrificed or traded at an object.</summary>
    public bool IsGrail => Effects.Any(e => e.Kind == ArtifactEffectKind.Grail);

    /// <summary>The spell written on a scroll (<c>spell-scroll-1:light.bless</c>, ADR-136); null for a blank scroll and any other artifact.</summary>
    public Common.SpellId? Spell { get; init; }
}

/// <summary>Worn together, the pieces of a set add <see cref="Bonus"/> to the individual effects.</summary>
public sealed record ArtifactSetDefinition(string Id, string Name, IReadOnlyList<ArtifactEffect> Bonus, string Notes = "");
