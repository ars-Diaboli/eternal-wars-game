using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;

namespace EternalWars.Core.Generation;

/// <summary>
/// Stage 6b of the generator (ADR-416): fills a share of each zone's <see cref="Fillable"/> ground with scenery, after everything else is
/// placed. The zone's obstacle density sets the share (<see cref="SharePerMille"/>, each tile weighed by its terrain's
/// <see cref="SceneryDensity.Fill"/>): sparse leaves open fields, dense leaves corridors along the free paths (<see cref="ZonePaths"/>),
/// which are never filled, so every object stays reachable.
/// <list type="bullet">
/// <item><b>Order</b>: first pieces of <see cref="LargePiece"/> cells or more, until half the share is filled, then any piece. Each time a
/// fillable tile is drawn and <see cref="SceneryPlacer.Pick"/> chooses among the pieces whose every cell fits there and suits its terrain;
/// the last pass falls back to <see cref="SceneryPlacer.Fallback"/>. Streams: <c>fill</c> per zone.</item>
/// <item><b>Mirrored zones</b> (ADR-117): the first zone of a mirror cycle is filled, its images get its pieces through the symmetry, the
/// same scenery turned to lie as the image of the original; where an image cell is not fillable there (an object or path stands on it), the
/// rest of that piece's cells are covered with what fits, and what the image still lacks of its own share is filled as above.</item>
/// </list>
/// </summary>
public static class ObstacleFiller
{
    /// <summary>The first pass places only pieces of at least this many cells.</summary>
    public const int LargePiece = 6;

    /// <summary>
    /// The share of a zone's fillable ground the density fills, per mille, on terrain of 100 % <see cref="SceneryDensity.Fill"/> (the middles
    /// of the density plan's targets 25–35, 45–60 and 65–80 %; placeholders). No piece goes past the zone's target, so a share stays in its
    /// band on every terrain.
    /// </summary>
    public static int SharePerMille(ObstacleDensity density) => density switch
    {
        ObstacleDensity.None => 0,
        ObstacleDensity.Sparse => 300,
        ObstacleDensity.Normal => 525,
        _ => 725,
    };

    /// <summary>Whether the generator keeps the open tile open: a free path, a town's clearing, a passage, a river or a pile's mouth.</summary>
    public static bool Kept(GeneratedMap map, MapPosition position)
    {
        ArgumentNullException.ThrowIfNull(map);
        return map.Paths.Contains(position) || map.Clearings.Contains(position) || map.PassageTiles.Contains(position) || map.Rivers.Contains(position)
            || map.Mouths.Contains(position);
    }

    /// <summary>
    /// The zone's tiles scenery may fill now, in the layout's order: open ground no object (scenery too), road or <see cref="Kept"/> tile takes.
    /// </summary>
    public static IReadOnlyList<MapPosition> Fillable(GeneratedMap map, int zone)
    {
        ArgumentNullException.ThrowIfNull(map);
        return [.. map.Layout.Tiles(zone).Select(t => new MapPosition(t.X, t.Y, t.Level)).Where(p => map.IsOpen(p) && !Kept(map, p))];
    }

