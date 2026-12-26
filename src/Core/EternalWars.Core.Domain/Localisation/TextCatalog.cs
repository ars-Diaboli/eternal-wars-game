using System.Collections.Concurrent;
using System.Globalization;
using System.Text;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Objects;

namespace EternalWars.Core.Domain.Localisation;

/// <summary>
/// Every language's lines (ADR-496): the built-in tables embedded from <c>src/Core/data/text/&lt;language&gt;.csv</c>, English first and the
/// fallback for a key another table lacks, with a designer's tables put over them (<see cref="With"/>), and the pseudo-language
/// <see cref="Pseudo"/> made from English for testing: every keyed line accented, a third longer and bracketed, so a line not yet moved to a
/// key stands out in plain English and a layout too tight for longer languages shows. Beside the lines it holds each language's words for the
/// shipped content (<see cref="Content"/>, <see cref="ContentTexts"/>).
/// </summary>
public sealed class TextCatalog
{
    public const string English = "en";

    /// <summary>The pseudo-language's tag.</summary>
    public const string Pseudo = "pseudo";

    private const string ResourcePrefix = "EternalWars.Text.";
    private const string ContentPrefix = "EternalWars.ContentText.";

    private static readonly ConcurrentDictionary<string, CultureInfo> Cultures = new(StringComparer.Ordinal);

    /// <summary>Each language's lines and words, read when they are first asked for: a game shows one language, and English is under it.</summary>
    private readonly Dictionary<string, Lazy<TextTable>> _tables;
    private readonly Dictionary<string, Lazy<ContentTexts>> _content;

    /// <summary>The pseudo-language's words for every text of the content that a language has words for, made when it is first shown.</summary>
    private readonly Lazy<ContentTexts> _pseudo;

    /// <summary>Each language's lines back to their keys, made when <see cref="EnglishOf"/> first asks for it.</summary>
    private readonly ConcurrentDictionary<string, IReadOnlyDictionary<string, string>> _keys = new(StringComparer.OrdinalIgnoreCase);

    private TextCatalog(Dictionary<string, Lazy<TextTable>> tables, Dictionary<string, Lazy<ContentTexts>> content)
    {
        (_tables, _content) = (tables, content);
        _tables[Pseudo] = new(() => Table(English).Select(Pseudo, Pseudolocalise));
        _pseudo = new(() => ContentTexts.Of(Pseudo, _content.Values.SelectMany(c => c.Value.English).Distinct(StringComparer.Ordinal).Select(e => (e, Pseudolocalise(e)))));
    }

    /// <summary>The built-in tables, each read once.</summary>
    public static TextCatalog BuiltIn { get; } = new(ReadBuiltIn(ResourcePrefix, TextTable.Parse), ReadBuiltIn(ContentPrefix, ContentTexts.Parse));

    /// <summary>The languages there are tables for: English first, the pseudo-language last.</summary>
    public IReadOnlyList<string> Languages =>
        [English, .. _tables.Keys.Where(l => l != English && l != Pseudo).Order(StringComparer.Ordinal), Pseudo];

    /// <summary>The table of <paramref name="language"/>, or an empty one.</summary>
    public TextTable Table(string language) => _tables.GetValueOrDefault(language)?.Value ?? TextTable.Empty(language);

    /// <summary>
    /// The shipped content's text <paramref name="english"/> (a creature's name, a sign's words) in <paramref name="language"/> (ADR-773); any other
    /// text, and one the language has no words for, as it is.
    /// </summary>
    public string Content(string language, string english)
    {
        ArgumentNullException.ThrowIfNull(english);
        return ContentOf(language)?.Find(english) ?? english;
    }

    /// <summary>What <paramref name="language"/> has for the shipped content; null for English and for a language without such a table.</summary>
    public ContentTexts? ContentOf(string language) => language == Pseudo ? _pseudo.Value : _content.GetValueOrDefault(language)?.Value;

    /// <summary>
    /// This catalog with <paramref name="tables"/> and <paramref name="content"/> put over its own, language by language (a designer's override;
    /// ADR-071).
    /// </summary>
    public TextCatalog With(IEnumerable<TextTable> tables, IEnumerable<ContentTexts>? content = null)
    {
        var merged = _tables.Where(t => t.Key != Pseudo).ToDictionary(t => t.Key, t => t.Value, StringComparer.OrdinalIgnoreCase);
        foreach (var table in tables)
        {
            merged[table.Language] = new(merged.TryGetValue(table.Language, out var own) ? own.Value.With(table) : table);
        }

        var words = new Dictionary<string, Lazy<ContentTexts>>(_content, StringComparer.OrdinalIgnoreCase);
        foreach (var table in content ?? [])
        {
            words[table.Language] = new(words.TryGetValue(table.Language, out var own) ? own.Value.With(table) : table);
        }

        return new TextCatalog(merged, words);
    }

