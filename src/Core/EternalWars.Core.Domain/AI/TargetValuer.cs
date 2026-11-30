using System.Globalization;
using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Artifacts;
using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Magic;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Pathfinding;
using EternalWars.Core.Domain.Towns;

namespace EternalWars.Core.Domain.AI;

/// <summary>
/// The value of the places a hero could go to (ADR-059): everything its player has explored that is worth a visit, in gold, with who has to
/// be beaten there; the choice among them, weighed by the route's cost and a simulated fight; and the exploring tile when nothing beats
/// going into the unknown. It keeps one route cost map per hero and game moment, so each candidate's cost is a lookup; only the target
/// chosen is searched in full, by the move. The costs are those of <see cref="HeroMovementService.FindPath"/>.
/// </summary>
internal sealed partial class TargetValuer(AiContext ai, ThreatMap threats)
{
    private readonly AiContext _ai = ai;
    private readonly ThreatMap _threats = threats;
    private readonly GameSession _session = ai.Session;
    private readonly GameState _state = ai.State;
    private readonly AiWeights _weights = ai.Weights;

    private PathFinder? _paths;
    private PathFinder.CostMap? _costs;
    private (HeroId Hero, long Stamp) _costsFor;
    private PathFinder.ReverseCostMap? _costsTo;
    private PathFinder.CostMap? _homeCosts;
    private (HeroId Hero, long Stamp, MapPosition Home) _homeCostsFor;
    private IReadOnlyList<MapObject>? _valuedFrom;
    private List<MapObject> _valued = [];
    private (MapPosition Position, bool Pickup, long Stamp)? _guardsFor;
    private CreatureStack[] _guards = [];
    private readonly HashSet<MapPosition> _exploreSeen = [];
    private readonly Queue<MapPosition> _exploreQueue = new();
    private readonly List<MapPosition> _exploreFrontier = [];

    private PathFinder Paths => _paths ??= new PathFinder(_state);

    /// <summary>The cost of the hero's cheapest route to <paramref name="target"/>, or null when there is none.</summary>
    public int? WalkCost(Hero hero, MapPosition target)
    {
        // The game changes only through commands (and moves): until one runs, the same map answers.
        var key = (hero.Id, _session.ChangeStamp);
        if (_costs is null || _costsFor != key)
        {
            _costs = Paths.CostsFrom(hero.Id, reuse: _costs);
            _costsFor = key;
        }

        return _costs.CostTo(target);
    }

    /// <summary>
    /// The costs of the hero's cheapest routes to <paramref name="target"/> from tiles it does not stand on (Dimension Door landings); good
    /// until the game changes.
    /// </summary>
    public PathFinder.ReverseCostMap CostsTo(Hero hero, MapPosition target) => _costsTo = Paths.CostsTo(hero.Id, target, reuse: _costsTo);

    /// <summary>
    /// What finding it is worth to the hero (ADR-121): a piece of an assembled relic counts <see cref="AiWeights.RelicPieceShare"/> again for each
    /// other piece the hero already has (worn or carried), so the AI goes for the last pieces.
    /// </summary>
    public double FindScore(Hero hero, ArtifactDefinition artifact) =>
        AdventureAi.Score(artifact) * (1 + (_weights.RelicPieceShare * (_state.Artifacts.RelicOf(artifact.Id) is { } relic
            ? _state.Artifacts.Get(relic).Pieces.Count(p => p != artifact.Id && hero.Artifacts.Has(p))
            : 0)));

    private long GuardPower(MapPosition position, bool pickup = false) => Guards(position, pickup).Sum(_ai.Power);

    /// <summary>
    /// The guards a hero entering <paramref name="position"/> must beat, as the hero's player sees them (<see cref="AiContext.GuardsToBeat"/>);
    /// worked out once for the tile and game moment, as a target's check and its value both ask.
    /// </summary>
    private CreatureStack[] Guards(MapPosition position, bool pickup)
    {
        var key = (position, pickup, _session.ChangeStamp);
        if (_guardsFor != key)
        {
            _guards = [.. _ai.GuardsToBeat(position, pickup).Select(_ai.SeenMonster)];
            _guardsFor = key;
        }

        return _guards;
    }

    /// <summary>
    /// What a visit to a resource provider is worth: what waits at an own one; for another's, a week's output on average (what flagging a
    /// neutral one brings at once), doubled for the weeks to come (ADR-079), unless no week begins before a tournament's battle (ADR-366).
    /// </summary>
    private double ProviderValue(Hero hero, ResourceProvider provider) =>
        provider.Owner == hero.Owner ? AiContext.Value(provider.Stored)
        : (1 + Math.Min(1, _ai.WeeksToCome)) * Math.Max(AiContext.Value(provider.Stored), WeeklyValue(provider));

    /// <summary>
    /// The days of a mine's output its capture is worth: <see cref="AiWeights.MineDays"/>, or the days of income a tournament has left before
    /// its battle (ADR-366), so a mine taken in its last days is worth little against the army.
    /// </summary>
    private int IncomeDays => Math.Min(_weights.MineDays, _ai.IncomeDays);

    /// <summary>A provider's average week, without rolling.</summary>
    private double WeeklyValue(ResourceProvider provider) => provider.Rule switch
    {
        ProviderRule.WaterWheel => _state.Date.AbsoluteWeek == 1 ? ResourceProviderRules.WaterWheelFirstWeek : ResourceProviderRules.WaterWheelGold,
        ProviderRule.Warehouse when provider.Definition.Resource == ResourceType.Gold => provider.Definition.Amount,
        ProviderRule.Warehouse => (AiContext.GoldValue(provider.Definition.Resource!.Value, provider.Definition.Amount) + ResourceProviderRules.WarehouseGold) / 2,
        ProviderRule.Windmill => 4.5 * ((2 * AiContext.GoldValue(ResourceType.Ore, 1)) + (3 * AiContext.GoldValue(ResourceType.Crystal, 1))) / 5,
        _ => (ResourceProviderRules.GardenGold + AiContext.GoldValue(ResourceType.Crystal, ResourceProviderRules.GardenMagic)) / 2,
    };

    /// <summary>An artifact to pick up, in gold: <see cref="AiWeights.ArtifactValue"/> and its score for the hero.</summary>
    private double ArtifactWorth(Hero hero, ArtifactDefinition artifact) => _weights.ArtifactValue + (_weights.ArtifactScoreValue * FindScore(hero, artifact));

