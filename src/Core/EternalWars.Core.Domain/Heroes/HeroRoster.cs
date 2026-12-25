using System.Globalization;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Localisation;

namespace EternalWars.Core.Domain.Heroes;

/// <summary>Stable roster and event identifiers for the Might and Magic hero types (ADR-048).</summary>
public enum HeroClass
{
    Warrior,
    Mage,
}

/// <summary>Costume cut for a roster portrait on the equipment screen (ADR-701).</summary>
public enum HeroFigure
{
    Male,
    Female,
}

public static class HeroClassNames
{
    /// <summary>Keep the original file identifiers independent of the hero type shown to players.</summary>
    public static string DisplayName(this HeroClass type) => type.Line().Text;

    /// <summary><see cref="DisplayName"/> as a line, for a computer that may show another language.</summary>
    public static KeyedLine Line(this HeroClass type) => KeyedLine.Of(type == HeroClass.Warrior ? "hero.type.might" : "hero.type.magic");
}

public enum SpecialtyKind
{
    /// <summary>A stronger version of one skill (<see cref="HeroSpecialty.Target"/> = skill id); effect with levels, draft.</summary>
    Skill,

    /// <summary>A stronger version of one spell (<see cref="HeroSpecialty.Target"/> = spell id); magic, Phase 5.</summary>
    Spell,

    /// <summary><see cref="HeroSpecialty.Amount"/> of a resource (<see cref="HeroSpecialty.Target"/>) every day.</summary>
    Resource,
}

/// <summary>HoMM3-style hero specialisation.</summary>
public sealed record HeroSpecialty(SpecialtyKind Kind, string Target, int Amount = 0)
{
    /// <summary>The daily income of a resource specialty, else nothing.</summary>
    public ResourceSet DailyIncome =>
        Kind == SpecialtyKind.Resource && Enum.TryParse<ResourceType>(Target, ignoreCase: true, out var resource)
            ? ResourceSet.Of(resource, Amount)
            : ResourceSet.Empty;

    public override string ToString() => Kind switch
    {
        SpecialtyKind.Resource => $"resource {Target} {Amount.ToString(CultureInfo.InvariantCulture)}",
        SpecialtyKind.Skill when Amount > 0 => $"skill {Target} {Amount.ToString(CultureInfo.InvariantCulture)}",
        _ => $"{Kind.ToString().ToLowerInvariant()} {Target}",
    };

    /// <summary>
    /// What the specialty does, for the hero and tavern screens: "+350 gold a day", "Melee: the skill's effect +5 % a hero level", "+10 % movement,
    /// even without Logistics", "Bless: +3 % a hero level". Spells are named from <paramref name="spells"/> when given.
    /// </summary>
    public string Describe(Magic.SpellCatalog? spells = null) => Kind switch
    {
        SpecialtyKind.Resource => Texts.Line("specialty.resource", ("amount", Amount),
            ("resource", Enum.TryParse<ResourceType>(Target, ignoreCase: true, out var resource) ? resource.NameInSentence() : Target)),
        SpecialtyKind.Skill when Target == BuiltInSkills.Logistics && Amount > 0 => Texts.Line("specialty.movement", ("percent", Amount)),
        SpecialtyKind.Skill when Amount > 0 => Texts.Line("specialty.necromancy", ("points", Amount), ("skill", BuiltInSkills.Get(Target).Name)),
        SpecialtyKind.Skill when Target == BuiltInSkills.Tactics => Texts.Line("specialty.tactics"),
        SpecialtyKind.Skill when BuiltInSkills.Contains(Target) =>
            Texts.Line("specialty.skill", ("skill", BuiltInSkills.Get(Target).Name), ("percent", SkillEffects.SpecialtyPercentPerLevel)),
        SpecialtyKind.Spell => Texts.Line("specialty.spell", ("spell", spells is not null && spells.TryGet(Target, out var spell) ? spell.Name : Target)),
        _ => ToString(),
    };

