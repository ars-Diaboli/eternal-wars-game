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
public static partial class BattleGrid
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

        // Only a placement whose top-left cell lies in the box round the target can stand next to it: those are looked up in the reach, rather
        // than the whole reach walked (ADR-539).
        var rect = target.Rect;
        var spots = t_spots ??= [];
        spots.Clear();
        for (var y = rect.Y - unit.Height; y <= rect.Bottom; y++)
        {
            for (var x = rect.X - unit.Width; x <= rect.Right; x++)
            {
                var at = new CellPosition(x, y);
                if (unit.RectAt(at).IsAdjacentTo(rect) && reach.TryGetValue(at, out var length))
                {
                    spots.Add((at, length));
                }
            }
        }

        if (spots.Count == 0)
        {
            return [];
        }

        // Closest first, then top-to-bottom, left-to-right: placements are distinct, so the order is total.
        spots.Sort(static (a, b) => a.Length != b.Length ? a.Length.CompareTo(b.Length) : a.At.Y != b.At.Y ? a.At.Y.CompareTo(b.At.Y) : a.At.X.CompareTo(b.At.X));
        var positions = new List<CellPosition>(spots.Count);
        foreach (var (at, _) in spots)
        {
            positions.Add(at);
        }

        return positions;
    }

    /// <summary>The placements next to a target that <see cref="AttackPositions(IReadOnlyDictionary{CellPosition, int}, BattleUnit, BattleUnit)"/> sorts, reused on each thread.</summary>
    [ThreadStatic]
    private static List<(CellPosition At, int Length)>? t_spots;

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

        for (var i = 0; i < battle.Obstacles.Count; i++)
        {
            var obstacle = battle.Obstacles[i];
            if (Hits(obstacle.Rect, footprint))
            {
                return false;
            }
        }

        if (battle.Siege is { } siege)
        {
            for (var j = 0; j < siege.Structures.Count; j++)
            {
                var structure = siege.Structures[j];
                if (BlocksAsWall(structure, unit) && Hits(structure.Rect, footprint))
                {
                    return false;
                }
            }
        }

        for (var i = 0; i < battle.Units.Count; i++)
        {
            var other = battle.Units[i];
            if (other.IsAlive && other != unit && Hits(other.Rect, footprint))
            {
                return false;
            }
        }

        var own = battle.Units.Contains(unit) ? unit.Rect : default;
        for (var i = 0; i < battle.Zones.Count; i++)
        {
            var zone = battle.Zones[i];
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
        for (var i = 0; i < battle.Units.Count; i++)
        {
            var other = battle.Units[i];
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
        for (var i = 0; i < battle.Units.Count; i++)
        {
            var unit = battle.Units[i];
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
            for (var j = 0; j < siege.Structures.Count; j++)
            {
                var structure = siege.Structures[j];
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
    private static bool IsClearLine(Clearance clearance, CellPosition from, CellPosition to, int size, MoatStop stops)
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

    private static bool Passable(Clearance clearance, CellPosition p, CellPosition to, int size, MoatStop stops) =>
        clearance.IsFree(p, size) && (p == to || !stops.At(p));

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
            for (var i = 0; i < battle.Obstacles.Count; i++)
            {
                var obstacle = battle.Obstacles[i];
                Block(obstacle.Rect);
            }

            if (battle.Siege is { } siege)
            {
                for (var j = 0; j < siege.Structures.Count; j++)
                {
                    var structure = siege.Structures[j];
                    if (BlocksAsWall(structure, mover))
                    {
                        Block(structure.Rect);
                    }
                }
            }

            if (!ignoreUnits)
            {
                for (var i = 0; i < battle.Units.Count; i++)
                {
                    var other = battle.Units[i];
                    if (other.IsAlive && other != mover)
                    {
                        Block(other.Rect);
                    }
                }
            }

            // Blocking zones (ADR-149) keep walkers out, but a stack already standing in one may step out over its own cells.
            var own = battle.Units.Contains(mover) ? mover.Rect : default;
            for (var i = 0; i < battle.Zones.Count; i++)
            {
                var zone = battle.Zones[i];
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
