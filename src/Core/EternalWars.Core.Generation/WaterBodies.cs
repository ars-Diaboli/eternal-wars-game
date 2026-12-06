using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;

namespace EternalWars.Core.Generation;

/// <summary>
/// Stage 6c of the generator (ADR-478): the scenery's ponds and lakes become water. Each pond or lake piece the filler laid
/// (<see cref="SceneryTable.KindOf"/> <c>pond</c> or <c>lake</c>) leaves the map, and its blocked tiles become deep water, so the 3D view shows a
/// real body of water with its bed and banks (the relief pass after this shapes them) instead of a model. Water blocks walking as the piece did,
/// so no path, guard or zone changes. A lake on snow keeps its model (it is drawn frozen). Each body's shores are beaches or cliffs (ADR-483):
/// one in <see cref="CliffChance"/> of those on ground at least <see cref="CliffGround"/> high is ringed by cliffs, drawn from its own stream
/// (<c>coasts</c>), so the rest of the map is the same either way.
/// </summary>
public static class WaterBodies
{
    /// <summary>How many in a hundred of the bodies that may have cliffs get them.</summary>
    public const int CliffChance = 50;

    /// <summary>
    /// The lowest mean height of the land round a body (<see cref="ReliefTable"/>, in eighths) for cliffs: sand and up; a pond in a swamp or on a
    /// beach keeps its beach.
    /// </summary>
    public const int CliffGround = 6;

    /// <summary>The scenery kinds that become water.</summary>
    public static bool IsWater(MapObjectDefinition definition) => SceneryTable.KindOf(definition) is "pond" or "lake";

    /// <summary>Turns the map's ponds and lakes into water, except those on snow; some, from <paramref name="seed"/>, with cliffs for shores.</summary>
    public static void Flood(GeneratedMap map, ulong seed)
    {
        ArgumentNullException.ThrowIfNull(map);
        var coasts = new SeedStreams(seed).For("coasts");
        foreach (var lake in map.Objects.Where(o => o.Kind == MapObjectKind.Scenery && IsWater(o.Definition)).ToList())
        {
            var tiles = lake.OccupiedCells().Where(c => c.Cell == FootprintCell.Blocked && map.Map.Contains(c.Position)).Select(c => c.Position).ToList();
            if (tiles.Count == 0 || tiles.Any(t => map.Map.GetTerrain(t) == TerrainType.Snow))
            {
                continue;
            }

            var cliffs = coasts.Next(100) < CliffChance && Ground(map.Map, tiles) >= CliffGround;
            map.Flood(lake, tiles, cliffs);
        }
    }

    /// <summary>The mean height of the walkable land tiles touching <paramref name="tiles"/> (eight ways), by terrain; 0 when none.</summary>
    private static double Ground(AdventureMap map, IReadOnlyList<MapPosition> tiles)
    {
        var body = tiles.ToHashSet();
        var land = new HashSet<MapPosition>();
        foreach (var tile in tiles)
        {
            for (var dy = -1; dy <= 1; dy++)
            {
                for (var dx = -1; dx <= 1; dx++)
                {
                    var next = new MapPosition(tile.X + dx, tile.Y + dy, tile.Level);
                    if (map.Contains(next) && !body.Contains(next)
                        && map.GetTerrain(next) is not (TerrainType.Water or TerrainType.ShallowWater or TerrainType.Rock))
                    {
                        land.Add(next);
                    }
                }
            }
        }

        return land.Count == 0 ? 0 : land.Average(t => ReliefTable.Of(map.GetTerrain(t)).Base);
    }
}
