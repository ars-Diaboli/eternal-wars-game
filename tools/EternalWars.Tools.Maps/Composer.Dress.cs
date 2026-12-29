using System.Collections.Concurrent;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Generation;

namespace EternalWars.Tools.Maps;

/// <summary>The scenery: scenes a recipe sets out by hand (a village, an orchard, a graveyard), then woods, crags and scrub over the rest.</summary>
internal sealed partial class Composer
{
    /// <summary>The pieces of the catalogue that suit a ground, and the named landmarks among their models.</summary>
    private static readonly Dictionary<TerrainType, List<Piece>> Pieces = Enum.GetValues<TerrainType>().ToDictionary(t => t, t => Content.Objects.All
        .Where(d => d.Kind == MapObjectKind.Scenery && d.Terrains.Contains(t) && (!d.Id.Contains(".art-", StringComparison.Ordinal) || d.Id.Contains(".art-landmark-", StringComparison.Ordinal)))
        // These sets belong in named scenes. Adding them to the weighted draw changes every later placement.
        .Where(d => !d.Id.Contains(".authored-dryland-", StringComparison.Ordinal)
            && !d.Id.Contains(".authored-wild-", StringComparison.Ordinal)
            && !d.Id.Contains(".authored-cropland-", StringComparison.Ordinal)
            && !d.Id.Contains(".authored-forsaken-", StringComparison.Ordinal)
            && !d.Id.Contains(".authored-fell-", StringComparison.Ordinal)
            && !d.Id.Contains(".authored-regional-", StringComparison.Ordinal))
        .Select(d => new Piece(d, SceneryPlacer.KindOf(d))).OrderBy(p => p.Definition.Id, StringComparer.Ordinal).ToList());

    /// <summary>Where each scenery definition stands, so that the same piece does not turn up again next to itself.</summary>
    private readonly Dictionary<string, List<MapPosition>> _pieces = new(StringComparer.Ordinal);
    private readonly Dictionary<MapPosition, MapObjectDefinition> _redress = [];

    private sealed record Piece(MapObjectDefinition Definition, string Kind)
    {
        public int Cells { get; } = Definition.Footprint.OccupiedCells.Count;

        public string Name { get; } = Definition.Id["scenery.".Length..];

        public bool IsLandmark { get; } = Definition.Id.Contains(".art-landmark-", StringComparison.Ordinal);
    }

    /// <summary>Replace scenery at exact origins after the draw, keeping every blocked cell and object id.</summary>
    public void Redress(params (int X, int Y, string Name)[] pieces)
    {
        foreach (var (x, y, name) in pieces)
        {
            _redress.Add(new MapPosition(x, y, Level), Content.Objects.Get($"scenery.{name}"));
        }
    }

    /// <summary>Give neighbouring orchard rows and fields a common season without changing the planting draw.</summary>
    public void Cropland(params (int X, int Y, string Crop)[] plots) =>
        Redress([.. plots.Select(p => (p.X, p.Y, $"farmyard.authored-cropland-{p.Crop}"))]);

