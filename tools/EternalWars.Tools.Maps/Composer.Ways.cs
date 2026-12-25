using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;

namespace EternalWars.Tools.Maps;

/// <summary>Rivers, roads with their bridges, and the net of open ways that keeps every place in reach.</summary>
internal sealed partial class Composer
{
    private readonly List<(MapPosition From, MapPosition To)> _gates = [];

    /// <summary>
    /// A river through the points, wandering between them. It keeps off roads and objects, runs around rock and may start or end in a water.
    /// </summary>
    public void River(RiverType kind, params (int X, int Y)[] points)
    {
        var seed = Part($"river {points[0]} {points[^1]}");
        points = [.. Meander(points, 5, 2.6, seed)];
        for (var i = 1; i < points.Length; i++)
        {
            var from = Near(points[i - 1], p => Passable(p));
            var to = Near(points[i], p => Passable(p));
            var way = Way(from, to, (_, p) => !Passable(p) || Is(p, Use.Body | Use.Entrance | Use.Apron) ? null
                : 0.6 + (14 * Square(Noise.At(p.X, p.Y, 6, seed))) + (OnRoad(p) ? 8 : 0) + (InRiver(p) ? -0.9 : 0), diagonals: false);
            if (way is null)
            {
                Problems.Add($"No course for the river from {points[i - 1]} to {points[i]}.");
                continue;
            }

            way.ForEach(p => Map.SetRiver(p, kind));
        }
    }

    /// <summary>The points with bends between them, about <paramref name="stride"/> tiles apart and up to <paramref name="swing"/> tiles off the line.</summary>
    private static IEnumerable<(int X, int Y)> Meander((int X, int Y)[] points, double stride, double swing, ulong seed)
    {
        yield return points[0];
        for (var i = 1; i < points.Length; i++)
        {
            var (from, to) = (points[i - 1], points[i]);
            var (dx, dy) = ((double)(to.X - from.X), (double)(to.Y - from.Y));
            var length = Math.Sqrt((dx * dx) + (dy * dy));
            var bends = (int)Math.Round(length / stride);
            for (var bend = 1; bend < bends; bend++)
            {
                var off = swing * (0.4 + (0.6 * Noise.Hash(bend, i, seed))) * (bend % 2 == 0 ? 1 : -1);
                var along = (double)bend / bends;
                yield return ((int)Math.Round(from.X + (dx * along) - (dy / length * off)), (int)Math.Round(from.Y + (dy * along) + (dx / length * off)));
            }

            yield return to;
        }
    }

    /// <summary>
    /// A road through the points; a point on or beside an object's entrance runs into it. Existing roads are joined, rivers are crossed on
    /// bridges where the bank allows one, and with <paramref name="causeway"/> water in the way is filled in with that ground.
    /// </summary>
    public void Road(RoadType kind, TerrainType? causeway, params (int X, int Y)[] points)
    {
        var bridges = Bridges(kind);
        var seed = Part($"road {points[0]} {points[^1]}");
        for (var i = 1; i < points.Length; i++)
        {
            Lay(kind, causeway, Stop(points[i - 1]), Stop(points[i]), bridges, seed);
        }
    }

    public void Road(RoadType kind, params (int X, int Y)[] points) => Road(kind, null, points);