    /// <summary>Skills whose specialty may be flat (ADR-093, ADR-107): Logistics (+N % movement) and Death attunement (+N Necromancy points).</summary>
    public static IReadOnlySet<SkillId> FlatSkills { get; } = new HashSet<SkillId>
    {
        BuiltInSkills.Logistics, ManaRules.AttunementSkill(Towns.TownIds.Necropolis),
    };

    /// <summary>
    /// Parses <c>skill offense.melee</c>, <c>skill pathfinding.logistics 10</c> (flat, <see cref="FlatSkills"/> only), <c>spell light.bless</c> or
    /// <c>resource gold 350</c>; an old skill id reads as its successor (ADR-072).
    /// </summary>
    public static HeroSpecialty Parse(string text)
    {
        var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return words switch
        {
            ["skill", var skill] when BuiltInSkills.Contains(skill) => new(SpecialtyKind.Skill, BuiltInSkills.Resolve(skill).Value),
            ["skill", var skill, var amount] when BuiltInSkills.Contains(skill) && FlatSkills.Contains(BuiltInSkills.Resolve(skill))
                                                  && int.TryParse(amount, NumberStyles.Integer, CultureInfo.InvariantCulture, out var flat) && flat > 0
                => new(SpecialtyKind.Skill, BuiltInSkills.Resolve(skill).Value, flat),
            ["skill", var skill, _] when BuiltInSkills.Contains(skill) => throw new FormatException($"'{skill}' has no flat specialty (only {string.Join(", ", FlatSkills)})"),
            ["skill", var skill, ..] => throw new FormatException($"unknown skill '{skill}'"),
            ["spell", var spell] => new(SpecialtyKind.Spell, spell),
            ["resource", var name, var amount] when Enum.TryParse<ResourceType>(name, ignoreCase: true, out _)
                                                    && int.TryParse(amount, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) && n > 0
                => new(SpecialtyKind.Resource, name.ToLowerInvariant(), n),
            _ => throw new FormatException($"'{text}' is not 'skill <id>', 'spell <id>' or 'resource <name> <amount>'"),
        };
    }
}

/// <summary>
/// A hero of the roster (ADR-048): 16 per playable town, a mage and a warrior for each of its eight tier 1–4 creature
/// lines, which is their preferred creature (flat bonus in battle, <see cref="SkillEffects"/>). A <see cref="Campaign"/> hero (ADR-298)
/// comes on top: it is never drawn at random (taverns, placeholders, prisons, random starts) and plays only where a map places it.
/// </summary>
public sealed record HeroDefinition(HeroTypeId Id, string Name, TownTypeId Town, HeroClass Class, Common.CreatureId PreferredCreature, HeroSpecialty Specialty)
{
    public HeroFigure? Figure { get; init; }

    public IReadOnlyDictionary<SkillId, SkillLevel> StartingSkills { get; init; } = new Dictionary<SkillId, SkillLevel>();

    public int Attack { get; init; }

    public int Defense { get; init; }

    public int SpellPower { get; init; }

    public int Knowledge { get; init; }

    /// <summary>The roster's <c>spell</c> cell (ADR-511): the spell a spell-book mage without a spell specialty starts with.</summary>
    public Common.SpellId? StartingSpell { get; init; }

    /// <summary>The spell in a spell-book mage's book at the start (ADR-511): its specialty spell, else <see cref="StartingSpell"/>.</summary>
    public Common.SpellId? FirstSpell => Specialty is { Kind: SpecialtyKind.Spell, Target: var spell } ? new Common.SpellId(spell) : StartingSpell;

    /// <summary>A campaign hero (ADR-298): left out of every random draw, in play only where a map or campaign places it.</summary>
    public bool Campaign { get; init; }
}

/// <summary>The hero roster as a CSV table (<c>data/heroes.csv</c>), same conventions as the creature table.</summary>
public static class HeroTable
{
    public const string Id = "id";
    public const string Name = "name";
    public const string Town = "town";
    public const string Class = "class";
    public const string Figure = "figure";
    public const string Preferred = "preferred";
    public const string Specialty = "specialty";
    public const string Skills = "skills";
    public const string Spell = "spell";
    public const string Attack = "attack";
    public const string Defense = "defense";
    public const string SpellPower = "spell_power";
    public const string Knowledge = "knowledge";
    public const string Campaign = "campaign";
    public const string Notes = "notes";

