using EternalWars.Core.Domain.Common;

namespace EternalWars.Core.Domain.Towns;

/// <summary>How far streets and houses fill the town scene, by the town hall's level (TOWN-19, ADR-301).</summary>
public enum Settlement
{
    /// <summary>No town hall: no streets.</summary>
    None,

    /// <summary>The Village Hall.</summary>
    Village,

    /// <summary>The Town Hall.</summary>
    Town,

    /// <summary>The City Hall and the Capitol.</summary>
    City,
}

/// <summary>Street population and the owner whose colours fly on the fort (ADR-844).</summary>
public sealed record TownScenery(Settlement Settlement, PlayerId? Owner)
{
    /// <summary>The settlement a town hall level gives: none at 0, a village at 1, a town at 2, a city from 3 on (the Capitol too).</summary>
    public static Settlement SettlementOf(int townHallLevel) => townHallLevel switch
    {
        <= 0 => Settlement.None,
        1 => Settlement.Village,
        2 => Settlement.Town,
        _ => Settlement.City,
    };

    /// <summary>The town's scenery today.</summary>
    public static TownScenery Of(Town town)
    {
        ArgumentNullException.ThrowIfNull(town);
        return new TownScenery(SettlementOf(town.Level(BuiltInBuildings.TownHall)), town.Owner);
    }
}
