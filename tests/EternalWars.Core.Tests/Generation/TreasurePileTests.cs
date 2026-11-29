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
        // Past the zone's obstacle share a guarded pile is left unsealed (ADR-418): its guard on the mouth still guards every entrance.
        var sealed_ = guarded.Where(p => p.Seal.Count > 0).ToList();
        Assert.True(sealed_.Count * 2 >= guarded.Count, $"{key} seed {seed}: {sealed_.Count} of {guarded.Count} guarded piles sealed");
        foreach (var pile in guarded)
        {
            var cells = Objects(map, pile).SelectMany(o => o.OccupiedCells()).Select(c => c.Position).ToHashSet();
            var guard = map.Objects.Single(o => o.Id == pile.Guard);
            Assert.Equal(pile.Mouth, guard.Position);
            Assert.Equal(GuardMode.Area, ((MonsterGuard)guard).Mode);
            Assert.All(Objects(map, pile), o =>
            {
                Assert.Equal(1, Chebyshev(o.VisitPosition, pile.Mouth));
                if (pile.Seal.Count > 0)
                {
                    Assert.All(Around(o.VisitPosition), t => Assert.True(t == pile.Mouth || cells.Contains(t) || Closed(t), $"{key} seed {seed}: {t} beside the {o.Definition.Name} at {o.VisitPosition} is open"));
                }
            });
        }

        // Walking from the starts with every guarded mouth shut reaches no sealed pile, though every pile is reached past its guard.
        var shut = guarded.Select(p => p.Mouth).ToHashSet();
        var past = Walk(map, new HashSet<MapPosition>());
        var without = Walk(map, shut);
        Assert.All(sealed_, pile => Assert.All(Objects(map, pile), o => Assert.DoesNotContain(o.VisitPosition, without)));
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
    public void MirroredZones_GetTheSamePiles(string key, int size, ulong seed) => AssertMirroredPilesAlike(BuiltInTemplates.Find(key)!, size, seed);

    /// <summary>
    /// Rich bands bring Seer's Huts, also in a zone that is its own image (a hub): its quest artifact goes to a zone whose mirror cycle fits, so
    /// the images still get the same piles (ADR-419). Where a pile does not fit whole, or a band runs out of room, the images do as the first
    /// zone of their cycle did, even on ground that is not an exact image (ADR-424).
    /// </summary>
    [Theory]
    [InlineData("ffa-4", 96, 1UL)]
    [InlineData("mirror-duel", 96, 1UL)]
    [InlineData("mirror-duel", 72, 1UL)] // the images have less room: they stop where the first zone stopped
    [InlineData("ffa-8", 128, 3UL)] // a pile placed as one object in the first zone is one object in its images too
    [InlineData("deep-roots", 128, 1UL)] // a quarter turn, the core its own image
    public void MirroredZones_GetTheSamePiles_WithSeersHutsInZonesOfTheirOwnImage(string key, int size, ulong seed)
    {
        var shipped = BuiltInTemplates.Find(key)!;
        var template = shipped with { Zones = [.. shipped.Zones.Select(z => z with { Treasure = [.. z.Treasure, new TreasureBand(3000, 9000, Density: 4)] })] };

        var map = AssertMirroredPilesAlike(template, size, seed);

        Assert.Contains(map.Objects, o => o is QuestSite);
    }

    /// <summary>
    /// The first zone of a mirror cycle runs out of room for a band (piles too many for the zone): its images stop at the same pile after the
    /// same draws, so the next band's piles are alike too (ADR-424).
    /// </summary>
    [Theory]
    [InlineData(1UL)]
    [InlineData(2UL)]
    public void MirroredZones_DrawAlike_AfterTheFirstZoneRunsOutOfRoom(ulong seed)
    {
        var shipped = BuiltInTemplates.Find("mirror-duel")!;
        var template = shipped with
        {
            Zones = [.. shipped.Zones.Select(z => z.Type == ZoneType.Treasure
                ? z with { Treasure = [new TreasureBand(6000, 7000, Density: 40), new TreasureBand(100, 300, Density: 6)] } : z)],
        };

        var map = AssertMirroredPilesAlike(template, 72, seed);

        Assert.Contains(map.Problems, p => p.Contains("no room", StringComparison.Ordinal));
    }

    private static GeneratedMap AssertMirroredPilesAlike(MapTemplate template, int size, ulong seed)
    {
        var map = MapGenerator.Generate(template, size, seed);
        string Piles(int zone) => string.Join(";", map.Piles.Where(p => p.Zone == zone).OrderBy(p => p.Value)
            .Select(p => $"{p.Value}:{p.Guard is not null}:{string.Join(",", Objects(map, p).Select(o => o.Definition.Id).Order(StringComparer.Ordinal))}"));

        var mirror = template.MirrorOf();
        var compared = 0;
        for (var zone = 0; zone < template.Zones.Count; zone++)
        {
            if (mirror[zone] != zone && template.Zones[zone].Treasure.Count > 0)
            {
                // Alike, or an image (not its cycle's first zone, where the images stop alike) that has no room for a pile its first zone
                // placed says so (the attempt is not clean, so another is made).
                bool ImageOutOfRoom(int z) => template.RollZone(z) != z
                    && map.Problems.Any(p => p.StartsWith($"Zone '{template.Zones[z].Id}': no room", StringComparison.Ordinal));
                Assert.True(Piles(zone) == Piles(mirror[zone]) || ImageOutOfRoom(zone) || ImageOutOfRoom(mirror[zone]),
                    $"{template.Zones[zone].Id} and {template.Zones[mirror[zone]].Id} differ silently");
                compared++;
            }
        }

        Assert.True(compared > 0);
        return map;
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

    /// <summary>Bands about twice as dense as the shipped ones (HoMM3's richest), in every zone instead of its own.</summary>
    private static MapTemplate Stressed(MapTemplate template, ObstacleDensity density) => WithDensity(template, density) with
    {
        Zones = [.. WithDensity(template, density).Zones.Select(z => z with { Treasure = [new TreasureBand(500, 3000, Density: 10), new TreasureBand(3000, 9000, Density: 5)], Monsters = MonsterStrength.Strong })],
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
