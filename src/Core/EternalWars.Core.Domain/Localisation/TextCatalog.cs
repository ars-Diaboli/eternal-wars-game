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
/// key stands out in plain English and a layout too tight for longer languages shows.
/// </summary>
public sealed class TextCatalog
{
    public const string English = "en";

    /// <summary>The pseudo-language's tag.</summary>
    public const string Pseudo = "pseudo";

    private const string ResourcePrefix = "EternalWars.Text.";

    private readonly Dictionary<string, TextTable> _tables;

    /// <summary>Each language's lines back to their keys, made when <see cref="EnglishOf"/> first asks for it.</summary>
    private readonly ConcurrentDictionary<string, IReadOnlyDictionary<string, string>> _keys = new(StringComparer.OrdinalIgnoreCase);

    private TextCatalog(IEnumerable<TextTable> tables)
    {
        _tables = tables.ToDictionary(t => t.Language, StringComparer.OrdinalIgnoreCase);
        _tables[Pseudo] = Table(English).Select(Pseudo, Pseudolocalise);
    }

    /// <summary>The built-in tables, read once.</summary>
    public static TextCatalog BuiltIn { get; } = new(ReadBuiltIn());

    /// <summary>The languages there are tables for: English first, the pseudo-language last.</summary>
    public IReadOnlyList<string> Languages =>
        [English, .. _tables.Keys.Where(l => l != English && l != Pseudo).Order(StringComparer.Ordinal), Pseudo];

    /// <summary>The table of <paramref name="language"/>, or an empty one.</summary>
    public TextTable Table(string language) => _tables.GetValueOrDefault(language) ?? TextTable.Empty(language);

    /// <summary>This catalog with <paramref name="tables"/> put over its own, language by language (a designer's override; ADR-071).</summary>
    public TextCatalog With(IEnumerable<TextTable> tables)
    {
        var merged = _tables.Where(t => t.Key != Pseudo).ToDictionary(t => t.Key, t => t.Value, StringComparer.OrdinalIgnoreCase);
        foreach (var table in tables)
        {
            merged[table.Language] = merged.TryGetValue(table.Language, out var own) ? own.With(table) : table;
        }

        return new TextCatalog(merged.Values);
    }

    /// <summary>
    /// The line of <paramref name="key"/> in <paramref name="language"/> (English where that table lacks it, the key itself where both do), in
    /// the plural form <paramref name="count"/> takes when given (also passed as <c>{count}</c>), its arguments filled in: numbers in the
    /// language's culture, an enum's value by its name (<see cref="EnumNames"/>), a date in words (<see cref="Date"/>), an id by its number.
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
            TownTypeId town => BuiltInMapObjects.TownName(town),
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
    public static CultureInfo CultureOf(string language)
    {
        if (language == Pseudo)
        {
            return CultureInfo.InvariantCulture;
        }

        try
        {
            return CultureInfo.GetCultureInfo(language);
        }
        catch (CultureNotFoundException)
        {
            return CultureInfo.InvariantCulture;
        }
    }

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

    private static IEnumerable<TextTable> ReadBuiltIn()
    {
        var assembly = typeof(TextCatalog).Assembly;
        foreach (var resource in assembly.GetManifestResourceNames().Where(n => n.StartsWith(ResourcePrefix, StringComparison.Ordinal) && n.EndsWith(".csv", StringComparison.Ordinal)))
        {
            using var stream = assembly.GetManifestResourceStream(resource)!;
            using var reader = new StreamReader(stream);
            yield return TextTable.Parse(reader.ReadToEnd(), resource[ResourcePrefix.Length..^".csv".Length]);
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
    /// <paramref name="text"/> as a control shows it: the line of a key, any other text as it is. For a control's text that is read back to be
    /// joined with more: the engine translates a key only while it stands alone.
    /// </summary>
    public static string Shown(string text) => _catalog.Table(TextCatalog.English).Has(text) ? Line(text) : text;

    /// <summary>The line of <paramref name="key"/> in the plural form of <paramref name="count"/> (also its <c>{count}</c>), with its arguments.</summary>
    public static string Plural(string key, long count, params (string Name, object? Value)[] arguments) => _catalog.Line(_language, key, count, arguments);

    /// <summary>A game date in the language chosen: "Month 1, Week 2, Day 3".</summary>
    public static string Date(GameDate date) => _catalog.Date(_language, date);

    /// <summary>A tile in the language chosen: "(13,17,L0)".</summary>
    public static string Position(MapPosition tile) => _catalog.Position(_language, tile);

    /// <summary>A language's own name, from its table (<c>language.name</c>): "English", "Deutsch".</summary>
    public static string NameOf(string language) => _catalog.Line(language, "language.name", null, []);
}
