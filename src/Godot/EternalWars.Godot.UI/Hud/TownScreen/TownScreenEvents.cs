using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Events;
using EternalWars.Godot.Shared.Events;

namespace EternalWars.Godot.UI.Hud.TownScreen;

/// <summary>
/// The town screens' narrow events (ADR-223): each group asks a part for a refresh only on an event about the town shown, its heroes (the
/// visitor on its entrance, the garrison hero) or its owner, so another hero's walk or another player's purse leaves the screen alone.
/// </summary>
internal static class TownScreenEvents
{
    /// <summary>Whether <paramref name="town"/> is the town the screen shows.</summary>
    public static bool IsShown(this ITownSectionHost host, MapObjectId town) => host.Shown?.Id == town;

    /// <summary>Whether <paramref name="player"/> owns the town shown.</summary>
    public static bool IsOwner(this ITownSectionHost host, PlayerId player) => host.Shown?.Owner == player;

    /// <summary>Whether a hero's step from <paramref name="from"/> to <paramref name="to"/> came onto or left the shown town's entrance.</summary>
    public static bool AtEntrance(this ITownSectionHost host, MapPosition from, MapPosition to) =>
        host.Shown is { } town && (town.VisitPosition == from || town.VisitPosition == to);

    /// <summary>Whether <paramref name="hero"/> is the shown town's garrison hero or its visitor.</summary>
    public static bool IsInTown(this ITownSectionHost host, HeroId hero) =>
        host.Shown is { } town && (town.GarrisonHero?.Id == hero || TownRules.VisitingHero(host.Session.State, town)?.Id == hero);

    /// <summary>An own hero came to or left the town's entrance or garrison: the visiting hero and the garrison hero the parts read.</summary>
    public static RefreshScheduler OnHeroPresence(this RefreshScheduler refresh, IEventSubscriber events, ITownSectionHost host) =>
        refresh.On<HeroMoved>(events, e => host.AtEntrance(e.From, e.To))
            .On<HeroTeleported>(events, e => host.AtEntrance(e.From, e.To))
            .On<HeroHired>(events, e => host.IsShown(e.Town))
            .On<HeroEnteredGarrison>(events, e => host.IsShown(e.Town))
            .On<HeroLeftGarrison>(events, e => host.IsShown(e.Town))
            .On<HeroDismissed>(events, e => host.IsOwner(e.Owner))
            .On<HeroDefeated>(events, e => host.IsOwner(e.Owner));

    /// <summary>The stacks of the town's garrison and of its heroes.</summary>
    public static RefreshScheduler OnArmies(this RefreshScheduler refresh, IEventSubscriber events, ITownSectionHost host) =>
        refresh.On<GarrisonChanged>(events, e => host.IsShown(e.Town))
            .On<ArmyChanged>(events, e => host.IsInTown(e.Hero))
            .On<CreaturesRecruited>(events, e => host.IsShown(e.Town))
            .On<CreaturesRecruitedMany>(events, e => host.IsShown(e.Town))
            .On<StackUpgraded>(events, e => host.IsShown(e.Town))
            .On<StackDismissed>(events, e => e.Town is { } town ? host.IsShown(town) : e.Hero is { } hero && host.IsInTown(hero))
            .On<CreaturesTransformed>(events, e => host.IsShown(e.Town));

    /// <summary>The owner's resources: what a price shows as lacking, and what can be bought.</summary>
    public static RefreshScheduler OnTreasury(this RefreshScheduler refresh, IEventSubscriber events, ITownSectionHost host) =>
        refresh.On<ResourcesChanged>(events, e => host.IsOwner(e.Player));

    /// <summary>
    /// The town's buildings and its governor, which nearly every part reads (what is built, the dwellings, the governor's discount): each part
    /// takes them with its own events, so a build refreshes each part once (ADR-545).
    /// </summary>
    public static RefreshScheduler OnBuildings(this RefreshScheduler refresh, IEventSubscriber events, ITownSectionHost host) =>
        refresh.On<TownBuilt>(events, e => host.IsShown(e.Town))
            .On<DwellingBuilt>(events, e => host.IsShown(e.Town))
            .On<TownBuildingDowngraded>(events, e => host.IsShown(e.Town))
            .On<GovernorChanged>(events, e => host.IsShown(e.Town));

    /// <summary>The creatures waiting in the town's dwellings: grown, recruited.</summary>
    public static RefreshScheduler OnWaiting(this RefreshScheduler refresh, IEventSubscriber events, ITownSectionHost host) =>
        refresh.On<TownCreaturesGrew>(events, e => host.IsShown(e.Town))
            .On<CreaturesRecruited>(events, e => host.IsShown(e.Town))
            .On<CreaturesRecruitedMany>(events, e => host.IsShown(e.Town));
}
