using EternalWars.Core.Domain.Creatures;

namespace EternalWars.Core.Domain.Battles;

public static partial class BattleGrid
{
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
}
