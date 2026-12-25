using EternalWars.Core.Domain.Localisation;

namespace EternalWars.Core.Domain.Heroes;

/// <summary>
/// How a hero's army stands at the start of a battle (ADR-462), as in HoMM3: <see cref="Loose"/> spreads each column of stacks over the field's
/// height, <see cref="Tight"/> packs them together in its middle, a cell apart.
/// </summary>
public enum ArmyFormation
{
    Loose,
    Tight,
}

/// <summary>The formations' names (as keys, for their buttons) and what they do, for the hero screen (ADR-462).</summary>
public static class Formations
{
    public static string NameKey(ArmyFormation formation) =>
        formation == ArmyFormation.Tight ? Texts.Key("hero.formation.tight-name") : Texts.Key("hero.formation.loose-name");

    public static string Describe(ArmyFormation formation) =>
        Texts.Line(formation == ArmyFormation.Tight ? Texts.Key("hero.formation.tight-about") : Texts.Key("hero.formation.loose-about"));
}
