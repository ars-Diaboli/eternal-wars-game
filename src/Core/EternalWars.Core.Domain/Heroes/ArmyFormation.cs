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

/// <summary>The formations' names and what they do, for the hero screen's buttons (ADR-462).</summary>
public static class Formations
{
    public static string Name(ArmyFormation formation) => formation switch
    {
        ArmyFormation.Tight => "Tight",
        _ => "Loose",
    };

    public static string Describe(ArmyFormation formation) => formation switch
    {
        ArmyFormation.Tight => "Tight formation: the stacks stand together in the middle of their columns when a battle starts",
        _ => "Loose formation: the stacks spread over the whole height of their columns when a battle starts",
    };
}
