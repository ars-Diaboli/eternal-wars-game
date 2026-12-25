using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Localisation;

namespace EternalWars.Core.Domain.Magic;

/// <summary>What a spell is for, as the spell book's tabs sort it (ADR-493).</summary>
public enum SpellCategory
{
    /// <summary>Cast on the adventure map.</summary>
    WorldMap,

    /// <summary>Hurts or kills enemy stacks: damage, a slaying, a zone that burns.</summary>
    Offensive,

    /// <summary>Helps own stacks: a buff, healing, reviving, moving, lifting the enemy's spells off them, mana from a sacrifice.</summary>
    Buff,

    /// <summary>Hampers enemy stacks: a curse, lifting their spells, a zone that only blocks or darkens.</summary>
    Debuff,

    /// <summary>Brings creatures to the field: a summon, a copy, the raised dead.</summary>
    Summoning,
}

/// <summary>The spell book's categories (ADR-493): a spell's, read from its battle effect; a warcry's.</summary>
public static class SpellCategories
{
    /// <summary>The categories in the book's order, with their tab titles.</summary>
    public static IReadOnlyList<(SpellCategory Category, string Title)> All =>
    [
        (SpellCategory.WorldMap, Texts.Line("book.category.world-map")),
        (SpellCategory.Offensive, Texts.Line("book.category.offensive")),
        (SpellCategory.Buff, Texts.Line("book.category.buffs")),
        (SpellCategory.Debuff, Texts.Line("book.category.debuffs")),
        (SpellCategory.Summoning, Texts.Line("book.category.summoning")),
    ];

    /// <summary>The tab title of <paramref name="category"/>.</summary>
    public static string Title(SpellCategory category) => All.First(c => c.Category == category).Title;

    /// <summary>
    /// The category of <paramref name="spell"/>: an adventure spell is the world map's; a battle spell's comes from the kind of its rank I effect
    /// (a spell whose battle effect is not built yet counts as a buff).
    /// </summary>
    public static SpellCategory Of(SpellDefinition spell) => spell.IsAdventure ? SpellCategory.WorldMap : spell.Effect is { } effect ? Of(effect) : SpellCategory.Buff;

    /// <summary>The category of a battle effect.</summary>
    public static SpellCategory Of(SpellEffect effect) => effect.Kind switch
    {
        SpellEffectKind.Damage or SpellEffectKind.Slay => SpellCategory.Offensive,
        SpellEffectKind.Zone => effect.Zone is { } zone && zone.Enter + zone.Start + zone.Leave + zone.Beside > 0 ? SpellCategory.Offensive : SpellCategory.Debuff,
        SpellEffectKind.Curse => SpellCategory.Debuff,
        SpellEffectKind.Dispel => effect.Dispels == DispelScope.Own ? SpellCategory.Buff : SpellCategory.Debuff,
        SpellEffectKind.Summon or SpellEffectKind.Copy or SpellEffectKind.Raise => SpellCategory.Summoning,
        _ => SpellCategory.Buff, // buff, heal, revive, move, sacrifice
    };

    /// <summary>A warcry's category: Rally lifts the own side; Intimidate and Terror hamper the enemy.</summary>
    public static SpellCategory Of(Warcry warcry) => warcry == Warcry.Rally ? SpellCategory.Buff : SpellCategory.Debuff;
}
