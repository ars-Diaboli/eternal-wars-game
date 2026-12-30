using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;

namespace EternalWars.Core.Domain.AI;

/// <summary>The valuers of what a hero flags or owns: resource providers, mines, deposits, dwellings and garrisons.</summary>
internal static partial class AiTargetValuers
{
    /// <summary>
    /// A resource provider with something for the hero: what waits at an own one; for another's, a week's output on average (what flagging a
    /// neutral one brings at once), doubled for the weeks to come (ADR-079), unless no week begins before a tournament's battle (ADR-366).
    /// </summary>
    private sealed class ProviderValuer : AiTargetValuer<ResourceProvider>
    {
        protected override AiTarget? Value(TargetScan scan, ResourceProvider provider, MapPosition visit) =>
            (provider.Owner != scan.Hero.Owner || !provider.Stored.IsEmpty) && scan.GuardsPlausible(visit) && scan.Away(visit)
                ? scan.Guarded(visit, Worth(scan, provider), later: provider.Stored.IsEmpty)
                : null;

        private static double Worth(TargetScan scan, ResourceProvider provider) =>
            provider.Owner == scan.Hero.Owner ? AiContext.Value(provider.Stored)
            : (1 + Math.Min(1, scan.Ai.WeeksToCome)) * Math.Max(AiContext.Value(provider.Stored), WeeklyValue(scan, provider));

        /// <summary>A provider's average week, without rolling.</summary>
        private static double WeeklyValue(TargetScan scan, ResourceProvider provider) => provider.Rule switch
        {
            ProviderRule.WaterWheel => scan.State.Date.AbsoluteWeek == 1 ? ResourceProviderRules.WaterWheelFirstWeek : ResourceProviderRules.WaterWheelGold,
            ProviderRule.Warehouse when provider.Definition.Resource == ResourceType.Gold => provider.Definition.Amount,
            ProviderRule.Warehouse => (AiContext.GoldValue(provider.Definition.Resource!.Value, provider.Definition.Amount) + ResourceProviderRules.WarehouseGold) / 2,
            ProviderRule.Windmill => 4.5 * ((2 * AiContext.GoldValue(ResourceType.Ore, 1)) + (3 * AiContext.GoldValue(ResourceType.Crystal, 1))) / 5,
            _ => (ResourceProviderRules.GardenGold + AiContext.GoldValue(ResourceType.Crystal, ResourceProviderRules.GardenMagic)) / 2,
        };
    }

    /// <summary>A mine not of the hero's team: <see cref="TargetScan.IncomeDays"/> of its output, behind its own guard if it has one.</summary>
    private sealed class MineValuer : AiTargetValuer<Mine>
    {
        protected override AiTarget? Value(TargetScan scan, Mine mine, MapPosition visit)
        {
            if (scan.Ai.OwnTeam(scan.Owner, mine.Owner))
            {
                return null;
            }

            var guard = mine.Guard is { } g ? scan.Ai.Seen([new CreatureStack(g.Creature, Math.Max(1, g.Count ?? 1))], visit, null)[0] : null;
            return guard is null || scan.Plausible(scan.Ai.Power(guard))
                ? new AiTarget(visit, scan.IncomeDays * mine.DailyYield * AiContext.GoldValue(mine.Resource, 1), guard is null ? null : Army.Of(guard), Later: true)
                : null;
        }
    }

    /// <summary>A deposit the player can pay for: the mine it becomes, for <see cref="TargetScan.IncomeDays"/>, less a share of its price.</summary>
    private sealed class DepositValuer : AiTargetValuer<Deposit>
    {
        protected override AiTarget? Value(TargetScan scan, Deposit deposit, MapPosition visit)
        {
            if (!scan.Ai.Spare(scan.Owner).CanAfford(deposit.Price) || !scan.GuardsPlausible(visit) || !scan.Away(visit))
            {
                return null;
            }

            var mine = scan.State.ObjectCatalog.Get(deposit.Definition.Becomes!);
            return scan.Guarded(visit, (scan.IncomeDays * mine.DailyYield * AiContext.GoldValue(mine.Resource!.Value, 1)) - (scan.Weights.DepositPriceShare * AiContext.Value(deposit.Price)), later: true);
        }
    }

    /// <summary>
    /// A creature dwelling: a guarded one is beaten to flag it (ADR-068), worth the dwelling plus the experience; another is flagged (so
    /// caravans can hire there) and what waits bought, if the hero can pay and has room.
    /// </summary>
    private sealed class DwellingValuer : AiTargetValuer<CreatureDwelling>
    {
        protected override AiTarget? Value(TargetScan scan, CreatureDwelling dwelling, MapPosition visit)
        {
            var weights = scan.Weights;
            if (dwelling.Guard is { } guard && scan.Away(visit))
            {
                var stack = scan.Ai.Seen([new CreatureStack(guard.Creature, Math.Max(1, guard.Count ?? 1))], visit, null)[0]!;
                return scan.Plausible(scan.Ai.Power(stack) + scan.GuardPower(visit))
                    ? scan.Fight(visit, weights.DwellingGuardValue + (weights.GuardArmyShare * scan.Ai.Power(stack)), Army.Of(stack))
                    : null;
            }

            if (scan.Hero.AdjacentVisit == dwelling.Id || !scan.GuardsPlausible(visit) || !scan.Away(visit))
            {
                return null;
            }

            var dwelt = scan.State.Creatures.Get(dwelling.Creature);
            var buyable = scan.Hero.Army.CanAccept(dwelt.Id)
                ? TownRules.MaxAffordable(scan.State.GetPlayer(scan.Owner).Resources, dwelt.Cost, dwelling.Available ?? 0) : 0;
            var worth = (scan.Ai.OwnTeam(scan.Owner, dwelling.Owner) || scan.Ai.Preparing || scan.Ai.WeeksToCome == 0 ? 0 : weights.DwellingValue)
                + (weights.DwellingBuyShare * buyable * dwelt.FightValue);
            return worth > 0 ? scan.Guarded(visit, worth) : null;
        }
    }

    /// <summary>
    /// A garrison not of the hero's team: <see cref="AiWeights.GarrisonValue"/>, a share of the troops beaten and the exploring it opens
    /// (<see cref="TargetValuer.OpensTheWay"/>).
    /// </summary>
    private sealed class GarrisonValuer : AiTargetValuer<MapGarrison>
    {
        protected override AiTarget? Value(TargetScan scan, MapGarrison garrison, MapPosition visit)
        {
            if (scan.Ai.OwnTeam(scan.Owner, garrison.Owner) || !scan.Away(visit))
            {
                return null;
            }

            var troops = scan.Ai.Seen(garrison.Troops.Stacks.Select(s => s.Stack), visit, garrison.Owner);
            return scan.Plausible(scan.Ai.ArmyPower(troops))
                ? scan.Fight(visit, scan.Weights.GarrisonValue + (scan.Weights.GuardArmyShare * scan.Ai.ArmyPower(troops)) + scan.Valuer.OpensTheWay(scan.Owner, visit), troops.IsEmpty ? null : troops, later: true)
                : null;
        }
    }
}