    /// <summary>What training is worth to the hero now (0: not worth the trip, or the player cannot pay with gold to spare).</summary>
    private double TrainingValue(Hero hero, TrainingRule rule)
    {
        var gold = _state.GetPlayer(hero.Owner).Resources.Gold;
        return rule switch
        {
            TrainingRule.LearningStone => _weights.LearningStoneValue,
            TrainingRule.Arena or TrainingRule.ColosseumOfTheMagi => _weights.ArenaValue,
            TrainingRule.LibraryOfEnlightenment => hero.Level >= TrainingRules.LibraryLevel ? _weights.LibraryValue : 0,
            TrainingRule.Gazebo => gold >= TrainingRules.GazeboGold + _weights.TrainingCushion ? _weights.GazeboValue : 0,
            TrainingRule.DreamTeacher => _weights.DreamTeacherValue,
            TrainingRule.TrainingGrounds or TrainingRule.MarlettoTower or TrainingRule.StarAxis or TrainingRule.GardenOfRevelation => _weights.StatPointValue,
            _ => gold >= TrainingRules.TreeGold + _weights.TrainingCushion ? _weights.TreeValue : 0,
        };
    }

    /// <summary>
    /// What going to an own town is worth to the hero (0: nothing to do there): defending it when an enemy can reach it, the garrison alone cannot
    /// hold it, nobody of ours is in it and the hero can; else picking up the troops waiting there when they are worth the trip.
    /// </summary>
    public double TownNeed(Hero hero, Town own)
    {
        var power = _ai.ArmyPower(hero.Army);
        var danger = _threats.Danger(hero.Owner, own.VisitPosition);
        if (danger > 0 && !_threats.Holds(_ai.ArmyPower(own.Garrison), danger) && TownRules.VisitingHero(_state, own) is null
            && _threats.Holds(power + _ai.ArmyPower(own.Garrison), danger))
        {
            return _weights.DefendTownValue + (own.Dwellings.Count * _weights.TownDwellingValue);
        }

        // Creatures in the dwellings count only as far as the gold buys them, or they would call the hero home every day (ADR-114).
        var resources = _state.GetPlayer(hero.Owner).Resources;
        var waiting = _ai.ArmyPower(own.Garrison) + own.Available.Sum(a => _state.Creatures.Get(a.Key) is var line
            ? (long)TownRules.MaxAffordable(resources, TownRules.CreatureCost(_state, own, line), a.Value) * line.FightValue
            : 0);
        return waiting * 100 > power * _weights.TroopsTripPercent ? _weights.TroopsTripShare * Math.Min(waiting, Math.Max(power, _weights.TroopsTripFloor)) : 0;
    }

    /// <summary>The own town a town gate should take the hero to: the one it needs most whose entrance is free; null when none is worth it.</summary>
    public (Town Town, double Need)? GateTown(Hero hero) =>
        _state.ObjectsOf<Town>()
            .Where(t => t.Owner == hero.Owner && t.VisitPosition != hero.Position && _state.HeroAt(t.VisitPosition) is null)
            .Select(t => (Town: t, Need: TownNeed(hero, t)))
            .Where(t => t.Need > 0)
            .OrderByDescending(t => t.Need).ThenBy(t => t.Town.Id.Value)
            .Select(t => ((Town, double)?)t)
            .FirstOrDefault();

    /// <summary>The stacks a hill fort would upgrade for the hero, strongest first, while the spare resources last (ADR-068).</summary>
    public List<(int Slot, CreatureStack Stack, ResourceSet Cost, long Gain)> HillFortUpgrades(Hero hero)
    {
        var spare = _ai.Spare(hero.Owner);
        var upgrades = new List<(int, CreatureStack, ResourceSet, long)>();
        foreach (var (slot, stack) in hero.Army.Stacks.OrderByDescending(s => _ai.Power(s.Stack)).ThenBy(s => s.Slot))
        {
            if (HillFortRules.UpgradeOf(_state.Creatures, stack.Creature) is not { } upgraded)
            {
                continue;
            }

            var cost = HillFortRules.Cost(_state.Creatures, stack);
            if (spare.CanAfford(cost))
            {
                spare -= cost;
                // Worth what the upgrade costs in a town: the army power sum barely sees what an upgrade adds.
                upgrades.Add((slot, stack, cost, (long)AiContext.Value((upgraded.Cost - _state.Creatures.Get(stack.Creature).Cost) * stack.Count)));
            }
        }

        return upgrades;
    }

    /// <summary>What a visit to a hill fort is worth now: the town price of the upgrades the hero would buy.</summary>
    private long HillFortGain(Hero hero) => HillFortUpgrades(hero).Sum(u => u.Gain);

    /// <summary>The war machines the hero lacks and would buy at a factory, as in a town (ADR-056), with the gold cushion kept.</summary>
    public List<WarMachineSlot> FactoryWants(Hero hero)
    {
        var wanted = new List<WarMachineSlot>();
        if (WarMachines.FieldsOffensive(hero.SkillLevelOf(BuiltInSkills.Ballistics)))
        {
            wanted.Add(WarMachineSlot.Offensive);
        }

        wanted.Add(WarMachineSlot.Tent);
        if (hero.Army.Stacks.Any(s => _state.Creatures.Get(s.Stack.Creature).Shots > 0))
        {
            wanted.Add(WarMachineSlot.Cart);
        }

        var gold = _state.GetPlayer(hero.Owner).Resources.Gold;
        var bought = new List<WarMachineSlot>();
        foreach (var slot in wanted.Where(s => !hero.WarMachines.Contains(s)))
        {
            if (gold - WarMachines.Cost(slot).Gold >= _weights.WarMachineCushion)
            {
                gold -= WarMachines.Cost(slot).Gold;
                bought.Add(slot);
            }
        }

        return bought;
    }

    /// <summary>
    /// The lessons the hero would take at a University or War Academy (ADR-139): its open lessons while the spare resources last, skills it already
    /// learns first, a new group only while it has a free group slot.
    /// </summary>
    public List<Lesson> LessonsToTake(Hero hero, SkillSchool school)
    {
        var spare = _ai.Spare(hero.Owner);
        var groups = hero.Skills.Groups.Count();
        var taken = new List<Lesson>();
        foreach (var lesson in SkillSchoolRules.LessonsOf(school, hero.Id).Where(l => SkillSchoolRules.StateOf(hero, l) == LessonState.Open).OrderBy(l => l.NewGroup))
        {
            if (!spare.CanAfford(SkillSchoolRules.Price) || (lesson.NewGroup && groups >= HeroSkills.MaxGroups))
            {
                continue;
            }

            groups += lesson.NewGroup ? 1 : 0;
            spare -= SkillSchoolRules.Price;
            taken.Add(lesson);
        }

        return taken;
    }

