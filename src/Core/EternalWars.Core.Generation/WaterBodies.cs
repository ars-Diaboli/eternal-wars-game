using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;

namespace EternalWars.Core.Generation;

/// <summary>
/// Stage 6c of the generator (ADR-478): the scenery's ponds and lakes become water. Each pond or lake piece the filler laid
/// (<see cref="SceneryTable.KindOf"/> <c>pond</c> or <c>lake</c>) leaves the map, and its blocked tiles become deep water, so the 3D view shows a
/// real body of water with its bed and banks (the relief pass after this shapes them) instead of a model. Water blocks walking as the piece did,
/// so no path, guard or zone changes. A lake on snow keeps its model (it is drawn frozen). Draws no randomness.
/// </summary>
public static class WaterBodies
{
    /// <summary>The scenery kinds that become water.</summary>
    public static bool IsWater(MapObjectDefinition definition) => SceneryTable.KindOf(definition) is "pond" or "lake";

    /// <summary>Turns the map's ponds and lakes into water, except those on snow.</summary>
    public static void Flood(GeneratedMap map)
    {
        ArgumentNullException.ThrowIfNull(map);
        foreach (var lake in map.Objects.Where(o => o.Kind == MapObjectKind.Scenery && IsWater(o.Definition)).ToList())
        {
            var tiles = lake.OccupiedCells().Where(c => c.Cell == FootprintCell.Blocked && map.Map.Contains(c.Position)).Select(c => c.Position).ToList();
            if (tiles.Count == 0 || tiles.Any(t => map.Map.GetTerrain(t) == TerrainType.Snow))
            {
                continue;
            }

            map.Flood(lake, tiles);
        }
    }
}
