using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Presentation;

namespace EternalWars.Core.Generation;

/// <summary>
/// What stage 2 of the generator makes (ADR-064): the terrain of every tile with the walls between zones. Later stages keep working on
/// <see cref="Map"/> and use <see cref="Walls"/> to cut the passages of the connections.
/// </summary>
public sealed class GeneratedTerrain
{
    internal GeneratedTerrain(AdventureMap map, ZoneLayout layout, IReadOnlyDictionary<(int A, int B), IReadOnlyList<MapPosition>> walls, Geography geography)
    {
        Map = map;
        Layout = layout;
        Walls = walls;
        Geography = geography;
    }

    internal Geography Geography { get; }

    public AdventureMap Map { get; }

    public ZoneLayout Layout { get; }

    /// <summary>
    /// The wall tiles (<see cref="TerrainPainter.WallTerrain"/>) between two zones, by the pair's zone indices (lower first). A tile touching three zones is in
    /// three lists. Only pairs that touch appear.
    /// </summary>
    public IReadOnlyDictionary<(int A, int B), IReadOnlyList<MapPosition>> Walls { get; }
}

/// <summary>
/// Stage 2 of the generator (ADR-064): paints each zone with its terrain and raises a wall of impassable rock along every border between
/// zones. Deterministic from (layout, seed): the terrain of zone <c>i</c> draws from the <c>terrain</c> stream (index <c>i</c>). The
/// obstacles inside the zones come last, from <see cref="ObstacleFiller"/> (ADR-416).
/// <list type="bullet">
/// <item>A zone has one main terrain (from its allowed list, or the default pool of its level) and, when it may use another, a few
/// patches of it.</item>
/// <item>A tile with a tile of another zone among its eight neighbours is wall: borders are two tiles thick and nothing slips through
/// diagonally. The connections stage opens the passages in them.</item>
/// <item>Walkable pockets the walls cut off are filled in.</item>
/// </list>
/// </summary>
public static class TerrainPainter
{
    public const TerrainType WallTerrain = TerrainType.Rock;

    /// <summary>What a zone without a terrain list is painted with, by level.</summary>
    public static IReadOnlyList<TerrainType> DefaultPool(int level) => level == 0
        ? [TerrainType.Grass, TerrainType.Dirt, TerrainType.Rough, TerrainType.Highlands, TerrainType.ForestFloor, TerrainType.Sand, TerrainType.Snow, TerrainType.Swamp, TerrainType.Wasteland]
        : [TerrainType.Subterranean, TerrainType.RockyGround, TerrainType.Lava];

    /// <summary>The patch terrains of a zone that may use any terrain: the plain neighbours of its main one.</summary>
    private static IReadOnlyList<TerrainType> PatchPool(int level, TerrainType main) =>
        (level == 0 ? new[] { TerrainType.Dirt, TerrainType.Rough, TerrainType.Grass } : [TerrainType.RockyGround, TerrainType.Subterranean]).Where(t => t != main).ToList();

    private static readonly (int Dx, int Dy)[] Four = [(1, 0), (-1, 0), (0, 1), (0, -1)];

    /// <summary>The passable terrains native to a town type, in enum order, by <paramref name="terrains"/> (the built-in terrain rules when left out).</summary>
    public static IReadOnlyList<TerrainType> NativeTerrains(TownTypeId townType, TerrainCatalog? terrains = null)
    {
        terrains ??= TerrainCatalog.Default;
        return terrains.All.Where(d => d.NativeTowns.Contains(townType) && terrains.IsPassable(d.Terrain)).Select(d => d.Terrain).Order().ToList();
    }

