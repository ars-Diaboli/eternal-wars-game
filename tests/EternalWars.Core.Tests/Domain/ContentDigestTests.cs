using System.Collections;
using System.Globalization;
using System.Reflection;
using EternalWars.Core.Domain.Artifacts;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Magic;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;

namespace EternalWars.Core.Tests.Domain;

/// <summary>The fingerprint of the tables a game plays with (<see cref="ContentDigest"/>, ADR-780): every number a rule reads changes it, texts and looks do not.</summary>
public class ContentDigestTests
{
    private static readonly string Shipped = ContentDigest.Of(ContentCatalogs.Default);

    /// <summary>One changed value in each of the tables.</summary>
    public static TheoryData<string, ContentCatalogs> Changes => new()
    {
        { "a shared building's price", new(buildings: BuildingsWith(l => l is { Town: null, Building.Value: BuiltInBuildings.Tavern }, l => l with { Cost = l.Cost with { Gold = l.Cost.Gold + 5 } })) },
        { "a town's own building's price", new(buildings: BuildingsWith(l => l is { Town: "haven", Level: > 0 }, l => l with { Cost = l.Cost with { Lumber = l.Cost.Lumber + 1 } })) },
        { "what a building needs", new(buildings: BuildingsWith(l => l.Requires.Count > 0, l => l with { Requires = [] })) },
        { "a creature's attack", new(creatures: new(First(BuiltInCreatures.All, _ => true, c => c with { Attack = c.Attack + 1 }))) },
        { "a creature's price", new(creatures: new(First(BuiltInCreatures.All, _ => true, c => c with { Cost = c.Cost with { Gold = c.Cost.Gold + 1 } }))) },
        { "a creature's ability", new(creatures: new(First(BuiltInCreatures.All, c => c.Capabilities.Count > 0, c => c with { Capabilities = [] }))) },
        { "a hero's starting skills", new(heroes: new(First(BuiltInHeroes.All, h => h.StartingSkills.Count > 0, h => h with { StartingSkills = new Dictionary<SkillId, SkillLevel>() }))) },
        { "a hero's specialty", new(heroes: new(First(BuiltInHeroes.All, h => h.Specialty.Kind == SpecialtyKind.Resource, h => h with { Specialty = h.Specialty with { Amount = h.Specialty.Amount + 1 } }))) },
        { "an artifact's effect", new(artifacts: new(First(ArtifactCatalog.Default.All, a => a is { Effects.Count: 1, IsScroll: false }, a => a with { Effects = [a.Effects[0] with { Value = a.Effects[0].Value + 1 }] }), ArtifactCatalog.Default.Sets)) },
        { "an artifact set's bonus", new(artifacts: new(ArtifactCatalog.Default.All, First(ArtifactCatalog.Default.Sets, _ => true, s => s with { Bonus = [] }))) },
        { "a spell's mana", new(artifacts: SpellsWith(_ => true, s => s with { Mana = s.Mana + 1 })) },
        { "a spell's third rank", new(artifacts: SpellsWith(s => s.Rank3 is not null, s => s with { Rank3 = s.Rank3! with { Amount = s.Rank3.Amount + 1 } })) },
        { "a spell's options", new(artifacts: SpellsWith(s => s.Effect?.Options is DamageOptions { Chain: > 0 }, s => s with { Effect = s.Effect! with { Options = (DamageOptions)s.Effect.Options! with { Chain = 9 } } })) },
        { "a mine's yield", new(objects: ObjectsWith(o => o.Kind == MapObjectKind.Mine, o => o with { DailyYield = o.DailyYield + 1 })) },
        { "a map object's shape", new(objects: ObjectsWith(o => o.Kind == MapObjectKind.Mine, o => o with { Footprint = new Footprint(["BBBBB", "BBVBB"]) })) },
        { "a terrain's cost", new(terrains: TerrainCatalog.Default.With([TerrainCatalog.Default.Get(TerrainType.Snow) with { Cost = 210 }])) },
    };

    [Theory]
    [MemberData(nameof(Changes), DisableDiscoveryEnumeration = true)]
    public void OneChangedValue_InAnyTable_ChangesTheDigest(string what, ContentCatalogs content) =>
        Assert.True(Shipped != ContentDigest.Of(content), what);

