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
/// fillable tile is drawn and <see cref="SceneryPlacer.Pick(List{MapObjectDefinition}, TerrainType, GameRandom, Func{string, int})"/> chooses among the pieces
/// whose every cell fits there and suits its terrain; the last pass falls back to <see cref="SceneryPlacer.Fallback"/>. Streams: <c>fill</c>
/// per zone.</item>
/// <item><b>Mirrored zones</b> (ADR-117): the first zone of a mirror cycle is filled, its images get its pieces through the symmetry, the
/// same scenery turned to lie as the image of the original. The image's paths, objects, rivers and terrain are alike but not exact images,
/// so where a piece's image is not all fillable there, the same piece lies as near it as it fits (any way round, moved up to
/// <see cref="RefitReach"/> tiles, on at least half its image) and only the image cells it leaves are covered with what fits; a zone's
/// landmarks so stand in each of its images (ADR-425). Large pieces that lie nowhere in the image are laid as large pieces by the image's
/// own fill, which then fills what the image still lacks of its share as above. On other ground a piece gives way to one of its own kind first;
/// the copy, its cover and the top-up are one fill, so a hamlet or a giant skeleton stands in no more often than a fill lays them (ADR-560).</item>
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
        return map.IsKept(position);
    }

    /// <summary>
    /// The zone's tiles scenery may fill now, in the layout's order: open ground no object (scenery too), road or <see cref="Kept"/> tile takes.
    /// </summary>
    public static IReadOnlyList<MapPosition> Fillable(GeneratedMap map, int zone)
    {
        ArgumentNullException.ThrowIfNull(map);
        return [.. map.Layout.Tiles(zone).Select(t => new MapPosition(t.X, t.Y, t.Level)).Where(p => IsFillable(map, p))];
    }

    /// <summary>Whether scenery may fill the tile now (<see cref="Fillable"/>): open ground that is not <see cref="Kept"/>.</summary>
    internal static bool IsFillable(GeneratedMap map, MapPosition position) => map.IsFillable(position);

    /// <summary>How many tiles the zone's density fills of <paramref name="fillable"/>: each tile its share by its terrain.</summary>
    public static int Target(GeneratedMap map, IEnumerable<MapPosition> fillable, ObstacleDensity density)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(fillable);
        var weight = 0L;
        foreach (var tile in fillable)
        {
            weight += SceneryDensity.FillOf(map.Map.GetTerrain(tile));
        }

        return TargetOf(weight, density);
    }

    /// <summary><see cref="Target(GeneratedMap, IEnumerable{MapPosition}, ObstacleDensity)"/> of ground whose tiles' <see cref="SceneryDensity.Fill"/> sum to <paramref name="weight"/>.</summary>
    internal static int TargetOf(long weight, ObstacleDensity density) => (int)(weight * SharePerMille(density) / 100 / 1000);

    public static void Fill(MapTemplate template, GeneratedMap map, ulong seed)
    {
        ArgumentNullException.ThrowIfNull(template);
        ArgumentNullException.ThrowIfNull(map);
        if (map.Layout.ZoneIds.Count != template.Zones.Count)
        {
            throw new ArgumentException("The map was not made from this template.", nameof(map));
        }

        var scenery = new SceneryPieces(map.Map, map.Content.Objects, seed);
        if (scenery.Definitions.Count == 0)
        {
            return;
        }

        foreach (var seal in map.Objects.OfType<Scenery>()) scenery.Variety.Keep(seal.Definition, seal.Position);

        var streams = new SeedStreams(seed);
        var sources = new Dictionary<int, List<Scenery>>();
        var taken = new SceneryCells(map);
        var districts = new SettlementGroups(map, streams);
        for (var zone = 0; zone < template.Zones.Count; zone++)
        {
            var random = streams.For("fill", zone);
            // The scenery already there (the seals of the treasure's pockets, ADR-418) counts toward the share.
            taken.Update();
            var existing = taken.In(zone);
            var density = template.Zones[zone].Obstacles;
            var target = Target(map, Fillable(map, zone).Concat(existing), density);
            if (map.Layout.Symmetry != TemplateSymmetry.None && map.Layout.MirrorSteps(zone) > 0 && sources.TryGetValue(template.RollZone(zone), out var source))
            {
                // One neighbourhood for the copy and the image's own fill, so the image lays no more landmarks than a fill does (ADR-560).
                var near = new SceneryNeighbourhood();
                var (copied, lostLarge) = Copy(map, zone, source, scenery, random, near);
                var filled = existing.Count + copied;
                taken.Update();
                Scatter(map, zone, target, filled, scenery, random, density, taken.Flooded(zone), largeGoal: filled + lostLarge, near);
                continue;
            }

            sources[zone] = Scatter(map, zone, target, existing.Count, scenery, random, density, taken.Flooded(zone), largeGoal: target / 2, groups: districts);
        }

        RuralScenery.Arrange(map);
    }

    /// <summary>
    /// The tiles the map's scenery takes, each once, by zone: brought up to date with the objects added since the last call, so the whole
    /// list of objects is read once a fill rather than once a zone (ADR-537). Only the set counts (its size, its tiles' weights).
    /// </summary>
    private sealed class SceneryCells(GeneratedMap map)
    {
        private readonly bool[] _taken = new bool[map.TileCount];
        private readonly Dictionary<int, List<MapPosition>> _byZone = [];
        private readonly Dictionary<int, int> _flooded = [];
        private int _seen;

        public int Flooded(int zone) => _flooded.GetValueOrDefault(zone);

        public IReadOnlyList<MapPosition> In(int zone) => _byZone.TryGetValue(zone, out var tiles) ? tiles : [];

        public void Update()
        {
            for (; _seen < map.Objects.Count; _seen++)
            {
                if (map.Objects[_seen] is not Scenery scenery)
                {
                    continue;
                }

                var floods = WaterBodies.IsWater(scenery.Definition)
                    && !scenery.OccupiedCells().Any(c => map.Map.GetTerrain(c.Position) == TerrainType.Snow);
                foreach (var (position, _) in scenery.OccupiedCells())
                {
                    // Scenery stands only on free ground, so on the map.
                    var tile = map.TileIndex(position);
                    if (!_taken[tile])
                    {
                        _taken[tile] = true;
                        var of = map.Layout.ZoneAt(position.X, position.Y, position.Level);
                        if (!_byZone.TryGetValue(of, out var list))
                        {
                            _byZone[of] = list = [];
                        }

                        list.Add(position);
                        if (floods)
                        {
                            _flooded[of] = Flooded(of) + 1;
                        }
                    }
                }
            }
        }
    }

    /// <summary>
    /// Fills shuffled sites in landscape priority order until <paramref name="target"/> tiles are filled: large pieces until
    /// <paramref name="largeGoal"/> tiles are (half the share; in a mirror image, as many more as the copy lost of its large pieces), then any.
    /// </summary>
    private static List<Scenery> Scatter(GeneratedMap map, int zone, int target, int filled, SceneryPieces scenery, GameRandom random,
        ObstacleDensity density, int flooded, int largeGoal,
        SceneryNeighbourhood? near = null, SettlementGroups? groups = null)
    {
        var pieces = new List<Scenery>();
        if (filled >= target)
        {
            return pieces;
        }

        var tiles = Fillable(map, zone);
        // Flooding removes the same cells from scenery and fillable land. Keep
        // (target - water) / (land - water) at or above the zone's minimum (ADR-580).
        var minimum = (int)(DensityTarget.Scenery(density)?.Min ?? 0);
        var waterBudget = ((100 * target) - (minimum * (tiles.Count + filled))) / (100 - minimum) - flooded;
        // Leave room for non-native passage tiles as well as native terrain in a player's start.
        if (map.Towns.Any(t => t.Zone == zone && t.Slot.HasValue))
        {
            waterBudget = Math.Min(waterBudget, (tiles.Count + filled) / 40 - flooded);
        }
        var free = tiles.ToHashSet();
        var fitting = new List<SceneryPieces.Piece>();
        Func<MapPosition, bool> open = free.Contains;
        Func<MapPosition, TerrainType> terrainAt = map.Map.GetTerrain;
        near ??= new SceneryNeighbourhood(); // like grows by like (ADR-555)
        if (groups is not null)
        {
            filled += groups.Place(zone, (target - filled) / 8, scenery, near, pieces, free);
            // Only small accents need compensation in the large-piece pass.
            foreach (var accent in pieces)
            {
                scenery.Variety.Keep(accent.Definition, accent.Position);
                var count = accent.Footprint.OccupiedCells.Count;
                if (count < LargePiece) largeGoal += count;
            }
        }

        var anchor = default(MapPosition);
        int Affinity(string kind) => near.Affinity(kind) * map.Landscape.Weight(anchor, kind);
        Func<string, int> affinity = Affinity;
        foreach (var large in new[] { true, false })
        {
            var goal = large ? Math.Min(target, largeGoal) : target;
            var order = tiles.ToList();
            for (var i = order.Count - 1; i > 0; i--)
            {
                var j = random.Next(i + 1);
                (order[i], order[j]) = (order[j], order[i]);
            }

            foreach (var tile in order.OrderBy(t => map.Landscape.Priority(t, large)))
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
                fitting.Clear();
                foreach (var candidate in scenery.On(terrain, large))
                {
                    if (candidate.Kind is "pond" or "lake" && terrain != TerrainType.Snow && candidate.Count > waterBudget)
                    {
                        continue;
                    }

                    if (candidate.Count <= target - filled && near.Allows(candidate.Kind) && candidate.Fits(tile, open, terrainAt))
                    {
                        fitting.Add(candidate);
                    }
                }

                if (fitting.Count == 0 && large)
                {
                    continue;
                }

                anchor = tile;
                near.Look(tile);
                var chosen = fitting.Count == 0 ? scenery.Of(map.Definition(SceneryPlacer.Fallback)) : SceneryPlacer.Pick(fitting, terrain, random, affinity);
                // Keep the original in the mirror plan. A different terrain list must never change a refit.
                var piece = new Scenery(map.NextId(), chosen.Definition, chosen.TopLeft(tile));
                var visible = scenery.Variety.Choose(chosen.Definition, piece.Position);
                map.Add(visible == chosen.Definition ? piece : new Scenery(piece.Id, visible, piece.Position));
                var cells = piece.OccupiedCells().Select(c => c.Position).ToList();
                near.Add(chosen.Kind, cells);
                free.ExceptWith(cells);
                filled += cells.Count;
                if (chosen.Kind is "pond" or "lake" && terrain != TerrainType.Snow)
                {
                    waterBudget -= cells.Count;
                }

                pieces.Add(piece);
            }
        }

        return pieces;
    }

    /// <summary>How far a piece whose image does not fit may move to lie on fillable ground, in tiles (ADR-425).</summary>
    public const int RefitReach = 4;

    /// <summary>
    /// The image zone gets the source zone's pieces through the symmetry; a piece that cannot lie there exactly lies as near as it fits
    /// (<see cref="Refit"/>, the image cells it leaves open), and a piece that lies nowhere near has its image covered with what fits. Returns
    /// the tiles filled, and the tiles of large pieces
    /// that lie nowhere in the image (for <see cref="Scatter"/> to lay large pieces of its own on).
    /// </summary>
    private static (int Filled, int LostLarge) Copy(GeneratedMap map, int zone, List<Scenery> source, SceneryPieces pieces, GameRandom random,
        SceneryNeighbourhood near)
    {
        var filled = 0;
        var lostLarge = 0;
        var shapes = new Shapes();
        var layout = map.Layout;
        var steps = layout.MirrorSteps(zone);
        var free = Fillable(map, zone).ToHashSet();
        var rest = new List<MapPosition>();
        // The landmarks of the first zone still to come: a stand-in of their kind leaves room for them, so the copy keeps to the cap (ADR-560).
        var ahead = source.Select(p => pieces.Of(p.Definition).Kind).Where(k => SceneryPlacer.MostOf(k) != int.MaxValue)
            .GroupBy(k => k).ToDictionary(g => g.Key, g => g.Count());
        foreach (var piece in source)
        {
            var own = pieces.Of(piece.Definition).Kind;
            if (ahead.TryGetValue(own, out var left))
            {
                ahead[own] = left - 1;
            }

            var cells = piece.OccupiedCells().Select(c => Image(layout, c.Position, steps)).ToList();
            if (cells.All(free.Contains) && Standing(map, piece.Definition, cells, Substitutes(piece.Definition, pieces, near, ahead)) is var (definition, orientation, topLeft))
            {
                map.Add(new Scenery(map.NextId(), pieces.Variety.Image(piece, definition, topLeft, cells), topLeft, orientation));
                near.Add(SceneryPlacer.KindOf(definition), cells);
                filled += cells.Count;
            }
            else if (Refit(map, [piece.Definition, .. cells.Count >= LargePiece ? Substitutes(piece.Definition, pieces, near, ahead).Where(d => d.Footprint.OccupiedCells.Count >= LargePiece) : []],
                cells, free, shapes) is var (refitted, turned, topLeftNear, placed))
            {
                // The image cells it leaves stay open ground: the zone's own fill tops up its share.
                map.Add(new Scenery(map.NextId(), pieces.Variety.Image(piece, refitted, topLeftNear, placed), topLeftNear, turned));
                near.Add(SceneryPlacer.KindOf(refitted), placed);
                filled += placed.Count;
                free.ExceptWith(placed);
                continue;
            }
            else
            {
                rest.AddRange(cells.Where(free.Contains));
                lostLarge += cells.Count >= LargePiece ? cells.Count : 0;
            }

            free.ExceptWith(cells);
        }

        SceneryPlacer.Cover(map, rest, pieces, random, near);
        return (filled + rest.Distinct().Count(), lostLarge);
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

    /// <summary>
    /// What may stand in for <paramref name="piece"/> in an image whose ground it does not suit: the pieces of its own kind first, then the others
    /// whose kind the image may still lay with room left for the first zone's pieces of that kind still <paramref name="ahead"/>
    /// (<see cref="SceneryNeighbourhood.Allows(string, int)"/>), so the pieces of a landmark kind (giant skeletons, hamlets, farmyards) lie in the image no
    /// more often than a fill lays them (ADR-560). Lazy: a piece that stands as itself reads none of it.
    /// </summary>
    private static IEnumerable<MapObjectDefinition> Substitutes(MapObjectDefinition piece, SceneryPieces pieces, SceneryNeighbourhood near,
        Dictionary<string, int> ahead)
    {
        var kind = pieces.Of(piece).Kind;
        var others = pieces.Definitions.Where(d => d != piece);
        return others.Where(d => pieces.Of(d).Kind == kind)
            .Concat(others.Where(d => pieces.Of(d).Kind is var other && other != kind && near.Allows(other, ahead.GetValueOrDefault(other))));
    }

    /// <summary>
    /// What lies exactly on <paramref name="cells"/> in an image: the piece itself, else the first of <paramref name="substitutes"/> of the same
    /// shape made for the image's ground (a start zone's terrain is its town's); null when none does.
    /// </summary>
    private static (MapObjectDefinition Definition, Orientation Orientation, MapPosition TopLeft)? Standing(
        GeneratedMap map, MapObjectDefinition piece, IReadOnlyList<MapPosition> cells, IEnumerable<MapObjectDefinition> substitutes)
    {
        foreach (var definition in substitutes.Prepend(piece))
        {
            if (definition.Footprint.OccupiedCells.Count == cells.Count && cells.All(c => definition.Terrains.Contains(map.Map.GetTerrain(c)))
                && Lying(definition, cells) is var (orientation, topLeft))
            {
                return (definition, orientation, topLeft);
            }
        }

        return null;
    }

    /// <summary>
    /// One of <paramref name="definitions"/> (the piece itself first, then for a large piece the other large ones) lying near
    /// <paramref name="image"/> on <paramref name="free"/> ground of its terrains, any way round and moved up to <see cref="RefitReach"/> tiles,
    /// on as many of the image's cells as can be and at least a third (the first such way in a fixed order); null when none does.
    /// <paramref name="shapes"/> keeps each piece's cells for each way round, worked out once a fill.
    /// </summary>
    private static (MapObjectDefinition Definition, Orientation Orientation, MapPosition TopLeft, List<MapPosition> Cells)? Refit(
        GeneratedMap map, IReadOnlyList<MapObjectDefinition> definitions, IReadOnlyList<MapPosition> image, HashSet<MapPosition> free, Shapes shapes)
    {
        // The image's cells as a grid from its corner (all on one level): how many of them a way of lying covers is counted for every way.
        var (left, top, level) = (image.Min(c => c.X), image.Min(c => c.Y), image[0].Level);
        var (width, height) = (image.Max(c => c.X) - left + 1, image.Max(c => c.Y) - top + 1);
        var wanted = new bool[width * height];
        foreach (var cell in image)
        {
            wanted[((cell.Y - top) * width) + cell.X - left] = true;
        }

        (MapObjectDefinition, Orientation, MapPosition)? best = null;
        var most = ((image.Count + 2) / 3) - 1;
        var (first, last) = (map.Map.GetTerrain(image[0]), map.Map.GetTerrain(image[^1]));
        foreach (var definition in definitions.Where(d => d.Terrains.Contains(first) || d.Terrains.Contains(last)))
        {
            foreach (var (orientation, cells) in shapes.Of(definition))
            {
                // A way of lying covers at most its own cells and at most the image's: past that bound none can win (ADR-537).
                if (cells.Length <= most || image.Count <= most)
                {
                    continue;
                }

                for (var oy = -RefitReach; oy <= RefitReach && most < image.Count; oy++)
                {
                    for (var ox = -RefitReach; ox <= RefitReach && most < image.Count; ox++)
                    {
                        var on = 0;
                        foreach (var (dx, dy) in cells)
                        {
                            var (cx, cy) = (ox + dx, oy + dy);
                            on += (uint)cx < (uint)width && (uint)cy < (uint)height && wanted[(cy * width) + cx] ? 1 : 0;
                        }

                        var (x, y) = (left + ox, top + oy);
                        if (on > most && Lies(map, definition, cells, x, y, level, free))
                        {
                            (best, most) = ((definition, orientation, new MapPosition(x, y, level)), on);
                        }
                    }
                }
            }
        }

        if (best is not var (found, turned, corner))
        {
            return null;
        }

        // The cells are kept from the corner of the piece's cells; the piece's top-left tile is where its footprint starts.
        var footprint = found.Footprint.Oriented(turned);
        var (mx, my) = (footprint.OccupiedCells.Min(c => c.Dx), footprint.OccupiedCells.Min(c => c.Dy));
        var placed = footprint.OccupiedCells.Select(c => new MapPosition(corner.X + c.Dx - mx, corner.Y + c.Dy - my, level)).ToList();
        return (found, turned, new MapPosition(corner.X - mx, corner.Y - my, level), placed);
    }

    /// <summary>Whether every cell of a piece lying from corner <paramref name="x"/>, <paramref name="y"/> is free ground of the piece's terrains.</summary>
    private static bool Lies(GeneratedMap map, MapObjectDefinition definition, (int Dx, int Dy)[] cells, int x, int y, int level, HashSet<MapPosition> free)
    {
        foreach (var (dx, dy) in cells)
        {
            var at = new MapPosition(x + dx, y + dy, level);
            if (!free.Contains(at) || !definition.Terrains.Contains(map.Map.GetTerrain(at)))
            {
                return false;
            }
        }

        return true;
    }

    private static readonly bool[] Reflections = [false, true];

    /// <summary>Each scenery piece's cells for each of the eight ways it can lie, from the corner of its cells; worked out when first asked.</summary>
    private sealed class Shapes
    {
        private readonly Dictionary<MapObjectDefinition, (Orientation Orientation, (int Dx, int Dy)[] Cells)[]> _known = [];

        public (Orientation Orientation, (int Dx, int Dy)[] Cells)[] Of(MapObjectDefinition definition)
        {
            if (!_known.TryGetValue(definition, out var shapes))
            {
                shapes = [.. Reflections.SelectMany(mirrored => Enumerable.Range(0, 4).Select(turns =>
                {
                    var orientation = new Orientation(turns, mirrored);
                    var footprint = definition.Footprint.Oriented(orientation);
                    var (mx, my) = (footprint.OccupiedCells.Min(c => c.Dx), footprint.OccupiedCells.Min(c => c.Dy));
                    return (orientation, footprint.OccupiedCells.Select(c => (c.Dx - mx, c.Dy - my)).ToArray());
                }))];
                _known[definition] = shapes;
            }

            return shapes;
        }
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
