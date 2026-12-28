using EternalWars.Core.Domain.Artifacts;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Towns;

namespace EternalWars.Core.Domain.Objects;

/// <summary>
/// A cartographer (ADR-079, MAP-31): for <see cref="Price"/> gold the visitor's player sees the whole level the definition names
/// (<see cref="MapObjectDefinition.RevealsLevel"/>: the surface or the underground). Each player buys once.
/// </summary>
public sealed class Cartographer(MapObjectId id, MapObjectDefinition definition, MapPosition position)
    : MapObject(id, definition, position, MapObjectKind.Cartographer)
{
    /// <inheritdoc/>
    internal override string DigestState() => $"buyers {string.Join(',', Buyers.Select(p => p.Value).Order())}";

    public const int Price = 3000;

    private readonly HashSet<PlayerId> _buyers = [];

    /// <summary>The players who bought the map here.</summary>
    public IReadOnlySet<PlayerId> Buyers => _buyers;

    /// <summary>The player bought the map here.</summary>
    internal void Sell(PlayerId buyer) => _buyers.Add(buyer);

    public int Level => Definition.RevealsLevel;
}

/// <summary>
/// An artifact merchant (ADR-079, MAP-33): <see cref="StockSize"/> Minor and Major artifacts, rolled when the game starts and again on the
/// first day of every month. The hero on its entrance buys one for <see cref="ArtifactMerchantRules.Price"/>; a sold slot stays empty until then.
/// </summary>
public sealed class ArtifactMerchant(MapObjectId id, MapObjectDefinition definition, MapPosition position)
    : MapObject(id, definition, position, MapObjectKind.ArtifactMerchant)
{
    /// <inheritdoc/>
    internal override string DigestState() => $"stock {string.Join(',', Stock.Select(a => a?.Value ?? "-"))}";

    public const int StockSize = 7;

    private readonly List<Common.ArtifactId?> _stock = [];

    /// <summary>What is for sale, slot by slot (null: sold).</summary>
    public IReadOnlyList<Common.ArtifactId?> Stock => _stock;

    /// <summary>The month's artifacts take every slot.</summary>
    internal void Restock(IEnumerable<Common.ArtifactId?> artifacts)
    {
        _stock.Clear();
        _stock.AddRange(artifacts);
    }

    /// <summary>The slot's artifact is sold: the slot stays empty until the next month.</summary>
    internal void Sell(int slot) => _stock[slot] = null;
}

/// <summary>Prices of the artifact merchant.</summary>
public static class ArtifactMerchantRules
{
    /// <summary>What an artifact of a tier is worth in gold (ADR-079 drafts, shared with the Sacrificial Altar's experience).</summary>
    public static int Value(ArtifactTier tier) => tier switch
    {
        ArtifactTier.Treasure => 1000,
        ArtifactTier.Minor => 2000,
        ArtifactTier.Major => 5000,
        _ => 10000,
    };

    /// <summary>Twice the artifact's value (MAP-33).</summary>
    public static ResourceSet Price(ArtifactDefinition artifact) => new(Gold: 2 * Value(artifact.Tier));
}

/// <summary>
/// A refugee camp (ADR-079, MAP-30): each week a random base creature of tiers 3–5 from the playable factions, one week's growth of it to buy at
/// the normal price by the hero on its entrance. Not flaggable; unsold creatures leave when the next week's arrive.
/// </summary>
public sealed class RefugeeCamp(MapObjectId id, MapObjectDefinition definition, MapPosition position)
    : MapObject(id, definition, position, MapObjectKind.RefugeeCamp)
{
    /// <inheritdoc/>
    internal override string DigestState() => $"{Creature} available {Available}";

    public Common.CreatureId? Creature { get; internal set; }

    public int Available { get; internal set; }
}

/// <summary>Which creatures come to refugee camps.</summary>
public static class RefugeeCampRules
{
    public const int MinTier = 3;

    public const int MaxTier = 5;

    /// <summary>Base creatures of tiers 3–5 of the playable towns, by id.</summary>
    public static IReadOnlyList<CreatureDefinition> Candidates(CreatureCatalog creatures) =>
        creatures.All.Where(c => c.Tier is >= MinTier and <= MaxTier && c.Town is { } town && BuiltInMapObjects.PlayableTowns.Contains(town)
                                 && creatures.BaseOf(c.Id) == c.Id)
            .OrderBy(c => c.Id).ToList();
}

/// <summary>What a hero may lay on a Sacrificial Altar (ADR-079, MAP-29), by its town's alignment.</summary>
[Flags]
public enum SacrificeKind
{
    None = 0,
    Creatures = 1,
    Artifacts = 2,
}

/// <summary>
/// A sacrificial altar (ADR-079, MAP-29): Darkness heroes (Necropolis, Inferno, Dungeon) sacrifice creatures for twice their hit points in
/// experience; Light heroes (Haven, Sylvan, Academy) artifacts for 2000 / 5000 / 10 000 by tier; Wild heroes (Stronghold, Bestiary)
/// either. Any number of times.
/// </summary>
public sealed class SacrificialAltar(MapObjectId id, MapObjectDefinition definition, MapPosition position)
    : MapObject(id, definition, position, MapObjectKind.SacrificialAltar)
{
    /// <inheritdoc/>
    internal override string DigestState() => "";
}

