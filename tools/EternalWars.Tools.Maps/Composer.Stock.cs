using EternalWars.Core.Data.Maps;
using EternalWars.Core.Domain.Artifacts;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Generation;

namespace EternalWars.Tools.Maps;

/// <summary>What lies about: mines, dwellings, sites, caches behind a guard and piles by the way, as many as each region asks for.</summary>
internal sealed partial class Composer
{
    /// <summary>How much of a find's worth its guard fights with, by the region's danger; a start's guards are the weakest.</summary>
    private static readonly double[] GuardShare = [0.25, 0.35, 0.45, 0.55, 0.65];

    /// <summary>The worth from which a find is guarded, by danger.</summary>
    private static readonly int[] Unguarded = [1600, 1300, 1100, 900, 700];

    private readonly Dictionary<string, int> _onMap = [];

    /// <summary>A find drawn for a region, before it has a place: a site, a dwelling, a pile, a chest or an artifact.</summary>
    private sealed record Find(string Id, int Value, bool OwnGuard = false, string? Creature = null, int? Amount = null);

    private void Stock()
    {
        var sizes = _regions.Where(r => r.Player is not null).Select(s => _region[s.Level].Cast<int>().Count(i => i >= 0 && _regions[i] == s)).ToList();
        foreach (var region in _regions)
        {
            Level = region.Level;
            var tiles = Tiles().Where(p => RegionAt(p) == region && Passable(p)).ToList();
            var hub = HubOf(region);
            var steps = Steps(hub);
            foreach (var (mine, i) in MinesOf(region).Select((m, i) => (m, i)))
            {
                var power = (int)((region.Danger switch { 0 => i < 2 ? 220 : i == 2 ? 300 : 800, 1 => 800, 2 => 1500, 3 => 2700, _ => 4500 })
                    * (mine == ResourceType.Gold ? 1.5 : mine is ResourceType.Lumber or ResourceType.Ore ? 1 : 1.25));
                if (Auto(Plot(BuiltInMapObjects.MineId(mine)), tiles, steps, Drawn($"{region.Name} mine {i}"), region.Danger == 0 ? (i < 3 ? 7 + (2 * i) : 8 + (3 * i)) : null, 6,
                        o => (MineDocument)o with { Guard = MineGuard(power, new MapPosition(o.X, o.Y, o.Level)) }) is { } placed)
                {
                    Track(placed, hub);
                }
                else
                {
                    Problems.Add($"No room for the {mine} mine of {region.Name}.");
                }
            }

            // Every start draws as many finds: as long a list as the middling one asks for, but no longer than the smallest can hold.
            var size = region.Player is null ? tiles.Count : Math.Min(sizes.Average(), sizes.Min() * 1.4);
            var count = (int)Math.Round(Math.Min(size, 1800) * region.Finds / 100);
            var draw = new Draw(region.Player is null ? Drawn($"{region.Name} finds") : _seed + (ulong)Lot + 1);
            Furnish(region, tiles, steps, count, draw);
        }

        Level = 0;
    }

    /// <summary>A region's mines, a start's nearest first. Its gold mine comes third and lightly guarded: armies wait for its income.</summary>
    private static ResourceType[] MinesOf(Region region) => region.Player is null ? region.Mines : [ResourceType.Lumber, ResourceType.Ore, ResourceType.Gold, .. region.Mines];

    private MapPosition HubOf(Region region) => region.Player is { } player
        ? _placed.First(o => o.Definition.Kind == MapObjectKind.Town && ((TownDocument)_objects[o.Id - 1]).Owner == player).Entrance
        : Near((region.X, region.Y), p => Free(p) && RegionAt(p) == region);