    private bool Lay(RoadType kind, TerrainType? causeway, MapPosition from, MapPosition to, Dictionary<MapPosition, bool> bridges, ulong seed)
    {
        // A bridge is one step from bank to bank; elsewhere a road goes through a river only when there is no other way.
        var way = Way(from, to, (p, next) =>
        {
            var water = Ground(next) == TerrainType.Water && causeway is not null;
            if ((!Passable(next) && !water) || (Is(next, Use.Body | Use.Entrance) && next != from && next != to))
            {
                return null;
            }

            var cost = OnRoad(next) ? 0.35 : 0.7 + (5 * Square(Noise.At(next.X, next.Y, 6, seed))) + (water ? 5 : Ground(next) is TerrainType.ShallowWater ? 2 : 0);
            if (InRiver(next) && !OnRoad(next))
            {
                var straight = bridges.TryGetValue(next, out var eastWest) && (eastWest ? p.Y == next.Y : p.X == next.X);
                cost += straight ? 1 : 30;
            }

            if (InRiver(p) && !OnRoad(p))
            {
                var straight = bridges.TryGetValue(p, out var eastWest) && (eastWest ? p.Y == next.Y : p.X == next.X);
                cost += straight ? 0 : 30;
            }

            return cost;
        }, diagonals: true);
        if (way is null)
        {
            Problems.Add($"No course for the road from {from} to {to}.");
            return false;
        }

        foreach (var p in way)
        {
            if (!Passable(p))
            {
                Set(p, causeway!.Value);
            }

            if (Map.GetRoad(p) < kind)
            {
                Map.SetRoad(p, kind);
            }

            Mark(p, Use.Way);
        }

        // The banks of a crossing carry the crossing's own surface, or the game draws no bridge.
        foreach (var p in way.Where(p => InRiver(p) && bridges.ContainsKey(p)))
        {
            var (dx, dy) = bridges[p] ? (1, 0) : (0, 1);
            foreach (var bank in new[] { p.Offset(dx, dy), p.Offset(-dx, -dy) }.Where(b => Contains(b) && OnRoad(b) && Map.GetRoad(b) < Map.GetRoad(p)))
            {
                Map.SetRoad(bank, Map.GetRoad(p));
            }
        }

        return true;
    }

    /// <summary>The river tiles where a road of this kind would get a bridge, and whether it runs east to west there.</summary>
    private Dictionary<MapPosition, bool> Bridges(RoadType kind)
    {
        var sites = new Dictionary<MapPosition, bool>();
        foreach (var p in Tiles().Where(InRiver).ToList())
        {
            foreach (var eastWest in new[] { true, false })
            {
                var (dx, dy) = eastWest ? (1, 0) : (0, 1);
                MapPosition[] span = [p.Offset(-dx, -dy), p, p.Offset(dx, dy)];
                if (!span.All(Passable) || span.Any(OnRoad) || InRiver(span[0]) || InRiver(span[2]))
                {
                    continue;
                }

                Array.ForEach(span, s => Map.SetRoad(s, kind));
                if (BridgeSites.Selected(Map, p))
                {
                    sites[p] = eastWest;
                }

                Array.ForEach(span, s => Map.SetRoad(s, RoadType.None));
            }
        }

        return sites;
    }

    /// <summary>Where a road that is asked for at a point begins: in the entrance of the object there, else on the nearest free ground.</summary>
    private MapPosition Stop((int X, int Y) at)
    {
        var p = new MapPosition(at.X, at.Y, Level);
        var here = _placed.Where(o => o.At.Level == Level && o.Definition.Kind is not (MapObjectKind.Scenery or MapObjectKind.Monster) && !o.IsPickup
            && p.X >= o.At.X - 1 && p.Y >= o.At.Y - 1 && p.X <= o.At.X + o.Definition.Footprint.Width && p.Y <= o.At.Y + o.Definition.Footprint.Height).ToList();
        return here.Count > 0 ? here.OrderBy(o => Reach(o.Entrance, p)).First().Entrance : Near(at, q => Passable(q) && !Is(q, Use.Body | Use.Entrance));
    }

    private MapPosition Near((int X, int Y) at, Func<MapPosition, bool> fits)
    {
        var p = new MapPosition(Math.Clamp(at.X, 0, Width - 1), Math.Clamp(at.Y, 0, Height - 1), Level);
        return Outwards(p, 20).Where(q => Contains(q) && fits(q)).DefaultIfEmpty(p).First();
    }

