using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;

namespace EternalWars.Core.Generation;

/// <summary>
/// Stage 4 of the generator (ADR-064): towns, mines and resource piles, zone by zone. HoMM3-style defaults:
/// <list type="bullet">
/// <item><b>Start zones</b> get their player towns (<see cref="TemplateZone.PlayerTowns"/>) in the middle, as towns of a placeholder type
/// (the zone's first allowed town type, else Haven) that <see cref="GeneratedMap.SetTownType"/> changes when players choose theirs. They start
/// unowned on the map; <see cref="GeneratedTown.Slot"/> says whose they are. Their mines stand close to the town and are not guarded.</item>
/// <item><b>Neutral towns</b> (<see cref="TemplateZone.NeutralTowns"/>) are of a type from the zone's list, else any playable town, and
/// garrisoned with two stacks of the zone's monster strength (<see cref="ZoneGuards.TownGarrisonValue"/>).</item>
/// <item><b>Mines</b>: the zone's minimum of each resource, anywhere in the zone, guarded by the monster strength of the zone
/// (<see cref="ZoneGuards.MineGuardValue"/>) unless <see cref="TemplateZone.MineGuards"/> says otherwise or it is a start zone.</item>
/// <item><b>Mine piles</b> (RMG-23, ADR-557; unless the template's <see cref="MapTemplate.MinePiles"/> is off): each mine gets
/// <see cref="MinePileCount"/> piles of its own resource, each a day of its output, on free tiles beside its entrance
/// (<see cref="MinePileTiles"/>); treasure, but no pile of a band.</item>
/// <item><b>Piles</b>: <see cref="TemplateZone.ExtraPiles"/> resource piles (mostly gold, then lumber and ore, rarely the rare resources), unguarded; their amounts are rolled when the game starts.</item>
/// </list>
/// Every town gets a <b>clearing</b> (ADR-416): the zone's tiles within <see cref="ClearingWidth"/> of its cells, which scenery never fills.
/// Everything stands on free ground with a free tile all around it, so it cannot block a way; a zone's objects must all be reachable from each other
/// (a problem is listed otherwise). What cannot be placed is listed in <see cref="GeneratedMap.Problems"/>. Streams: <c>towns</c>, <c>mines</c>,
/// <c>mine-piles</c>, <c>mine-pile-places</c>, <c>piles</c> per zone.
/// </summary>
public static class SettlementPlacer
{
    /// <summary>A mine in a start zone stands within this many tiles of the zone's town, at most (less in a small zone).</summary>
    public const int StartMineRadius = 14;

    /// <summary>How many tiles of open ground a town keeps around its cells (its clearing; placeholder).</summary>
    public const int ClearingWidth = 2;

    private static readonly (int Dx, int Dy)[] Four = [(1, 0), (-1, 0), (0, 1), (0, -1)];

    /// <summary>Places the towns, mines and piles; <paramref name="startTowns"/> (player slot → town type, RMG-7) gives start towns their type at once.</summary>
    public static void Place(MapTemplate template, GeneratedMap map, ulong seed, IReadOnlyDictionary<int, string>? startTowns = null)
    {
        ArgumentNullException.ThrowIfNull(template);
        ArgumentNullException.ThrowIfNull(map);
        var creatures = map.Content.Creatures;
        if (map.Layout.ZoneIds.Count != template.Zones.Count)
        {
            throw new ArgumentException("The map was not made from this template.", nameof(map));
        }

        var streams = new SeedStreams(seed);
        for (var zone = 0; zone < template.Zones.Count; zone++)
        {
            var spec = template.Zones[zone];
            var tiles = map.Layout.Tiles(zone).Select(t => new MapPosition(t.X, t.Y, t.Level)).ToList();
            var isStart = spec.Type is ZoneType.PlayerStart or ZoneType.AiStart;
            var townVisits = new List<MapPosition>();

            if (isStart)
            {
                PlayerTowns(map, spec, zone, tiles, townVisits, streams.For("towns", template.RollZone(zone)), spec.Owner is { } slot && startTowns?.GetValueOrDefault(slot) is { } picked ? picked : null);
            }

            NeutralTowns(map, spec, zone, tiles, townVisits, streams.For("towns", template.RollZone(zone) + 1000), creatures);
            var mines = Mines(map, spec, zone, tiles, isStart && townVisits.Count > 0 ? townVisits[0] : null, streams.For("mines", template.RollZone(zone)), creatures);
            if (template.MinePiles)
            {
                MinePiles(map, zone, mines, streams.For("mine-piles", template.RollZone(zone)), streams.For("mine-pile-places", template.RollZone(zone)));
            }

            Piles(map, spec, zone, tiles, streams.For("piles", template.RollZone(zone)));
            CheckReachable(map, spec, tiles);
        }
    }

