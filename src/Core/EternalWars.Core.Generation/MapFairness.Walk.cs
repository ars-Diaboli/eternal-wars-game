using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;

namespace EternalWars.Core.Generation;

public static partial class MapFairness
{
    /// <summary>Walking over the generated map as a hero would.</summary>
    internal sealed class Walk
    {
        private static readonly (int Dx, int Dy, int Cost)[] Steps =
            [(1, 0, 2), (-1, 0, 2), (0, 1, 2), (0, -1, 2), (1, 1, 3), (1, -1, 3), (-1, 1, 3), (-1, -1, 3)];

        [ThreadStatic]
        private static PriorityQueue<int, (long, int)>? _queue;

        public int Nodes => _blocked.Length * 2;

        private readonly GeneratedMap _map;
        private readonly int _size;
        private readonly int _levels;
        private readonly bool[] _blocked;
        private readonly bool[] _stops;
        private readonly Dictionary<int, int> _teleports = [];
        private readonly Dictionary<int, List<(int Guard, int Power)>> _guarded = [];

        public Walk(GeneratedMap map, CreatureCatalog creatures)
        {
            _map = map;
            _size = map.Map.Width;
            _levels = map.Map.Levels;
            _blocked = new bool[_size * _size * _levels];
            _stops = new bool[_blocked.Length];
            for (var i = 0; i < _blocked.Length; i++)
            {
                var p = Position(i);
                _blocked[i] = map.Map.GetTerrain(p) == TerrainPainter.WallTerrain || !map.Terrains.IsPassable(map.Map.GetTerrain(p));
            }

            var byId = map.Objects.ToDictionary(o => o.Id);
            foreach (var mapObject in map.Objects)
            {
                foreach (var (position, cell) in mapObject.OccupiedCells())
                {
                    if (cell == FootprintCell.Blocked && map.Map.Contains(position))
                    {
                        _blocked[Index(position)] = true;
                    }
                }

                if (!mapObject.Definition.Footprint.HasVisit || !map.Map.Contains(mapObject.VisitPosition))
                {
                    continue;
                }

                var visit = Index(mapObject.VisitPosition);
                if (mapObject.TeleportTarget is { } target && byId.TryGetValue(target, out var exit))
                {
                    _teleports[visit] = Index(exit.VisitPosition);
                }
                else if ((mapObject.Footprint.IsAdjacent && !mapObject.Definition.IsRemovable)
                    || (mapObject is not (MonsterGuard or ResourcePile or TreasureChest or ArtifactPickup or MapGarrison) && mapObject.EndsRoute))
                {
                    _stops[visit] = true;
                }

                // The map analysis's strength (ADR-263); the generator always sets the count.
                var power = (int)Math.Min(int.MaxValue, Domain.Analysis.MapAnalysis.GuardPower(mapObject, creatures));
                if (power <= 0)
                {
                    continue;
                }

                var zone = mapObject is MonsterGuard monster ? monster.GuardedTiles().Append(monster.Position) : [mapObject.VisitPosition];
                foreach (var tile in zone.Where(map.Map.Contains))
                {
                    if (!_guarded.TryGetValue(Index(tile), out var list))
                    {
                        _guarded[Index(tile)] = list = [];
                    }

                    list.Add((mapObject.Id.Value, power));
                }
            }
        }

        /// <summary>The cost to reach a tile, walking in or landing on it from a gate.</summary>
        public int At(int[] distances, MapPosition position) =>
            _map.Map.Contains(position) ? Math.Min(distances[Index(position) * 2], distances[(Index(position) * 2) + 1]) : Unreached;

        /// <summary>
        /// Walking cost (2 a straight step, 3 a diagonal one) from the start to every tile; <see cref="Unreached"/> where it cannot go. The costs
        /// are whole numbers of at most 3 a step, so the nodes wait in four buckets by cost instead of a heap (Dial's search, ADR-537): the
        /// least cost of every node is the one a heap gives.
        /// </summary>
        public int[] Distances(MapPosition from, int[]? storage = null)
        {
            // A node is a tile and how it was entered: walked onto (even) or landed on from a gate (odd), which lets the hero walk off a gate.
            var cost = storage ?? new int[Nodes];
            Array.Fill(cost, Unreached, 0, Nodes);
            List<int>[] buckets = [[], [], [], []];
            var start = (Index(from) * 2) + 1;
            cost[start] = 0;
            buckets[0].Add(start);
            Span<(int Next, int Cost)> steps = stackalloc (int, int)[Steps.Length];
            for (var (at, waiting) = (0, 1); waiting > 0; at++)
            {
                // A step costs 2 or 3, so nothing joins the bucket being emptied.
                var bucket = buckets[at & 3];
                waiting -= bucket.Count;
                foreach (var current in bucket)
                {
                    if (cost[current] != at)
                    {
                        continue;
                    }

                    var count = Next(current, steps);
                    for (var i = 0; i < count; i++)
                    {
                        var (next, step) = steps[i];
                        if (at + step < cost[next])
                        {
                            cost[next] = at + step;
                            buckets[(at + step) & 3].Add(next);
                            waiting++;
                        }
                    }
                }

                bucket.Clear();
            }

            return cost;
        }

        /// <summary>
        /// The least guard power on a way from the start to one of the targets (a guard counts when the way steps into the tiles it guards from
        /// outside them), ties broken by distance.
        /// </summary>
        public int LeastGuard(MapPosition from, IReadOnlyList<MapPosition> targets) => LeastGuard(from, targets, way: null);

