using System.Globalization;
using System.Text.RegularExpressions;
using EternalWars.Core.Data.Settings;
using EternalWars.Core.Domain.Achievements;
using EternalWars.Core.Domain.Artifacts;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Magic;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Settings;

namespace EternalWars.Core.Tests.Domain;

/// <summary>
/// The localisation pipeline (ADR-496): the text tables and their checks, the plural rules, the fallbacks, the pseudo-language, and that every
/// key the code names is in the English table. The tests read the catalog directly; <see cref="ShownLanguageTests"/> sets the language.
/// </summary>
[Trait("Category", "Guard")]
public sealed partial class LocalisationTests
{
    private static TextTable English => TextCatalog.BuiltIn.Table(TextCatalog.English);

    [Fact]
    public void EveryKeyTheSourcesName_IsInTheEnglishTable()
    {
        var missing = new List<string>();
        var named = 0;
        foreach (var file in Sources())
        {
            foreach (Match match in KeyCall().Matches(File.ReadAllText(file)))
            {
                named++;
                var key = match.Groups["key"].Value;
                if (!English.Has(key))
                {
                    missing.Add($"{Path.GetFileName(file)}: {key}");
                }
            }
        }

        Assert.True(named > 3_000, $"only {named} keys found in the sources");
        Assert.Empty(missing);
    }

    [Fact]
    public void TheKeysMadeFromIds_AreInTheEnglishTable()
    {
        Assert.All(AchievementCatalog.All, a =>
        {
            Assert.True(English.Has(a.NameKey), a.NameKey);
            Assert.True(English.Has(a.DescriptionKey), a.DescriptionKey);
        });
        Assert.All(Enum.GetValues<AtmospherePreset>(), a => Assert.True(English.Has(Atmospheres.CaptionKey(a)), a.ToString()));
        Assert.All(Enum.GetValues<ChronicleMetric>(), m => Assert.True(English.Has(ChronicleSeries.TitleKey(m)), m.ToString()));
        Assert.Equal("Victor", AchievementCatalog.Find("victor")!.Name);
        Assert.Equal("Army strength", ChronicleSeries.Title(ChronicleMetric.Army));
    }

    [Fact]
    public void NoTextOnTheScreens_HoldsANoteForDevelopers()
    {
        IEnumerable<(string Where, string Text)> shown =
        [
            .. TextCatalog.BuiltIn.Languages.Select(TextCatalog.BuiltIn.Table)
                .SelectMany(table => table.Keys.SelectMany(key => table.Forms(key)!.Values.Select(text => ($"{table.Language} {key}", text)))),
            .. BuiltInSkills.All.Select(s => (s.Id.Value, s.Description)),
            .. ArtifactCatalog.Default.All.Select(a => (a.Id.Value, a.Notes)),
            .. ArtifactCatalog.Default.Sets.Select(s => (s.Id, s.Notes)),
            .. SpellCatalog.Default.All.Select(s => (s.Id.Value, s.Notes)),
        ];
        Assert.Empty(shown.Where(s => DeveloperNote().IsMatch(s.Text)).Select(s => $"{s.Where}: {s.Text}"));
    }

    /// <summary>
    /// The number of a decision or question ("ADR-122", "MAG-2"), a class in brackets ("(ManaRules)"), or where a draft stands ("working title",
    /// "Phase 5", "sandbox").
    /// </summary>
    [GeneratedRegex(@"\b[A-Z]{2,5}-\d|\([A-Z][a-z]+[A-Z]\w*\)|[a-z]Rules\b|\b[Ww]orking title\b|\bPhase \d|\bsandbox\b")]
    private static partial Regex DeveloperNote();

    [Fact]
    public void EveryBuiltInTable_UsesTheSameArgumentsAsEnglish_AndOnlyItsKeys()
    {
        foreach (var language in TextCatalog.BuiltIn.Languages)
        {
            var table = TextCatalog.BuiltIn.Table(language);
            foreach (var key in table.Keys)
            {
                Assert.True(English.Has(key), $"{language}: {key} is not in English");
                var expected = English.Forms(key)!.Values.SelectMany(TextTable.ArgumentsOf).Where(a => a != "count").ToHashSet();
                foreach (var (form, line) in table.Forms(key)!)
                {
                    var arguments = TextTable.ArgumentsOf(line).Where(a => a != "count").ToHashSet();
                    Assert.True(expected.SetEquals(arguments), $"{language}: {key} ({form}) has {{{string.Join("}, {", arguments)}}}, English {{{string.Join("}, {", expected)}}}");
                }
            }
        }
    }