    // Towns -----------------------------------------------------------------------------------

    private static void PlayerTowns(GeneratedMap map, TemplateZone spec, int zone, List<MapPosition> tiles, List<MapPosition> visits, GameRandom random, string? picked)
    {
        var count = Math.Max(1, spec.PlayerTowns.Min + random.Next(spec.PlayerTowns.Max - spec.PlayerTowns.Min + 1));
        var type = picked ?? (spec.TownTypes is { Count: > 0 } list ? list[0] : TownIds.Haven);
        var definition = map.Definition(BuiltInMapObjects.TownId(type));
        var centre = Centroid(tiles);
        for (var i = 0; i < count; i++)
        {
            // The first in the middle of the zone, the next ones near it but a town apart.
            if ((Find(map, definition, tiles, random, centre, true, visits, 12, preferSite: true)
                ?? Find(map, definition, tiles, random, centre, true, visits, 12, margin: false, preferSite: true)) is not { } spot)
            {
                map.Problem(Texts.Line("gen.zone.player-town", ("zone", spec.Id), ("number", i + 1), ("towns", count)));
                return;
            }

            var town = map.Add(new Town(map.NextId(), definition, spot));
            map.AddTown(new GeneratedTown(spec.Owner, zone, town));
            Clearing(map, town, zone);
            visits.Add(town.VisitPosition);
        }
    }

    private static void NeutralTowns(GeneratedMap map, TemplateZone spec, int zone, List<MapPosition> tiles, List<MapPosition> visits, GameRandom random, CreatureCatalog creatures)
    {
        var count = spec.NeutralTowns.Min + random.Next(spec.NeutralTowns.Max - spec.NeutralTowns.Min + 1);
        IReadOnlyList<TownTypeId> types = spec.TownTypes is { Count: > 0 } list ? [.. list.Select(t => new TownTypeId(t))] : BuiltInMapObjects.PlayableTowns;
        for (var i = 0; i < count; i++)
        {
            var definition = map.Definition(BuiltInMapObjects.TownId(types[random.Next(types.Count)]));
            if ((Find(map, definition, tiles, random, null, false, visits, 12, preferSite: true)
                ?? Find(map, definition, tiles, random, null, false, visits, 8, margin: false, preferSite: true)) is not { } spot)
            {
                map.Problem(Texts.Line("gen.zone.neutral-town", ("zone", spec.Id), ("number", i + 1), ("towns", count)));
                return;
            }

            var value = map.GuardPower(ZoneGuards.TownGarrisonValue(spec.Monsters));
            var (first, firstCount) = GuardPicker.Pick(creatures, value / 2, random);
            var (second, secondCount) = GuardPicker.Pick(creatures, value / 2, random);
            var town = map.Add(new Town(map.NextId(), definition, spot, garrison: Army.Of(new CreatureStack(first.Id, firstCount), new CreatureStack(second.Id, secondCount))));
            map.AddTown(new GeneratedTown(null, zone, town));
            Clearing(map, town, zone);
            visits.Add(town.VisitPosition);
        }
    }

    /// <summary>The town's clearing: the zone's free tiles within <see cref="ClearingWidth"/> of its cells.</summary>
    private static void Clearing(GeneratedMap map, Town town, int zone)
    {
        foreach (var (cell, _) in town.OccupiedCells())
        {
            for (var dy = -ClearingWidth; dy <= ClearingWidth; dy++)
            {
                for (var dx = -ClearingWidth; dx <= ClearingWidth; dx++)
                {
                    var tile = cell.Offset(dx, dy);
                    if (map.IsFree(tile) && map.Layout.ZoneAt(tile.X, tile.Y, tile.Level) == zone)
                    {
                        map.AddClearing(tile);
                    }
                }
            }
        }
    }