    /// <summary>
    /// The line of <paramref name="key"/> in <paramref name="language"/> (English where that table lacks it, the key itself where both do), in
    /// the plural form <paramref name="count"/> takes when given (also passed as <c>{count}</c>), its arguments filled in: numbers in the
    /// language's culture, an enum's value by its name (<see cref="EnumNames"/>), a date in words (<see cref="Date"/>), an id by its number, a text
    /// of the shipped content in the language's words (<see cref="Content"/>).
    /// </summary>
    public string Line(string language, string key, long? count, IReadOnlyList<(string Name, object? Value)> arguments)
    {
        var forms = Table(language).Forms(key) ?? Table(English).Forms(key);
        if (forms is null)
        {
            return key;
        }

        var form = count is { } n ? PluralRules.Of(language == Pseudo ? English : language, n) : PluralForm.Other;
        var line = forms.GetValueOrDefault(form) ?? forms[PluralForm.Other];
        var all = count is { } c && arguments.All(a => a.Name != "count") ? [.. arguments, ("count", c)] : arguments;
        return TextTable.Fill(line, [.. all.Select(a => (a.Name, Shown(a.Value)))], CultureOf(language));

        object? Shown(object? value) => value switch
        {
            Enum named => EnumNames.Of(this, language, named),
            GameDate date => Date(language, date),
            MapPosition tile => Position(language, tile),
            string text => Content(language, text),
            TownTypeId town => Content(language, BuiltInMapObjects.TownName(town)),
            PlayerId or HeroId or MapObjectId => Line(language, LineArgument.Of(("id", value)).Line!),
            KeyedLine other => Line(language, other),
            _ => value,
        };
    }

    /// <summary>A line made by a rule (<see cref="KeyedLine"/>), written out in <paramref name="language"/>.</summary>
    public string Line(string language, KeyedLine line)
    {
        ArgumentNullException.ThrowIfNull(line);
        var text = Line(language, line.Key, line.Count, [.. line.Arguments.Select(a => (a.Name, (object?)a.Line ?? a.Text ?? (object?)a.Number))]);
        return line.InSentence ? EnumNames.InSentence(text, language) : text;
    }

    /// <summary>A game date in <paramref name="language"/>: "Month 1, Week 2, Day 3".</summary>
    public string Date(string language, GameDate date) =>
        Line(language, Texts.Key("date.full"), null, [("month", date.Month), ("week", date.Week), ("day", date.Day)]);

    /// <summary>A tile in <paramref name="language"/>: "(13,17,L0)".</summary>
    public string Position(string language, MapPosition tile) =>
        Line(language, Texts.Key("common.position"), null, [("x", tile.X), ("y", tile.Y), ("level", tile.Level)]);

    /// <summary>
    /// The English of <paramref name="shown"/>, a key or a line without arguments in <paramref name="language"/>: what an English document
    /// calls a control seen in another language. Text of neither kind stays as it is.
    /// </summary>
    public string EnglishOf(string language, string shown)
    {
        var english = Table(English);
        if (english.Has(shown))
        {
            return english.Forms(shown)![PluralForm.Other];
        }

        if (string.Equals(language, English, StringComparison.OrdinalIgnoreCase))
        {
            return shown;
        }

        var keys = _keys.GetOrAdd(language, l => Table(l).Keys.GroupBy(k => Table(l).Forms(k)![PluralForm.Other], StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal));
        return keys.TryGetValue(shown, out var key) && english.Has(key) ? english.Forms(key)![PluralForm.Other] : shown;
    }

    /// <summary>The culture numbers are written in for <paramref name="language"/>; the invariant one when .NET does not know it.</summary>
    public static CultureInfo CultureOf(string language) => Cultures.GetOrAdd(language, static tag =>
    {
        if (tag == Pseudo)
        {
            return CultureInfo.InvariantCulture;
        }

        try
        {
            var culture = (CultureInfo)CultureInfo.GetCultureInfo(tag).Clone();
            var numbers = culture.NumberFormat;
            numbers.NumberGroupSeparator = numbers.NumberGroupSeparator.Replace('\u202F', '\u00A0'); // French's narrow space, which no face of ours has
            return CultureInfo.ReadOnly(culture);
        }
        catch (CultureNotFoundException)
        {
            return CultureInfo.InvariantCulture;
        }
    });

    /// <summary>
    /// The pseudo-language's line: letters accented, a third longer with dots, between ⟦ and ⟧; the <c>{arguments}</c> kept as they are.
    /// </summary>
    public static string Pseudolocalise(string line)
    {
        const string plain = "AaCcEeIiNnOoSsUuYyZz";
        const string accented = "ÅåÇçÉéÎîÑñÖöŠšÜüÝýŽž";
        var text = new StringBuilder("⟦");
        var inArgument = false;
        var letters = 0;
        foreach (var c in line)
        {
            inArgument = c == '{' || (inArgument && c != '}');
            var index = plain.IndexOf(c, StringComparison.Ordinal);
            text.Append(!inArgument && c != '}' && index >= 0 ? accented[index] : c);
            letters += char.IsLetter(c) && !inArgument ? 1 : 0;
        }

        return text.Append('·', (letters + 2) / 3).Append('⟧').ToString();
    }

