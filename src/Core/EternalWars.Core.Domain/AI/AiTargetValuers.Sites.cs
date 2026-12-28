using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Magic;
using EternalWars.Core.Domain.Objects;

namespace EternalWars.Core.Domain.AI;

/// <summary>
/// The valuers of the sites a hero visits for itself: training, buffs, shrines, skill schools, hill forts, war machine factories, observatories,
/// obelisks, keymasters' tents, prisons and quest objects.
/// </summary>
internal static partial class AiTargetValuers
{
    /// <summary>A training site the hero may still use, while the training is worth the trip and the player can pay with gold to spare.</summary>
    private sealed class TrainingValuer : AiTargetValuer<TrainingSite>
    {
        protected override AiTarget? Value(TargetScan scan, TrainingSite training, MapPosition visit) =>
            training.CanCollect(scan.Hero.Id, scan.State.Date) && Worth(scan, training.Rule) is > 0 and var worth && scan.GuardsPlausible(visit) && scan.Away(visit)
                ? scan.Guarded(visit, worth)
                : null;

        /// <summary>What training is worth to the hero now (0: not worth the trip, or the player cannot pay with gold to spare).</summary>
        private static double Worth(TargetScan scan, TrainingRule rule)
        {
            var (hero, weights) = (scan.Hero, scan.Weights);
            var gold = scan.State.GetPlayer(hero.Owner).Resources.Gold;
            return rule switch
            {
                TrainingRule.LearningStone => weights.LearningStoneValue,
                TrainingRule.Arena or TrainingRule.ColosseumOfTheMagi => weights.ArenaValue,
                TrainingRule.LibraryOfEnlightenment => hero.Level >= TrainingRules.LibraryLevel ? weights.LibraryValue : 0,
                TrainingRule.Gazebo => gold >= TrainingRules.GazeboGold + weights.TrainingCushion ? weights.GazeboValue : 0,
                TrainingRule.DreamTeacher => weights.DreamTeacherValue,
                TrainingRule.TrainingGrounds or TrainingRule.MarlettoTower or TrainingRule.StarAxis or TrainingRule.GardenOfRevelation => weights.StatPointValue,
                _ => gold >= TrainingRules.TreeGold + weights.TrainingCushion ? weights.TreeValue : 0,
            };
        }
    }

    /// <summary>A buff site the hero may still use: a buff is worth a short detour at most; the Magic Well nothing until there are spells.</summary>
    private sealed class BuffValuer : AiTargetValuer<BuffSite>
    {
        protected override AiTarget? Value(TargetScan scan, BuffSite buff, MapPosition visit) =>
            buff.CanCollect(scan.Hero.Id, scan.State.Date) && Worth(scan.Weights, buff.Rule) is > 0 and var worth && scan.GuardsPlausible(visit) && scan.Away(visit)
                ? scan.Guarded(visit, worth)
                : null;

        private static double Worth(AiWeights weights, BuffRule rule) => rule switch
        {
            BuffRule.Stables => weights.StablesValue,
            BuffRule.FountainOfYouth or BuffRule.MineralSpring or BuffRule.RallyFlag => weights.StrongBuffValue,
            BuffRule.FaerieRing or BuffRule.Temple or BuffRule.CloverField or BuffRule.Rainbow => weights.BuffSiteValue,
            _ => 0,
        };
    }

    /// <summary>Seek a learnable spell or new warcries the hero can use in battle.</summary>
    private sealed class ShrineValuer : AiTargetValuer<Shrine>
    {
        protected override AiTarget? Value(TargetScan scan, Shrine shrine, MapPosition visit)
        {
            var level = shrine.SpellLevel;
            if (ShrineRules.IsWarcry(shrine.Definition))
            {
                level = Math.Min(level, (int)scan.Hero.SkillLevelOf(BuiltInSkills.Warcry)) - scan.Hero.WarcriesLearned;
            }
            else if (shrine.Spell is not { } taught || scan.Hero.Spells.ContainsKey(taught) ||
                     !scan.State.Spells.TryGet(taught, out var spell) || !MagicRules.CanLearn(scan.Hero, spell))
            {
                return null;
            }

            return level > 0 && scan.GuardsPlausible(visit) && scan.Away(visit)
                ? scan.Guarded(visit, scan.Weights.ShrineLevelValue * level)
                : null;
        }
    }

    /// <summary>
    /// A University or War Academy: the lessons the hero would take (<see cref="TargetValuer.LessonsToTake"/>); before the first visit (the
    /// lessons are drawn then) a guess of one lesson when the player can pay for one.
    /// </summary>
    private sealed class SchoolValuer : AiTargetValuer<SkillSchool>
    {
        protected override AiTarget? Value(TargetScan scan, SkillSchool school, MapPosition visit) =>
            scan.Away(visit) && Worth(scan, school) is > 0 and var worth && scan.GuardsPlausible(visit) ? scan.Guarded(visit, worth) : null;

        private static double Worth(TargetScan scan, SkillSchool school) =>
            school.Lessons.ContainsKey(scan.Hero.Id) ? scan.Weights.LessonValue * scan.Valuer.LessonsToTake(scan.Hero, school).Count
            : scan.Ai.Spare(scan.Hero.Owner).CanAfford(SkillSchoolRules.Price) ? scan.Weights.LessonValue : 0;
    }

