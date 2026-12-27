using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Objects;

namespace EternalWars.Core.Domain.Pathfinding;

/// <summary>
/// Cheapest-route search on the adventure map with a gate-aware A* lower bound.
/// </summary>
/// <remarks>
/// Rules:
/// <list type="bullet">
/// <item>8-way movement; step cost from <see cref="MovementRules.StepCost(GameState, Hero, MapPosition, MapPosition, Direction)"/> (road → road, else terrain
/// being left; diagonal ×1.41).</item>
/// <item>Where a route may go is <see cref="RouteRules"/>, the one passability rule (obstacles, heroes, border posts and quest objects, entrances,
/// gates, guarded tiles); <c>respectFog</c> is its <see cref="RouteView.Owner"/> mode (only explored ground, the objects as the owner remembers
/// them, only heroes the owner can see; ADR-542), without it <see cref="RouteView.Full"/>.</item>
/// <item>A route may <b>end</b> on an own or known enemy hero (meeting or battle), or bump into a barring quest object, never pass through one.
/// Allied heroes simply block.</item>
/// </list>
/// Search state is (tile, arrived-by-teleport): a gate entrance reached on foot must teleport,
/// but the same tile reached by teleport may be walked away from.
/// </remarks>
public sealed partial class PathFinder(GameState state)
{
    private const int CheapestOrthogonal = 50; // dirt road

    /// <summary>A diagonal dirt-road step costs 70 (50 × 1.41 = 70.5, rounded to even): the estimate must never count more, or routes come out dearer.</summary>
    private const int CheapestDiagonalExtra = 20;

    [ThreadStatic]
    private static PathSearchCounters _counters;

    private GameState State => state;

    [ThreadStatic]
    private static SearchBuffers? _spare;

    /// <summary>
    /// The searches this thread has run so far (diagnostics for <c>sim game --profile</c>; rules never read it). Per thread, so a game on one
    /// thread counts only its own searches.
    /// </summary>
    public static PathSearchCounters Counters => _counters;

    /// <summary>
    /// The cheapest route for the hero to <paramref name="target"/>, or null. <paramref name="from"/>: plan as if the hero stood there instead (the
    /// AI weighing a Dimension Door landing); the costs are still the hero's.
    /// </summary>
    public HeroPath? FindPath(HeroId heroId, MapPosition target, bool respectFog = true, MapPosition? from = null) =>
        FindPathFor(state.GetHero(heroId), target, respectFog, from);

    /// <summary>
    /// <see cref="FindPath"/> for a hero that need not be on the map: the editor's Measure tool
    /// (<see cref="Analysis.MapMeasure"/>). The days of the steps count from the hero's movement points as they are.
    /// </summary>
    public HeroPath? FindPathFor(Hero hero, MapPosition target, bool respectFog, MapPosition? from = null)
    {
        ArgumentNullException.ThrowIfNull(hero);
        return Plan(hero, target, respectFog, from, hero.IsFlying ? hero.MovementPoints : null);
    }

    internal HeroPath? Plan(Hero hero, MapPosition target, bool respectFog, MapPosition? from, int? flightBudget)
    {
        var started = WorkClock.Now();
        _counters = _counters with { Searches = _counters.Searches + 1 };
        var map = state.Map;
        var origin = from ?? hero.Position;
        var known = RouteMap.Of(state, hero.Owner, RouteRules.ViewOf(respectFog));
        if (target == origin || RouteRules.TargetKind(known, hero, target) is not { } kind)
        {
            return null;
        }

        var targetIsEncounter = kind == RouteEnd.Encounter;

        // The buffers this thread keeps between searches; a search started inside another (none today) gets its own.
        var search = _spare ?? new SearchBuffers();
        _spare = null;
        search.Begin(map.Levels * map.Width * map.Height * 2);
        try
        {
            return Search(hero, origin, target, targetIsEncounter, known, search, started, flightBudget);
        }
        finally
        {
            _spare = search;
        }
    }

