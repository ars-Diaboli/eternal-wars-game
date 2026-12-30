using EternalWars.Core.Domain.Artifacts;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Magic;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;

namespace EternalWars.Core.Domain.Editing;

/// <summary>
/// What the editor's object browser lists (EDIT-1, ADR-253): every kind of map object in its category, with search words, the terrains it
/// suits and a one-line rule. A kind whose instances differ by one choice is listed once per choice: a monster and a dwelling per
/// creature (grouped by faction, in tier order), an artifact pickup per artifact (grouped by slot, in tier order) beside the pickups
/// that roll one of a tier. Scenery is grouped by its kind (trees, rocks…). The hero is an entry too.
/// </summary>
public sealed class BrowserCatalog
{
    private readonly Dictionary<string, BrowserEntry> _byId;

    public BrowserCatalog(MapObjectCatalog objects, CreatureCatalog creatures, ArtifactCatalog artifacts)
    {
        ArgumentNullException.ThrowIfNull(objects);
        ArgumentNullException.ThrowIfNull(creatures);
        ArgumentNullException.ThrowIfNull(artifacts);
        Entries =
        [
            .. objects.All.SelectMany(d => Of(d, creatures, artifacts)).Append(Hero)
                .OrderBy(e => e.Category).ThenBy(e => e.GroupOrder).ThenBy(e => e.Group, StringComparer.Ordinal)
                .ThenBy(e => e.Order).ThenBy(e => Texts.Shown(e.Name), Texts.Order),
        ];
        _byId = Entries.ToDictionary(e => e.Id, StringComparer.Ordinal);
    }

    /// <summary>
    /// Every entry: by category, then group (the factions by name with the neutrals last, the slots as a hero wears them, the working
    /// mines before the abandoned ones), then <see cref="BrowserEntry.Order"/>, then name.
    /// </summary>
    public IReadOnlyList<BrowserEntry> Entries { get; }

    private static BrowserEntry Hero => new(BrowserEntry.HeroId, Texts.Line("browse.hero"), BrowserCategory.Heroes, "", null)
    {
        Placement = BrowserPlacement.Hero,
        Words = Split([Texts.Line("browse.words.hero")]),
        Rule = Texts.Line("browse.rule.hero"),
    };

    /// <summary>The category's name as the browser shows it.</summary>
    public static string NameOf(BrowserCategory category) => category switch
    {
        BrowserCategory.Towns => Texts.Line("browse.category.towns"),
        BrowserCategory.Heroes => Texts.Line("browse.category.heroes"),
        BrowserCategory.Monsters => Texts.Line("browse.category.monsters"),
        BrowserCategory.Mines => Texts.Line("browse.category.mines"),
        BrowserCategory.Dwellings => Texts.Line("browse.category.dwellings"),
        BrowserCategory.Treasure => Texts.Line("browse.category.treasure"),
        BrowserCategory.Artifacts => Texts.Line("browse.category.artifacts"),
        BrowserCategory.PowerUps => Texts.Line("browse.category.power-ups"),
        BrowserCategory.Utilities => Texts.Line("browse.category.utilities"),
        BrowserCategory.Banks => Texts.Line("browse.category.banks"),
        BrowserCategory.Events => Texts.Line("browse.category.events"),
        BrowserCategory.Scenery => Texts.Line("browse.category.scenery"),
        _ => throw new ArgumentOutOfRangeException(nameof(category), category, null),
    };

