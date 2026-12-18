using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;

namespace EternalWars.Core.Generation;

/// <summary>
/// Stage 5b (ADR-079, ADR-637). About half the zones get a channel from high ground to a lower basin
/// or an outlet at the map edge. Roads can cross a channel. Neither water nor road can displace an object.
/// </summary>
public static class RiverPlacer
{
    public const int MinLength = 8;

    private static readonly (int Dx, int Dy)[] Four = [(1, 0), (-1, 0), (0, 1), (0, -1)];

    public static void Place(MapTemplate template, GeneratedMap map, ulong seed)
    {
        ArgumentNullException.ThrowIfNull(template);
        ArgumentNullException.ThrowIfNull(map);
        var streams = new SeedStreams(seed);
        for (var zone = 0; zone < template.Zones.Count; zone++)
        {
            var random = streams.For("rivers", template.RollZone(zone));
            if (random.Next(2) != 0) continue;

            var tiles = new Dictionary<MapPosition, int>();
            var springs = new List<MapPosition>();
            var edges = new List<MapPosition>();
            foreach (var (x, y, level) in map.Layout.Tiles(zone))
            {
                var p = new MapPosition(x, y, level);
                if (!map.IsFree(p)) continue;
                tiles.Add(p, tiles.Count);
                if (map.IsRoad(p) || map.IsPassage(p)) continue;
                if (BesideRock(map.Map, p)) springs.Add(p);
                else if (Edge(map.Map, p)) edges.Add(p);
            }

            if (springs.Count == 0) springs = edges;
            if (springs.Count == 0) continue;
            var start = Geography.Prefer(springs, random.Next(springs.Count), map.Geography.Height);
            var path = Drain(map, tiles, start);
            if (path.Count < MinLength) continue;

            var river = RiverRules.For(map.Map.GetTerrain(start));
            foreach (var p in path) map.AddRiver(p, river);
            if (river != RiverType.Lava) map.Landscape.Mark(path[^1], 2, Landscape.Feature.Outlet);
        }
    }

    private static bool Edge(AdventureMap map, MapPosition p) =>
        p.X == 0 || p.Y == 0 || p.X == map.Width - 1 || p.Y == map.Height - 1;

    private static bool BesideRock(AdventureMap map, MapPosition p)
    {
        foreach (var (dx, dy) in Neighbours.Eight)
        {
            var next = p.Offset(dx, dy);
            if (map.Contains(next) && map.GetTerrain(next) == TerrainType.Rock) return true;
        }

        return false;
    }

    /// <summary>
    /// Search only the spring's connected component. Prefer long downhill courses through moist hollows.
    /// A short saddle or a road crossing costs less than following the ridge or road for several tiles.
    /// Layout order breaks ties even on mirrored levels.
    /// </summary>
    internal static List<MapPosition> Drain(GeneratedMap map, Dictionary<MapPosition, int> tiles, MapPosition start)
    {
        var land = map.Geography;
        var source = land.Height(start);
        var queue = new PriorityQueue<MapPosition, (int Cost, int Order)>();
        var paths = new Dictionary<MapPosition, (int Cost, MapPosition Parent)> { [start] = (0, start) };
        queue.Enqueue(start, (0, tiles[start]));
        var outlet = start;
        var best = int.MinValue;
        while (queue.TryDequeue(out var here, out var rank))
        {
            if (paths[here].Cost != rank.Cost) continue;
            var height = land.Height(here);
            var width = Math.Abs(here.X - start.X);
            var depth = Math.Abs(here.Y - start.Y);
            var span = Math.Max(width, depth);
            if (span >= MinLength - 1 && height < source && !map.IsRoad(here) && !map.IsPassage(here))
            {
                // Deep drops still distinguish a basin from its rim. Taper their reward so that a single
                // steep terrain boundary does not routinely win over a longer valley.
                var drop = source - height;
                var score = span * 33 + Math.Min(width, depth) * 23 + (drop + Math.Min(240, drop)) / 2
                    + (Edge(map.Map, here) ? 80 : 0) - rank.Cost;
                if (score > best)
                {
                    best = score;
                    outlet = here;
                }
            }

            foreach (var (dx, dy) in Four)
            {
                var next = here.Offset(dx, dy);
                if (!tiles.TryGetValue(next, out var order)) continue;
                var field = land.At(next);
                var uphill = Math.Max(0, land.Height(next) - height);
                var crossing = map.IsRoad(next) ? (map.IsRoad(here) ? 60 : 18) : 0;
                var step = 5 + uphill / 2 + (field.Rise - field.Moisture + 192) / 32 + field.ChannelCost
                    + crossing + (Edge(map.Map, next) ? 32 : 0);
                var cost = rank.Cost + step;
                if (paths.TryGetValue(next, out var seen) && seen.Cost <= cost) continue;
                paths[next] = (cost, here);
                queue.Enqueue(next, (cost, order));
            }
        }

        if (outlet == start) return [];
        var path = new List<MapPosition> { outlet };
        while (path[^1] != start) path.Add(paths[path[^1]].Parent);
        path.Reverse();
        return path;
    }
}