    private HeroPath? Search(Hero hero, MapPosition origin, MapPosition target, bool targetIsEncounter, RouteMap known, SearchBuffers search, long started, int? flightBudget)
    {
        var gates = search.Entrances;
        var legacy = state.LegacyTravel && state.HasTeleporters;
        var (lastLeg, connected) = legacy ? (0, true) : GateBound(known, hero, origin, target, gates);
        if (!connected)
        {
            Count(0, found: false, started);
            return null;
        }
        var terrainCosts = search.TerrainCosts;
        var open = search.Open;
        var start = Node(origin, teleported: false);
        search.Reach(start, 0, -1);
        open.Enqueue(start, 0);
        var expanded = 0;

        while (open.TryDequeue(out var current, out _))
        {
            if (search.IsClosed(current))
            {
                continue;
            }

            search.Close(current);
            expanded++;
            var (position, teleported) = Decode(current);
            if (position == target)
            {
                Count(expanded, found: true, started);
                return BuildPath(hero, current, search, known, flightBudget);
            }

            // The route's first tile is left freely; elsewhere the one rule says whether it goes on (RouteRules.After).
            var airborne = flightBudget.HasValue && current != start && Flight.InTransit(known, hero, position);
            var (onward, gate) = current == start || airborne ? (Onward.Walk, null)
                : search.CostOf(current) < flightBudget ? Flight.After(known, hero, position, teleported)
                : RouteRules.After(known, hero, position, teleported);
            if (onward == Onward.Guarded)
            {
                // Entering a guarded tile starts an encounter, so a route can end there but never pass through (ADR-040), except towards the
                // guarding monster itself: clicking a monster routes up to it (HoMM3).
                if (RouteRules.GuardEdge(known, position, target) is { } toMonster)
                {
                    Relax(current, Node(target, teleported: false), MovementRules.StepCost(state, hero, position, target, toMonster, terrainCosts), target);
                }

                continue;
            }

            if (onward == Onward.Teleport)
            {
                if (RouteRules.TeleportExit(known, hero, gate!.Value) is { } exit)
                {
                    Relax(current, Node(exit, teleported: true), 0, exit);
                }

                continue;
            }

            if (onward == Onward.Visit)
            {
                continue;
            }

            foreach (var direction in DirectionExtensions.All)
            {
                var next = position.Step(direction);
                var crossing = flightBudget.HasValue && next != target && Flight.InTransit(known, hero, next);
                if (crossing || CanStandOn(next) || (targetIsEncounter && next == target))
                {
                    var price = flightBudget is { } budget
                        ? Flight.Price(known, hero, position, next, direction, search.CostOf(current), budget, terrainCosts, airborne, crossing)
                        : MovementRules.StepCost(state, hero, position, next, direction, terrainCosts, flying: false);
                    if (price is { } step)
                    {
                        Relax(current, Node(next, teleported: false), step, next);
                    }
                }
            }
        }

        Count(expanded, found: false, started);
        return null;

        bool CanStandOn(MapPosition position) => search.CanStand(this, known, hero, position);

        void Relax(int from, int to, int stepCost, MapPosition toPosition)
        {
            var candidate = search.CostOf(from) + stepCost;
            if (search.IsClosed(to) || candidate >= search.CostOf(to))
            {
                return;
            }

            search.Reach(to, candidate, from);
            open.Enqueue(to, candidate + (legacy ? 0 : Estimate(toPosition, target, gates, lastLeg)));
        }
    }

    private static void Count(int expanded, bool found, long started) => _counters = _counters with
    {
        Found = _counters.Found + (found ? 1 : 0),
        Expanded = _counters.Expanded + expanded,
        Time = _counters.Time + WorkClock.Since(started),
    };

    // Even a chain of free jumps must walk to a first entrance and from a last exit.
    // Allow any entrance to lead to any exit. This relaxation is consistent across zero-cost edges.
    // On a two-level map a path to the other level must include a jump in that direction.
    // A cost map needs only this test, once, when first asked about the other level.
    private (int LastLeg, bool Connected) GateBound(RouteMap known, Hero hero, MapPosition origin, MapPosition target, List<MapPosition>? gates)
    {
        gates?.Clear();
        var connected = origin.Level == target.Level;
        var lastLeg = int.MaxValue;
        foreach (var gate in state.ObjectsOf<TwoWayGate>())
        {
            Include(gate);
        }

        foreach (var gate in state.ObjectsOf<OneWayGateEntrance>())
        {
            Include(gate);
        }

        return (lastLeg, connected);

        void Include(MapObject gate)
        {
            if (known.CellAt(gate.VisitPosition)?.Id == gate.Id && RouteRules.TeleportExit(known, hero, gate.Id) is { } exit)
            {
                connected |= gate.VisitPosition.Level == origin.Level && exit.Level == target.Level;
                gates?.Add(gate.VisitPosition);
                lastLeg = Math.Min(lastLeg, Heuristic(exit, target));
            }
        }
    }

    private static int Estimate(MapPosition position, MapPosition target, List<MapPosition> gates, int lastLeg)
    {
        var best = Heuristic(position, target);
        if (lastLeg < best)
        {
            foreach (var entrance in gates)
            {
                if (position.Level == entrance.Level)
                {
                    best = Math.Min(best, Heuristic(position, entrance) + lastLeg);
                }
            }
        }

        return best == int.MaxValue ? 0 : best;
    }

    /// <summary>Admissible lower bound: octile distance at the cheapest possible (road) cost.</summary>
    private static int Heuristic(MapPosition from, MapPosition to)
    {
        if (from.Level != to.Level)
        {
            return int.MaxValue;
        }

        var dx = Math.Abs(from.X - to.X);
        var dy = Math.Abs(from.Y - to.Y);
        return (CheapestOrthogonal * Math.Max(dx, dy)) + (CheapestDiagonalExtra * Math.Min(dx, dy));
    }