    /// <summary>
    /// What a visit to a University or War Academy is worth: the lessons it would take; before the first visit (the lessons are drawn then) a
    /// guess of one lesson when the player can pay for one.
    /// </summary>
    private double SchoolValue(Hero hero, SkillSchool school) =>
        school.Lessons.ContainsKey(hero.Id) ? _weights.LessonValue * LessonsToTake(hero, school).Count
        : _ai.Spare(hero.Owner).CanAfford(SkillSchoolRules.Price) ? _weights.LessonValue : 0;

    /// <summary>Where the Grail lies when the player's puzzle is whole and nobody has dug it up yet (ADR-140), else null.</summary>
    public MapPosition? GrailSpot(PlayerId player) =>
        GrailRules.SiteOf(_state, player) is not { IsFound: false } ? null : GrailRules.Puzzle(_state, player)?.Grail;

    /// <summary>
    /// What a Pandora's Box is worth to the hero, by the AI's values (ADR-100): resources at their gold value, experience 1:1, a primary stat as a
    /// training site's (<see cref="AiWeights.StatPointValue"/>), morale and luck <see cref="AiWeights.MoraleLuckPointValue"/> a point, a skill
    /// <see cref="AiWeights.SkillLevelValue"/> a level gained, artifacts as pickups (only while the backpack has room) and creatures at
    /// <see cref="AiWeights.BoxCreatureShare"/> of their value where they fit. Mana counts for nothing until there are spells.
    /// </summary>
    public double BoxValue(Hero hero, BoxContents contents)
    {
        var stats = Enum.GetValues<PrimaryStat>().Sum(contents.Stat);
        var skills = contents.Skills.Where(s => hero.Skills.CanRaise(s.Key)).Sum(s => Math.Max(0, s.Value - hero.Skills.Level(s.Key)));
        var artifacts = hero.Artifacts.BackpackFull ? 0 : contents.Artifacts.Sum(a => _state.Artifacts.TryGet(a, out var found) ? ArtifactWorth(hero, found) : 0);
        var creatures = contents.Creatures.Where(s => hero.Army.CanAccept(s.Creature)).Sum(s => _weights.BoxCreatureShare * s.Count * _state.Creatures.Get(s.Creature).FightValue);
        return AiContext.Value(contents.Resources) + contents.Experience + (_weights.StatPointValue * stats) + (_weights.MoraleLuckPointValue * (contents.Morale + contents.Luck))
            + (_weights.SkillLevelValue * skills) + artifacts + creatures;
    }

    /// <summary>A buff is worth a short detour at most; the Magic Well nothing until there are spells.</summary>
    private double BuffValue(BuffRule rule) => rule switch
    {
        BuffRule.Stables => _weights.StablesValue,
        BuffRule.FountainOfYouth or BuffRule.MineralSpring or BuffRule.RallyFlag => _weights.StrongBuffValue,
        BuffRule.FaerieRing or BuffRule.Temple or BuffRule.CloverField or BuffRule.Rainbow => _weights.BuffSiteValue,
        _ => 0,
    };

    /// <summary>
    /// A loot site's average worth by the AI's values (<see cref="AiWeights.MinorArtifactValue"/>, <see cref="AiWeights.MajorArtifactValue"/>, the
    /// tomb's morale as a cost); the chances and average amounts are the loot rules' (<see cref="LootSite"/>).
    /// </summary>
    private double LootValue(LootRule rule)
    {
        var resource = ResourceProviderRules.NonGold.Average(r => AiContext.GoldValue(r, 1));
        return rule switch
        {
            LootRule.Campfire => 500 + (5 * resource),
            LootRule.SupplyCrates => 10 * resource,
            LootRule.TravelersWagon => (0.3 * _weights.MinorArtifactValue) + (0.6 * 3.5 * resource),
            LootRule.Corpse => 0.2 * _weights.MinorArtifactValue,
            LootRule.LeanTo => 3.5 * resource,
            LootRule.MagesChest => (0.9 * _weights.MinorArtifactValue) + (0.05 * _weights.MajorArtifactValue) + (0.3 * 750),
            _ => _weights.TombArtifactValue - _weights.TombMoraleCost,
        };
    }

    /// <summary>
    /// The target tile of the best move, or null when there is nothing worth doing. In a tournament the main hero goes no farther from its home
    /// town than it can walk back by the last day (<see cref="Homecoming"/>), and heads straight home when it is farther.
    /// </summary>
    public MapPosition? ChooseTarget(Hero hero, HashSet<MapPosition> failed)
    {
        var home = Homecoming(hero);
        bool Leashed(MapPosition position) => home is not { } h || BackCost(hero, h.Town, position) is { } back && back <= h.Leash;
        if (home is { } far && !Leashed(hero.Position))
        {
            return failed.Contains(far.Town.VisitPosition) ? null : far.Town.VisitPosition;
        }

        // Stay out of reach of enemy heroes too strong for the hero (with the garrison, at an own town).
        var candidates = Targets(hero)
            .Where(t => !(_ai.Preparing && t.Later) && !failed.Contains(t.Position) && !_ai.Claimed.Contains(t.Position) && t.Position != hero.Position)
            .Where(t => Leashed(t.Position))
            .Where(t => _threats.Holds(_threats.DefenceAt(hero, t.Position), _threats.Danger(hero.Owner, t.Position, except: t.Position)));

        MapPosition? best = null;
        var bestScore = 0.0;
        var checkedCount = 0;
        var fights = 0;
        foreach (var candidate in Ranked(hero, candidates))
        {
            if (checkedCount >= _weights.CandidatesChecked || fights >= _weights.FightsChecked)
            {
                break;
            }

            // Fights are played out before going: the army power sum does not see shooters, speed and defence.
            if (candidate.Opponent is { } opponent)
            {
                fights++;
                if (!_ai.Estimator.Fight(hero, opponent, candidate.OpponentAttack, candidate.OpponentDefense, candidate.Siege).IsSafe(_ai.Careful ? Math.Min(candidate.MaxLoss, _weights.ArenaLoss) : candidate.MaxLoss))
                {
                    continue;
                }
            }

            checkedCount++;
            if (WalkCost(hero, candidate.Position) is not { } cost)
            {
                continue;
            }

            var score = candidate.Value / (0.5 + Days(hero, cost));
            if (score > bestScore)
            {
                (best, bestScore) = (candidate.Position, score);
            }
        }

        // Unexplored ground is worth a trip of its own (it hides what the targets are made of), not only when nothing else is left.
        if (Explore(hero, failed) is { } explore && Leashed(explore.Position) && ExploreWorth(hero) / (0.5 + Days(hero, explore.Cost)) > bestScore)
        {
            return explore.Position;
        }

        return best;
    }

