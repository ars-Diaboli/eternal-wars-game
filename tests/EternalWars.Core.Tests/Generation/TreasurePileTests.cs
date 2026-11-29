using EternalWars.Core.Data.Templates;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Generation;

namespace EternalWars.Core.Tests.Generation;

/// <summary>Treasure in piles, in pockets beside the free paths, behind one guard (ADR-418).</summary>
public class TreasurePileTests
{
    private static MapTemplate WithDensity(MapTemplate template, ObstacleDensity density) =>
        template with { Zones = [.. template.Zones.Select(z => z with { Obstacles = density })] };

    private static int Chebyshev(MapPosition a, MapPosition b) => Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));

    private static IEnumerable<MapPosition> Around(MapPosition p) => DirectionExtensions.All.Select(p.Step);

    private static List<MapObject> Objects(GeneratedMap map, GeneratedPile pile) => [.. pile.Objects.Select(id => map.Objects.Single(o => o.Id == id))];

    public static TheoryData<string, ulong> Maps => new()
    {
        { "duel", 1UL }, { "duel", 2UL }, { "ffa-4", 1UL }, { "mirror-duel", 3UL }, { "twin-vales", 2UL }, { "2v2", 4UL },
    };

    [Theory]
    [MemberData(nameof(Maps))]
    public void AGuardedPile_IsSealedRoundItsEntrances_SoOnlyItsMouthLeadsIn(string key, ulong seed)
    {
        var shipped = BuiltInTemplates.Find(key)!;
        var strong = WithDensity(shipped, ObstacleDensity.Dense) with
        {
            Zones = [.. WithDensity(shipped, ObstacleDensity.Dense).Zones.Select(z => z with { Monsters = MonsterStrength.Strong })],
        };
        var map = MapGenerator.Generate(strong, shipped.Sizes.Min(), seed);
        var blocked = map.Objects.SelectMany(o => o.OccupiedCells()).Where(c => c.Cell == FootprintCell.Blocked).Select(c => c.Position).ToHashSet();
        bool Closed(MapPosition p) => !map.Map.Contains(p) || !map.Terrains.IsPassable(map.Map.GetTerrain(p)) || map.Map.GetTerrain(p) == TerrainPainter.WallTerrain || blocked.Contains(p);

        var guarded = map.Piles.Where(p => p.Guard is not null).ToList();
        Assert.NotEmpty(guarded);
        foreach (var pile in guarded)
        {
            var cells = Objects(map, pile).SelectMany(o => o.OccupiedCells()).Select(c => c.Position).ToHashSet();
            var guard = map.Objects.Single(o => o.Id == pile.Guard);
            Assert.Equal(pile.Mouth, guard.Position);
            Assert.Equal(GuardMode.Area, ((MonsterGuard)guard).Mode);
            Assert.NotEmpty(pile.Seal);
            Assert.All(Objects(map, pile), o =>
            {
                Assert.Equal(1, Chebyshev(o.VisitPosition, pile.Mouth));
                Assert.All(Around(o.VisitPosition), t => Assert.True(t == pile.Mouth || cells.Contains(t) || Closed(t), $"{key} seed {seed}: {t} beside the {o.Definition.Name} at {o.VisitPosition} is open"));
            });
        }

        // Walking from the starts with every guarded mouth shut reaches no guarded pile, though every pile is reached past its guard.
        var shut = guarded.Select(p => p.Mouth).ToHashSet();
        var past = Walk(map, new HashSet<MapPosition>());
        var without = Walk(map, shut);
        Assert.All(guarded, pile => Assert.All(Objects(map, pile), o => Assert.DoesNotContain(o.VisitPosition, without)));
        Assert.All(map.Piles, pile => Assert.All(Objects(map, pile), o => Assert.Contains(o.VisitPosition, past)));
    }

    [Theory]
    [MemberData(nameof(Maps))]
    public void EveryMouth_TouchesAPath_KeepsItsSpacing_AndIsNeverFilled(string key, ulong seed)
    {
        var shipped = BuiltInTemplates.Find(key)!;
        var template = WithDensity(shipped, ObstacleDensity.Normal);
        var map = MapGenerator.Generate(template, shipped.Sizes.Min(), seed);
        var scenery = map.Objects.OfType<Scenery>().SelectMany(s => s.OccupiedCells()).Select(c => c.Position).ToHashSet();

        Assert.NotEmpty(map.Piles);
        Assert.All(map.Piles, pile =>
        {
            Assert.Contains(Around(pile.Mouth), map.Paths.Contains);
            Assert.DoesNotContain(pile.Mouth, scenery);
            Assert.True(ObstacleFiller.Kept(map, pile.Mouth));
        });
        foreach (var zone in map.Piles.GroupBy(p => p.Zone))
        {
            var spacing = TreasurePlacer.PileSpacing(TreasurePlacer.TotalDensity(template.Zones[zone.Key], map.Layout.Tiles(template.RollZone(zone.Key)).Count()));
            var mouths = zone.Select(p => p.Mouth).ToList();
            Assert.All(mouths.SelectMany((a, i) => mouths.Skip(i + 1).Select(b => (a, b))).Where(m => m.a.Level == m.b.Level),
                m => Assert.True(Chebyshev(m.a, m.b) >= spacing, $"{key}: mouths {m.a} and {m.b} closer than {spacing}"));
        }

        var measured = MapDensity.Measure(map);
        for (var zone = 0; zone < measured.Count; zone++)
        {
            Assert.Equal(ObstacleFiller.Fillable(map, zone).Count + scenery.Count(c => map.Layout.ZoneAt(c.X, c.Y, c.Level) == zone), measured[zone].Fillable);
        }
    }

    [Theory]
    [InlineData("mirror-duel", 96, 1UL)]
    [InlineData("twin-vales-small", 72, 3UL)]
    [InlineData("ffa-4", 96, 2UL)]
    public void MirroredZones_GetTheSamePiles(string key, int size, ulong seed)
    {
        var template = BuiltInTemplates.Find(key)!;
        var map = MapGenerator.Generate(template, size, seed);
        string Piles(int zone) => string.Join(";", map.Piles.Where(p => p.Zone == zone).OrderBy(p => p.Value)
            .Select(p => $"{p.Value}:{p.Guard is not null}:{string.Join(",", Objects(map, p).Select(o => o.Definition.Id).Order(StringComparer.Ordinal))}"));

        var mirror = template.MirrorOf();
        var compared = 0;
        for (var zone = 0; zone < template.Zones.Count; zone++)
        {
            if (mirror[zone] != zone && template.Zones[zone].Treasure.Count > 0)
            {
                Assert.Equal(Piles(zone), Piles(mirror[zone]));
                compared++;
            }
        }

        Assert.True(compared > 0);
    }

    [Fact]
    public void ADenseBandsZone_PacksItsPilesCloser_AndPlacesThemAll()
    {
        var duel = BuiltInTemplates.Find("duel")!;
        var template = WithDensity(duel, ObstacleDensity.Normal) with
        {
            Zones = [.. WithDensity(duel, ObstacleDensity.Normal).Zones.Select(z => z.Id == "centre" ? z with { Treasure = [new TreasureBand(500, 3000, Density: 9), new TreasureBand(3000, 6000, Density: 6), new TreasureBand(10000, 15000, Density: 1)] } : z)],
        };
        var centre = template.Zones.ToList().FindIndex(z => z.Id == "centre");

        var map = MapGenerator.Generate(template, 96, 2);

        var tiles = map.Layout.Tiles(centre).Count();
        Assert.Equal(2, TreasurePlacer.PileSpacing(TreasurePlacer.TotalDensity(template.Zones[centre], tiles)));
        Assert.Equal(template.Zones[centre].Treasure.Sum(b => b.Piles(tiles)), map.Piles.Count(p => p.Zone == centre));
        Assert.DoesNotContain(map.Problems, p => p.Contains("treasure", StringComparison.Ordinal));
    }

    /// <summary>Bands far denser than the shipped ones (about HoMM3's d9 / d6 / d1), added to every zone.</summary>
    private static MapTemplate Stressed(MapTemplate template, ObstacleDensity density) => WithDensity(template, density) with
    {
        Zones = [.. WithDensity(template, density).Zones.Select(z => z with { Treasure = [.. z.Treasure, new TreasureBand(500, 3000, Density: 10), new TreasureBand(3000, 9000, Density: 5)], Monsters = MonsterStrength.Strong })],
    };

    /// <summary>The cases where piles under dense bands once cut ground off: a start town from the others, obelisks from everyone.</summary>
    public static TheoryData<string, int, ulong, ObstacleDensity> StressedMaps => new()
    {
        { "ffa-4", 160, 1UL, ObstacleDensity.Dense }, { "duel", 72, 3UL, ObstacleDensity.Sparse }, { "2v2", 96, 3UL, ObstacleDensity.Normal },
        { "ffa-8", 128, 5UL, ObstacleDensity.Normal },
    };

    [Theory]
    [MemberData(nameof(StressedMaps))]
    public void DenseBands_CutNoGroundOff_AndKeepTheSealsWithinTheObstacleShare(string key, int size, ulong seed, ObstacleDensity density)
    {
        var template = Stressed(BuiltInTemplates.Find(key)!, density);
        var map = MapGenerator.Generate(template, size, seed);

        Assert.DoesNotContain(map.Problems, p => p.Contains("cannot be walked to", StringComparison.Ordinal) || p.Contains("cannot walk to", StringComparison.Ordinal));
        var walked = Walk(map, new HashSet<MapPosition>());
        Assert.All(map.Objects.Where(o => o.Kind is MapObjectKind.Obelisk || map.TreasureValues.ContainsKey(o.Id)), o => Assert.Contains(o.VisitPosition, walked));

        // Before each pile the seals may take the zone's obstacle share of the ground still fillable; the piles after it take ground too, so in
        // the end the seals may stand a little above the share (12 points at these bands; they took up to 64 % before the budget). An unsealed
        // pile's guard on the mouth still guards it.
        var share = ObstacleFiller.SharePerMille(density) / 1000.0;
        foreach (var zone in MapDensity.Measure(map).Select((d, i) => (d, i)).Where(z => z.d.Fillable > 0))
        {
            var seals = map.Piles.Where(p => p.Zone == zone.i).Sum(p => p.Seal.Count);
            Assert.True(seals <= zone.d.Fillable * (share + 0.12), $"{key} zone {zone.i}: {seals} seals of {zone.d.Fillable} fillable tiles");
        }

        Assert.All(map.Piles.Where(p => p.Guard is not null), pile => Assert.All(Objects(map, pile), o => Assert.Equal(1, Chebyshev(o.VisitPosition, pile.Mouth))));
    }

    /// <summary>The tiles walked to from the start towns over open ground, through guards but not over <paramref name="shut"/>, by gates and portals.</summary>
    private static HashSet<MapPosition> Walk(GeneratedMap map, IReadOnlySet<MapPosition> shut)
    {
        var blocked = map.Objects.SelectMany(o => o.OccupiedCells()).Where(c => c.Cell == FootprintCell.Blocked).Select(c => c.Position).ToHashSet();
        var byId = map.Objects.ToDictionary(o => o.Id);
        var teleports = map.Objects.Where(o => o.Footprint.HasVisit && o.TeleportTarget is { } t && byId.ContainsKey(t))
            .ToDictionary(o => o.VisitPosition, o => byId[o.TeleportTarget!.Value].VisitPosition);
        bool Open(MapPosition p) => map.Map.Contains(p) && map.Map.GetTerrain(p) != TerrainPainter.WallTerrain && map.Terrains.IsPassable(map.Map.GetTerrain(p))
                                    && !blocked.Contains(p) && !shut.Contains(p);
        var starts = map.Towns.Where(t => t.Slot is not null).Select(t => t.Town.VisitPosition).ToList();
        var seen = starts.ToHashSet();
        var queue = new Queue<MapPosition>(starts);
        while (queue.TryDequeue(out var at))
        {
            foreach (var next in Around(at).Where(n => Open(n) && seen.Add(n)))
            {
                queue.Enqueue(teleports.TryGetValue(next, out var exit) && seen.Add(exit) ? exit : next);
            }
        }

        return seen;
    }
}