    [Fact]
    public void TheCatalog_ListsEnglishFirst_ThePseudoLanguageLast_AndNamesThem()
    {
        var languages = TextCatalog.BuiltIn.Languages;

        Assert.Equal(TextCatalog.English, languages[0]);
        Assert.Equal(TextCatalog.Pseudo, languages[^1]);
        Assert.Equal("English", TextCatalog.BuiltIn.Line(TextCatalog.English, "language.name", null, []));
        Assert.True(English.Count > 150);
    }

    [Theory]
    [InlineData("en", 1, PluralForm.One)]
    [InlineData("en", 0, PluralForm.Other)]
    [InlineData("en", 2, PluralForm.Other)]
    [InlineData("de-AT", 1, PluralForm.One)]
    [InlineData("fr", 0, PluralForm.One)]
    [InlineData("fr", 1, PluralForm.One)]
    [InlineData("fr", 2, PluralForm.Other)]
    [InlineData("ru", 1, PluralForm.One)]
    [InlineData("ru", 21, PluralForm.One)]
    [InlineData("ru", 11, PluralForm.Many)]
    [InlineData("ru", 3, PluralForm.Few)]
    [InlineData("ru", 22, PluralForm.Few)]
    [InlineData("ru", 12, PluralForm.Many)]
    [InlineData("ru", 5, PluralForm.Many)]
    [InlineData("uk_UA", 104, PluralForm.Few)]
    [InlineData("pl", 1, PluralForm.One)]
    [InlineData("pl", 21, PluralForm.Many)]
    [InlineData("pl", 24, PluralForm.Few)]
    [InlineData("pl", 14, PluralForm.Many)]
    [InlineData("cs", 3, PluralForm.Few)]
    [InlineData("cs", 5, PluralForm.Other)]
    [InlineData("ja", 1, PluralForm.Other)]
    public void ThePluralRules_FollowCldr(string language, long count, PluralForm form) =>
        Assert.Equal(form, PluralRules.Of(language, count));

    [Fact]
    public void ALine_TakesItsCountsPluralForm_AndTheCountAsAnArgument()
    {
        var catalog = TextCatalog.BuiltIn.With([
            TextTable.Parse("key,one,other\ntest.creatures,{count} creature in {place},{count} creatures in {place}\n", "en"),
            TextTable.Parse("key,one,few,many,other\ntest.creatures,{count} существо,{count} существа,{count} существ,{count} существа\n", "ru"),
        ]);

        Assert.Equal("1 creature in the den", catalog.Line("en", "test.creatures", 1, [("place", "the den")]));
        Assert.Equal("7 creatures in the den", catalog.Line("en", "test.creatures", 7, [("place", "the den")]));
        Assert.Equal("22 существа", catalog.Line("ru", "test.creatures", 22, []));
        Assert.Equal("25 существ", catalog.Line("ru", "test.creatures", 25, []));
        Assert.Equal("1500 creatures in {place}", catalog.Line("en", "test.creatures", 1500, []));
    }

    [Fact]
    public void AKeyALanguageLacks_FallsBackToEnglish_AndOneEveryTableLacks_ShowsItself()
    {
        var catalog = TextCatalog.BuiltIn.With([TextTable.Parse("key,other\nmenu.quit,Afsluiten\n", "nl")]);

        Assert.Equal("Afsluiten", catalog.Line("nl", "menu.quit", null, []));
        Assert.Equal("New game", catalog.Line("nl", "menu.new-game", null, []));
        Assert.Equal("no.such-key", catalog.Line("nl", "no.such-key", null, []));
        Assert.Equal("Quit", catalog.Line("xx", "menu.quit", null, []));
        Assert.Contains("nl", catalog.Languages);
        Assert.Equal("Quit", TextCatalog.BuiltIn.Line("en", "menu.quit", null, []));
    }

