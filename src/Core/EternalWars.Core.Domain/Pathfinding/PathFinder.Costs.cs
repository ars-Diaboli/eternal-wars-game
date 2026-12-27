using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Objects;

namespace EternalWars.Core.Domain.Pathfinding;

public sealed partial class PathFinder
{
    /// <summary>
    /// The costs of the hero's cheapest routes from <paramref name="from"/> (default: where the hero stands) to every tile, for weighing many
    /// targets with one search: <see cref="CostMap.CostTo"/> gives what <see cref="FindPath"/> would give as the route's
    /// <see cref="HeroPath.TotalCost"/>, while the game does not change. <paramref name="reuse"/>: a map no longer needed, whose memory is taken
    /// over.
    /// </summary>
    public CostMap CostsFrom(HeroId heroId, MapPosition? from = null, bool respectFog = true, CostMap? reuse = null)
    {
        var map = reuse ?? new CostMap();
        map.Begin(this, state.GetHero(heroId), from ?? state.GetHero(heroId).Position, respectFog);
        return map;
    }

    /// <summary>
    /// <see cref="CostsFrom"/> for a hero that need not be on the map: the map analysis's scout (ADR-263). With
    /// <paramref name="passThrough"/>, a route goes on past what would end it in the game: a guarded tile and a monster (as if fought), a
    /// pickup or another visit (as if taken or done); the costs of the steps are the game's.
    /// </summary>
    public CostMap CostsFor(Hero hero, MapPosition from, bool respectFog, bool passThrough = false, CostMap? reuse = null)
    {
        ArgumentNullException.ThrowIfNull(hero);
        var map = reuse ?? new CostMap();
        map.Begin(this, hero, from, respectFog, passThrough);
        return map;
    }

    /// <summary>
    /// The costs of the hero's cheapest routes to <paramref name="target"/> from every tile, for weighing many starting points with one search
    /// (the AI's Dimension Door landings): <see cref="ReverseCostMap.CostFrom"/> gives what <see cref="FindPath"/> with that <c>from</c> would
    /// give as the route's <see cref="HeroPath.TotalCost"/>, while the game does not change.
    /// </summary>
    public ReverseCostMap CostsTo(HeroId heroId, MapPosition target, bool respectFog = true, ReverseCostMap? reuse = null)
    {
        var map = reuse ?? new ReverseCostMap();
        map.Begin(this, state.GetHero(heroId), target, respectFog);
        return map;
    }

    /// <summary>
    /// The tiles <paramref name="hero"/> can reach in a day from where it stands, with <paramref name="budget"/> movement points: those a route
    /// steps onto while it has some movement left (a step needs some, as a day of <see cref="FindPath"/>'s routes; a gate's jump is free), under
    /// the one rule (<see cref="RouteRules"/>) in <paramref name="view"/>. Besides the tiles the route stands on, the ones it strikes at: a monster
    /// it attacks from a tile the monster guards (a route's end), and a hero it bumps into, whoever's (the question is whether it could attack a
    /// hero standing there, so an ally's hero counts as one of the asker's would); not a barring quest object (the bump does not move the hero
    /// and no hero can stand there). The AI's threat map (an enemy hero's next day, ADR-184). <paramref name="reuse"/>: a map no longer needed.
    /// </summary>
    internal HashSet<MapPosition> DayReach(Hero hero, int budget, RouteView view, CostMap? reuse = null, HashSet<MapPosition>? result = null)
    {
        ArgumentNullException.ThrowIfNull(hero);
        return (reuse ?? new CostMap()).DayReach(this, hero, budget, view == RouteView.Owner, result);
    }

    /// <summary>
    /// Working memory of a Dijkstra search that runs only as far as the questions asked so far need (all costs are at least 0, so a node is
    /// final once nothing cheaper waits in the queue). A node's cost counts only when its stamp is this search's generation, so starting
    /// again clears nothing but the queue and the terrain costs. What the route rule says of a tile is asked once a search, by the first node
    /// that steps towards it (ADR-538): the game does not change while a search's answers count.
    /// </summary>
    public abstract class Flood
    {
        private int[] _cost = [];
        private int[] _reached = [];
        private int[] _closed = [];
        private readonly TileRules _rules = new();
        private readonly RouteCell[] _guards = new RouteCell[8];
        private int _generation;
        private long _started;
        private int _expanded;

        private protected PathFinder Finder { get; private set; } = null!;