    private HeroPath BuildPath(Hero hero, int end, SearchBuffers search, RouteMap known, int? flightBudget)
    {
        var nodes = new List<int>();
        for (var node = end; search.ParentOf(node) != -1; node = search.ParentOf(node))
        {
            nodes.Add(node);
        }

        nodes.Reverse();

        var steps = new List<PathStep>(nodes.Count);
        var movementLeft = flightBudget ?? hero.MovementPoints;
        var day = 0;
        var previousCost = 0;
        foreach (var node in nodes)
        {
            var (position, teleported) = Decode(node);
            var cost = search.CostOf(node);
            var stepCost = cost - previousCost;
            previousCost = cost;

            // Teleports happen during the previous step's visit, so they never start a new day.
            if (!teleported && (movementLeft <= 0 || (flightBudget.HasValue && day == 0 && stepCost > movementLeft)))
            {
                day++;
                movementLeft = MovementAllowance.Daily(state, hero);
            }

            movementLeft = Math.Max(0, movementLeft - stepCost);
            var kind = teleported ? PathStepKind.Teleport
                : flightBudget.HasValue && node != nodes[^1] && Flight.InTransit(known, hero, position) ? PathStepKind.FlyOver : PathStepKind.Walk;
            steps.Add(new PathStep(position, kind, stepCost, cost, day));
        }

        return new HeroPath(hero.Id, steps) { MovementOnArrival = movementLeft };
    }

    private int Node(MapPosition position, bool teleported) =>
        ((((position.Level * state.Map.Height) + position.Y) * state.Map.Width) + position.X) * 2 + (teleported ? 1 : 0);

    private (MapPosition Position, bool Teleported) Decode(int node)
    {
        var teleported = (node & 1) == 1;
        var tile = node >> 1;
        var x = tile % state.Map.Width;
        var rest = tile / state.Map.Width;
        return (new MapPosition(x, rest % state.Map.Height, rest / state.Map.Height), teleported);
    }

    /// <summary>
    /// A search's working memory, kept by its thread from one search to the next. A node's cost and parent count only when its
    /// <see cref="_reached"/> stamp is this search's generation, and it is closed only when its <see cref="_closed"/> stamp is; so a new search
    /// clears nothing but the queue and the terrain costs.
    /// </summary>
    private sealed class SearchBuffers
    {
        private readonly TileRules _rules = new();
        public List<MapPosition> Entrances { get; } = [];

        public bool CanStand(PathFinder finder, RouteMap known, Hero hero, MapPosition position) =>
            _rules.At(finder, known, hero, position, _generation) == TileRule.Stands;

        private int[] _cost = [];
        private int[] _parent = [];
        private int[] _reached = [];
        private int[] _closed = [];
        private int _generation;

        public PriorityQueue<int, int> Open { get; } = new();

        /// <summary>The hero's cost per terrain type, worked out on first use in each search (-1 = not yet).</summary>
        public int[] TerrainCosts { get; } = new int[MovementRules.TerrainTypeCount];

        public void Begin(int nodeCount)
        {
            if (_cost.Length < nodeCount)
            {
                (_cost, _parent, _reached, _closed) = (new int[nodeCount], new int[nodeCount], new int[nodeCount], new int[nodeCount]);
                _generation = 0;
            }

            if (++_generation == int.MaxValue)
            {
                Array.Clear(_reached);
                Array.Clear(_closed);
                _generation = 1;
            }

            _rules.Begin(nodeCount / 2, _generation);
            Open.Clear();
            Array.Fill(TerrainCosts, -1);
        }

        public int CostOf(int node) => _reached[node] == _generation ? _cost[node] : int.MaxValue;

        public int ParentOf(int node) => _reached[node] == _generation ? _parent[node] : -1;

        public void Reach(int node, int cost, int parent)
        {
            _reached[node] = _generation;
            _cost[node] = cost;
            _parent[node] = parent;
        }

        public bool IsClosed(int node) => _closed[node] == _generation;

        public void Close(int node) => _closed[node] = _generation;
    }
}

/// <summary>
/// What the <see cref="PathFinder"/> has done on a thread: the searches started (those that stopped at once included), the ones that found a
/// route, the tiles they expanded and the time the searches took (wall clock; searches that stopped at once are not timed), and the cost
/// maps started (<see cref="PathFinder.CostsFrom"/>, <see cref="PathFinder.CostsTo"/>), whose tiles and time are counted with the searches'.
/// </summary>
public readonly record struct PathSearchCounters(long Searches, long Found, long Expanded, TimeSpan Time, long Floods = 0)
{
    public static PathSearchCounters operator +(PathSearchCounters a, PathSearchCounters b) =>
        new(a.Searches + b.Searches, a.Found + b.Found, a.Expanded + b.Expanded, a.Time + b.Time, a.Floods + b.Floods);

    public static PathSearchCounters operator -(PathSearchCounters a, PathSearchCounters b) =>
        new(a.Searches - b.Searches, a.Found - b.Found, a.Expanded - b.Expanded, a.Time - b.Time, a.Floods - b.Floods);
}
