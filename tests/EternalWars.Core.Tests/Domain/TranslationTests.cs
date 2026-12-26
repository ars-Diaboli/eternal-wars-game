using System.Buffers.Binary;
using System.Text;
using EternalWars.Core.Data.Content;
using EternalWars.Core.Domain.Localisation;

namespace EternalWars.Core.Tests.Domain;

/// <summary>
/// The shipped languages beside English (ADR-773): how much of the lines and of the content each has, and that what it has fits. The lists of what
/// is missing or gone come from <c>dotnet run --file tools/texts.cs</c>.
/// </summary>
[Trait("Category", "Guard")]
public sealed class TranslationTests
{
    /// <summary>What a language may lack: new English lines wait for their translation, and are shown in English until then.</summary>
    private const double Allowance = 0.02;

    private static readonly TextCatalog Catalog = TextCatalog.BuiltIn;
    private static readonly TextTable English = Catalog.Table(TextCatalog.English);
    private static readonly IReadOnlyList<ShippedText> Shipped = ShippedTexts.List();

    public static TheoryData<string> Languages => [.. Catalog.Languages.Where(l => l is not (TextCatalog.English or TextCatalog.Pseudo))];

    [Fact]
    public void TheGame_IsOfferedInSixLanguages_EachByItsOwnName() =>
        Assert.Equal(
            ["Deutsch", "English", "Español", "Français", "Italiano", "Русский"],
            Catalog.Languages.Where(l => l != TextCatalog.Pseudo).Select(l => Catalog.Line(l, "language.name", null, [])).Order(StringComparer.Ordinal));

    [Theory]
    [MemberData(nameof(Languages))]
    public void ALanguage_LacksFewLines_AndFewTextsOfTheContent(string language)
    {
        var lines = English.Keys.Where(key => !Catalog.Table(language).Has(key)).ToList();
        var content = Content(language);
        var lacking = Shipped.Where(text => content.Row(text.English) is null).Select(text => $"{text.Where}: {text.English}").ToList();
        var gone = content.English.Except(Shipped.Select(text => text.English)).ToList();

        Few(lines, English.Count, "lines it lacks");
        Few(lacking, Shipped.Count, "content texts it lacks");
        Few(gone, Shipped.Count, "rows whose English is no longer in the content");

        void Few(List<string> found, int all, string what) =>
            Assert.True(found.Count <= all * Allowance, $"{language}: {found.Count} {what} (see tools/texts.cs): {string.Join(" | ", found.Take(20))}");
    }

    [Theory]
    [MemberData(nameof(Languages))]
    public void AContentText_KeepsTheArgumentsOfItsEnglish(string language)
    {
        var content = Content(language);

        Assert.All(content.English, english =>
            Assert.True(
                TextTable.ArgumentsOf(english).SetEquals(TextTable.ArgumentsOf(content.Row(english)!)), $"{language}: '{english}' became '{content.Row(english)}'"));
    }

    /// <summary>A line that counts has every form its language's rules ask for: Russian's three, French's one for nought and one.</summary>
    [Theory]
    [MemberData(nameof(Languages))]
    public void ALineThatCounts_HasTheFormsOfItsLanguage(string language)
    {
        var asked = Enumerable.Range(0, 200).Select(n => PluralRules.Of(language, n)).ToHashSet();
        var table = Catalog.Table(language);

        Assert.All(English.Keys.Where(key => English.Forms(key)!.ContainsKey(PluralForm.One) && table.Has(key)), key =>
            Assert.True(asked.IsSubsetOf(table.Forms(key)!.Keys), $"{language}: {key} has only {string.Join(", ", table.Forms(key)!.Keys)}"));
    }

