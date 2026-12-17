using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>Terrain-driven cover for fixed map objects (ADR-606). Trees in a stand decide per cell.</summary>
public static class SnowCover
{
    private static readonly HashSet<MapObjectKind> Uncovered =
    [
        MapObjectKind.ResourcePile, MapObjectKind.Artifact, MapObjectKind.TreasureChest,
        MapObjectKind.PandorasBox, MapObjectKind.Monster,
    ];

    public static bool Frozen(TerrainType terrain) => terrain is TerrainType.Snow or TerrainType.Ice;

    public static bool Applies(AdventureMap map, MapObjectDefinition definition, MapPosition position, Footprint footprint)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(footprint);
        if (Uncovered.Contains(definition.Kind)
            || definition.Loot is { } loot && LootRules.Vanishes(loot)
            || !footprint.HasVisit && SceneryTable.KindOf(definition) is "lake" or "pond" or "mire" or "volcano" or "fissure")
        {
            return false;
        }

        // The visit tile can be outside the structure. Count it only for sites without blocked cells.
        var balance = 0;
        var hasBody = false;
        var entrance = false;
        foreach (var (dx, dy, cell) in footprint.OccupiedCells)
        {
            var tile = position.Offset(dx, dy);
            var frozen = map.Contains(tile) && Frozen(map.GetTerrain(tile));
            if (cell == FootprintCell.Visit)
            {
                entrance = frozen;
            }
            else
            {
                hasBody = true;
                balance += frozen ? 1 : -1;
            }
        }

        return hasBody ? balance > 0 : entrance;
    }
}
