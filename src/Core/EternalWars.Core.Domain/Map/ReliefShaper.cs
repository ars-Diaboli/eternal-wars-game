using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Objects;

namespace EternalWars.Core.Domain.Map;

/// <summary>
/// Shapes the ground's height (ADR-181, ADR-182): from terrain, and levelled under objects. Pure and deterministic,
/// no randomness; the generator adds its noise on top. Looks only: no rule reads the result.
/// </summary>
public static class ReliefShaper
{
    /// <summary>How far, in corners, a height blends into its neighbours (about 3 tiles, ADR-182 e).</summary>
    public const int BlendRadius = 3;

    /// <summary>How far, in corners, a cliff keeps rising into rock and a bed keeps sinking under water (ADR-478).</summary>
    public const int DepthReach = 4;

    /// <summary>How far, in corners, the ground under rock reaches in from the land around it (the cliff's foot, ADR-478).</summary>
    public const int FootRadius = BlendRadius + DepthReach;

    /// <summary>How far, in corners, a change of terrain can move heights when shaping from terrain.</summary>
    public const int ShapeReach = FootRadius + 1;

    /// <summary>How far a cliff rises above its foot at the first corner inside the rock, in eighths: 2.5 cells (ADR-478).</summary>
    public const int CliffRise = 20;

    /// <summary>How much more the rock rises at each further corner inside it, in eighths.</summary>
    public const int RockClimb = 6;

    /// <summary>How much deeper deep water's bed is at each corner further from the shore, in eighths (to <see cref="ReliefLimits.DeepestBed"/>).</summary>
    public const int BedSlope = 4;

    /// <summary>The lowest lip of a cliff coast, in eighths: ¼ cell above the water, so even low ground meets it as a cliff (ADR-483).</summary>
    public const int CliffLip = 2;

    /// <summary>
    /// Gives every corner of every level its terrains' blended height (<see cref="FromTerrain(AdventureMap, int, CornerArea, Func{MapPosition, bool}?)"/>);
    /// the water tiles <paramref name="cliffs"/> marks get cliff coasts.
    /// </summary>
    public static void FromTerrain(AdventureMap map, Func<MapPosition, bool>? cliffs = null)
    {
        for (var level = 0; level < map.Levels; level++)
        {
            FromTerrain(map, level, CornerArea.Whole(map), cliffs);
        }
    }

    /// <summary>
    /// Gives every corner of <paramref name="level"/> its terrains' height (<see cref="ReliefTable"/>, ADR-182, ADR-478), held to
    /// <see cref="ReliefLimits"/>:
    /// <list type="bullet">
    /// <item>dry ground: the mean of the land tiles around it, blurred over <see cref="BlendRadius"/> corners so terrains meet without a step;
    /// rock is left out (the ground keeps its own height up to a cliff) and deep water counts at the sea level (banks slope down to it);</item>
    /// <item>the shoreline: the sea level, a beach; or, beside a water tile marked for cliffs (the generator's cliff coasts), the lip of a cliff coast (ADR-483):
    /// the land's height with that water left out of its blur (as rock is), so the ground runs on level to the water's edge;</item>
    /// <item>under water: shallow water's bed; deep water's sinking <see cref="BedSlope"/> a corner from the shore, a step deeper under a cliff
    /// coast's water, so its face drops straight into deep water;</item>
    /// <item>inside rock: the cliff's foot (the land's height blurred over <see cref="FootRadius"/>) plus <see cref="CliffRise"/> at the first
    /// corner and <see cref="RockClimb"/> more at each further one.</item>
    /// </list>
    /// Corners inside flat terrain (shallow water, ice) keep its own height.
    /// </summary>
    public static void FromTerrain(AdventureMap map, int level) => FromTerrain(map, level, CornerArea.Whole(map));