public static class SacrificeRules
{
    public const int ExperiencePerHitPoint = 2;

    public static SacrificeKind For(TownTypeId? town) => town?.Value switch
    {
        TownIds.Necropolis or TownIds.Inferno or TownIds.Dungeon => SacrificeKind.Creatures,
        TownIds.Haven or TownIds.Sylvan or TownIds.Academy => SacrificeKind.Artifacts,
        TownIds.Stronghold or TownIds.SwampBestiary => SacrificeKind.Creatures | SacrificeKind.Artifacts,
        _ => SacrificeKind.None,
    };

    public static int Experience(CreatureDefinition creature, int count) => count * creature.Health * ExperiencePerHitPoint;

    public static int Experience(ArtifactDefinition artifact) => ArtifactMerchantRules.Value(artifact.Tier);
}

/// <summary>A riddle (ADR-079, MAP-27): the right answer and two wrong ones.</summary>
public sealed record Riddle(string Question, string Answer, string Wrong1, string Wrong2);

/// <summary>
/// A sphinx (ADR-079, MAP-27) asks every hero one riddle, once: its author's <see cref="Riddle"/>, or one drawn from <c>riddles.csv</c>.
/// Right: a Major artifact or 5000 experience (rolled). Wrong: the hero loses its remaining movement for the day and −3 morale in its next battle.
/// </summary>
public sealed class Sphinx(MapObjectId id, MapObjectDefinition definition, MapPosition position, Riddle? riddle = null)
    : MapObject(id, definition, position, MapObjectKind.Sphinx)
{
    /// <inheritdoc/>
    internal override string DigestState() => $"riddle {Riddle?.Question}";

    public const int Experience = 5000;

    public const int WrongMorale = -3;

    public Riddle? Riddle { get; internal set; } = riddle;
}

/// <summary>
/// A witch hut (ADR-079, MAP-34) offers two skills (any group: general, school or faction), set by the map or rolled when the game starts. A
/// visit raises one of them by a level (or learns it at Basic); where the hero cannot, another skill of the same group stands in. One witch hut
/// upgrade per hero level.
/// </summary>
public sealed class WitchHut(MapObjectId id, MapObjectDefinition definition, MapPosition position, IReadOnlyList<SkillId>? skills = null)
    : MapObject(id, definition, position, MapObjectKind.WitchHut)
{
    /// <inheritdoc/>
    internal override string DigestState() => $"skills {string.Join(',', Skills)}";

    public const int SkillCount = 2;

    /// <summary>The hut's two skills; empty until rolled when the map leaves them open.</summary>
    public IReadOnlyList<SkillId> Skills { get; internal set; } = skills ?? [];
}

/// <summary>
/// A shrine teaches one fixed or rolled spell (ADR-120) to a visitor with a book and the necessary Magic skill.
/// A warcry site teaches all calls up to its level without a spell roll. Both allow unlimited visits.
/// </summary>
public sealed class Shrine(MapObjectId id, MapObjectDefinition definition, MapPosition position, Common.SpellId? spell = null)
    : MapObject(id, definition, position, MapObjectKind.Shrine)
{
    /// <inheritdoc/>
    internal override string DigestState() => $"spell {Spell}";

    /// <summary>The spell or warcry level the site teaches.</summary>
    public int SpellLevel => Definition.Amount;

    /// <summary>Null before a random draw and always null for a warcry site.</summary>
    public Common.SpellId? Spell { get; internal set; } = spell;
}

public static class ShrineRules
{
    /// <summary>Shrines teach spell levels 1 to 3 (as HoMM3's three shrines; level 4 spells come from guilds only, assumed).</summary>
    public const int Levels = 3;

    private static readonly Dictionary<string, TownTypeId> Schools = BuiltInSkills.Schools.Keys
        .SelectMany(school => Enumerable.Range(1, Levels).Select(level => (Id: BuiltInMapObjects.ShrineId(level, school), School: school)))
        .ToDictionary(pair => pair.Id, pair => pair.School, StringComparer.Ordinal);

    private static readonly HashSet<string> WarcrySites = Enumerable.Range(1, Levels)
        .Select(BuiltInMapObjects.WarcrySiteId).ToHashSet(StringComparer.Ordinal);

    /// <summary>The school set by the map author. A random shrine keeps its chosen school on its spell.</summary>
    public static TownTypeId? School(MapObjectDefinition site) => Schools.TryGetValue(site.Id, out var school) ? school : (TownTypeId?)null;

    public static bool IsWarcry(MapObjectDefinition site) => WarcrySites.Contains(site.Id);

    /// <summary>The spells a random-school shrine of this level may hold, in the original draw order.</summary>
    public static IEnumerable<Magic.SpellDefinition> Candidates(Magic.SpellCatalog spells, int level) =>
        spells.All.Where(s => s.Level == level).OrderBy(s => s.Id);