    // Mines and piles -------------------------------------------------------------------------

    /// <summary>Places the zone's mines; the mines placed, in their order.</summary>
    private static List<Mine> Mines(GeneratedMap map, TemplateZone spec, int zone, List<MapPosition> tiles, MapPosition? townVisit, GameRandom random, CreatureCatalog creatures)
    {
        var isStart = spec.Type is ZoneType.PlayerStart or ZoneType.AiStart;
        var guarded = spec.MineGuards switch
        {
            MineGuarding.Always => true,
            MineGuarding.Never => false,
            _ => !isStart && spec.Monsters != MonsterStrength.None,
        };
        var radius = Math.Min(StartMineRadius, Math.Max(8, (int)Math.Sqrt(tiles.Count) / 3));
        var placed = new List<MapPosition>();
        var mines = new List<Mine>();
        foreach (var resource in Enum.GetValues<ResourceType>())
        {
            var wanted = spec.Mines.GetValueOrDefault(resource);
            for (var i = 0; i < wanted; i++)
            {
                var definition = map.Definition(BuiltInMapObjects.MineId(resource));
                var near = townVisit is { } visit ? (MapPosition?)visit : null;
                var spot = Find(map, definition, tiles, random, near, false, placed, 4, radius, preferSite: true)
                           ?? Find(map, definition, tiles, random, null, false, placed, 4, preferSite: true);
                if (spot is not { } position)
                {
                    // A search that finds nothing draws nothing, so the rest of this resource's mines would find nothing either: each is
                    // reported without the two zone scans (ADR-527), so the problem count that picks the best attempt stays the same.
                    for (; i < wanted; i++)
                    {
                        map.Problem(Texts.Line("gen.zone.mine", ("zone", spec.Id), ("resource", resource)));
                    }

                    break;
                }

                GuardStack? guard = null;
                if (guarded)
                {
                    var strength = spec.Monsters == MonsterStrength.None ? MonsterStrength.Weak : spec.Monsters;
                    var (creature, count) = GuardPicker.Pick(creatures, map.GuardPower(ZoneGuards.MineGuardValue(strength, resource)), random);
                    guard = new GuardStack(creature.Id, count);
                }

                var mine = map.Add(new Mine(map.NextId(), definition, position, guard: guard));
                placed.Add(mine.VisitPosition);
                mines.Add(mine);
            }
        }

        return mines;
    }

    /// <summary>The chances in percent that a mine gets none, one, two or three piles beside its entrance (RMG-23, ADR-557: the owner's).</summary>
    public static IReadOnlyList<int> MinePileChances { get; } = [20, 40, 30, 10];

    /// <summary>How many piles a mine gets beside its entrance: one roll of <see cref="MinePileChances"/>.</summary>
    public static int MinePileCount(GameRandom random)
    {
        ArgumentNullException.ThrowIfNull(random);
        var roll = random.Next(100);
        for (var count = 0; count < MinePileChances.Count; count++)
        {
            if ((roll -= MinePileChances[count]) < 0)
            {
                return count;
            }
        }

        return MinePileChances.Count - 1;
    }

    /// <summary>What a pile beside a mine holds (ADR-557): a day of the mine's output (gold 1000, lumber and ore 2, a rare resource 1), at least 1.</summary>
    public static int MinePileAmount(MapObjectDefinition mine)
    {
        ArgumentNullException.ThrowIfNull(mine);
        return Math.Max(1, mine.DailyYield);
    }

