using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using EternalWars.Core.Domain.Creatures;

namespace EternalWars.Core.Domain.Battles;

/// <summary>
/// Footprint-aware geometry queries on a battle: where a unit can go, whom it can hit, what blocks a shot.
/// Pure functions of <see cref="BattleState"/>; used by the rules, the battle AI and views alike.
/// </summary>
/// <remarks>
/// Movement is measured as a circle (ADR-089, CMB-9): a unit reaches a placement whose path from where it stands is at most its Speed + 0.25
/// cells long (<see cref="ReachSlack"/>), the path running at any angle (the straight-line distance on an open field, the way around obstacles
/// otherwise). Lengths are in thousandths of a cell (<see cref="Unit"/>), integers, so every machine computes the same. A footprint may only
/// stand where all of its cells are inside the field and free of obstacles and other units (clearance, checked in O(1) with a prefix-sum
/// table). A diagonal step needs at least one of the two orthogonal intermediate placements to be free, so units cannot squeeze through
/// corners. Flyers and teleporters land on any free placement within the same straight-line distance.
/// <para>
/// A reach (and the AI's approach steps) is searched once and kept beside its battle by everything the search reads (<see cref="ReachKey"/>,
/// <see cref="ApproachKey"/>), so it is handed out again for any unit, or look-ahead copy of the battle, that would make the same search; the
/// dictionaries handed out are shared, never changed.
/// </para>
/// </remarks>
public static class BattleGrid
{
    /// <summary>Lengths on the battlefield are in thousandths of a cell.</summary>
    public const int Unit = 1000;

    /// <summary>What a unit may move beyond its Speed (0.25 of a cell), so the reach is a round circle rather than one with spikes (CMB-9).</summary>
    public const int ReachSlack = 250;

    private static readonly (int Dx, int Dy)[] Steps = [(0, -1), (1, -1), (1, 0), (1, 1), (0, 1), (-1, 1), (-1, 0), (-1, -1)];

    /// <summary>The straight-line length of (<paramref name="dx"/>, <paramref name="dy"/>) cells in <see cref="Unit"/>s, rounded down.</summary>
    public static int Length(int dx, int dy)
    {
        var (ax, ay) = (Math.Abs(dx), Math.Abs(dy));
        return ax < LengthTableSide && ay < LengthTableSide ? LengthTable[(ay * LengthTableSide) + ax] : SquareRootLength(dx, dy);
    }

    /// <summary>The lengths of the offsets within a siege field's width, worked out once (the searches ask for them on every step).</summary>
    private const int LengthTableSide = BattleState.SiegeWidth + 1;

    private static readonly int[] LengthTable = [.. Enumerable.Range(0, LengthTableSide * LengthTableSide)
        .Select(i => SquareRootLength(i % LengthTableSide, i / LengthTableSide))];

    private static int SquareRootLength(int dx, int dy)
    {
        var squared = (((long)dx * dx) + ((long)dy * dy)) * Unit * Unit;
        var root = (long)Math.Sqrt(squared);
        while (root * root > squared)
        {
            root--;
        }

        while ((root + 1) * (root + 1) <= squared)
        {
            root++;
        }

        return (int)root;
    }

    /// <summary>How far a unit may move this turn, in <see cref="Unit"/>s: its Speed plus <see cref="ReachSlack"/>.</summary>
    public static int MoveLimit(BattleState battle, BattleUnit unit) => (battle.SpeedOf(unit) * Unit) + ReachSlack;

    /// <summary>
    /// Every placement the unit can move to this turn (top-left cell → path length in <see cref="Unit"/>s), including where it stands (0).
    /// Walkers: the shortest path at any angle (Theta*: a path may go straight on from an earlier placement when the line from there is clear).
    /// Flyers and teleporters: the straight-line distance.
    /// </summary>
    public static IReadOnlyDictionary<CellPosition, int> Reachable(BattleState battle, BattleUnit unit) => Search(battle, unit).Reach;

