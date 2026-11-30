using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Objects;

namespace EternalWars.Core.Domain.AI;

/// <summary>The valuers of what a hero picks up or takes once: piles, artifacts, chests, loot sites, creature banks and Pandora's Boxes.</summary>
internal static partial class AiTargetValuers
{
    /// <summary>A resource pile: its amount in gold (the least it may hold when unrolled).</summary>
    private sealed class PileValuer : AiTargetValuer<ResourcePile>
    {
        protected override AiTarget? Value(TargetScan scan, ResourcePile pile, MapPosition visit) =>
            scan.GuardsPlausible(visit, pickup: true)
                ? scan.Guarded(visit, AiContext.GoldValue(pile.Resource, pile.Amount ?? ResourcePile.AmountRange(pile.Resource).Min), pickup: true)
                : null;
    }

    /// <summary>An artifact lying on the map, while the backpack has room (<see cref="TargetValuer.ArtifactWorth"/>).</summary>
    private sealed class ArtifactValuer : AiTargetValuer<ArtifactPickup>
    {
        protected override AiTarget? Value(TargetScan scan, ArtifactPickup pickup, MapPosition visit) =>
            pickup.Artifact is { } artifact && !scan.Hero.Artifacts.BackpackFull && scan.State.Artifacts.TryGet(artifact, out var found)
            && scan.GuardsPlausible(visit, pickup: true)
                ? scan.Guarded(visit, scan.Valuer.ArtifactWorth(scan.Hero, found), pickup: true)
                : null;
    }

    /// <summary>A treasure chest: <see cref="AiWeights.ChestValue"/>.</summary>
    private sealed class ChestValuer : AiTargetValuer<TreasureChest>
    {
        protected override AiTarget? Value(TargetScan scan, TreasureChest chest, MapPosition visit) =>
            scan.GuardsPlausible(visit, pickup: true) ? scan.Guarded(visit, scan.Weights.ChestValue, pickup: true) : null;
    }

    /// <summary>A loot site the hero may still collect: its average worth (<see cref="LootWorth"/>).</summary>
    private sealed class LootValuer : AiTargetValuer<LootSite>
    {
        protected override AiTarget? Value(TargetScan scan, LootSite site, MapPosition visit) =>
            site.CanCollect(scan.Hero.Id, scan.State.Date) && scan.GuardsPlausible(visit, pickup: site.Vanishes) && scan.Away(visit)
                ? scan.Guarded(visit, LootWorth(scan.Weights, site.Rule), pickup: site.Vanishes)
                : null;

        /// <summary>
        /// A loot site's average worth by the AI's values (<see cref="AiWeights.MinorArtifactValue"/>, <see cref="AiWeights.MajorArtifactValue"/>,
        /// the tomb's morale as a cost); the chances and average amounts are the loot rules' (<see cref="LootSite"/>).
        /// </summary>
        private static double LootWorth(AiWeights weights, LootRule rule)
        {
            var resource = ResourceProviderRules.NonGold.Average(r => AiContext.GoldValue(r, 1));
            return rule switch
            {
                LootRule.Campfire => 500 + (5 * resource),
                LootRule.SupplyCrates => 10 * resource,
                LootRule.TravelersWagon => (0.3 * weights.MinorArtifactValue) + (0.6 * 3.5 * resource),
                LootRule.Corpse => 0.2 * weights.MinorArtifactValue,
                LootRule.LeanTo => 3.5 * resource,
                LootRule.MagesChest => (0.9 * weights.MinorArtifactValue) + (0.05 * weights.MajorArtifactValue) + (0.3 * 750),
                _ => weights.TombArtifactValue - weights.TombMoraleCost,
            };
        }
    }

    /// <summary>
    /// A guarded creature bank: worth its reward; the simulated fight later decides whether the hero can take it (the guard stays whole if it
    /// fails).
    /// </summary>
    private sealed class BankValuer : AiTargetValuer<CreatureBank>
    {
        protected override AiTarget? Value(TargetScan scan, CreatureBank bank, MapPosition visit)
        {
            if (!bank.IsGuarded || !scan.Away(visit) || scan.Hero.Army.IsEmpty)
            {
                return null;
            }

            var guard = scan.Ai.Seen(bank.Guard, visit, null);
            var weights = scan.Weights;
            return scan.Plausible(scan.Ai.ArmyPower(guard))
                ? scan.Fight(visit, AiContext.Value(bank.Reward) + (bank.RewardArtifact is null ? 0 : weights.BankArtifactValue) + (weights.BankArtifactValue * bank.MoreArtifacts.Count), guard)
                : null;
        }
    }

    /// <summary>
    /// A Pandora's Box worth something to the hero (<see cref="TargetValuer.BoxValue"/>): weighed by its contents against its own guard, else
    /// the monsters next to it; the simulated fight later decides.
    /// </summary>
    private sealed class BoxValuer : AiTargetValuer<PandorasBox>
    {
        protected override AiTarget? Value(TargetScan scan, PandorasBox box, MapPosition visit)
        {
            if (!scan.Away(visit) || (box.IsGuarded && scan.Hero.Army.IsEmpty) || scan.Valuer.BoxValue(scan.Hero, box.Contents) is not (> 0 and var worth))
            {
                return null;
            }

            var guard = box.IsGuarded ? scan.Ai.Seen(box.Guard, visit, null) : scan.Valuer.GuardArmy(visit);
            return scan.Plausible(guard is null ? 0 : scan.Ai.ArmyPower(guard)) ? scan.Fight(visit, worth, guard) : null;
        }
    }
}