    /// <summary>
    /// The targets in the order <see cref="ChooseTarget"/> tries them: the most value for the distance first, then by level, row and column, then
    /// as listed. Only as many as it can try (each one tried counts towards <see cref="AiWeights.CandidatesChecked"/> or
    /// <see cref="AiWeights.FightsChecked"/>), picked from the rest without sorting them all.
    /// </summary>
    private List<Target> Ranked(Hero hero, IEnumerable<Target> targets)
    {
        var limit = (int)Math.Min(int.MaxValue, (long)Math.Max(0, _weights.CandidatesChecked) + Math.Max(0, _weights.FightsChecked));
        var all = new List<RankedTarget>();
        foreach (var target in targets)
        {
            all.Add(new(target, target.Value / (1 + (_weights.DistancePenalty * Distance(hero.Position, target.Position))), all.Count));
        }

        if (all.Count > limit)
        {
            // The best ones kept in a heap whose top is the worst of them.
            var kept = new PriorityQueue<RankedTarget, RankedTarget>(limit + 1, RankedTarget.Worst);
            foreach (var item in all)
            {
                if (kept.Count < limit)
                {
                    kept.Enqueue(item, item);
                }
                else if (limit > 0 && RankedTarget.Best.Compare(item, kept.Peek()) < 0)
                {
                    kept.EnqueueDequeue(item, item);
                }
            }

            all = [.. kept.UnorderedItems.Select(e => e.Element)];
        }

        all.Sort(RankedTarget.Best);
        return [.. all.Select(e => e.Target)];
    }

    /// <summary>A target with its score for the distance and its place in the list, the last tie-break.</summary>
    private readonly record struct RankedTarget(Target Target, double Score, int Index)
    {
        /// <summary>The order targets are tried in: the highest score, then level, row and column, then the list's order.</summary>
        public static readonly Comparer<RankedTarget> Best = Comparer<RankedTarget>.Create(static (a, b) =>
        {
            var c = b.Score.CompareTo(a.Score);
            c = c != 0 ? c : a.Target.Position.Level.CompareTo(b.Target.Position.Level);
            c = c != 0 ? c : a.Target.Position.Y.CompareTo(b.Target.Position.Y);
            c = c != 0 ? c : a.Target.Position.X.CompareTo(b.Target.Position.X);
            return c != 0 ? c : a.Index.CompareTo(b.Index);
        });

        /// <summary>The reverse, for a heap whose top is the worst.</summary>
        public static readonly Comparer<RankedTarget> Worst = Comparer<RankedTarget>.Create(static (a, b) => Best.Compare(b, a));
    }

    /// <summary>
    /// In a tournament's building days before the last (ADR-366): the main hero's home town (<see cref="HomeTown"/>), where it takes the army on
    /// the last day, and the most route cost from it the hero may end today at: <see cref="AiWeights.LeashShare"/> of what the days before the
    /// last can walk back. Null on any other day or map, for another hero, or with no own town to walk to.
    /// </summary>
    public (Town Town, int Leash)? Homecoming(Hero hero) =>
        _ai.DaysLeft is { } left && left >= 2 && hero.Id == _ai.Main && HomeTown(hero) is { } town
            ? (town, (int)((left - 1) * hero.MaxMovementPoints * _weights.LeashShare))
            : null;

    /// <summary>The own town the hero gathers its army in: the one with the most dwellings it can walk to (or stands at), the nearest first; null when none.</summary>
    public Town? HomeTown(Hero hero) =>
        _state.ObjectsOf<Town>().Where(t => t.Owner == hero.Owner)
            .Select(t => (Town: t, Cost: t.VisitPosition == hero.Position ? 0 : WalkCost(hero, t.VisitPosition)))
            .Where(t => t.Cost is not null)
            .OrderByDescending(t => t.Town.Dwellings.Count).ThenBy(t => t.Cost).ThenBy(t => t.Town.Id.Value)
            .Select(t => t.Town).FirstOrDefault();

    /// <summary>The route cost from <paramref name="from"/> back to <paramref name="home"/>: the hero's own route from where it stands, else the route out from the town (near enough).</summary>
    private int? BackCost(Hero hero, Town home, MapPosition from)
    {
        if (from == home.VisitPosition)
        {
            return 0;
        }

        if (from == hero.Position)
        {
            return WalkCost(hero, home.VisitPosition);
        }

        var key = (hero.Id, _session.ChangeStamp, home.VisitPosition);
        if (_homeCosts is null || _homeCostsFor != key)
        {
            _homeCosts = Paths.CostsFrom(hero.Id, home.VisitPosition, reuse: _homeCosts);
            _homeCostsFor = key;
        }

        return _homeCosts.CostTo(from);
    }

    /// <summary>A guard or garrison next to unexplored ground is also worth the exploring it opens (passage guards stand between zones).</summary>
    public double OpensTheWay(PlayerId owner, MapPosition position)
    {
        for (var dy = -_weights.WayRadius; dy <= _weights.WayRadius; dy++)
        {
            for (var dx = -_weights.WayRadius; dx <= _weights.WayRadius; dx++)
            {
                var near = new MapPosition(position.X + dx, position.Y + dy, position.Level);
                if (_ai.Unknown(owner, near))
                {
                    return _weights.ExploreValue;
                }
            }
        }

        return 0;
    }

    private static double Days(Hero hero, int cost) => cost / (double)Math.Max(1, hero.MaxMovementPoints);

    /// <summary>
    /// What exploring is worth to the hero now: <see cref="AiWeights.ExploreValue"/>, more for the main hero while no enemy town is known; not in
    /// a tournament, whose enemy is out of reach until the battle (ADR-366).
    /// </summary>
    private double ExploreWorth(Hero hero) =>
        _weights.ExploreValue + (hero.Id == _ai.Main && !_ai.Preparing && !_state.Rules.Tournament && !_state.ObjectsOf<Town>().Any(t => t.Owner is { } o && _state.AreEnemies(hero.Owner, o) && _state.Fog.IsExplored(hero.Owner, t.VisitPosition))
            ? _weights.HuntShare * _ai.ArmyPower(hero.Army) : 0);

