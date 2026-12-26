using EternalWars.Core.Data.Content;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Towns;

namespace EternalWars.Core.Tests.Domain;

public class CreatureTests
{
    [Theory]
    [InlineData(TownIds.Haven)]
    [InlineData(TownIds.Sylvan)]
    [InlineData(TownIds.Academy)]
    [InlineData(TownIds.Necropolis)]
    [InlineData(TownIds.Inferno)]
    [InlineData(TownIds.Dungeon)]
    [InlineData(TownIds.Stronghold)]
    [InlineData(TownIds.SwampBestiary)]
    public void PlayableTowns_HaveNineUpgradeableLines_TwoPerTierAndOneAtTierFive(string town)
    {
        var catalog = CreatureCatalog.Default;
        var lines = catalog.BaseCreaturesOf(town).ToList();

        Assert.Equal(9, lines.Count);
        Assert.Equal([2, 2, 2, 2, 1], Enumerable.Range(1, 5).Select(tier => lines.Count(c => c.Tier == tier)));
        Assert.All(lines, line =>
        {
            Assert.NotNull(line.UpgradesTo);
            var upgrade = catalog.Get(line.UpgradesTo!.Value);
            Assert.Equal((line.Tier, line.Town, line.Size), (upgrade.Tier, upgrade.Town, upgrade.Size));
            Assert.True(upgrade.FightValue > line.FightValue, $"{upgrade.Id} should be stronger than {line.Id}");
        });
        Assert.Equal(18, catalog.All.Count(c => c.Town == town));
    }

    [Fact]
    public void Catalog_RejectsBrokenUpgrades()
    {
        var basic = new CreatureDefinition("x.base", "Base", 2, CreatureSize.Small)
        {
            Health = 10, MinDamage = 1, MaxDamage = 2, Speed = 5, MapSpeed = 5, Initiative = 5, UpgradesTo = "x.up",
        };
        var wrongTier = basic with { Id = "x.up", Tier = 3, UpgradesTo = null };

        Assert.Throws<FormatException>(() => new CreatureCatalog([basic]));
        Assert.Throws<FormatException>(() => new CreatureCatalog([basic, wrongTier]));
        Assert.Throws<FormatException>(() => new CreatureCatalog([basic with { Tier = 6, UpgradesTo = null }]));
    }

    [Fact]
    public void TheBaseOfAnUpgradeTwoLinesShare_IsTheFirstById_WhicheverRowComesFirst()
    {
        var first = new CreatureDefinition("x.a", "A", 2, CreatureSize.Small)
        {
            Health = 10, MinDamage = 1, MaxDamage = 2, Speed = 5, MapSpeed = 5, Initiative = 5, UpgradesTo = "x.up",
        };
        var second = first with { Id = "x.b" };
        var upgrade = first with { Id = "x.up", UpgradesTo = null };

        Assert.Equal(first.Id, new CreatureCatalog([first, second, upgrade]).BaseOf(upgrade.Id));
        Assert.Equal(first.Id, new CreatureCatalog([second, first, upgrade]).BaseOf(upgrade.Id));
    }

    [Fact]
    public void ATownsLines_AreWorkedOutOnce_ReadOnly_AndALayeredCatalogHasItsOwn()
    {
        var catalog = CreatureCatalog.Default;
        var upgrades = catalog.All.Where(d => d.UpgradesTo is not null).Select(d => d.UpgradesTo!.Value).ToHashSet();
        foreach (var town in catalog.All.Select(d => d.Town).OfType<TownTypeId>().Distinct().Append("no-such-town"))
        {
            var lines = catalog.BaseCreaturesOf(town);

            Assert.Equal(catalog.All.Where(d => d.Town == town && !upgrades.Contains(d.Id)).OrderBy(d => d.Tier).ThenBy(d => d.Id), lines);
            Assert.Same(lines, catalog.BaseCreaturesOf(town));
            Assert.Throws<NotSupportedException>(() => ((IList<CreatureDefinition>)lines).Clear());
        }

        var haven = catalog.BaseCreaturesOf(TownIds.Haven);
        var renamed = catalog.With([haven[0] with { Name = "Renamed" }]);
        Assert.Equal("Renamed", renamed.BaseCreaturesOf(TownIds.Haven)[0].Name);
        Assert.NotEqual("Renamed", catalog.BaseCreaturesOf(TownIds.Haven)[0].Name);
    }