    /// <summary>
    /// The tiles a mine's piles may stand on (ADR-557), nearest its entrance first: within 2 of the entrance (Chebyshev), from the mine's top row
    /// down to two rows below the entrance, off the mine's cells; never the tile in front of the entrance nor the three in front of that, so the
    /// way in stays open. Beside the entrance, then its front diagonals and the mine's flanks. Not checked against the map.
    /// </summary>
    public static IReadOnlyList<MapPosition> MinePileTiles(MapObjectDefinition mine, MapPosition topLeft)
    {
        ArgumentNullException.ThrowIfNull(mine);
        var footprint = mine.Footprint;
        var (vx, vy) = footprint.VisitOffset;
        var entrance = topLeft.Offset(vx, vy);
        var cells = footprint.OccupiedCells.Select(c => topLeft.Offset(c.Dx, c.Dy)).ToHashSet();
        var tiles = new List<(MapPosition Tile, int Distance)>();
        for (var y = Math.Min(topLeft.Y, entrance.Y - 2); y <= entrance.Y + 2; y++)
        {
            for (var x = entrance.X - 2; x <= entrance.X + 2; x++)
            {
                var tile = new MapPosition(x, y, entrance.Level);
                var (dx, dy) = (x - entrance.X, y - entrance.Y);
                var front = (dx == 0 && dy == 1) || (dy == 2 && Math.Abs(dx) <= 1);
                var behind = y < topLeft.Y;
                if (Chebyshev(tile, entrance) is >= 1 and <= 2 && !front && !behind && !cells.Contains(tile))
                {
                    tiles.Add((tile, Chebyshev(tile, entrance)));
                }
            }
        }

        return [.. tiles.OrderBy(t => t.Distance).Select(t => t.Tile)];
    }

    /// <summary>
    /// The mines' piles (RMG-23, ADR-557): first a count for each mine (<see cref="MinePileCount"/>, from <paramref name="counts"/>, so mirrored
    /// zones get the same), then each pile on a tile drawn (from <paramref name="places"/>) among the nearest of <see cref="MinePileTiles"/> still
    /// free: open ground of the zone, not in front of another object's entrance, leaving the mine's entrance and each of its piles a way out
    /// over free ground (<see cref="WayOut"/>: by a wall the tiles beside the doorstep may be its only way in). A mine without room gets fewer,
    /// with no problem. A pile holds
    /// <see cref="MinePileAmount"/> of the mine's resource and is treasure of that worth.
    /// </summary>
    private static void MinePiles(GeneratedMap map, int zone, List<Mine> mines, GameRandom counts, GameRandom places)
    {
        var wanted = mines.Select(_ => MinePileCount(counts)).ToList();
        if (wanted.All(w => w == 0))
        {
            return;
        }

        // The tile in front of every entrance but a pickup's stays open.
        var doorsteps = map.Objects.Where(o => o.Definition.Footprint.HasVisit && !o.IsPickup).Select(o => o.VisitPosition.Offset(0, 1)).ToHashSet();
        for (var m = 0; m < mines.Count; m++)
        {
            var mine = mines[m];
            var pile = map.Definition(BuiltInMapObjects.PileId(mine.Resource));
            var amount = MinePileAmount(mine.Definition);
            var entrance = mine.VisitPosition;
            var free = MinePileTiles(mine.Definition, mine.Position)
                .Where(t => map.Fits(pile, t) && map.Layout.ZoneAt(t.X, t.Y, t.Level) == zone && !doorsteps.Contains(t)).ToList();
            var entrances = new List<MapPosition> { entrance };
            for (var i = 0; i < wanted[m]; i++)
            {
                // A pile never shuts the mine's entrance or another pile in: each keeps a way out over free ground.
                var fitting = free.Where(t => entrances.All(e => WayOut(map, entrance, e, t)) && WayOut(map, entrance, t, t)).ToList();
                if (fitting.Count == 0)
                {
                    break;
                }

                // Among the nearest tiles left: beside the doorstep first, then the flanks.
                var reach = Chebyshev(fitting[0], entrance);
                var at = fitting[places.Next(fitting.Count(t => Chebyshev(t, entrance) == reach))];
                free.Remove(at);
                entrances.Add(at);
                var item = map.Add(new ResourcePile(map.NextId(), pile, at, amount));
                map.RecordTreasure(item, amount * TreasurePlacer.GoldValue(mine.Resource));
                map.AddMinePile(item.Id, mine.Id);
            }
        }
    }