        private protected Hero Hero { get; private set; } = null!;

        private protected bool RespectFog { get; private set; }

        /// <summary>The mode of <see cref="RouteRules"/> that <see cref="RespectFog"/> stands for.</summary>
        private protected RouteView View { get; private set; }

        /// <summary>The map of objects the search reads in <see cref="View"/> (ADR-542).</summary>
        private protected RouteMap Known { get; private set; }

        private protected PriorityQueue<int, int> Open { get; } = new();

        private protected int[] TerrainCosts { get; } = new int[MovementRules.TerrainTypeCount];

        /// <summary>When set, every node reached for the first time in this search is added (<see cref="CostMap.DayReach"/>).</summary>
        private protected List<int>? Touched { get; set; }

        private protected Domain.Game.GameState State => Finder.State;

        private protected void Begin(PathFinder finder, Hero hero, bool respectFog)
        {
            (Finder, Hero, RespectFog, View) = (finder, hero, respectFog, RouteRules.ViewOf(respectFog));
            Known = RouteMap.Of(finder.State, hero.Owner, View);
            var map = finder.State.Map;
            var nodes = map.Levels * map.Width * map.Height * 2;
            if (_cost.Length < nodes)
            {
                (_cost, _reached, _closed) = (new int[nodes], new int[nodes], new int[nodes]);
                _generation = 0;
                Grow(nodes);
            }

            if (++_generation == int.MaxValue)
            {
                Array.Clear(_reached);
                Array.Clear(_closed);
                Forget();
                _generation = 1;
            }

            _rules.Begin(nodes / 2, _generation);
            Open.Clear();
            Array.Fill(TerrainCosts, -1);
            _counters = _counters with { Floods = _counters.Floods + 1 };
        }

        private protected int Generation => _generation;

        /// <summary>The arrays of a derived search grow to <paramref name="nodes"/> with the base's.</summary>
        private protected virtual void Grow(int nodes)
        {
        }

        /// <summary>The generation wrapped around: a derived search's stamps are cleared.</summary>
        private protected virtual void Forget()
        {
        }

        private protected int CostOf(int node) => _reached[node] == _generation ? _cost[node] : int.MaxValue;

        private protected bool IsClosed(int node) => _closed[node] == _generation;

        private protected bool Relax(int node, int cost)
        {
            if (IsClosed(node) || cost >= CostOf(node))
            {
                return false;
            }

            if (_reached[node] != _generation)
            {
                Touched?.Add(node);
            }

            _reached[node] = _generation;
            _cost[node] = cost;
            Open.Enqueue(node, cost);
            return true;
        }

        /// <summary>Settles nodes while one cheaper than <paramref name="bound"/> waits; false when none does (the answer is final).</summary>
        private protected bool SettleOneBelow(int bound)
        {
            while (Open.TryPeek(out var node, out var cost))
            {
                if (cost >= bound)
                {
                    return false;
                }

                Open.Dequeue();
                if (IsClosed(node))
                {
                    continue;
                }

                _closed[node] = _generation;
                _expanded++;
                Expand(node, cost);
                return true;
            }

            return false;
        }

        private protected abstract void Expand(int node, int cost);

        /// <summary>Starts timing a question for <see cref="Counters"/>.</summary>
        private protected void StartAnswer()
        {
            _started = WorkClock.Now();
            _expanded = 0;
        }

        /// <summary>Counts the question's work in <see cref="Counters"/> (tiles expanded and time, with the searches').</summary>
        private protected int? Answer(int cost)
        {
            _counters = _counters with
            {
                Expanded = _counters.Expanded + _expanded,
                Time = _counters.Time + WorkClock.Since(_started),
            };
            return cost == int.MaxValue ? null : cost;
        }

        private protected int StepCost(MapPosition from, MapPosition to, Direction direction) =>
            MovementRules.StepCost(State, Hero, from, to, direction, TerrainCosts);

        private protected bool CanStandOn(MapPosition position) => Rule(position) == TileRule.Stands;

        /// <summary>
        /// What the route rule says of <paramref name="position"/> in this search: a route may stand there (<see cref="RouteRules.Passable(RouteMap, Hero, MapPosition)"/>),
        /// the tile stands in the way (<see cref="RouteRules.StandsInTheWay(RouteMap, Hero, MapPosition)"/>), or neither (off the map too); the rule is asked once a search.
        /// </summary>
        private protected TileRule Rule(MapPosition position) => _rules.At(Finder, Known, Hero, position, _generation);

