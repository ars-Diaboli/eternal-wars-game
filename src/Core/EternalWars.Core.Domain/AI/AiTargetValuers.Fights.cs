using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Magic;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;

namespace EternalWars.Core.Domain.AI;

/// <summary>The valuers of monsters, towns and town gates.</summary>
internal static partial class AiTargetValuers
{
    /// <summary>
    /// A monster stack, for a hero with an army: one that would join is worth a share of its power; another is beaten for
    /// <see cref="AiWeights.MonsterValue"/>, a share of its power and the exploring it opens (<see cref="TargetValuer.OpensTheWay"/>).
    /// </summary>
    private sealed class MonsterValuer : AiTargetValuer<MonsterGuard>
    {
        protected override AiTarget? Value(TargetScan scan, MonsterGuard monster, MapPosition visit)
        {
            if (scan.Hero.Army.IsEmpty)
            {
                return null;
            }

            var weights = scan.Weights;
            var stack = scan.Ai.SeenMonster(monster);
            var power = scan.Ai.Power(stack);
            var joins = GuardService.JoinRatio(monster.Disposition) is { } ratio && scan.Power >= ratio * power && scan.Hero.Army.CanAccept(monster.Creature);
            if (joins)
            {
                return new AiTarget(visit, weights.MonsterValue + (power * weights.JoinShare));
            }

            return scan.Plausible(power)
                ? scan.Fight(visit, weights.MonsterValue + (power * weights.GuardArmyShare) + scan.Valuer.OpensTheWay(scan.Owner, visit), Army.Of(stack))
                : null;
        }
    }

    /// <summary>
    /// A town: one not of the hero's team to take (on an arena map's preparation day only a neutral one: an enemy's brings its heroes onto ours
    /// before the battle, ADR-160); an own one to raise its Grail building with the Grail the hero carries (ADR-140), or for what it needs of
    /// the hero (<see cref="TargetValuer.TownNeed"/>).
    /// </summary>
    private sealed class TownValuer : AiTargetValuer<Town>
    {
        protected override AiTarget? Value(TargetScan scan, Town town, MapPosition visit)
        {
            var (state, hero) = (scan.State, scan.Hero);
            if (!scan.Ai.OwnTeam(scan.Owner, town.Owner) && !(scan.Ai.Preparing && town.Owner is not null))
            {
                return Capture(scan, town, visit);
            }

            if (town.Owner == scan.Owner && town.VisitPosition != hero.Position && GrailRules.Carries(state, hero) && town.Level(BuiltInBuildings.Grail) == 0
                && TownRules.Buildings(state, town).Contains(BuiltInBuildings.Grail))
            {
                return new AiTarget(visit, scan.Weights.GrailValue, Later: true);
            }

            return town.Owner == scan.Owner && town.VisitPosition != hero.Position && scan.Valuer.TownNeed(hero, town) is > 0 and var need
                ? new AiTarget(visit, need)
                : null;
        }

        /// <summary>
        /// Taking a town: worth <see cref="AiWeights.TownValue"/> (more an enemy's) and its dwellings, against its garrison behind the walls; a hero
        /// on the entrance defends it alone, behind its walls (ADR-106, ADR-112): that fight comes first, and is weighed with the town's worth; an
        /// unseen one is not known, and the town is valued by the garrison the AI knows of.
        /// </summary>
        private static AiTarget? Capture(TargetScan scan, Town town, MapPosition visit)
        {
            var (state, weights, owner) = (scan.State, scan.Weights, scan.Owner);
            var siege = SiegeRules.SpecOf(town);
            var worth = weights.TownValue + (town.Owner is null ? 0 : weights.EnemyTownValue) + (town.Dwellings.Count * weights.TownDwellingValue);
            if (state.HeroAt(visit) is { } gatekeeper && state.CanSee(owner, gatekeeper))
            {
                var keeper = scan.Ai.Seen(gatekeeper);
                return state.AreEnemies(owner, gatekeeper.Owner) && scan.Plausible(scan.Ai.ArmyPower(keeper))
                    ? new AiTarget(visit, worth + weights.EnemyHeroValue + (weights.HeroArmyShare * scan.Ai.ArmyPower(keeper)), keeper, gatekeeper.Attack, gatekeeper.Defense,
                        scan.HeroFightLoss(scan.Ai.ArmyPower(keeper)), Siege: gatekeeper.Owner == town.Owner ? siege : null)
                    : null;
            }

            var defenders = AdventureIntel.Reckoned(AdventureIntel.ScoutTown(state, town, owner).Garrison);
            var garrison = scan.Ai.ArmyPower(defenders);
            return scan.Plausible(garrison)
                ? new AiTarget(visit, worth + (weights.TownGarrisonShare * garrison), defenders.IsEmpty ? null : defenders, MaxLoss: weights.FightLoss, Siege: siege)
                : null;
        }
    }

    /// <summary>
    /// A town gate: worth (a little less than) the own town it leads to (<see cref="TargetScan.GateTown"/>); going there through the gate costs no
    /// movement (ADR-068).
    /// </summary>
    private sealed class TownGateValuer : AiTargetValuer<TownGate>
    {
        protected override AiTarget? Value(TargetScan scan, TownGate gate, MapPosition visit) =>
            scan.Away(visit) && scan.GateTown is { Need: var need } && scan.GuardsPlausible(visit)
                ? scan.Guarded(visit, scan.Weights.GateShare * need, later: true)
                : null;
    }
}
