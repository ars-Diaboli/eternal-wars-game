using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Pathfinding;

namespace EternalWars.Core.Domain.Towns;

/// <summary>
/// A caravan on its way (ADR-054): <see cref="Count"/> creatures of <see cref="Creature"/> from <see cref="Source"/> (an own map
/// dwelling, or the town whose troops were sent) to the garrison of the town <see cref="Destination"/>. They arrive when
/// <see cref="DaysLeft"/> runs out at the start of the owner's turns. <see cref="Paid"/> is what a dwelling's creatures cost,
/// refunded when the caravan has to return. A resource caravan (ADR-079, TOWN-9) carries <see cref="Cargo"/> from an own resource
/// provider to the owner's treasury instead; its <see cref="Creature"/> is empty and <see cref="Count"/> 0.
/// </summary>
public sealed record Caravan(
    int Id, PlayerId Owner, MapObjectId Source, MapObjectId Destination, Common.CreatureId Creature, int Count, int DaysLeft, ResourceSet Paid, ResourceSet? Cargo = null)
{
    // Host-only progress, reconstructed by replay. A detour must credit days already travelled.
    [field: NonSerialized]
    internal int DaysTravelled { get; init; }

    public bool CarriesResources => Cargo is not null;
}

/// <summary>A route found for a caravan: what it costs in movement points and how many days it takes.</summary>
public sealed record CaravanRoute(int Cost, int Days);

/// <summary>One route estimate and the reason a player cannot dispatch, based only on what the owner knows (ADR-542, ADR-688).</summary>
public sealed record CaravanPreview(CaravanRoute? Route, KeyedLine? Refusal);

/// <summary>
/// Caravan rules as queries (ADR-054), shared by <see cref="CaravanService"/>, views and the AI. A caravan moves
/// <see cref="DailyMovement"/> points a day, every step at the plain cost (terrain, roads and rivers ignored; ADR-079, TOWN-10), but
/// virtually: it never visits objects and cannot be seen or attacked. A route is open when no hostile hero, neutral monster or tile
/// guarded by one is on it.
/// <para>
/// Reach (ADR-073, TOWN-5): a source farther than <see cref="MaxReach"/> movement points cannot supply a town. The <b>raw</b> distance
/// ignores hostile heroes, monsters and guards: it decides which dwellings and providers a town's caravan lists at all
/// (<see cref="Dwellings"/>, <see cref="Providers"/>). Ordering checks the open route within the reach. A town has at most
/// <see cref="Limit(GameState, Town)"/> caravans coming to it (ADR-079, TOWN-10).
/// </para>
/// </summary>
public static class CaravanRules
{
    /// <summary>How far a caravan reaches, in movement points with every step at the plain cost (100, diagonals 141).</summary>
    public const int MaxReach = 7500;

    /// <summary>Movement points a caravan covers a day (ADR-077, TOWN-10): the reach takes at most 3 days.</summary>
    public const int DailyMovement = 2500;

    /// <summary>Caravans coming to a town at once, on their way or waiting at the gates (ADR-077, TOWN-10).</summary>
    public const int MaxCaravans = 6;

    /// <summary>The limit while the town has a governor.</summary>
    public const int GovernedMaxCaravans = 8;

    /// <summary>What a resource caravan costs (ADR-079, TOWN-9; placeholder), refunded when it has to return.</summary>
    public static ResourceSet ResourceCaravanCost { get; } = new(Gold: 100);

    /// <summary>The cheapest open route between two tiles, or null when there is none; a route takes at least a day.</summary>
    public static CaravanRoute? FindRoute(GameState state, PlayerId owner, MapPosition from, MapPosition to) =>
        from == to ? new CaravanRoute(0, 1)
        : Search(state, from, to, p => CanPass(state, owner, p), int.MaxValue) is { } cost ? new CaravanRoute(cost, Days(cost))
        : null;

    /// <summary>How many caravans may come to the town at once: <see cref="MaxCaravans"/>, <see cref="GovernedMaxCaravans"/> with a governor.</summary>
    public static int Limit(GameState state, Town town) => LimitForGovernor(StewardshipRules.GovernorOf(state, town) is not null);

    internal static int LimitForGovernor(bool governed) => governed ? GovernedMaxCaravans : MaxCaravans;

