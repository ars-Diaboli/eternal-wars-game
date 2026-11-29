using EternalWars.Core.Domain.Map;

namespace EternalWars.Core.Generation;

/// <summary>
/// How much scenery a terrain carries on random maps (ADR-157, ADR-416): <see cref="Fill"/> scales the share of the fillable ground the zone's
/// obstacle density fills (percent, 100 = as <see cref="ObstacleFiller.SharePerMille"/> says), each tile by its own terrain. Forests are thick
/// with trees, rough ground and highlands with rocks, sand and ice stay more open. The spread stays narrow so every terrain keeps inside its
/// density's target. Placeholder numbers.
/// </summary>
public sealed record SceneryDensity(int Fill)
{
    public static SceneryDensity For(TerrainType terrain) => terrain switch
    {
        TerrainType.ForestFloor => new(110),
        TerrainType.Highlands => new(108),
        TerrainType.Rough or TerrainType.Swamp or TerrainType.RockyGround => new(105),
        TerrainType.Grass or TerrainType.Snow or TerrainType.Subterranean => new(103),
        TerrainType.Dirt or TerrainType.Wasteland or TerrainType.CursedLands => new(100),
        TerrainType.Lava => new(95),
        _ => new(90), // sand, beach, ice and anything else
    };
}
