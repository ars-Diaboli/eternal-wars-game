using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using EternalWars.Core.Domain.Common;

namespace EternalWars.Core.Domain.Localisation;

/// <summary>
/// One language's words for the shipped content (ADR-773): the names and descriptions of the content tables, of the content written in code and of
/// the shipped maps and campaigns, found by the English they are written in. The content itself, saves, the command log and what a LAN host sends
/// stay in English; a screen shows the text of its language. Read from <c>src/Core/data/text/content/&lt;language&gt;.csv</c>
/// (<see cref="CsvTable"/>): columns <c>english</c> and <c>text</c>; a <c>#</c> row is a comment. English needs no table.
/// <para>
/// A row with <c>{arguments}</c> stands for every text the game makes by filling them in ("Scroll of {spell}", a rumour, a generated map's quest):
/// such a text is known by the row's words, and what fills it is written in the language too.
/// </para>
/// </summary>
public sealed class ContentTexts
{
    /// <summary>The arguments that hold a number: they fit digits only, so that a pattern takes no text its author wrote.</summary>
    private static readonly string[] Numbers = ["amount", "level", "seed", "size", "towns"];

    /// <summary>
    /// The most characters of a text made from a row, far more than the game's have: a longer one, which only a file or a LAN host sends, is not
    /// matched against the rows, so its time stays bounded.
    /// </summary>
    private const int LongestFilled = 400;

    private readonly Dictionary<string, string> _texts;
    private readonly Lazy<List<Pattern>> _patterns;

    private ContentTexts(string language, Dictionary<string, string> texts)
    {
        Language = language;
        _texts = texts;
        _patterns = new(() => [.. _texts.Keys.Where(IsPattern).Select(Pattern.Of).OrderByDescending(p => p.English.Length).ThenBy(p => p.English, StringComparer.Ordinal)]);
    }

    /// <summary>The language's tag (<c>de</c>).</summary>
    public string Language { get; }

    /// <summary>The English texts the table has words for.</summary>
    public IReadOnlyCollection<string> English => _texts.Keys;

    /// <summary>Whether <paramref name="english"/> stands for the texts made by filling its <c>{arguments}</c>.</summary>
    public static bool IsPattern(string english) => TextTable.ArgumentsOf(english).Count > 0;

    /// <summary>Reads <paramref name="language"/>'s table; an English text given twice or a row without its text is an error naming its line.</summary>
    public static ContentTexts Parse(string csv, string language)
    {
        var texts = new Dictionary<string, string>(StringComparer.Ordinal);
        CsvTable.Parse(csv, $"Content ({language})", ["english", "text"]).Read(row =>
        {
            var (english, text) = (row.Text("english"), row.Text("text"));
            if (english.Length == 0 || text.Length == 0)
            {
                throw row.Error(text.Length == 0 ? "text" : "english", $"'{english}{text}' lacks its other half");
            }

            if (!texts.TryAdd(english, text))
            {
                throw row.Error("english", $"'{english}' is given twice");
            }

            if (IsPattern(english) && Pattern.Of(english).Words.Trim().Length == 0)
            {
                throw row.Error("english", $"'{english}' has no words of its own, so every text fits it");
            }

            return english;
        });
        return new ContentTexts(language, texts);
    }

    /// <summary>A table of the rows given.</summary>
    internal static ContentTexts Of(string language, IEnumerable<(string English, string Text)> rows) =>
        new(language, rows.ToDictionary(r => r.English, r => r.Text, StringComparer.Ordinal));

    /// <summary>The row's own words for <paramref name="english"/>, its <c>{arguments}</c> not filled, or null when the table has no such row.</summary>
    public string? Row(string english) => _texts.GetValueOrDefault(english);

    /// <summary>The language's words for <paramref name="english"/>, or null when the table lacks them.</summary>
    public string? Find(string english) => Find(english, nested: 1);

    /// <summary>
    /// What fills a row may be made from a row itself, <paramref name="nested"/> deep: a quest asks for a scroll. A text from a file or a LAN host
    /// may go on without end ("Scroll of Scroll of…"), so what lies deeper stays as it is.
    /// </summary>
    private string? Find(string english, int nested)
    {
        if (_texts.TryGetValue(english, out var text))
        {
            return text;
        }

        if (nested < 0 || english.Length > LongestFilled)
        {
            return null;
        }

        foreach (var pattern in _patterns.Value)
        {
            if (pattern.Values(english) is { } values)
            {
                return TextTable.Fill(_texts[pattern.English], [.. values.Select(v => (v.Name, (object?)(Find(v.Value, nested - 1) ?? v.Value)))], CultureInfo.InvariantCulture);
            }
        }

        return null;
    }

    /// <summary>This table with <paramref name="over"/>'s words put over its own (a translator's try-out).</summary>
    public ContentTexts With(ContentTexts over)
    {
        var texts = new Dictionary<string, string>(_texts, StringComparer.Ordinal);
        foreach (var (english, text) in over._texts)
        {
            texts[english] = text;
        }

        return new ContentTexts(Language, texts);
    }

    /// <summary>The texts made from a row by filling its arguments: its longest piece of plain words, looked for first, and the whole.</summary>
    private sealed record Pattern(string English, string Words, Regex Whole, IReadOnlyList<string> Arguments)
    {
        public static Pattern Of(string english)
        {
            var whole = new StringBuilder("^");
            var arguments = new List<string>();
            var words = "";
            var at = 0;
            while (at < english.Length)
            {
                var open = english.IndexOf('{', at);
                var plain = open < 0 ? english[at..] : english[at..open];
                words = plain.Length > words.Length ? plain : words;
                whole.Append(Regex.Escape(plain));
                if (open < 0)
                {
                    break;
                }

                var close = english.IndexOf('}', open);
                var name = english[(open + 1)..close];
                whole.Append(arguments.Contains(name) ? $@"\k<{name}>" : Numbers.Contains(name) ? $@"(?<{name}>\d+)" : $"(?<{name}>.+?)");
                arguments.Add(name);
                at = close + 1;
            }

            return new(english, words, new Regex(whole.Append('$').ToString(), RegexOptions.CultureInvariant | RegexOptions.Singleline), [.. arguments.Distinct()]);
        }

        /// <summary>What fills the arguments in <paramref name="text"/>, or null when it was not made from this row.</summary>
        public IReadOnlyList<(string Name, string Value)>? Values(string text) =>
            text.Contains(Words, StringComparison.Ordinal) && Whole.Match(text) is { Success: true } match
                ? [.. Arguments.Select(a => (a, match.Groups[a].Value))]
                : null;
    }
}