        /// <summary>The monsters guarding <paramref name="tile"/> (<see cref="RouteRules.GuardsOf"/>), in a buffer the search keeps.</summary>
        private protected ReadOnlySpan<RouteCell> GuardsOf(MapPosition tile) => _guards.AsSpan(0, RouteRules.GuardsOf(Known, tile, _guards));
    }

    internal enum TileRule : byte
    {
        Shut,
        Stands,
        InTheWay,
    }

    private sealed class TileRules
    {
        private int[] _stamp = [];
        private TileRule[] _rule = [];

        public void Begin(int tiles, int generation)
        {
            if (_stamp.Length < tiles)
            {
                _stamp = new int[tiles];
                _rule = new TileRule[tiles];
            }
            else if (generation == 1)
            {
                Array.Clear(_stamp);
            }
        }

        public TileRule At(PathFinder finder, RouteMap known, Hero hero, MapPosition position, int generation)
        {
            if (!known.State.Map.Contains(position))
            {
                return TileRule.Shut;
            }

            var tile = finder.Node(position, teleported: false) >> 1;
            if (_stamp[tile] != generation)
            {
                _stamp[tile] = generation;
                _rule[tile] = RouteRules.Passable(known, hero, position) || RouteRules.CanApproachPortal(known, hero, position) ? TileRule.Stands
                    : RouteRules.StandsInTheWay(known, hero, position) ? TileRule.InTheWay : TileRule.Shut;
            }

            return _rule[tile];
        }
    }

    /// <summary>
    /// <see cref="CostsFrom"/>: Dijkstra from the origin under the route rules of <see cref="FindPath"/> with no target. Routes into a tile only
    /// a target may be entered (a hero or barring quest object bumped into, a monster stepped onto from the tile it guards) end there and go
    /// no further, so they are kept apart and count only when that tile is asked for, as in a search for it.
    /// </summary>
    public sealed class CostMap : Flood
    {
        private int[] _bump = []; // per tile: the cheapest step into it from a settled node when it stands in the way (an encounter target)
        private int[] _guardEnd = []; // per tile: the cheapest step onto the monster there from a tile it guards
        private int[] _endStamp = [];
        private readonly List<int> _touched = [];
        private readonly List<int> _endTiles = [];
        private int _start;
        private MapPosition _origin;
        private bool _passThrough;
        private bool? _canChangeLevel;
        private int? _flightBudget;
        private int? _daily;
        private Dictionary<int, Arrival>? _arrivals;

        private readonly record struct Arrival(int Turns, int Left);

        // Only the cursor needs days. A separate terminal entry covers encounters and guards.
        internal void BeginHover(PathFinder finder, Hero hero)
        {
            Begin(finder, hero, hero.Position, respectFog: true);
            _daily = null;
            _arrivals ??= [];
            _arrivals.Clear();
            _arrivals[_start] = new Arrival(1, hero.MovementPoints);
        }

        // Exploration preserves breadth-first tie order but uses the same stamped tiles as pricing.
        internal (Onward Onward, MapObjectId? Gate) ExploreStep(MapPosition tile) =>
            CanStandOn(tile) ? RouteRules.After(Known, Hero, tile, teleported: false) : (Onward.Visit, null);

        internal int? TurnsTo(MapPosition target)
        {
            if (CostTo(target) is not { } cost)
            {
                return null;
            }

            var walk = Finder.Node(target, teleported: false);
            var key = _flightBudget.HasValue && Known.CellAt(target) is { Cell: FootprintCell.Adjacent } ? ~walk
                : CostOf(walk) == cost ? walk : CostOf(walk + 1) == cost ? walk + 1 : ~walk;
            return _arrivals![key].Turns;
        }

        private void Arrive(int from, int to, int step)
        {
            if (_arrivals is null)
            {
                return;
            }

            var (turns, left) = _arrivals[from];
            if (step > 0 && (left <= 0 || (_flightBudget.HasValue && turns == 1 && left < step)))
            {
                turns++;
                left = _daily ??= MovementAllowance.Daily(State, Hero);
            }

            _arrivals[to] = new Arrival(turns, Math.Max(0, left - step));
        }

