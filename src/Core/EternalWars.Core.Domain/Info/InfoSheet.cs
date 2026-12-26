using EternalWars.Core.Domain.Localisation;

namespace EternalWars.Core.Domain.Info;

/// <summary>
/// What a right-click information window shows (ADR-118, UI-3; ADR-154): a title, a line under it (what kind of thing it is) and the lines of
/// the window. Built by <see cref="InfoSheets"/>; the front-end only lays it out.
/// </summary>
public sealed record InfoSheet(string Title, string Kind, IReadOnlyList<InfoLine> Lines)
{
    /// <summary>The thing's name, one of the shipped content in the language's words (ADR-773).</summary>
    public string Title { get; init; } = Texts.Shown(Title);

    /// <summary>The lines in words, one text a line.</summary>
    public IReadOnlyList<string> Text => [.. Lines.Select(l => l.Text)];
}

/// <summary>The numbers of a hero, a creature or a spell that an information window names, each with its icon.</summary>
public enum InfoStat
{
    Attack,
    Defense,
    SpellPower,
    Knowledge,
    Morale,
    Luck,
    Mana,
    Damage,
    Health,
    Speed,
    Initiative,
    Shots,
}

/// <summary>
/// A part of an information window's line: words, or a number (<paramref name="Stat"/>) with its value. The front-end shows the number's icon in
/// place of its name and never reads the words (ADR-471).
/// </summary>
public sealed record InfoPart(string Text, InfoStat? Stat = null, string Value = "")
{
    /// <summary>A number with its value: "Attack 5", "Damage 2–3".</summary>
    public static InfoPart Of(InfoStat stat, string value) => new(Texts.Line("info.stat", ("stat", NameOf(stat)), ("value", value)), stat, value);

    /// <summary>Words alone.</summary>
    public static implicit operator InfoPart(string text) => new(text);

    /// <summary>The number's name in the language: "Spell Power".</summary>
    public static string NameOf(InfoStat stat) => Texts.Line(stat switch
    {
        InfoStat.Attack => Texts.Key("stat.attack"),
        InfoStat.Defense => Texts.Key("stat.defense"),
        InfoStat.SpellPower => Texts.Key("stat.spell-power"),
        InfoStat.Knowledge => Texts.Key("stat.knowledge"),
        InfoStat.Morale => Texts.Key("stat.morale"),
        InfoStat.Luck => Texts.Key("stat.luck"),
        InfoStat.Mana => Texts.Key("stat.mana"),
        InfoStat.Damage => Texts.Key("stat.damage"),
        InfoStat.Health => Texts.Key("stat.health"),
        InfoStat.Speed => Texts.Key("stat.speed"),
        InfoStat.Initiative => Texts.Key("stat.initiative"),
        _ => Texts.Key("stat.shots"),
    });
}

/// <summary>One line of an information window: a sentence, or several <see cref="InfoPart"/>s side by side.</summary>
public sealed record InfoLine(IReadOnlyList<InfoPart> Parts)
{
    /// <summary>The line in words, its parts three spaces apart: "Attack 3   Defense 2   Damage 1–2".</summary>
    public string Text => string.Join("   ", Parts.Select(p => p.Text));

    /// <summary>A line of the parts given.</summary>
    public static InfoLine Of(params IReadOnlyList<InfoPart> parts) => new(parts);

    /// <summary>A line of one sentence.</summary>
    public static implicit operator InfoLine(string text) => new([text]);

    public override string ToString() => Text;
}