    /// <summary>The <see cref="Campaign"/> cell of a campaign hero (ADR-298); empty for the others.</summary>
    public const string CampaignMark = "yes";

    public static IReadOnlyList<string> Columns { get; } = [Id, Name, Town, Class, Figure, Preferred, Specialty, Skills, Spell, Attack, Defense, SpellPower, Knowledge, Campaign, Notes];

    public static IReadOnlyList<HeroDefinition> Parse(string text) =>
        CsvTable.Parse(text, "Hero", [Id, Name, Town, Class, Preferred, Specialty])
            .Read(row => row.Text(Id) is { Length: > 0 } id ? Read(row, id) : null)
            .OfType<HeroDefinition>()
            .ToList();

    public static string Format(IEnumerable<HeroDefinition> heroes, Func<HeroDefinition, string?>? notes = null) =>
        CsvTable.Format(Columns, heroes.Select(h => (IReadOnlyList<string>)
        [
            h.Id.Value, h.Name, h.Town.Value, h.Class.ToString(), h.Figure?.ToString() ?? "", h.PreferredCreature.Value, h.Specialty.ToString(),
            FormatSkills(h.StartingSkills), h.StartingSpell?.Value ?? "", CsvTable.Number(h.Attack), CsvTable.Number(h.Defense),
            CsvTable.Number(h.SpellPower), CsvTable.Number(h.Knowledge), h.Campaign ? CampaignMark : "", notes?.Invoke(h) ?? "",
        ]));

    /// <summary><c>offense.melee Basic; tactics.tactics Advanced</c>.</summary>
    public static string FormatSkills(IReadOnlyDictionary<SkillId, SkillLevel> skills) =>
        string.Join("; ", skills.Select(s => $"{s.Key} {s.Value}"));

    public static IReadOnlyDictionary<SkillId, SkillLevel> ParseSkills(IEnumerable<string> items)
    {
        var skills = new Dictionary<SkillId, SkillLevel>();
        foreach (var item in items)
        {
            var parts = item.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts is not [var id, var name] || !BuiltInSkills.Contains(id)
                || !Enum.TryParse<SkillLevel>(name, ignoreCase: true, out var level) || level == SkillLevel.None
                || (level > BuiltInSkills.Get(id).MaxLevel && !BuiltInSkills.Renamed.ContainsKey(id)))
            {
                throw new FormatException($"'{item}' is not '<skill id> <Basic|Advanced|Expert|Master>' within the skill's maximum");
            }

            skills[id] = level;
        }

        // Old ids read as their successors, capped at the new maximum (ADR-072, HERO-6).
        var migrated = BuiltInSkills.Migrate(skills);
        var groups = migrated.Keys.Select(k => BuiltInSkills.Get(k).Group).Distinct().Count();
        return groups <= HeroSkills.MaxGroups ? migrated : throw new FormatException($"more than {HeroSkills.MaxGroups} skill groups");
    }

    private static HeroDefinition Read(CsvTable.Row row, string id)
    {
        HeroSpecialty specialty;
        IReadOnlyDictionary<SkillId, SkillLevel> skills;
        try
        {
            specialty = HeroSpecialty.Parse(row.Text(Specialty));
        }
        catch (FormatException e)
        {
            throw row.Error(Specialty, e.Message);
        }

        try
        {
            skills = ParseSkills(row.List(Skills));
        }
        catch (FormatException e)
        {
            throw row.Error(Skills, e.Message);
        }

        return new HeroDefinition(id, row.Text(Name), row.Text(Town), row.Enum<HeroClass>(Class), row.Text(Preferred), specialty)
        {
            Figure = row.Optional(Figure) is null ? null : row.Enum<HeroFigure>(Figure),
            StartingSkills = skills,
            StartingSpell = row.Optional(Spell) is { } spell ? new Common.SpellId(spell) : (Common.SpellId?)null,
            Attack = row.Int(Attack, 0),
            Defense = row.Int(Defense, 0),
            SpellPower = row.Int(SpellPower, 0),
            Knowledge = row.Int(Knowledge, 0),
            Campaign = row.Optional(Campaign) switch
            {
                null => false,
                CampaignMark => true,
                var other => throw row.Error(Campaign, $"'{other}' is not '{CampaignMark}' or empty"),
            },
        };
    }
}

