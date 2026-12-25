using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;

namespace EternalWars.Tools.Maps;

/// <summary>What a kind of country holds: whose beasts roam it, which sites and dwellings stand in it, and what grows there more or less than usual.</summary>
internal sealed record Kit(string[] Beasts, string[] Sites, string[] Dwellings, params (string Kind, double Weight)[] Dress);

/// <summary>
/// A part of the map with a name of its own. <paramref name="Danger"/> runs from 0 (a start) to 4 (the best guarded land); <paramref name="Finds"/> are
/// the things to visit or pick up per 100 walkable tiles; <paramref name="Scenery"/> is the share of the free ground that is filled in.
/// </summary>
internal sealed record Region(string Name, int X, int Y, int Level, Kit Kit, int Danger, ResourceType[] Mines, double Scenery, double Finds, double Size)
{
    /// <summary>The player that begins here; null for the land between.</summary>
    public int? Player { get; init; }

    public AtmospherePreset? Mood { get; init; }

    /// <summary>The way from the outside is guarded by this much (0 = open); by its danger when null.</summary>
    public int? Gate { get; init; }
}

/// <summary>The regions: which tile belongs to which, and where their roads cross from one into the next.</summary>
internal sealed partial class Composer
{
    private readonly List<Region> _regions = [];

    /// <summary>The tiles that are always filled in: the wild borders between regions and the walls of a cache.</summary>
    private readonly HashSet<MapPosition> _thick = [];

    private int[][,] _region = [];

    /// <summary>A region around the tile; every tile belongs to the region it is nearest to on foot, a larger <paramref name="size"/> reaching farther.</summary>
    public void Region(string name, int x, int y, Kit kit, int danger, ResourceType[]? mines = null, double scenery = 0.6, double finds = 5, double size = 1,
        AtmospherePreset? mood = null, int? gate = null) =>
        _regions.Add(new Region(name, x, y, Level, kit, danger, mines ?? [], scenery, finds, size) { Mood = mood, Gate = gate });

    /// <summary>
    /// A player's start: its region, its town at the tile with its hero before the gate, and a sawmill, an ore pit and a gold mine in its neighbourhood.
    /// Every start of a map gets as many finds at the same distances, from its own kit. <paramref name="faction"/> null leaves the choice open.
    /// </summary>
    public void Start(int player, string name, int x, int y, Kit kit, string? faction = null, ResourceType[]? mines = null, double scenery = 0.52,
        double size = 1, AtmospherePreset? mood = null)
    {
        Town(faction, x, y, name, player);
        _heroes.Add((player, _placed[^1].Entrance.Offset(0, 1)));
        _regions.Add(new Region(name, x + 3, y + 7, Level, kit, 0, mines ?? [], scenery, 4.6, size) { Player = player, Mood = mood });
    }

    private Region? RegionAt(MapPosition p) => _region.Length > 0 && Contains(p) && _region[p.Level][p.X, p.Y] is >= 0 and var at ? _regions[at] : null;

    private string[] BeastsAt(MapPosition p) => (RegionAt(p) ?? _regions.Where(r => r.Level == p.Level).OrderBy(r => Reach(new MapPosition(r.X, r.Y, r.Level), p)).First()).Kit.Beasts;