    /// <summary>Whether another caravan may be ordered or sent to the town; null when it may.</summary>
    public static KeyedLine? CheckLimit(GameState state, Town town) =>
        Queue(state, town).Count >= Limit(state, town)
            ? KeyedLine.Of("refusal.caravan.limit", ("town", town.Name), ("limit", Limit(state, town)))
            : null;

    /// <summary>The owner's flagged resource providers the town's caravan lists: within its raw reach, by id (ADR-079, TOWN-9).</summary>
    public static IReadOnlyList<ResourceProvider> Providers(GameState state, Town town, RouteView view = RouteView.Full) =>
        town.Owner is not { } owner ? [] : InRawReach(state, town, state.ObjectsOf<ResourceProvider>().Where(p => p.Owner == owner), view);

    public static CaravanPreview PreviewFetch(GameState state, Town town, ResourceProvider provider)
    {
        var estimate = Estimate(state, provider, town);
        return estimate with { Refusal = CheckFetch(state, town, provider, estimate) };
    }

    /// <summary>Whether the town may send a caravan for what waits at the provider; null when it may.</summary>
    public static KeyedLine? CheckFetch(GameState state, Town town, ResourceProvider provider) => CheckFetch(state, town, provider, null);

    private static KeyedLine? CheckFetch(GameState state, Town town, ResourceProvider provider, CaravanPreview? estimate)
    {
        if (town.Level(BuiltInBuildings.Caravan) < 1)
        {
            return KeyedLine.Of("refusal.caravan.none", ("town", town.Name));
        }

        if (provider.Owner is null || provider.Owner != town.Owner)
        {
            return KeyedLine.Of("refusal.caravan.not-yours", ("source", provider.Definition.Name));
        }

        if (provider.Stored.IsEmpty)
        {
            return KeyedLine.Of("refusal.caravan.nothing-waits", ("source", provider.Definition.Name));
        }

        if (!state.GetPlayer(town.Owner!.Value).Resources.CanAfford(ResourceCaravanCost))
        {
            return KeyedLine.Of("refusal.caravan.price", ("price", ResourceProviderRules.Line(ResourceCaravanCost)));
        }

        return CheckRoute(state, provider, town, estimate);
    }

    /// <summary>
    /// The distance a caravan's reach is measured in (every step at the plain cost), or null when it is beyond
    /// <see cref="MaxReach"/> or there is no way. With an <paramref name="owner"/> only open routes count; without one hostile
    /// heroes, monsters and guards are ignored (the raw distance).
    /// </summary>
    public static int? Distance(GameState state, PlayerId? owner, MapPosition from, MapPosition to) =>
        Search(state, from, to, owner is { } player ? p => CanPass(state, player, p) : p => CanPassRaw(state, p), MaxReach);

    /// <summary>Whether a source is within the caravan's raw reach of a town: the town lists it at all (ADR-073).</summary>
    public static bool InReach(GameState state, MapObject source, Town town) => Distance(state, null, source.VisitPosition, town.VisitPosition) is not null;

    /// <summary>The owner's map dwellings the town's caravan lists: within its raw reach, by id.</summary>
    public static IReadOnlyList<CreatureDwelling> Dwellings(GameState state, Town town, RouteView view = RouteView.Full) =>
        town.Owner is not { } owner ? [] : InRawReach(state, town, state.ObjectsOf<CreatureDwelling>().Where(d => d.Owner == owner), view);

    /// <summary>
    /// The town's caravan queue (ADR-073): the caravans coming to it, those on their way first (fewest days left, then the order
    /// they were sent), then those waiting at the gates for room in the garrison.
    /// </summary>
    public static IReadOnlyList<Caravan> Queue(GameState state, Town town) =>
        state.Caravans.Where(c => c.Destination == town.Id && c.Owner == town.Owner)
            .OrderBy(c => c.DaysLeft == 0).ThenBy(c => c.DaysLeft).ThenBy(c => c.Id).ToList();

