using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;

namespace EternalWars.Core.Generation;

/// <summary>
/// Stage 5c of the generator (ADR-416): the free paths of each zone, which later objects keep off and scenery never fills, so whatever
/// <see cref="ObstacleFiller"/> fills, every object stays reachable. <see cref="Lay"/> runs after the roads:
/// <list type="bullet">
/// <item><b>Nodes</b>: the zone's tile of every passage nearest its middle, the middle of a zone without a town, and waypoints spread
/// over the zone at least <see cref="Spacing"/> apart and as far from every entrance (drawn from the <c>paths</c> stream of the zone).
/// The entrances are no nodes: a visit ends a hero's move, so ways must never meet at one. Each entrance already in the zone (towns,
/// mines, piles, gates, portals) gets a spur to the nearest path tile, as later ones do in <see cref="Join"/>.</item>
/// <item><b>Edges</b>: a minimum spanning tree over the nodes by walking cost, plus one in <see cref="ExtraEdgeOdds"/> of the other pairs
/// of nodes whose areas touch (every tile's area is its nearest node's), so the zone has loops. Each edge is the cheapest way over the
/// zone's open ground (8 ways, through guards, never through an entrance; a road is cheaper, so paths join the roads). The nodes are path
/// tiles too, so a zone with one node has a network of one tile.</item>
/// <item><b>Width</b>: one tile; the roads are paths too, two tiles wide (each road tile and the tile east of it, else south).</item>
/// <item><b>One network</b>: a piece of the paths the tree does not reach (a road's stretch through a corner of the zone) is joined to the
/// rest by the cheapest way over open ground, so no entrance's spur ends on a piece the filler could cut off.</item>
/// <item><b>Mirrored zones</b> (ADR-117): every choice (the waypoints' order, the nodes' order, ties between ways) goes by a tile's place in
/// the frame of the first zone of its mirror cycle (<see cref="ZoneLayout.Unmirror"/>), and mirrored zones draw the same numbers, so their
/// paths are images of each other wherever their objects are.</item>
/// </list>
/// <see cref="Join"/> runs after the treasure and the obelisks: every object of the zone without a path tile beside its entrance gets a
/// spur to the nearest path. A zone without obstacles gets no paths. Deterministic from the seed.
/// </summary>
public static class ZonePaths
{
    /// <summary>One in this many of the pairs of nodes whose areas touch, not joined by the tree, gets an edge of its own (a loop).</summary>
    public const int ExtraEdgeOdds = 6;

    private const int Straight = 10;
    private const int Diagonal = 14;
    private const int OnRoad = 4;
    private const int Unreached = int.MaxValue;

    /// <summary>How far apart the waypoints are at least, by the zone's obstacle density (Chebyshev tiles; placeholders).</summary>
    public static int Spacing(ObstacleDensity density) => density switch
    {
        ObstacleDensity.Dense => 10,
        ObstacleDensity.Normal => 8,
        _ => 6,
    };

    public static void Lay(MapTemplate template, GeneratedMap map, ulong seed)
    {
        Check(template, map);
        var streams = new SeedStreams(seed);
        var grid = new Grid(map);
        for (var zone = 0; zone < template.Zones.Count; zone++)
        {
            var density = template.Zones[zone].Obstacles;
            if (density != ObstacleDensity.None)
            {
                LayZone(map, grid, zone, Spacing(density), streams.For("paths", template.RollZone(zone)));
            }
        }
    }

    /// <summary>Gives every object of a zone with paths whose entrance has no path tile beside it a spur to the nearest path tile.</summary>
    public static void Join(MapTemplate template, GeneratedMap map)
    {
        Check(template, map);
        var grid = new Grid(map);
        for (var zone = 0; zone < template.Zones.Count; zone++)
        {
            if (template.Zones[zone].Obstacles == ObstacleDensity.None)
            {
                continue;
            }

            var tiles = grid.Load(map, zone);
            if (!tiles.Any(map.IsPath))
            {
                grid.Clear(tiles);
                continue;
            }

            var monsters = MonsterCells(map);
            foreach (var entrance in Entrances(map, zone).Where(e => !Around(e).Any(map.IsPath)).ToList())
            {
                Spur(map, grid, monsters, entrance);
            }

            grid.Clear(tiles);
        }
    }

