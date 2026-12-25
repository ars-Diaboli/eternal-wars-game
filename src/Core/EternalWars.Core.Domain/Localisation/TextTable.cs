using System.Globalization;
using System.Text;
using EternalWars.Core.Domain.Common;

namespace EternalWars.Core.Domain.Localisation;

/// <summary>The CLDR plural categories a line may have forms for (ADR-471, ADR-496); <see cref="Other"/> is every line's plain text.</summary>
public enum PluralForm
{
    Zero,
    One,
    Two,
    Few,
    Many,
    Other,
}

/// <summary>
/// The CLDR cardinal plural rule of a language (ADR-496), for whole numbers: which <see cref="PluralForm"/> a count takes. English and the
/// languages that count like it: one for 1; French: one for 0 and 1; Russian, Ukrainian and Belarusian: one, few, many by the last digits;
/// Polish: one, few, many; Czech and Slovak: one, few; Japanese, Chinese and Korean: other only. Others count like English.
/// </summary>
public static class PluralRules
{
    public static PluralForm Of(string language, long count)
    {
        var n = Math.Abs(Math.Max(count, -long.MaxValue)); // the least long has no positive of its own
        var (mod10, mod100) = (n % 10, n % 100);
        return Base(language) switch
        {
            "fr" => n is 0 or 1 ? PluralForm.One : PluralForm.Other,
            "ru" or "uk" or "be" => mod10 == 1 && mod100 != 11 ? PluralForm.One
                : mod10 is >= 2 and <= 4 && mod100 is < 12 or > 14 ? PluralForm.Few
                : PluralForm.Many,
            "pl" => n == 1 ? PluralForm.One : mod10 is >= 2 and <= 4 && mod100 is < 12 or > 14 ? PluralForm.Few : PluralForm.Many,
            "cs" or "sk" => n == 1 ? PluralForm.One : n is >= 2 and <= 4 ? PluralForm.Few : PluralForm.Other,
            "ja" or "zh" or "ko" => PluralForm.Other,
            _ => n == 1 ? PluralForm.One : PluralForm.Other,
        };
    }

    /// <summary>The language of a tag without its region: <c>pt-BR</c> → <c>pt</c>.</summary>
    public static string Base(string language) => language.Split('-', '_')[0].ToLowerInvariant();
}

/// <summary>
/// One language's lines (ADR-496): each key's text, with a form per plural category it needs (<see cref="PluralForm.Other"/> always). Read
/// from a CSV (<see cref="CsvTable"/>): columns <c>key</c> and <c>other</c>, and as the language needs <c>zero</c>, <c>one</c>, <c>two</c>,
/// <c>few</c>, <c>many</c>; a <c>#</c> row is a comment. A key is lower case, dot-separated words of letters, digits and hyphens
/// (<c>menu.new-game</c>); a line's arguments are written <c>{name}</c> (<c>{{</c> and <c>}}</c> for braces).
/// </summary>
public sealed class TextTable
{
    private static readonly string[] FormColumns = ["zero", "one", "two", "few", "many"];

    private readonly Dictionary<string, IReadOnlyDictionary<PluralForm, string>> _lines;

    private TextTable(string language, Dictionary<string, IReadOnlyDictionary<PluralForm, string>> lines)
    {
        Language = language;
        _lines = lines;
    }

    /// <summary>The language's tag (<c>en</c>, <c>de</c>, <c>pt-BR</c>).</summary>
    public string Language { get; }

    public IEnumerable<string> Keys => _lines.Keys;

    public int Count => _lines.Count;

    /// <summary>A table of <paramref name="language"/> with no lines.</summary>
    public static TextTable Empty(string language) => new(language, new Dictionary<string, IReadOnlyDictionary<PluralForm, string>>(StringComparer.Ordinal));