    /// <summary>
    /// Open route from a source's entrance to a town's entrance, within <see cref="MaxReach"/>; null refusal text otherwise via
    /// <paramref name="refusal"/>. An open route within the reach is the cheapest open route of all and puts the source within the raw reach
    /// (every tile it passes is free of blocking terrain and objects), so one search answers both unless there is none.
    /// </summary>
    public static CaravanRoute? RouteBetween(GameState state, MapObject source, Town destination, out KeyedLine? refusal)
    {
        if (Distance(state, destination.Owner!.Value, source.VisitPosition, destination.VisitPosition) is { } cost)
        {
            refusal = null;
            return new CaravanRoute(cost, Days(cost));
        }

        refusal = !InReach(state, source, destination)
            ? KeyedLine.Of("refusal.caravan.beyond-reach", ("source", source.Definition.Name), ("town", destination.Name), ("points", MaxReach))
            : KeyedLine.Of("refusal.caravan.no-open-route", ("source", source.Definition.Name), ("town", destination.Name));
        return null;
    }

    /// <summary>Whether the town may hire <paramref name="count"/> creatures from the dwelling; null when it may.</summary>
    public static KeyedLine? CheckOrder(GameState state, Town town, CreatureDwelling dwelling, int count) =>
        CheckOrder(state, town, dwelling, count, null);

    public static CaravanPreview PreviewOrder(GameState state, Town town, CreatureDwelling dwelling)
    {
        var estimate = Estimate(state, dwelling, town);
        return estimate with { Refusal = CheckOrder(state, town, dwelling, 1, estimate) };
    }

    private static KeyedLine? CheckOrder(GameState state, Town town, CreatureDwelling dwelling, int count, CaravanPreview? estimate)
    {
        if (town.Level(BuiltInBuildings.Caravan) < 1)
        {
            return KeyedLine.Of("refusal.caravan.none", ("town", town.Name));
        }

        if (dwelling.Owner is null || dwelling.Owner != town.Owner)
        {
            return KeyedLine.Of("refusal.caravan.not-yours", ("source", dwelling.Definition.Name));
        }

        if (estimate is null && !InReach(state, dwelling, town))
        {
            return KeyedLine.Of("refusal.caravan.dwelling-beyond-reach", ("source", dwelling.Definition.Name), ("town", town.Name), ("points", MaxReach));
        }

        var available = dwelling.Available ?? 0;
        if (count < 1 || count > available)
        {
            return KeyedLine.Plural("refusal.caravan.dwelling-count", available);
        }

        var creature = state.Creatures.Get(dwelling.Creature);
        if (!town.Garrison.CanAccept(creature.Id))
        {
            return KeyedLine.Of("refusal.caravan.no-slot-for", ("town", town.Name), ("creature", creature.Name));
        }

        if (!state.GetPlayer(town.Owner!.Value).Resources.CanAfford(TownRules.RecruitCost(state, town, creature, count)))
        {
            return KeyedLine.Of("refusal.not-enough-for", ("amount", count), ("creature", creature.Name));
        }

        return CheckRoute(state, dwelling, town, estimate);
    }

    /// <summary>Whether troops of <paramref name="from"/>'s garrison slot may be sent to another own town; null when they may.</summary>
    public static KeyedLine? CheckSend(GameState state, Town from, int slot, Town to, int? count) =>
        CheckSend(state, from, slot, to, count, null);

    public static CaravanPreview PreviewSend(GameState state, Town from, int slot, Town to)
    {
        var estimate = Estimate(state, from, to);
        return estimate with { Refusal = CheckSend(state, from, slot, to, null, estimate) };
    }

    private static KeyedLine? CheckSend(GameState state, Town from, int slot, Town to, int? count, CaravanPreview? estimate)
    {
        if (from.Level(BuiltInBuildings.Caravan) < 1)
        {
            return KeyedLine.Of("refusal.caravan.none", ("town", from.Name));
        }

        if (to.Owner is null || to.Owner != from.Owner || to == from)
        {
            return KeyedLine.Of("refusal.caravan.own-town");
        }

        var stack = Armies.Army.IsValidSlot(slot) ? from.Garrison[slot] : null;
        if (stack is null)
        {
            return KeyedLine.Of("refusal.slot-empty");
        }

        if (count is { } n && (n < 1 || n > stack.Count))
        {
            return KeyedLine.Plural("refusal.stack-count", stack.Count);
        }

        if (!to.Garrison.CanAccept(stack.Creature))
        {
            return KeyedLine.Of("refusal.caravan.no-slot", ("town", to.Name));
        }

        return CheckRoute(state, from, to, estimate);
    }