    // Keep the recipe's scenes, rows and explicit substitutions, including the regional sets
    // reserved above. Only break up repeats from Dress, after its last weighted draw (ADR-795).
    private void ApplyRedressing(int firstFill)
    {
        var variety = new SceneryVariation(Map, Content.Objects.OfKind(MapObjectKind.Scenery)
            .Where(d => !d.Id.Contains(".authored-regional-", StringComparison.Ordinal)), _seed);
        for (var index = 0; index < _placed.Count; index++)
        {
            var placed = _placed[index];
            if (placed.Definition.Kind != MapObjectKind.Scenery) continue;
            if (_redress.Remove(placed.At, out var replacement))
            {
                _fixedScenery.Add(placed.Id);
                variety.Keep(replacement, placed.At);
            }
            else
            {
                if (index < firstFill || placed.Definition.Id.Contains(".authored-", StringComparison.Ordinal))
                {
                    variety.Keep(placed.Definition, placed.At);
                    continue;
                }

                // A tree can share an origin with the open corner of a lake. Use this exact object.
                replacement = variety.Choose(placed.Definition, placed.At);
                if (replacement == placed.Definition) continue;
            }

            var cells = replacement.Footprint.OccupiedCells;
            if (replacement.Kind != MapObjectKind.Scenery || !cells.SequenceEqual(placed.Definition.Footprint.OccupiedCells)
                || cells.Any(c => !replacement.Terrains.Contains(Ground(placed.At.Offset(c.Dx, c.Dy)))))
            {
                Problems.Add($"{replacement.Id} cannot replace {placed.Definition.Id} at {placed.At}.");
                continue;
            }

            _placed[index] = placed with { Definition = replacement };
            _objects[index] = Plain(replacement, placed.Id, placed.At);
        }

        foreach (var (at, replacement) in _redress)
        {
            Problems.Add($"No scenery to replace with {replacement.Id} at {at}.");
        }
    }

    /// <summary>One piece of scenery as near the tile as it fits: a landmark the recipe wants just there.</summary>
    public void Landmark(string name, int x, int y, int reach = 6)
    {
        var definition = Content.Objects.Get($"scenery.{name}");
        foreach (var at in Outwards(new MapPosition(x, y, Level), reach))
        {
            if (Suits(definition, at, _ => true))
            {
                Lay(definition, at);
                return;
            }
        }

        Problems.Add($"No room for {name} near {x}, {y} on level {Level}.");
    }