    /// <summary>
    /// Paints the template. With <paramref name="startTowns"/> (player slot → town type, known when the game generates the map after the players
    /// picked, RMG-7), a start zone is painted with a mix of its town's native terrains (those in the zone's terrain list when it has any of them), by
    /// the terrain rules of <paramref name="content"/> (the built-in tables when left out).
    /// </summary>
    public static GeneratedTerrain Paint(MapTemplate template, ZoneLayout layout, ulong seed, IReadOnlyDictionary<int, string>? startTowns = null, ContentCatalogs? content = null)
    {
        var terrains = (content ?? ContentCatalogs.Default).Terrains;
        ArgumentNullException.ThrowIfNull(template);
        ArgumentNullException.ThrowIfNull(layout);
        if (layout.ZoneIds.Count != template.Zones.Count || layout.Levels != template.Levels)
        {
            throw new ArgumentException("The layout was not made from this template.", nameof(layout));
        }

        var size = layout.Size;
        var streams = new SeedStreams(seed);
        var map = new AdventureMap(size, size, layout.Levels) { Name = template.Name, Description = template.Description };
        var geography = new Geography(map, layout, streams);
        var walls = new Dictionary<(int, int), List<MapPosition>>();

        for (var level = 0; level < layout.Levels; level++)
        {
            // In the layout's order: reading order, or on a mirrored layout the images of the first zone's tiles (ADR-117).
            var tiles = Enumerable.Range(0, template.Zones.Count)
                .ToDictionary(z => z, z => layout.Tiles(z).Where(t => t.Level == level).Select(t => (t.Y * size) + t.X).ToList());

            var rock = new bool[size * size];
            foreach (var (zone, zoneTiles) in tiles.Where(t => t.Value.Count > 0))
            {
                PaintZone(map, geography, template.Zones[zone], zoneTiles, level, streams.For("terrain", template.RollZone(zone)), streams.For("atmosphere", template.RollZone(zone)), StartTown(template.Zones[zone], startTowns), terrains);
            }

            RaiseWalls(map, layout, level, rock, walls);
            foreach (var zoneTiles in tiles.Values.Where(t => t.Count > 0))
            {
                FillPockets(map, layout, zoneTiles, level, rock);
            }
        }

        return new GeneratedTerrain(map, layout, walls.ToDictionary(w => w.Key, w => (IReadOnlyList<MapPosition>)w.Value), geography);
    }

    private static string? StartTown(TemplateZone zone, IReadOnlyDictionary<int, string>? startTowns) =>
        zone.Type is ZoneType.PlayerStart or ZoneType.AiStart && zone.Owner is { } slot && startTowns is not null && startTowns.TryGetValue(slot, out var town) ? town : null;

    private static void PaintZone(AdventureMap map, Geography geography, TemplateZone zone, List<int> tiles, int level, GameRandom random, GameRandom weather, string? startTown, TerrainCatalog terrains)
    {
        var size = map.Width;
        var allowed = zone.Terrains is { Count: > 0 } list ? list : DefaultPool(level);
        var natives = startTown is null ? [] : NativeTerrains(startTown, terrains);
        if (natives.Count > 0)
        {
            allowed = natives.Intersect(allowed).ToList() is { Count: > 0 } both && zone.Terrains is { Count: > 0 } ? both : natives;
        }

        var main = allowed[random.Next(allowed.Count)];
        var settings = zone.Atmosphere;
        if (zone.RandomAtmosphere == true)
        {
            var choices = Atmospheres.Palette(main);
            settings = (settings ?? new ZoneAtmosphere()) with { Preset = choices[weather.Next(choices.Count)] };
        }

        foreach (var tile in tiles)
        {
            var at = new MapPosition(tile % size, tile / size, level);
            map.SetTerrain(at, main);
            if (settings is not null)
            {
                map.SetAtmosphere(at, settings);
            }
        }

        var patches = zone.Terrains is { Count: > 0 } || natives.Count > 0 ? allowed.Where(t => t != main).ToList() : [.. PatchPool(level, main)];
        if (patches.Count == 0 || tiles.Count < 40)
        {
            return;
        }

        var inZone = tiles.Select((t, i) => (t, i)).ToDictionary(p => p.t, p => p.i);
        var count = Math.Min(4, 1 + (tiles.Count / 1500));
        for (var i = 0; i < count; i++)
        {
            var share = 3 + random.Next(6); // percent of the zone
            var start = random.Next(tiles.Count);
            var ground = patches[random.Next(patches.Count)];
            var centre = Geography.Prefer(tiles, start, t => geography.At(new(t % size, t / size, level)).Suitability(ground));
            Grow(map, geography, inZone, centre, Math.Max(6, tiles.Count * share / 100 / count), level, ground);
        }
    }