    private static KeyedLine? CheckRoute(GameState state, MapObject source, Town town, CaravanPreview? estimate)
    {
        if (estimate is not null)
        {
            return estimate.Refusal ?? CheckLimit(state, town);
        }

        RouteBetween(state, source, town, out var refusal);
        return refusal ?? CheckLimit(state, town);
    }

    /// <summary>Unknown ground is assumed open for the estimate. Only a dispatch tests the actual route.</summary>
    private static CaravanPreview Estimate(GameState state, MapObject source, Town town)
    {
        var owner = town.Owner!.Value;
        var map = RouteMap.Of(state, owner, RouteView.Owner);
        var cost = Search(state, source.VisitPosition, town.VisitPosition, p => KnownPassage(map, owner, p, raw: false), MaxReach);
        return cost is { } distance ? new(new CaravanRoute(distance, Days(distance)), null)
            : new(null, KeyedLine.Of("refusal.caravan.no-known-route", ("source", source.Definition.Name), ("town", town.Name)));
    }

    private static bool KnownPassage(RouteMap map, PlayerId owner, MapPosition position, bool raw)
    {
        var state = map.State;
        var cell = map.CellAt(position);
        if (cell is { Cell: FootprintCell.Blocked or FootprintCell.Adjacent } ||
            (state.Fog.IsExplored(owner, position) && MovementRules.CheckGround(state, position) != MoveResult.Moved))
        {
            return false;
        }

        if (raw)
        {
            return true;
        }

        if (map.IsGuarded(position) || (cell is { } known && MapObjectKinds.Get(known.Kind).Entrance == MapObjectKinds.EntranceRole.Guard))
        {
            return false;
        }

        return state.HeroAt(position) is not { } hero || !state.CanSee(owner, hero) || !state.AreEnemies(owner, hero.Owner);
    }

    /// <summary>
    /// The sources the town's caravan lists (ADR-073), by id: one flood of the raw reach from the town's entrance answers for all of them.
    /// Steps cost the same both ways and a search checks neither the tile it starts from nor the one it looks for, so a source is within the
    /// reach exactly when it stands on the town's entrance or next to a tile the flood reached (the entrance too) with a step to spare.
    /// </summary>
    private static List<T> InRawReach<T>(GameState state, Town town, IEnumerable<T> candidates, RouteView view) where T : MapObject
    {
        var sources = candidates.OrderBy(s => s.Id.Value).ToList();
        if (sources.Count == 0)
        {
            return sources;
        }

        var start = town.VisitPosition;
        var owner = town.Owner!.Value;
        var map = RouteMap.Of(state, owner, view);
        Search(state, start, null, view == RouteView.Owner ? p => KnownPassage(map, owner, p, raw: true) : p => CanPassRaw(state, p), MaxReach);
        var area = SearchArea.Current;
        return sources.Where(s => s.VisitPosition == start || Steps.Any(step =>
            area.CostAt(s.VisitPosition.Offset(step.Dx, step.Dy)) is var cost && cost != int.MaxValue && cost + step.Cost <= MaxReach)).ToList();
    }

    /// <summary>
    /// Dijkstra over the tiles of <paramref name="from"/>'s level; the target may be entered even when it would not pass. Null beyond
    /// <paramref name="limit"/>, which keeps the search within a square around <paramref name="from"/> (no step costs less than the plain
    /// one). Without a target it floods everything within the limit and leaves the costs in <see cref="SearchArea.Current"/>.
    /// </summary>
    private static int? Search(GameState state, MapPosition from, MapPosition? to, Func<MapPosition, bool> canPass, int limit)
    {
        WorkCounters.CaravanSearch();
        var map = state.Map;
        if (!map.Contains(from))
        {
            return null;
        }

        var area = SearchArea.Current;
        area.Start(map, from, limit / TerrainCatalog.NativeCost);
        if (to is { } target && !area.Contains(target))
        {
            return null;
        }

        area.Lower(from, 0);
        while (area.Next(out var position, out var cost))
        {
            if (position == to)
            {
                return cost;
            }

            foreach (var (dx, dy, stepCost) in Steps)
            {
                var next = position.Offset(dx, dy);
                var candidate = cost + stepCost;
                if (candidate <= limit && area.Contains(next) && candidate < area.CostAt(next) && (next == to || canPass(next)))
                {
                    area.Lower(next, candidate);
                }
            }
        }

        return null;
    }