    /// <summary>
    /// A scene: <paramref name="count"/> pieces of the list strewn over an oval, the first ones first, with free tiles between them. What finds no
    /// room is left out.
    /// </summary>
    public void Scene(string[] names, int x, int y, double rx, double ry, int count, int gap = 1)
    {
        var draw = new Draw(Part($"scene {names[0]} {x} {y}"));
        var oval = Tiles().Where(p => Oval(p, x, y, rx, ry) < 1).ToList();
        // The first roof sets the lane for the rest of the yard. Keep the original
        // draw for unrelated scenes, including graveyards and natural formations.
        var yard = names == Scenes.Village || names == Scenes.Farm;
        MapPosition? lane = null;
        var roofs = new List<(MapObjectDefinition Definition, MapPosition At)>();
        for (var i = 0; i < count && oval.Count > 0; i++)
        {
            var definition = Content.Objects.Get($"scenery.{names[i % names.Length]}");
            var candidates = Enumerable.Range(0, 60).Select(_ => oval[draw.Below(oval.Count)])
                .Where(at => Suits(definition, at, p => (!yard || !Around(p).Any(n => Is(n, Use.Entrance)))
                    && (gap == 0 || !Around(p).Any(n => Contains(n) && Is(n, Use.Body) && !ownCells(definition, at, n)))));
            if (yard)
            {
                if (definition.Id is RuralScenery.Oven or RuralScenery.Rick)
                    candidates = candidates.Where(at => roofs.Any(r => RuralScenery.Supports(definition.Id, r.Definition)
                        && Distance(at, r.At) <= 4));
                if (lane is { } front)
                    candidates = candidates.OrderBy(at => Distance(at, front) + Math.Abs(at.Y - front.Y));
            }

            var best = candidates.Cast<MapPosition?>().FirstOrDefault();
            if (best is { } spot)
            {
                Lay(definition, spot);
                if (yard)
                {
                    roofs.Add((definition, spot));
                    lane ??= Outwards(spot, 5).Where(p => Contains(p) && OnRoad(p)).Cast<MapPosition?>().FirstOrDefault()
                        ?? spot.Offset(0, definition.Footprint.Height);
                }
            }
        }

        static int Distance(MapPosition a, MapPosition b) => Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));

        static bool ownCells(MapObjectDefinition definition, MapPosition at, MapPosition p) =>
            definition.Footprint.OccupiedCells.Any(c => at.Offset(c.Dx, c.Dy) == p);
    }

    /// <summary>Pieces in rows with a fixed step, as somebody planted or buried them: an orchard, a field, a graveyard. Taken tiles are skipped.</summary>
    public void Rows(string[] names, int x, int y, int columns, int rows, int stepX, int stepY)
    {
        var draw = new Draw(Part($"rows {names[0]} {x} {y}"));
        for (var row = 0; row < rows; row++)
        {
            for (var column = 0; column < columns; column++)
            {
                var definition = Content.Objects.Get($"scenery.{draw.Of(names)}");
                var at = new MapPosition(x + (column * stepX), y + (row * stepY), Level);
                if (Suits(definition, at, _ => true))
                {
                    Lay(definition, at);
                }
            }
        }
    }

    /// <summary>A line of pieces along the points, one every <paramref name="step"/> tiles: a wall, an avenue, a row of stakes.</summary>
    public void Line(string[] names, int step, params (int X, int Y)[] points)
    {
        var draw = new Draw(Part($"line {names[0]} {points[0]} {points[^1]}"));
        for (var i = 1; i < points.Length; i++)
        {
            var (from, to) = (points[i - 1], points[i]);
            var length = Math.Max(Math.Abs(to.X - from.X), Math.Abs(to.Y - from.Y));
            for (var along = 0; along <= length; along += step)
            {
                var at = new MapPosition(from.X + ((to.X - from.X) * along / Math.Max(1, length)), from.Y + ((to.Y - from.Y) * along / Math.Max(1, length)), Level);
                var definition = Content.Objects.Get($"scenery.{draw.Of(names)}");
                if (Suits(definition, at, _ => true))
                {
                    Lay(definition, at);
                }
            }
        }
    }

    private bool Suits(MapObjectDefinition definition, MapPosition at, Func<MapPosition, bool> wanted)
    {
        foreach (var (dx, dy, _) in definition.Footprint.OccupiedCells)
        {
            var p = at.Offset(dx, dy);
            if (!Contains(p) || UseOf(p) != Use.None || OnRoad(p) || InRiver(p) || !Passable(p) || !definition.Terrains.Contains(Ground(p)) || !wanted(p))
            {
                return false;
            }
        }

        return true;
    }

    private void Lay(MapObjectDefinition definition, MapPosition at)
    {
        Add(definition, at);
        if (!_pieces.TryGetValue(definition.Id, out var list))
        {
            _pieces[definition.Id] = list = [];
        }

        list.Add(at);
    }

    /// <summary>Fills in each region's share of its free ground, in clumps: the largest pieces first, in the thick of a clump, the smallest at its edge.</summary>
    private void Dress()
    {
        // Reserve exact authored plots before scatter can occupy a corner with a
        // differently shaped piece. Existing scene substitutions still go through
        // ApplyRedressing and its exact footprint and terrain checks.
        foreach (var (at, definition) in _redress)
        {
            if (Suits(definition, at, _ => true)) Lay(definition, at);
        }

        for (Level = 0; Level < Map.Levels; Level++)
        {
            var seed = Part("dress");
            var ways = Distances(p => Is(p, Use.Way | Use.Entrance) || OnRoad(p));
            var wall = Distances(p => !Passable(p));
            var open = Tiles().Where(p => Passable(p) && UseOf(p) == Use.None && !OnRoad(p) && !InRiver(p)).ToList();
            var fill = new Dictionary<MapPosition, double>();
            var budget = new Dictionary<Region, int>();
            var free = Tiles().Where(p => Passable(p) && !Is(p, Use.Body | Use.Entrance) && !OnRoad(p) && !InRiver(p)).GroupBy(p => RegionAt(p)!).ToDictionary(g => g.Key, g => g.Count());
            foreach (var group in open.GroupBy(p => RegionAt(p)!))
            {
                var scored = group.Select(p => (Tile: p, Score:
                    (1.9 * Noise.At(p.X, p.Y, 9, seed)) + (0.12 * Math.Min(5, ways[p.X, p.Y])) + (wall[p.X, p.Y] <= 2 ? 0.2 : 0)
                    + (0.6 * Rim(p)) - (Ground(p) is TerrainType.ShallowWater or TerrainType.Ice ? 0.22 : 0) + (_thick.Contains(p) ? 9 : 0)))
                    .OrderByDescending(p => p.Score).ThenBy(p => p.Tile.Y).ThenBy(p => p.Tile.X).ToList();
                // The share counts the open ways too, so a region full of finds is filled in closer around them.
                budget[group.Key] = Math.Max(scored.Count(p => p.Score > 8), (int)Math.Min(scored.Count * 0.94, free[group.Key] * group.Key.Scenery));
                foreach (var (tile, score) in scored.Take(budget[group.Key]))
                {
                    fill[tile] = score;
                }
            }

            var kinds = new Dictionary<string, ulong>(StringComparer.Ordinal);
            var draw = new Draw(seed);
            var order = fill.OrderByDescending(f => f.Value).ThenBy(f => f.Key.Y).ThenBy(f => f.Key.X).Select(f => f.Key).ToList();
            foreach (var (least, most, chance) in new[] { (9, 99, 0.8), (6, 8, 0.5), (3, 5, 0.6), (2, 2, 0.7), (1, 1, 1.0) })
            {
                foreach (var tile in order)
                {
                    if (!fill.ContainsKey(tile) || draw.Share() > chance || (budget[RegionAt(tile)!] <= 0 && !_thick.Contains(tile)))
                    {
                        continue;
                    }

                    var kit = RegionAt(tile)!.Kit;
                    var fitting = new List<(Piece Piece, MapPosition At, double Weight)>();
                    foreach (var piece in Pieces[Ground(tile)].Where(p => p.Cells >= least && p.Cells <= most))
                    {
                        // Any cell of the piece may lie on the tile. A large piece may stand out of the clump by up to a third of its cells.
                        var turn = draw.Below(piece.Cells);
                        for (var i = 0; i < Math.Min(piece.Cells, 8); i++)
                        {
                            var cells = piece.Definition.Footprint.OccupiedCells;
                            var (dx, dy, _) = cells[(turn + i) % piece.Cells];
                            var at = tile.Offset(-dx, -dy);
                            if (!Suits(piece.Definition, at, p => fill.ContainsKey(p) || (piece.Cells >= 6 && ways[p.X, p.Y] > 1))
                                || cells.Count(c => fill.ContainsKey(at.Offset(c.Dx, c.Dy))) * 3 < piece.Cells * 2)
                            {
                                continue;
                            }

                            if (Weigh(piece, at, kit, kinds) is > 0 and var weight)
                            {
                                fitting.Add((piece, at, weight));
                            }

                            break;
                        }
                    }

                    if (fitting.Count == 0)
                    {
                        continue;
                    }

                    var (chosen, spot, _) = draw.Weighted(fitting, f => f.Weight);
                    Lay(chosen.Definition, spot);
                    foreach (var (dx, dy, _) in chosen.Definition.Footprint.OccupiedCells)
                    {
                        fill.Remove(spot.Offset(dx, dy));
                        budget[RegionAt(spot.Offset(dx, dy))!]--;
                    }
                }
            }

            // A lone tree or stone here and there in the open.
            foreach (var tile in open.Where(p => UseOf(p) == Use.None && Noise.Hash(p.X, p.Y, seed + 5) < 0.035 && ways[p.X, p.Y] > 1))
            {
                var kit = RegionAt(tile)?.Kit;
                // A piece's one cell need not be its first: the piece is laid so that this cell takes the tile.
                var singles = Pieces[Ground(tile)].Where(p => p.Cells == 1)
                    .Select(p => (Piece: p, At: tile.Offset(-p.Definition.Footprint.OccupiedCells[0].Dx, -p.Definition.Footprint.OccupiedCells[0].Dy)))
                    .Select(p => (p.Piece, p.At, Weight: Weigh(p.Piece, p.At, kit, kinds))).Where(p => p.Weight > 0).ToList();
                if (singles.Count > 0)
                {
                    var (piece, at, _) = draw.Weighted(singles, s => s.Weight);
                    Lay(piece.Definition, at);
                }
            }
        }

        Level = 0;
    }

    /// <summary>How near a tile lies to the map's edge, 1 on it and 0 from the fifth tile in: a map ends in woods and crags, not in a lawn.</summary>
    private double Rim(MapPosition p) => Math.Max(0, 1 - (Math.Min(Math.Min(p.X, p.Y), Math.Min(Width - 1 - p.X, Height - 1 - p.Y)) / 5.0));

    /// <summary>
    /// How readily a piece is taken at a tile: the generator's weight of its kind on that ground, more where the kind clumps and where the region's
    /// kit wants it, less where the same piece stands near.
    /// </summary>
    private double Weigh(Piece piece, MapPosition at, Kit? kit, Dictionary<string, ulong> kinds)
    {
        // These working props belong to explicit yards, never random gaps in the wilderness.
        if (piece.Definition.Id is RuralScenery.Oven or RuralScenery.Rick) return 0;
        if (!kinds.TryGetValue(piece.Kind, out var seed))
        {
            kinds[piece.Kind] = seed = Part($"kind {piece.Kind}");
        }

        var ground = Ground(at.Offset(piece.Definition.Footprint.OccupiedCells[0].Dx, 0));
        var clump = Noise.At(at.X, at.Y, 10, seed);
        // Fixed plots depend on the original draws, including the ground beneath named scenery.
        var frequency = FixedPlots && ground == TerrainType.Wasteland && piece.Kind == "crater"
            ? 4 : SceneryPlacer.Weight(piece.Kind, ground);
        var weight = frequency * (0.06 + (7 * clump * clump * clump * clump));
        foreach (var (kind, factor) in kit?.Dress ?? [])
        {
            if (kind == piece.Kind || kind == piece.Name)
            {
                weight *= factor;
            }
        }

        // Walls belong to the recipes' own scenes and to the old kingdoms; elsewhere they would fill every gap that nothing else fits.
        if (piece.Kind == "wall" && kit?.Dress.Any(d => d is ("wall", > 1)) != true)
        {
            return 0;
        }

        // The weight is the kind's: a kind of a hundred pieces is no likelier than one of three.
        weight /= KindSize(piece.Kind, ground, piece.Cells);
        if (piece.IsLandmark)
        {
            weight *= 1.5;
        }

        if (_pieces.TryGetValue(piece.Definition.Id, out var others) && others.Count > 0)
        {
            var apart = piece.IsLandmark || piece.Kind is "hamlet" or "farmyard" or "skeleton" or "ruins" or "relic" or "volcano" ? 26 : piece.Kind is "forest" or "tree" or "treeline" ? 2 : piece.Cells >= 3 ? 9 : 4;
            var near = others.Where(o => o.Level == at.Level).Select(o => Reach(o, at)).DefaultIfEmpty(99).Min();
            weight *= near >= apart ? 1 : piece.IsLandmark || apart == 26 ? 0 : 0.25;
        }

        return weight;
    }

    private static readonly ConcurrentDictionary<(string Kind, TerrainType Ground, int Band), int> KindSizes = [];

    private static int KindSize(string kind, TerrainType ground, int cells) => KindSizes.GetOrAdd((kind, ground, Band(cells)),
        key => Math.Max(1, Pieces[key.Ground].Count(p => p.Kind == key.Kind && Band(p.Cells) == key.Band)));

    private static int Band(int cells) => cells >= 6 ? 6 : cells >= 3 ? 3 : cells;
}