    /// <summary>
    /// A control translates whatever text it is given, also one that is translated already. So no word of a language may be the English of something
    /// else in the content ("Elf", eleven in German and a creature in English) that the language calls by another name.
    /// </summary>
    [Theory]
    [MemberData(nameof(Languages))]
    public void AFinishedText_IsNotTranslatedAgain(string language)
    {
        var content = Content(language);
        var table = Catalog.Table(language);
        var finished = content.English.Select(english => (From: english, Text: content.Row(english)!))
            .Concat(table.Keys.SelectMany(key => table.Forms(key)!.Values.Select(text => (From: key, Text: text))));

        Assert.Empty(finished.Where(f => content.Row(f.Text) is { } again && again != f.Text).Select(f => $"{f.From}: '{f.Text}' would read '{content.Row(f.Text)}'"));
    }

    /// <summary>Every letter of the languages is in the faces the game writes with: a heading's letter may come from the body's bold, never from the system.</summary>
    [Theory]
    [MemberData(nameof(Languages))]
    public void EveryLetter_IsInTheGamesFaces(string language)
    {
        var content = Content(language);
        var table = Catalog.Table(language);
        var letters = content.English.Select(english => content.Row(english)!).Concat(table.Keys.SelectMany(key => table.Forms(key)!.Values))
            .SelectMany(text => text).Where(c => char.IsLetter(c) || char.IsPunctuation(c) || char.IsSeparator(c)).ToHashSet();
        Assert.True(letters.Count > 60, $"{language}: only {letters.Count} letters");

        foreach (var faces in new[]
                 {
                     new[] { "AlegreyaSans-Regular" }, ["AlegreyaSans-Bold"], ["FiraSans-Regular"], ["FiraSans-SemiBold"],
                     ["Cinzel-Variable", "AlegreyaSans-Bold"], ["MarcellusSC-Regular", "FiraSans-SemiBold"],
                 })
        {
            var has = faces.SelectMany(Characters).ToHashSet();
            var lacking = letters.Where(c => char.IsLetter(c) && !has.Contains(c)).Order().ToList();
            Assert.True(lacking.Count == 0, $"{language}: {string.Join(" and ", faces)} lacks {string.Join(' ', lacking.Select(c => $"{c} (U+{(int)c:X4})"))}");
        }

        Assert.DoesNotContain('\u202F', letters); // the narrow no-break space, which no face has: the plain one (U+00A0) does
    }

    /// <summary>A pattern fits the texts made from it and nothing its author wrote.</summary>
    [Fact]
    public void ATextTheGameFilledIn_IsKnownByItsPattern()
    {
        var content = ContentTexts.Parse(
            """
            english,text
            Bless,Segen
            Scroll of {spell},Schriftrolle: {spell}
            {template} {size}×{size} #{seed},{template} {size}×{size} #{seed}
            Border,Grenze
            "Bring me the {artifact}, and {amount} gold is yours.","Für {amount} Gold: {artifact}."
            {where} and {where},zweimal {where}
            """, "de");

        Assert.Equal("Schriftrolle: Segen", content.Find("Scroll of Bless"));
        Assert.Equal("Schriftrolle: Unknown", content.Find("Scroll of Unknown"));
        Assert.Equal("Grenze 72×72 #12345", content.Find("Border 72×72 #12345"));
        Assert.Equal("Für 1500 Gold: Crown.", content.Find("Bring me the Crown, and 1500 gold is yours."));
        Assert.Equal("zweimal Grenze", content.Find("Border and Border"));
        Assert.Null(content.Find("Border and Bless"));
        Assert.Null(content.Find("Bring me the Crown, and all your gold is yours."));
        Assert.Null(content.Find("Border 72×48 #12345"));
        Assert.Null(content.Find("bless"));
        Assert.Equal("Für 1500 Gold: Schriftrolle: Segen.", content.Find("Bring me the Scroll of Bless, and 1500 gold is yours."));
    }