    /// <summary>Grow a connected patch along contours. Distance keeps the patch compact and layout order breaks mirrored ties.</summary>
    private static void Grow(AdventureMap map, Geography geography, Dictionary<int, int> inZone, int start, int count, int level, TerrainType terrain)
    {
        var size = map.Width;
        var seen = new HashSet<int> { start };
        var frontier = new PriorityQueue<MapPosition, (int Cost, int Order)>();
        var origin = new MapPosition(start % size, start / size, level);
        frontier.Enqueue(origin, (0, 0));
        while (count-- > 0 && frontier.TryDequeue(out var current, out _))
        {
            map.SetTerrain(current, terrain);
            foreach (var (dx, dy) in Four)
            {
                var next = current.Offset(dx, dy);
                var index = next.Y * size + next.X;
                if (!map.Contains(next) || !inZone.TryGetValue(index, out var order) || !seen.Add(index)) continue;
                var x = next.X - origin.X;
                var y = next.Y - origin.Y;
                var cost = x * x + y * y - geography.At(next).Suitability(terrain);
                frontier.Enqueue(next, (cost, order));
            }
        }
    }

    /// <summary>A tile with another zone among its eight neighbours becomes wall; the walls are listed by the pairs of zones they stand between.</summary>
    private static void RaiseWalls(AdventureMap map, ZoneLayout layout, int level, bool[] rock, Dictionary<(int, int), List<MapPosition>> walls)
    {
        var size = layout.Size;
        for (var y = 0; y < size; y++)
        {
            for (var x = 0; x < size; x++)
            {
                var zone = layout.ZoneAt(x, y, level);
                var others = new SortedSet<int>();
                for (var dy = -1; dy <= 1; dy++)
                {
                    for (var dx = -1; dx <= 1; dx++)
                    {
                        if ((dx != 0 || dy != 0) && x + dx >= 0 && y + dy >= 0 && x + dx < size && y + dy < size
                            && layout.ZoneAt(x + dx, y + dy, level) is var other && other != zone)
                        {
                            others.Add(other);
                        }
                    }
                }

                if (others.Count == 0)
                {
                    continue;
                }

                var position = new MapPosition(x, y, level);
                map.SetTerrain(position, WallTerrain);
                rock[(y * size) + x] = true;
                foreach (var other in others)
                {
                    var key = zone < other ? (zone, other) : (other, zone);
                    if (!walls.TryGetValue(key, out var list))
                    {
                        walls[key] = list = [];
                    }

                    list.Add(position);
                }
            }
        }
    }

    /// <summary>Walls can cut a thin part of a zone off from the rest; what is not in the zone's biggest walkable piece becomes rock too.</summary>
    private static void FillPockets(AdventureMap map, ZoneLayout layout, List<int> tiles, int level, bool[] rock)
    {
        var pieces = WalkablePieces(layout.Size, tiles, rock);
        foreach (var piece in pieces.OrderByDescending(p => p.Count).Skip(1))
        {
            foreach (var tile in piece)
            {
                rock[tile] = true;
                map.SetTerrain(new MapPosition(tile % layout.Size, tile / layout.Size, level), WallTerrain);
            }
        }
    }

    private static List<List<int>> WalkablePieces(int size, List<int> tiles, bool[] rock)
    {
        var inZone = tiles.Where(t => !rock[t]).ToHashSet();
        var pieces = new List<List<int>>();
        foreach (var start in tiles.Where(inZone.Contains))
        {
            if (!inZone.Remove(start))
            {
                continue;
            }

            var piece = new List<int> { start };
            for (var head = 0; head < piece.Count; head++)
            {
                foreach (var (dx, dy) in Four)
                {
                    var (x, y) = ((piece[head] % size) + dx, (piece[head] / size) + dy);
                    if (x >= 0 && y >= 0 && x < size && y < size && inZone.Remove((y * size) + x))
                    {
                        piece.Add((y * size) + x);
                    }
                }
            }

            pieces.Add(piece);
        }

        return pieces;
    }
}