        internal void Begin(PathFinder finder, Hero hero, MapPosition origin, bool respectFog, bool passThrough = false, List<int>? touched = null)
        {
            Begin(finder, hero, respectFog);
            _flightBudget = hero.IsFlying ? hero.MovementPoints : null;
            Touched = touched;
            _origin = origin;
            _canChangeLevel = null;
            _passThrough = passThrough;
            _start = finder.Node(origin, teleported: false);
            Relax(_start, 0);
        }

        /// <summary><see cref="PathFinder.DayReach"/>: a search from where the hero stands, settled while some movement is left.</summary>
        internal HashSet<MapPosition> DayReach(PathFinder finder, Hero hero, int budget, bool respectFog, HashSet<MapPosition>? result)
        {
            _touched.Clear();
            _endTiles.Clear();
            Begin(finder, hero, hero.Position, respectFog, touched: _touched);
            StartAnswer();
            while (SettleOneBelow(budget))
            {
            }

            // Every node reached was reached from a settled one, which had movement left for the step. A gate's entrance reached with none
            // left still moves the hero on: the jump is part of its visit and costs nothing.
            var reach = result ?? [];
            reach.Clear();
            foreach (var node in _touched)
            {
                var (position, teleported) = Finder.Decode(node);
                if (_flightBudget.HasValue && (Flight.InTransit(Known, Hero, position) || CostOf(node) > budget))
                {
                    continue;
                }

                reach.Add(position);
                if (!teleported && !IsClosed(node) && RouteRules.After(Known, Hero, position, teleported: false) is (Onward.Teleport, { } gate)
                    && RouteRules.TeleportExit(Known, Hero, gate) is { } exit)
                {
                    reach.Add(exit);
                }
            }

            foreach (var tile in _endTiles)
            {
                var position = Finder.Decode(tile * 2).Position;
                if (_guardEnd[tile] < int.MaxValue
                    || (_bump[tile] < int.MaxValue && (State.HeroAt(position) is not null || Known.CellAt(position) is { Cell: FootprintCell.Adjacent })))
                {
                    if (!_flightBudget.HasValue || Math.Min(_guardEnd[tile], _bump[tile]) <= budget)
                    {
                        reach.Add(position);
                    }
                }
            }

            Touched = null;
            Answer(0);
            return reach;
        }

        /// <summary>What <see cref="FindPath"/> to <paramref name="target"/> would give as its <see cref="HeroPath.TotalCost"/>, or null for no route.</summary>
        public int? CostTo(MapPosition target)
        {
            if (target == _origin || RouteRules.TargetKind(Known, Hero, target) is not { } kind)
            {
                return null;
            }

            if (target.Level != _origin.Level && !(_canChangeLevel ??= Finder.GateBound(Known, Hero, _origin, target, null).Connected))
            {
                return null;
            }

            var walk = Finder.Node(target, teleported: false);
            var adjacent = _flightBudget.HasValue && Known.CellAt(target) is { Cell: FootprintCell.Adjacent };
            var best = Best(walk, kind, adjacent);
            if (!Open.TryPeek(out _, out var cheapest) || cheapest >= best)
            {
                return best == int.MaxValue ? null : best; // final already: nothing to settle and nothing to time
            }

            StartAnswer();
            while (SettleOneBelow(best))
            {
                best = Best(walk, kind, adjacent);
            }

            return Answer(best);
        }

        /// <summary>The cheapest route found so far onto the tile of <paramref name="walk"/>: to stand there, or to end there as <paramref name="kind"/> may.</summary>
        private int Best(int walk, RouteEnd kind, bool adjacent)
        {
            var tile = walk >> 1;
            // The walk node prices overflight. Only an approach from land can interact.
            if (adjacent)
            {
                return _endStamp[tile] == Generation ? _bump[tile] : int.MaxValue;
            }

            var best = Math.Min(CostOf(walk), CostOf(walk + 1));
            if (_endStamp[tile] == Generation)
            {
                best = Math.Min(best, _guardEnd[tile]);
                if (kind == RouteEnd.Encounter)
                {
                    best = Math.Min(best, _bump[tile]);
                }
            }

            return best;
        }

        private protected override void Grow(int nodes) =>
            (_bump, _guardEnd, _endStamp) = (new int[nodes / 2], new int[nodes / 2], new int[nodes / 2]);

        private protected override void Forget() => Array.Clear(_endStamp);

