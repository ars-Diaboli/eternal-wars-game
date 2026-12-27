using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;

namespace EternalWars.Core.Generation;

/// <summary>
/// Stage 5 of the generator (ADR-064): roads, user rules (RMG-4). Every zone has a <b>hub</b>, its first town's entrance or, without a
/// town, the free tile nearest its middle. A road joins:
/// <list type="bullet">
/// <item>every other town of the zone to the hub;</item>
/// <item>every passage of a connection to the hubs of both zones, so the zones are joined by road;</item>
/// <item>with <see cref="TemplateRoads.Gates"/>, every gate of a zone that has a town to the hub;</item>
/// <item>for each resource in <see cref="TemplateRoads.Mines"/>, the mine of that resource closest to the hub, in zones with a town.</item>
/// </list>
/// Roads take the cheapest way over walkable ground (8 ways; existing road is cheaper, so roads merge) and never cross an object's
/// body. Runs after towns and mines and before treasure, which then keeps off the road (<see cref="GeneratedMap.Fits"/>). Deterministic, no random draws.
/// </summary>
public static class RoadPlacer
{
    private const int Straight = 10;
    private const int Diagonal = 14;
    private const int OnRoad = 4;
    private const int Guide = OnRoad - 1;
    internal const int MaxGradeCost = 12;

    // A ridge or a steep step can justify a detour, but a necessary pass always stays available.
    internal static int GradeCost(int from, int to, int rise) =>
        Math.Min(MaxGradeCost, Math.Abs(to - from) / 12 + Math.Max(0, rise - 20) / 9);

    public static void Place(MapTemplate template, GeneratedMap map)
    {
        ArgumentNullException.ThrowIfNull(template);
        ArgumentNullException.ThrowIfNull(map);
        if (map.Layout.ZoneIds.Count != template.Zones.Count)
        {
            throw new ArgumentException("The map was not made from this template.", nameof(map));
        }

        var roads = template.Roads;
        if (!roads.Enabled || roads.Type == RoadType.None)
        {
            return;
        }

        var blocked = map.Objects.SelectMany(o => o.OccupiedCells().Where(c => c.Cell == FootprintCell.Blocked ||
            (c.Cell == FootprintCell.Adjacent && !o.Definition.IsRemovable))).Select(c => c.Position).ToHashSet();
        var hubs = new MapPosition?[template.Zones.Count];
        for (var zone = 0; zone < template.Zones.Count; zone++)
        {
            hubs[zone] = Hub(map, zone, blocked);
        }

        var search = new Search(map, blocked);

        foreach (var zone in Enumerable.Range(0, template.Zones.Count))
        {
            if (hubs[zone] is not { } hub)
            {
                continue;
            }

            var towns = map.Towns.Where(t => t.Zone == zone).ToList();
            foreach (var town in towns.Skip(1))
            {
                if (!Lay(map, roads.Type, search, town.Town.VisitPosition, hub))
                {
                    map.Problem(Texts.Line("gen.road.town", ("zone", template.Zones[zone].Id), ("at", town.Town.VisitPosition)));
                }
            }

            if (towns.Count == 0)
            {
                continue;
            }

            if (roads.Gates)
            {
                foreach (var gate in map.Objects.OfType<TwoWayGate>().Where(g => ZoneOf(map, g.VisitPosition) == zone))
                {
                    if (!Lay(map, roads.Type, search, gate.VisitPosition, hub))
                    {
                        map.Problem(Texts.Line("gen.road.gate", ("zone", template.Zones[zone].Id), ("at", gate.VisitPosition)));
                    }
                }
            }

            foreach (var resource in roads.Mines)
            {
                var closest = map.Objects.OfType<Mine>().Where(m => m.Resource == resource && ZoneOf(map, m.VisitPosition) == zone)
                    .OrderBy(m => Distance(m.VisitPosition, hub)).ThenBy(m => m.Id.Value).FirstOrDefault();
                if (closest is not null && !Lay(map, roads.Type, search, closest.VisitPosition, hub))
                {
                    map.Problem(Texts.Line(
                        "gen.road.mine", ("resource", resource.NameInSentence()), ("zone", template.Zones[zone].Id), ("at", closest.VisitPosition)));
                }
            }
        }

        foreach (var passage in map.Passages.Where(p => p.Tiles.Count > 0))
        {
            foreach (var zone in new[] { passage.ZoneA, passage.ZoneB })
            {
                if (hubs[zone] is { } hub && !Lay(map, roads.Type, search, passage.Anchor, hub))
                {
                    map.Problem(Texts.Line("gen.road.passage", ("connection", passage.Connection + 1), ("at", passage.Anchor)));
                }
            }
        }
    }

