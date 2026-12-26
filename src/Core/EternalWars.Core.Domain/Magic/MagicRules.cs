using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Towns;

namespace EternalWars.Core.Domain.Magic;

/// <summary>
/// Spells on the adventure map (ADR-071, ADR-106, ADR-110): each town's guild spells are drawn at game start; a hero with a spell book in an own
/// town with a mage guild learns the guild's spells its school's Magic skill allows, and a night there refills its mana; warriors buy the book for
/// 500 gold.
/// </summary>
public static class MagicRules
{
    /// <summary>What a spell book costs in a mage guild (ADR-071).</summary>
    public const int SpellBookGold = 500;

    /// <summary>How many spells a guild offers at each spell level, 1 to 4 (ADR-047).</summary>
    public static IReadOnlyList<int> GuildSpellsPerLevel { get; } = [3, 3, 2, 2];

    public static Economy.ResourceSet SpellBookCost { get; } = new(Gold: SpellBookGold);

    /// <summary>The Magic skill of a spell's school (<c>magic.haven.spells</c>).</summary>
    public static SkillId MagicSkill(TownTypeId school) => $"{BuiltInSkills.SchoolGroup(school)}.spells";

    /// <summary>The Mastery skill of a spell's school (<c>magic.haven.mastery</c>).</summary>
    public static SkillId MasterySkill(TownTypeId school) => $"{BuiltInSkills.SchoolGroup(school)}.mastery";

    /// <summary>Whether the hero's school skill is high enough for the spell: Basic Magic allows level 1, Master level 4 (ADR-071).</summary>
    public static bool CanLearn(Hero hero, SpellDefinition spell) =>
        hero.HasSpellBook && (int)hero.SkillLevelOf(MagicSkill(spell.School)) >= spell.Level;

    /// <summary>A spell's name with its rank for the screens: "Bless", "Bless II", "Bless III".</summary>
    public static string NameAtRank(SpellDefinition spell, int rank) => rank switch
    {
        >= 3 => $"{Texts.Shown(spell.Name)} III",
        2 => $"{Texts.Shown(spell.Name)} II",
        _ => Texts.Shown(spell.Name),
    };

    /// <summary>The highest rank the hero's Mastery of the spell's school allows (ADR-072, MAG-3): 1 without it, 2 at Basic, 3 at Advanced.</summary>
    public static int MaxRank(Hero hero, SpellDefinition spell) =>
        Math.Min(Creatures.SpellLevels.MaxRank, 1 + (int)hero.SkillLevelOf(MasterySkill(spell.School)));

    /// <summary>
    /// Why the spells a map fixes for a town's guild (<see cref="Town.FixedGuildSpells"/>, map v30) are wrong, or null: each must be a known spell of
    /// the town's school, of a level the guild has, listed once, and no level may list more than the guild offers there (3 / 3 / 2 / 2).
    /// </summary>
    public static KeyedLine? GuildSpellsProblem(SpellCatalog spells, TownTypeId townType, IReadOnlyList<Common.SpellId> fixedSpells)
    {
        foreach (var id in fixedSpells)
        {
            if (!spells.TryGet(id, out var spell))
            {
                return KeyedLine.Of("refusal.guild.not-a-spell", ("spell", id));
            }

            if (spell.School != townType)
            {
                return KeyedLine.Of("refusal.guild.wrong-school", ("spell", spell.Name), ("town", townType));
            }

            if (spell.Level < 1 || spell.Level > GuildSpellsPerLevel.Count)
            {
                return KeyedLine.Of("refusal.guild.level", ("spell", spell.Name), ("level", spell.Level), ("levels", GuildSpellsPerLevel.Count));
            }
        }

        if (fixedSpells.GroupBy(s => s).FirstOrDefault(g => g.Count() > 1) is { } twice)
        {
            return KeyedLine.Of("refusal.guild.twice", ("spell", spells.Get(twice.Key).Name));
        }

        foreach (var level in fixedSpells.GroupBy(s => spells.Get(s).Level))
        {
            if (level.Count() > GuildSpellsPerLevel[level.Key - 1])
            {
                return KeyedLine.Of("refusal.guild.too-many", ("listed", level.Count()), ("level", level.Key), ("offered", GuildSpellsPerLevel[level.Key - 1]));
            }
        }

        return null;
    }

