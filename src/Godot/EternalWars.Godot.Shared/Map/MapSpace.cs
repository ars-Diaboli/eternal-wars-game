using System.Runtime.CompilerServices;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>
/// Converts between core grid coordinates and Godot world space.
/// Tile (x, y) occupies the unit square centred at (x, 0, y); levels are stacked vertically. The ground rises above a level's base by the
/// map's relief (ADR-182), as the smooth surface <see cref="LandscapeSurface"/> shows it (ADR-609). The ground mesh lies on it,
/// <see cref="ToGround"/> puts things on it and picking meets it. Over water, things stand on the water's surface (ADR-478), sunk
/// <see cref="Wade"/> into it, not on the bed: a boat floats, a hero wades through shallow water; picking meets the surface there.
/// </summary>
public static class MapSpace
{
    public const float TileSize = 1f;
    public const float LevelSpacing = 20f;

    /// <summary>How far, in cells, a thing on water sinks under its surface (a boat's draught, a wading hero's legs, ADR-478).</summary>
    public const float Wade = 0.12f;

    /// <summary>The lowest a thing stands, in cells above the level's base: the water's surface less <see cref="Wade"/>. Dry ground lies above it.</summary>
    public const float StandHeight = ((float)ReliefLimits.SeaLevel / ReliefLimits.StepsPerCell) - Wade;

    /// <summary>How far a picking ray moves across the map per test, in tiles, before it is refined.</summary>
    private const float PickStep = 0.2f;

    /// <summary>Each map's ground range per level (<see cref="GroundRange"/>), with the size it was read at; forgotten with the map.</summary>
    private static readonly ConditionalWeakTable<AdventureMap, LevelRanges> KeptRanges = new();

    /// <summary>The level's base (the flat ground's height): relief is measured from it.</summary>
    public static Vector3 ToWorld(MapPosition position) =>
        ToWorld(new Vector2(position.X, position.Y), position.Level);

    /// <summary>A point on the level's base in tile coordinates, with whole numbers at tile centres.</summary>
    public static Vector3 ToWorld(Vector2 point, int level) =>
        new(point.X * TileSize, -level * LevelSpacing, point.Y * TileSize);

    /// <summary>The ground at the tile's centre.</summary>
    public static Vector3 ToGround(AdventureMap map, MapPosition position) =>
        ToWorld(position) + (Vector3.Up * Math.Max(LandscapeSurface.HeightAt(map, position.Level, position.X, position.Y), StandHeight) * TileSize);

    /// <summary>The water's surface on <paramref name="level"/>, in world height (the sea level, ADR-478).</summary>
    public static float WaterY(int level) => (-level * LevelSpacing) + ((float)ReliefLimits.SeaLevel / ReliefLimits.StepsPerCell * TileSize);

    /// <summary>The ground's world height on <paramref name="level"/> below the world point (<paramref name="x"/>, <paramref name="z"/>).</summary>
    public static float GroundY(AdventureMap map, int level, float x, float z) =>
        (-level * LevelSpacing) + (Math.Max(LandscapeSurface.HeightAt(map, level, x / TileSize, z / TileSize), StandHeight) * TileSize);

    /// <summary>Range of ground heights under the occupied cells. Shallow scenery also samples inside each corner.</summary>
    internal static (float Lowest, float Highest) FootprintGroundRange(
        AdventureMap map, MapPosition position, Footprint footprint, bool sampleCorners)
    {
        var lowest = float.MaxValue;
        var highest = float.MinValue;
        var cells = footprint.OccupiedCells;
        var blocks = cells.Any(c => c.Cell == FootprintCell.Blocked); // A pile is all entrance (ADR-437).
        foreach (var (dx, dy, cell) in cells)
        {
            var at = position.Offset(dx, dy);
            if ((blocks && cell == FootprintCell.Visit) || !map.Contains(at))
            {
                continue;
            }

            var surface = ToGround(map, at);
            lowest = Math.Min(lowest, surface.Y);
            highest = Math.Max(highest, surface.Y);
            if (!sampleCorners)
            {
                continue;
            }

            // A snowdrift can crest between cell centres.
            const float reach = TileSize / 3;
            for (var x = -1; x <= 1; x += 2)
            {
                for (var z = -1; z <= 1; z += 2)
                {
                    var y = GroundY(map, at.Level, surface.X + (x * reach), surface.Z + (z * reach));
                    highest = Math.Max(highest, y);
                    lowest = Math.Min(lowest, y);
                }
            }
        }

        return (lowest, highest);
    }

    /// <summary>The ground's slope at a tile's centre, as its up direction: from the heights half a tile either way.</summary>
    public static Vector3 GroundNormal(AdventureMap map, MapPosition position) =>
        GroundNormal(map, position.Level, position.X * TileSize, position.Y * TileSize);

