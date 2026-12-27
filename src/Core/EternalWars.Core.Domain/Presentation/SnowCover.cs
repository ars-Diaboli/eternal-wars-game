using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;

namespace EternalWars.Core.Domain.Presentation;

// Values shared with regional_finish.gdshaderinc.
public enum RegionalFinish { Plain, Sand, Marsh, Woodland, Highland, Ash, Cursed, Mineral, Snow }

/// <summary>Terrain-driven cover for fixed map objects (ADR-606). Trees in a stand decide per cell.</summary>
public static class SnowCover
{
    private static readonly HashSet<MapObjectKind> Uncovered =
    [
        MapObjectKind.ResourcePile, MapObjectKind.Artifact, MapObjectKind.TreasureChest,
        MapObjectKind.PandorasBox, MapObjectKind.Monster,
    ];

    public static bool Frozen(TerrainType terrain) => terrain is TerrainType.Snow or TerrainType.Ice;

    public static bool Applies(AdventureMap map, MapObjectDefinition definition, MapPosition position, Footprint footprint) =>
        Finish(map, definition, position, footprint) == RegionalFinish.Snow;

    public static RegionalFinish Finish(AdventureMap map, MapObjectDefinition definition, MapPosition position, Footprint footprint)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(footprint);
        if (Uncovered.Contains(definition.Kind)
            || definition.Loot is { } loot && LootRules.Vanishes(loot)
            || !footprint.HasVisit && SceneryTable.KindOf(definition) is "lake" or "pond" or "mire" or "volcano" or "fissure")
        {
            return RegionalFinish.Plain;
        }

        // The visit tile can be outside the structure. Count it only for sites without blocked cells.
        Span<int> votes = stackalloc int[(int)RegionalFinish.Snow + 1];
        votes.Clear();
        var bodies = 0;
        var entrance = RegionalFinish.Plain;
        var winner = RegionalFinish.Plain;
        var architecture = MapLayers.Of(definition.Kind) == MapLayer.Objects ||
            SceneryTable.KindOf(definition) is "hamlet" or "farmyard" or "relic" or "wall" or "ruins" or "graveyard" or "pillars";
        foreach (var (dx, dy, cell) in footprint.OccupiedCells)
        {
            var tile = position.Offset(dx, dy);
            var finish = map.Contains(tile) ? For(map.GetTerrain(tile), tile.Level, architecture) : RegionalFinish.Plain;
            if (cell is FootprintCell.Visit or FootprintCell.Adjacent)
            {
                entrance = finish;
            }
            else
            {
                bodies++;
                if (++votes[(int)finish] > votes[(int)winner])
                {
                    winner = finish;
                }
            }
        }

        return bodies == 0 ? entrance : votes[(int)winner] * 2 > bodies ? winner : RegionalFinish.Plain;
    }

    public static RegionalFinish For(TerrainType terrain, int level, bool architecture = true) => terrain switch
    {
        TerrainType.Snow or TerrainType.Ice => RegionalFinish.Snow,
        _ when !architecture => RegionalFinish.Plain,
        TerrainType.Lava => RegionalFinish.Ash,
        TerrainType.CursedLands => RegionalFinish.Cursed,
        TerrainType.Subterranean or TerrainType.CoalMine => RegionalFinish.Mineral,
        _ when level > 0 => RegionalFinish.Mineral,
        TerrainType.Sand or TerrainType.Wasteland => RegionalFinish.Sand,
        TerrainType.Swamp => RegionalFinish.Marsh,
        TerrainType.ForestFloor => RegionalFinish.Woodland,
        TerrainType.Highlands or TerrainType.RockyGround => RegionalFinish.Highland,
        _ => RegionalFinish.Plain,
    };
}