    [Fact]
    public void Catalog_TakesAnUpgradeOneTierUp_OnlyInANonPlayableTown()
    {
        CreatureDefinition Line(string town) =>
            new("x.base", "Base", 2, CreatureSize.Small)
            {
                Town = town, Health = 10, MinDamage = 1, MaxDamage = 2, Speed = 5, MapSpeed = 5, Initiative = 5, UpgradesTo = "x.up",
            };
        CreatureCatalog Of(string town, int upgradeTier) =>
            new([Line(town), Line(town) with { Id = "x.up", Tier = upgradeTier, UpgradesTo = null }]);

        Assert.True(Of(TownIds.Conflux, 3).IsUpgrade("x.up"));
        Assert.Throws<FormatException>(() => Of(TownIds.Conflux, 4));
        Assert.Throws<FormatException>(() => Of(TownIds.Conflux, 1));
        Assert.Throws<FormatException>(() => Of(TownIds.Academy, 3));
    }

    [Fact]
    public void Conflux_HasTheWispBecomingTheWorldwatcher_FourSpiritsBecomingElementals_AndTwoElementalLines()
    {
        var catalog = CreatureCatalog.Default;
        var lines = catalog.BaseCreaturesOf(TownIds.Conflux).Select(c => (c.Id.Value, c.Tier, c.UpgradesTo?.Value)).ToList();

        Assert.Equal(
        [
            ("conflux.wisp", 1, "conflux.worldwatcher"),
            ("conflux.air-spirit", 2, "conflux.storm-elemental"),
            ("conflux.earth-spirit", 2, "conflux.earth-elemental"),
            ("conflux.fire-spirit", 2, "conflux.fire-elemental"),
            ("conflux.water-spirit", 2, "conflux.ice-elemental"),
            ("conflux.psychic-elemental", 4, "conflux.magic-elemental"),
            ("conflux.void-elemental", 5, "conflux.energy-elemental"),
        ], lines);
        Assert.All(lines.Where(l => l.Item3 is not null), l =>
        {
            var (line, upgrade) = (catalog.Get(l.Item1), catalog.Get(l.Item3!));
            Assert.Equal(line.Tier is 1 or 2 ? line.Tier + 1 : line.Tier, upgrade.Tier);
            Assert.True(upgrade.FightValue > line.FightValue, $"{upgrade.Id} should be stronger than {line.Id}");
        });
        Assert.Equal(14, catalog.All.Count(c => c.Town == TownIds.Conflux));
    }

    [Fact]
    public void Definitions_RoundTripThroughJson_AndOverrideTheBuiltIns()
    {
        var json = CreatureDefinitionSerializer.Serialize(BuiltInCreatures.All);
        var loaded = CreatureDefinitionSerializer.Deserialize(json);

        Assert.Equal(BuiltInCreatures.All.Count, loaded.Count);
        Assert.All(BuiltInCreatures.All.Zip(loaded), pair =>
        {
            string[] noTags = [];
            CreatureCapability[] noAbilities = [];
            Assert.Equal(pair.First with { Tags = noTags, Capabilities = noAbilities }, pair.Second with { Tags = noTags, Capabilities = noAbilities });
            Assert.Equal(pair.First.Tags, pair.Second.Tags);
            Assert.Equal(pair.First.Capabilities, pair.Second.Capabilities);
        });

        var tougherWolf = CreatureDefinitionSerializer.Deserialize("""
            [ { "id": "neutral.wolf", "name": "Dire wolf", "tier": 1, "size": "Medium", "attack": 9, "defense": 6,
                "minDamage": 4, "maxDamage": 7, "health": 20, "speed": 14, "mapSpeed": 7, "initiative": 13,
                "capabilities": [ { "kind": "PackHunter", "value": 25 } ] } ]
            """);
        var catalog = CreatureCatalog.Default.With(tougherWolf);

        Assert.Equal(("Dire wolf", CreatureSize.Medium, 25), (catalog.Get(BuiltInCreatures.Wolf).Name, catalog.Get(BuiltInCreatures.Wolf).Size,
            catalog.Get(BuiltInCreatures.Wolf).CapabilityValue(CapabilityKind.PackHunter)));
    }

