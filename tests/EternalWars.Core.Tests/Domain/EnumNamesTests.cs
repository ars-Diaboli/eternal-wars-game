using EternalWars.Core.Data.Maps;
using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Info;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Generation;

namespace EternalWars.Core.Tests.Domain;

/// <summary>The names of the game's enum values in the text table (ADR-496), and the lines that name them.</summary>
[Trait("Category", "Guard")]
public sealed class EnumNamesTests
{
    /// <summary>The enums of the editor's UI, which the tests cannot load; the type, not its values, is all that is checked of them.</summary>
    private static readonly string[] OfTheUi = ["height-action", "inspector-part"];

    private static TextTable English => TextCatalog.BuiltIn.Table(TextCatalog.English);

    /// <summary>An enum the table names is named whole: a new value without its line, or a line whose value is gone, shows here.</summary>
    [Fact]
    public void AnEnumTheTableNames_HasALineForEachValue_AndNoOther()
    {
        var types = new[] { typeof(GameDate).Assembly, typeof(MapConverter).Assembly, typeof(MapGenerator).Assembly }
            .SelectMany(a => a.GetTypes()).Where(t => t.IsEnum).ToLookup(TypeKey);
        var named = English.Keys.Where(k => k.StartsWith(EnumNames.Prefix, StringComparison.Ordinal)).GroupBy(k => k.Split('.')[1]).ToList();

        Assert.True(named.Count > 30, $"only {named.Count} enums are named");
        Assert.All(named.Where(n => !OfTheUi.Contains(n.Key)), group =>
        {
            var type = Assert.Single(types[group.Key]);
            Assert.Equal(Enum.GetNames(type).Select(v => EnumNames.KeyOf(type, v)).Order(), group.Order());
        });
    }

    [Fact]
    public void AValue_IsNamedByItsLine_AndByItsOwnWords_WithoutOne()
    {
        Assert.Equal("name.terrain-type.forest-floor", EnumNames.Key(TerrainType.ForestFloor));
        Assert.Equal("Forest floor", TerrainType.ForestFloor.Name());
        Assert.Equal("forest floor", TerrainType.ForestFloor.NameInSentence());
        Assert.Equal("Pandora's box", MapObjectKind.PandorasBox.Name());
        Assert.Equal("Spell Power", PrimaryStat.SpellPower.Name());
        Assert.Equal("AI start", ZoneType.AiStart.NameInSentence()); // an abbreviation keeps its capitals
        Assert.Equal("Not enough movement points", MoveResult.NotEnoughMovementPoints.Name()); // no line of its own
    }

    /// <summary>The state digest writes a value by its name in the code, whatever its line says (<see cref="KeyedLine.Canonical"/>).</summary>
    [Fact]
    public void AValuesNameInTheCode_IsFoundFromItsKey_AndFromNoOther()
    {
        Assert.All(
            [
                .. Enum.GetValues<PrimaryStat>().Cast<Enum>(), .. Enum.GetValues<ResourceType>().Cast<Enum>(), .. Enum.GetValues<SkillLevel>().Cast<Enum>(),
                .. Enum.GetValues<WarMachineSlot>().Cast<Enum>(),
            ],
            value => Assert.Equal(value.ToString(), EnumNames.CodeName(EnumNames.KeyOf(value.GetType(), value.ToString()))));
        Assert.Null(EnumNames.CodeName("common.as-written"));

        var line = KeyedLine.Of("event.gain.stat", ("amount", "+1"), ("stat", PrimaryStat.SpellPower));
        Assert.Equal(("+1 Spell Power", "+1 SpellPower"), (line.Text, line.Canonical));
    }

    [Fact]
    public void ALine_NamesAnEnumAndADateAmongItsArguments_InItsLanguage()
    {
        var catalog = TextCatalog.BuiltIn.With([
            TextTable.Parse("key,other\ntest.line,{resource} on {date}\n", "en"),
            TextTable.Parse("key,other\ntest.line,{resource} am {date}\nname.resource-type.gold,Goldstücke\ndate.full,Tag {day} in Woche {week} des Monats {month}\n", "de"),
        ]);
        (string, object?)[] arguments = [("resource", ResourceType.Gold), ("date", new GameDate(9))];

        Assert.Equal("Gold on Month 1, Week 2, Day 2", catalog.Line("en", "test.line", null, arguments));
        Assert.Equal("Goldstücke am Tag 2 in Woche 2 des Monats 1", catalog.Line("de", "test.line", null, arguments));
    }

    /// <summary>A line with a form for one thing says how many in the form for several, or its count would be lost; one line names them all.</summary>
    [Fact]
    public void ALineWithAFormForOne_CountsInTheOther()
    {
        var counted = English.Keys.Where(k => English.Forms(k)!.ContainsKey(PluralForm.One)).ToList();

        Assert.True(counted.Count > 50, $"only {counted.Count} lines count");
        Assert.All(counted.Where(k => k != "card.battle-elsewhere"), key => Assert.Contains("count", TextTable.ArgumentsOf(English.Forms(key)![PluralForm.Other])));
    }

    [Fact]
    public void TheEnglishOfAShownText_IsFoundFromItsKey_AndFromItsLine()
    {
        var catalog = TextCatalog.BuiltIn.With([TextTable.Parse("key,other\nmenu.quit,Beenden\n", "de")]);

        Assert.Equal("Quit", catalog.EnglishOf("de", "menu.quit"));
        Assert.Equal("Quit", catalog.EnglishOf("de", "Beenden"));
        Assert.Equal("Griffin", catalog.EnglishOf("de", "Griffin"));
    }

    /// <summary>The information windows' numbers are told by <see cref="InfoStat"/>, never by their words (ADR-471).</summary>
    [Fact]
    public void AnInformationLine_KeepsItsNumbersApartFromItsWords()
    {
        var line = InfoLine.Of(InfoPart.Of(InfoStat.Attack, "5"), InfoPart.Of(InfoStat.SpellPower, "2"), "and more");

        Assert.Equal("Attack 5   Spell Power 2   and more", line.Text);
        Assert.Equal([InfoStat.Attack, InfoStat.SpellPower, null], line.Parts.Select(p => p.Stat));
        Assert.Equal(["5", "2", ""], line.Parts.Select(p => p.Value));
        InfoLine sentence = "Moves nothing.";
        Assert.Equal((InfoStat?)null, Assert.Single(sentence.Parts).Stat);
    }

    private static string TypeKey(Type type) => EnumNames.KeyOf(type, "x").Split('.')[1];
}