    /// <summary>A map file or a LAN host may send a text that fits a pattern again and again: only what the game itself writes is taken apart.</summary>
    [Fact]
    public void ATextWithoutEnd_IsNotTakenApartWithoutEnd()
    {
        var content = Content("de");
        var twice = content.Find("Scroll of Scroll of Bless")!;

        Assert.DoesNotContain("Scroll", twice, StringComparison.Ordinal);
        Assert.Equal(twice.Replace(Catalog.Content("de", "Bless"), "Scroll of Bless", StringComparison.Ordinal), content.Find("Scroll of Scroll of Scroll of Bless"));
        Assert.Null(content.Find(string.Concat(Enumerable.Repeat("Scroll of ", 1_000_000)) + "Bless"));
    }

    [Theory]
    [InlineData("english,text\nBless,\n", "lacks its other half")]
    [InlineData("english,text\n,Segen\n", "lacks its other half")]
    [InlineData("english,text\nBless,Segen\nBless,Weihe\n", "given twice")]
    [InlineData("english,text\n{spell} {spell},{spell}\n", "no words of its own")]
    public void ABrokenContentTable_IsAnErrorNamingItsLine(string csv, string problem)
    {
        var error = Assert.Throws<FormatException>(() => ContentTexts.Parse(csv, "de"));

        Assert.Contains(problem, error.Message, StringComparison.Ordinal);
        Assert.Contains("Line ", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ATranslatorsTable_ReplacesOnlyTheTextsItGives()
    {
        var own = Catalog.Content("de", "Griffin");
        var catalog = Catalog.With([], [ContentTexts.Parse("english,text\nGriffin,Vogel Greif\n", "de")]);

        Assert.NotEqual("Griffin", own);
        Assert.Equal("Vogel Greif", catalog.Content("de", "Griffin"));
        Assert.Equal(Catalog.Content("de", "Haven"), catalog.Content("de", "Haven"));
        Assert.Equal("Griffin", catalog.Content(TextCatalog.English, "Griffin"));
        Assert.Equal("Griffin", catalog.Content("xx", "Griffin"));
        Assert.Equal(TextCatalog.Pseudolocalise("Griffin"), catalog.Content(TextCatalog.Pseudo, "Griffin"));
        Assert.Equal("Bob's own words", catalog.Content(TextCatalog.Pseudo, "Bob's own words"));
    }

    private static ContentTexts Content(string language) => Catalog.ContentOf(language) ?? throw new InvalidOperationException($"{language} has no content table");

    /// <summary>The characters a font file has (its <c>cmap</c>, formats 4 and 12).</summary>
    private static HashSet<char> Characters(string face)
    {
        var file = File.ReadAllBytes(Path.Combine(SourceTree.Root, "src", "Godot", "EternalWars.Godot.Assets", "fonts", face + ".ttf"));
        Assert.SkipWhen(file.Length < 1_000, "The fonts are Git LFS pointers here.");
        int Short(int at) => BinaryPrimitives.ReadUInt16BigEndian(file.AsSpan(at));
        int Long(int at) => BinaryPrimitives.ReadInt32BigEndian(file.AsSpan(at));
        var cmap = Enumerable.Range(0, Short(4)).Select(i => 12 + (16 * i)).Where(at => Encoding.ASCII.GetString(file, at, 4) == "cmap").Select(at => Long(at + 8)).Single();
        var found = new HashSet<char>();
        for (var i = 0; i < Short(cmap + 2); i++)
        {
            var table = cmap + Long(cmap + 4 + (8 * i) + 4);
            if (Short(table) == 4)
            {
                var segments = Short(table + 6) / 2;
                for (var s = 0; s < segments; s++)
                {
                    Add(Short(table + 16 + (2 * segments) + (2 * s)), Short(table + 14 + (2 * s)));
                }
            }
            else if (Short(table) == 12)
            {
                for (var g = 0; g < Long(table + 12); g++)
                {
                    Add(Long(table + 16 + (12 * g)), Long(table + 20 + (12 * g)));
                }
            }
        }

        return found;

        void Add(int from, int to)
        {
            for (var c = from; c <= Math.Min(to, 0xFFFE); c++)
            {
                found.Add((char)c);
            }
        }
    }
}