    /// <summary>A hill fort: the town price of the upgrades the hero would buy (<see cref="TargetScan.HillFortGain"/>).</summary>
    private sealed class HillFortValuer : AiTargetValuer<HillFort>
    {
        protected override AiTarget? Value(TargetScan scan, HillFort fort, MapPosition visit) =>
            scan.Away(visit) && scan.HillFortGain is > 0 and var gain && scan.GuardsPlausible(visit) ? scan.Guarded(visit, gain) : null;
    }

    /// <summary>A war machine factory: <see cref="AiWeights.WarMachineValue"/> a machine the hero would buy (<see cref="TargetScan.FactoryWants"/>).</summary>
    private sealed class FactoryValuer : AiTargetValuer<WarMachineFactory>
    {
        protected override AiTarget? Value(TargetScan scan, WarMachineFactory factory, MapPosition visit) =>
            scan.Away(visit) && scan.FactoryWants is > 0 and var machines && scan.GuardsPlausible(visit)
                ? scan.Guarded(visit, scan.Weights.WarMachineValue * machines)
                : null;
    }

    /// <summary>An observatory none of the player's heroes has visited.</summary>
    private sealed class ObservatoryValuer : AiTargetValuer<Observatory>
    {
        protected override AiTarget? Value(TargetScan scan, Observatory observatory, MapPosition visit) =>
            !observatory.Visits.Heroes.Any(h => scan.State.MapHero(h)?.Owner == scan.Owner) && scan.GuardsPlausible(visit) && scan.Away(visit)
                ? scan.Guarded(visit, scan.Weights.ObservatoryValue, later: true)
                : null;
    }

    /// <summary>An obelisk the player has not visited, while the Grail is hidden and unfound (ADR-140).</summary>
    private sealed class ObeliskValuer : AiTargetValuer<Obelisk>
    {
        protected override AiTarget? Value(TargetScan scan, Obelisk obelisk, MapPosition visit) =>
            GrailRules.SiteOf(scan.State, scan.Hero.Owner) is { Position: not null, IsFound: false } && scan.Away(visit)
            && !obelisk.WasVisitedBy(scan.Owner) && scan.GuardsPlausible(visit)
                ? scan.Guarded(visit, scan.Weights.ObeliskValue, later: true)
                : null;
    }

    /// <summary>A keymaster's tent whose key the player lacks: it opens the border posts of its colour (ADR-071), worth most once one is known to bar the way.</summary>
    private sealed class KeymasterValuer : AiTargetValuer<KeymasterTent>
    {
        protected override AiTarget? Value(TargetScan scan, KeymasterTent tent, MapPosition visit)
        {
            if (scan.State.GetPlayer(scan.Owner).Keys.Contains(tent.Colour) || !scan.GuardsPlausible(visit) || !scan.Away(visit))
            {
                return null;
            }

            var barred = scan.State.ObjectsOf<BorderPost>().Any(b => b.Colour == tent.Colour && scan.State.Fog.IsExplored(scan.Owner, b.VisitPosition));
            return scan.Guarded(visit, barred ? scan.Weights.BarredKeyValue : scan.Weights.KeyValue, later: !barred);
        }
    }

    /// <summary>A keyed guard has to be cleared before a route can cross it. Walk-on gates are already passable with the key.</summary>
    private sealed class BorderPostValuer : AiTargetValuer<BorderPost>
    {
        protected override AiTarget? Value(TargetScan scan, BorderPost post, MapPosition visit) =>
            !post.IsGate && post.Footprint.IsAdjacent && !BorderRules.Bars(scan.State, scan.Owner, post.Colour)
                && scan.GuardsPlausible(visit) && scan.Away(visit)
                ? scan.Guarded(visit, scan.Weights.GuardOpened + scan.Valuer.OpensTheWay(scan.Owner, visit))
                : null;
    }

    /// <summary>A prison holding a hero, while the player may have another: a hero without an army.</summary>
    private sealed class PrisonValuer : AiTargetValuer<Prison>
    {
        protected override AiTarget? Value(TargetScan scan, Prison prison, MapPosition visit) =>
            prison.Hero is not null && !scan.State.HeroLimitReached(scan.Owner) && scan.GuardsPlausible(visit) && scan.Away(visit)
                ? scan.Guarded(visit, scan.Weights.PrisonValue, later: true)
                : null;
    }

    /// <summary>
    /// A Seer's Hut or Quest Guard whose stage the hero meets and which gives more than it takes (<see cref="TargetValuer.QuestWorth"/>, EVT-6);
    /// the others are obstacles.
    /// </summary>
    private sealed class QuestSiteValuer : AiTargetValuer<QuestSite>
    {
        protected override AiTarget? Value(TargetScan scan, QuestSite site, MapPosition visit) =>
            scan.Away(visit) && scan.Valuer.QuestWorth(scan.Hero, site) is > 0 and var worth && scan.GuardsPlausible(visit) ? scan.Guarded(visit, worth) : null;
    }
}
