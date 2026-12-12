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
    /// <see cref="Pick(List{MapObjectDefinition}, TerrainType, GameRandom)"/> among those whose every cell is one of the tiles left and suits
    /// that cell's terrain, else <see cref="Fallback"/>. The caller checked that the tiles are free.
    /// </summary>
    internal static void Cover(GeneratedMap map, IReadOnlyCollection<MapPosition> tiles, SceneryPieces scenery, GameRandom random)
    {
        var left = tiles.ToHashSet();
        var fitting = new List<SceneryPieces.Piece>();
        Func<MapPosition, bool> open = left.Contains;
        Func<MapPosition, TerrainType> terrainAt = map.Map.GetTerrain;
        foreach (var tile in tiles.OrderBy(t => t.Level).ThenBy(t => t.Y).ThenBy(t => t.X))
        {
            if (!left.Contains(tile))
            {
                continue;
            }

            var terrain = map.Map.GetTerrain(tile);
            fitting.Clear();
            foreach (var piece in scenery.On(terrain))
            {
                if (piece.Fits(tile, open, terrainAt))
                {
                    fitting.Add(piece);
                }
            }

            var chosen = fitting.Count == 0 ? scenery.Of(map.Definition(Fallback)) : Pick(fitting, terrain, random);
            var topLeft = chosen.TopLeft(tile);
            map.Add(MapObject.Create(map.NextId(), chosen.Definition, topLeft));
            left.ExceptWith(Cells(chosen.Definition, topLeft));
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
            or TerrainType.Snow or TerrainType.StoneCircles or TerrainType.CoalMine ? 16 : 6,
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
    internal static MapObjectDefinition Pick(List<MapObjectDefinition> fitting, TerrainType terrain, GameRandom random) =>
        Pick(fitting, KindOf, d => d.Footprint.OccupiedCells.Count, terrain, random);

    /// <inheritdoc cref="Pick(List{MapObjectDefinition}, TerrainType, GameRandom)"/>
    internal static SceneryPieces.Piece Pick(List<SceneryPieces.Piece> fitting, TerrainType terrain, GameRandom random) =>
        Pick(fitting, p => p.Kind, p => p.Count, terrain, random);

    private static T Pick<T>(List<T> fitting, Func<T, string> kindOf, Func<T, int> size, TerrainType terrain, GameRandom random)
    {
        // The kinds in name order, each drawn by its weight; then the kind's largest pieces, in the order they fit.
        var kinds = new List<string>();
        foreach (var candidate in fitting)
        {
            if (!kinds.Contains(kindOf(candidate)))
            {
                kinds.Add(kindOf(candidate));
            }
        }

        kinds.Sort(StringComparer.Ordinal);
        var roll = random.Next(kinds.Sum(k => Weight(k, terrain)));
        var kind = kinds.First(k => (roll -= Weight(k, terrain)) < 0);
        var largest = fitting.Where(c => kindOf(c) == kind).Max(size);
        var choices = fitting.Where(c => kindOf(c) == kind && size(c) == largest).ToList();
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

/// <summary>
/// A scenery table worked out once a stage: each piece's cells from the tile it is anchored on (<see cref="SceneryPlacer.Anchor"/>), the
/// terrains it is made for, and per terrain the pieces made for it in the table's order (all, and the large ones), so a tile's candidates are
/// not filtered from the whole table.
/// </summary>
internal sealed class SceneryPieces
{
    private readonly List<Piece> _pieces;
    private readonly Dictionary<MapObjectDefinition, Piece> _of = [];
    private readonly Dictionary<(TerrainType Terrain, bool Large), Piece[]> _on = [];

    public SceneryPieces(IReadOnlyList<MapObjectDefinition> scenery)
    {
        Definitions = scenery;
        _pieces = [.. scenery.Select(d => new Piece(d))];
    }

    /// <summary>The table, in its order.</summary>
    public IReadOnlyList<MapObjectDefinition> Definitions { get; }

    /// <summary>The pieces made for the terrain (<paramref name="large"/>: only those of <see cref="ObstacleFiller.LargePiece"/> cells or more), in the table's order.</summary>
    public Piece[] On(TerrainType terrain, bool large = false)
    {
        if (!_on.TryGetValue((terrain, large), out var pieces))
        {
            pieces = [.. _pieces.Where(p => p.Definition.Terrains.Contains(terrain) && (!large || p.Count >= ObstacleFiller.LargePiece))];
            _on[(terrain, large)] = pieces;
        }

        return pieces;
    }

    /// <summary>The piece of a definition, of the table or not.</summary>
    public Piece Of(MapObjectDefinition definition)
    {
        if (!_of.TryGetValue(definition, out var piece))
        {
            piece = _pieces.FirstOrDefault(p => p.Definition == definition) ?? new Piece(definition);
            _of[definition] = piece;
        }

        return piece;
    }

    /// <summary>A scenery piece: its definition, kind and size, and its cells from the tile it is anchored on.</summary>
    internal sealed class Piece
    {
        private readonly (int Dx, int Dy)[] _cells;
        private readonly (int Dx, int Dy) _corner;
        private readonly TerrainType[] _suits;

        public Piece(MapObjectDefinition definition)
        {
            Definition = definition;
            Kind = SceneryPlacer.KindOf(definition);
            Count = definition.Footprint.OccupiedCells.Count;
            var corner = SceneryPlacer.Anchor(definition, new MapPosition(0, 0));
            _corner = (corner.X, corner.Y);
            _cells = [.. definition.Footprint.OccupiedCells.Select(c => (c.Dx + corner.X, c.Dy + corner.Y))];
            _suits = [.. definition.Terrains];
        }

        public MapObjectDefinition Definition { get; }

        public string Kind { get; }

        /// <summary>How many cells the piece takes.</summary>
        public int Count { get; }

        /// <summary>The piece's top-left tile when it is anchored on <paramref name="tile"/>.</summary>
        public MapPosition TopLeft(MapPosition tile) => tile.Offset(_corner.Dx, _corner.Dy);

        /// <summary>
        /// Whether every cell of the piece anchored on <paramref name="tile"/> is <paramref name="open"/> and of a terrain it is made for.
        /// </summary>
        public bool Fits(MapPosition tile, Func<MapPosition, bool> open, Func<MapPosition, TerrainType> terrain)
        {
            foreach (var (dx, dy) in _cells)
            {
                var cell = tile.Offset(dx, dy);
                if (!open(cell) || Array.IndexOf(_suits, terrain(cell)) < 0)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
