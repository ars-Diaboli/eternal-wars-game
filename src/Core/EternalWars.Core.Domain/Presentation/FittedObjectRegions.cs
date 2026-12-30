using EternalWars.Core.Domain.Objects;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>Game drawing regions for fitted adventure objects (ADR-851, ADR-855).</summary>
public static class FittedObjectRegions
{
    private static readonly Dictionary<MapObjectKind, int> Overrides = new()
    {
        [MapObjectKind.ResourcePile] = 8,
        [MapObjectKind.TreasureChest] = 8,
        [MapObjectKind.Mine] = TreeRegions.RegionTiles,
        [MapObjectKind.Town] = TreeRegions.RegionTiles,
        [MapObjectKind.Monster] = TreeRegions.RegionTiles,
        [MapObjectKind.Scenery] = TreeRegions.RegionTiles,
    };

    // Deposits are sites until converted to mines. Town gates are sites too.
    public static int Tiles(MapObjectKind kind) => Overrides.GetValueOrDefault(kind, 16);
}