    private static void Check(MapTemplate template, GeneratedMap map)
    {
        ArgumentNullException.ThrowIfNull(template);
        ArgumentNullException.ThrowIfNull(map);
        if (map.Layout.ZoneIds.Count != template.Zones.Count)
        {
            throw new ArgumentException("The map was not made from this template.", nameof(map));
        }
    }

    /// <summary>The entrances of the zone's objects other than scenery and guards, in the order they were placed.</summary>
    private static IEnumerable<MapPosition> Entrances(GeneratedMap map, int zone) =>
        map.Objects.Where(o => o.Kind is not (MapObjectKind.Scenery or MapObjectKind.Monster) && o.Footprint.HasVisit
                               && map.Layout.ZoneAt(o.VisitPosition.X, o.VisitPosition.Y, o.VisitPosition.Level) == zone)
            .Select(o => o.VisitPosition);

    private static void LayZone(GeneratedMap map, Grid grid, int zone, int spacing, GameRandom random)
    {
        var tiles = grid.Load(map, zone);
        var frame = new Frame(map.Layout, zone);
        // The entrances are no nodes: a visit ends a hero's move, so an entrance where ways met would cut off what lies beyond it once
        // the filler closes the ground around the paths. Each gets a spur onto the network instead; the waypoints keep away from them.
        var entrances = Entrances(map, zone).ToList();
        var nodes = new List<MapPosition>();
        void Node(MapPosition p)
        {
            if (grid.Local(p) >= 0 && !nodes.Contains(p))
            {
                nodes.Add(p);
            }
        }

        foreach (var passage in map.Passages.Where(p => p.Tiles.Count > 0))
        {
            var inZone = passage.Tiles.Where(t => grid.Local(t) >= 0).OrderBy(t => Chebyshev(t, passage.Anchor)).ThenBy(frame.Key).ToList();
            if (inZone.Count > 0)
            {
                Node(inZone[0]);
            }
        }

        var open = tiles.Where(map.IsFree).ToList();
        if (open.Count == 0)
        {
            grid.Clear(tiles);
            return;
        }

        if (!map.Towns.Any(t => t.Zone == zone))
        {
            var (cx, cy) = (open.Average(t => t.X), open.Average(t => t.Y));
            Node(open.OrderBy(t => Math.Round(((t.X - cx) * (t.X - cx)) + ((t.Y - cy) * (t.Y - cy)), 6)).ThenBy(frame.Key).First());
        }

        // The waypoints in an order drawn per tile of the first zone's frame, so a mirrored zone draws its images. A tile is taken when no node
        // or entrance on its level is nearer than the spacing: each one marks the zone's tiles it keeps a waypoint from (ADR-537).
        var near = new bool[tiles.Count];
        void Keep(MapPosition n)
        {
            for (var dy = 1 - spacing; dy < spacing; dy++)
            {
                for (var dx = 1 - spacing; dx < spacing; dx++)
                {
                    if (grid.Local(n.Offset(dx, dy)) is var local and >= 0)
                    {
                        near[local] = true;
                    }
                }
            }
        }

        nodes.ForEach(Keep);
        entrances.ForEach(Keep);
        var salt = random.NextUInt64();
        foreach (var tile in open.OrderBy(t => Mix(salt, frame.Key(t))))
        {
            if (!near[grid.Local(tile)])
            {
                nodes.Add(tile);
                Keep(tile);
            }
        }

        if (nodes.Count == 0)
        {
            Node(open.OrderBy(frame.Key).First()); // a small zone: its network is one tile, which the spurs join
        }

        nodes.Sort((a, b) => frame.Key(a).CompareTo(frame.Key(b)));

        // Every tile goes to its nearest node (one search from all of them); two nodes whose areas touch are a candidate edge, its cost
        // the cheapest way over that border. A minimum spanning tree of these candidates is one of all the nodes' walking costs
        // (Mehlhorn 1988), at the cost of one search instead of one per node.
        var walkable = new bool[tiles.Count];
        var monsters = MonsterCells(map);
        var isNode = nodes.ToHashSet();
        for (var i = 0; i < tiles.Count; i++)
        {
            walkable[i] = map.IsFree(tiles[i]) || monsters.Contains(tiles[i]) || isNode.Contains(tiles[i]);
        }

        var (distance, parent, owner) = Areas(map, grid, frame, tiles, walkable, nodes);
        var candidates = Borders(map, grid, frame, tiles, walkable, distance, owner);
        foreach (var node in nodes.Where(map.IsFree))
        {
            map.AddPath(node);
        }

        var groups = Enumerable.Range(0, nodes.Count).ToArray();
        int Group(int n) => groups[n] == n ? n : groups[n] = Group(groups[n]);
        foreach (var edge in candidates)
        {
            var (a, b) = (Group(edge.A), Group(edge.B));
            if (a != b)
            {
                groups[a] = b;
                Path(map, tiles, parent, edge);
            }
            else if (random.Next(ExtraEdgeOdds) == 0)
            {
                Path(map, tiles, parent, edge); // a loop
            }
        }

        foreach (var road in tiles.Where(map.IsRoad).Where(map.IsFree)) // not a road's end on an entrance
        {
            map.AddPath(road);
            foreach (var beside in new[] { frame.Beside(road, 1, 0), frame.Beside(road, 0, 1) }.Where(t => grid.Local(t) >= 0 && map.IsFree(t) && !map.IsRoad(t)).Take(1))
            {
                map.AddPath(beside);
            }
        }

        JoinPieces(map, frame, tiles, monsters);
        foreach (var entrance in entrances.Where(e => !Around(e).Any(map.IsPath)))
        {
            Spur(map, grid, monsters, entrance);
        }

        grid.Clear(tiles);
    }