    [Fact]
    public void ADesignersTable_ReplacesOnlyTheLinesItGives()
    {
        var catalog = TextCatalog.BuiltIn.With([TextTable.Parse("key,other\nmenu.quit,Leave\n", "en")]);

        Assert.Equal("Leave", catalog.Line("en", "menu.quit", null, []));
        Assert.Equal("New game", catalog.Line("en", "menu.new-game", null, []));
        Assert.Equal(English.Count, catalog.Table("en").Count);
        Assert.StartsWith("⟦", catalog.Line(TextCatalog.Pseudo, "menu.quit", null, []), StringComparison.Ordinal);
    }

    [Fact]
    public void FillingALine_KeepsEscapedBraces_ShowsAMissingArgument_AndWritesNumbersInTheCulture()
    {
        Assert.Equal("{literal} 12 and {missing}", TextTable.Fill("{{literal}} {n} and {missing}", [("n", 12)], CultureInfo.InvariantCulture));
        Assert.Equal("1234,5", TextTable.Fill("{n}", [("n", 1234.5)], CultureInfo.GetCultureInfo("de")));
        Assert.True(TextTable.ArgumentsOf("Day {day} ({date}) {{not}}").SetEquals(["day", "date"]));
    }

    [Theory]
    [InlineData("key,other\nMenu.Quit,Quit\n", "is not a key")]
    [InlineData("key,other\nquit,Quit\n", "is not a key")]
    [InlineData("key,other\nmenu..quit,Quit\n", "is not a key")]
    [InlineData("key,other\nmenu.quit,Quit\nmenu.quit,Leave\n", "given twice")]
    [InlineData("key,other\nmenu.quit,\n", "has no text")]
    public void ABrokenTable_IsAnErrorNamingItsLine(string csv, string problem)
    {
        var error = Assert.Throws<FormatException>(() => TextTable.Parse(csv, "en"));

        Assert.Contains(problem, error.Message, StringComparison.Ordinal);
        Assert.Contains("Line ", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ThePseudoLanguage_AccentsAndLengthensEveryLine_ButKeepsItsArguments()
    {
        var line = TextCatalog.BuiltIn.Line(TextCatalog.Pseudo, "menu.continue.newest", null, [("save", "Autosave")]);

        Assert.StartsWith("⟦", line, StringComparison.Ordinal);
        Assert.EndsWith("·⟧", line, StringComparison.Ordinal);
        Assert.Contains("Autosave", line, StringComparison.Ordinal);
        Assert.DoesNotContain("newest", line, StringComparison.Ordinal);
        Assert.Equal("⟦Ñéw gåmé {name}···⟧", TextCatalog.Pseudolocalise("New game {name}"));
        Assert.Equal(TextCatalog.BuiltIn.Table(TextCatalog.English).Count, TextCatalog.BuiltIn.Table(TextCatalog.Pseudo).Count);
    }

    [Fact]
    public void TheLanguage_IsKeptInTheSettingsFile_EnglishWhenNotGiven()
    {
        var json = SettingsFile.Write(SpeedSettings.Default, new InterfaceSettings(Language: "de"));

        Assert.Equal("de", SettingsFile.ReadInterface(json).Language);
        Assert.Equal("en", SettingsFile.ReadInterface("{}").Language);
        Assert.Equal("en", SettingsFile.ReadInterface("{\"interface\": {\"language\": \" \"}}").Language);
    }

    /// <summary>
    /// A call naming a key, with a literal one: <c>Texts.Key("…"</c>, <c>Texts.Line("…"</c>, <c>Texts.Plural("…"</c>, <c>KeyedLine.Of("…"</c> or
    /// <c>KeyedLine.Plural("…"</c>.
    /// </summary>
    [GeneratedRegex(@"(?:Texts\.(?:Key|Line|Plural)|KeyedLine\.(?:Of|Plural))\(\s*""(?<key>[^""]+)""")]
    private static partial Regex KeyCall();

    private static IEnumerable<string> Sources()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "EternalWars.sln")))
        {
            directory = directory.Parent;
        }

        var src = Path.Combine(directory?.FullName ?? throw new InvalidOperationException("EternalWars.sln not found"), "src");
        return Directory.GetFiles(src, "*.cs", SearchOption.AllDirectories).Where(f => !Regex.IsMatch(f.Replace('\\', '/'), "/(obj|bin|\\.godot)/"));
    }
}
