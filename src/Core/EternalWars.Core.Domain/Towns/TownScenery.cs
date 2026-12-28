using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;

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

/// <summary>
/// The houses and banners around the town's plots (ADR-301, ADR-809). The settlement
/// controls which streets are populated. The owner supplies the colours and the hero’s
/// school supplies the charge on the garrison banner above the keep (TOWN-22).
/// </summary>
public sealed record TownScenery(
    Settlement Settlement,
    PlayerId? Owner,
    HeroId? GarrisonHero,
    Common.TownTypeId? GarrisonHeroTown)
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
    public static TownScenery Of(GameState state, Town town)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(town);
        var hero = town.GarrisonHero;
        return new TownScenery(
            SettlementOf(town.Level(BuiltInBuildings.TownHall)),
            town.Owner,
            hero?.Id,
            hero is null ? null : ProgressionService.TownOf(state, hero));
    }
}