    private static int Chebyshev(MapPosition a, MapPosition b) => Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));

    /// <summary>
    /// Whether a walk from the entrance <paramref name="from"/> over free ground, <paramref name="taken"/> left out, gets 3 tiles from the mine's
    /// <paramref name="entrance"/>, past every tile its piles may take (ADR-557).
    /// </summary>
    private static bool WayOut(GeneratedMap map, MapPosition entrance, MapPosition from, MapPosition taken)
    {
        const int Out = 3;
        var seen = new HashSet<MapPosition> { from };
        var queue = new Queue<MapPosition>([from]);
        while (queue.TryDequeue(out var at))
        {
            foreach (var (dx, dy) in Neighbours.Eight)
            {
                var next = at.Offset(dx, dy);
                if (Chebyshev(next, entrance) > Out || next == taken || !map.IsFree(next) || !seen.Add(next))
                {
                    continue;
                }

                if (Chebyshev(next, entrance) == Out)
                {
                    return true;
                }

                queue.Enqueue(next);
            }
        }

        return false;
    }

    private static readonly (ResourceType Resource, int Weight)[] PileWeights =
    [
        (ResourceType.Gold, 3), (ResourceType.Lumber, 2), (ResourceType.Ore, 2), (ResourceType.Crystal, 1), (ResourceType.Mercury, 1), (ResourceType.Sulfur, 1),
    ];

    private static void Piles(GeneratedMap map, TemplateZone spec, int zone, List<MapPosition> tiles, GameRandom random)
    {
        var placed = new List<MapPosition>();
        for (var i = 0; i < spec.ExtraPiles; i++)
        {
            var roll = random.Next(PileWeights.Sum(w => w.Weight));
            var resource = PileWeights.First(w => (roll -= w.Weight) < 0).Resource;
            var definition = map.Definition(BuiltInMapObjects.PileId(resource));
            if (Find(map, definition, tiles, random, null, closest: false, avoid: placed, spacing: 3) is not { } spot)
            {
                map.Problem(Texts.Line("gen.zone.pile", ("zone", spec.Id), ("number", i + 1), ("piles", spec.ExtraPiles)));
                return;
            }

            placed.Add(map.Add(new ResourcePile(map.NextId(), definition, spot)).VisitPosition);
        }
    }

    // Placing ---------------------------------------------------------------------------------

    private static MapPosition Centroid(List<MapPosition> tiles) =>
        new((int)tiles.Average(t => t.X), (int)tiles.Average(t => t.Y), tiles[0].Level);

    /// <summary>
    /// A place for the object in the zone: free ground (with a free tile all around, unless <paramref name="margin"/> is off, the fallback for towns in a crowded zone), at least <paramref name="spacing"/> from the entrances in
    /// <paramref name="avoid"/>. With <paramref name="near"/> only places within <paramref name="radius"/> of it count; <paramref name="closest"/> takes the
    /// one nearest to it, otherwise one is drawn. With <paramref name="preferSite"/>, compare suitable terraces or resources
    /// in a bounded sample. The squared distance of a player town's entrance can exceed the minimum by at most nine.
    /// </summary>
    internal static MapPosition? Find(GeneratedMap map, MapObjectDefinition definition, List<MapPosition> tiles, GameRandom random, MapPosition? near, bool closest,
        List<MapPosition> avoid, int spacing, int radius = int.MaxValue, bool margin = true, Func<MapPosition, bool>? accept = null, bool preferSite = false)
    {
        var (vx, vy) = definition.Footprint.VisitOffset;
        bool Takes(MapPosition tile)
        {
            // The tests only filter, so the cheap ones go first (ADR-537): the reach, the spacing, then the cells.
            var entrance = tile.Offset(vx, vy);
            return (near is not { } n || Math.Max(Math.Abs(n.X - entrance.X), Math.Abs(n.Y - entrance.Y)) <= radius)
                && !TooClose(avoid, entrance, spacing)
                && map.Fits(definition, tile) && (!margin || ConnectionPlacer.Margin(map, definition, tile))
                && (accept is null || accept(tile));
        }

        var candidates = closest && near is { } target ? Nearest(tiles, target, (vx, vy), Takes, preferSite ? 9 : 0) : tiles.Where(Takes).ToList();
        if (candidates.Count == 0) return null;
        var roll = random.Next(candidates.Count);
        return preferSite ? Geography.Prefer(candidates, roll, t => map.Geography.Site(definition, t)) : candidates[roll];
    }

    /// <summary>
    /// The tiles <paramref name="takes"/> takes whose entrances (<paramref name="visit"/> from them) are nearest to <paramref name="target"/>, in
    /// their order: the places that taking every tile and keeping the nearest would leave, found by testing the tiles nearest first and
    /// stopping once the first distance with any plus the allowed slack has been exhausted (ADR-537, ADR-637).
    /// </summary>
    private static List<MapPosition> Nearest(List<MapPosition> tiles, MapPosition target, (int X, int Y) visit, Func<MapPosition, bool> takes, int slack)
    {
        // By distance, then by place in the list: one number each, sorted.
        var order = new long[tiles.Count];
        for (var i = 0; i < tiles.Count; i++)
        {
            order[i] = ((long)Distance(tiles[i].Offset(visit.X, visit.Y), target) * tiles.Count) + i;
        }

        Array.Sort(order);
        var nearest = new List<MapPosition>();
        var limit = long.MaxValue;
        foreach (var key in order)
        {
            var distance = key / tiles.Count;
            if (distance > limit) break;
            var tile = tiles[(int)(key % tiles.Count)];
            if (!takes(tile)) continue;
            if (nearest.Count == 0) limit = distance + slack;
            nearest.Add(tile);
        }

        return nearest;
    }

    private static int Distance(MapPosition a, MapPosition b) => ((a.X - b.X) * (a.X - b.X)) + ((a.Y - b.Y) * (a.Y - b.Y));

    private static bool TooClose(List<MapPosition> avoid, MapPosition entrance, int spacing)
    {
        foreach (var a in avoid)
        {
            if (a.Level == entrance.Level && Math.Max(Math.Abs(a.X - entrance.X), Math.Abs(a.Y - entrance.Y)) < spacing)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Every entrance placed in the zone can be walked to from the others (8 ways over free ground; guards are fought, not avoided). The walk
    /// from the zone's first entrance stops once it has reached every entrance (ADR-537): the tiles past them change no answer.
    /// </summary>
    private static void CheckReachable(GeneratedMap map, TemplateZone spec, List<MapPosition> tiles)
    {
        var inZone = new bool[map.TileCount];
        foreach (var tile in tiles)
        {
            inZone[map.TileIndex(tile)] = true;
        }

        var entrances = map.Objects.Where(o => o.Footprint.HasVisit && map.TileIndex(o.VisitPosition) is var i and >= 0 && inZone[i]).Select(o => o.VisitPosition).ToList();
        if (entrances.Count < 2)
        {
            return;
        }

        // Every entrance stands on the map: placed only where it fits (GeneratedMap.Fits).
        var blocked = new bool[map.TileCount];
        var terminal = new bool[map.TileCount];
        foreach (var mapObject in map.Objects)
        {
            foreach (var (position, cell) in mapObject.OccupiedCells())
            {
                if (cell == FootprintCell.Blocked && map.TileIndex(position) is var i and >= 0)
                {
                    blocked[i] = true;
                }
                else if (cell == FootprintCell.Adjacent && !mapObject.Definition.IsRemovable)
                {
                    terminal[map.TileIndex(position)] = true;
                }
            }
        }

        var seen = new bool[map.TileCount];
        var wanted = new bool[map.TileCount];
        var left = 0;
        foreach (var entrance in entrances)
        {
            left += wanted[map.TileIndex(entrance)] ? 0 : 1;
            wanted[map.TileIndex(entrance)] = true;
        }

        var start = entrances.Select(map.TileIndex).FirstOrDefault(i => !terminal[i], map.TileIndex(entrances[0]));
        seen[start] = true;
        left--;
        var queue = new Queue<int>([start]);
        var (width, height) = (map.Map.Width, map.Map.Height);
        while (left > 0 && queue.TryDequeue(out var at))
        {
            var p = map.TileAt(at);
            foreach (var (dx, dy) in Neighbours.Eight)
            {
                var (x, y) = (p.X + dx, p.Y + dy);
                var next = at + (dy * width) + dx;
                if ((uint)x < (uint)width && (uint)y < (uint)height && !seen[next] && !blocked[next]
                    && map.Map.GetTerrain(new MapPosition(x, y, p.Level)) != TerrainPainter.WallTerrain)
                {
                    seen[next] = true;
                    left -= wanted[next] ? 1 : 0;
                    if (!terminal[next]) queue.Enqueue(next);
                }
            }
        }

        foreach (var entrance in entrances.Where(e => !seen[map.TileIndex(e)]))
        {
            map.Problem(Texts.Line("gen.zone.entrance", ("zone", spec.Id), ("entrance", entrance)));
        }
    }
}