    /// <summary>The category the objects of <paramref name="kind"/> are listed in. Every kind has one.</summary>
    public static BrowserCategory CategoryOf(MapObjectKind kind) => kind switch
    {
        MapObjectKind.Town => BrowserCategory.Towns,
        MapObjectKind.Monster => BrowserCategory.Monsters,
        MapObjectKind.Mine or MapObjectKind.ResourceProvider or MapObjectKind.Deposit => BrowserCategory.Mines,
        MapObjectKind.Dwelling or MapObjectKind.RefugeeCamp => BrowserCategory.Dwellings,
        MapObjectKind.ResourcePile or MapObjectKind.TreasureChest or MapObjectKind.Loot => BrowserCategory.Treasure,
        MapObjectKind.Artifact => BrowserCategory.Artifacts,
        MapObjectKind.Buff or MapObjectKind.Training or MapObjectKind.WitchHut or MapObjectKind.Shrine or MapObjectKind.SkillSchool => BrowserCategory.PowerUps,
        MapObjectKind.CreatureBank => BrowserCategory.Banks,
        MapObjectKind.PandorasBox or MapObjectKind.SeerHut or MapObjectKind.QuestGuard or MapObjectKind.QuestGate or MapObjectKind.Sphinx => BrowserCategory.Events,
        MapObjectKind.Scenery => BrowserCategory.Scenery,
        MapObjectKind.TwoWayGate or MapObjectKind.OneWayGateEntrance or MapObjectKind.OneWayGateExit or MapObjectKind.Marketplace
            or MapObjectKind.Sign or MapObjectKind.Observatory or MapObjectKind.HillFort or MapObjectKind.TownGate
            or MapObjectKind.WarMachineFactory or MapObjectKind.Prison or MapObjectKind.DenOfThieves or MapObjectKind.Sanctuary
            or MapObjectKind.Cartographer or MapObjectKind.ArtifactMerchant or MapObjectKind.SacrificialAltar or MapObjectKind.MagiWindow
            or MapObjectKind.MagiEye or MapObjectKind.KeymasterTent or MapObjectKind.BorderPost or MapObjectKind.MapTavern
            or MapObjectKind.Garrison or MapObjectKind.AstrologersTower or MapObjectKind.Obelisk or MapObjectKind.CombatPlace => BrowserCategory.Utilities,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "The kind has no browser category."),
    };

    /// <summary>The entry of that id; null when the browser has none (a favourite of content that is gone).</summary>
    public BrowserEntry? Find(string id) => _byId.GetValueOrDefault(id);

    /// <summary>
    /// What the Object tool's random variant picks among for <paramref name="entry"/> (ADR-286): the entries of its category and group
    /// placed the same way and of the same order (a creature's or an artifact's tier), <paramref name="entry"/> first and the others in the
    /// catalog's order. An entry with no group (a town, the hero, most utilities) has no variant but itself.
    /// </summary>
    public IReadOnlyList<BrowserEntry> VariantsOf(BrowserEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return entry.Group.Length == 0
            ? [entry]
            : [entry, .. Entries.Where(e => e != entry && e.Category == entry.Category && e.Group == entry.Group && e.Placement == entry.Placement && e.Order == entry.Order)];
    }

    /// <summary>The entries of <paramref name="category"/>, in the catalog's order.</summary>
    public IEnumerable<BrowserEntry> Of(BrowserCategory category) => Entries.Where(e => e.Category == category);

    /// <summary>
    /// The entries that fit what was typed, the best first: every typed word must start a word of the entry's name or one of its search
    /// words, or stand inside the name. A name that starts with the word comes before one that holds it as a later word, then one that
    /// holds it inside a word, then an entry found by its search words only; entries that fit alike keep the catalog's order. With
    /// <paramref name="terrain"/>, only entries that suit it. Nothing typed: every entry.
    /// </summary>
    public IReadOnlyList<BrowserEntry> Search(string query, TerrainType? terrain = null)
    {
        ArgumentNullException.ThrowIfNull(query);
        var words = query.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries); // at any white space
        var found = new List<(BrowserEntry Entry, int Score)>();
        foreach (var entry in Entries)
        {
            if (terrain is { } ground && !entry.Suits(ground))
            {
                continue;
            }

            var total = 0;
            foreach (var word in words)
            {
                if (Score(entry, word) is not { } score)
                {
                    total = -1;
                    break;
                }

                total += score;
            }

            if (total >= 0)
            {
                found.Add((entry, total));
            }
        }

        return [.. found.OrderBy(f => f.Score).Select(f => f.Entry)]; // a stable sort: the catalog's order among equals
    }

    private static int? Score(BrowserEntry entry, string word)
    {
        var name = entry.Name;
        var at = name.IndexOf(word, StringComparison.OrdinalIgnoreCase);
        if (at == 0)
        {
            return 0;
        }

        for (var i = at; i > 0; i = name.IndexOf(word, i + 1, StringComparison.OrdinalIgnoreCase))
        {
            if (!char.IsLetterOrDigit(name[i - 1]))
            {
                return 1;
            }
        }

        return at > 0 ? 2
            : entry.Words.Any(w => w.StartsWith(word, StringComparison.OrdinalIgnoreCase)) ? 3
            : null;
    }

    private static IEnumerable<BrowserEntry> Of(MapObjectDefinition definition, CreatureCatalog creatures, ArtifactCatalog artifacts)
    {
        var category = CategoryOf(definition.Kind);
        switch (definition.Kind)
        {
            case MapObjectKind.Monster:
                foreach (var creature in creatures.All)
                {
                    yield return new($"{definition.Id}/{creature.Id}", Texts.Shown(creature.Name), category, Faction(creature), definition)
                    {
                        Placement = BrowserPlacement.Monster, Creature = creature.Id, Order = creature.Tier, GroupOrder = creature.Town is null ? 1 : 0,
                        Words = Words(category, Faction(creature), Texts.Line("browse.words.monster", ("tier", creature.Tier))),
                        Rule = Texts.Line("browse.rule.monster", ("tier", creature.Tier), ("faction", Faction(creature))),
                    };
                }

                break;
            case MapObjectKind.Dwelling:
                foreach (var creature in creatures.All.Where(c => !creatures.IsUpgrade(c.Id)))
                {
                    yield return new($"{definition.Id}/{creature.Id}", Texts.Line("browse.dwelling", ("creature", creature.Name)), category,
                        Faction(creature), BuiltInMapObjects.DwellingFor(definition, creature.Id))
                    {
                        Placement = BrowserPlacement.Dwelling, Creature = creature.Id, Order = creature.Tier, GroupOrder = creature.Town is null ? 1 : 0,
                        Words = Words(category, Faction(creature), Texts.Line("browse.words.dwelling", ("tier", creature.Tier))),
                        Rule = Texts.Line("browse.rule.dwelling", ("creature", creature.Name), ("tier", creature.Tier)),
                    };
                }

                break;
            case MapObjectKind.Artifact:
                var tier = definition.ArtifactTier!.Value;
                yield return new(definition.Id, Texts.Line("browse.random-artifact", ("tier", tier.NameInSentence())), category,
                    Texts.Line("browse.group.random"), definition)
                {
                    Order = (int)tier,
                    Words = Words(category, Texts.Line("browse.words.random"), tier.Name()),
                    Rule = Texts.Line("browse.rule.random-artifact", ("tier", tier.NameInSentence())),
                };
                foreach (var artifact in artifacts.All.Where(a => a.Tier == tier && !a.IsGrail))
                {
                    yield return new($"{definition.Id}/{artifact.Id}", Texts.Shown(artifact.Name), category, artifact.Slot.Name(), definition)
                    {
                        Placement = BrowserPlacement.Artifact, Artifact = artifact.Id, Order = (int)tier, GroupOrder = 1 + (int)artifact.Slot,
                        Words = Words(category, artifact.Slot.Name(), tier.Name(), artifact.Set ?? "", artifact.IsScroll ? Texts.Line("browse.words.scroll") : ""),
                        Rule = Texts.Line("browse.rule.artifact", ("tier", tier), ("slot", artifact.Slot.NameInSentence())),
                    };
                }

                break;
            case MapObjectKind.Shrine:
                yield return Lesson(definition, category);
                break;
            default:
                yield return new(definition.Id, Texts.Shown(definition.Name), category, GroupOf(definition), definition)
                {
                    Words = Words(category, GroupOf(definition), [.. Extra(definition)]),
                    Rule = RuleOf(definition),
                    GroupOrder = definition.Kind switch
                    {
                        MapObjectKind.ResourceProvider => 1,
                        MapObjectKind.Deposit => 2,
                        MapObjectKind.Mine when definition.Becomes is not null => 3,
                        MapObjectKind.RefugeeCamp => 2, // after the dwellings of the factions and the neutrals
                        _ => 0,
                    },
                };
                break;
        }
    }

    // Keep random-school placements separate from the brush's immediate choice among fixed schools of the same level.
    private static BrowserEntry Lesson(MapObjectDefinition site, BrowserCategory category)
    {
        if (ShrineRules.IsWarcry(site))
        {
            var group = Texts.Line("book.hero-spell-book.warcries");
            return new(site.Id, Texts.Shown(site.Name), category, group, site)
            {
                Order = site.Amount,
                Words = Words(category, group, Texts.Line("browse.words.warcry", ("level", site.Amount))),
                Rule = Texts.Line("browse.rule.warcry", ("calls", AdventureIntel.WarcryLesson(site.Amount))),
            };
        }

        var school = ShrineRules.School(site);
        var name = school is { } magic ? BuiltInSkills.Schools[magic] : Texts.Line("browse.random-school");
        var title = Texts.Line("browse.shrine", ("level", site.Amount), ("school", name));
        var heading = school is null ? Texts.Line("browse.group.random") : Texts.Line("browse.group.shrines");
        return new(site.Id, title, category, heading, site)
        {
            Order = site.Amount,
            Words = Words(category, heading, Texts.Line("browse.words.shrine"),
                school is { } town ? Texts.Shown(BuiltInMapObjects.TownName(town)) : Texts.Line("browse.words.random")),
            Rule = school is null ? Texts.Line("browse.rule.random-shrine", ("level", site.Amount))
                : Texts.Line("browse.rule.shrine", ("level", site.Amount)),
        };
    }

    private static string GroupOf(MapObjectDefinition definition) => definition.Kind switch
    {
        MapObjectKind.Scenery => Pretty(SceneryTable.KindOf(definition)),
        MapObjectKind.Mine => definition.Becomes is null ? Texts.Line("browse.group.mines") : Texts.Line("browse.group.abandoned-mines"),
        MapObjectKind.Deposit => Texts.Line("browse.group.deposits"),
        MapObjectKind.ResourceProvider => Texts.Line("browse.group.providers"),
        _ => "",
    };

    /// <summary>Search words from what the definition says: its kind, its resource, its colour, what a bank pays.</summary>
    private static IEnumerable<string> Extra(MapObjectDefinition definition)
    {
        yield return definition.Kind.Name();
        if (definition.Resource is { } resource)
        {
            yield return resource.Name();
        }

        if (definition.Colour is { } colour)
        {
            yield return colour.Name();
        }

        if (definition.Town is { } town)
        {
            yield return town.Value;
            yield return Texts.Line("browse.words.town");
        }

        if (definition.Bank is { } bank)
        {
            var tiers = CreatureBankRules.Tables[bank];
            foreach (var paid in Enum.GetValues<ResourceType>().Where(r => tiers.Any(t => t.Reward[r] > 0)))
            {
                yield return paid.Name();
            }

            if (tiers.Any(t => t.Artifact is not null))
            {
                yield return Texts.Line("browse.words.artifact");
            }

            yield return Texts.Line("browse.words.guard");
        }

        yield return definition.Kind switch
        {
            MapObjectKind.ResourcePile => Texts.Line("browse.words.resource"),
            MapObjectKind.TreasureChest => Texts.Line("browse.words.chest"),
            MapObjectKind.Loot => Texts.Line("browse.words.loot"),
            MapObjectKind.Mine => Texts.Line("browse.words.mine"),
            MapObjectKind.Deposit => Texts.Line("browse.words.deposit"),
            MapObjectKind.ResourceProvider => Texts.Line("browse.words.provider"),
            MapObjectKind.TwoWayGate or MapObjectKind.OneWayGateEntrance or MapObjectKind.OneWayGateExit => Texts.Line("browse.words.portal"),
            MapObjectKind.TownGate => Texts.Line("browse.words.town-gate"),
            MapObjectKind.Marketplace => Texts.Line("browse.words.marketplace"),
            MapObjectKind.Buff => Texts.Line("browse.words.buff"),
            MapObjectKind.Training => Texts.Line("browse.words.training"),
            MapObjectKind.WitchHut or MapObjectKind.SkillSchool => Texts.Line("browse.words.skill"),
            MapObjectKind.KeymasterTent or MapObjectKind.BorderPost => Texts.Line("browse.words.border"),
            MapObjectKind.SeerHut or MapObjectKind.QuestGuard or MapObjectKind.QuestGate => Texts.Line("browse.words.quest"),
            MapObjectKind.PandorasBox => Texts.Line("browse.words.box"),
            MapObjectKind.Sphinx => Texts.Line("browse.words.riddle"),
            MapObjectKind.Obelisk => Texts.Line("browse.words.obelisk"),
            MapObjectKind.MapTavern => Texts.Line("browse.words.tavern"),
            MapObjectKind.Prison => Texts.Line("browse.words.prison"),
            MapObjectKind.Scenery => Texts.Line("browse.words.scenery"),
            _ => "",
        };
    }

    private static string RuleOf(MapObjectDefinition d) => d.Kind switch
    {
        MapObjectKind.Town => Texts.Line("browse.rule.town"),
        MapObjectKind.ResourcePile => Texts.Line("browse.rule.resource", ("resource", d.Resource!.Value.NameInSentence())),
        MapObjectKind.Mine when d.Becomes is not null => Texts.Line("browse.rule.abandoned-mine", ("min", d.GuardMin), ("max", d.GuardMax)),
        MapObjectKind.Mine => Texts.Line("browse.rule.mine", ("amount", d.DailyYield), ("resource", d.Resource!.Value.NameInSentence())),
        MapObjectKind.Deposit => Texts.Line("browse.rule.deposit", ("resource", d.Resource!.Value.NameInSentence())),
        MapObjectKind.ResourceProvider => Texts.Line("browse.rule.provider"),
        MapObjectKind.TreasureChest => Texts.Line("browse.rule.chest"),
        MapObjectKind.Loot => Texts.Line("browse.rule.loot"),
        MapObjectKind.TwoWayGate => Texts.Line("browse.rule.two-way-gate"),
        MapObjectKind.OneWayGateEntrance => Texts.Line("browse.rule.gate-entrance"),
        MapObjectKind.OneWayGateExit => Texts.Line("browse.rule.gate-exit"),
        MapObjectKind.Marketplace => Texts.Line("browse.rule.marketplace"),
        MapObjectKind.Buff => Texts.Line("browse.rule.buff"),
        MapObjectKind.Training => Texts.Line("browse.rule.training"),
        MapObjectKind.Sign => Texts.Line("browse.rule.sign"),
        MapObjectKind.Observatory => Texts.Line("browse.rule.observatory"),
        MapObjectKind.HillFort => Texts.Line("browse.rule.hill-fort"),
        MapObjectKind.TownGate => Texts.Line("browse.rule.town-gate"),
        MapObjectKind.WarMachineFactory => Texts.Line("browse.rule.war-machines"),
        MapObjectKind.Prison => Texts.Line("browse.rule.prison"),
        MapObjectKind.CreatureBank => Texts.Line("browse.rule.bank"),
        MapObjectKind.DenOfThieves => Texts.Line("browse.rule.den-of-thieves"),
        MapObjectKind.Sanctuary => Texts.Line("browse.rule.sanctuary"),
        MapObjectKind.Scenery => Texts.Line("browse.rule.scenery"),
        MapObjectKind.Cartographer => Texts.Line("browse.rule.cartographer"),
        MapObjectKind.ArtifactMerchant => Texts.Line("browse.rule.artifact-merchant"),
        MapObjectKind.RefugeeCamp => Texts.Line("browse.rule.refugee-camp"),
        MapObjectKind.SacrificialAltar => Texts.Line("browse.rule.altar"),
        MapObjectKind.Sphinx => Texts.Line("browse.rule.sphinx"),
        MapObjectKind.WitchHut => Texts.Line("browse.rule.witch-hut"),
        MapObjectKind.SkillSchool => Texts.Line("browse.rule.skill-school"),
        MapObjectKind.Obelisk => Texts.Line("browse.rule.obelisk"),
        MapObjectKind.CombatPlace => Texts.Line("browse.rule.combat-place"),
        MapObjectKind.MagiWindow => Texts.Line("browse.rule.magi-window"),
        MapObjectKind.MagiEye => Texts.Line("browse.rule.magi-eye"),
        MapObjectKind.KeymasterTent => Texts.Line("browse.rule.keymaster-tent"),
        MapObjectKind.BorderPost => d.Stays ? Texts.Line("browse.rule.border-stays") : Texts.Line("browse.rule.border-goes"),
        MapObjectKind.MapTavern => Texts.Line("browse.rule.map-tavern"),
        MapObjectKind.Garrison => Texts.Line("browse.rule.garrison"),
        MapObjectKind.AstrologersTower => Texts.Line("browse.rule.astrologer"),
        MapObjectKind.PandorasBox => Texts.Line("browse.rule.box"),
        MapObjectKind.SeerHut => Texts.Line("browse.rule.seer-hut"),
        MapObjectKind.QuestGuard => Texts.Line("browse.rule.quest-guard"),
        MapObjectKind.QuestGate => Texts.Line("browse.rule.quest-gate"),
        _ => "",
    };

    private static string Faction(CreatureDefinition creature) => creature.Town is { } town ? Texts.Shown(BuiltInMapObjects.TownName(town)) : Texts.Line("browse.group.neutral");

    /// <summary>The search words of an entry: its category's and group's names and <paramref name="more"/>, as single lower-case words.</summary>
    private static IReadOnlyList<string> Words(BrowserCategory category, string group, params string[] more) =>
        Split([.. more, NameOf(category), group]);

    private static IReadOnlyList<string> Split(IEnumerable<string> words) =>
    [
        .. words.SelectMany(w => w.ToLowerInvariant().Split([' ', '-'], StringSplitOptions.RemoveEmptyEntries))
            .Where(w => w != "and")
            .Distinct(StringComparer.Ordinal),
    ];

    /// <summary><c>dead-tree</c> → <c>Dead tree</c>.</summary>
    private static string Pretty(string id) => id.Length == 0 ? id : char.ToUpperInvariant(id[0]) + id[1..].Replace('-', ' ');
}