    [Fact]
    public void FightValue_ComesFromTheTable_AndAnEmptyCellFallsBackToTheFormula()
    {
        var header = string.Join(",", CreatureTable.Columns);
        var rows = CreatureTable.Parse($"""
            {header}
            x.tuned,Tuned,,1,Small,,,5,5,2,4,10,6,5,8,,,,999,,,,,,
            x.plain,Plain,,1,Small,,,5,5,2,4,10,6,5,8,,,,,,,,,,
            """);
        var (tuned, plain) = (rows[0], rows[1]);

        Assert.Equal((999, true), (tuned.FightValue, tuned.HasOwnFightValue));
        Assert.Equal((plain.DerivedFightValue, false), (plain.FightValue, plain.HasOwnFightValue));
        Assert.Equal(10 * 6 * 30 / 80, plain.DerivedFightValue);
        Assert.Equal([(999, true), (22, false)], CreatureTable.Parse(CreatureTable.Format(rows)).Select(c => (c.FightValue, c.HasOwnFightValue)));
        Assert.Throws<FormatException>(() => CreatureTable.Parse($"{header}\nx.bad,Bad,,1,Small,,,5,5,2,4,10,6,5,8,,,,-1,,,,,,\n"));
    }

    [Fact]
    public void Growth_MayBeAWholeNumberAndAHalf_OneMoreInTheEvenWeeks()
    {
        // ADR-509: 2.5 is 2 in the odd weeks of the game and 3 in the even ones; no other fraction.
        var header = string.Join(",", CreatureTable.Columns);
        var rows = CreatureTable.Parse($"""
            {header}
            x.half,Half,,4,Large,,,5,5,2,4,10,6,5,8,,,,,2.5,,,,,
            x.whole,Whole,,1,Small,,,5,5,2,4,10,6,5,8,,,,,18,,,,,
            """);
        var (half, whole) = (rows[0], rows[1]);

        Assert.Equal((2, true, 2.5, "2.5"), (half.WeeklyGrowth, half.HalfGrowth, half.AverageGrowth, half.GrowthText));
        Assert.Equal((18, false, "18"), (whole.WeeklyGrowth, whole.HalfGrowth, whole.GrowthText));
        Assert.Equal([2, 3, 2, 3], Enumerable.Range(0, 4).Select(w => half.GrowthIn(new GameDate((w * GameDate.DaysPerWeek) + 3))));
        Assert.Equal(18, whole.GrowthIn(new GameDate(8)));
        Assert.Equal(["2.5", "18"], CreatureTable.Parse(CreatureTable.Format(rows)).Select(c => c.GrowthText));
        Assert.Throws<FormatException>(() => CreatureTable.Parse($"{header}\nx.bad,Bad,,4,Large,,,5,5,2,4,10,6,5,8,,,,,2.3,,,,,\n"));
        Assert.Equal(["2.5"], CreatureCatalog.Default.BaseCreaturesOf(TownIds.Haven).Where(c => c.Tier == 4).Select(c => c.GrowthText).Distinct());
    }

    [Fact]
    public void EveryShippedCreature_HasItsOwnFightValue()
    {
        Assert.All(BuiltInCreatures.All, c => Assert.True(c.HasOwnFightValue, $"{c.Id} has no fight_value"));
    }

