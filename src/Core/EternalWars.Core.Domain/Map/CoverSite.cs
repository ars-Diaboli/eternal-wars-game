using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Objects;

namespace EternalWars.Core.Domain.Map;

/// <summary>What the viewer knows across one edge of an open tile. Several influences can coincide at a ford.</summary>
[Flags]
public enum CoverEdge : byte
{
    None = 0,
    Road = 1,
    FreshWater = 2,
    Shore = 4,
    Woods = 8,
    Stone = 16,
    Closed = 32,
    Unexplored = 64,
    Beach = 128,
}

/// <summary>Local surroundings of walkable vegetation. Slope is rise over run, relief the height above
/// neighbouring ground in cells, and the downhill direction a unit vector or zero on the flat.</summary>
public readonly record struct CoverSite(CoverEdge North, CoverEdge East, CoverEdge South, CoverEdge West,
    float Slope, float Relief, float DownX, float DownY)
{
    public CoverEdge Edges => North | East | South | West;

    public static CoverEdge Influence(MapObjectDefinition definition) => SceneryTable.KindOf(definition) switch
    {
        "tree" or "forest" or "thicket" or "treeline" or "deadwood" or "dead-tree" => CoverEdge.Woods,
        "rock" or "mountain" or "butte" or "outcrop" or "tor" or "pillars" or "mesa" => CoverEdge.Stone,
        _ => CoverEdge.None,
    };

    public static CoverSite At(AdventureMap map, MapPosition tile, IReadOnlyDictionary<MapPosition, int> occupied,
        IReadOnlyDictionary<MapPosition, CoverEdge> scenery, Func<MapPosition, bool>? explored = null,
        bool roads = true, bool rivers = true, bool showScenery = true)
    {
        var height = map.GroundHeightAt(tile);
        var north = Sample(tile.Offset(0, -1), out var n);
        var east = Sample(tile.Offset(1, 0), out var e);
        var south = Sample(tile.Offset(0, 1), out var s);
        var west = Sample(tile.Offset(-1, 0), out var w);
        var dx = (w - e) * 0.5f;
        var dy = (n - s) * 0.5f;
        var slope = MathF.Sqrt((dx * dx) + (dy * dy));
        var relief = height - ((n + e + s + w) * 0.25f);
        return new(north, east, south, west, slope, relief, slope > 0 ? dx / slope : 0, slope > 0 ? dy / slope : 0);

        CoverEdge Sample(MapPosition p, out float elevation)
        {
            elevation = height;
            if (!map.Contains(p))
            {
                return CoverEdge.Closed;
            }

            if (explored != null && !explored(p))
            {
                return CoverEdge.Closed | CoverEdge.Unexplored;
            }

            elevation = map.GroundHeightAt(p);
            var edge = occupied.ContainsKey(p) ? CoverEdge.Closed : CoverEdge.None;
            if (showScenery)
            {
                edge |= scenery.GetValueOrDefault(p);
            }

            if (roads && map.GetRoad(p) != RoadType.None)
            {
                edge |= CoverEdge.Road | CoverEdge.Closed;
            }

            var river = rivers ? map.GetRiver(p) : RiverType.None;
            if (river != RiverType.None)
            {
                edge |= CoverEdge.Closed;
                if (river is RiverType.Clear or RiverType.Muddy)
                {
                    edge |= CoverEdge.FreshWater;
                }
            }

            return edge | (map.GetTerrain(p) switch
            {
                TerrainType.ShallowWater or TerrainType.Water => CoverEdge.Shore | CoverEdge.Closed,
                TerrainType.Beach => CoverEdge.Beach,
                TerrainType.Rock => CoverEdge.Stone | CoverEdge.Closed,
                TerrainType.ForestFloor when map.GetTerrain(tile) != TerrainType.ForestFloor => CoverEdge.Woods,
                _ => CoverEdge.None,
            });
        }
    }
}
