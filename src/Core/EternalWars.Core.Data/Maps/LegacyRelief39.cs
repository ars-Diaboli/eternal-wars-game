using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;

namespace EternalWars.Core.Data.Maps;

/// <summary>Frozen whole-map height reconstruction for version 39. Never import current terrain balance here.</summary>
internal static class LegacyRelief39
{
    private static readonly Dictionary<char, TerrainType> Codes = new()
    {
        ['g'] = TerrainType.Grass,
        ['d'] = TerrainType.Dirt,
        ['s'] = TerrainType.Sand,
        ['n'] = TerrainType.Snow,
        ['w'] = TerrainType.Swamp,
        ['r'] = TerrainType.Rough,
        ['h'] = TerrainType.Highlands,
        ['f'] = TerrainType.ForestFloor,
        ['x'] = TerrainType.Wasteland,
        ['l'] = TerrainType.Lava,
        ['u'] = TerrainType.Subterranean,
        ['~'] = TerrainType.Water,
        ['#'] = TerrainType.Rock,
        ['b'] = TerrainType.Beach,
        ['i'] = TerrainType.Ice,
        ['='] = TerrainType.ShallowWater,
        ['c'] = TerrainType.CursedLands,
        ['k'] = TerrainType.RockyGround,
        ['t'] = TerrainType.Tundra,
        ['o'] = TerrainType.StoneCircles,
        ['m'] = TerrainType.CoalMine,
    };

    internal static bool TryFromCode(char code, out TerrainType terrain) => Codes.TryGetValue(code, out terrain);

    private static int Height(TerrainType terrain) => terrain switch
    {
        TerrainType.Grass => 8,
        TerrainType.Dirt => 8,
        TerrainType.Sand => 6,
        TerrainType.Snow => 16,
        TerrainType.Swamp => 1,
        TerrainType.Rough => 20,
        TerrainType.Highlands => 24,
        TerrainType.ForestFloor => 10,
        TerrainType.Wasteland => 12,
        TerrainType.Lava => 26,
        TerrainType.Subterranean => 10,
        TerrainType.Water => -8,
        TerrainType.Rock => 44,
        TerrainType.Beach => 4,
        TerrainType.Ice => 1,
        TerrainType.ShallowWater => -2,
        TerrainType.CursedLands => 8,
        TerrainType.RockyGround => 28,
        TerrainType.Tundra => 12,
        TerrainType.StoneCircles => 18,
        TerrainType.CoalMine => 14,
        _ => throw new ArgumentOutOfRangeException(nameof(terrain)),
    };

    private const int BlendRadius = 3;

    private const int DepthReach = 4;

    private const int FootRadius = BlendRadius + DepthReach;

    private const int ShapeReach = FootRadius + 1;

    private const int CliffRise = 20;

    private const int RockClimb = 6;

    private const int BedSlope = 4;

    private const int CliffLip = 2;

    public static void FromTerrain(AdventureMap map, Func<MapPosition, bool>? cliffs = null)
    {
        for (var level = 0; level < map.Levels; level++)
        {
            FromTerrain(map, level, CornerArea.Whole(map), cliffs);
        }
    }

    private static void FromTerrain(AdventureMap map, int level, CornerArea area, Func<MapPosition, bool>? cliffs = null)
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
                        sums[i] += terrain == TerrainType.Water ? ReliefLimits.SeaLevel : Height(terrain);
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
                    { IsRock: true } => (foot[i] ?? Height(TerrainType.Grass)) + CliffRise + (RockClimb * (intoRock[i] - 1)),
                    { IsWater: true, HasDeep: true } => Math.Max(ReliefLimits.DeepestBed, -BedSlope * (underWater[i] + (coast[i] ? 1 : 0))),
                    { HasWater: true, HasDry: true } when coast[i] => Math.Max(CliffLip, land[i] ?? CliffLip),
                    { HasWater: true } and { IsWater: false } => ReliefLimits.SeaLevel,
                    _ => FlatHeight(map, level, cx, cy) ?? land[i] ?? ReliefLimits.SeaLevel,
                };
                map.SetCorner(level, cx, cy, ReliefLimits.Clamp(map, level, cx, cy, (int)Math.Round(value, MidpointRounding.AwayFromZero)));
            }
        }
    }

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

    private static double?[] Divide(double[] sums, double[] weights)
    {
        var result = new double?[sums.Length];
        for (var i = 0; i < sums.Length; i++)
        {
            result[i] = weights[i] > 1e-9 ? sums[i] / weights[i] : null;
        }

        return result;
    }

    private static double? FlatHeight(AdventureMap map, int level, int cx, int cy)
    {
        double sum = 0;
        var count = 0;
        foreach (var terrain in TilesAround(map, level, cx, cy))
        {
            if (terrain is not (TerrainType.Ice or TerrainType.ShallowWater))
            {
                return null;
            }

            sum += Height(terrain);
            count++;
        }

        return sum / count;
    }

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

    private static class ReliefLimits
    {
        public const int StepsPerCell = 8;

        public const int WalkableMax = 4 * StepsPerCell;

        public const int StoredMin = -2 * StepsPerCell;

        public const int StoredMax = (8 * StepsPerCell) - 1;

        public const int SeaLevel = 0;

        public const int DeepestBed = -12;

        public static (int Min, int Max) RangeAt(AdventureMap map, int level, int cx, int cy)
        {
            var around = GroundKinds.Around(map, level, cx, cy);
            return around switch
            {
                _ when around.HasWater && around.HasDry => (SeaLevel, WalkableMax),
                _ when around.HasWater && around.HasRock => (SeaLevel, SeaLevel),
                _ when around.HasWater => (StoredMin, SeaLevel - 1),
                _ when around.HasDry => (0, WalkableMax),
                _ => (WalkableMax + 1, StoredMax),
            };
        }

        public static int Clamp(AdventureMap map, int level, int cx, int cy, int eighths)
        {
            var (min, max) = RangeAt(map, level, cx, cy);
            return Math.Clamp(eighths, min, max);
        }
    }

    private readonly record struct GroundKinds(bool HasDry, bool HasShallow, bool HasDeep, bool HasRock)
    {
        public bool HasWater => HasShallow || HasDeep;

        public bool IsDry => HasDry && !HasWater && !HasRock;

        public bool IsRock => HasRock && !HasDry && !HasWater;

        public bool IsWater => HasWater && !HasDry && !HasRock;

        public static GroundKinds Around(AdventureMap map, int level, int cx, int cy)
        {
            bool dry = false, shallow = false, deep = false, rock = false;
            for (var y = Math.Max(cy - 1, 0); y <= Math.Min(cy, map.Height - 1); y++)
            {
                for (var x = Math.Max(cx - 1, 0); x <= Math.Min(cx, map.Width - 1); x++)
                {
                    switch (map.GetTerrain(new(x, y, level)))
                    {
                        case TerrainType.Water:
                            deep = true;
                            break;
                        case TerrainType.ShallowWater:
                            shallow = true;
                            break;
                        case TerrainType.Rock:
                            rock = true;
                            break;
                        default:
                            dry = true;
                            break;
                    }
                }
            }

            return new GroundKinds(dry, shallow, deep, rock);
        }
    }
}