    private void Furnish(Region region, List<MapPosition> tiles, Dictionary<MapPosition, int> steps, int count, Draw draw)
    {
        var limits = new Dictionary<string, int>();
        var danger = region.Danger;
        var finds = new List<Find>();
        foreach (var line in region.Kit.Dwellings.Select(d => Content.Creatures.Get(new CreatureId(d))).Where(c => danger == 0 ? c.Tier == 1 : c.Tier <= danger + 1)
                     .OrderByDescending(c => c.Tier).Take(count > 45 ? 2 : 1))
        {
            finds.Add(new Find(BuiltInMapObjects.Dwelling, line.Tier switch { 1 => 800, 2 => 2200, 3 => 5000, _ => 11000 }, Creature: line.Id.Value));
        }

        var sites = (int)Math.Round(count * 0.33);
        while (finds.Count < sites && Site(region, limits, danger, draw) is { } site)
        {
            finds.Add(site);
        }

        var rings = finds.Count + (count * 2);
        foreach (var (find, i) in finds.Select((f, i) => (f, i)))
        {
            // A start's finds lie in the same order outwards from every town.
            var ring = danger == 0 ? 5 + (22 * i / Math.Max(1, sites)) : (int?)null;
            var seed = Drawn($"{region.Name} {find.Id} {i}");
            var guard = find.OwnGuard || find.Value <= Unguarded[danger] ? 0 : (int)(find.Value * GuardShare[danger]);
            var placed = Auto(Plot(find.Id, find.Creature), tiles, steps, seed, ring, find.Id == BuiltInMapObjects.Dwelling ? 6 : 5, Fill(find));
            if (placed is not null && guard > 150)
            {
                GuardOf(placed, guard, region.Kit.Beasts);
            }
        }

        var left = Math.Max(4, count - finds.Count);
        var caches = danger == 0 ? 3 : (int)Math.Round(left * (0.08 + (0.025 * danger)));
        for (var i = 0; i < caches; i++)
        {
            left -= Cache(region, tiles, steps, danger == 0 ? 12 + (7 * i) : null, draw, Drawn($"{region.Name} cache {i}"));
        }

        for (var i = 0; i < left; i++)
        {
            var pile = Pile(danger, draw);
            Auto(Plot(pile.Id), tiles, steps, Drawn($"{region.Name} pile {i}"), danger == 0 ? 3 + (26 * i / left) : null, 3, Fill(pile));
        }
    }

    /// <summary>A site the region's kit names, drawn by the generator's own weights among those worth no more than the region deserves.</summary>
    private Find? Site(Region region, Dictionary<string, int> limits, int danger, Draw draw)
    {
        int[] most = [3000, 3500, 5000, 10000, 20000];
        var open = region.Kit.Sites.Concat(Kits.Everywhere).Distinct().Select(id => TreasureSites.Of(id) ?? new TreasureSite(id, 1000, MapLimit: 12))
            .Where(s => s.Value <= most[danger] && limits.GetValueOrDefault(s.Definition) < (danger == 0 ? 1 : s.ZoneLimit)
                        && (danger == 0 || _onMap.GetValueOrDefault(s.Definition) < (s.MapLimit ?? int.MaxValue)) && (danger > 0 || s.MapLimit is null)).ToList();
        if (open.Count == 0)
        {
            return null;
        }

        var used = danger == 0 ? limits : _onMap;
        var site = draw.Weighted(open, s => s.Weight * (region.Kit.Sites.Contains(s.Definition) ? 4 : 1) * (1 + (danger * s.Value / 6000.0)) / (1 + (2.0 * used.GetValueOrDefault(s.Definition))));
        limits[site.Definition] = limits.GetValueOrDefault(site.Definition) + 1;
        _onMap[site.Definition] = _onMap.GetValueOrDefault(site.Definition) + 1;
        return new Find(site.Definition, site.Value, site.OwnGuard);
    }

    /// <summary>Something to pick up in passing.</summary>
    private static Find Pile(int danger, Draw draw)
    {
        var roll = draw.Below(100);
        return roll switch
        {
            < 22 => Of(ResourceType.Gold, draw.Between(2, 3 + (danger / 2)) * 250),
            < 36 => Of(ResourceType.Lumber, draw.Between(4, 7 + danger)),
            < 50 => Of(ResourceType.Ore, draw.Between(4, 7 + danger)),
            < 59 => Of(ResourceType.Crystal, draw.Between(3, 5 + (danger / 2))),
            < 68 => Of(ResourceType.Mercury, draw.Between(3, 5 + (danger / 2))),
            < 77 => Of(ResourceType.Sulfur, draw.Between(3, 5 + (danger / 2))),
            < 89 => new Find(BuiltInMapObjects.TreasureChest, 1500),
            < 94 => new Find(BuiltInMapObjects.Campfire, 1200),
            < 97 => new Find(BuiltInMapObjects.SupplyCrates, 1500),
            _ => new Find(BuiltInMapObjects.Corpse, 800),
        };

        static Find Of(ResourceType resource, int amount) =>
            new(BuiltInMapObjects.PileId(resource), amount * (resource == ResourceType.Gold ? 1 : resource is ResourceType.Lumber or ResourceType.Ore ? 100 : 200), Amount: amount);
    }