    /// <summary>The hero's best candidate targets and the exploring tile as text (<see cref="AdventureAi.Explain"/>).</summary>
    public IReadOnlyList<string> Explain(HeroId id, int count)
    {
        var hero = _state.GetHero(id);
        var lines = new List<string> { $"{hero.Name} at {hero.Position}, power {_ai.ArmyPower(hero.Army)}, movement {hero.MovementPoints}/{hero.MaxMovementPoints}, main {hero.Id == _ai.Main}, defending {_threats.Defending(hero)}" };
        foreach (var t in Targets(hero)
                     .OrderByDescending(t => t.Value / (1 + (_weights.DistancePenalty * Distance(hero.Position, t.Position))))
                     .Take(count))
        {
            var what = _state.ObjectCellAt(t.Position)?.Object.Definition.Id ?? (_state.HeroAt(t.Position) is { } h ? $"hero {h.Name}" : "guarded tile");
            var danger = _threats.Danger(hero.Owner, t.Position, except: t.Position);
            var safe = t.Opponent is not { } opponent ? "no fight"
                : _ai.Estimator.Fight(hero, opponent, t.OpponentAttack, t.OpponentDefense, t.Siege).IsSafe(t.MaxLoss) ? $"safe vs {_ai.ArmyPower(opponent)}" : $"UNSAFE vs {_ai.ArmyPower(opponent)}";
            var path = WalkCost(hero, t.Position) is { } cost ? $"path {cost}" : "NO PATH";
            lines.Add($"  {t.Position} {what}: value {t.Value:0}, {safe}, {path}{(_threats.Holds(_threats.DefenceAt(hero, t.Position), danger) ? string.Empty : $", danger {danger}")}");
        }

        lines.Add($"  explore: {(Explore(hero, []) is { } e ? $"{e.Position} cost {e.Cost}" : "nothing")}");
        if (_ai.DaysLeft is { } left && HomeTown(hero) is { } home)
        {
            lines.Add($"  home: {home.VisitPosition}, back {BackCost(hero, home, hero.Position) ?? -1}, {left} days left");
        }

        return lines;
    }