    /// <summary>
    /// <see cref="FromTerrain(AdventureMap, int)"/> for the corners in <paramref name="area"/> only (the editor's brush and "Auto height"): each
    /// takes exactly the height a whole-level reshape would give it, the corners outside keep theirs. Water tiles <paramref name="cliffs"/>
    /// marks (the generator's cliff coasts) have a cliff where they meet dry ground; the editor's reshape gives beaches, and a map maker
    /// raises a shoreline with the height brush for a cliff.
    /// </summary>
    public static void FromTerrain(AdventureMap map, int level, CornerArea area, Func<MapPosition, bool>? cliffs = null)
    {
        area = area.Clip(map);
        if (area.IsEmpty)
        {
            return;
        }

        // Every value the area needs lies within ShapeReach of it: the foot's blur, and the depth into rock or water.
        var window = area.Grow(ShapeReach).Clip(map);
        var (stride, rows) = (window.Right - window.Left + 1, window.Bottom - window.Top + 1);
        var kinds = new GroundKinds[stride * rows];
        var sums = new double[kinds.Length];
        var counts = new double[kinds.Length];
        var coast = new bool[kinds.Length];
        for (var cy = window.Top; cy <= window.Bottom; cy++)
        {
            for (var cx = window.Left; cx <= window.Right; cx++)
            {
                var i = ((cy - window.Top) * stride) + cx - window.Left;
                kinds[i] = GroundKinds.Around(map, level, cx, cy);
                foreach (var tile in TilesAt(map, level, cx, cy))
                {
                    var terrain = map.GetTerrain(tile);
                    var cliff = terrain is TerrainType.Water or TerrainType.ShallowWater && cliffs is not null && cliffs(tile);
                    coast[i] |= cliff;
                    if (terrain != TerrainType.Rock && !cliff)
                    {
                        sums[i] += terrain == TerrainType.Water ? ReliefLimits.SeaLevel : ReliefTable.Of(terrain).Base;
                        counts[i]++;
                    }
                }
            }
        }

        var land = Divide(Blur(sums, stride, rows, BlendRadius), Blur(counts, stride, rows, BlendRadius));
        var foot = Divide(Blur(sums, stride, rows, FootRadius), Blur(counts, stride, rows, FootRadius));
        var intoRock = Depths(kinds, stride, rows, k => k.IsRock);
        var underWater = Depths(kinds, stride, rows, k => k.IsWater);
        for (var cy = area.Top; cy <= area.Bottom; cy++)
        {
            for (var cx = area.Left; cx <= area.Right; cx++)
            {
                var i = ((cy - window.Top) * stride) + cx - window.Left;
                var value = kinds[i] switch
                {
                    { IsRock: true } => (foot[i] ?? ReliefTable.Of(TerrainType.Grass).Base) + CliffRise + (RockClimb * (intoRock[i] - 1)),
                    { IsWater: true, HasDeep: true } => Math.Max(ReliefLimits.DeepestBed, -BedSlope * (underWater[i] + (coast[i] ? 1 : 0))),
                    { HasWater: true, HasDry: true } when coast[i] => Math.Max(CliffLip, land[i] ?? CliffLip),
                    { HasWater: true } and { IsWater: false } => ReliefLimits.SeaLevel,
                    _ => FlatHeight(map, level, cx, cy) ?? land[i] ?? ReliefLimits.SeaLevel,
                };
                map.SetCorner(level, cx, cy, ReliefLimits.Clamp(map, level, cx, cy, (int)Math.Round(value, MidpointRounding.AwayFromZero)));
            }
        }
    }