    /// <summary>
    /// Joins every piece of the zone's paths to another until they are one (or a piece has no way out): the piece whose first tile comes first
    /// in the first zone's frame, by the fewest steps over the zone's free ground (through guards) to a path tile of another piece.
    /// </summary>
    private static void JoinPieces(GeneratedMap map, Frame frame, List<MapPosition> tiles, HashSet<MapPosition> monsters)
    {
        var zone = new HashSet<MapPosition>(tiles);
        var stuck = new HashSet<MapPosition>();
        while (true)
        {
            var pieces = Pieces(tiles.Where(map.IsPath).ToHashSet());
            if (pieces.Count <= 1)
            {
                return;
            }

            var piece = pieces.Where(p => !p.Overlaps(stuck)).OrderBy(p => p.Min(frame.Key)).FirstOrDefault();
            if (piece is null)
            {
                return;
            }

            var came = piece.ToDictionary(t => t, t => t);
            var queue = new Queue<MapPosition>(piece.OrderBy(frame.Key));
            List<MapPosition>? way = null;
            while (way is null && queue.TryDequeue(out var at))
            {
                foreach (var next in frame.Around.Select(o => at.Offset(o.Dx, o.Dy)).Where(zone.Contains))
                {
                    if (came.ContainsKey(next))
                    {
                        continue;
                    }

                    if (map.IsPath(next))
                    {
                        way = [];
                        for (var tile = at; !piece.Contains(tile); tile = came[tile])
                        {
                            way.Add(tile);
                        }

                        break;
                    }

                    if (map.IsFree(next) || monsters.Contains(next))
                    {
                        came[next] = at;
                        queue.Enqueue(next);
                    }
                }
            }

            // A piece with no way out, or one only through guards (which no path takes), stays as it is.
            if (way?.Where(map.IsFree).ToList() is not { Count: > 0 } free)
            {
                stuck.UnionWith(piece);
                continue;
            }

            free.ForEach(map.AddPath);
        }
    }