    /// <summary>
    /// The placements the unit passes on its way to <paramref name="to"/>, from where it stands to <paramref name="to"/> (ADR-149): for a walker
    /// every placement its top-left cell goes through along the path <see cref="Reachable"/> found; for a flyer or teleporter only the two ends.
    /// Empty when it cannot get there.
    /// </summary>
    public static IReadOnlyList<CellPosition> Path(BattleState battle, BattleUnit unit, CellPosition to)
    {
        var (reach, parent) = Search(battle, unit);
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
            corners.Add(parent[corners[^1]]);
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

    /// <summary>The unit's reach and each placement's parent on its path, from the battle's cache when a search with the same key was made.</summary>
    private static (Dictionary<CellPosition, int> Reach, Dictionary<CellPosition, CellPosition> Parent) Search(BattleState battle, BattleUnit unit)
    {
        var cache = Searches.GetValue(battle, _ => new SearchCache());
        var key = cache.Scratch;
        key.Clear();
        ReachKey(battle, unit, key);
        var reaches = cache.Reaches.GetAlternateLookup<ReadOnlySpan<int>>();
        if (reaches.TryGetValue(CollectionsMarshal.AsSpan(key), out var known) && known.Moat == battle.Siege?.Moat)
        {
            return (known.Reach, known.Parent);
        }

        var reach = Search(battle, unit, out var parent);
        if (cache.Reaches.Count >= SearchCache.Limit)
        {
            cache.Reaches.Clear();
        }

        reaches[CollectionsMarshal.AsSpan(key)] = new ReachEntry(battle.Siege?.Moat, reach, parent);
        return (reach, parent);
    }

    /// <summary>
    /// Everything <see cref="Search(BattleState, BattleUnit, out Dictionary{CellPosition, CellPosition})"/> reads, as numbers: the field's
    /// width; the unit's place, footprint, side, move limit and whether it flies, is held or stands in the field; whether the moat stops it;
    /// the standing siege structures (the siege's layout is compared by its moat, which never changes and which its copies share); the obstacles;
    /// the other living units' footprints; and the zones that block it. Two equal keys give the same search, whichever unit asks, so a kept one
    /// can be handed out again.
    /// </summary>
    private static void ReachKey(BattleState battle, BattleUnit unit, List<int> key)
    {
        key.AddRange([battle.Width, unit.Position.X, unit.Position.Y, unit.Size, unit.Width, unit.Height, (int)unit.Side, MoveLimit(battle, unit)]);
        key.Add((unit.MovesFreely ? 1 : 0) | (unit.IsFixed ? 2 : 0) | (battle.Units.Contains(unit) ? 4 : 0)
                | (SiegeRules.FearsMoat(battle, unit.Side) && battle.Siege!.InMoat(unit.Rect) ? 8 : 0));
        if (battle.Siege is { } siege)
        {
            foreach (var structure in siege.Structures)
            {
                key.Add(structure.IsStanding ? structure.Id : -structure.Id - 1);
            }
        }

        key.Add(battle.Obstacles.Count);
        foreach (var obstacle in battle.Obstacles)
        {
            var rect = obstacle.Rect;
            key.AddRange([rect.X, rect.Y, rect.Width, rect.Height]);
        }

        foreach (var other in battle.Units)
        {
            if (other != unit && other.IsAlive)
            {
                key.AddRange([other.Position.X, other.Position.Y, other.Width, other.Height]);
            }
        }

        key.Add(-1);
        foreach (var zone in battle.Zones)
        {
            if (BattleZones.Blocks(zone, unit))
            {
                key.AddRange([zone.Rect.X, zone.Rect.Y, zone.Rect.Width, zone.Rect.Height]);
            }
        }
    }

    private static Dictionary<CellPosition, int> Search(BattleState battle, BattleUnit unit, out Dictionary<CellPosition, CellPosition> parent)
    {
        parent = new Dictionary<CellPosition, CellPosition> { [unit.Position] = unit.Position };
        var clearance = new Clearance(battle, unit);
        var size = unit.Size;
        var limit = MoveLimit(battle, unit);
        var speed = limit / Unit;
        var start = unit.Position;
        var result = new Dictionary<CellPosition, int> { [start] = 0 };
        if (unit.IsFixed)
        {
            return result; // the keep's stack stays in the keep, rooted stacks where they were called (ADR-120)
        }

        if (unit.MovesFreely)
        {
            for (var y = start.Y - speed; y <= start.Y + speed; y++)
            {
                for (var x = start.X - speed; x <= start.X + speed; x++)
                {
                    var p = new CellPosition(x, y);
                    var length = Length(x - start.X, y - start.Y);
                    if (length <= limit && clearance.IsFree(p, size))
                    {
                        result.TryAdd(p, length);
                    }
                }
            }

            return result;
        }

        // In a siege an attacker that walks into the moat stops there (ADR-106); one already in it moves on freely.
        var siege = battle.Siege;
        var moatStops = SiegeRules.FearsMoat(battle, unit.Side) && !siege!.InMoat(unit.Rect);
        bool StopsAt(CellPosition p) => moatStops && siege!.InMoat(unit.RectAt(p));
        Func<CellPosition, bool>? stops = moatStops ? StopsAt : null;

        // Every placement a walker reaches is inside the field (it must be free there), so the search keeps its state in arrays over the field's
        // cells. The placements are handed out in the order they were first reached, as the result has always been.
        var width = battle.Width;
        var cells = width * BattleState.Height;
        var lengths = new int[cells];
        var parents = new int[cells];
        var done = new bool[cells];
        Array.Fill(lengths, -1);
        var order = new List<int>();
        int Index(CellPosition p) => (p.Y * width) + p.X;
        CellPosition At(int index) => new(index % width, index / width);

        var origin = Index(start);
        (lengths[origin], parents[origin]) = (0, origin);
        var frontier = new PriorityQueue<int, long>();
        frontier.Enqueue(origin, Priority(0, start));
        while (frontier.TryDequeue(out var currentIndex, out var priority))
        {
            var current = At(currentIndex);
            if (priority >> 16 != lengths[currentIndex] || done[currentIndex] || StopsAt(current))
            {
                continue;
            }

            done[currentIndex] = true;
            foreach (var (dx, dy) in Steps)
            {
                var next = current.Offset(dx, dy);
                if (!clearance.IsFree(next, size) || done[Index(next)])
                {
                    continue;
                }

                if (dx != 0 && dy != 0 && !clearance.IsFree(current.Offset(dx, 0), size) && !clearance.IsFree(current.Offset(0, dy), size))
                {
                    continue;
                }

                var fromIndex = parents[currentIndex];
                var from = At(fromIndex);
                if (fromIndex == currentIndex || !IsClearLine(clearance, from, next, size, stops))
                {
                    (from, fromIndex) = (current, currentIndex);
                }

                var nextIndex = Index(next);
                var length = lengths[fromIndex] + Length(next.X - from.X, next.Y - from.Y);
                if (length > limit || (lengths[nextIndex] >= 0 && lengths[nextIndex] <= length))
                {
                    continue;
                }

                if (lengths[nextIndex] < 0)
                {
                    order.Add(nextIndex);
                }

                (lengths[nextIndex], parents[nextIndex]) = (length, fromIndex);
                frontier.Enqueue(nextIndex, Priority(length, next));
            }
        }

        foreach (var index in order)
        {
            var placement = At(index);
            result[placement] = lengths[index];
            parent[placement] = At(parents[index]);
        }

        return result;

        // Shortest first, then top to bottom, left to right (a placement's cells are within the field, below 256).
        static long Priority(int length, CellPosition p) => ((long)length << 16) | ((long)p.Y << 8) | (uint)p.X;
    }

    /// <summary>
    /// Placements from which <paramref name="unit"/> can melee <paramref name="target"/> this turn, closest first
    /// (then top-to-bottom, left-to-right, so the order is deterministic).
    /// </summary>
    public static IReadOnlyList<CellPosition> AttackPositions(BattleState battle, BattleUnit unit, BattleUnit target) =>
        CanMelee(unit, target) ? AttackPositions(Reachable(battle, unit), unit, target) : [];

    /// <summary>
    /// <see cref="AttackPositions(BattleState, BattleUnit, BattleUnit)"/> from the unit's <paramref name="reach"/> (<see cref="Reachable"/>), for
    /// weighing many targets with one search.
    /// </summary>
    public static IReadOnlyList<CellPosition> AttackPositions(IReadOnlyDictionary<CellPosition, int> reach, BattleUnit unit, BattleUnit target)
    {
        if (!CanMelee(unit, target))
        {
            return [];
        }

        var rect = target.Rect;
        List<(CellPosition At, int Length)>? spots = null;
        foreach (var (at, length) in reach)
        {
            if (unit.RectAt(at).IsAdjacentTo(rect))
            {
                (spots ??= []).Add((at, length));
            }
        }

        if (spots is null)
        {
            return [];
        }

        // Closest first, then top-to-bottom, left-to-right: placements are distinct, so the order is total.
        spots.Sort((a, b) => a.Length != b.Length ? a.Length.CompareTo(b.Length) : a.At.Y != b.At.Y ? a.At.Y.CompareTo(b.At.Y) : a.At.X.CompareTo(b.At.X));
        return spots.ConvertAll(s => s.At);
    }

    private static bool CanMelee(BattleUnit unit, BattleUnit target) =>
        !(unit.IsMachine || target.InKeep || unit.Has(Magic.SpellStatus.NoAttack) || !CanBeAttacked(unit, target, melee: true));

    /// <summary>Placements from which the unit can hit the structure in melee this turn (the gate, ADR-120), closest first.</summary>
    public static IReadOnlyList<CellPosition> StructureAttackPositions(BattleState battle, BattleUnit unit, SiegeStructure structure) =>
        unit.IsMachine || !structure.IsStanding ? [] : Reachable(battle, unit)
            .Where(r => unit.RectAt(r.Key).IsAdjacentTo(structure.Rect))
            .OrderBy(r => r.Value).ThenBy(r => r.Key.Y).ThenBy(r => r.Key.X)
            .Select(r => r.Key)
            .ToList();

    /// <summary>
    /// Whether the unit's footprint fits at <paramref name="topLeft"/>: inside the field, no obstacle, no other living unit. The footprint is held
    /// against each thing that blocks (as <see cref="Clearance"/> marks them), so one placement costs no table over the field.
    /// </summary>
    public static bool IsFree(BattleState battle, BattleUnit unit, CellPosition topLeft)
    {
        var footprint = new CellRect(topLeft, unit.Size);
        if (footprint.X < 0 || footprint.Y < 0 || footprint.Right > battle.Width || footprint.Bottom > BattleState.Height)
        {
            return false;
        }

        foreach (var obstacle in battle.Obstacles)
        {
            if (Hits(obstacle.Rect, footprint))
            {
                return false;
            }
        }

        if (battle.Siege is { } siege)
        {
            foreach (var structure in siege.Structures)
            {
                if (BlocksAsWall(structure, unit) && Hits(structure.Rect, footprint))
                {
                    return false;
                }
            }
        }

        foreach (var other in battle.Units)
        {
            if (other.IsAlive && other != unit && Hits(other.Rect, footprint))
            {
                return false;
            }
        }

        var own = battle.Units.Contains(unit) ? unit.Rect : default;
        foreach (var zone in battle.Zones)
        {
            if (Hits(zone.Rect, footprint) && BattleZones.Blocks(zone, unit) && !Covers(own, Overlap(zone.Rect, footprint)))
            {
                return false;
            }
        }

        return true;

        // A blocker with no cell (as Clearance marks nothing for it) never blocks.
        static bool Hits(CellRect blocker, CellRect footprint) => blocker.Width > 0 && blocker.Height > 0 && blocker.Intersects(footprint);

        static CellRect Overlap(CellRect a, CellRect b)
        {
            var (x, y) = (Math.Max(a.X, b.X), Math.Max(a.Y, b.Y));
            return new CellRect(x, y, Math.Min(a.Right, b.Right) - x, Math.Min(a.Bottom, b.Bottom) - y);
        }

        // Whether every cell of the (non-empty) part lies in the outer rectangle.
        static bool Covers(CellRect outer, CellRect part) =>
            part.X >= outer.X && part.Y >= outer.Y && part.Right <= outer.Right && part.Bottom <= outer.Bottom;
    }

    /// <summary>A siege structure that blocks the mover: standing on the field, and a wall section, or the gate for an attacker.</summary>
    private static bool BlocksAsWall(SiegeStructure structure, BattleUnit mover) =>
        structure.IsStanding && structure.OnField && (structure.Kind == SiegeStructureKind.Wall || mover.Side == BattleSide.Attacker);

    /// <summary>
    /// <see cref="IsFree"/> for many placements of one unit: the field is read once, when this is called, so the battle must not change while
    /// the answer is used.
    /// </summary>
    public static Func<CellPosition, bool> FreePlacements(BattleState battle, BattleUnit unit)
    {
        var clearance = new Clearance(battle, unit);
        var size = unit.Size;
        return topLeft => clearance.IsFree(topLeft, size);
    }

    public static IEnumerable<BattleUnit> AdjacentEnemies(BattleState battle, BattleUnit unit) =>
        battle.LivingUnits.Where(u => IsFoe(unit, u) && u.Rect.IsAdjacentTo(unit.Rect));

    /// <summary>Whether the unit fights the other: a stack of the other side, or for a frenzied stack (ADR-150) every other stack.</summary>
    public static bool IsFoe(BattleUnit unit, BattleUnit other) => other != unit && (other.Side != unit.Side || unit.Has(Magic.SpellStatus.Frenzied));

    /// <summary>Engagement hook: other living units of <paramref name="side"/> touching <paramref name="target"/>.</summary>
    public static int EngagingUnits(BattleState battle, BattleUnit target, BattleSide side, BattleUnit? except = null) =>
        battle.LivingUnits.Count(u => u.Side == side && u != except && u.Rect.IsAdjacentTo(target.Rect));

    /// <summary>Whether a shooter may fire at all: ammunition left and no enemy adjacent.</summary>
    public static bool CanShootNow(BattleState battle, BattleUnit unit) =>
        unit.Creature.IsRanged && unit.ShotsLeft > 0 && !unit.Has(Magic.SpellStatus.NoShoot | Magic.SpellStatus.NoAttack) && !HasAdjacentEnemy(battle, unit);

    /// <summary>Whether <see cref="AdjacentEnemies"/> finds any, asked without building the sequence (it sits under every shot the AI weighs).</summary>
    private static bool HasAdjacentEnemy(BattleState battle, BattleUnit unit)
    {
        foreach (var other in battle.Units)
        {
            if (other.IsAlive && IsFoe(unit, other) && other.Rect.IsAdjacentTo(unit.Rect))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Whether spells let the attacker hit the target (ADR-123): not one in Stasis, not an enemy that is Unseen, not one under Sanctuary in melee.
    /// </summary>
    public static bool CanBeAttacked(BattleUnit attacker, BattleUnit target, bool melee) =>
        !target.Has(Magic.SpellStatus.Stasis)
        && !(target.Side != attacker.Side && target.Has(Magic.SpellStatus.Unseen))
        && !(melee && target.Has(Magic.SpellStatus.Sanctuary));

    /// <summary>Whether <paramref name="unit"/> can shoot <paramref name="target"/>; <paramref name="penaltyEighths"/> is the shot's ranged penalty (<see cref="RangedPenaltyEighths"/>).</summary>
    public static bool CanShoot(BattleState battle, BattleUnit unit, BattleUnit target, out int penaltyEighths)
    {
        penaltyEighths = 0;
        if (!target.IsAlive || !IsFoe(unit, target) || !CanShootNow(battle, unit) || !CanBeAttacked(unit, target, melee: false))
        {
            return false;
        }

        // The siege engine fires at troops only from Advanced Ballistics (ADR-063).
        if (SiegeRules.IsSiegeEngine(battle, unit) && !WarMachines.CanTargetTroops(battle.Participant(unit.Side).Bonus.Ballistics))
        {
            return false;
        }

        // Sanctuary III (ADR-177): an enemy shooter needs a clear line to a screened stack.
        if (target.Has(Magic.SpellStatus.Screened) && target.Side != unit.Side && !IsClearShot(battle, unit, target))
        {
            return false;
        }

        penaltyEighths = RangedPenaltyEighths(battle, unit, target);
        return penaltyEighths <= BattleState.MaxRangedPenaltyEighths && !BattleZones.BlocksShot(battle, unit, target);
    }

    /// <summary>
    /// Whether the line of fire from the shooter to the target crosses no other living stack, obstacle or standing siege structure on the field
    /// (<see cref="LineOfFireCells"/>; Sanctuary III, ADR-177).
    /// </summary>
    public static bool IsClearShot(BattleState battle, BattleUnit shooter, BattleUnit target) =>
        LineOfFireCells(shooter.Rect, target.Rect).All(c =>
            shooter.Rect.Contains(c) || target.Rect.Contains(c)
            || (battle.UnitAt(c) is null && !battle.Obstacles.Any(o => o.Rect.Contains(c))
                && !(battle.Siege?.Structures.Any(s => s.IsStanding && s.OnField && s.Rect.Contains(c)) ?? false)));

    /// <summary>
    /// A shot's ranged penalty in eighths (ADR-070, ADR-072, CMB-6): the distance penalty and the cover add up, the shooter's Marksmanship is
    /// taken off (not below 0); above 7/8 the target cannot be shot. War machines have no distance penalty.
    /// </summary>
    public static int RangedPenaltyEighths(BattleState battle, BattleUnit shooter, BattleUnit target)
    {
        if (shooter.Has(Magic.SpellStatus.TrueShot))
        {
            return 0; // Hunter's Sight (ADR-123): no distance penalty, no cover
        }

        var distance = shooter.IsMachine ? 0 : DistancePenaltyEighths(shooter.Rect.DistanceTo(target.Rect));
        return Math.Max(0, distance + CoverEighths(battle, shooter, target) - battle.Participant(shooter.Side).Bonus.MarksmanshipEighths);
    }

    /// <summary>
    /// The distance penalty: 1/8 per whole 10 cells between the footprints (0–9 none, 10–19 1/8, …), the distance measured like movement, as a
    /// straight line (<see cref="CellRect.DistanceTo"/>, in <see cref="Unit"/>s; CMB-9).
    /// </summary>
    public static int DistancePenaltyEighths(int distanceBetween) => Math.Max(0, distanceBetween) / (BattleState.DistancePenaltyCells * Unit);

    /// <summary>
    /// Sum of cover from every unit (either side) and obstacle the line of fire passes through, each counted once
    /// (ADR-035). The line runs from the centre of the shooter's footprint to the centre of the target's. In a siege an attacker's shot across a
    /// standing wall section or the gate takes the wall's 1/2 once (ADR-106; the defenders shoot out freely, assumed).
    /// </summary>
    /// <remarks>
    /// The line's cells are gathered once into a buffer kept per thread, and only what overlaps their bounds is held against them: a stack counts
    /// when it is the one <see cref="BattleState.UnitAt"/> finds on one of the cells, an obstacle when it covers one.
    /// </remarks>
    public static int CoverEighths(BattleState battle, BattleUnit shooter, BattleUnit target)
    {
        var line = t_line ??= [];
        var candidates = t_candidates ??= [];
        line.Clear();
        candidates.Clear();
        var bounds = LineOfFire(shooter.Rect, target.Rect, line);
        var cover = 0;

        // Stacks: the first living stack on each cell (UnitAt), but the shooter and the target, each once. A stack off the line's bounds is on
        // none of its cells, so leaving it out changes no cell's first stack.
        foreach (var unit in battle.Units)
        {
            if (unit.IsAlive && unit.Rect.Intersects(bounds))
            {
                candidates.Add(unit);
            }
        }

        var counted = 0UL; // candidates counted, by index; past 64 of them the list is asked instead
        List<BattleUnit>? more = null;
        foreach (var cell in line)
        {
            for (var i = 0; i < candidates.Count; i++)
            {
                var unit = candidates[i];
                if (!unit.Rect.Contains(cell))
                {
                    continue;
                }

                if (unit != shooter && unit != target)
                {
                    if (i < 64 ? (counted & (1UL << i)) == 0 : !(more ??= []).Contains(unit))
                    {
                        if (i < 64)
                        {
                            counted |= 1UL << i;
                        }
                        else
                        {
                            more!.Add(unit);
                        }

                        cover += unit.Creature.Size.CoverEighths();
                    }
                }

                break;
            }
        }

        // Obstacles: each that covers a cell of the line, once (equal ones count once).
        var obstacles = battle.Obstacles;
        for (var i = 0; i < obstacles.Count; i++)
        {
            if (IsOnLine(obstacles[i].Rect) && !CountedBefore(i))
            {
                cover += obstacles[i].Class.CoverEighths();
            }
        }

        // In a siege an attacker's shot across a standing wall section or the gate takes the wall's 1/2 once; the keep's stack is behind the keep's
        // walls (ADR-120): the same 1/2 as a wall, once.
        var wall = target.InKeep;
        if (!wall && shooter.Side == BattleSide.Attacker && battle.Siege is { } siege)
        {
            foreach (var structure in siege.Structures)
            {
                if (structure.IsStanding && structure.OnField && IsOnLine(structure.Rect))
                {
                    wall = true;
                    break;
                }
            }
        }

        return cover + (wall ? ObstacleClass.Wall.CoverEighths() : 0);

        bool IsOnLine(CellRect rect)
        {
            if (!rect.Intersects(bounds))
            {
                return false;
            }

            foreach (var cell in line)
            {
                if (rect.Contains(cell))
                {
                    return true;
                }
            }

            return false;
        }

        bool CountedBefore(int index)
        {
            for (var j = 0; j < index; j++)
            {
                if (obstacles[j] == obstacles[index] && IsOnLine(obstacles[j].Rect))
                {
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>The line of fire's cells and the stacks that may stand on them, reused by <see cref="CoverEighths"/> on each thread.</summary>
    [ThreadStatic]
    private static List<CellPosition>? t_line;

    [ThreadStatic]
    private static List<BattleUnit>? t_candidates;

    /// <summary>
    /// Supercover of the segment between the two footprint centres: every cell the segment passes through or
    /// touches (a line through a grid corner also counts the two cells beside the corner). Integer maths only.
    /// </summary>
    public static IEnumerable<CellPosition> LineOfFireCells(CellRect from, CellRect to)
    {
        var (ax, ay) = from.Center2;
        var (bx, by) = to.Center2;
        var (minX, maxX) = (Math.Min(ax, bx), Math.Max(ax, bx));
        var (minY, maxY) = (Math.Min(ay, by), Math.Max(ay, by));

        for (var cy = (minY / 2) - 1; cy <= (maxY / 2) + 1; cy++)
        {
            for (var cx = (minX / 2) - 1; cx <= (maxX / 2) + 1; cx++)
            {
                if (IsOnSegment(ax, ay, bx, by, cx, cy))
                {
                    yield return new CellPosition(cx, cy);
                }
            }
        }
    }

    /// <summary>
    /// <see cref="LineOfFireCells"/> added to <paramref name="cells"/>, in the same order, with nothing allocated; returns the rectangle the cells
    /// lie in (empty when there are none).
    /// </summary>
    private static CellRect LineOfFire(CellRect from, CellRect to, List<CellPosition> cells)
    {
        var (ax, ay) = from.Center2;
        var (bx, by) = to.Center2;
        var (minX, maxX) = (Math.Min(ax, bx), Math.Max(ax, bx));
        var (minY, maxY) = (Math.Min(ay, by), Math.Max(ay, by));
        var (left, top, right, bottom) = (int.MaxValue, int.MaxValue, int.MinValue, int.MinValue);
        for (var cy = (minY / 2) - 1; cy <= (maxY / 2) + 1; cy++)
        {
            for (var cx = (minX / 2) - 1; cx <= (maxX / 2) + 1; cx++)
            {
                if (IsOnSegment(ax, ay, bx, by, cx, cy))
                {
                    cells.Add(new CellPosition(cx, cy));
                    (left, top, right, bottom) = (Math.Min(left, cx), Math.Min(top, cy), Math.Max(right, cx), Math.Max(bottom, cy));
                }
            }
        }

        return cells.Count == 0 ? default : new CellRect(left, top, right - left + 1, bottom - top + 1);
    }

    /// <summary>
    /// Whether the segment from (<paramref name="ax"/>, <paramref name="ay"/>) to (<paramref name="bx"/>, <paramref name="by"/>) in doubled
    /// coordinates passes through or touches the cell (<paramref name="cx"/>, <paramref name="cy"/>): the closed square [2cx, 2cx+2] × [2cy, 2cy+2]
    /// overlaps the segment's bounds and its corners do not all lie strictly on one side of the line.
    /// </summary>
    private static bool IsOnSegment(int ax, int ay, int bx, int by, int cx, int cy)
    {
        var (minX, maxX) = (Math.Min(ax, bx), Math.Max(ax, bx));
        var (minY, maxY) = (Math.Min(ay, by), Math.Max(ay, by));
        if (2 * cx > maxX || (2 * cx) + 2 < minX || 2 * cy > maxY || (2 * cy) + 2 < minY)
        {
            return false;
        }

        var positive = 0;
        var negative = 0;
        Corner(2 * cx, 2 * cy);
        Corner((2 * cx) + 2, 2 * cy);
        Corner(2 * cx, (2 * cy) + 2);
        Corner((2 * cx) + 2, (2 * cy) + 2);
        return positive < 4 && negative < 4;

        void Corner(int px, int py)
        {
            var side = ((long)(bx - ax) * (py - ay)) - ((long)(by - ay) * (px - ax));
            if (side > 0)
            {
                positive++;
            }
            else if (side < 0)
            {
                negative++;
            }
        }
    }

    /// <summary>
    /// Whether the footprint can slide straight from <paramref name="from"/> to <paramref name="to"/>: every placement its top-left cell passes
    /// through is free. Where the line crosses a grid corner exactly, one of the two placements beside the corner is enough (as for a diagonal
    /// step). A placement where the mover would have to stop (<paramref name="stops"/>: the moat) ends the line unless it is <paramref name="to"/>.
    /// </summary>
    private static bool IsClearLine(Clearance clearance, CellPosition from, CellPosition to, int size, Func<CellPosition, bool>? stops = null)
    {
        int nx = Math.Abs(to.X - from.X), ny = Math.Abs(to.Y - from.Y);
        int sx = Math.Sign(to.X - from.X), sy = Math.Sign(to.Y - from.Y);
        var (x, y) = (from.X, from.Y);
        for (int ix = 0, iy = 0; ix < nx || iy < ny;)
        {
            var decision = ((1 + (2L * ix)) * ny) - ((1 + (2L * iy)) * nx);
            if (decision == 0)
            {
                if (!Passable(clearance, new CellPosition(x + sx, y), to, size, stops) && !Passable(clearance, new CellPosition(x, y + sy), to, size, stops))
                {
                    return false;
                }

                x += sx;
                y += sy;
                ix++;
                iy++;
            }
            else if (decision < 0)
            {
                x += sx;
                ix++;
            }
            else
            {
                y += sy;
                iy++;
            }

            if (!Passable(clearance, new CellPosition(x, y), to, size, stops))
            {
                return false;
            }
        }

        return true;
    }

    private static bool Passable(Clearance clearance, CellPosition p, CellPosition to, int size, Func<CellPosition, bool>? stops) =>
        clearance.IsFree(p, size) && (stops is null || p == to || !stops(p));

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
        key.AddRange([battle.Width, unit.Size, unit.Width, unit.Height, (int)unit.Side]);
        if (battle.Siege is { } siege)
        {
            foreach (var structure in siege.Structures)
            {
                key.Add(structure.IsStanding ? structure.Id : -structure.Id - 1);
            }
        }

        key.Add(battle.Obstacles.Count);
        foreach (var obstacle in battle.Obstacles)
        {
            var rect = obstacle.Rect;
            key.AddRange([rect.X, rect.Y, rect.Width, rect.Height]);
        }

        key.Add(-1);
        var own = battle.Units.Contains(unit) ? unit.Rect : default;
        foreach (var zone in battle.Zones)
        {
            if (BattleZones.Blocks(zone, unit))
            {
                key.AddRange([zone.Rect.X, zone.Rect.Y, zone.Rect.Width, zone.Rect.Height, own.X, own.Y, own.Width, own.Height]);
            }
        }

        foreach (var rect in targets)
        {
            key.AddRange([rect.X, rect.Y, rect.Width, rect.Height]);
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
    private sealed record ReachEntry(IReadOnlyList<CellRect>? Moat, Dictionary<CellPosition, int> Reach, Dictionary<CellPosition, CellPosition> Parent);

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

    /// <summary>
    /// Free-cell lookup for placing one unit's footprint: obstacles, a siege's standing walls (the gate only for attackers) and every other living
    /// unit block.
    /// </summary>
    private sealed class Clearance
    {
        private readonly int[] _blockedPrefix; // (x, y) at y * (width + 1) + x: the blocked cells left of x and above y
        private readonly int _stride;
        private readonly int _width;

        public Clearance(BattleState battle, BattleUnit mover, bool ignoreUnits = false)
        {
            (_width, _stride) = (battle.Width, battle.Width + 1);
            var blocked = new bool[battle.Width * BattleState.Height]; // (x, y) at y * width + x
            foreach (var obstacle in battle.Obstacles)
            {
                Block(obstacle.Rect);
            }

            if (battle.Siege is { } siege)
            {
                foreach (var structure in siege.Structures)
                {
                    if (BlocksAsWall(structure, mover))
                    {
                        Block(structure.Rect);
                    }
                }
            }

            if (!ignoreUnits)
            {
                foreach (var other in battle.Units)
                {
                    if (other.IsAlive && other != mover)
                    {
                        Block(other.Rect);
                    }
                }
            }

            // Blocking zones (ADR-149) keep walkers out, but a stack already standing in one may step out over its own cells.
            var own = battle.Units.Contains(mover) ? mover.Rect : default;
            foreach (var zone in battle.Zones)
            {
                if (BattleZones.Blocks(zone, mover))
                {
                    Block(zone.Rect, own);
                }
            }

            var p = _blockedPrefix = new int[_stride * (BattleState.Height + 1)];
            for (var x = 0; x < battle.Width; x++)
            {
                for (var y = 0; y < BattleState.Height; y++)
                {
                    p[((y + 1) * _stride) + x + 1] = (blocked[(y * _width) + x] ? 1 : 0) + p[((y + 1) * _stride) + x] + p[(y * _stride) + x + 1] - p[(y * _stride) + x];
                }
            }

            // Marks the rectangle's cells inside the field, but those of the rectangle to spare.
            void Block(CellRect rect, CellRect spare = default)
            {
                for (var y = Math.Max(0, rect.Y); y < Math.Min(BattleState.Height, rect.Bottom); y++)
                {
                    for (var x = Math.Max(0, rect.X); x < Math.Min(_width, rect.Right); x++)
                    {
                        if (!spare.Contains(new CellPosition(x, y)))
                        {
                            blocked[(y * _width) + x] = true;
                        }
                    }
                }
            }
        }

        public bool IsFree(CellPosition topLeft, int size)
        {
            var (left, top, right, bottom) = (topLeft.X, topLeft.Y, topLeft.X + size, topLeft.Y + size);
            if (left < 0 || top < 0 || right > _width || bottom > BattleState.Height)
            {
                return false; // outside the field (BattleState.IsInside)
            }

            var p = _blockedPrefix;
            return p[(bottom * _stride) + right] - p[(bottom * _stride) + left] - p[(top * _stride) + right] + p[(top * _stride) + left] == 0;
        }
    }
}
