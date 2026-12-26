using System.Globalization;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Objects;

namespace EternalWars.Core.Domain.Localisation;

/// <summary>
/// A line of the text table that is not written out yet (ADR-756): its key, its arguments and, for a line that counts, its count. A rule says
/// why with one (a refusal, how the game ended) and never reads the language (ADR-496); whoever shows it asks for its <see cref="Text"/>. A LAN
/// host sends it as it is, so a refusal reads in the language of the player it reaches.
/// </summary>
/// <param name="Key">The line's key in the text tables.</param>
/// <param name="Arguments">What fills its <c>{names}</c>.</param>
/// <param name="Count">The number its plural form follows, also its <c>{count}</c>; null for a line that does not count.</param>
/// <param name="InSentence">Whether it is a name written inside a sentence (<see cref="EnumNames.InSentence(string)"/>).</param>
public sealed record KeyedLine(string Key, IReadOnlyList<LineArgument> Arguments, long? Count = null, bool InSentence = false)
{
    /// <summary>The line in the language chosen: for screens, logs and tests, never for a rule.</summary>
    public string Text => Texts.Catalog.Line(Texts.Language, this);

    /// <summary>
    /// The line as the state digest writes it: in the built-in English whatever the language, an enum value by its name in the code
    /// ("SpellPower"), so that a state has the same digest in every language.
    /// </summary>
    internal string Canonical =>
        TextCatalog.BuiltIn.Line(TextCatalog.English, this with { Arguments = [.. Arguments.Select(a => a.Canonical)] });

    /// <summary>The line of <paramref name="key"/> with its arguments: text, numbers, enum values, dates and other lines.</summary>
    public static KeyedLine Of(string key, params (string Name, object? Value)[] arguments) => new(key, [.. arguments.Select(LineArgument.Of)]);

    /// <summary>The line of <paramref name="key"/> in the plural form of <paramref name="count"/> (also its <c>{count}</c>), with its arguments.</summary>
    public static KeyedLine Plural(string key, long count, params (string Name, object? Value)[] arguments) => Of(key, arguments) with { Count = count };

    /// <summary>Text no line holds: a map author's own words, as they are, or a name of the shipped content, in the language's words.</summary>
    public static KeyedLine Written(string text) => KeyedLine.Of("common.as-written", ("text", text));

    /// <summary>The name of <paramref name="value"/> as it stands inside a sentence: "red", "gold".</summary>
    public static KeyedLine NameInSentence(Enum value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return new(EnumNames.KeyOf(value.GetType(), value.ToString()), [], InSentence: true);
    }

    /// <summary>The <paramref name="name"/> of something of the shipped content as it stands inside a sentence: "naga bank".</summary>
    public static KeyedLine NameInSentence(string name) => Written(name) with { InSentence = true };

    /// <summary>Two lines are the same with the same key, count and arguments.</summary>
    public bool Equals(KeyedLine? other) =>
        other is not null && Key == other.Key && Count == other.Count && InSentence == other.InSentence && Arguments.SequenceEqual(other.Arguments);

    public override int GetHashCode() => HashCode.Combine(Key, Count, InSentence, Arguments.Count);

    /// <summary>The line in the language chosen, as <see cref="Text"/>.</summary>
    public override string ToString() => Text;
}

/// <summary>
/// One argument of a <see cref="KeyedLine"/>: text (a hero's name; one of the shipped content shows in the language's words), a number written
/// in the language's culture, or another line (an enum value's name, a price). One of the three is set.
/// </summary>
/// <param name="Name">The <c>{name}</c> it fills.</param>
/// <param name="Text">Text written as it is.</param>
/// <param name="Number">A whole number.</param>
/// <param name="Line">Another line, written out in the same language.</param>
public sealed record LineArgument(string Name, string? Text = null, long? Number = null, KeyedLine? Line = null)
{
    /// <summary>The argument with an enum value's name as the code has it (<see cref="KeyedLine.Canonical"/>).</summary>
    internal LineArgument Canonical => Line is { } line && EnumNames.CodeName(line.Key) is { } name ? new(Name, name) : this;

    /// <summary>
    /// The argument of <paramref name="argument"/>'s value: an enum value by the key of its name (its name in words where no table has it), a date
    /// by its month, week and day, a tile by its place, a faction by its name, a player, hero or map object known only by its id by its number, a
    /// whole number as one, anything else as its text.
    /// </summary>
    public static LineArgument Of((string Name, object? Value) argument) => argument.Value switch
    {
        KeyedLine line => new(argument.Name, Line: line),
        string text => new(argument.Name, text),
        Enum value when EnumNames.KeyOf(value.GetType(), value.ToString()) is var key => Texts.Catalog.Table(TextCatalog.English).Has(key)
            ? new(argument.Name, Line: new KeyedLine(key, []))
            : new(argument.Name, EnumNames.Words(value.ToString())),
        GameDate date => new(argument.Name, Line: KeyedLine.Of(Texts.Key("date.full"), ("month", date.Month), ("week", date.Week), ("day", date.Day))),
        MapPosition tile => new(argument.Name, Line: KeyedLine.Of(Texts.Key("common.position"), ("x", tile.X), ("y", tile.Y), ("level", tile.Level))),
        TownTypeId town => new(argument.Name, BuiltInMapObjects.TownName(town)),
        PlayerId player => new(argument.Name, Line: KeyedLine.Of(Texts.Key("common.player-id"), ("number", player.Value + 1))), // the screens count from 1
        HeroId hero => new(argument.Name, Line: KeyedLine.Of(Texts.Key("common.hero-id"), ("number", hero.Value))),
        MapObjectId mapObject => new(argument.Name, Line: KeyedLine.Of(Texts.Key("common.object-id"), ("number", mapObject.Value))),
        int or long or short or byte => new(argument.Name, Number: Convert.ToInt64(argument.Value, CultureInfo.InvariantCulture)),
        var other => new(argument.Name, Convert.ToString(other, CultureInfo.InvariantCulture) ?? ""),
    };
}