    /// <summary>The tiles split into pieces whose tiles touch (8 ways).</summary>
    private static List<HashSet<MapPosition>> Pieces(HashSet<MapPosition> tiles)
    {
        var pieces = new List<HashSet<MapPosition>>();
        var seen = new HashSet<MapPosition>();
        foreach (var start in tiles)
        {
            if (!seen.Add(start))
            {
                continue;
            }

            var piece = new HashSet<MapPosition> { start };
            var queue = new Queue<MapPosition>([start]);
            while (queue.TryDequeue(out var at))
            {
                foreach (var next in Around(at).Where(t => tiles.Contains(t) && seen.Add(t)))
                {
                    piece.Add(next);
                    queue.Enqueue(next);
                }
            }

            pieces.Add(piece);
        }

        return pieces;
    }

    /// <summary>A candidate edge: nodes <see cref="A"/> and <see cref="B"/>, whose areas touch at tiles <see cref="U"/> and <see cref="V"/>.</summary>
    private readonly record struct Edge(int A, int B, int Cost, int U, int V, int KeyU, int KeyV);

    /// <summary>
    /// One search from all the nodes at once: each reached tile's walking cost from its nearest node, its previous tile on the way (-1 at the
    /// node) and that node's index. Ties go by the tile's place in the first zone's frame.
    /// </summary>
    private static (int[] Distance, int[] Parent, int[] Owner) Areas(GeneratedMap map, Grid grid, Frame frame, List<MapPosition> tiles, bool[] walkable, List<MapPosition> nodes)
    {
        var distance = new int[tiles.Count];
        var parent = new int[tiles.Count];
        var owner = new int[tiles.Count];
        Array.Fill(distance, Unreached);
        Array.Fill(parent, -1);
        Array.Fill(owner, -1);
        var queue = new PriorityQueue<int, (int Cost, int Key)>();
        for (var n = 0; n < nodes.Count; n++)
        {
            var start = grid.Local(nodes[n]);
            distance[start] = 0;
            owner[start] = n;
            queue.Enqueue(start, (0, frame.Key(nodes[n])));
        }

        while (queue.TryDequeue(out var at, out var priority))
        {
            if (priority.Cost > distance[at])
            {
                continue;
            }

            var here = tiles[at];
            foreach (var (dx, dy) in Neighbours.Eight)
            {
                var next = grid.Local(here.Offset(dx, dy));
                if (next < 0 || !walkable[next])
                {
                    continue;
                }

                var total = priority.Cost + Step(map, here, tiles[next]);
                if (total < distance[next])
                {
                    distance[next] = total;
                    parent[next] = at;
                    owner[next] = owner[at];
                    queue.Enqueue(next, (total, frame.Key(tiles[next])));
                }
            }
        }

        return (distance, parent, owner);
    }

    /// <summary>The cheapest border crossing of every two touching areas, cheapest first (ties by the tiles' places in the first zone's frame).</summary>
    private static List<Edge> Borders(GeneratedMap map, Grid grid, Frame frame, List<MapPosition> tiles, bool[] walkable, int[] distance, int[] owner)
    {
        var best = new Dictionary<(int, int), Edge>();
        for (var u = 0; u < tiles.Count; u++)
        {
            if (owner[u] < 0)
            {
                continue;
            }

            foreach (var (dx, dy) in Neighbours.Eight)
            {
                var v = grid.Local(tiles[u].Offset(dx, dy));
                if (v < 0 || !walkable[v] || owner[v] < 0 || owner[v] <= owner[u])
                {
                    continue; // each pair once, from the lower node's side
                }

                var edge = new Edge(owner[u], owner[v], distance[u] + Step(map, tiles[u], tiles[v]) + distance[v], u, v, frame.Key(tiles[u]), frame.Key(tiles[v]));
                if (!best.TryGetValue((edge.A, edge.B), out var known) || Order(edge).CompareTo(Order(known)) < 0)
                {
                    best[(edge.A, edge.B)] = edge;
                }
            }
        }

        return [.. best.Values.OrderBy(Order)];
    }

