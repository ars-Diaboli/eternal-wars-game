using System.Globalization;
using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Artifacts;
using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Pathfinding;
using EternalWars.Core.Domain.Towns;

namespace EternalWars.Core.Domain.AI;

/// <summary>
/// The value of the places a hero could go to (ADR-059): everything its player has explored that is worth a visit, in gold, with who has to
/// be beaten there; the choice among them, weighed by the route's cost and a simulated fight; and the exploring tile when nothing beats
/// going into the unknown. It keeps one route cost map per hero and game moment, so each candidate's cost is a lookup; only the target
/// chosen is searched in full, by the move. The costs are those of <see cref="HeroMovementService.FindPath"/>. What an object is worth is its
/// kind's valuer's (<see cref="AiTargetValuers"/>), over the helpers a list shares (<see cref="TargetScan"/>).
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

    /// <summary>The army power of the guards a hero entering <paramref name="position"/> must beat (<see cref="Guards"/>).</summary>
    public long GuardPower(MapPosition position, bool pickup = false) => Guards(position, pickup).Sum(_ai.Power);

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

    /// <summary>An artifact to pick up, in gold: <see cref="AiWeights.ArtifactValue"/> and its score for the hero.</summary>
    public double ArtifactWorth(Hero hero, ArtifactDefinition artifact) => _weights.ArtifactValue + (_weights.ArtifactScoreValue * FindScore(hero, artifact));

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

        // The guard it would leave there is not waiting for it (ADR-475).
        var waiting = _ai.ArmyPower(own.Garrison) - _threats.GuardKept(hero, own.Garrison).Power + Buyable(hero.Owner, own);
        return waiting * 100 > power * _weights.TroopsTripPercent ? _weights.TroopsTripShare * Math.Min(waiting, Math.Max(power, _weights.TroopsTripFloor)) : 0;
    }

    /// <summary>
    /// The army power of the creatures waiting in the town's dwellings that the town would buy for a hero now: only as far as the gold buys them,
    /// or they would call the hero home every day (ADR-114), spent once over the lines, the highest tier first as the town buys, and not the gold
    /// the town keeps back for what it saves for (ADR-475).
    /// </summary>
    private long Buyable(PlayerId owner, Town town)
    {
        var budget = _state.GetPlayer(owner).Resources - new ResourceSet(Gold: _ai.TownReserves.GetValueOrDefault(town.Id));
        long power = 0;
        foreach (var (id, available) in town.Available.Where(a => a.Value > 0).OrderByDescending(a => _state.Creatures.Get(a.Key).Tier).ThenBy(a => a.Key.Value))
        {
            var line = _state.Creatures.Get(id);
            var cost = TownRules.CreatureCost(_state, town, line);
            var count = TownRules.MaxAffordable(budget, cost, available);
            budget -= cost * count;
            power += (long)count * line.FightValue;
        }

        return power;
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

        // Stay out of reach of enemy heroes too strong for the hero (with the garrison, at an own town); a player whose days to retake a town
        // are counting down does not, as it is lost anyway without one (ADR-475).
        var townless = _state.GetPlayer(hero.Owner).TownlessSince is not null;
        var candidates = Targets(hero)
            .Where(t => !(_ai.Preparing && t.Later) && !failed.Contains(t.Position) && !_ai.Claimed.Contains(t.Position) && t.Position != hero.Position)
            .Where(t => Leashed(t.Position))
            .Where(t => townless || _threats.Holds(_threats.DefenceAt(hero, t.Position), _threats.Danger(hero.Owner, t.Position, except: t.Position)));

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
    /// For a hero holding its town against an enemy (<see cref="ThreatMap.Defending"/>): an enemy hero on open ground it reaches today and
    /// surely beats (the fight played out), worth more than the town it guards, the most valuable first; null when there is none and it stays
    /// (ADR-475).
    /// </summary>
    public MapPosition? Sortie(Hero hero, HashSet<MapPosition> failed)
    {
        var guarded = _state.ObjectCellAt(hero.Position)?.Object is Town town
            ? _weights.DefendTownValue + (town.Dwellings.Count * _weights.TownDwellingValue)
            : 0;
        var fights = 0;
        foreach (var target in Targets(hero)
                     .Where(t => t.Opponent is not null && t.Value > guarded && !failed.Contains(t.Position) && !_ai.Claimed.Contains(t.Position)
                         && _state.HeroAt(t.Position) is { } enemy && _state.AreEnemies(hero.Owner, enemy.Owner) && _state.ObjectCellAt(t.Position) is null)
                     .OrderByDescending(t => t.Value).ThenBy(t => t.Position.Y).ThenBy(t => t.Position.X))
        {
            if (fights++ >= _weights.FightsChecked)
            {
                break;
            }

            if (WalkCost(hero, target.Position) is { } cost && cost <= hero.MovementPoints
                && _threats.Holds(_ai.ArmyPower(hero.Army), _threats.Danger(hero.Owner, target.Position, except: target.Position))
                && _ai.Estimator.Fight(hero, target.Opponent!, target.OpponentAttack, target.OpponentDefense, target.Siege)
                    .IsSafe(_ai.Careful ? Math.Min(target.MaxLoss, _weights.ArenaLoss) : target.MaxLoss))
            {
                return target.Position;
            }
        }

        return null;
    }

    /// <summary>
    /// The targets in the order <see cref="ChooseTarget"/> tries them: the most value for the distance first, then by level, row and column, then
    /// as listed. Only as many as it can try (each one tried counts towards <see cref="AiWeights.CandidatesChecked"/> or
    /// <see cref="AiWeights.FightsChecked"/>), picked from the rest without sorting them all.
    /// </summary>
    private List<AiTarget> Ranked(Hero hero, IEnumerable<AiTarget> targets)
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
    private readonly record struct RankedTarget(AiTarget Target, double Score, int Index)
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
                : _ai.Estimator.Fight(hero, opponent, t.OpponentAttack, t.OpponentDefense, t.Siege) is var fight && fight.IsSafe(t.MaxLoss)
                    ? $"safe vs {_ai.ArmyPower(opponent)}"
                    : $"UNSAFE vs {_ai.ArmyPower(opponent)} (won {fight.Wins}/{fight.Runs}, loss {fight.LossFraction:0.00}, max {t.MaxLoss:0.00})";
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

    /// <summary>The neutral guards of a tile as one army, or null.</summary>
    public Army? GuardArmy(MapPosition position, bool pickup = false)
    {
        var stacks = Guards(position, pickup).Take(Army.SlotCount).ToArray();
        return stacks.Length == 0 ? null : Army.Of(stacks);
    }

    /// <summary>
    /// The objects of the kinds with a target valuer (<see cref="AiTargetValuers"/>), lowest id first (scenery and the other kinds passed over
    /// are left out): worked out again only when an object is added or removed.
    /// </summary>
    private List<MapObject> Valued()
    {
        var objects = (IReadOnlyList<MapObject>)_state.ObjectsOf<MapObject>();
        if (!ReferenceEquals(objects, _valuedFrom))
        {
            _valued = [.. _state.Objects.Where(o => AiTargetValuers.For(o.Kind) is not null).OrderBy(o => o.Id.Value)];
            _valuedFrom = objects;
        }

        return _valued;
    }

    /// <summary>
    /// Everything the hero knows about that is worth going to, with a value in gold (<see cref="ListTargets"/>), counted (<see cref="WorkCounters"/>).
    /// Fights are checked later.
    /// </summary>
    private IEnumerable<AiTarget> Targets(Hero hero)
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
    private string Traced(AiTarget t)
    {
        var what = _state.ObjectCellAt(t.Position)?.Object is { } o ? $"{o.Kind} #{o.Id.Value}" : _state.HeroAt(t.Position) is { } h ? $"hero {h.Id}" : "tile";
        var opponent = t.Opponent is { } army ? string.Join(",", army.Stacks.Select(s => $"{s.Stack.Count}x{s.Stack.Creature}")) : "-";
        return string.Create(CultureInfo.InvariantCulture,
            $"  {t.Position} {what} value {t.Value:R} vs {opponent} a{t.OpponentAttack} d{t.OpponentDefense} loss {t.MaxLoss:R} siege {t.Siege?.ToString() ?? "-"}{(t.Later ? " later" : string.Empty)}");
    }

    /// <summary>
    /// The list itself: each explored object of a valued kind as its valuer sees it (<see cref="AiTargetValuers"/>), lowest id first; then the
    /// Grail's spot, the main hero for a secondary one carrying an army, and the enemy heroes within reach.
    /// </summary>
    private IEnumerable<AiTarget> ListTargets(Hero hero)
    {
        var scan = new TargetScan(this, _ai, hero);
        foreach (var mapObject in Valued())
        {
            var visit = mapObject.VisitPosition;
            if (_state.Fog.IsExplored(scan.Owner, visit) && AiTargetValuers.For(mapObject.Kind)!.Value(scan, mapObject, visit) is { } target)
            {
                yield return target;
            }
        }

        if (GrailTarget(scan) is { } grail)
        {
            yield return grail;
        }

        if (CarryTarget(scan) is { } carry)
        {
            yield return carry;
        }

        // Not on an arena map's preparation day: beating the enemy's heroes before the battle leaves nobody to fight it, a loss for both (ADR-160).
        foreach (var enemy in _state.Heroes.Where(_ => !_ai.Preparing).OrderBy(h => h.Id.Value))
        {
            if (EnemyHeroTarget(scan, enemy) is { } fight)
            {
                yield return fight;
            }
        }
    }

    /// <summary>The Grail's spot once the player's puzzle is whole (<see cref="GrailSpot"/>), while the backpack has room.</summary>
    private AiTarget? GrailTarget(TargetScan scan) =>
        GrailSpot(scan.Owner) is { } grail && scan.Away(grail) && !scan.Hero.Artifacts.BackpackFull && scan.GuardsPlausible(grail)
            ? scan.Guarded(grail, _weights.GrailValue, later: true)
            : null;

    /// <summary>A secondary hero carrying a worthwhile army brings it to the main hero (the meeting opens the exchange).</summary>
    private AiTarget? CarryTarget(TargetScan scan)
    {
        var (hero, power) = (scan.Hero, scan.Power);
        return hero.Id != _ai.Main && _ai.Main is { } mainId && _state.MapHero(mainId) is { } main
            && main.Position.Level == hero.Position.Level && (power >= _weights.CarryThreshold || power * _weights.CarryMainParts >= _ai.ArmyPower(main.Army)) && !main.Army.IsEmpty
                ? new AiTarget(main.Position, _weights.CarryShare * power)
                : null;
    }

    /// <summary>
    /// An enemy hero the player sees on explored ground outside a sanctuary, weak enough for the hero; one standing in its own town defends it
    /// behind the walls (ADR-106).
    /// </summary>
    private AiTarget? EnemyHeroTarget(TargetScan scan, Hero enemy)
    {
        var (hero, owner, power) = (scan.Hero, scan.Owner, scan.Power);
        if (!_state.AreEnemies(owner, enemy.Owner) || !_state.CanSee(owner, enemy) || !_state.Fog.IsExplored(owner, enemy.Position) || Sanctuary.Protects(_state, enemy.Position))
        {
            return null;
        }

        var seen = _ai.Seen(enemy);
        var theirs = _ai.ArmyPower(seen);
        if (hero.Army.IsEmpty || power * 100 < theirs * _weights.EnemyHeroPercent)
        {
            return null;
        }

        var home = _state.ObjectCellAt(enemy.Position) is { Object: Town town, Cell: FootprintCell.Visit } && town.Owner == enemy.Owner ? SiegeRules.SpecOf(town) : null;
        return new AiTarget(enemy.Position, _weights.EnemyHeroValue + (_weights.HeroArmyShare * theirs), seen, enemy.Attack, enemy.Defense, scan.HeroFightLoss(theirs), Siege: home);
    }

    /// <summary>
    /// The cheapest explored tile next to unexplored ground that the hero can walk to, and the route's cost. A flood over open ground (no
    /// objects, heroes or guarded tiles: those are targets with a fight check) finds the tiles really reachable, nearest first, so ground
    /// seen over a wall does not hide the hero's own frontier; the route finder prices the first few.
    /// </summary>
    private (MapPosition Position, int Cost)? Explore(Hero hero, HashSet<MapPosition> failed)
    {
        var started = WorkClock.Now();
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

        WorkCounters.Exploration(seen.Count, started);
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