    [Fact]
    public void EveryTierIsStrongerThanTheOneBelow_ByAverageValue()
    {
        var playable = new[] { TownIds.Haven, TownIds.Sylvan, TownIds.Academy, TownIds.Necropolis, TownIds.Inferno, TownIds.Dungeon, TownIds.Stronghold, TownIds.SwampBestiary };
        var bases = playable.SelectMany(t => CreatureCatalog.Default.BaseCreaturesOf(t)).ToList();
        var averages = Enumerable.Range(1, 5).Select(tier => bases.Where(c => c.Tier == tier).Average(c => c.FightValue)).ToList();

        Assert.All(averages.Zip(averages.Skip(1)), pair => Assert.True(pair.Second > pair.First * 1.8, $"{pair.First:0} → {pair.Second:0}"));
        Assert.Contains(CreatureCatalog.Default.All, c => c.Town == TownIds.Conflux);
        Assert.True(CreatureCatalog.Default.Get("dragon-utopia.black-dragon").FightValue > 2 * CreatureCatalog.Default.Get(BuiltInCreatures.RedDragon).FightValue);
    }

    [Fact]
    public void TheBestiary_HiresTheShamanLine_AndTheJungleHorrorIsNeutral()
    {
        // ADR-519
        var catalog = CreatureCatalog.Default;
        var shaman = catalog.Get("swamp-bestiary.shaman");
        var horror = catalog.Get("neutral.jungle-horror");

        Assert.Equal((TownIds.SwampBestiary, 2, CreatureCategory.A, "swamp-bestiary.witch-doctor"), (shaman.Town, shaman.Tier, shaman.Category, shaman.UpgradesTo?.Value));
        Assert.Null(horror.Town);
        Assert.Equal((2, CreatureCategory.None, "neutral.jungle-terror"), (horror.Tier, horror.Category, horror.UpgradesTo?.Value));
        Assert.Equal(["Basilisk", "Gorgon", "Hydra", "Kappa", "Lizardman", "Mantis", "Owlbear", "Shaman", "Wyvern"],
            catalog.BaseCreaturesOf(TownIds.SwampBestiary).Select(c => c.Name).Order(StringComparer.Ordinal));
        Assert.All(new[] { "swamp-bestiary.mudjaw", "swamp-bestiary.murrok" }, id => Assert.Equal(shaman.Id, HeroCatalog.Default.Get(new HeroTypeId(id)).PreferredCreature));
        Assert.Equal("offense.archery", HeroCatalog.Default.Get(new HeroTypeId("swamp-bestiary.mudjaw")).Specialty.Target);
        Assert.Equal("rage.second", HeroCatalog.Default.Get(new HeroTypeId("swamp-bestiary.murrok")).Specialty.Target);
        Assert.Equal("Bestiary", BuiltInMapObjects.TownName(new TownTypeId(TownIds.SwampBestiary)));
        Assert.Equal("Dragon Utopia", BuiltInMapObjects.TownName(new TownTypeId(TownIds.DragonUtopia)));
    }

