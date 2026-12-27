using EternalWars.Core.Domain.Map;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>Relative amounts of material where scenery meets the ground, before slope and shelter.</summary>
public readonly record struct SceneryContact(float Moss, float Sediment, float Dampness, float Snow)
{
    public static bool IsOrchard(string id) => id is
        "scenery.farmyard.harvest-orchard" or "scenery.farmyard.harvest-apple-tree" or "scenery.farmyard.harvest-cherry-tree"
        or "scenery.farmyard.authored-cropland-bloom" or "scenery.farmyard.authored-cropland-pear"
        or "scenery.farmyard.authored-cropland-russet" or "scenery.farmyard.authored-cropland-split";

    // Only low plots rooted at local y = 0 can bend along the furrows.
    public static bool IsField(string id) => id is
        "scenery.farmyard.harvest-wheat" or "scenery.farmyard.harvest-stubble"
        or "scenery.farmyard.authored-cropland-shoots" or "scenery.farmyard.authored-cropland-rye"
        or "scenery.farmyard.authored-cropland-lodged" or "scenery.farmyard.authored-cropland-swath"
        or "scenery.farmyard.authored-cropland-gleaned" or "scenery.farmyard.authored-cropland-fallow";

    public static SceneryContact On(TerrainType terrain) => terrain switch
    {
        TerrainType.ForestFloor => new(1f, 0.12f, 0.61f, 0),
        TerrainType.Swamp => new(0.82f, 0.48f, 1f, 0),
        TerrainType.Grass => new(0.56f, 0.22f, 0.32f, 0),
        TerrainType.Highlands => new(0.53f, 0.36f, 0.34f, 0),
        TerrainType.CursedLands => new(0.16f, 0.28f, 0.67f, 0),
        TerrainType.Beach => new(0.06f, 0.97f, 0.78f, 0),
        TerrainType.Water or TerrainType.ShallowWater => new(0.09f, 0.36f, 1f, 0),
        TerrainType.Sand => new(0, 1f, 0, 0),
        TerrainType.Rough or TerrainType.Wasteland => new(0, 0.76f, 0, 0),
        TerrainType.Dirt => new(0.12f, 0.71f, 0.28f, 0),
        TerrainType.RockyGround or TerrainType.Rock => new(0.17f, 0.42f, 0.16f, 0),
        TerrainType.CoalMine or TerrainType.Subterranean => new(0, 0.36f, 0.62f, 0),
        TerrainType.Tundra or TerrainType.StoneCircles => new(0.29f, 0.4f, 0.31f, 0),
        TerrainType.Snow => new(0, 0, 0, 1f),
        TerrainType.Ice => new(0, 0, 0.24f, 0.68f),
        _ => default,
    };
}