    [Fact]
    public void TheSameTables_ReadAgain_GiveTheSameDigest_WhateverTheirLineEndsAndOrder()
    {
        Assert.Matches("^[0-9A-F]{16}$", Shipped);

        var unix = BuiltInBuildings.EmbeddedTable().ReplaceLineEndings("\n");
        var again = new ContentCatalogs(
            new CreatureCatalog(CreatureTable.Parse(BuiltInCreatures.EmbeddedTable()).Reverse()),
            new HeroCatalog(HeroTable.Parse(BuiltInHeroes.EmbeddedTable()).Reverse()),
            new BuildingCatalog(BuildingTable.Parse(unix)));
        var windows = new ContentCatalogs(buildings: new BuildingCatalog(BuildingTable.Parse(unix.ReplaceLineEndings("\r\n"))));

        Assert.Equal(Shipped, ContentDigest.Of(again));
        Assert.Equal(Shipped, ContentDigest.Of(windows));
    }

    [Fact]
    public void TheDigest_IncludesPerLineDwellingCells_EvenWhenTheCatalogEntryIsRenamed()
    {
        var renamed = new ContentCatalogs(objects: ObjectsWith(o => o.Id == BuiltInMapObjects.Dwelling, o => o with { Name = "Renamed" }));
        Assert.Equal(Shipped, ContentDigest.Of(renamed));
        var layouts = ContentDigest.Describe(renamed).Split('\n').Where(row => row.StartsWith("dwelling ", StringComparison.Ordinal));
        Assert.Contains(layouts, row => row.Contains(BuiltInCreatures.Archer, StringComparison.Ordinal) && row.Contains("\"BB\";\"BA\"", StringComparison.Ordinal));
    }

    [Fact]
    public void ShownTextsAndLooks_AreLeftOut()
    {
        var content = new ContentCatalogs(
            creatures: new(First(BuiltInCreatures.All, _ => true, c => c with { Name = "Another name" })),
            heroes: new(First(BuiltInHeroes.All, h => h.Figure == HeroFigure.Male, h => h with { Name = "Another name", Figure = HeroFigure.Female })),
            buildings: BuildingsWith(l => l.Kind == BuildingKind.Core, l => l with { Name = "Another name", Kind = BuildingKind.Unique }),
            artifacts: new(
                First(ArtifactCatalog.Default.All, _ => true, a => a with { Name = "Another name", Notes = "Another story" }),
                First(ArtifactCatalog.Default.Sets, _ => true, s => s with { Name = "Another name", Notes = "Another story" }),
                new SpellCatalog(First(SpellCatalog.Default.All, _ => true, s => s with { Name = "Another name", Notes = "Another story" }))),
            objects: ObjectsWith(o => o.Dressing == SceneryTreatment.None, o => o with { Name = "Another name", Dressing = SceneryTreatment.Wood }));

        Assert.Equal(Shipped, ContentDigest.Of(content));
    }