    private static int ZoneOf(GeneratedMap map, MapPosition p) => map.Layout.ZoneAt(p.X, p.Y, p.Level);

    private static int Distance(MapPosition a, MapPosition b) => Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));

    /// <summary>The zone's first town's entrance, else the walkable tile of the zone nearest its middle; null for a zone with no ground.</summary>
    private static MapPosition? Hub(GeneratedMap map, int zone, HashSet<MapPosition> blocked)
    {
        if (map.Towns.FirstOrDefault(t => t.Zone == zone) is { } town)
        {
            return town.Town.VisitPosition;
        }

        var tiles = map.Layout.Tiles(zone).Select(t => new MapPosition(t.X, t.Y, t.Level)).Where(t => Walkable(map, blocked, t)).ToList();
        if (tiles.Count == 0)
        {
            return null;
        }

        var cx = tiles.Average(t => t.X);
        var cy = tiles.Average(t => t.Y);
        return tiles.OrderBy(t => ((t.X - cx) * (t.X - cx)) + ((t.Y - cy) * (t.Y - cy))).ThenBy(t => t.Y).ThenBy(t => t.X).First();
    }

    private static bool Walkable(GeneratedMap map, HashSet<MapPosition> blocked, MapPosition p) =>
        map.Map.Contains(p) && map.Map.GetTerrain(p) != TerrainPainter.WallTerrain && map.Terrains.IsPassable(map.Map.GetTerrain(p)) && !blocked.Contains(p);

    /// <summary>
    /// Paints a road along the cheapest way from <paramref name="from"/> to <paramref name="to"/> (both included); false when there is no way,
    /// which the caller lists as a problem.
    /// </summary>
    private static bool Lay(GeneratedMap map, RoadType type, Search search, MapPosition from, MapPosition to)
    {
        if (Way(search, from, to) is not { } way)
        {
            return false;
        }

        foreach (var tile in way)
        {
            map.AddRoad(tile, type);
        }

        return true;
    }

    /// <summary>
    /// A* on the level's flat arrays (ADR-537, ADR-637). Add the change in Chebyshev distance times Guide to each
    /// step. This telescopes to the same constant for every route between two points. Even a step towards the goal
    /// on a road costs one, so the current bucket never receives a new tile while being emptied. Ties use row and column.
    /// </summary>
    private static List<MapPosition>? Way(Search search, MapPosition from, MapPosition to)
    {
        // The search starts at the destination site. A road may end at its door, never pass through it.
        if (from.Level != to.Level || !search.CanStart(from) || !search.Walkable(to))
        {
            return null;
        }

        var level = search.Begin(from.Level);
        Counters.Searches++;
        var (width, height, walkable, buckets) = (search.Width, search.Height, level.Walkable, search.Buckets);
        var (start, goal) = ((from.Y * width) + from.X, (to.Y * width) + to.X);
        level.Reach(start, 0, -1);
        buckets[0].Add(start);
        for (var (cost, waiting) = (0, 1); waiting > 0; cost++)
        {
            var bucket = buckets[cost % buckets.Length];
            waiting -= bucket.Count;
            bucket.Sort();
            foreach (var current in bucket)
            {
                if (cost > level.CostAt(current))
                {
                    continue;
                }

                Counters.Settled++;
                if (current == goal)
                {
                    var way = new List<MapPosition> { to };
                    for (var at = level.ParentAt(current); at >= 0; at = level.ParentAt(at))
                    {
                        way.Add(new MapPosition(at % width, at / width, from.Level));
                    }

                    return way;
                }

                var (x, y) = (current % width, current / width);
                var remaining = Math.Max(Math.Abs(x - to.X), Math.Abs(y - to.Y));
                foreach (var (dx, dy) in Neighbours.Eight)
                {
                    var (nx, ny) = (x + dx, y + dy);
                    var next = (ny * width) + nx;
                    if ((uint)nx >= (uint)width || (uint)ny >= (uint)height || !walkable[next])
                    {
                        continue;
                    }

                    var step = search.Road(nx, ny, from.Level) ? OnRoad : (dx != 0 && dy != 0 ? Diagonal : Straight)
                        + GradeCost(level.Elevations[current], level.Elevations[next], level.Rises[next]);
                    var distance = Math.Max(Math.Abs(nx - to.X), Math.Abs(ny - to.Y));
                    var total = cost + step + Guide * (distance - remaining);
                    if (!level.Seen(next) || total < level.CostAt(next))
                    {
                        level.Reach(next, total, current);
                        buckets[total % buckets.Length].Add(next);
                        waiting++;
                    }
                }
            }

            bucket.Clear();
        }

        return null;
    }

    /// <summary>The road searches run and the tiles they settled on this thread (diagnostics and tests; the roads never read them).</summary>
    internal static class Counters
    {
        [ThreadStatic]
        private static long _searches;

        [ThreadStatic]
        private static long _settled;

        public static long Searches { get => _searches; set => _searches = value; }

        public static long Settled { get => _settled; set => _settled = value; }
    }

    /// <summary>
    /// The roads' search state for one map: per level which tiles a road may cross (worked out when first searched, the objects and terrain not
    /// changing while roads are laid), each tile's best cost and parent, valid where its stamp is the current search's; and the buckets, reused.
    /// </summary>
    private sealed class Search(GeneratedMap map, HashSet<MapPosition> blocked)
    {
        private readonly Level?[] _levels = new Level?[map.Map.Levels];

        public int Width { get; } = map.Map.Width;

        public int Height { get; } = map.Map.Height;

        /// <summary>The tiles waiting, by cost: one bucket more than the dearest step, so a bucket in use is never one a step reaches.</summary>
        public List<int>[] Buckets { get; } = [.. Enumerable.Range(0, Diagonal + MaxGradeCost + Guide + 1).Select(_ => new List<int>())];

        public bool Walkable(MapPosition p) => RoadPlacer.Walkable(map, blocked, p);

        public bool CanStart(MapPosition p) => Walkable(p) || (map.Map.Contains(p) && map.CellAt(p) == FootprintCell.Adjacent);

        public bool Road(int x, int y, int level) => map.Map.GetRoad(new MapPosition(x, y, level)) != RoadType.None;

        /// <summary>Starts a search on the level: the buckets emptied, every tile unseen.</summary>
        public Level Begin(int level)
        {
            Array.ForEach(Buckets, b => b.Clear());
            var state = _levels[level] ??= new Level(this, level, map.Geography);
            state.Next();
            return state;
        }

        public sealed class Level
        {
            private readonly int[] _cost;
            private readonly int[] _parent;
            private readonly int[] _stamp;
            private int _current;

            public Level(Search search, int level, Geography geography)
            {
                var (width, height) = (search.Width, search.Height);
                (_cost, _parent, _stamp, Walkable) = (new int[width * height], new int[width * height], new int[width * height], new bool[width * height]);
                Elevations = new int[width * height];
                Rises = new int[width * height];
                for (var y = 0; y < height; y++)
                {
                    for (var x = 0; x < width; x++)
                    {
                        var p = new MapPosition(x, y, level);
                        var i = y * width + x;
                        Walkable[i] = search.Walkable(p);
                        Elevations[i] = geography.Height(p);
                        Rises[i] = geography.At(p).Rise;
                    }
                }
            }

            public bool[] Walkable { get; }
            public int[] Elevations { get; }
            public int[] Rises { get; }

            public void Next() => _current++;

            public bool Seen(int tile) => _stamp[tile] == _current;

            public int CostAt(int tile) => _cost[tile];

            public int ParentAt(int tile) => _parent[tile];

            public void Reach(int tile, int cost, int parent)
            {
                _stamp[tile] = _current;
                _cost[tile] = cost;
                _parent[tile] = parent;
            }
        }
    }
}