        /// <summary>
        /// <see cref="LeastGuard(MapPosition, IReadOnlyList{MapPosition})"/>, adding the ids of the guards that way meets to <paramref name="way"/>
        /// (in the order met, each once) when one is given (the guard way's repair, ADR-551).
        /// </summary>
        public int LeastGuard(MapPosition from, IReadOnlyList<MapPosition> targets, List<int>? way)
        {
            var goals = targets.Where(_map.Map.Contains).Select(Index).ToHashSet();
            var guards = System.Buffers.ArrayPool<long>.Shared.Rent(Nodes);
            var distances = System.Buffers.ArrayPool<int>.Shared.Rent(Nodes);
            var came = way is null ? null : System.Buffers.ArrayPool<int>.Shared.Rent(Nodes);
            var open = _queue ??= new PriorityQueue<int, (long, int)>();
            try
            {
                return Search(from, goals, way, guards, distances, came, open);
            }
            finally
            {
                open.Clear();
                System.Buffers.ArrayPool<long>.Shared.Return(guards);
                System.Buffers.ArrayPool<int>.Shared.Return(distances);
                if (came is not null)
                {
                    System.Buffers.ArrayPool<int>.Shared.Return(came);
                }
            }
        }

        private int Search(MapPosition from, HashSet<int> goals, List<int>? way, long[] power, int[] distances, int[]? came, PriorityQueue<int, (long, int)> open)
        {
            Array.Fill(power, long.MaxValue, 0, Nodes);
            Array.Fill(distances, int.MaxValue, 0, Nodes);
            var start = (Index(from) * 2) + 1;
            (power[start], distances[start]) = (0, 0);
            open.Enqueue(start, (0, 0));
            Span<(int Next, int Cost)> steps = stackalloc (int, int)[Steps.Length];
            while (open.TryDequeue(out var current, out var at))
            {
                if (at.CompareTo((power[current], distances[current])) > 0)
                {
                    continue;
                }

                if (goals.Contains(current / 2))
                {
                    if (came is not null)
                    {
                        Trace(came, start, current, way!);
                    }

                    return (int)Math.Min(int.MaxValue, at.Item1);
                }

                var here = _guarded.GetValueOrDefault(current / 2);
                var count = Next(current, steps);
                for (var i = 0; i < count; i++)
                {
                    var (next, step) = steps[i];
                    var entered = _guarded.TryGetValue(next / 2, out var guards) ? Entered(guards, here) : 0;
                    var candidate = (at.Item1 + entered, at.Item2 + step);
                    if (candidate.CompareTo((power[next], distances[next])) < 0)
                    {
                        (power[next], distances[next]) = candidate;
                        if (came is not null)
                        {
                            came[next] = current;
                        }

                        open.Enqueue(next, candidate);
                    }
                }
            }

            return 0; // no way at all: the connectivity check reports it
        }

        /// <summary>The guards a found way meets, from its end back to the start, written to <paramref name="way"/> in the order met.</summary>
        private void Trace(int[] came, int start, int end, List<int> way)
        {
            var met = new List<int>();
            for (var node = end; node != start; node = came[node])
            {
                var here = _guarded.GetValueOrDefault(came[node] / 2);
                if (_guarded.TryGetValue(node / 2, out var guards))
                {
                    met.AddRange(guards.Where(g => here is null || here.TrueForAll(h => h.Guard != g.Guard)).Select(g => g.Guard));
                }
            }

            met.Reverse();
            way.AddRange(met.Distinct());
        }

        /// <summary>The power of the guards of a tile stepped into from a tile guarded by <paramref name="here"/>: those not guarding both.</summary>
        private static long Entered(List<(int Guard, int Power)> guards, List<(int Guard, int Power)>? here)
        {
            var power = 0L;
            foreach (var (guard, value) in guards)
            {
                if (here is null || here.TrueForAll(h => h.Guard != guard))
                {
                    power += value;
                }
            }

            return power;
        }

        /// <summary>
        /// The nodes one step on, written to <paramref name="into"/> and counted: walked onto a gate, only its exit (landed on); walked onto
        /// another entrance that ends a route, none; else the passable tiles around, in the order of <see cref="Steps"/>.
        /// </summary>
        private int Next(int node, Span<(int Next, int Cost)> into)
        {
            var (current, landed) = (node / 2, node % 2 == 1);
            if (!landed && _teleports.TryGetValue(current, out var exit))
            {
                into[0] = ((exit * 2) + 1, 2);
                return 1;
            }

            if (!landed && _stops[current])
            {
                return 0;
            }

            var count = 0;
            var (px, py, level) = (current % _size, current / _size % _size, current / (_size * _size));
            foreach (var (dx, dy, cost) in Steps)
            {
                var (x, y) = (px + dx, py + dy);
                if (x < 0 || y < 0 || x >= _size || y >= _size)
                {
                    continue;
                }

                var next = (((level * _size) + y) * _size) + x;
                if (!_blocked[next])
                {
                    into[count++] = (next * 2, cost);
                }
            }

            return count;
        }

        private int Index(MapPosition p) => (((p.Level * _size) + p.Y) * _size) + p.X;

        private MapPosition Position(int index) => new(index % _size, index / _size % _size, index / (_size * _size));
    }
}
