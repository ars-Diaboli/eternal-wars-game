using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace EternalWars.Core.Domain.Battles;

/// <summary>Where a unit can go: its reach and paths, the AI's approach steps, and the searches each battle keeps of them.</summary>
public static partial class BattleGrid
{
    /// <summary>
    /// Every placement the unit can move to this turn (top-left cell → path length in <see cref="Unit"/>s), including where it stands (0), in the
    /// order they were first reached. Walkers: the shortest path at any angle (Theta*: a path may go straight on from an earlier placement when
    /// the line from there is clear). Flyers and teleporters: the straight-line distance.
    /// </summary>
    public static IReadOnlyDictionary<CellPosition, int> Reachable(BattleState battle, BattleUnit unit) => Search(battle, unit);

    /// <summary>
    /// The placements the unit passes on its way to <paramref name="to"/>, from where it stands to <paramref name="to"/> (ADR-149): for a walker
    /// every placement its top-left cell goes through along the path <see cref="Reachable"/> found; for a flyer or teleporter only the two ends.
    /// Empty when it cannot get there.
    /// </summary>
    public static IReadOnlyList<CellPosition> Path(BattleState battle, BattleUnit unit, CellPosition to)
    {
        var reach = Search(battle, unit);
        if (!reach.ContainsKey(to))
        {
            return [];
        }

        if (unit.MovesFreely || to == unit.Position)
        {
            return to == unit.Position ? [to] : [unit.Position, to];
        }

        var corners = new List<CellPosition> { to };
        while (corners[^1] != unit.Position)
        {
            corners.Add(reach.ParentOf(corners[^1]));
        }

        corners.Reverse();
        var path = new List<CellPosition> { unit.Position };
        for (var i = 1; i < corners.Count; i++)
        {
            path.AddRange(LinePlacements(corners[i - 1], corners[i]));
        }

        return path;
    }

    /// <summary>The placements a footprint's top-left cell steps through going straight from one placement to another (not the first), as in <c>IsClearLine</c>.</summary>
    private static IEnumerable<CellPosition> LinePlacements(CellPosition from, CellPosition to)
    {
        int nx = Math.Abs(to.X - from.X), ny = Math.Abs(to.Y - from.Y);
        int sx = Math.Sign(to.X - from.X), sy = Math.Sign(to.Y - from.Y);
        var (x, y) = (from.X, from.Y);
        for (int ix = 0, iy = 0; ix < nx || iy < ny;)
        {
            var decision = ((1 + (2L * ix)) * ny) - ((1 + (2L * iy)) * nx);
            if (decision == 0)
            {
                (x, y, ix, iy) = (x + sx, y + sy, ix + 1, iy + 1);
            }
            else if (decision < 0)
            {
                (x, ix) = (x + sx, ix + 1);
            }
            else
            {
                (y, iy) = (y + sy, iy + 1);
            }

            yield return new CellPosition(x, y);
        }
    }

    /// <summary>
    /// The battles' searched reaches and approaches, beside them (not in them: the battle is saved and sent whole); each goes with its battle, and
    /// a look-ahead's copies share their battle's (<see cref="ShareSearches"/>).
    /// </summary>
    private static readonly ConditionalWeakTable<BattleState, SearchCache> Searches = [];

    /// <summary>
    /// Lets <paramref name="copy"/> (a copy of <paramref name="battle"/>, ADR-188 e) look up and keep searches in <paramref name="battle"/>'s cache:
    /// the copies of one look-ahead start from the same field and mostly walk the same ways, and the battle then often walks them too. A search
    /// is handed out by everything it reads (its key), never by the unit or battle that asked, and a copy keeps its battle's siege layout, so a
    /// shared one is the search the copy would make.
    /// </summary>
    internal static void ShareSearches(BattleState battle, BattleState copy) =>
        Searches.AddOrUpdate(copy, Searches.GetValue(battle, _ => new SearchCache()));