    private static Func<MapObjectDocument, MapObjectDocument> Fill(Find find) => o => o switch
    {
        ResourcePileDocument pile => pile with { Amount = find.Amount },
        DwellingDocument dwelling => dwelling with { Creature = new CreatureId(find.Creature!) },
        _ => o,
    };

    /// <summary>
    /// A cache: two to four finds in a nook of the wild with one guard before them, open to the south, east or west so that it can be seen.
    /// Returns how many finds it took.
    /// </summary>
    private int Cache(Region region, List<MapPosition> tiles, Dictionary<MapPosition, int> steps, int? ring, Draw draw, ulong seed)
    {
        var tier = region.Danger switch { 0 or 1 => ArtifactTier.Treasure, 2 => draw.Below(3) == 0 ? ArtifactTier.Minor : ArtifactTier.Treasure, 3 => draw.Below(3) == 0 ? ArtifactTier.Major : ArtifactTier.Minor, _ => draw.Below(3) == 0 ? ArtifactTier.Relic : ArtifactTier.Major };
        var worth = tier switch { ArtifactTier.Treasure => 2000, ArtifactTier.Minor => 4000, ArtifactTier.Major => 8000, _ => 15000 };
        var finds = new List<Find> { new(BuiltInMapObjects.ArtifactId(tier), worth) };
        for (var i = 0; i < draw.Between(1, region.Danger >= 2 ? 3 : 2); i++)
        {
            finds.Add(Pile(region.Danger + 1, draw));
        }

        var facing = draw.Below(4) switch { 0 => (Dx: 1, Dy: 0), 1 => (Dx: -1, Dy: 0), _ => (Dx: 0, Dy: 1) };
        MapPosition At(MapPosition guard, int along, int across) => guard.Offset(-(facing.Dx * along) + (facing.Dy * across), -(facing.Dy * along) + (facing.Dx * across));
        bool Open(MapPosition p) => Passable(p) && UseOf(p) == Use.None && !OnRoad(p) && !InRiver(p) && RegionAt(p) == region;
        var best = Candidates(tiles, seed, 260)
            .Where(g => Enumerable.Range(-1, 4).All(along => Enumerable.Range(-2, 5).All(across => Open(At(g, along, across)))))
            .Select(g => (At: g, Score: Score(g, steps, ring, 7) + (Is(At(g, -2, 0), Use.Way) ? 2 : 0))).OrderByDescending(c => c.Score).ThenBy(c => c.At.Y).ThenBy(c => c.At.X).ToList();
        if (best.Count == 0)
        {
            return 0;
        }

        var spot = best[0].At;
        Monster(spot, (int)(finds.Sum(f => f.Value) * GuardShare[region.Danger]), region.Kit.Beasts, classic: false, null);
        (int Along, int Across)[] places = [(1, 0), (1, 1), (1, -1), (0, 1)];
        foreach (var (find, i) in finds.Select((f, i) => (f, i)).Take(3))
        {
            Add(Content.Objects.Get(find.Id), At(spot, places[i].Along, places[i].Across), Fill(find));
        }

        foreach (var along in Enumerable.Range(0, 3))
        {
            foreach (var across in new[] { -2, 2 }.Concat(along == 2 ? [-1, 0, 1] : []))
            {
                _thick.Add(At(spot, along, across));
            }
        }

        foreach (var across in finds.Count < 3 ? new[] { -1 } : [])
        {
            _thick.Add(At(spot, 1, across));
        }

        return Math.Min(3, finds.Count);
    }