/// <summary>The hero roster by id, like <see cref="CreatureCatalog"/>.</summary>
public sealed class HeroCatalog
{
    private readonly Dictionary<HeroTypeId, HeroDefinition> _heroes = [];

    public HeroCatalog(IEnumerable<HeroDefinition> heroes)
    {
        foreach (var hero in heroes)
        {
            if (!_heroes.TryAdd(hero.Id, hero))
            {
                throw new ArgumentException($"Duplicate hero '{hero.Id}'.", nameof(heroes));
            }
        }
    }

    public static HeroCatalog Default { get; } = new(BuiltInHeroes.All);

    public IEnumerable<HeroDefinition> All => _heroes.Values;

    /// <summary>The heroes random draws pick from: all but the campaign heroes (ADR-298).</summary>
    public IEnumerable<HeroDefinition> Standard => _heroes.Values.Where(h => !h.Campaign);

    public HeroDefinition Get(HeroTypeId id) =>
        _heroes.TryGetValue(id, out var hero) ? hero : throw new KeyNotFoundException($"Unknown hero '{id}'.");

    public bool Contains(HeroTypeId id) => _heroes.ContainsKey(id);

    /// <summary>A map portrait changes the cut of the costume. The hero keeps their own class.</summary>
    public HeroFigure? FigureOf(Hero hero) =>
        hero.PortraitHero is { } portrait && _heroes.TryGetValue(portrait, out var entry) ? entry.Figure : null;

    /// <summary>
    /// Problems against the creature roster: every preferred creature must be a tier 1–4 base line of the hero's town (a campaign hero's may
    /// be a tier-5 line too, ADR-518: its starter army brings none of them, only the line's battle bonus), and each tier 1–4 line has exactly
    /// one mage and one warrior among the standard heroes (ADR-048; campaign heroes come on top, ADR-298).
    /// </summary>
    public IReadOnlyList<string> Check(CreatureCatalog creatures)
    {
        var problems = new List<string>();
        foreach (var hero in All)
        {
            var topTier = hero.Campaign ? CreatureDefinition.MaxTier : 4;
            if (!creatures.TryGet(hero.PreferredCreature, out var creature) || creature.Town != hero.Town || creature.Tier > topTier
                || creatures.All.Any(c => c.UpgradesTo == creature.Id))
            {
                problems.Add($"{hero.Id}: preferred creature '{hero.PreferredCreature}' is not a tier 1–{topTier} base line of {hero.Town}.");
            }
        }

        foreach (var town in Standard.Select(h => h.Town).Distinct())
        {
            foreach (var line in creatures.BaseCreaturesOf(town).Where(c => c.Tier <= 4))
            {
                foreach (var heroClass in Enum.GetValues<HeroClass>())
                {
                    var count = Standard.Count(h => h.Town == town && h.Class == heroClass && h.PreferredCreature == line.Id);
                    if (count != 1)
                    {
                        problems.Add($"{town}: {count} {heroClass.ToString().ToLowerInvariant()}s prefer {line.Id} (should be 1).");
                    }
                }
            }
        }

        return problems;
    }
}

/// <summary>The shipped hero roster: <c>data/heroes.csv</c>, embedded at build time (<c>src/Core/data</c>, ADR-071).</summary>
public static class BuiltInHeroes
{
    public const string ResourceName = "EternalWars.Heroes.csv";

    public static IReadOnlyList<HeroDefinition> All { get; } = HeroTable.Parse(EmbeddedTable());

    public static string EmbeddedTable()
    {
        using var stream = typeof(BuiltInHeroes).Assembly.GetManifestResourceStream(ResourceName)
                           ?? throw new InvalidOperationException($"The hero table '{ResourceName}' is not embedded.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