    /// <summary>The unit's reach with each placement's parent on its path, from the battle's cache when a search with the same key was made.</summary>
    private static ReachMap Search(BattleState battle, BattleUnit unit)
    {
        var cache = Searches.GetValue(battle, _ => new SearchCache());
        var key = cache.Scratch;
        key.Clear();
        ReachKey(battle, unit, key);
        var reaches = cache.Reaches.GetAlternateLookup<ReadOnlySpan<int>>();
        if (reaches.TryGetValue(CollectionsMarshal.AsSpan(key), out var known) && known.Moat == battle.Siege?.Moat)
        {
            return known.Reach;
        }

        var reach = SearchReach(battle, unit);
        if (cache.Reaches.Count >= SearchCache.Limit)
        {
            cache.Reaches.Clear();
        }

        reaches[CollectionsMarshal.AsSpan(key)] = new ReachEntry(battle.Siege?.Moat, reach);
        return reach;
    }

    /// <summary>
    /// Everything <see cref="SearchReach"/> reads, as numbers: the field's width; the unit's place, footprint, side, move limit and whether it
    /// flies, is held or stands in the field; whether the moat stops it; the standing siege structures (the siege's layout is compared by its
    /// moat, which never changes and which its copies share); the obstacles; the other living units' footprints; and the zones that block it.
    /// Two equal keys give the same search, whichever unit asks, so a kept one can be handed out again. Built with nothing allocated, so a kept
    /// search costs no allocation (ADR-539).
    /// </summary>
    private static void ReachKey(BattleState battle, BattleUnit unit, List<int> key)
    {
        Add(key, battle.Width, unit.Position.X, unit.Position.Y, unit.Size);
        Add(key, unit.Width, unit.Height, (int)unit.Side, MoveLimit(battle, unit));
        key.Add((unit.MovesFreely ? 1 : 0) | (unit.IsFixed ? 2 : 0) | (battle.Units.Contains(unit) ? 4 : 0)
                | (SiegeRules.FearsMoat(battle, unit.Side) && battle.Siege!.InMoat(unit.Rect) ? 8 : 0));
        AddStructures(battle, key);
        AddObstacles(battle, key);
        var units = battle.Units;
        for (var i = 0; i < units.Count; i++)
        {
            if (units[i] is var other && other != unit && other.IsAlive)
            {
                Add(key, other.Position.X, other.Position.Y, other.Width, other.Height);
            }
        }

        key.Add(-1);
        var zones = battle.Zones;
        for (var i = 0; i < zones.Count; i++)
        {
            if (BattleZones.Blocks(zones[i], unit))
            {
                Add(key, zones[i].Rect);
            }
        }
    }

    /// <summary>The siege structures, standing (their id) or not (−id − 1), for a search's key.</summary>
    private static void AddStructures(BattleState battle, List<int> key)
    {
        if (battle.Siege is not { } siege)
        {
            return;
        }

        var structures = siege.Structures;
        for (var i = 0; i < structures.Count; i++)
        {
            key.Add(structures[i].IsStanding ? structures[i].Id : -structures[i].Id - 1);
        }
    }

    /// <summary>The obstacles' count and rectangles, for a search's key.</summary>
    private static void AddObstacles(BattleState battle, List<int> key)
    {
        var obstacles = battle.Obstacles;
        key.Add(obstacles.Count);
        for (var i = 0; i < obstacles.Count; i++)
        {
            Add(key, obstacles[i].Rect);
        }
    }

    private static void Add(List<int> key, CellRect rect) => Add(key, rect.X, rect.Y, rect.Width, rect.Height);

    private static void Add(List<int> key, int a, int b, int c, int d)
    {
        key.Add(a);
        key.Add(b);
        key.Add(c);
        key.Add(d);
    }