    private int Distance(MapPosition a, MapPosition b) =>
        a.Level != b.Level ? _weights.LevelDistance + Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y)) : Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));

    /// <summary>A place worth going to. <see cref="Opponent"/> is who has to be beaten there, if anyone; <see cref="Siege"/> the walls it holds (ADR-106).</summary>
    private readonly record struct Target(
        MapPosition Position, double Value, Army? Opponent = null, int OpponentAttack = 0, int OpponentDefense = 0, double MaxLoss = 0.5,
        SiegeSpec? Siege = null, bool Later = false);

    /// <summary>The neutral guards of a tile as one army, or null.</summary>
    private Army? GuardArmy(MapPosition position, bool pickup = false)
    {
        var stacks = Guards(position, pickup).Take(Army.SlotCount).ToArray();
        return stacks.Length == 0 ? null : Army.Of(stacks);
    }

    /// <summary>
    /// The objects of the kinds <see cref="ListTargets"/> values, lowest id first (scenery and the other kinds it passes over are left out):
    /// worked out again only when an object is added or removed.
    /// </summary>
    private List<MapObject> Valued()
    {
        var objects = (IReadOnlyList<MapObject>)_state.ObjectsOf<MapObject>();
        if (!ReferenceEquals(objects, _valuedFrom))
        {
            _valued = [.. _state.Objects.Where(IsValued).OrderBy(o => o.Id.Value)];
            _valuedFrom = objects;
        }

        return _valued;
    }

    /// <summary>Whether <see cref="ListTargets"/> has a case for the object's kind: the kinds of its switch, kept the same.</summary>
    private static bool IsValued(MapObject mapObject) => mapObject is ResourcePile or ArtifactPickup or ResourceProvider or CreatureBank
        or PandorasBox or QuestSite or Prison or Observatory or TrainingSite or BuffSite or LootSite or TreasureChest or Deposit or Shrine
        or KeymasterTent or MapGarrison or Mine or MonsterGuard or CreatureDwelling or Town or TownGate or HillFort or WarMachineFactory
        or SkillSchool or Obelisk;

    /// <summary>Everything the hero knows about that is worth going to, with a value in gold, counted (<see cref="WorkCounters"/>). Fights are checked later.</summary>
    private IEnumerable<Target> Targets(Hero hero)
    {
        WorkCounters.TargetList();
        var trace = AiTargetTrace.Sink;
        trace?.Invoke(string.Create(CultureInfo.InvariantCulture,
            $"day {_state.Date.AbsoluteDay} {_state.CurrentPlayer.Id} hero {hero.Id} at {hero.Position} movement {hero.MovementPoints}/{hero.MaxMovementPoints} power {_ai.ArmyPower(hero.Army)}"));
        foreach (var target in ListTargets(hero))
        {
            WorkCounters.Target();
            trace?.Invoke(Traced(target));
            yield return target;
        }
    }

    /// <summary>A target as a line of <see cref="AiTargetTrace"/>: the values exact (round-trip), so two traces compare equal only when the lists are.</summary>
    private string Traced(Target t)
    {
        var what = _state.ObjectCellAt(t.Position)?.Object is { } o ? $"{o.Kind} #{o.Id.Value}" : _state.HeroAt(t.Position) is { } h ? $"hero {h.Id}" : "tile";
        var opponent = t.Opponent is { } army ? string.Join(",", army.Stacks.Select(s => $"{s.Stack.Count}x{s.Stack.Creature}")) : "-";
        return string.Create(CultureInfo.InvariantCulture,
            $"  {t.Position} {what} value {t.Value:R} vs {opponent} a{t.OpponentAttack} d{t.OpponentDefense} loss {t.MaxLoss:R} siege {t.Siege?.ToString() ?? "-"}{(t.Later ? " later" : string.Empty)}");
    }

    private IEnumerable<Target> ListTargets(Hero hero)
    {
        var owner = hero.Owner;
        var power = _ai.ArmyPower(hero.Army);

        // Loose pre-filter on the power sum; the real check is the simulated fight.
        bool Plausible(long enemy) => enemy == 0 || (!hero.Army.IsEmpty && power * 100 >= enemy * _weights.PlausiblePercent);

        // What depends on the hero alone, worked out at the first object that asks.
        (bool Known, (Town Town, double Need)? Town) gateTown = default;
        long? hillFortGain = null;
        int? factoryWants = null;

        foreach (var mapObject in Valued())
        {
            var visit = mapObject.VisitPosition;
            if (!_state.Fog.IsExplored(owner, visit))
            {
                continue;
            }

            switch (mapObject)
            {
                case ResourcePile pile when Plausible(GuardPower(visit, pickup: true)):
                    yield return new(visit, AiContext.GoldValue(pile.Resource, pile.Amount ?? ResourcePile.AmountRange(pile.Resource).Min), GuardArmy(visit, pickup: true), MaxLoss: _weights.MonsterLoss);
                    break;
                case ArtifactPickup { Artifact: { } artifact } when !hero.Artifacts.BackpackFull && _state.Artifacts.TryGet(artifact, out var found) && Plausible(GuardPower(visit, pickup: true)):
                    yield return new(visit, ArtifactWorth(hero, found), GuardArmy(visit, pickup: true), MaxLoss: _weights.MonsterLoss);
                    break;
                case ResourceProvider provider when (provider.Owner != hero.Owner || !provider.Stored.IsEmpty) && Plausible(GuardPower(visit)) && visit != hero.Position:
                    yield return new(visit, ProviderValue(hero, provider), GuardArmy(visit), MaxLoss: _weights.MonsterLoss, Later: provider.Stored.IsEmpty);
                    break;
                case CreatureBank { IsGuarded: true } bank when visit != hero.Position && !hero.Army.IsEmpty:
                    // Worth its reward; the simulated fight later decides whether the hero can take it (the guard stays whole if it fails).
                    var bankGuard = _ai.Seen(bank.Guard, visit, null);
                    if (Plausible(_ai.ArmyPower(bankGuard)))
                    {
                        yield return new(visit, AiContext.Value(bank.Reward) + (bank.RewardArtifact is null ? 0 : _weights.BankArtifactValue) + (_weights.BankArtifactValue * bank.MoreArtifacts.Count), bankGuard, MaxLoss: _weights.MonsterLoss);
                    }

                    break;
                case PandorasBox box when visit != hero.Position && (!box.IsGuarded || !hero.Army.IsEmpty) && BoxValue(hero, box.Contents) is > 0 and var boxWorth:
                    // Weighed by its contents against its own guard, else the monsters next to it; the simulated fight later decides.
                    var boxGuard = box.IsGuarded ? _ai.Seen(box.Guard, visit, null) : GuardArmy(visit);
                    if (Plausible(boxGuard is null ? 0 : _ai.ArmyPower(boxGuard)))
                    {
                        yield return new(visit, boxWorth, boxGuard, MaxLoss: _weights.MonsterLoss);
                    }

                    break;
                case QuestSite site when visit != hero.Position && QuestWorth(hero, site) is > 0 and var questWorth && Plausible(GuardPower(visit)):
                    // A Seer's Hut or Quest Guard whose stage the hero meets and which gives more than it takes (EVT-6); the others are obstacles.
                    yield return new(visit, questWorth, GuardArmy(visit), MaxLoss: _weights.MonsterLoss);
                    break;
                case Prison { Hero: not null } when !_state.HeroLimitReached(owner) && Plausible(GuardPower(visit)) && visit != hero.Position:
                    yield return new(visit, _weights.PrisonValue, GuardArmy(visit), MaxLoss: _weights.MonsterLoss, Later: true); // a hero without an army
                    break;
                case Observatory observatory when !observatory.Visits.Heroes.Any(h => _state.MapHero(h)?.Owner == owner)
                                                  && Plausible(GuardPower(visit)) && visit != hero.Position:
                    yield return new(visit, _weights.ObservatoryValue, GuardArmy(visit), MaxLoss: _weights.MonsterLoss, Later: true);
                    break;
                case TrainingSite training when training.CanCollect(hero.Id, _state.Date) && TrainingValue(hero, training.Rule) is > 0 and var trainingWorth
                                                 && Plausible(GuardPower(visit)) && visit != hero.Position:
                    yield return new(visit, trainingWorth, GuardArmy(visit), MaxLoss: _weights.MonsterLoss);
                    break;
                case BuffSite buff when buff.CanCollect(hero.Id, _state.Date) && BuffValue(buff.Rule) is > 0 and var buffWorth
                                        && Plausible(GuardPower(visit)) && visit != hero.Position:
                    yield return new(visit, buffWorth, GuardArmy(visit), MaxLoss: _weights.MonsterLoss);
                    break;
                case LootSite site when site.CanCollect(hero.Id, _state.Date) && Plausible(GuardPower(visit, pickup: site.Vanishes)) && visit != hero.Position:
                    yield return new(visit, LootValue(site.Rule), GuardArmy(visit, pickup: site.Vanishes), MaxLoss: _weights.MonsterLoss);
                    break;
                case TreasureChest when Plausible(GuardPower(visit, pickup: true)):
                    yield return new(visit, _weights.ChestValue, GuardArmy(visit, pickup: true), MaxLoss: _weights.MonsterLoss);
                    break;
                case Deposit deposit when _ai.Spare(owner).CanAfford(deposit.Price) && Plausible(GuardPower(visit)) && visit != hero.Position:
                    var mineYield = _state.ObjectCatalog.Get(deposit.Definition.Becomes!);
                    yield return new(visit, (IncomeDays * mineYield.DailyYield * AiContext.GoldValue(mineYield.Resource!.Value, 1)) - (_weights.DepositPriceShare * AiContext.Value(deposit.Price)), GuardArmy(visit), MaxLoss: _weights.MonsterLoss, Later: true);
                    break;
                case Shrine { Spell: { } taught } shrine when !hero.Spells.ContainsKey(taught) && _state.Spells.TryGet(taught, out var shrineSpell)
                                                          && Magic.MagicRules.CanLearn(hero, shrineSpell) && Plausible(GuardPower(visit)) && visit != hero.Position:
                    // A spell it can learn (ADR-120): worth more the higher its level.
                    yield return new(visit, _weights.ShrineLevelValue * shrine.SpellLevel, GuardArmy(visit), MaxLoss: _weights.MonsterLoss);
                    break;
                case KeymasterTent tent when !_state.GetPlayer(owner).Keys.Contains(tent.Colour) && Plausible(GuardPower(visit)) && visit != hero.Position:
                    // The key opens the border posts of its colour (ADR-071): worth most once one is known to bar the way.
                    var barred = _state.ObjectsOf<BorderPost>().Any(b => b.Colour == tent.Colour && _state.Fog.IsExplored(owner, b.VisitPosition));
                    yield return new(visit, barred ? _weights.BarredKeyValue : _weights.KeyValue, GuardArmy(visit), MaxLoss: _weights.MonsterLoss, Later: !barred);
                    break;
                case MapGarrison mapGarrison when !_ai.OwnTeam(owner, mapGarrison.Owner) && visit != hero.Position
                                                  && _ai.Seen(mapGarrison.Troops.Stacks.Select(s => s.Stack), visit, mapGarrison.Owner) is var troops && Plausible(_ai.ArmyPower(troops)):
                    yield return new(visit, _weights.GarrisonValue + (_weights.GuardArmyShare * _ai.ArmyPower(troops)) + OpensTheWay(owner, visit), troops.IsEmpty ? null : troops, MaxLoss: _weights.MonsterLoss, Later: true);
                    break;
                case Mine mine when !_ai.OwnTeam(owner, mine.Owner):
                    var mineGuard = mine.Guard is { } g ? _ai.Seen([new CreatureStack(g.Creature, Math.Max(1, g.Count ?? 1))], visit, null)[0] : null;
                    if (mineGuard is null || Plausible(_ai.Power(mineGuard)))
                    {
                        yield return new(visit, IncomeDays * mine.DailyYield * AiContext.GoldValue(mine.Resource, 1), mineGuard is null ? null : Army.Of(mineGuard), Later: true);
                    }

                    break;
                case MonsterGuard monster when !hero.Army.IsEmpty:
                    var stack = _ai.SeenMonster(monster);
                    var monsterPower = _ai.Power(stack);
                    var joins = GuardService.JoinRatio(monster.Disposition) is { } ratio && power >= ratio * monsterPower && hero.Army.CanAccept(monster.Creature);
                    if (joins)
                    {
                        yield return new(visit, _weights.MonsterValue + (monsterPower * _weights.JoinShare));
                    }
                    else if (Plausible(monsterPower))
                    {
                        yield return new(visit, _weights.MonsterValue + (monsterPower * _weights.GuardArmyShare) + OpensTheWay(owner, visit), Army.Of(stack), MaxLoss: _weights.MonsterLoss);
                    }

                    break;
                case CreatureDwelling { Guard: { } dwellingGuard } guardedDwelling when visit != hero.Position:
                    // Beat the guard to flag it (ADR-068); worth the dwelling plus the experience.
                    var guardStack = _ai.Seen([new CreatureStack(dwellingGuard.Creature, Math.Max(1, dwellingGuard.Count ?? 1))], visit, null)[0]!;
                    if (Plausible(_ai.Power(guardStack) + GuardPower(visit)))
                    {
                        yield return new(visit, _weights.DwellingGuardValue + (_weights.GuardArmyShare * _ai.Power(guardStack)), Army.Of(guardStack), MaxLoss: _weights.MonsterLoss);
                    }

                    break;
                case CreatureDwelling dwelling when Plausible(GuardPower(visit)) && visit != hero.Position:
                    // Flag it (so caravans can hire there) and buy what waits, if the hero can pay and has room.
                    var dwelt = _state.Creatures.Get(dwelling.Creature);
                    var buyable = hero.Army.CanAccept(dwelt.Id)
                        ? TownRules.MaxAffordable(_state.GetPlayer(owner).Resources, dwelt.Cost, dwelling.Available ?? 0) : 0;
                    var worth = (_ai.OwnTeam(owner, dwelling.Owner) || _ai.Preparing || _ai.WeeksToCome == 0 ? 0 : _weights.DwellingValue) + (_weights.DwellingBuyShare * buyable * dwelt.FightValue);
                    if (worth > 0)
                    {
                        yield return new(visit, worth, GuardArmy(visit), MaxLoss: _weights.MonsterLoss);
                    }

                    break;
                // On an arena map's preparation day only neutral towns: an enemy's brings its heroes onto ours before the battle (ADR-160).
                // On an arena map's preparation day only neutral towns: an enemy's brings its heroes onto ours before the battle (ADR-160).
                case Town town when !_ai.OwnTeam(owner, town.Owner) && !(_ai.Preparing && town.Owner is not null):
                    var siege = SiegeRules.SpecOf(town);
                    var townWorth = _weights.TownValue + (town.Owner is null ? 0 : _weights.EnemyTownValue) + (town.Dwellings.Count * _weights.TownDwellingValue);
                    if (_state.HeroAt(visit) is { } gatekeeper)
                    {
                        // A hero on the entrance defends the town alone, behind its walls (ADR-106, ADR-112): that fight comes first, and is weighed
                        // with the town's worth; an unseen one is not known.
                        var keeper = _ai.Seen(gatekeeper);
                        if (_state.AreEnemies(owner, gatekeeper.Owner) && _state.CanSee(owner, gatekeeper) && Plausible(_ai.ArmyPower(keeper)))
                        {
                            yield return new(visit, townWorth + _weights.EnemyHeroValue + (_weights.HeroArmyShare * _ai.ArmyPower(keeper)), keeper, gatekeeper.Attack, gatekeeper.Defense,
                                _weights.FightLoss, Siege: gatekeeper.Owner == town.Owner ? siege : null);
                        }

                        break;
                    }

                    var defenders = AdventureIntel.Reckoned(AdventureIntel.ScoutTown(_state, town, owner).Garrison);
                    var garrison = _ai.ArmyPower(defenders);
                    if (Plausible(garrison))
                    {
                        yield return new(visit, townWorth + (_weights.TownGarrisonShare * garrison), defenders.IsEmpty ? null : defenders, MaxLoss: _weights.FightLoss, Siege: siege);
                    }

                    break;
                case Town own when own.Owner == owner && own.VisitPosition != hero.Position && GrailRules.Carries(_state, hero) && own.Level(BuiltInBuildings.Grail) == 0
                                   && TownRules.Buildings(_state, own).Contains(BuiltInBuildings.Grail):
                    // The Grail raises the town's Grail building (ADR-140).
                    yield return new(visit, _weights.GrailValue, Later: true);
                    break;
                case Town own when own.Owner == owner && own.VisitPosition != hero.Position && TownNeed(hero, own) is > 0 and var need:
                    yield return new(visit, need);
                    break;
                case TownGate when visit != hero.Position && (gateTown.Known ? gateTown.Town : (gateTown = (true, GateTown(hero))).Town) is { Need: var gateNeed }
                                   && Plausible(GuardPower(visit)):
                    // The gate is worth (a little less than) the town it leads to; going there through the gate costs no movement (ADR-068).
                    yield return new(visit, _weights.GateShare * gateNeed, GuardArmy(visit), MaxLoss: _weights.MonsterLoss, Later: true);
                    break;
                case HillFort when visit != hero.Position && (hillFortGain ??= HillFortGain(hero)) is > 0 and var gain && Plausible(GuardPower(visit)):
                    yield return new(visit, gain, GuardArmy(visit), MaxLoss: _weights.MonsterLoss);
                    break;
                case WarMachineFactory when visit != hero.Position && (factoryWants ??= FactoryWants(hero).Count) is > 0 and var machines && Plausible(GuardPower(visit)):
                    yield return new(visit, _weights.WarMachineValue * machines, GuardArmy(visit), MaxLoss: _weights.MonsterLoss);
                    break;
                case SkillSchool school when visit != hero.Position && SchoolValue(hero, school) is > 0 and var schoolWorth && Plausible(GuardPower(visit)):
                    yield return new(visit, schoolWorth, GuardArmy(visit), MaxLoss: _weights.MonsterLoss);
                    break;
                case Obelisk obelisk when GrailRules.SiteOf(_state, hero.Owner) is { Position: not null, IsFound: false } && visit != hero.Position
                                          && !obelisk.WasVisitedBy(owner) && Plausible(GuardPower(visit)):
                    yield return new(visit, _weights.ObeliskValue, GuardArmy(visit), MaxLoss: _weights.MonsterLoss, Later: true);
                    break;
            }
        }

        if (GrailSpot(owner) is { } grail && grail != hero.Position && !hero.Artifacts.BackpackFull && Plausible(GuardPower(grail)))
        {
            yield return new(grail, _weights.GrailValue, GuardArmy(grail), MaxLoss: _weights.MonsterLoss, Later: true);
        }

        // A secondary hero carrying a worthwhile army brings it to the main hero (the meeting opens the exchange).
        if (hero.Id != _ai.Main && _ai.Main is { } mainId && _state.MapHero(mainId) is { } main
            && main.Position.Level == hero.Position.Level && (power >= _weights.CarryThreshold || power * _weights.CarryMainParts >= _ai.ArmyPower(main.Army)) && !main.Army.IsEmpty)
        {
            yield return new(main.Position, _weights.CarryShare * power);
        }

        // Not on an arena map's preparation day: beating the enemy's heroes before the battle leaves nobody to fight it, a loss for both (ADR-160).
        foreach (var enemy in _state.Heroes.Where(_ => !_ai.Preparing).OrderBy(h => h.Id.Value))
        {
            if (!_state.AreEnemies(owner, enemy.Owner) || !_state.CanSee(owner, enemy) || !_state.Fog.IsExplored(owner, enemy.Position) || Sanctuary.Protects(_state, enemy.Position))
            {
                continue;
            }

            var seen = _ai.Seen(enemy);
            var theirs = _ai.ArmyPower(seen);
            if (!hero.Army.IsEmpty && power * 100 >= theirs * _weights.EnemyHeroPercent)
            {
                // One standing in its own town defends it behind the walls (ADR-106).
                var home = _state.ObjectCellAt(enemy.Position) is { Object: Town town, Cell: FootprintCell.Visit } && town.Owner == enemy.Owner ? SiegeRules.SpecOf(town) : null;
                yield return new(enemy.Position, _weights.EnemyHeroValue + (_weights.HeroArmyShare * theirs), seen, enemy.Attack, enemy.Defense, _weights.FightLoss, Siege: home);
            }
        }
    }

    /// <summary>
    /// The cheapest explored tile next to unexplored ground that the hero can walk to, and the route's cost. A flood over open ground (no
    /// objects, heroes or guarded tiles: those are targets with a fight check) finds the tiles really reachable, nearest first, so ground
    /// seen over a wall does not hide the hero's own frontier; the route finder prices the first few.
    /// </summary>
    private (MapPosition Position, int Cost)? Explore(Hero hero, HashSet<MapPosition> failed)
    {
        var map = _state.Map;
        var owner = hero.Owner;
        var power = _ai.ArmyPower(hero.Army);
        var (seen, queue, frontier) = (_exploreSeen, _exploreQueue, _exploreFrontier);
        seen.Clear();
        queue.Clear();
        frontier.Clear();
        seen.Add(hero.Position);
        queue.Enqueue(hero.Position);

        // The threat map works the enemies' reach out at its first question in a game moment and keeps it; it is asked here first where it
        // always was, so the reach is the same whichever tiles are asked after.
        var asked = false;
        while (queue.Count > 0 && frontier.Count < _weights.FrontierChecked)
        {
            var position = queue.Dequeue();
            foreach (var direction in DirectionExtensions.All)
            {
                var next = position.Step(direction);
                if (!map.Contains(next) || !seen.Add(next))
                {
                    continue;
                }

                if (Teleport(next) is { } entrance)
                {
                    // A gate or portal: an unexplored exit is a place to explore (walking in takes the hero there), an explored one goes on
                    // when the route may land and walk on there.
                    if (_state.TeleportDestination(entrance) is not { } exit)
                    {
                        continue;
                    }

                    if (!_state.Fog.IsExplored(owner, exit))
                    {
                        if (!failed.Contains(next) && !_ai.Claimed.Contains(next))
                        {
                            asked = true;
                            if (_threats.Holds(power, _threats.Danger(owner, next)))
                            {
                                frontier.Add(next);
                            }
                        }
                    }
                    else if (RouteRules.TeleportExit(_state, hero, entrance, RouteView.Owner) is not null
                        && RouteRules.After(_state, hero, exit, teleported: true).Onward == Onward.Walk && seen.Add(exit))
                    {
                        queue.Enqueue(exit);
                    }

                    continue;
                }

                if (!Open(next))
                {
                    continue;
                }

                queue.Enqueue(next);
                if (failed.Contains(next) || _ai.Claimed.Contains(next))
                {
                    continue;
                }

                if (!asked)
                {
                    _threats.Danger(owner, next);
                    asked = true;
                }

                // Next to unknown ground first, the cheap test; the danger only for such a tile.
                if (NextToUnknown(next) && _threats.Holds(power, _threats.Danger(owner, next)))
                {
                    frontier.Add(next);
                }
            }
        }

        (MapPosition Position, int Cost)? best = null;
        foreach (var position in frontier)
        {
            if (WalkCost(hero, position) is { } cost && (best is null || cost < best.Value.Cost))
            {
                best = (position, cost);
            }
        }

        return best;

        // Exploring walks only where a route walks on (RouteRules, as the hero's owner knows the map): never into a hero it knows of, an
        // object's entrance or guarded ground (those are targets with a fight check); a border post it has the key for, an own or allied
        // garrison, a Quest Gate whose quest the hero meets and what is harmless to walk over are passes (ADR-070, ADR-071, EVT-6).
        bool Open(MapPosition position) => RouteRules.WalksOver(_state, hero, position, RouteView.Owner);

        bool NextToUnknown(MapPosition position)
        {
            foreach (var direction in DirectionExtensions.All)
            {
                if (_ai.Unknown(owner, position.Step(direction)))
                {
                    return true;
                }
            }

            return false;
        }

        // A gate's entrance the hero may step onto, unguarded.
        MapObject? Teleport(MapPosition position) =>
            RouteRules.Passable(_state, hero, position, RouteView.Owner) && RouteRules.After(_state, hero, position, teleported: false) is (Onward.Teleport, { } gate)
                ? gate
                : null;
    }
}