    /// <summary>
    /// For each corner of a window, how many corner steps (eight ways) it lies inside the region <paramref name="inside"/> marks: 1 next to a
    /// corner outside it, up to <see cref="DepthReach"/>; 0 outside. A corner further in than that, or than the window shows, counts as
    /// <see cref="DepthReach"/>.
    /// </summary>
    private static int[] Depths(GroundKinds[] kinds, int stride, int rows, Func<GroundKinds, bool> inside)
    {
        var depths = new int[kinds.Length];
        var frontier = new List<int>();
        for (var i = 0; i < kinds.Length; i++)
        {
            depths[i] = inside(kinds[i]) ? DepthReach : 0;
            if (depths[i] == 0)
            {
                frontier.Add(i);
            }
        }

        for (var depth = 1; depth < DepthReach && frontier.Count > 0; depth++)
        {
            var next = new List<int>();
            foreach (var i in frontier)
            {
                var (x, y) = (i % stride, i / stride);
                for (var dy = -1; dy <= 1; dy++)
                {
                    for (var dx = -1; dx <= 1; dx++)
                    {
                        var (nx, ny) = (x + dx, y + dy);
                        if (nx >= 0 && ny >= 0 && nx < stride && ny < rows && depths[(ny * stride) + nx] > depth)
                        {
                            depths[(ny * stride) + nx] = depth;
                            next.Add((ny * stride) + nx);
                        }
                    }
                }
            }

            frontier = next;
        }

        return depths;
    }

    /// <summary>Each blurred sum over its blurred weight: a weighted mean, null where no weight reaches.</summary>
    private static double?[] Divide(double[] sums, double[] weights)
    {
        var result = new double?[sums.Length];
        for (var i = 0; i < sums.Length; i++)
        {
            result[i] = weights[i] > 1e-9 ? sums[i] / weights[i] : null;
        }

        return result;
    }

    /// <summary>
    /// Levels the ground under an object (ADR-182 f): every corner of the <paramref name="footprint"/> tiles takes the
    /// height of the <paramref name="entrance"/> tile's centre; the ring of corners around them moves halfway, so no step
    /// shows. All tiles are on the entrance's level.
    /// </summary>
    public static void Level(AdventureMap map, IEnumerable<MapPosition> footprint, MapPosition entrance) =>
        Level(map, [Plan(map, footprint, entrance)]);

    /// <summary>
    /// Gives a map built in code its ground (ADR-182 j): every level from terrain, then its objects levelled
    /// (<see cref="Level(AdventureMap, IEnumerable{MapObject})"/>).
    /// </summary>
    public static void Shape(AdventureMap map, IEnumerable<MapObject> objects)
    {
        FromTerrain(map);
        Level(map, objects);
    }

    /// <summary>
    /// Levels the ground under every multi-tile object with an entrance (<see cref="Level(AdventureMap, IEnumerable{MapPosition}, MapPosition)"/>);
    /// one-tile objects and scenery follow the ground. Each takes the height the ground had before any was levelled, and one object's ring never
    /// moves another's footprint.
    /// </summary>
    public static void Level(AdventureMap map, IEnumerable<MapObject> objects)
    {
        var plans = objects.Where(IsLevelled).Select(o => Plan(map, Footprint(o), o.VisitPosition)).ToArray();
        // Adjacent sites can share corners. Use one target per connected foundation so the last
        // building drawn cannot tilt an earlier one (including the outside mine entrance).
        var owners = new Dictionary<(int Floor, int X, int Y), int>();
        var parent = Enumerable.Range(0, plans.Length).ToArray();
        for (var i = 0; i < plans.Length; i++)
        {
            foreach (var (x, y) in plans[i].Corners)
            {
                var key = (plans[i].Floor, x, y);
                if (!owners.TryAdd(key, i))
                {
                    parent[Root(owners[key])] = i;
                }
            }
        }

        for (var i = 0; i < plans.Length; i++)
        {
            var root = Root(i);
            if (root != i)
            {
                plans[i] = plans[i] with { Target = plans[root].Target };
            }
        }

        Level(map, plans);

        int Root(int i)
        {
            while (parent[i] != i)
            {
                i = parent[i] = parent[parent[i]];
            }

            return i;
        }
    }