    /// <summary>
    /// The spells the hero can cast, by id: those it has learned at their rank; while it wears an artifact that teaches spells (the Unwritten
    /// Codex, ADR-111) every spell of those levels of every school at rank 1; and the spell of every scroll it wears (ADR-136), whatever its
    /// school skill, at the rank its school's Mastery allows (<see cref="MaxRank"/>). Nothing without a spell book.
    /// </summary>
    public static IEnumerable<(SpellDefinition Spell, int Rank)> Known(Hero hero, SpellCatalog spells)
    {
        if (!hero.HasSpellBook)
        {
            return [];
        }

        var known = hero.Spells.Where(s => spells.Contains(s.Key)).ToDictionary(s => s.Key, s => (Spell: spells.Get(s.Key), Rank: s.Value));
        foreach (var spell in spells.All.Where(s => hero.Bonus.SpellLevels.Contains(s.Level)))
        {
            known.TryAdd(spell.Id, (spell, 1));
        }

        foreach (var id in hero.Bonus.ScrollSpells.Where(s => spells.Contains(s)))
        {
            var spell = spells.Get(id);
            var rank = MaxRank(hero, spell);
            known[id] = (spell, Math.Max(rank, known.TryGetValue(id, out var already) ? already.Rank : 1));
        }

        return known.Values.OrderBy(k => k.Spell.Id);
    }

    /// <summary>The spells the town's guild teaches now: its drawn spells up to the guild's level, then those of its built spell buildings.</summary>
    public static IEnumerable<Common.SpellId> Offered(GameState state, Town town) =>
        town.GuildSpells.Where(l => l.Key <= town.Level(BuiltInBuildings.MageGuild)).OrderBy(l => l.Key).SelectMany(l => l.Value)
            .Concat(SchoolBuildings(town).SelectMany(school => SchoolSpells(state, town, school).Take(town.Level(BuiltInBuildings.MageGuild))));

    /// <summary>The schools of the town's built spell buildings (ADR-072), in id order.</summary>
    public static IEnumerable<TownTypeId> SchoolBuildings(Town town) =>
        town.Buildings.Where(b => b.Value > 0).Select(b => BuiltInBuildings.SchoolOf(b.Key)).OfType<TownTypeId>().Order();

    /// <summary>
    /// The spells a spell building of <paramref name="school"/> adds in this town (ADR-072, MAG-12): one of the school's spells for each spell
    /// level 1 to 4, in level order; a guild of level L teaches the first L. They are drawn at game start from the game's random source like the
    /// guild's (<see cref="TownCalendar.DrawGuilds"/>; the map does not fix them). A level without spells of the school is skipped; empty before the game starts.
    /// </summary>
    public static IReadOnlyList<Common.SpellId> SchoolSpells(GameState state, Town town, TownTypeId school) =>
        town.SchoolSpells.GetValueOrDefault(school) ?? [];

    /// <summary>Why the visiting hero cannot buy a spell book here, or null: it needs a mage guild, an own hero without a book, and 500 gold.</summary>
    public static KeyedLine? CheckBuySpellBook(GameState state, Town town)
    {
        if (town.Level(BuiltInBuildings.MageGuild) < 1)
        {
            return KeyedLine.Of("refusal.book.no-guild", ("town", town.Name));
        }

        if (TownRules.VisitingHero(state, town) is not { } hero)
        {
            return KeyedLine.Of("refusal.town.no-visitor", ("town", town.Name));
        }

        if (hero.HasSpellBook)
        {
            return KeyedLine.Of("refusal.book.has-one", ("hero", hero.Name));
        }

        return town.Owner is { } owner && !state.GetPlayer(owner).Resources.CanAfford(SpellBookCost)
            ? KeyedLine.Of("refusal.book.no-gold")
            : null;
    }
}