    /// <summary>How many tiles the zone's density fills of <paramref name="fillable"/>: each tile its share by its terrain.</summary>
    public static int Target(GeneratedMap map, IEnumerable<MapPosition> fillable, ObstacleDensity density)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(fillable);
        var perMille = SharePerMille(density);
        return perMille == 0 ? 0 : (int)(fillable.Sum(t => (long)SceneryDensity.For(map.Map.GetTerrain(t)).Fill) * perMille / 100 / 1000);
    }

    public static void Fill(MapTemplate template, GeneratedMap map, ulong seed)
    {
        ArgumentNullException.ThrowIfNull(template);
        ArgumentNullException.ThrowIfNull(map);
        if (map.Layout.ZoneIds.Count != template.Zones.Count)
        {
            throw new ArgumentException("The map was not made from this template.", nameof(map));
        }

        var scenery = map.Content.Objects.OfKind(MapObjectKind.Scenery).OrderBy(d => d.Id, StringComparer.Ordinal).ToList();
        if (scenery.Count == 0)
        {
            return;
        }

        var streams = new SeedStreams(seed);
        var sources = new Dictionary<int, List<Scenery>>();
        for (var zone = 0; zone < template.Zones.Count; zone++)
        {
            var random = streams.For("fill", zone);
            // The scenery already there (the seals of the treasure's pockets, ADR-418) counts toward the share.
            var existing = map.Objects.OfType<Scenery>().SelectMany(s => s.OccupiedCells()).Select(c => c.Position)
                .Where(p => map.Layout.ZoneAt(p.X, p.Y, p.Level) == zone).Distinct().ToList();
            var target = Target(map, Fillable(map, zone).Concat(existing), template.Zones[zone].Obstacles);
            if (map.Layout.Symmetry != TemplateSymmetry.None && map.Layout.MirrorSteps(zone) > 0 && sources.TryGetValue(template.RollZone(zone), out var source))
            {
                Scatter(map, zone, target, existing.Count + Copy(map, zone, source, scenery, random), scenery, random);
                continue;
            }

            sources[zone] = Scatter(map, zone, target, existing.Count, scenery, random);
        }
    }

    /// <summary>Fills the zone's fillable ground with pieces drawn on random tiles until <paramref name="target"/> tiles are filled.</summary>
    private static List<Scenery> Scatter(GeneratedMap map, int zone, int target, int filled, List<MapObjectDefinition> scenery, GameRandom random)
    {
        var pieces = new List<Scenery>();
        if (filled >= target)
        {
            return pieces;
        }

        var tiles = Fillable(map, zone);
        var free = tiles.ToHashSet();
        foreach (var large in new[] { true, false })
        {
            var goal = large ? target / 2 : target;
            var order = tiles.ToList();
            for (var i = order.Count - 1; i > 0; i--)
            {
                var j = random.Next(i + 1);
                (order[i], order[j]) = (order[j], order[i]);
            }

            foreach (var tile in order)
            {
                if (filled >= goal)
                {
                    break;
                }

                if (!free.Contains(tile))
                {
                    continue;
                }

                var terrain = map.Map.GetTerrain(tile);
                var fitting = scenery.Where(d => (!large || d.Footprint.OccupiedCells.Count >= LargePiece) && d.Footprint.OccupiedCells.Count <= target - filled
                    && d.Terrains.Contains(terrain)
                    && SceneryPlacer.Cells(d, SceneryPlacer.Anchor(d, tile)).All(c => free.Contains(c) && d.Terrains.Contains(map.Map.GetTerrain(c)))).ToList();
                if (fitting.Count == 0 && large)
                {
                    continue;
                }

                var definition = fitting.Count == 0 ? map.Definition(SceneryPlacer.Fallback) : SceneryPlacer.Pick(fitting, terrain, random);
                var piece = map.Add((Scenery)MapObject.Create(map.NextId(), definition, SceneryPlacer.Anchor(definition, tile)));
                var cells = piece.OccupiedCells().Select(c => c.Position).ToList();
                free.ExceptWith(cells);
                filled += cells.Count;
                pieces.Add(piece);
            }
        }

        return pieces;
    }

    /// <summary>
    /// The image zone gets the source zone's pieces through the symmetry; what cannot lie there exactly is covered with what fits. Returns the
    /// tiles filled.
    /// </summary>
    private static int Copy(GeneratedMap map, int zone, List<Scenery> source, List<MapObjectDefinition> scenery, GameRandom random)
    {
        var filled = 0;
        var layout = map.Layout;
        var steps = layout.MirrorSteps(zone);
        var free = Fillable(map, zone).ToHashSet();
        var rest = new List<MapPosition>();
        foreach (var piece in source)
        {
            var cells = piece.OccupiedCells().Select(c => Image(layout, c.Position, steps)).ToList();
            if (cells.All(free.Contains) && cells.All(c => piece.Definition.Terrains.Contains(map.Map.GetTerrain(c))) && Lying(piece.Definition, cells) is var (orientation, topLeft))
            {
                map.Add(new Scenery(map.NextId(), piece.Definition, topLeft, orientation));
                filled += cells.Count;
            }
            else
            {
                rest.AddRange(cells.Where(free.Contains));
            }

            free.ExceptWith(cells);
        }

        SceneryPlacer.Cover(map, rest, scenery, random);
        return filled + rest.Distinct().Count();
    }

    private static MapPosition Image(ZoneLayout layout, MapPosition tile, int steps)
    {
        var (x, y) = (tile.X, tile.Y);
        for (var step = 0; step < steps; step++)
        {
            (x, y) = ZoneLayout.Image(layout.Symmetry, x, y, layout.Size);
        }

        return new MapPosition(x, y, tile.Level);
    }

    /// <summary>How the definition's piece lies so its cells are exactly <paramref name="cells"/>, and its top-left tile; null when no way does.</summary>
    internal static (Orientation Orientation, MapPosition TopLeft)? Lying(MapObjectDefinition definition, IReadOnlyList<MapPosition> cells)
    {
        var (left, top) = (cells.Min(c => c.X), cells.Min(c => c.Y));
        var wanted = cells.Select(c => (c.X - left, c.Y - top)).ToHashSet();
        foreach (var mirrored in new[] { false, true })
        {
            for (var turns = 0; turns < 4; turns++)
            {
                var orientation = new Orientation(turns, mirrored);
                var footprint = definition.Footprint.Oriented(orientation);
                var (dx, dy) = (footprint.OccupiedCells.Min(c => c.Dx), footprint.OccupiedCells.Min(c => c.Dy));
                if (footprint.OccupiedCells.Count == wanted.Count && footprint.OccupiedCells.All(c => wanted.Contains((c.Dx - dx, c.Dy - dy))))
                {
                    return (orientation, new MapPosition(left - dx, top - dy, cells[0].Level));
                }
            }
        }

        return null;
    }
}
