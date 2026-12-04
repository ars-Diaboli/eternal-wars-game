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
    public static SceneryDensity For(TerrainType terrain) => new(FillOf(terrain));

    /// <summary>The terrain's <see cref="Fill"/>, without making a density (the filler sums it over every fillable tile).</summary>
    internal static int FillOf(TerrainType terrain) => terrain switch
    {
        TerrainType.ForestFloor => 110,
        TerrainType.Highlands => 108,
        TerrainType.Rough or TerrainType.Swamp or TerrainType.RockyGround or TerrainType.StoneCircles => 105,
        TerrainType.Grass or TerrainType.Snow or TerrainType.Subterranean => 103,
        TerrainType.Dirt or TerrainType.Wasteland or TerrainType.CursedLands or TerrainType.Tundra => 100,
        TerrainType.Lava or TerrainType.CoalMine => 95,
        _ => 90, // sand, beach, ice and anything else
    };
}