    /// <summary>
    /// Searches the unit's reach (<see cref="Reachable"/>). Every placement it reaches is inside the field (it must be free there), so the search
    /// keeps its state in arrays over the field's cells, which the reach keeps.
    /// </summary>
    private static ReachMap SearchReach(BattleState battle, BattleUnit unit)
    {
        var start = unit.Position;
        var width = battle.Width;
        var scratch = t_searchScratch ??= new SearchScratch();
        var order = scratch.Order;
        order.Clear();
        if (unit.IsFixed)
        {
            return new ReachMap(start, width, [], [], null); // the keep's stack stays in the keep, rooted stacks where they were called (ADR-120)
        }

        var clearance = new Clearance(battle, unit);
        var size = unit.Size;
        var limit = MoveLimit(battle, unit);
        var lengths = new int[width * BattleState.Height];
        Array.Fill(lengths, -1);
        if (unit.MovesFreely)
        {
            var speed = limit / Unit;
            for (var y = Math.Max(0, start.Y - speed); y <= start.Y + speed; y++)
            {
                for (var x = Math.Max(0, start.X - speed); x <= start.X + speed; x++)
                {
                    var p = new CellPosition(x, y);
                    var length = Length(x - start.X, y - start.Y);
                    if (p != start && length <= limit && clearance.IsFree(p, size))
                    {
                        lengths[(y * width) + x] = length;
                        order.Add((y * width) + x);
                    }
                }
            }

            return new ReachMap(start, width, lengths, [.. order], null);
        }

        return SearchWalk(battle, unit, clearance, lengths, order);
    }

    /// <summary>
    /// A walker's reach (Theta*): shortest first, then top to bottom, left to right; a step goes straight on from the placement's own parent when
    /// the line from there is clear. In a siege an attacker that walks into the moat stops there (ADR-106); one already in it moves on freely.
    /// </summary>
    private static ReachMap SearchWalk(BattleState battle, BattleUnit unit, Clearance clearance, int[] lengths, List<int> order)
    {
        var (start, size, width, limit) = (unit.Position, unit.Size, battle.Width, MoveLimit(battle, unit));
        var stops = SiegeRules.FearsMoat(battle, unit.Side) && !battle.Siege!.InMoat(unit.Rect) ? new MoatStop(battle.Siege, unit.Width, unit.Height) : default;
        var parents = new int[lengths.Length];
        var scratch = t_searchScratch!;
        var done = scratch.Done(lengths.Length);
        var frontier = scratch.Frontier;
        frontier.Clear();
        var origin = (start.Y * width) + start.X;
        (lengths[origin], parents[origin]) = (0, origin);
        frontier.Enqueue(origin, Priority(0, start));
        while (frontier.TryDequeue(out var currentIndex, out var priority))
        {
            var current = new CellPosition(currentIndex % width, currentIndex / width);
            if (priority >> 16 != lengths[currentIndex] || done[currentIndex] || stops.At(current))
            {
                continue;
            }

            // The placement's parent and both lengths are final now: only placements not done are written below.
            done[currentIndex] = true;
            var parentIndex = parents[currentIndex];
            var parent = new CellPosition(parentIndex % width, parentIndex / width);
            foreach (var (dx, dy) in Steps)
            {
                var next = current.Offset(dx, dy);
                if (!clearance.IsFree(next, size) || done[(next.Y * width) + next.X])
                {
                    continue;
                }

                if (dx != 0 && dy != 0 && !clearance.IsFree(current.Offset(dx, 0), size) && !clearance.IsFree(current.Offset(0, dy), size))
                {
                    continue;
                }

                // Straight on from the parent when the line is clear, else from here; when both ways would be turned down the line is not traced.
                var nextIndex = (next.Y * width) + next.X;
                var known = lengths[nextIndex];
                var (length, via) = (lengths[currentIndex] + Length(dx, dy), currentIndex);
                if (parentIndex != currentIndex)
                {
                    var straight = lengths[parentIndex] + Length(next.X - parent.X, next.Y - parent.Y);
                    if (Refused(straight, limit, known) && Refused(length, limit, known))
                    {
                        continue;
                    }

                    if (IsClearLine(clearance, parent, next, size, stops))
                    {
                        (length, via) = (straight, parentIndex);
                    }
                }

                if (Refused(length, limit, known))
                {
                    continue;
                }

                if (known < 0)
                {
                    order.Add(nextIndex);
                }

                (lengths[nextIndex], parents[nextIndex]) = (length, via);
                frontier.Enqueue(nextIndex, Priority(length, next));
            }
        }

        return new ReachMap(start, width, lengths, [.. order], parents);

        // Shortest first, then top to bottom, left to right (a placement's cells are within the field, below 256).
        static long Priority(int length, CellPosition p) => ((long)length << 16) | ((long)p.Y << 8) | (uint)p.X;

        // Too long, or no shorter than the way already found.
        static bool Refused(int length, int limit, int known) => length > limit || (known >= 0 && known <= length);
    }