    /// <summary>The eight steps (<see cref="DirectionExtensions.All"/>) with their plain cost.</summary>
    private static readonly (int Dx, int Dy, int Cost)[] Steps =
        DirectionExtensions.All.Select(d => (d.ToOffset().Dx, d.ToOffset().Dy, PlainStep(d))).ToArray();

    /// <summary>
    /// A caravan search's working memory, one per thread and reused (a search allocates nothing once it has grown): the cost and the closed
    /// mark of each tile of the square it searches, valid for the search whose generation they carry, so nothing is cleared in between.
    /// </summary>
    private sealed class SearchArea
    {
        [ThreadStatic]
        private static SearchArea? _current;

        private readonly PriorityQueue<int, int> _open = new();
        private int[] _cost = [];
        private int[] _reached = [];
        private int[] _closed = [];
        private int _generation;
        private int _left, _top, _width, _height, _level;

        public static SearchArea Current => _current ??= new SearchArea();

        /// <summary>Starts a search of the tiles within <paramref name="radius"/> steps of <paramref name="from"/> on its level.</summary>
        public void Start(AdventureMap map, MapPosition from, int radius)
        {
            _left = Math.Max(0, from.X - Math.Min(radius, map.Width));
            _top = Math.Max(0, from.Y - Math.Min(radius, map.Height));
            _width = Math.Min(map.Width - 1, from.X + Math.Min(radius, map.Width)) - _left + 1;
            _height = Math.Min(map.Height - 1, from.Y + Math.Min(radius, map.Height)) - _top + 1;
            _level = from.Level;
            if (_cost.Length < _width * _height)
            {
                _cost = new int[_width * _height];
                _reached = new int[_cost.Length];
                _closed = new int[_cost.Length];
                _generation = 0;
            }
            else if (_generation == int.MaxValue)
            {
                Array.Clear(_reached);
                Array.Clear(_closed);
                _generation = 0;
            }

            _generation++;
            _open.Clear();
        }

        public bool Contains(MapPosition p) =>
            p.Level == _level && p.X >= _left && p.X < _left + _width && p.Y >= _top && p.Y < _top + _height;

        /// <summary>The tile's cost so far in this search; <see cref="int.MaxValue"/> when it has not been reached or lies outside.</summary>
        public int CostAt(MapPosition p) => Contains(p) && _reached[Node(p)] == _generation ? _cost[Node(p)] : int.MaxValue;

        /// <summary>Gives a tile within the square a lower cost and queues it.</summary>
        public void Lower(MapPosition p, int cost)
        {
            var node = Node(p);
            _cost[node] = cost;
            _reached[node] = _generation;
            _open.Enqueue(node, cost);
        }

        /// <summary>Closes the cheapest open tile and gives it with its cost; false when none is left.</summary>
        public bool Next(out MapPosition position, out int cost)
        {
            while (_open.TryDequeue(out var node, out _))
            {
                if (_closed[node] == _generation)
                {
                    continue;
                }

                _closed[node] = _generation;
                position = new MapPosition(_left + (node % _width), _top + (node / _width), _level);
                cost = _cost[node];
                return true;
            }

            position = default;
            cost = 0;
            return false;
        }

        private int Node(MapPosition p) => ((p.Y - _top) * _width) + p.X - _left;
    }

    internal static int Days(int cost) => Math.Max(1, (cost + DailyMovement - 1) / DailyMovement);

    private static int PlainStep(Direction direction) =>
        direction.IsDiagonal() ? MovementRules.DiagonalCost(TerrainCatalog.NativeCost) : TerrainCatalog.NativeCost;

    /// <summary>Whether a tile is free of blocking terrain and objects: the raw reach's way.</summary>
    private static bool CanPassRaw(GameState state, MapPosition position) => MovementRules.CheckTile(state, position) == MoveResult.Moved;

    private static bool CanPass(GameState state, PlayerId owner, MapPosition position)
    {
        if (!CanPassRaw(state, position) || state.IsGuarded(position))
        {
            return false;
        }

        if (state.ObjectCellAt(position)?.Object is MonsterGuard)
        {
            return false;
        }

        return state.HeroAt(position) is not { } hero || !state.AreEnemies(owner, hero.Owner);
    }
}
