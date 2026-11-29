using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;

namespace EternalWars.Core.Generation;

/// <summary>
/// The generator's scenery picker (ADR-079, MAP-25, ADR-157): what <see cref="ObstacleFiller"/> fills the ground with, from the map's object
/// table (<see cref="GeneratedMap.Content"/>, <c>scenery.csv</c>). A kind is drawn by weight among those with a piece that fits (trees and rocks
/// most, the terrain's own kind far more), then that kind's largest fitting piece.
/// </summary>
public static class SceneryPlacer
{
    /// <summary>What fills a tile no other scenery fits.</summary>
    public const string Fallback = "scenery.rock.small";

    /// <summary>
    /// Covers exactly <paramref name="tiles"/> with scenery made for their ground: tile by tile in reading order, a piece drawn by
    /// <see cref="Pick"/> among those whose every cell is one of the tiles left and suits that cell's terrain, else <see cref="Fallback"/>.
    /// The caller checked that the tiles are free.
    /// </summary>
    internal static void Cover(GeneratedMap map, IReadOnlyCollection<MapPosition> tiles, IReadOnlyList<MapObjectDefinition> scenery, GameRandom random)
    {
        var left = tiles.ToHashSet();
        foreach (var tile in tiles.OrderBy(t => t.Level).ThenBy(t => t.Y).ThenBy(t => t.X))
        {
            if (!left.Contains(tile))
            {
                continue;
            }

            var terrain = map.Map.GetTerrain(tile);
            var fitting = scenery.Where(d => d.Terrains.Contains(terrain) && Cells(d, Anchor(d, tile)).All(c => left.Contains(c) && d.Terrains.Contains(map.Map.GetTerrain(c)))).ToList();
            var definition = fitting.Count == 0 ? map.Definition(Fallback) : Pick(fitting, terrain, random);
            var topLeft = Anchor(definition, tile);
            map.Add(MapObject.Create(map.NextId(), definition, topLeft));
            left.ExceptWith(Cells(definition, topLeft));
        }
    }

    /// <summary>The kind of a scenery id (<c>scenery.tree.pair</c> → <c>tree</c>).</summary>
    public static string KindOf(MapObjectDefinition definition) => SceneryTable.KindOf(definition);

    /// <summary>
    /// How often a kind is drawn on a terrain (ADR-157): trees and rocks most, the terrain's own kind (trees in forests, rocks on broken
    /// ground, dead trees on blighted land) far more; walls and ruins rarely. Placeholder numbers.
    /// </summary>
    public static int Weight(string kind, TerrainType terrain) => kind switch
    {
        "tree" => terrain is TerrainType.ForestFloor ? 24 : terrain is TerrainType.Grass or TerrainType.Highlands or TerrainType.Snow ? 10 : 6,
        "rock" => terrain is TerrainType.Rough or TerrainType.Highlands or TerrainType.RockyGround or TerrainType.Lava or TerrainType.Subterranean
            or TerrainType.Snow ? 16 : 6,
        "dead-tree" => terrain is TerrainType.Wasteland or TerrainType.CursedLands or TerrainType.Swamp ? 12 : 4,
        "mushrooms" => terrain is TerrainType.Subterranean or TerrainType.Swamp ? 6 : 2,
        "bush" or "mound" => 3,
        "wall" or "ruins" => 1,
        // The large kinds (ADR-416): the filler draws them first, among the pieces of six cells or more.
        "mountain" => terrain is TerrainType.Rough or TerrainType.Highlands or TerrainType.RockyGround or TerrainType.Lava or TerrainType.Subterranean ? 10 : 6,
        "forest" => terrain is TerrainType.ForestFloor ? 16 : 8,
        "volcano" or "dune" or "ice-ridge" or "pillars" or "mire" => 6,
        "lake" or "crater" => 4,
        _ => 2,
    };

    /// <summary>A kind drawn by <see cref="Weight"/> among those with a piece that fits, then that kind's largest fitting piece.</summary>
    internal static MapObjectDefinition Pick(List<MapObjectDefinition> fitting, TerrainType terrain, GameRandom random)
    {
        var kinds = fitting.GroupBy(KindOf).OrderBy(g => g.Key, StringComparer.Ordinal).ToList();
        var roll = random.Next(kinds.Sum(g => Weight(g.Key, terrain)));
        var kind = kinds.First(g => (roll -= Weight(g.Key, terrain)) < 0).ToList();
        var largest = kind.Max(d => d.Footprint.OccupiedCells.Count);
        var choices = kind.Where(d => d.Footprint.OccupiedCells.Count == largest).ToList();
        return choices[random.Next(choices.Count)];
    }

    /// <summary>Where the definition's top-left goes so its first blocked cell (row by row) lands on <paramref name="tile"/>.</summary>
    internal static MapPosition Anchor(MapObjectDefinition definition, MapPosition tile)
    {
        var (dx, dy, _) = definition.Footprint.OccupiedCells.OrderBy(c => c.Dy).ThenBy(c => c.Dx).First();
        return tile.Offset(-dx, -dy);
    }

    internal static IEnumerable<MapPosition> Cells(MapObjectDefinition definition, MapPosition topLeft) =>
        definition.Footprint.OccupiedCells.Select(c => topLeft.Offset(c.Dx, c.Dy));
}