    /// <summary>A search's buffers, kept per thread: the placements in the order reached, the placements done, the frontier.</summary>
    [ThreadStatic]
    private static SearchScratch? t_searchScratch;

    private sealed class SearchScratch
    {
        private bool[] _done = [];

        public List<int> Order { get; } = [];

        public PriorityQueue<int, long> Frontier { get; } = new();

        /// <summary>The done marks for <paramref name="cells"/> cells, all clear.</summary>
        public bool[] Done(int cells)
        {
            if (_done.Length < cells)
            {
                _done = new bool[cells];
            }
            else
            {
                Array.Clear(_done, 0, cells);
            }

            return _done;
        }
    }

    /// <summary>Where a walker in a siege has to stop: a placement whose footprint touches the moat (none outside a siege, or for one in it).</summary>
    private readonly record struct MoatStop(SiegeState? Siege, int Width, int Height)
    {
        public bool At(CellPosition p) => Siege is { } siege && siege.InMoat(new CellRect(p.X, p.Y, Width, Height));
    }

    /// <summary>
    /// Steps (8-way, one per placement) from each placement to the nearest one next to any of <paramref name="targets"/>, around obstacles and a
    /// siege's walls but through units (they move): the battle AI's way to a breach (ADR-106). Placements that cannot get there are missing.
    /// </summary>
    public static IReadOnlyDictionary<CellPosition, int> ApproachSteps(BattleState battle, BattleUnit unit, IEnumerable<BattleUnit> targets)
    {
        var rects = targets.Select(t => t.Rect).ToList();
        var cache = Searches.GetValue(battle, _ => new SearchCache());
        var key = cache.Scratch;
        key.Clear();
        ApproachKey(battle, unit, rects, key);
        var approaches = cache.Approaches.GetAlternateLookup<ReadOnlySpan<int>>();
        if (approaches.TryGetValue(CollectionsMarshal.AsSpan(key), out var known) && known.Moat == battle.Siege?.Moat)
        {
            return known.Steps;
        }

        var steps = FindApproachSteps(battle, unit, rects);
        if (cache.Approaches.Count >= SearchCache.Limit)
        {
            cache.Approaches.Clear();
        }

        approaches[CollectionsMarshal.AsSpan(key)] = new ApproachEntry(battle.Siege?.Moat, steps);
        return steps;
    }

    /// <summary>
    /// Everything <see cref="FindApproachSteps"/> reads, as numbers: the field's width; the unit's footprint
    /// and side; the standing siege structures (the layout compared by the moat, as in <see cref="ReachKey"/>); the obstacles; the zones that block
    /// it, each with the unit's own footprint when it stands in the field (it may step out over its own cells); and the targets' footprints.
    /// Other units do not block the way, so where the unit and they stand is not read.
    /// </summary>
    private static void ApproachKey(BattleState battle, BattleUnit unit, List<CellRect> targets, List<int> key)
    {
        Add(key, battle.Width, unit.Size, unit.Width, unit.Height);
        key.Add((int)unit.Side);
        AddStructures(battle, key);
        AddObstacles(battle, key);
        key.Add(-1);
        var own = battle.Units.Contains(unit) ? unit.Rect : default;
        var zones = battle.Zones;
        for (var i = 0; i < zones.Count; i++)
        {
            if (BattleZones.Blocks(zones[i], unit))
            {
                Add(key, zones[i].Rect);
                Add(key, own);
            }
        }

        foreach (var rect in targets)
        {
            Add(key, rect);
        }

        key.Add(targets.Count); // read from the end, the count tells the zones from the targets
    }

