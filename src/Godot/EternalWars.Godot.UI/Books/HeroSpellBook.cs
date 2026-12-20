using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Info;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Magic;
using EternalWars.Core.Domain.Towns;
using Godot;

namespace EternalWars.Godot.UI.Books;

/// <summary>What a hero's book does with a pick: cast at once, wait for a cell on the map, read the Ledger of Ages or listen at a town again.</summary>
internal sealed record HeroBookActions(Action<string> Cast, Action<string> Arm, Action Ledger, Action<MapObjectId> Eavesdrop);

/// <summary>
/// A hero's spell book outside battle (ADR-120, ADR-210, ADR-407, ADR-493, ADR-675), as the adventure map and the hero screen open it: every
/// spell it knows in its school's chapter, under its category (<see cref="SpellCategories"/>). Adventure spells are cast or armed from their
/// pages; their actual costs stay visible and a refusal is explained on the right page. Week-long ranks III read again beside their spells,
/// and warcries are inspectable there too. The book's shared parts: the chapters (<see cref="Chapters"/>), a spell's line (<see cref="Spell"/>), a warcry's.
/// </summary>
internal static class HeroSpellBook
{
    /// <summary>A spell's picture on the page.</summary>
    public const int IconSize = 112;

    /// <summary>A chapter's emblem on its bookmark.</summary>
    public const int EmblemSize = 40;

    /// <summary>The book's last chapter, after the six schools.</summary>
    public const string WarcriesTitle = "Warcries";

    /// <summary>Without actions the book is for inspection during an exchange.</summary>
    public static SpellBookContent Of(GameState state, Hero hero, HeroBookActions? actions)
    {
        var entries = new List<(TownTypeId? School, SpellBookEntry Entry)>();
        foreach (var spell in AdventureMagic.Known(state, hero))
        {
            var id = spell.Id;
            var rank = AdventureMagic.RankOf(state, hero, id);
            var cost = AdventureMagic.Cost(state, hero, id);
            entries.Add((spell.School, Spell(
                state,
                spell,
                rank,
                cost,
                actions is null ? Texts.Line("book.exchange") : AdventureMagic.Refusal(state, hero, id, null, aimed: false),
                "",
                actions is null ? null : () =>
                {
                    if (AdventureMagic.NeedsTarget(state, hero, id))
                    {
                        actions.Arm(id.Value);
                    }
                    else
                    {
                        actions.Cast(id.Value);
                    }
                },
                hero)));
        }

        // The week-long ranks III read again, beside their spells, whether or not the spell is still known (one lent by an artifact taken off).
        if (actions is not null && AdventureMagic.ReadsLedger(hero) && state.Spells.TryGet(AdventureMagic.LedgerOfAges, out var ledger))
        {
            entries.Add((ledger.School, Again(ledger, "Read the Ledger of Ages again", "Its rank III lasts the week: read it again at no cost.", actions.Ledger)));
        }

        if (actions is not null && AdventureMagic.ListensTo(hero) is { } town && state.FindObject(town) is Town listened && state.Spells.TryGet(AdventureMagic.Eavesdrop, out var eavesdrop))
        {
            entries.Add((eavesdrop.School, Again(
                eavesdrop, $"Listen at {listened.Name} again", "Eavesdrop III lasts the week: listen again at no cost.", () => actions.Eavesdrop(town), listened.Name)));
        }

        foreach (var (spell, rank) in MagicRules.Known(hero, state.Spells).Where(k => !k.Spell.IsAdventure))
        {
            entries.Add((spell.School, Spell(
                state, spell, rank, ManaRules.SpellCost(hero, spell.Mana), Texts.Line("book.battle-only"), "", null, hero)));
        }

        entries.AddRange(PrimalFury.KnownBy(hero).Select(w => ((TownTypeId?)null, WarcryLine(w, null, null))));
        var note = string.Join('\n', new[] { $"At most {hero.MaxMana}.", Lent(hero, state.Spells) }.OfType<string>());
        return new SpellBookContent(hero.Name, $"{hero.Mana}", [.. SpellCategories.All.Select(c => c.Category)], Chapters(entries), note);
    }

