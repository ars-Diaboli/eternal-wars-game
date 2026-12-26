using System.Globalization;
using System.Text;

namespace EternalWars.Core.Domain.Localisation;

/// <summary>
/// The shown names of the game's enum values (ADR-496): a value's name is the line <c>name.&lt;type&gt;.&lt;value&gt;</c>
/// (<c>name.terrain-type.forest-floor</c>), written as it stands alone ("Forest floor"). A value no table names shows its own name in words, so
/// a new one shows at once, and stands out in the pseudo-language until it has its line.
/// </summary>
public static class EnumNames
{
    /// <summary>What every key of a value's name starts with.</summary>
    public const string Prefix = "name.";

    /// <summary>The key of <paramref name="value"/>'s name, for a control's text the engine translates.</summary>
    public static string Key<T>(T value) where T : struct, Enum => KeyOf(typeof(T), value.ToString());

    /// <summary>The key of the name of the value <paramref name="value"/> of the enum <paramref name="type"/>.</summary>
    public static string KeyOf(Type type, string value)
    {
        ArgumentNullException.ThrowIfNull(type);
        return $"{Prefix}{Joined(type.Name, '-')}.{Joined(value, '-')}";
    }

    /// <summary>The value's name in the code, from the key of its shown name ("SpellPower" from <c>name.primary-stat.spell-power</c>); null for any other key.</summary>
    internal static string? CodeName(string key) => key.StartsWith(Prefix, StringComparison.Ordinal)
        ? string.Concat(key[(key.LastIndexOf('.') + 1)..].Split('-').Select(w => char.ToUpperInvariant(w[0]) + w[1..]))
        : null;

    /// <summary>The value's name standing alone: "Forest floor", "Gold".</summary>
    public static string Name<T>(this T value) where T : struct, Enum => Of(Texts.Catalog, Texts.Language, value);

    /// <summary>The name of <paramref name="value"/> in <paramref name="language"/>, as an enum handed to a line as an argument is written.</summary>
    public static string Of(TextCatalog catalog, string language, Enum value)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(value);
        var key = KeyOf(value.GetType(), value.ToString());
        return catalog.Table(TextCatalog.English).Has(key) ? catalog.Line(language, key, null, []) : Words(value.ToString());
    }

    /// <summary>The value's name inside a sentence: "forest floor", "gold".</summary>
    public static string NameInSentence<T>(this T value) where T : struct, Enum => InSentence(value.Name());

    /// <summary>
    /// A name that stands alone (of the shipped content too: <see cref="Texts.Shown"/>) as it is written inside a sentence: in lower case, but for a
    /// word all in capitals ("AI") and for German, whose nouns keep their capital.
    /// </summary>
    public static string InSentence(string name) => InSentence(Texts.Shown(name), Texts.Language);

    /// <summary>A name that stands alone as <paramref name="language"/> writes it inside a sentence.</summary>
    internal static string InSentence(string name, string language)
    {
        ArgumentNullException.ThrowIfNull(name);
        var culture = TextCatalog.CultureOf(language);
        return PluralRules.Base(language) == "de" ? name
            : string.Join(' ', name.Split(' ').Select(w => w.Length > 1 && w.All(char.IsUpper) ? w : w.ToLower(culture)));
    }

    /// <summary>"ForestFloor" → "Forest floor".</summary>
    public static string Words(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        var words = Joined(name, ' ');
        return words.Length == 0 ? name : char.ToUpper(words[0], CultureInfo.InvariantCulture) + words[1..];
    }

    /// <summary>The words of a name written in capitals, in lower case with <paramref name="between"/> between them.</summary>
    private static string Joined(string name, char between)
    {
        var text = new StringBuilder(name.Length + 4);
        for (var i = 0; i < name.Length; i++)
        {
            if (i > 0 && char.IsUpper(name[i]) && !char.IsUpper(name[i - 1]))
            {
                text.Append(between);
            }

            text.Append(char.ToLowerInvariant(name[i]));
        }

        return text.ToString();
    }
}