    private static (int, int, int) Order(Edge edge) => (edge.Cost, Math.Min(edge.KeyU, edge.KeyV), Math.Max(edge.KeyU, edge.KeyV));

    /// <summary>The way of an edge, from its node over the border to the other node, made a path where the ground is free.</summary>
    private static void Path(GeneratedMap map, List<MapPosition> tiles, int[] parent, Edge edge)
    {
        foreach (var end in new[] { edge.U, edge.V })
        {
            for (var at = end; at >= 0; at = parent[at])
            {
                if (map.IsFree(tiles[at]))
                {
                    map.AddPath(tiles[at]);
                }
            }
        }
    }

    /// <summary>What a step onto <paramref name="to"/> costs: less on a road, more on a diagonal.</summary>
    private static int Step(GeneratedMap map, MapPosition from, MapPosition to) =>
        map.IsRoad(to) ? OnRoad : to.X != from.X && to.Y != from.Y ? Diagonal : Straight;

    /// <summary>The shortest way from the entrance over the zone's free ground (through guards) to a path tile, made a path.</summary>
    private static void Spur(GeneratedMap map, Grid grid, HashSet<MapPosition> monsters, MapPosition entrance)
    {
        var from = new Dictionary<MapPosition, MapPosition>();
        var queue = new Queue<MapPosition>([entrance]);
        from[entrance] = entrance;
        while (queue.TryDequeue(out var at))
        {
            foreach (var (dx, dy) in Neighbours.Eight)
            {
                var next = at.Offset(dx, dy);
                if (grid.Local(next) < 0 || from.ContainsKey(next) || !(map.IsFree(next) || monsters.Contains(next)))
                {
                    continue;
                }

                from[next] = at;
                if (map.IsPath(next))
                {
                    for (var tile = at; tile != entrance; tile = from[tile])
                    {
                        if (map.IsFree(tile))
                        {
                            map.AddPath(tile);
                        }
                    }

                    return;
                }

                queue.Enqueue(next);
            }
        }
    }

    /// <summary>
    /// The shortest way from <paramref name="from"/> over the zone's free ground (through guards, never over <paramref name="avoid"/>) to a path
    /// tile: the free tiles between, to be made paths; null when no path can be reached. For a pile's mouth off the paths (ADR-418). The
    /// neighbours are tried in the first zone's frame, so a mirrored zone's way is the image.
    /// </summary>
    internal static List<MapPosition>? WayToPath(
        GeneratedMap map, Frame frame, int zone, MapPosition from, IReadOnlySet<MapPosition> avoid, IReadOnlySet<MapPosition> monsters)
    {
        var came = new Dictionary<MapPosition, MapPosition> { [from] = from };
        var queue = new Queue<MapPosition>([from]);
        while (queue.TryDequeue(out var at))
        {
            foreach (var next in frame.Around.Select(o => at.Offset(o.Dx, o.Dy)).Where(map.Map.Contains))
            {
                if (came.ContainsKey(next) || avoid.Contains(next) || !map.Map.Contains(next) || map.Layout.ZoneAt(next.X, next.Y, next.Level) != zone)
                {
                    continue;
                }

                if (map.IsPath(next))
                {
                    var way = new List<MapPosition>();
                    for (var tile = at; tile != from; tile = came[tile])
                    {
                        if (map.IsFree(tile))
                        {
                            way.Add(tile);
                        }
                    }

                    return way;
                }

                if (map.IsFree(next) || monsters.Contains(next))
                {
                    came[next] = at;
                    queue.Enqueue(next);
                }
            }
        }

        return null;
    }