    /// <summary>
    /// A spell's line: its plain name (its rank on its badge and in its small line), its category, level, rank and cost. <paramref name="tipEnd"/>
    /// ends its tooltip.
    /// </summary>
    public static SpellBookEntry Spell(
        GameState state, SpellDefinition spell, int rank, int cost, string? refusal, string tipEnd, Action? picked, Hero? hero = null)
    {
        var id = spell.Id;
        var ranked = rank > 1 ? $" · Rank {Numeral(rank)}" : "";
        return new SpellBookEntry(
            spell.Name,
            $"{MagicRules.NameAtRank(spell, rank)} ({cost} mana)",
            SpellCategories.Of(spell),
            SpellIcons.Get(id, IconSize),
            $"Level {spell.Level}{ranked} · {cost} mana",
            refusal,
            $"{spell.Name}, rank {Numeral(rank)}: {spell.Notes}{tipEnd}",
            picked,
            detailed => InfoSheets.Spell(state, id, rank, detailed, hero),
            Emblem(spell.School, IconSize),
            Glow(spell.School),
            rank, spell.Level);
    }

    /// <summary>A warcry's line, in the warcries' chapter under its category (<see cref="SpellCategories.Of(Warcry)"/>).</summary>
    public static SpellBookEntry WarcryLine(Warcry warcry, string? refusal, Action? picked) => new(
        warcry.ToString(),
        $"{warcry} (warcry)",
        SpellCategories.Of(warcry),
        UiIcons.Get(UiIcon.Warcry, IconSize),
        $"Warcry level {PrimalFury.LevelOf(warcry)} · the whole army",
        refusal,
        $"{warcry}: {PrimalFury.Describe(warcry)} Cried at once, for the whole army; one warcry a round.",
        picked,
        null,
        Tier: PrimalFury.LevelOf(warcry));

    /// <summary>The book's chapters: the six schools in their order (empty ones too), each in the order its lines came, then the warcries.</summary>
    public static IReadOnlyList<SpellBookChapter> Chapters(IEnumerable<(TownTypeId? School, SpellBookEntry Entry)> entries)
    {
        var all = entries.ToList();
        var chapters = BuiltInSkills.Schools.Keys
            .Select(school => Chapter(school, [.. all.Where(e => e.School == school).Select(e => e.Entry)]))
            .ToList();
        chapters.Add(new SpellBookChapter(
            WarcriesTitle, UiFrames.Accent(null).Darkened(0.4f), UiIcons.Get(UiIcon.Warcry, EmblemSize), [.. all.Where(e => e.School is null).Select(e => e.Entry)], Spells: false));
        return chapters;
    }

    /// <summary>A school's chapter: its name, its faction's colour on the bookmark, its emblem.</summary>
    public static SpellBookChapter Chapter(TownTypeId school, IReadOnlyList<SpellBookEntry> entries) => new(
        BuiltInSkills.Schools.GetValueOrDefault(school, school.Value), Glow(school), Emblem(school), entries);

    /// <summary>A school's colour: its faction's accent, deepened to a silk's.</summary>
    public static Color Glow(TownTypeId school) => UiFrames.Accent(school).Darkened(0.32f);

    /// <summary>A school's emblem (its skill group's icon).</summary>
    public static Texture2D? Emblem(TownTypeId school, int size = EmblemSize) => HeroIcons.Skill(BuiltInSkills.SchoolGroup(school), size);

    /// <summary>A spell's rank or a skill's level in Roman numerals: I, II, III, IV.</summary>
    public static string Numeral(int rank) => rank switch
    {
        >= 4 => "IV",
        3 => "III",
        2 => "II",
        _ => "I",
    };

    /// <summary>How many of the spells known the worn artifacts lend (the Unwritten Codex, ADR-111; scrolls, ADR-136); null for none.</summary>
    private static string? Lent(Hero hero, SpellCatalog spells)
    {
        var lent = MagicRules.Known(hero, spells).Count() - hero.Spells.Count;
        return lent > 0 ? $"{lent} of its spells are lent while its artifacts are worn." : null;
    }

    /// <summary>A week-long rank III used again at no cost, beside its spell.</summary>
    private static SpellBookEntry Again(SpellDefinition spell, string label, string tip, Action picked, string? at = null) => new(
        at is null ? $"{spell.Name} again" : $"Listen at {at}",
        label,
        SpellCategory.WorldMap,
        SpellIcons.Get(spell.Id, IconSize),
        "Again, at no cost",
        null,
        tip,
        picked,
        null,
        Emblem(spell.School, IconSize),
        Glow(spell.School),
        3, spell.Level);
}