    private static int Reach(MapPosition a, MapPosition b) => Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));

    /// <summary>The cheapest way between two tiles of the level; <paramref name="cost"/> of a step is null where none goes.</summary>
    private List<MapPosition>? Way(MapPosition from, MapPosition to, Func<MapPosition, MapPosition, double?> cost, bool diagonals)
    {
        var spent = new Dictionary<MapPosition, double> { [from] = 0 };
        var back = new Dictionary<MapPosition, MapPosition>();
        var open = new PriorityQueue<MapPosition, (double, int, int)>();
        open.Enqueue(from, (0, 0, 0));
        var done = new HashSet<MapPosition>();
        while (open.TryDequeue(out var p, out _))
        {
            if (p == to)
            {
                var way = new List<MapPosition> { p };
                while (back.TryGetValue(p, out var previous))
                {
                    way.Add(p = previous);
                }

                way.Reverse();
                return way;
            }

            if (!done.Add(p))
            {
                continue;
            }

            foreach (var next in Around(p).Where(Contains))
            {
                var diagonal = next.X != p.X && next.Y != p.Y;
                if ((diagonal && !diagonals) || cost(p, next) is not { } step)
                {
                    continue;
                }

                var total = spent[p] + (Math.Max(0.1, step) * (diagonal ? 1.45 : 1));
                if (!spent.TryGetValue(next, out var known) || total < known)
                {
                    spent[next] = total;
                    back[next] = p;
                    open.Enqueue(next, (total + (0.3 * Reach(next, to)), next.Y, next.X));
                }
            }
        }

        return null;
    }

    /// <summary>
    /// Grows a net of open ways from the first town to every entrance and find, over the cheapest ground: along the roads, off the guarded
    /// tiles, through a wild border only when nothing else leads there. The scenery keeps off it.
    /// </summary>
    private void OpenWays()
    {
        var wanted = _placed.Where(o => o.Definition.Kind != MapObjectKind.Scenery).GroupBy(o => o.Entrance).ToDictionary(g => g.Key, g => g.First());
        var links = _gates.Concat(_gates.Select(g => (From: g.To, To: g.From))).ToLookup(g => g.From, g => g.To);
        var spent = new Dictionary<MapPosition, double>();
        var back = new Dictionary<MapPosition, MapPosition>();
        var open = new PriorityQueue<MapPosition, (double, int, int, int)>();
        var seed = Part("ways");

        void Reached(MapPosition p, double cost, MapPosition? from)
        {
            if (spent.TryGetValue(p, out var known) && known <= cost)
            {
                return;
            }

            spent[p] = cost;
            if (from is { } previous)
            {
                back[p] = previous;
            }

            open.Enqueue(p, (cost, p.Level, p.Y, p.X));
        }

        double Cost(MapPosition p) => OnRoad(p) ? 0.15
            : (Is(p, Use.Way) ? 0.3 : Is(p, Use.Apron) ? 0.7 : 1) + Noise.At(p.X, p.Y, 5, seed) + (Is(p, Use.Guarded) ? 3 : 0) + (_thick.Contains(p) ? 9 : 0);

        var start = _placed.First(o => o.Definition.Kind == MapObjectKind.Town).Entrance;
        var through = _gates.SelectMany(g => new[] { g.From, g.To }).Append(start).ToHashSet();
        Reached(start, 0, null);
        while (open.TryDequeue(out var p, out var at))
        {
            if (at.Item1 > spent[p])
            {
                continue;
            }

            if (wanted.Remove(p))
            {
                // The way there joins the net at no cost, so that the next one branches off it.
                for (var q = p; ;)
                {
                    Mark(q, Use.Way);
                    if (!back.Remove(q, out var previous))
                    {
                        break;
                    }

                    spent[q] = 0;
                    open.Enqueue(q, (0, q.Level, q.Y, q.X));
                    q = previous;
                }

                foreach (var exit in links[p])
                {
                    Reached(exit, 0, null);
                }
            }

            if (_doors.Contains(p) && !through.Contains(p))
            {
                continue; // a route ends at a site
            }

            foreach (var next in Around(p).Where(n => Passable(n) && !Is(n, Use.Body)))
            {
                var diagonal = next.X != p.X && next.Y != p.Y;
                Reached(next, spent[p] + (Cost(next) * (diagonal ? 1.4 : 1)), p);
            }
        }

        foreach (var lost in wanted.Values.OrderBy(o => o.Id))
        {
            Problems.Add($"No way to {lost.Definition.Id} at {lost.Entrance}.");
        }
    }
}