    private static Dictionary<CellPosition, int> FindApproachSteps(BattleState battle, BattleUnit unit, List<CellRect> rects)
    {
        var clearance = new Clearance(battle, unit, ignoreUnits: true);
        var size = unit.Size;
        var steps = new Dictionary<CellPosition, int>();
        var frontier = new Queue<CellPosition>();

        // A free placement lies inside the field, so the steps found so far are kept in an array over its cells as well (-1: none yet).
        var width = battle.Width;
        var known = new int[width * BattleState.Height];
        Array.Fill(known, -1);
        for (var y = 0; y <= BattleState.Height - size; y++)
        {
            for (var x = 0; x <= width - size; x++)
            {
                var p = new CellPosition(x, y);
                if (clearance.IsFree(p, size) && IsNextToAny(unit.RectAt(p), rects))
                {
                    steps[p] = known[(y * width) + x] = 0;
                    frontier.Enqueue(p);
                }
            }
        }

        while (frontier.TryDequeue(out var current))
        {
            foreach (var (dx, dy) in Steps)
            {
                var next = current.Offset(dx, dy);
                if (!clearance.IsFree(next, size) || known[(next.Y * width) + next.X] >= 0
                    || (dx != 0 && dy != 0 && !clearance.IsFree(current.Offset(dx, 0), size) && !clearance.IsFree(current.Offset(0, dy), size)))
                {
                    continue;
                }

                steps[next] = known[(next.Y * width) + next.X] = known[(current.Y * width) + current.X] + 1;
                frontier.Enqueue(next);
            }
        }

        return steps;

        static bool IsNextToAny(CellRect footprint, List<CellRect> rects)
        {
            foreach (var rect in rects)
            {
                if (footprint.IsAdjacentTo(rect))
                {
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>
    /// A battle's searches (and its look-ahead copies'), by their keys: reaches (<see cref="ReachKey"/>) and approaches (<see cref="ApproachKey"/>).
    /// Each table is emptied when it holds <see cref="Limit"/> searches; a search found again is the one the key would give, so what is kept
    /// changes only how fast an answer comes.
    /// </summary>
    private sealed class SearchCache
    {
        /// <summary>How many searches of a kind are kept at most (a round with its look-ahead makes a few hundred).</summary>
        public const int Limit = 1024;

        public Dictionary<int[], ReachEntry> Reaches { get; } = new(KeyComparer.Instance);

        public Dictionary<int[], ApproachEntry> Approaches { get; } = new(KeyComparer.Instance);

        /// <summary>The key being built, so a hit allocates nothing.</summary>
        public List<int> Scratch { get; } = [];
    }

    /// <summary>A kept reach, with the moat of the siege it was searched in (null outside a siege).</summary>
    private sealed record ReachEntry(IReadOnlyList<CellRect>? Moat, ReachMap Reach);

    /// <summary>Kept approach steps, with the moat of the siege they were found in (null outside a siege).</summary>
    private sealed record ApproachEntry(IReadOnlyList<CellRect>? Moat, Dictionary<CellPosition, int> Steps);

    /// <summary>Compares keys by their numbers; a key being built is looked up as a span, without copying it.</summary>
    private sealed class KeyComparer : IEqualityComparer<int[]>, IAlternateEqualityComparer<ReadOnlySpan<int>, int[]>
    {
        public static KeyComparer Instance { get; } = new();

        public bool Equals(int[]? x, int[]? y) => x is null || y is null ? x == y : x.AsSpan().SequenceEqual(y);

        public int GetHashCode(int[] key) => Hash(key);

        public bool Equals(ReadOnlySpan<int> alternate, int[] other) => alternate.SequenceEqual(other);

        public int GetHashCode(ReadOnlySpan<int> alternate) => Hash(alternate);

        public int[] Create(ReadOnlySpan<int> alternate) => alternate.ToArray();

        private static int Hash(ReadOnlySpan<int> key)
        {
            var hash = default(HashCode);
            hash.AddBytes(MemoryMarshal.AsBytes(key));
            return hash.ToHashCode();
        }
    }
}