    /// <summary>Also sampled between tiles by the moving selection effect.</summary>
    internal static Vector3 GroundNormal(AdventureMap map, int level, float x, float z)
    {
        var half = TileSize / 2;
        return new Vector3(
            GroundY(map, level, x - half, z) - GroundY(map, level, x + half, z),
            TileSize,
            GroundY(map, level, x, z - half) - GroundY(map, level, x, z + half)).Normalized();
    }

    /// <summary>Turns a flat thing (a plate, a marker) to lie on the ground's slope at a tile's centre.</summary>
    public static Basis OnSlope(AdventureMap map, MapPosition position) => new(new Quaternion(Vector3.Up, GroundNormal(map, position)));

    /// <summary>
    /// The highest and lowest ground of a level, in world height (including the shown rock profile), read from the map now;
    /// what <see cref="PickTile"/> keeps is brought up to date with it.
    /// </summary>
    public static (float Low, float High) GroundRange(AdventureMap map, int level)
    {
        int low = int.MaxValue, high = int.MinValue;
        foreach (var h in map.Corners(level)) // read straight from the map: the fog asks after every reshape (ADR-278)
        {
            low = Math.Min(low, h);
            high = Math.Max(high, h);
        }

        // Things stand no lower than the water's surface, and rock rises up to its lift above its corners (ADR-478).
        var floor = -level * LevelSpacing;
        var range = (floor + (Math.Max((ShownRelief.MinimumWithRock(low) / ReliefLimits.StepsPerCell) - LandscapeSurface.Amplitude, StandHeight) * TileSize),
            floor + (((high / (float)ReliefLimits.StepsPerCell) + ReliefSurface.MostLift + LandscapeSurface.Amplitude) * TileSize));
        KeptRanges.GetOrCreateValue(map).Levels[level] = (map.Width, map.Height, range);
        return range;
    }

    /// <summary>
    /// Drops the range <see cref="PickTile"/> keeps for the level: its ground changed (<c>GroundHeightsChanged</c>) or the map's views are made
    /// again for it (a resize or a shift of its content). The ground view of the level calls it.
    /// </summary>
    public static void ForgetGroundRange(AdventureMap map, int level)
    {
        if (KeptRanges.TryGetValue(map, out var kept) && level >= 0 && level < kept.Levels.Length)
        {
            kept.Levels[level] = null;
        }
    }

    /// <summary>The range kept for the level while the map keeps its size, else read again (picking asks on every mouse motion).</summary>
    private static (float Low, float High) KeptGroundRange(AdventureMap map, int level) =>
        KeptRanges.TryGetValue(map, out var kept) && kept.Levels[level] is (var width, var height, var range) && width == map.Width && height == map.Height
            ? range
            : GroundRange(map, level);

    public static MapPosition ToMap(Vector3 world, int level = 0) =>
        new(Mathf.RoundToInt(world.X / TileSize), Mathf.RoundToInt(world.Z / TileSize), level);

    /// <summary>
    /// The tile under a screen point on <paramref name="level"/>'s ground, slopes included: the ray is marched down from the level's highest
    /// ground to its lowest and the first crossing is refined by bisection. Null when the ray never comes down to the ground.
    /// </summary>
    public static MapPosition? PickTile(Camera3D camera, Vector2 screenPoint, AdventureMap map, int level = 0)
    {
        var origin = camera.ProjectRayOrigin(screenPoint);
        var direction = camera.ProjectRayNormal(screenPoint);
        if (direction.Y >= -1e-4f)
        {
            return null;
        }

        var (low, high) = KeptGroundRange(map, level);
        var start = Math.Max(0f, (high - origin.Y) / direction.Y);
        var end = (low - origin.Y) / direction.Y;
        if (end < 0)
        {
            return null;
        }

        float Above(float t)
        {
            var point = origin + (direction * t);
            return point.Y - GroundY(map, level, point.X, point.Z);
        }

        var across = Math.Max(new Vector2(direction.X, direction.Z).Length(), 0.05f);
        var step = PickStep * TileSize / across;
        var before = start;
        if (Above(start) > 0)
        {
            var hit = end;
            for (var t = start + step; ; t += step)
            {
                var at = Math.Min(t, end);
                if (Above(at) <= 0)
                {
                    hit = at;
                    break;
                }

                before = at;
                if (at >= end)
                {
                    break;
                }
            }

            for (var i = 0; i < 16; i++)
            {
                var middle = (before + hit) / 2;
                if (Above(middle) > 0)
                {
                    before = middle;
                }
                else
                {
                    hit = middle;
                }
            }

            before = hit;
        }

        return ToMap(origin + (direction * before), level);
    }

    private sealed class LevelRanges
    {
        public (int Width, int Height, (float Low, float High) Range)?[] Levels { get; } = new (int, int, (float, float))?[2];
    }
}
