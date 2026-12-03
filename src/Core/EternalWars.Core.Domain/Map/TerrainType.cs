namespace EternalWars.Core.Domain.Map;

/// <summary>
/// Terrain identities. Rules (passability, cost, native towns) are data: see <see cref="TerrainCatalog"/>.
/// New terrains are appended, so existing values keep their numbers.
/// </summary>
public enum TerrainType
{
    Grass,
    Dirt,
    Rough,
    Highlands,
    ForestFloor,
    Wasteland,
    Snow,
    Lava,
    Subterranean,
    Sand,
    Swamp,
    Water,
    Rock,
    Beach,
    Ice,
    ShallowWater,
    CursedLands,

    /// <summary>Walkable rocky ground (Dragon Utopia); <see cref="Rock"/> is the impassable cliff.</summary>
    RockyGround,

    /// <summary>Autumn tundra: low red and russet scrub on cold ground (ADR-473).</summary>
    Tundra,

    /// <summary>Frost-sorted stone circles: rings of stones round bare soil, patterned cold ground (ADR-473).</summary>
    StoneCircles,

    /// <summary>Coal-black mining ground of coal dust and slack (ADR-473).</summary>
    CoalMine,
}
