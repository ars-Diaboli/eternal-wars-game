using EternalWars.Core.Domain.Analysis;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;

namespace EternalWars.Core.Generation;

/// <summary>
/// How full one zone of a map is (<see cref="MapDensity"/>).
/// </summary>
/// <param name="Zone">The zone's name (a template zone's id on a generated map; "map" for <see cref="MapDensity.Total"/>).</param>
/// <param name="Tiles">The zone's tiles, its walls between zones too.</param>
/// <param name="Fillable">
/// The tiles scenery may stand on: open ground (passable terrain) that no other object, visit tile or guard takes and no road crosses; on a
/// generated map also off the free paths, the towns' clearings, the passages and the rivers (<see cref="ObstacleFiller.Fillable"/>). The
/// scenery standing there counts as fillable.
/// </param>
/// <param name="SceneryTiles">The fillable tiles under scenery.</param>
/// <param name="SceneryPieces">The scenery pieces of the zone.</param>
/// <param name="Objects">The objects of the zone other than scenery, guards and obelisks: towns, mines, treasure, sites, gates.</param>
/// <param name="Obelisks">The obelisks of the zone.</param>
/// <param name="Guards">The monster guards of the zone (a mine's own guard is no object, so it does not count).</param>
/// <param name="Walkable">The zone's open tiles that reach one of the counted objects by walking.</param>
/// <param name="Walked">
/// The walks in tiles from those tiles to the nearest counted object's visit tile, added up (anywhere on the map; a straight step 1, a
/// diagonal one 1.5, around blocked cells, through guards).
/// </param>
public sealed record ZoneDensity(
    string Zone,
    int Tiles,
    int Fillable,
    int SceneryTiles,
    int SceneryPieces,
    int Objects,
    int Obelisks,
    int Guards,
    int Walkable,
    double Walked)
{
    /// <summary>The mean walk from an open tile to the nearest counted object; null when no tile reaches one.</summary>
    public double? MeanWalk => Walkable == 0 ? null : Walked / Walkable;

    /// <summary>The fillable tiles in percent of the zone's tiles.</summary>
    public double FillableShare => Percent(Fillable, Tiles);

    /// <summary>The fillable tiles under scenery, in percent of the fillable tiles: what the obstacle density sets (the density plan's target).</summary>
    public double SceneryShare => Percent(SceneryTiles, Fillable);

    /// <summary>The counted objects per 100 tiles of the zone.</summary>
    public double ObjectsPer100 => Percent(Objects, Tiles);

    /// <summary>The guards per 100 tiles of the zone.</summary>
    public double GuardsPer100 => Percent(Guards, Tiles);

    private static double Percent(int part, int whole) => whole == 0 ? 0 : part * 100.0 / whole;
}

/// <summary>
/// A <see cref="ZoneDensity"/> number over many maps (<see cref="MapDensity.Spread"/>): per zone, the smallest, the mean and the largest.
/// <see cref="MeanWalk"/> is over the <see cref="WalkMaps"/> maps where a tile of the zone reached an object.
/// </summary>
public sealed record ZoneDensitySpread(
    string Zone,
    int Maps,
    Spread Tiles,
    Spread FillableShare,
    Spread SceneryShare,
    Spread SceneryPieces,
    Spread Objects,
    Spread ObjectsPer100,
    Spread Obelisks,
    Spread Guards,
    Spread GuardsPer100,
    Spread MeanWalk,
    int WalkMaps);

/// <summary>
/// The density measures of a map, per zone: how much of the ground scenery could fill and fills, how many objects and guards stand there per
/// 100 tiles, and how far an open tile is from the nearest object. They show how full a generated map is against the density target; the
/// template editor's batch (ADR-274) and <c>sim density</c> report them. Measured on a generated map with its layout, or on any map with
/// the zones given (<see cref="ZoneMap"/>). An object belongs to the zone of its visit tile (an object without one, scenery: of its first cell).
/// On any map a road tile is never fillable; a generated map also keeps its free paths, towns' clearings, passages and rivers open, as the
/// obstacle filler does, so its <see cref="ZoneDensity.SceneryShare"/> is the share the filler aimed at.
/// </summary>
public static class MapDensity
{
    /// <summary>The zone name of <see cref="Total"/>.</summary>
    public const string MapName = "map";

    private const int Unreached = int.MaxValue;

    private static readonly (int Dx, int Dy, int Cost)[] Steps =
        [(1, 0, 2), (-1, 0, 2), (0, 1, 2), (0, -1, 2), (1, 1, 3), (1, -1, 3), (-1, 1, 3), (-1, -1, 3)];