    /// <summary>Reads <paramref name="language"/>'s table; a bad key, a key given twice or a line without its text is an error naming its line.</summary>
    public static TextTable Parse(string csv, string language)
    {
        var table = CsvTable.Parse(csv, $"Text ({language})", ["key", "other"]);
        var lines = new Dictionary<string, IReadOnlyDictionary<PluralForm, string>>(StringComparer.Ordinal);
        table.Read(row =>
        {
            var key = row.Text("key").Trim();
            if (!IsKey(key))
            {
                throw row.Error("key", $"'{key}' is not a key (lower-case words of letters, digits and hyphens, joined by dots)");
            }

            if (lines.ContainsKey(key))
            {
                throw row.Error("key", $"'{key}' is given twice");
            }

            var forms = new Dictionary<PluralForm, string> { [PluralForm.Other] = row.Text("other") };
            if (forms[PluralForm.Other].Length == 0)
            {
                throw row.Error("other", $"'{key}' has no text");
            }

            foreach (var column in FormColumns)
            {
                if (row.Optional(column) is { } form)
                {
                    forms[Enum.Parse<PluralForm>(column, ignoreCase: true)] = form;
                }
            }

            lines[key] = forms;
            return key;
        });
        return new TextTable(language, lines);
    }

    /// <summary>Whether <paramref name="key"/> is written as a key: <c>menu.new-game</c>.</summary>
    public static bool IsKey(string key) =>
        key.Length > 0 && key.Contains('.', StringComparison.Ordinal)
        && key.Split('.').All(part => part.Length > 0 && part.All(c => c is >= 'a' and <= 'z' or >= '0' and <= '9' or '-'));

    public bool Has(string key) => _lines.ContainsKey(key);

    /// <summary>The forms of <paramref name="key"/>, or null when the table lacks it.</summary>
    public IReadOnlyDictionary<PluralForm, string>? Forms(string key) => _lines.GetValueOrDefault(key);

    /// <summary>This table with <paramref name="over"/>'s lines put over its own (a designer's override).</summary>
    public TextTable With(TextTable over)
    {
        var lines = new Dictionary<string, IReadOnlyDictionary<PluralForm, string>>(_lines, StringComparer.Ordinal);
        foreach (var key in over.Keys)
        {
            lines[key] = over.Forms(key)!;
        }

        return new TextTable(Language, lines);
    }

    /// <summary>This table with every line made by <paramref name="make"/> from this one's (the pseudo-language from English).</summary>
    public TextTable Select(string language, Func<string, string> make) =>
        new(language, _lines.ToDictionary(l => l.Key, l => (IReadOnlyDictionary<PluralForm, string>)l.Value.ToDictionary(f => f.Key, f => make(f.Value)), StringComparer.Ordinal));

    /// <summary>The argument names a line uses: <c>{day}</c> → <c>day</c>.</summary>
    public static IReadOnlySet<string> ArgumentsOf(string line)
    {
        var names = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < line.Length; i++)
        {
            if (line[i] == '{' && i + 1 < line.Length && line[i + 1] == '{')
            {
                i++;
            }
            else if (line[i] == '{' && line.IndexOf('}', i) is var end and > 0)
            {
                names.Add(line[(i + 1)..end]);
                i = end;
            }
        }

        return names;
    }

    /// <summary>
    /// <paramref name="line"/> with each <c>{name}</c> replaced by its argument, numbers written in <paramref name="culture"/>; an argument
    /// not given stays as <c>{name}</c>, so it shows.
    /// </summary>
    public static string Fill(string line, IReadOnlyList<(string Name, object? Value)> arguments, CultureInfo culture)
    {
        var text = new StringBuilder(line.Length + 16);
        for (var i = 0; i < line.Length; i++)
        {
            var c = line[i];
            if ((c == '{' || c == '}') && i + 1 < line.Length && line[i + 1] == c)
            {
                text.Append(c);
                i++;
            }
            else if (c == '{' && line.IndexOf('}', i) is var end and > 0)
            {
                var name = line[(i + 1)..end];
                var found = arguments.FirstOrDefault(a => a.Name == name);
                text.Append(found.Name is null ? $"{{{name}}}" : Convert.ToString(found.Value, culture));
                i = end;
            }
            else
            {
                text.Append(c);
            }
        }

        return text.ToString();
    }
}