    /// <summary>Gives every tile its region: the nearest on foot, over noisy ground so that no border runs straight.</summary>
    private void DivideLand()
    {
        _region = [.. Enumerable.Range(0, Map.Levels).Select(_ => new int[Width, Height])];
        for (Level = 0; Level < Map.Levels; Level++)
        {
            var seed = Part("regions");
            var own = _region[Level];
            var spent = new double[Width, Height];
            var open = new PriorityQueue<MapPosition, (double, int, int)>();
            foreach (var p in Tiles())
            {
                own[p.X, p.Y] = -1;
                spent[p.X, p.Y] = double.MaxValue;
            }

            foreach (var (region, i) in _regions.Select((r, i) => (r, i)).Where(r => r.r.Level == Level))
            {
                var middle = Near((region.X, region.Y), Passable);
                own[middle.X, middle.Y] = i;
                spent[middle.X, middle.Y] = 0;
                open.Enqueue(middle, (0, middle.Y, middle.X));
            }

            while (open.TryDequeue(out var p, out var at))
            {
                if (at.Item1 > spent[p.X, p.Y])
                {
                    continue;
                }

                var region = own[p.X, p.Y];
                foreach (var next in Around(p).Where(Contains))
                {
                    // Rock and deep water part regions; they are taken up last, by whoever they border on.
                    var ground = Passable(next) ? 0.5 + Noise.At(next.X, next.Y, 9, seed) : 12;
                    var cost = at.Item1 + (ground * (next.X != p.X && next.Y != p.Y ? 1.4 : 1) / _regions[region].Size);
                    if (cost < spent[next.X, next.Y])
                    {
                        spent[next.X, next.Y] = cost;
                        own[next.X, next.Y] = region;
                        open.Enqueue(next, (cost, next.Y, next.X));
                    }
                }
            }
        }

        Level = 0;
    }

    /// <summary>
    /// Closes the borders: wild ground along them, and a guard wherever a road leads from one region into another. One guard stands for each
    /// pair of regions and neighbourhood; two starts are never joined directly without the stronger one.
    /// </summary>
    private void GuardBorders()
    {
        var gates = new List<(int A, int B, MapPosition At)>();
        for (Level = 0; Level < Map.Levels; Level++)
        {
            var own = _region[Level];
            foreach (var p in Tiles().Where(Passable))
            {
                var here = own[p.X, p.Y];
                foreach (var next in new[] { p.Offset(1, 0), p.Offset(0, 1), p.Offset(1, 1), p.Offset(1, -1) }.Where(n => Passable(n) && own[n.X, n.Y] != here))
                {
                    var there = own[next.X, next.Y];
                    _thick.Add(p);
                    _thick.Add(next);
                    if (OnRoad(p) && OnRoad(next) && !gates.Any(g => (g.A, g.B) == (Math.Min(here, there), Math.Max(here, there)) && g.At.Level == p.Level && Reach(g.At, p) < 9))
                    {
                        gates.Add((Math.Min(here, there), Math.Max(here, there), p));
                    }
                }
            }
        }

        foreach (var (a, b, at) in gates)
        {
            Level = at.Level;
            var (first, second) = (_regions[a], _regions[b]);
            var danger = Math.Max(first.Danger, second.Danger);
            var power = first.Gate ?? second.Gate ?? danger switch { 0 => 3200, 1 => 1300, 2 => 2200, 3 => 4200, _ => 7500 };
            if (power == 0 || _placed.Any(o => o.Definition.Kind == MapObjectKind.Monster && o.At.Level == Level && Reach(o.At, at) < 5))
            {
                Array.ForEach(Outwards(at, 3).ToArray(), p => _thick.Remove(p));
                continue;
            }

            // On the road itself, with the wild border closing in on both sides of it.
            var spot = Outwards(at, 3).Where(p => Contains(p) && OnRoad(p) && Free(p) && !InRiver(p)).DefaultIfEmpty(at).First();
            Monster(spot, power, (first.Danger >= second.Danger ? first : second).Kit.Beasts, classic: true, null);
            foreach (var p in Outwards(spot, 4.3).Where(p => Reach(p, spot) >= 2 && Passable(p) && RegionAt(p) != RegionAt(spot)))
            {
                _thick.Add(p);
            }
        }

        Level = 0;
    }

    /// <summary>The tiles from the middle outwards, nearest first, up to <paramref name="reach"/> away.</summary>
    private static IEnumerable<MapPosition> Outwards(MapPosition middle, double reach) =>
        from offset in Spiral
        where offset.Away <= reach
        select middle.Offset(offset.Dx, offset.Dy);
}