    internal static HashSet<MapPosition> MonsterCells(GeneratedMap map) =>
        map.Objects.Where(o => o.Kind == MapObjectKind.Monster).SelectMany(o => o.OccupiedCells()).Select(c => c.Position).ToHashSet();

    private static IEnumerable<MapPosition> Around(MapPosition p) => Neighbours.Of(p);

    private static int Chebyshev(MapPosition a, MapPosition b) => Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));

    /// <summary>A number drawn for a tile from the salt (SplitMix64), the same for the same salt and tile.</summary>
    internal static ulong Mix(ulong salt, int key)
    {
        var z = salt + ((ulong)(uint)key * 0x9E3779B97F4A7C15UL);
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
        return z ^ (z >> 31);
    }

    /// <summary>A zone's tiles seen from the first zone of its mirror cycle (ADR-117): the same key for a tile and its images.</summary>
    internal sealed class Frame(ZoneLayout layout, int zone)
    {
        private readonly int _steps = layout.MirrorSteps(zone);
        private (int Dx, int Dy)[]? _around;

        /// <summary>
        /// The eight steps to a tile's neighbours, in the order of the neighbours' <see cref="Key"/>s: the same order for every tile, as the
        /// symmetry turns the frame as a whole, so a tile's neighbours sorted by their keys are these steps from it.
        /// </summary>
        public IReadOnlyList<(int Dx, int Dy)> Around =>
            _around ??= [.. DirectionExtensions.All.Select(d => d.ToOffset()).OrderBy(o => Key(new MapPosition(o.Dx, o.Dy)) - Key(new MapPosition(0, 0)))];

        /// <summary>The tile's place in the first zone's frame, as one number (level, row, column).</summary>
        public int Key(MapPosition p)
        {
            var (x, y) = layout.Unmirror(p.X, p.Y, _steps);
            return (((p.Level * layout.Size) + y) * layout.Size) + x;
        }

        /// <summary>The tile <paramref name="dx"/>, <paramref name="dy"/> from <paramref name="p"/> in the first zone's frame.</summary>
        public MapPosition Beside(MapPosition p, int dx, int dy)
        {
            var (x, y) = layout.Unmirror(p.X, p.Y, _steps);
            (x, y) = (x + dx, y + dy);
            if (x < 0 || y < 0 || x >= layout.Size || y >= layout.Size)
            {
                return new MapPosition(-1, -1, p.Level);
            }

            for (var step = 0; step < _steps; step++)
            {
                (x, y) = ZoneLayout.Image(layout.Symmetry, x, y, layout.Size);
            }

            return new MapPosition(x, y, p.Level);
        }
    }

    /// <summary>A zone's tiles by position, for quick lookups: the map's cells hold the tile's index in the loaded zone, -1 elsewhere.</summary>
    private sealed class Grid
    {
        private readonly int _size;
        private readonly int[] _local;

        public Grid(GeneratedMap map)
        {
            _size = map.Layout.Size;
            _local = new int[_size * _size * map.Layout.Levels];
            Array.Fill(_local, -1);
        }

        /// <summary>Loads the zone's tiles in the layout's order (mirrored zones list them alike, ADR-117).</summary>
        public List<MapPosition> Load(GeneratedMap map, int zone)
        {
            var tiles = map.Layout.Tiles(zone).Select(t => new MapPosition(t.X, t.Y, t.Level)).ToList();
            for (var i = 0; i < tiles.Count; i++)
            {
                _local[Index(tiles[i])] = i;
            }

            return tiles;
        }

        public void Clear(List<MapPosition> tiles) => tiles.ForEach(t => _local[Index(t)] = -1);

        /// <summary>The tile's index in the loaded zone; -1 off the map or outside the zone.</summary>
        public int Local(MapPosition p) =>
            p.X < 0 || p.Y < 0 || p.X >= _size || p.Y >= _size || p.Level < 0 || p.Level * _size * _size >= _local.Length ? -1 : _local[Index(p)];

        private int Index(MapPosition p) => (((p.Level * _size) + p.Y) * _size) + p.X;
    }
}