        private protected override void Expand(int node, int cost)
        {
            var (position, teleported) = Finder.Decode(node);

            // The origin is left freely; elsewhere the one rule says whether the route goes on (RouteRules.After).
            var airborne = _flightBudget.HasValue && node != _start && Flight.InTransit(Known, Hero, position);
            var (onward, gate) = node == _start || airborne ? (Onward.Walk, null)
                : cost < _flightBudget ? Flight.After(Known, Hero, position, teleported)
                : RouteRules.After(Known, Hero, position, teleported);
            if (onward == Onward.Guarded)
            {
                // A guarded tile ends a route; only the step onto a monster guarding it goes on, to a route ending there (ADR-040).
                foreach (var monster in GuardsOf(position))
                {
                    if (RouteRules.GuardEdge(Known, position, monster.VisitPosition) is { } toMonster)
                    {
                        End(node, _guardEnd, monster.VisitPosition, cost + StepCost(position, monster.VisitPosition, toMonster));
                    }
                }

                if (!_passThrough) // the analysis's scout fights and walks on (ADR-263)
                {
                    return;
                }

                (onward, gate) = RouteRules.After(Known, Hero, position, teleported, pastGuards: true);
            }

            if (onward == Onward.Teleport)
            {
                if (RouteRules.TeleportExit(Known, Hero, gate!.Value) is { } exit)
                {
                    var landing = Finder.Node(exit, teleported: true);
                    if (Relax(landing, cost))
                    {
                        Arrive(node, landing, 0);
                    }
                }

                return;
            }

            if (onward == Onward.Visit && !_passThrough)
            {
                return;
            }

            foreach (var direction in DirectionExtensions.All)
            {
                var next = position.Step(direction);
                var crossing = _flightBudget.HasValue && Flight.InTransit(Known, Hero, next);
                // The analysis scout walks on after clearing removable sites. Permanent adjacent cells stay blocked.
                var cleared = _passThrough && Known.CellAt(next) is { Cell: FootprintCell.Adjacent, Definition.IsRemovable: true };
                switch (crossing || cleared ? TileRule.Stands : Rule(next))
                {
                    case TileRule.Stands:
                        var walk = Finder.Node(next, teleported: false);
                        if (_flightBudget is { } available && Known.CellAt(next) is { Cell: FootprintCell.Adjacent })
                        {
                            if (!airborne && Flight.Price(Known, Hero, position, next, direction, cost, available, TerrainCosts,
                                airborne: false, crossing: false) is { } approach)
                            {
                                End(node, _bump, next, cost + approach);
                            }
                        }

                        var price = _flightBudget is { } budget
                            ? Flight.Price(Known, Hero, position, next, direction, cost, budget, TerrainCosts, airborne, crossing)
                            : StepCost(position, next, direction);
                        if (price is { } step && Relax(walk, cost + step))
                        {
                            Arrive(node, walk, step);
                        }

                        break;
                    case TileRule.InTheWay when !airborne:
                        End(node, _bump, next, cost + StepCost(position, next, direction));
                        break;
                }
            }
        }

        private void End(int node, int[] costs, MapPosition position, int cost)
        {
            var tile = Finder.Node(position, teleported: false) >> 1;
            if (_endStamp[tile] != Generation)
            {
                if (Touched is not null)
                {
                    _endTiles.Add(tile);
                }

                _endStamp[tile] = Generation;
                _bump[tile] = int.MaxValue;
                _guardEnd[tile] = int.MaxValue;
            }

            if (cost < Math.Min(_bump[tile], _guardEnd[tile]))
            {
                Arrive(node, ~(tile * 2), cost - CostOf(node));
            }

            costs[tile] = Math.Min(costs[tile], cost);
        }
    }

    /// <summary>
    /// <see cref="CostsTo"/>: Dijkstra backwards from the target, over the steps <see cref="FindPath"/> may take, so a node's cost is that of
    /// the cheapest route from it to the target. The first step from an origin follows the origin's own rules (it may leave a guarded tile or a
    /// visit tile), so <see cref="CostFrom"/> adds it on top.
    /// </summary>
    public sealed class ReverseCostMap : Flood
    {
        private readonly List<(MapPosition Entrance, MapPosition Exit)> _gates = [];
        private MapPosition _target;
        private RouteEnd? _kind;