    /// <summary>Two computers with other languages of Windows: some write a minus or a digit of their own.</summary>
    [Theory]
    [InlineData("sv-SE")]
    [InlineData("fa-IR")]
    [InlineData("tr-TR")]
    public void TheComputersLanguage_DoesNotMatter(string culture)
    {
        var expected = ContentDigest.Describe(ContentCatalogs.Default);
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
            Assert.Equal(expected, ContentDigest.Describe(ContentCatalogs.Default));
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    /// <summary>
    /// The digest writes the public properties that can be set. A field that no written property keeps could be a rule's number two builds differ in
    /// unseen: it is a text or a look, or worked out from the others, and named here, or it needs a property.
    /// </summary>
    [Fact]
    public void EveryFieldOfTheDefinitions_IsWritten_OrNamedHereAsOneNoRuleMisses()
    {
        string[] notWritten =
        [
            "ArtifactDefinition.<Name>k__BackingField",
            "ArtifactDefinition.<Notes>k__BackingField",
            "ArtifactSetDefinition.<Name>k__BackingField",
            "ArtifactSetDefinition.<Notes>k__BackingField",
            "BuildingLevel.<Kind>k__BackingField",
            "BuildingLevel.<Name>k__BackingField",
            "CreatureDefinition.<Name>k__BackingField",
            "CreatureDefinition._capabilities", // written as Capabilities
            "CreatureDefinition._capabilityKinds", // worked out from them
            "CreatureDefinition._fightValue", // written as FightValue
            "HeroDefinition.<Figure>k__BackingField",
            "HeroDefinition.<Name>k__BackingField",
            "MapObjectDefinition.<Dressing>k__BackingField",
            "MapObjectDefinition.<Name>k__BackingField",
            "SpellDefinition.<Name>k__BackingField",
            "SpellDefinition.<Notes>k__BackingField",
        ];
        var types = new HashSet<Type>();
        var content = ContentCatalogs.Default;
        IEnumerable[] tables =
        [
            content.Creatures.All, content.Heroes.All, content.Artifacts.All, content.Artifacts.Sets, content.Spells.All, content.Objects.All, content.Terrains.All,
            content.Buildings.TownTypes.SelectMany(t => content.Buildings.For(t).Buildings.Select(b => content.Buildings.For(t).Get(b, 1))),
        ];
        foreach (var row in tables.SelectMany(t => t.Cast<object>()))
        {
            Reach(row, types);
        }

        Assert.Contains(typeof(DamageOptions), types);
        Assert.Contains(typeof(BuildingGrowth), types);
        var unseen = types
            .SelectMany(t => FieldsOf(t).Select(f => (Type: t, Field: f)))
            .Where(x => !ContentDigest.PropertiesOf(x.Type).Any(p => x.Field.Name == $"<{p.Name}>k__BackingField"))
            .Select(x => $"{x.Type.Name}.{x.Field.Name}");
        Assert.Equal(notWritten.Order(StringComparer.Ordinal), unseen.Order(StringComparer.Ordinal));
    }

    /// <summary>The definition types a value holds, itself included; a footprint is written by its rows, an id by its string.</summary>
    private static void Reach(object? value, HashSet<Type> types)
    {
        switch (value)
        {
            case null or string or bool or IFormattable or Footprint:
                return;
            case IDictionary entries:
                foreach (DictionaryEntry entry in entries)
                {
                    Reach(entry.Key, types);
                    Reach(entry.Value, types);
                }

                return;
            case IEnumerable items:
                foreach (var item in items)
                {
                    Reach(item, types);
                }

                return;
        }

        if (ContentDigest.IsContentId(value.GetType()))
        {
            return;
        }

        types.Add(value.GetType());
        foreach (var property in ContentDigest.PropertiesOf(value.GetType()))
        {
            Reach(property.GetValue(value), types);
        }
    }

    private static IEnumerable<FieldInfo> FieldsOf(Type type)
    {
        for (var t = type; t is not null && t != typeof(object) && t != typeof(ValueType); t = t.BaseType)
        {
            foreach (var field in t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
            {
                yield return field;
            }
        }
    }

    /// <summary>The rows with the first that <paramref name="fits"/> changed.</summary>
    private static List<T> First<T>(IEnumerable<T> rows, Func<T, bool> fits, Func<T, T> change)
        where T : notnull
    {
        var list = rows.ToList();
        var index = list.FindIndex(r => fits(r));
        Assert.True(index >= 0, $"No {typeof(T).Name} fits.");
        list[index] = change(list[index]);
        return list;
    }

    private static BuildingCatalog BuildingsWith(Func<BuildingLevel, bool> fits, Func<BuildingLevel, BuildingLevel> change) =>
        new(First(BuildingTable.Parse(BuiltInBuildings.EmbeddedTable()), fits, change));

    private static ArtifactCatalog SpellsWith(Func<SpellDefinition, bool> fits, Func<SpellDefinition, SpellDefinition> change) =>
        new(ArtifactCatalog.Default.All, ArtifactCatalog.Default.Sets, new SpellCatalog(First(SpellCatalog.Default.All, fits, change)));

    private static MapObjectCatalog ObjectsWith(Func<MapObjectDefinition, bool> fits, Func<MapObjectDefinition, MapObjectDefinition> change) =>
        new(First(MapObjectCatalog.Default.All, fits, change));
}