    /// <summary>The zones of a generated map, in template order.</summary>
    public static IReadOnlyList<ZoneDensity> Measure(GeneratedMap map)
    {
        ArgumentNullException.ThrowIfNull(map);
        var layout = map.Layout;
        return Measure(map.Map, map.Objects, map.Terrains, layout.ZoneIds, p => layout.ZoneAt(p.X, p.Y, p.Level), p => ObstacleFiller.Kept(map, p));
    }

    /// <summary>The zones of <paramref name="zones"/> on <paramref name="state"/>'s map, in their order.</summary>
    public static IReadOnlyList<ZoneDensity> Measure(GameState state, ZoneMap zones)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(zones);
        return Measure(state.Map, state.Objects, state.Terrains, zones.Names, zones.ZoneAt);
    }

    /// <summary>
    /// The zones named <paramref name="names"/> (a tile's zone is an index into them, null: none) on <paramref name="map"/> with
    /// <paramref name="objects"/>, open ground judged by <paramref name="terrains"/>; <paramref name="kept"/> says which open tiles besides the
    /// roads are never fillable (none when left out).
    /// </summary>
    public static IReadOnlyList<ZoneDensity> Measure(
        AdventureMap map, IReadOnlyList<MapObject> objects, TerrainCatalog terrains, IReadOnlyList<string> names, Func<MapPosition, int?> zoneAt,
        Func<MapPosition, bool>? kept = null)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(objects);
        ArgumentNullException.ThrowIfNull(terrains);
        ArgumentNullException.ThrowIfNull(names);
        ArgumentNullException.ThrowIfNull(zoneAt);
        var grid = new Grid(map);
        var zone = new int[grid.Length];
        var ground = new bool[grid.Length];
        var taken = new bool[grid.Length];   // under an object other than scenery, a road or kept open
        var scenery = new bool[grid.Length];
        var blocked = new bool[grid.Length]; // what walking goes around
        for (var i = 0; i < grid.Length; i++)
        {
            var tile = grid.Position(i);
            zone[i] = zoneAt(tile) is { } z && z >= 0 && z < names.Count ? z : -1;
            ground[i] = terrains.IsPassable(map.GetTerrain(tile));
            blocked[i] = !ground[i];
            taken[i] = map.GetRoad(tile) != RoadType.None || (kept is not null && kept(tile));
        }

        var counts = names.Select(_ => new Counts()).ToArray();
        var targets = new List<int>();
        foreach (var mapObject in objects)
        {
            var isScenery = mapObject.Kind == MapObjectKind.Scenery;
            foreach (var (position, cell) in mapObject.OccupiedCells().Where(c => map.Contains(c.Position)))
            {
                var i = grid.Index(position);
                (isScenery ? scenery : taken)[i] = true;
                blocked[i] |= cell == FootprintCell.Blocked || (cell == FootprintCell.Adjacent && !mapObject.Definition.IsRemovable);
            }

            var anchor = mapObject.Footprint.HasVisit ? mapObject.VisitPosition : mapObject.OccupiedCells().Select(c => c.Position).DefaultIfEmpty(mapObject.Position).First();
            var at = map.Contains(anchor) ? zone[grid.Index(anchor)] : -1;
            if (at < 0)
            {
                continue;
            }

            var count = counts[at];
            switch (mapObject.Kind)
            {
                case MapObjectKind.Scenery:
                    count.SceneryPieces++;
                    break;
                case MapObjectKind.Monster:
                    count.Guards++;
                    break;
                case MapObjectKind.Obelisk:
                    count.Obelisks++;
                    break;
                default:
                    count.Objects++;
                    if (mapObject.Footprint.HasVisit)
                    {
                        targets.Add(grid.Index(mapObject.VisitPosition));
                    }

                    break;
            }
        }

        var walk = Walk(grid, blocked, targets);
        for (var i = 0; i < grid.Length; i++)
        {
            if (zone[i] < 0)
            {
                continue;
            }

            var count = counts[zone[i]];
            count.Tiles++;
            if (ground[i] && !taken[i])
            {
                count.Fillable++;
                count.SceneryTiles += scenery[i] ? 1 : 0;
            }

            if (!blocked[i] && walk[i] != Unreached)
            {
                count.Walkable++;
                count.WalkCost += walk[i];
            }
        }

        return [.. names.Select((name, z) => counts[z].Density(name))];
    }

    /// <summary>The whole map as one zone: the zones' counts added up, the mean walk over all their walkable tiles.</summary>
    public static ZoneDensity Total(IReadOnlyCollection<ZoneDensity> zones)
    {
        ArgumentNullException.ThrowIfNull(zones);
        return new ZoneDensity(
            MapName, zones.Sum(z => z.Tiles), zones.Sum(z => z.Fillable), zones.Sum(z => z.SceneryTiles), zones.Sum(z => z.SceneryPieces),
            zones.Sum(z => z.Objects), zones.Sum(z => z.Obelisks), zones.Sum(z => z.Guards), zones.Sum(z => z.Walkable), zones.Sum(z => z.Walked));
    }

    /// <summary>
    /// Each zone's numbers over <paramref name="maps"/> (one list of zones per map, as <see cref="Measure(GeneratedMap)"/> gives them), zones
    /// in the order first met.
    /// </summary>
    public static IReadOnlyList<ZoneDensitySpread> Spread(IEnumerable<IReadOnlyList<ZoneDensity>> maps)
    {
        ArgumentNullException.ThrowIfNull(maps);
        return [.. maps.SelectMany(m => m).GroupBy(z => z.Zone).Select(g =>
        {
            Spread Of(Func<ZoneDensity, double> value) => Generation.Spread.Of(g.Select(value));
            return new ZoneDensitySpread(
                g.Key, g.Count(), Of(z => z.Tiles), Of(z => z.FillableShare), Of(z => z.SceneryShare), Of(z => z.SceneryPieces), Of(z => z.Objects),
                Of(z => z.ObjectsPer100), Of(z => z.Obelisks), Of(z => z.Guards), Of(z => z.GuardsPer100),
                Generation.Spread.Of(g.Where(z => z.MeanWalk is not null).Select(z => z.MeanWalk!.Value)), g.Count(z => z.MeanWalk is not null));
        })];
    }

    /// <summary>
    /// <see cref="Spread"/> of the zones, then the whole map's (<see cref="Total"/>) last, spread on its own so a zone that happens to be
    /// called <see cref="MapName"/> stays apart.
    /// </summary>
    public static IReadOnlyList<ZoneDensitySpread> SpreadAndTotal(IReadOnlyCollection<IReadOnlyList<ZoneDensity>> maps)
    {
        ArgumentNullException.ThrowIfNull(maps);
        return [.. Spread(maps), .. maps.Count == 0 ? [] : Spread(maps.Select(m => (IReadOnlyList<ZoneDensity>)[Total(m)]))];
    }

    /// <summary>The walking cost (2 a straight step, 3 a diagonal one) from every tile to the nearest target; <see cref="Unreached"/> where none is.</summary>
    private static int[] Walk(Grid grid, bool[] blocked, List<int> targets)
    {
        var cost = new int[grid.Length];
        Array.Fill(cost, Unreached);
        var open = new PriorityQueue<int, int>();
        foreach (var target in targets.Where(t => cost[t] != 0))
        {
            cost[target] = 0;
            open.Enqueue(target, 0);
        }

        while (open.TryDequeue(out var current, out var at))
        {
            if (at > cost[current])
            {
                continue;
            }

            var p = grid.Position(current);
            foreach (var (dx, dy, step) in Steps)
            {
                var next = p.Offset(dx, dy);
                if (!grid.Contains(next) || grid.Index(next) is var n && (blocked[n] || at + step >= cost[n]))
                {
                    continue;
                }

                cost[n] = at + step;
                open.Enqueue(n, at + step);
            }
        }

        return cost;
    }

    private sealed class Counts
    {
        public int Tiles;
        public int Fillable;
        public int SceneryTiles;
        public int SceneryPieces;
        public int Objects;
        public int Obelisks;
        public int Guards;
        public int Walkable;
        public long WalkCost;

        public ZoneDensity Density(string name) => new(
            name, Tiles, Fillable, SceneryTiles, SceneryPieces, Objects, Obelisks, Guards, Walkable, WalkCost / 2.0);
    }

    /// <summary>The map's tiles as indices, level by level, row by row.</summary>
    private sealed class Grid(AdventureMap map)
    {
        public int Length { get; } = map.Width * map.Height * map.Levels;

        public bool Contains(MapPosition p) => map.Contains(p);

        public int Index(MapPosition p) => (((p.Level * map.Height) + p.Y) * map.Width) + p.X;

        public MapPosition Position(int index) => new(index % map.Width, index / map.Width % map.Height, index / (map.Width * map.Height));
    }
}