    [Fact]
    public void ShippedTable_RosterChanges_FromTheDesignNotes()
    {
        var catalog = CreatureCatalog.Default;
        var wyvern = catalog.Get(BuiltInCreatures.Wyvern);

        Assert.Equal((TownIds.SwampBestiary, 4, "swamp-bestiary.wyvern-monarch"), (wyvern.Town, wyvern.Tier, wyvern.UpgradesTo));
        Assert.True(catalog.Get(wyvern.UpgradesTo!.Value).FightValue > wyvern.FightValue);
        Assert.Equal((TownIds.DragonUtopia, "dragon-utopia.royal-haspid"), (catalog.Get("dragon-utopia.haspid").Town, catalog.Get("dragon-utopia.haspid").UpgradesTo));
        Assert.Equal((2, 3), (catalog.Get("necropolis.wight").Tier, catalog.Get("necropolis.death-weaver").Tier));
        Assert.Equal(["Moon Doe", "Unicorn", "Dwarf", "Dwarf Defender", "Serpent Fly"],
            new[] { "sylvan.moon-doe", "sylvan.unicorn", "academy.dwarf", "academy.dwarf-defender", "swamp-bestiary.serpent-fly" }.Select(id => catalog.Get(id).Name));
        Assert.DoesNotContain(catalog.All, c => c.Id.Value.StartsWith("neutral.", StringComparison.Ordinal) && c.Name.Contains("Dwarf", StringComparison.Ordinal));
        Assert.Equal([CapabilityKind.Cleave], catalog.Get("dragon-utopia.dragonyte").Capabilities.Select(c => c.Kind));
        Assert.Null(catalog.Get("neutral.efreet").Town);
        Assert.Null(catalog.Get("neutral.golden-golem").Town);
        Assert.All(new[] { "dungeon.dark-raider", "dungeon.grim-raider" }, id => Assert.False(catalog.Get(id).IsRanged));
        Assert.All(new[] { "dungeon.shadow-horror", "dungeon.shadow-reaper" }, id =>
        {
            var shadow = catalog.Get(id);
            Assert.False(shadow.IsFlying || shadow.Has(CapabilityKind.Breath) || shadow.HasTag(CreatureTags.Dragon), id);
        });
    }

    [Theory]
    [InlineData(TownIds.Haven)]
    [InlineData(TownIds.Sylvan)]
    [InlineData(TownIds.Academy)]
    [InlineData(TownIds.Necropolis)]
    [InlineData(TownIds.Inferno)]
    [InlineData(TownIds.Dungeon)]
    [InlineData(TownIds.Stronghold)]
    [InlineData(TownIds.SwampBestiary)]
    public void PlayableTowns_HaveAClassAAndAClassBLinePerTierOneToFour_AndUpgradesShareTheirCategory(string town)
    {
        var catalog = CreatureCatalog.Default;
        var lines = catalog.BaseCreaturesOf(town).ToList();

        foreach (var tier in Enumerable.Range(1, 4))
        {
            Assert.Equal([CreatureCategory.A, CreatureCategory.B], lines.Where(l => l.Tier == tier).Select(l => l.Category).Order());
        }

        Assert.All(lines.Where(l => l.Tier == 5), l => Assert.Equal(CreatureCategory.None, l.Category));
        Assert.All(lines, l => Assert.Equal(l.Category, catalog.Get(l.UpgradesTo!.Value).Category));
    }

    [Fact]
    public void OnlyThePlayableTownsLinesAreCategorised()
    {
        Assert.All(CreatureCatalog.Default.All.Where(c => c.Town?.Value is null or TownIds.Conflux or TownIds.DragonUtopia),
            c => Assert.Equal(CreatureCategory.None, c.Category));
        Assert.Equal(CreatureCategory.A, CreatureCatalog.Default.Get("sylvan.moon-doe").Category);
        Assert.Equal(CreatureCategory.B, CreatureCatalog.Default.Get("academy.dwarf").Category);
    }

    [Fact]
    public void ShippedTable_HasNoCopyPastedStatLines()
    {
        // An upgrade whose ability is the whole upgrade has its base's stats (ADR-507); it differs in what it can do.
        var duplicates = BuiltInCreatures.All
            .GroupBy(c => (c.Attack, c.Defense, c.MinDamage, c.MaxDamage, c.Health, c.Speed, c.Initiative, c.Shots))
            .Where(g => g.Count() > 1 && !IsUpgradeByAbility(g.ToList()))
            .Select(g => string.Join(" = ", g.Select(c => c.Id)))
            .ToList();

        Assert.Empty(duplicates);
    }

    private static bool IsUpgradeByAbility(List<CreatureDefinition> same) =>
        same is [var a, var b] && (a.UpgradesTo == b.Id || b.UpgradesTo == a.Id) && !a.Capabilities.SequenceEqual(b.Capabilities);