        internal void Begin(PathFinder finder, Hero hero, MapPosition target, bool respectFog)
        {
            Begin(finder, hero, respectFog);
            _target = target;
            _kind = RouteRules.TargetKind(Known, hero, target);
            _gates.Clear();
            if (_kind is null)
            {
                return;
            }

            // Every gate entrance a route may walk into, and where it lands: the two-way gates, then the one-way entrances, in the objects' order.
            AddGates((IReadOnlyList<MapObject>)State.ObjectsOf<TwoWayGate>());
            AddGates((IReadOnlyList<MapObject>)State.ObjectsOf<OneWayGateEntrance>());

            var walk = finder.Node(target, teleported: false);
            Relax(walk, 0);
            Relax(walk + 1, 0);

            // A guarded tile next to a monster target steps onto it, and nowhere else.
            foreach (var direction in DirectionExtensions.All)
            {
                var guarded = target.Step(direction);
                if (CanStandOn(guarded) && Known.IsGuarded(guarded) && RouteRules.GuardEdge(Known, guarded, target) is { } toMonster)
                {
                    var cost = StepCost(guarded, target, toMonster);
                    Relax(finder.Node(guarded, teleported: false), cost);
                    Relax(finder.Node(guarded, teleported: true), cost);
                }
            }
        }

        /// <summary>The gates' entrances a route may walk into, and where each lands; an entrance once.</summary>
        private void AddGates(IReadOnlyList<MapObject> gates)
        {
            for (var i = 0; i < gates.Count; i++)
            {
                var gate = gates[i];
                if (RouteRules.After(Known, Hero, gate.VisitPosition, teleported: false, pastGuards: true) is (Onward.Teleport, { } known)
                    && RouteRules.TeleportExit(Known, Hero, known) is { } exit
                    && !Listed(gate.VisitPosition))
                {
                    _gates.Add((gate.VisitPosition, exit));
                }
            }
        }

        private bool Listed(MapPosition entrance)
        {
            foreach (var (listed, _) in _gates)
            {
                if (listed == entrance)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// What <see cref="FindPath"/> to the target with <c>from</c> <paramref name="origin"/> would give as its <see cref="HeroPath.TotalCost"/>,
        /// or null for no route.
        /// </summary>
        public int? CostFrom(MapPosition origin)
        {
            if (_kind is null || origin == _target)
            {
                return null;
            }

            // Flight expires against a budget measured from the origin, which a reverse search cannot know.
            // A route could come back over an origin with a visit tile and then use it (a gate's jump), which a search from there cannot.
            if (Hero.IsFlying || Known.CellAt(origin) is { Cell: FootprintCell.Visit })
            {
                return Finder.FindPath(Hero.Id, _target, RespectFog, origin)?.TotalCost;
            }

            StartAnswer();
            int best;
            do
            {
                best = int.MaxValue;
                foreach (var direction in DirectionExtensions.All)
                {
                    var next = origin.Step(direction);
                    if (Enterable(next) && CostOf(Finder.Node(next, teleported: false)) is var rest and < int.MaxValue)
                    {
                        best = Math.Min(best, StepCost(origin, next, direction) + rest);
                    }
                }
            }
            while (SettleOneBelow(best));

            return Answer(best);
        }

        private protected override void Expand(int node, int cost)
        {
            var (position, teleported) = Finder.Decode(node);
            if (teleported)
            {
                // Arriving here by gate: from each entrance that leads here, for nothing.
                foreach (var (entrance, exit) in _gates)
                {
                    if (exit == position && entrance != _target && !Known.IsGuarded(entrance))
                    {
                        Relax(Finder.Node(entrance, teleported: false), cost);
                    }
                }

                return;
            }

            if (!Enterable(position))
            {
                return;
            }

            // Walking in from each neighbour that walks on from where it stands.
            foreach (var direction in DirectionExtensions.All)
            {
                var from = position.Step(direction);
                // A route passes only over tiles it may stand on (the origin's own first step is CostFrom's).
                if (from == _target || !CanStandOn(from) || Known.IsGuarded(from))
                {
                    continue;
                }

                var step = StepCost(from, position, direction.Opposite());
                Relax(Finder.Node(from, teleported: true), cost + step);
                if (RouteRules.After(Known, Hero, from, teleported: false).Onward == Onward.Walk)
                {
                    Relax(Finder.Node(from, teleported: false), cost + step);
                }
            }
        }

        private bool Enterable(MapPosition position) => CanStandOn(position) || (_kind == RouteEnd.Encounter && position == _target);
    }
}