    public static IEnumerable<Magic.SpellDefinition> Candidates(Magic.SpellCatalog spells, MapObjectDefinition site) =>
        IsWarcry(site) ? [] : School(site) is { } school ? spells.Of(school, site.Amount) : Candidates(spells, site.Amount);

    /// <summary>A spell of the shrine's level, drawn for a shrine the map left open; never a banned one unless the level has no other (ADR-126).</summary>
    public static Common.SpellId Roll(GameRandom random, Magic.SpellCatalog spells, int level, MapBans? bans = null) =>
        Draw(random, Candidates(spells, level).ToList(), bans);

    /// <summary>Warcry sites have no spell and consume no random draw.</summary>
    public static Common.SpellId? Roll(GameRandom random, Magic.SpellCatalog spells, MapObjectDefinition site, MapBans? bans = null) =>
        Candidates(spells, site).ToList() is { Count: > 0 } pool ? Draw(random, pool, bans) : (Common.SpellId?)null;

    private static Common.SpellId Draw(GameRandom random, IReadOnlyList<Magic.SpellDefinition> pool, MapBans? bans)
    {
        var candidates = MapBans.Allowed(pool, s => bans?.BansSpell(s.Id) == true);
        return candidates[random.Next(candidates.Count)].Id;
    }

    public static KeyedLine? SpellRefusal(Magic.SpellCatalog spells, MapObjectDefinition site, Common.SpellId? spell) =>
        spell is not null && IsWarcry(site) ? KeyedLine.Of("check.shrine.warcry")
        : SpellRefusal(spells, site.Amount, spell, School(site));

    /// <summary>A fixed spell must match the level and any specified school. Open shrines roll at game start.</summary>
    public static KeyedLine? SpellRefusal(Magic.SpellCatalog spells, int level, Common.SpellId? spell, TownTypeId? school = null) =>
        spell is null ? null
        : !spells.TryGet(spell.Value, out var definition) ? KeyedLine.Of("check.shrine.not-a-spell", ("spell", spell))
        : definition.Level != level ? KeyedLine.Of("check.shrine.spell-level", ("spell", definition.Name), ("level", definition.Level), ("needed", level))
        : school is not null && definition.School != school ? KeyedLine.Of("check.shrine.spell-school", ("spell", definition.Name))
        : null;
}

public static class WitchHutRules
{
    /// <summary>
    /// What the hut offers the hero: each of its skills the hero can raise, else another skill of that group it can (the first by id); never the
    /// same skill twice. Empty when the hero used a witch hut at this level already.
    /// </summary>
    public static IReadOnlyList<SkillId> Options(Hero hero, WitchHut hut, MapBans? bans = null)
    {
        if (hero.WitchHutLevel == hero.Level)
        {
            return [];
        }

        var options = new List<SkillId>();
        foreach (var skill in hut.Skills)
        {
            var group = BuiltInSkills.Get(skill).Group;
            var pick = hero.Skills.CanRaise(skill) && !options.Contains(skill) ? skill
                : BuiltInSkills.All.Where(s => s.Group == group && hero.Skills.CanRaise(s.Id) && !options.Contains(s.Id) && bans?.BansSkill(s.Id) != true)
                    .OrderBy(s => s.Id).Select(s => (SkillId?)s.Id).FirstOrDefault();
            if (pick is { } picked)
            {
                options.Add(picked);
            }
        }

        return options;
    }

    /// <summary>Two different skills of two different groups, for a hut the map left open; banned skills only when every other is banned (ADR-126).</summary>
    public static IReadOnlyList<SkillId> Roll(GameRandom random, MapBans? bans = null)
    {
        var all = MapBans.Allowed(BuiltInSkills.All.OrderBy(s => s.Id).ToList(), s => bans?.BansSkill(s.Id) == true);
        var first = all[random.Next(all.Count)];
        var rest = all.Where(s => s.Group != first.Group).ToList();
        rest = rest.Count > 0 ? rest : [.. BuiltInSkills.All.Where(s => s.Group != first.Group).OrderBy(s => s.Id)];
        return [first.Id, rest[random.Next(rest.Count)].Id];
    }
}

/// <summary>The riddle table (<c>src/Core/data/riddles.csv</c>): <c>id, question, answer, wrong1, wrong2, notes</c>.</summary>
public static class RiddleTable
{
    public const string ResourceName = "EternalWars.Riddles.csv";

    public static IReadOnlyList<string> Columns { get; } = ["id", "question", "answer", "wrong1", "wrong2", "notes"];

    public static IReadOnlyList<Riddle> Default { get; } = Parse(EmbeddedTable());

    public static IReadOnlyList<Riddle> Parse(string text) =>
        CsvTable.Parse(text, "Riddle", ["id", "question", "answer", "wrong1", "wrong2"])
            .Read(row => row.Text("id") is { Length: > 0 } ? new Riddle(row.Text("question"), row.Text("answer"), row.Text("wrong1"), row.Text("wrong2")) : null)
            .OfType<Riddle>()
            .ToList();

    public static string EmbeddedTable()
    {
        using var stream = typeof(RiddleTable).Assembly.GetManifestResourceStream(ResourceName)
                           ?? throw new InvalidOperationException($"The riddle table '{ResourceName}' is not embedded.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