    /// <summary>The embedded tables named <paramref name="prefix"/> and the language's tag, by that tag, each read when it is first asked for.</summary>
    private static Dictionary<string, Lazy<T>> ReadBuiltIn<T>(string prefix, Func<string, string, T> parse)
    {
        var assembly = typeof(TextCatalog).Assembly;
        return assembly.GetManifestResourceNames().Where(n => n.StartsWith(prefix, StringComparison.Ordinal) && n.EndsWith(".csv", StringComparison.Ordinal))
            .ToDictionary(n => n[prefix.Length..^".csv".Length], n => new Lazy<T>(() => Read(n)), StringComparer.OrdinalIgnoreCase);

        T Read(string resource)
        {
            using var stream = assembly.GetManifestResourceStream(resource)!;
            using var reader = new StreamReader(stream);
            return parse(reader.ReadToEnd(), resource[prefix.Length..^".csv".Length]);
        }
    }
}

/// <summary>
/// The lines shown to the player, in the language chosen (ADR-496): <see cref="Line"/> and <see cref="Plural"/> give a finished line;
/// <see cref="Key"/> marks a key handed to a Godot control as it is, which the engine's translation shows in the language (and redraws when it
/// changes). Every key a call names must be in the English table (<c>LocalisationTests</c> checks the sources). The language is the
/// person's setting, for the screens; rules never read it. The sim and the tests run in English.
/// </summary>
public static class Texts
{
    private static volatile TextCatalog _catalog = TextCatalog.BuiltIn;
    private static volatile string _language = TextCatalog.English;

    /// <summary>The tables in use (the built-in ones, or with a designer's put over them).</summary>
    public static TextCatalog Catalog
    {
        get => _catalog;
        set => _catalog = value;
    }

    /// <summary>The language the lines are in.</summary>
    public static string Language
    {
        get => _language;
        set => _language = string.IsNullOrWhiteSpace(value) ? TextCatalog.English : value;
    }

    /// <summary>The key itself, marked as one: for a control's text the engine translates (and checked against the table).</summary>
    public static string Key(string key) => key;

    /// <summary>The line of <paramref name="key"/> with its arguments.</summary>
    public static string Line(string key, params (string Name, object? Value)[] arguments) => _catalog.Line(_language, key, null, arguments);

    /// <summary>
    /// <paramref name="text"/> as a control shows it: the line of a key, a text of the shipped content in the language's words
    /// (<see cref="TextCatalog.Content"/>), any other text as it is. For what is joined with more, drawn or measured by the view itself, or read
    /// back from a control: the engine translates a key or a name only while it stands alone.
    /// </summary>
    public static string Shown(string text) => _catalog.Table(TextCatalog.English).Has(text) ? Line(text) : _catalog.Content(_language, text);

    /// <summary>The line of <paramref name="key"/> in the plural form of <paramref name="count"/> (also its <c>{count}</c>), with its arguments.</summary>
    public static string Plural(string key, long count, params (string Name, object? Value)[] arguments) => _catalog.Line(_language, key, count, arguments);

    /// <summary>A whole number as the language chosen writes it, its thousands apart: "12,500", "12.500".</summary>
    public static string Number(long value) => value.ToString("N0", TextCatalog.CultureOf(_language));

    /// <summary>A number with decimals as the language chosen writes it: "1.5", in German "1,5"; <paramref name="format"/> says how many.</summary>
    public static string Number(double value, string format) => value.ToString(format, TextCatalog.CultureOf(_language));

    /// <summary>A text after its label: "Gold: 500", in French "Or : 500".</summary>
    public static string Labelled(string label, string text) => Line("common.labelled", ("label", label), ("text", text));

    /// <summary>The order in which the language chosen lists words, capitals aside ("Über" among the U's): for a list a player reads, never for a rule.</summary>
    public static StringComparer Order => StringComparer.Create(TextCatalog.CultureOf(_language), ignoreCase: true);

    /// <summary>A game date in the language chosen: "Month 1, Week 2, Day 3".</summary>
    public static string Date(GameDate date) => _catalog.Date(_language, date);

    /// <summary>A tile in the language chosen: "(13,17,L0)".</summary>
    public static string Position(MapPosition tile) => _catalog.Position(_language, tile);

    /// <summary>A language's own name, from its table (<c>language.name</c>): "English", "Deutsch".</summary>
    public static string NameOf(string language) => _catalog.Line(language, "language.name", null, []);
}