    /// <summary>
    /// <see cref="Level(AdventureMap, IEnumerable{MapObject})"/> for some objects of a map (the editor: one placed object, or those near
    /// reshaped ground); the levelled footprints of <paramref name="others"/> stay as they are.
    /// </summary>
    public static void Level(AdventureMap map, IEnumerable<MapObject> objects, IEnumerable<MapObject> others) =>
        Level(map, [.. objects.Where(IsLevelled).Select(o => Plan(map, Footprint(o), o.VisitPosition))],
            others.Where(IsLevelled).SelectMany(o => Corners(Footprint(o), o.VisitPosition).Select(c => (o.VisitPosition.Level, c.X, c.Y))));

    /// <summary>Whether the ground under the object is levelled: a footprint of more than one tile, with an entrance.</summary>
    public static bool IsLevelled(MapObject mapObject) => mapObject.Definition.Footprint is { HasVisit: true, OccupiedCells.Count: > 1 };

    /// <summary>The corners a levelled object flattens and the ring it feathers (<see cref="Level(AdventureMap, IEnumerable{MapObject})"/>).</summary>
    public static CornerArea Reach(MapObject mapObject)
    {
        // The editor checks this for every levelled object on each brush stroke.
        // Scan the fitted cells directly, excluding free margins on rotated footprints.
        var cells = mapObject.Footprint.OccupiedCells;
        var (left, top) = mapObject.Footprint.VisitOffset;
        var (right, bottom) = (left, top);
        for (var i = 0; i < cells.Count; i++)
        {
            var (dx, dy, _) = cells[i];
            left = Math.Min(left, dx);
            right = Math.Max(right, dx);
            top = Math.Min(top, dy);
            bottom = Math.Max(bottom, dy);
        }

        var p = mapObject.Position;
        return new CornerArea(p.X + left, p.Y + top, p.X + right + 1, p.Y + bottom + 1).Grow(1);
    }

    private static IEnumerable<MapPosition> Footprint(MapObject mapObject) => mapObject.OccupiedCells().Select(c => c.Position);

    /// <summary>The corners of the footprint's and the entrance's tiles.</summary>
    private static HashSet<(int X, int Y)> Corners(IEnumerable<MapPosition> footprint, MapPosition entrance)
    {
        var corners = new HashSet<(int X, int Y)>();
        foreach (var tile in footprint.Append(entrance))
        {
            for (var dy = 0; dy <= 1; dy++)
            {
                for (var dx = 0; dx <= 1; dx++)
                {
                    corners.Add((tile.X + dx, tile.Y + dy));
                }
            }
        }

        return corners;
    }

    private static Levelling Plan(AdventureMap map, IEnumerable<MapPosition> footprint, MapPosition entrance)
    {
        var corners = Corners(footprint, entrance);
        var ring = new HashSet<(int X, int Y)>();
        foreach (var (x, y) in corners)
        {
            for (var dy = -1; dy <= 1; dy++)
            {
                for (var dx = -1; dx <= 1; dx++)
                {
                    if (!corners.Contains((x + dx, y + dy)))
                    {
                        ring.Add((x + dx, y + dy));
                    }
                }
            }
        }

        var target = (int)Math.Round(map.GroundHeightAt(entrance) * ReliefLimits.StepsPerCell, MidpointRounding.AwayFromZero);
        return new Levelling(entrance.Level, target, corners, ring);
    }