    /// <summary>
    /// Puts an object where it stands best among some of the region's tiles: apart from the others, near a road but not on it and, when
    /// <paramref name="ring"/> asks, that many steps from the town. Null when it fits nowhere.
    /// </summary>
    private Placed? Auto(MapObjectDefinition definition, List<MapPosition> tiles, Dictionary<MapPosition, int> steps, ulong seed, int? ring, int spacing, Func<MapObjectDocument, MapObjectDocument>? make = null)
    {
        var (vx, vy) = definition.Footprint.VisitOffset;
        var best = Candidates(tiles, seed, 90).Select(entrance => (Entrance: entrance, At: entrance.Offset(-vx, -vy)))
            .Where(c => steps.ContainsKey(c.Entrance) && Fits(definition, c.At) && KeepsOpen(definition, c.At))
            .Select(c => (c.At, Score: Score(c.Entrance, steps, ring, spacing))).OrderByDescending(c => c.Score).ThenBy(c => c.At.Y).ThenBy(c => c.At.X).ToList();
        if (best.Count == 0)
        {
            // Nowhere among the sample: the first place in the region will do.
            var any = Candidates(tiles, seed + 1, tiles.Count).Select(entrance => entrance.Offset(-vx, -vy))
                .Where(at => steps.ContainsKey(at.Offset(vx, vy)) && Fits(definition, at) && KeepsOpen(definition, at)).Take(1).ToList();
            return any.Count == 0 ? null : Add(definition, any[0], make);
        }

        return Add(definition, best[0].At, make);
    }

    private static IEnumerable<MapPosition> Candidates(List<MapPosition> tiles, ulong seed, int count)
    {
        var draw = new Draw(seed);
        return Enumerable.Range(0, count).Select(_ => tiles[draw.Below(tiles.Count)]).Distinct();
    }

    private double Score(MapPosition p, Dictionary<MapPosition, int> steps, int? ring, int spacing)
    {
        var others = _placed.Where(o => o.At.Level == p.Level && o.Definition.Kind != MapObjectKind.Scenery).Select(o => Reach(o.Entrance, p)).DefaultIfEmpty(spacing).Min();
        var road = Outwards(p, 5).Where(q => Contains(q) && OnRoad(q)).Select(q => Reach(q, p)).DefaultIfEmpty(6).Min();
        return (Math.Min(others, spacing) * 1.6) - (road == 0 ? 4 : road * 0.35) - (_thick.Contains(p) ? 2 : 0)
               - (ring is { } wanted ? Math.Abs(steps.GetValueOrDefault(p, 99) - wanted) * 1.7 : 0);
    }

    /// <summary>Whether the free ground around the object still hangs together, so that it closes no passage.</summary>
    private bool KeepsOpen(MapObjectDefinition definition, MapPosition at)
    {
        if (Clears(definition))
        {
            return true;
        }

        var (w, h) = (definition.Footprint.Width, definition.Footprint.Height);
        var ring = new List<MapPosition>();
        for (var x = -1; x <= w; x++) ring.Add(at.Offset(x, -1));
        for (var y = 0; y <= h; y++) ring.Add(at.Offset(w, y));
        for (var x = w - 1; x >= -1; x--) ring.Add(at.Offset(x, h));
        for (var y = h - 1; y >= 0; y--) ring.Add(at.Offset(-1, y));
        var free = ring.Select(Free).ToList();
        var changes = Enumerable.Range(0, free.Count).Count(i => free[i] != free[(i + 1) % free.Count]);
        return changes <= 2;
    }

    /// <summary>The steps from a tile to every other its level reaches, over free ground.</summary>
    private Dictionary<MapPosition, int> Steps(MapPosition from)
    {
        var steps = new Dictionary<MapPosition, int> { [from] = 0 };
        var open = new Queue<MapPosition>([from]);
        while (open.TryDequeue(out var p))
        {
            foreach (var next in Around(p).Where(n => Passable(n) && !Is(n, Use.Body)))
            {
                if (steps.TryAdd(next, steps[p] + 1))
                {
                    open.Enqueue(next);
                }
            }
        }

        return steps;
    }

    /// <summary>A dirt track from a mine to the nearest road or, without one near, to the region's middle.</summary>
    private void Track(Placed mine, MapPosition hub)
    {
        var road = Outwards(mine.Entrance, 14).Where(p => Contains(p) && OnRoad(p)).Cast<MapPosition?>().FirstOrDefault();
        if (road is null && Reach(hub, mine.Entrance) > 16)
        {
            return;
        }

        var found = Problems.Count;
        Lay(RoadType.Dirt, null, mine.Entrance, road ?? hub, [], Part($"track {mine.Entrance}"));
        Problems.RemoveRange(found, Problems.Count - found);
    }
}
