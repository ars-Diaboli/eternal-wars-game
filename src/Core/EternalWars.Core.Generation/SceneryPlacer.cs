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
    /// <see cref="Pick(List{MapObjectDefinition}, TerrainType, GameRandom, Func{string, int})"/> among those whose every cell is one of the tiles left and suits
    /// that cell's terrain, else <see cref="Fallback"/>. The caller checked that the tiles are free. <paramref name="near"/> is the fill's
    /// neighbourhood when the cover is part of a larger one (a mirrored zone's), so its landmarks count toward the same caps.
    /// </summary>
    internal static void Cover(GeneratedMap map, IReadOnlyCollection<MapPosition> tiles, SceneryPieces scenery, GameRandom random, SceneryNeighbourhood? near = null)
    {
        var left = tiles.ToHashSet();
        var fitting = new List<SceneryPieces.Piece>();
        Func<MapPosition, bool> open = left.Contains;
        Func<MapPosition, TerrainType> terrainAt = map.Map.GetTerrain;
        near ??= new SceneryNeighbourhood(); // like grows by like (ADR-555)
        Func<string, int> affinity = near.Affinity;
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
                if (near.Allows(piece.Kind) && piece.Fits(tile, open, terrainAt))
                {
                    fitting.Add(piece);
                }
            }

            near.Look(tile);
            var chosen = fitting.Count == 0 ? scenery.Of(map.Definition(Fallback)) : Pick(fitting, terrain, random, affinity);
            var topLeft = chosen.TopLeft(tile);
            map.Add(MapObject.Create(map.NextId(), scenery.Variety.Choose(chosen.Definition, topLeft), topLeft));
            var cells = Cells(chosen.Definition, topLeft).ToList();
            near.Add(chosen.Kind, cells);
            left.ExceptWith(cells);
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
        // The nature obstacles (ADR-554, ADR-555): each its own row; the ground's own kind more.
        "outcrop" => terrain is TerrainType.Rough or TerrainType.Highlands or TerrainType.RockyGround or TerrainType.Lava or TerrainType.Subterranean
            or TerrainType.Snow or TerrainType.Ice or TerrainType.StoneCircles or TerrainType.CoalMine ? 6 : 3,
        "cactus" => terrain is TerrainType.Sand or TerrainType.Wasteland ? 9 : 3,
        "marsh" => terrain is TerrainType.Swamp ? 9 : 3,
        "thicket" => terrain is TerrainType.ForestFloor ? 6 : 3,
        "deadwood" => terrain is TerrainType.Wasteland or TerrainType.CursedLands or TerrainType.Swamp ? 3 : 2,
        "relic" => 1,
        // Set pieces of one cell to four (ADR-561): drowned trees, reeds and ruins in shallow water; tors and treeline stands on the tundra.
        "backwater" => terrain is TerrainType.ShallowWater ? 9 : 3,
        "tor" => terrain is TerrainType.Tundra ? 8 : terrain is TerrainType.Snow or TerrainType.Highlands or TerrainType.RockyGround or TerrainType.StoneCircles
            or TerrainType.Ice ? 4 : 2,
        "treeline" => terrain is TerrainType.Tundra or TerrainType.Snow ? 8 : terrain is TerrainType.Highlands ? 4 : 2,
        // The thin grounds' own (ADR-562): desert and dune scrub, the shore's wrecks and driftwood, the cursed lands' thorns and graves. Accents
        // among the cheaper rocks, thickets and dead trees: their models are about three times as heavy.
        "scrub" => terrain is TerrainType.Sand or TerrainType.Beach or TerrainType.Wasteland ? 2 : 1,
        "shore" => terrain is TerrainType.Beach ? 2 : 1,
        "blight" => terrain is TerrainType.CursedLands ? 4 : 1,
        "graveyard" => terrain is TerrainType.CursedLands ? 3 : 1,
        // The desert's red-rock formations (ADR-564): arches, mesas, fins and monoliths of two cells to six, drawn rarely: as outcrops they
        // were the kind's largest pieces and outweighed a wasteland's dead trees and craters.
        "butte" => 1,
        // Giant skeletons on barren ground, and now and then a farmstead (ADR-555) with its farmyard's carts, wells and ricks (ADR-560).
        "skeleton" => terrain is TerrainType.Sand or TerrainType.Beach or TerrainType.Wasteland or TerrainType.CursedLands ? 2 : 1,
        "hamlet" or "farmyard" => 1,
        // The large kinds (ADR-416): the filler draws them first, among the pieces of six cells or more.
        "mountain" => terrain is TerrainType.Rough or TerrainType.Highlands or TerrainType.RockyGround or TerrainType.Lava or TerrainType.Subterranean ? 10 : 6,
        "forest" => terrain is TerrainType.ForestFloor ? 16 : 8,
        "volcano" or "dune" or "ice-ridge" or "pillars" or "mire" => 6,
        // Keep pools occasional outside the original green, wet and frozen regions.
        // Adjacent water pieces already attract each other through the wet group.
        "pond" or "lake" when terrain is TerrainType.Sand or TerrainType.Beach or TerrainType.Wasteland
            or TerrainType.CursedLands or TerrainType.Lava or TerrainType.Subterranean => 1,
        // On the wasteland the largest craters compete with clustered buttes in the first fill (ADR-564).
        "crater" when terrain == TerrainType.Wasteland => 5,
        "lake" or "crater" => 4,
        _ => 2,
    };

    /// <summary>
    /// The most pieces of a kind one fill lays (a zone's, a cover's, an editor scatter's; ADR-555): a giant skeleton is a landmark, one a fill;
    /// a hamlet a few buildings together, and a few farmyard pieces (ADR-560); any other kind as many as fit.
    /// </summary>
    public static int MostOf(string kind) => kind switch
    {
        "skeleton" => 1,
        "hamlet" or "farmyard" => 3,
        _ => int.MaxValue,
    };

    /// <summary>How much more often a kind is drawn beside a piece of its own kind (ADR-555): woods grow as woods, rocks lie in fields.</summary>
    public const int SameKindAffinity = 4;

    /// <summary>How much more often a kind is drawn beside a piece of its group (<see cref="GroupOf"/>): shrubs and logs by trees, outcrops by rocks.</summary>
    public const int GroupAffinity = 2;

    /// <summary>
    /// The group a kind grows with (ADR-555): the woods (trees, forests, bushes, thickets, mushrooms, flowers, treeline stands), stone (rocks,
    /// outcrops, tors, buttes, mountains, pillars, fissures, mounds, craters, ridges), the dead (dead trees, deadwood, bones, skeletons, blighted
    /// thorns and trees, graves), the wet (marsh plants, backwater and shore pieces, ponds, lakes, mires),
    /// the desert (cacti, scrub, dunes) and the village (hamlet buildings and their farmyards, ADR-560); any other kind is a group of its own.
    /// </summary>
    public static string GroupOf(string kind) => kind switch
    {
        "tree" or "forest" or "bush" or "thicket" or "mushrooms" or "flowers" or "treeline" => "woods",
        "rock" or "outcrop" or "tor" or "butte" or "mountain" or "pillars" or "fissure" or "mound" or "volcano" or "crater" or "ice-ridge" => "stone",
        "dead-tree" or "deadwood" or "bones" or "skeleton" or "blight" or "graveyard" => "dead",
        "marsh" or "backwater" or "shore" or "pond" or "lake" or "mire" => "wet",
        "cactus" or "scrub" or "dune" => "desert",
        "hamlet" or "farmyard" => "village",
        _ => kind,
    };

    /// <summary>A kind drawn by <see cref="Weight"/> among those with a piece that fits, then that kind's largest fitting piece.</summary>
    internal static MapObjectDefinition Pick(List<MapObjectDefinition> fitting, TerrainType terrain, GameRandom random, Func<string, int>? affinity = null) =>
        Pick(fitting, KindOf, d => d.Footprint.OccupiedCells.Count, terrain, random, affinity);

    /// <inheritdoc cref="Pick(List{MapObjectDefinition}, TerrainType, GameRandom, Func{string, int})"/>
    internal static SceneryPieces.Piece Pick(List<SceneryPieces.Piece> fitting, TerrainType terrain, GameRandom random, Func<string, int>? affinity = null) =>
        Pick(fitting, p => p.Kind, p => p.Count, terrain, random, affinity);

    private static T Pick<T>(List<T> fitting, Func<T, string> kindOf, Func<T, int> size, TerrainType terrain, GameRandom random, Func<string, int>? affinity)
    {
        // The kinds in name order, each drawn by its weight (times its affinity to what lies near, ADR-555); then the kind's largest pieces, in
        // the order they fit.
        var kinds = new List<string>();
        foreach (var candidate in fitting)
        {
            if (!kinds.Contains(kindOf(candidate)))
            {
                kinds.Add(kindOf(candidate));
            }
        }

        kinds.Sort(StringComparer.Ordinal);
        int WeightOf(string k) => Weight(k, terrain) * (affinity?.Invoke(k) ?? 1);
        var roll = random.Next(kinds.Sum(WeightOf));
        var kind = kinds.First(k => (roll -= WeightOf(k)) < 0);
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
/// The kinds of the scenery placed so far, by tile (ADR-555): how much more a kind is drawn on a tile when its kind
/// (<see cref="SceneryPlacer.SameKindAffinity"/>) or its group (<see cref="SceneryPlacer.GroupAffinity"/>) lies within <see cref="Reach"/> tiles.
/// </summary>
internal sealed class SceneryNeighbourhood
{
    /// <summary>How far a placed piece draws its kind, in tiles either way.</summary>
    public const int Reach = 2;

    private readonly Dictionary<MapPosition, string> _kinds = [];
    private readonly Dictionary<string, int> _counts = new(StringComparer.Ordinal);
    private readonly HashSet<string> _near = new(StringComparer.Ordinal);
    private readonly HashSet<string> _nearGroups = new(StringComparer.Ordinal);

    /// <summary>A piece of <paramref name="kind"/> now lies on <paramref name="cells"/>.</summary>
    public void Add(string kind, IEnumerable<MapPosition> cells)
    {
        _counts[kind] = _counts.GetValueOrDefault(kind) + 1;
        foreach (var cell in cells)
        {
            _kinds[cell] = kind;
        }
    }

    /// <summary>Whether another piece of <paramref name="kind"/> may be laid: fewer than its <see cref="SceneryPlacer.MostOf"/> lie already.</summary>
    public bool Allows(string kind) => Allows(kind, 0);

    /// <summary>Whether another piece of <paramref name="kind"/> may be laid with room kept for <paramref name="reserved"/> more of it.</summary>
    public bool Allows(string kind, int reserved) => _counts.GetValueOrDefault(kind) < SceneryPlacer.MostOf(kind) - reserved;

    /// <summary>Gathers what lies near <paramref name="tile"/>: <see cref="Affinity"/> then answers for it.</summary>
    public void Look(MapPosition tile)
    {
        _near.Clear();
        _nearGroups.Clear();
        for (var dy = -Reach; dy <= Reach; dy++)
        {
            for (var dx = -Reach; dx <= Reach; dx++)
            {
                if (_kinds.TryGetValue(tile.Offset(dx, dy), out var kind) && _near.Add(kind))
                {
                    _nearGroups.Add(SceneryPlacer.GroupOf(kind));
                }
            }
        }
    }

    /// <summary>How much more <paramref name="kind"/> is drawn on the tile last looked at.</summary>
    public int Affinity(string kind) =>
        _near.Contains(kind) ? SceneryPlacer.SameKindAffinity : _nearGroups.Contains(SceneryPlacer.GroupOf(kind)) ? SceneryPlacer.GroupAffinity : 1;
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

    public SceneryPieces(AdventureMap map, MapObjectCatalog catalog, ulong seed, bool details = true)
    {
        var scenery = catalog.OfKind(MapObjectKind.Scenery).OrderBy(d => d.Id, StringComparer.Ordinal).ToList();
        // Treasure seals are fixed inputs to the later fill. Keep their original family choices.
        var choices = details ? scenery : scenery.Where(d => !d.Id.Contains(".authored-wild-", StringComparison.Ordinal));
        Variety = new SceneryVariation(map, choices, seed);
        // Named art variants share the base piece's footprint. Do not multiply its generation weight.
        // Keep authored scenery out of the weighted draw. SceneryVariation can vary a repeated natural piece afterwards.
        // The editor and its terrain-aware scatter brush still see the full catalog.
        Definitions = [.. scenery.Where(d => !SceneryVariants.IsNamed(d.Id)
            && !d.Id.Contains(".authored-", StringComparison.Ordinal)
            && !d.Id.StartsWith("scenery.farmyard.harvest-", StringComparison.Ordinal)
            && !d.Id.StartsWith("scenery.hamlet.faction-", StringComparison.Ordinal))];
        _pieces = [.. Definitions.Select(d => new Piece(d))];
    }

    public SceneryVariation Variety { get; }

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