    /// <summary>
    /// Feathers every ring first, then flattens every footprint, so no ring undoes a footprint; rings leave the <paramref name="kept"/> corners
    /// (other objects' footprints) alone too.
    /// </summary>
    private static void Level(AdventureMap map, IReadOnlyList<Levelling> levellings, IEnumerable<(int Floor, int X, int Y)>? kept = null)
    {
        // The shoreline keeps its height, a beach's or a cliff's lip (ADR-483).
        var flat = levellings.SelectMany(l => l.Corners.Select(c => (l.Floor, c.X, c.Y))).Concat(kept ?? []).ToHashSet();
        bool Shore(int floor, int x, int y) => GroundKinds.Around(map, floor, x, y) is { HasWater: true, IsWater: false };
        foreach (var (floor, target, _, ring) in levellings)
        {
            foreach (var (x, y) in ring.Where(c => map.ContainsCorner(floor, c.X, c.Y) && !flat.Contains((floor, c.X, c.Y)) && !Shore(floor, c.X, c.Y)))
            {
                var halfway = (int)Math.Round((map.GetCorner(floor, x, y) + target) / 2.0, MidpointRounding.AwayFromZero);
                map.SetCorner(floor, x, y, ReliefLimits.Clamp(map, floor, x, y, halfway));
            }
        }

        foreach (var (floor, target, corners, _) in levellings)
        {
            foreach (var (x, y) in corners.Where(c => map.ContainsCorner(floor, c.X, c.Y) && !Shore(floor, c.X, c.Y)))
            {
                map.SetCorner(floor, x, y, ReliefLimits.Clamp(map, floor, x, y, target));
            }
        }
    }

    /// <summary>The flat terrain's height when every tile around the corner is flat terrain, else null.</summary>
    private static double? FlatHeight(AdventureMap map, int level, int cx, int cy)
    {
        double sum = 0;
        var count = 0;
        foreach (var terrain in TilesAround(map, level, cx, cy))
        {
            if (!ReliefTable.IsFlat(terrain))
            {
                return null;
            }

            sum += ReliefTable.Of(terrain).Base;
            count++;
        }

        return sum / count;
    }

    /// <summary>The (up to four) tiles round corner (<paramref name="cx"/>, <paramref name="cy"/>) inside the map.</summary>
    private static IEnumerable<MapPosition> TilesAt(AdventureMap map, int level, int cx, int cy)
    {
        for (var y = Math.Max(cy - 1, 0); y <= Math.Min(cy, map.Height - 1); y++)
        {
            for (var x = Math.Max(cx - 1, 0); x <= Math.Min(cx, map.Width - 1); x++)
            {
                yield return new MapPosition(x, y, level);
            }
        }
    }

    private static IEnumerable<TerrainType> TilesAround(AdventureMap map, int level, int cx, int cy)
    {
        for (var y = Math.Max(cy - 1, 0); y <= Math.Min(cy, map.Height - 1); y++)
        {
            for (var x = Math.Max(cx - 1, 0); x <= Math.Min(cx, map.Width - 1); x++)
            {
                yield return map.GetTerrain(new(x, y, level));
            }
        }
    }

    /// <summary>
    /// A separable triangle blur of <paramref name="radius"/> over a window's values (<paramref name="width"/> a row); past its edges the values
    /// count as 0, so a blur of values and one of their weights divide into a weighted mean that is exact at the map's edges, and inside the map
    /// off only on the window's rim, which <see cref="FromTerrain(AdventureMap, int, CornerArea, Func{MapPosition, bool}?)"/> does not read.
    /// </summary>
    private static double[] Blur(double[] values, int width, int height, int radius)
    {
        var across = new double[values.Length];
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                across[(y * width) + x] = Kernel(radius, i => x + i < 0 || x + i >= width ? 0 : values[(y * width) + x + i]);
            }
        }

        var result = new double[values.Length];
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                result[(y * width) + x] = Kernel(radius, i => y + i < 0 || y + i >= height ? 0 : across[((y + i) * width) + x]);
            }
        }

        return result;
    }

    private static double Kernel(int radius, Func<int, double> at)
    {
        double sum = 0;
        for (var i = -radius; i <= radius; i++)
        {
            sum += (radius + 1 - Math.Abs(i)) * at(i);
        }

        return sum;
    }

    /// <summary>One object's levelling: the corners made flat at <paramref name="Target"/> and the ring around them, on level <paramref name="Floor"/>.</summary>
    private sealed record Levelling(int Floor, int Target, HashSet<(int X, int Y)> Corners, HashSet<(int X, int Y)> Ring);
}