    [Fact]
    public void Table_RoundTripsEveryBuiltInCreature()
    {
        var text = CreatureTable.Format(BuiltInCreatures.All, c => $"note, with \"quotes\" for {c.Name}");
        var loaded = CreatureTable.Parse(text);

        Assert.Equal(BuiltInCreatures.All.Count, loaded.Count);
        Assert.All(BuiltInCreatures.All.Zip(loaded), pair =>
        {
            Assert.Equal(pair.First with { Tags = [], Capabilities = [] }, pair.Second with { Tags = [], Capabilities = [] });
            Assert.Equal(pair.First.Tags, pair.Second.Tags);
            Assert.Equal(pair.First.Capabilities, pair.Second.Capabilities);
        });
    }

    [Fact]
    public void Table_AcceptsExcelStyleSemicolons_AnyColumnOrder_AndExtraColumns()
    {
        var text = "﻿sep=;\r\n" +
                   "Name;ID;tier;size;attack;defense;min_damage;max_damage;health;speed;map_speed;initiative;shots;gold;resources;capabilities;my formula\r\n" +
                   "Wolf;neutral.wolf;1;small;6;4;3;5;12;14;7;13;;60;crystal 1;\"Flying; PackHunter 20%; Caster howl x2\";=A2*2\r\n" +
                   ";;;;;;;;;;;;;;;;\r\n";

        var wolf = Assert.Single(CreatureTable.Parse(text));

        Assert.Equal(("neutral.wolf", "Wolf", CreatureSize.Small, 0, null), (wolf.Id, wolf.Name, wolf.Size, wolf.Shots, wolf.Town));
        Assert.Equal(new ResourceSet(Gold: 60, Crystal: 1), wolf.Cost);
        Assert.Equal([new(CapabilityKind.Flying), new(CapabilityKind.PackHunter, 20), new(CapabilityKind.Caster, 2, "howl")], wolf.Capabilities);
    }

    [Theory]
    [InlineData("haven.x,X,2,Small,1,1,1,1,1,1,1,1,Flyng", "Line 2, column 'capabilities': unknown capability 'Flyng'")]
    [InlineData("haven.x,X,2,Small,1,1,1,1,ten,1,1,1,", "Line 2, column 'health': 'ten' is not a whole number")]
    [InlineData("haven.x,X,2,Huge,1,1,1,1,1,1,1,1,", "Line 2, column 'size'")]
    [InlineData("haven.x,X,7,Small,1,1,1,1,1,1,1,1,", "Line 2: Creature 'haven.x' has tier 7")]
    public void Table_ReportsTheLineAndColumnOfABadCell(string row, string expected)
    {
        const string header = "id,name,tier,size,attack,defense,min_damage,max_damage,health,speed,map_speed,initiative,capabilities\n";

        var error = Assert.Throws<FormatException>(() => CreatureTable.Parse(header + row));

        Assert.StartsWith(expected, error.Message);
    }

    [Fact]
    public void Table_NeedsTheCoreColumns()
    {
        var error = Assert.Throws<FormatException>(() => CreatureTable.Parse("id,name\nx,X\n"));

        Assert.Contains("tier", error.Message);
    }

    [Theory]
    [InlineData("stronghold.wolf-rider", 2, CreatureCategory.B, 8)]
    [InlineData("stronghold.wolf-raider", 2, CreatureCategory.B, 8)]
    [InlineData("stronghold.centaur", 3, CreatureCategory.A, 5)]
    [InlineData("stronghold.centaur-warchief", 3, CreatureCategory.A, 5)]
    public void StrongholdWolfRidersAreTierTwo_AndCentaursTierThree(string id, int tier, CreatureCategory category, int growth)
    {
        // ADR-295: the owner swapped the two lines; each took the other's tier, class and numbers.
        var creature = CreatureCatalog.Default.Get(id);

        Assert.Equal(tier, creature.Tier);
        Assert.Equal(category, creature.Category);
        Assert.Equal(growth, creature.WeeklyGrowth);
    }
}
