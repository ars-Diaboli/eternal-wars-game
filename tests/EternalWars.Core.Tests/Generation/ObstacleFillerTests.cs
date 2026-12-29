using EternalWars.Core.Data.Templates;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Generation;

namespace EternalWars.Core.Tests.Generation;

/// <summary>Free paths (<see cref="ZonePaths"/>), towns' clearings and the obstacle fill (<see cref="ObstacleFiller"/>, ADR-416).</summary>
public class ObstacleFillerTests
{
    private static MapTemplate Shipped(string key) => BuiltInTemplates.Find(key)!;

    [Fact]
    public void AuthoredFieldsAndVillagesDoNotChangeTheSeededPool()
    {
        var catalog = MapObjectCatalog.Default;
        var pieces = new SceneryPieces(new AdventureMap(1, 1), catalog, 1);
        Assert.DoesNotContain(catalog.Get("scenery.farmyard.harvest-wheat"), pieces.Definitions);
        Assert.DoesNotContain(catalog.Get("scenery.hamlet.faction-haven"), pieces.Definitions);
        Assert.DoesNotContain(catalog.Get("scenery.mountain.authored-arete"), pieces.Definitions);
        Assert.DoesNotContain(catalog.Get("scenery.relic.authored-stag"), pieces.Definitions);
        Assert.DoesNotContain(catalog.Get("scenery.ruins.authored-dryland-citadel"), pieces.Definitions);
        Assert.DoesNotContain(catalog.Get("scenery.blight.authored-forsaken-roses"), pieces.Definitions);
        Assert.DoesNotContain(catalog.Get("scenery.relic.authored-fell-polygon"), pieces.Definitions);
        Assert.Contains(catalog.Get("scenery.farmyard.hay-hurdle"), pieces.Definitions);
        Assert.Contains(catalog.Get("scenery.hamlet.hearth-cottage"), pieces.Definitions);
        Assert.Contains(catalog.Get("scenery.hamlet.village-oven"), pieces.Definitions);
    }

    [Theory]
    [InlineData(RuralScenery.Oven, "scenery.hamlet.hearth-cottage", "scenery.rock.medium")]
    [InlineData(RuralScenery.Rick, "scenery.hamlet.hay-barn", "scenery.rock.small")]
    public void WorkingPropsTradeOnlyMatchingCellsAndDoNotRepeatAcrossTheLane(string prop, string roof, string stone)
    {
        var template = Shipped("duel");
        var map = GeneratedMap.From(TerrainPainter.Paint(template, ZoneLayouter.Layout(template, 96, 2), 2));
        Scenery Add(string id, int x, int y)
        {
            var item = map.Add(new Scenery(map.NextId(), map.Definition(id), new MapPosition(x, y)));
            foreach (var (position, _) in item.OccupiedCells()) map.Map.SetTerrain(position, TerrainType.Grass);
            return item;
        }

        Add(roof, 12, 12);
        var target = Add(stone, 12, 16);
        Add(prop, 12, 23);
        Add(prop, 15, 23);
        Add(stone, 14, 16);
        var well = Add("scenery.farmyard.well-sweep", 12, 26);
        var cells = map.Objects.SelectMany(o => o.OccupiedCells()).ToArray();

        RuralScenery.Arrange(map);

        Assert.Equal(target.Id, Assert.Single(map.Objects, o => o.Definition.Id == prop).Id);
        Assert.Equal(cells, map.Objects.SelectMany(o => o.OccupiedCells()).ToArray());
        Assert.Contains(well, map.Objects);
    }

    [Fact]
    public void AStrawStackDoesNotJustifyAnOvenOrAnotherStack()
    {
        var rick = MapObjectCatalog.Default.Get(RuralScenery.Rick);
        Assert.False(RuralScenery.Supports(RuralScenery.Oven, rick));
        Assert.False(RuralScenery.Supports(RuralScenery.Rick, rick));
    }

    [Fact]
    public void QuarryUsesTheExistingMineAndRejectsAnIsolatedAccent()
    {
        var template = Shipped("duel");
        var layout = ZoneLayouter.Layout(template, 96, 2);
        var map = GeneratedMap.From(TerrainPainter.Paint(template, layout, 2));
        var origin = new MapPosition(45, 45);
        var mine = map.Add(new Mine(map.NextId(), map.Definition("mine.ore"), origin));
        var zone = ZoneOf(map, mine.VisitPosition);
        var groups = new SettlementGroups(map, new SeedStreams(2));
        var scenery = new SceneryPieces(map.Map, map.Content.Objects, 2);
        var near = new SceneryNeighbourhood();
        var pieces = new List<Scenery>();
        var free = new HashSet<MapPosition>();
        foreach (var p in map.Map.Positions(0))
        {
            if (Math.Abs(p.X - origin.X) > 10 || Math.Abs(p.Y - origin.Y) > 10) continue;
            map.Map.SetTerrain(p, TerrainType.Highlands);
            free.Add(p);
        }

        free.ExceptWith(mine.OccupiedCells().Select(c => c.Position));
        var before = free.ToHashSet();
        Assert.Equal(0, groups.Place(zone, 11, scenery, near, pieces, free));
        Assert.Equal(before, free);
        Assert.Empty(pieces);
        var used = groups.Place(zone, 18, scenery, near, pieces, free);
        Assert.InRange(used, 2, 18);
        Assert.Equal(used, before.Count - free.Count);
        Assert.Contains(pieces, p => p.Definition.Id == "scenery.hamlet.charcoal-hut");
        Assert.Same(mine, Assert.Single(map.Objects.OfType<Mine>()));
        Assert.All(pieces, piece => Assert.All(piece.OccupiedCells(), cell => Assert.True(before.Remove(cell.Position))));
        Assert.Equal(before, free);
    }

    private static MapTemplate WithDensity(MapTemplate template, ObstacleDensity density) =>
        template with { Zones = [.. template.Zones.Select(z => z with { Obstacles = density })] };

    private static int ZoneOf(GeneratedMap map, MapPosition p) => map.Layout.ZoneAt(p.X, p.Y, p.Level);

    /// <summary>The map's bodies of deep water, each its tiles joined edge to edge.</summary>
    private static List<List<MapPosition>> WaterBodiesOf(AdventureMap map)
    {
        var seen = new HashSet<MapPosition>();
        var bodies = new List<List<MapPosition>>();
        foreach (var start in Enumerable.Range(0, map.Levels).SelectMany(map.Positions).Where(p => map.GetTerrain(p) == TerrainType.Water && !seen.Contains(p)))
        {
            if (!seen.Add(start))
            {
                continue;
            }

            var body = new List<MapPosition> { start };
            for (var i = 0; i < body.Count; i++)
            {
                var p = body[i];
                foreach (var n in new[] { p with { X = p.X + 1 }, p with { X = p.X - 1 }, p with { Y = p.Y + 1 }, p with { Y = p.Y - 1 } })
                {
                    if (map.Contains(n) && map.GetTerrain(n) == TerrainType.Water && seen.Add(n))
                    {
                        body.Add(n);
                    }
                }
            }

            bodies.Add(body);
        }

        return bodies;
    }

    private static IEnumerable<MapObject> Placed(GeneratedMap map) =>
        map.Objects.Where(o => o.Kind is not (MapObjectKind.Scenery or MapObjectKind.Monster) && o.Footprint.HasVisit);

    private static HashSet<MapPosition> SceneryCells(GeneratedMap map) =>
        map.Objects.OfType<Scenery>().SelectMany(s => s.OccupiedCells()).Select(c => c.Position).ToHashSet();

    [Theory]
    [InlineData(ObstacleDensity.Sparse, 1UL)]
    [InlineData(ObstacleDensity.Dense, 2UL)]
    [InlineData(ObstacleDensity.Dense, 3UL)]
    public void ThePaths_LinkEveryEntranceAndPassageOfAZone(ObstacleDensity density, ulong seed)
    {
        var template = WithDensity(Shipped("duel"), density);
        var map = MapGenerator.Generate(template, 96, seed);
        var guards = map.Objects.Where(o => o.Kind == MapObjectKind.Monster).Select(o => o.Position).ToHashSet();

        for (var zone = 0; zone < template.Zones.Count; zone++)
        {
            // Over the paths and the guards only: no way may lead through an entrance, where a visit ends the move.
            var entrances = Placed(map).Select(o => o.VisitPosition).Where(p => ZoneOf(map, p) == zone).ToList();
            var network = map.Paths.Concat(guards).Where(p => ZoneOf(map, p) == zone).ToHashSet();
            Assert.DoesNotContain(entrances, map.Paths.Contains);
            var start = DirectionExtensions.All.Select(entrances[0].Step).First(network.Contains);
            var reached = new HashSet<MapPosition> { start };
            var queue = new Queue<MapPosition>([start]);
            while (queue.TryDequeue(out var at))
            {
                foreach (var next in DirectionExtensions.All.Select(at.Step).Where(n => network.Contains(n) && reached.Add(n)))
                {
                    queue.Enqueue(next);
                }
            }

            Assert.All(entrances, e => Assert.Contains(DirectionExtensions.All.Select(e.Step), reached.Contains));
            foreach (var passage in map.Passages.Where(p => p.Tiles.Any(t => ZoneOf(map, t) == zone)))
            {
                Assert.Contains(passage.Tiles, t => reached.Contains(t));
            }
        }
    }

    [Theory]
    [InlineData("duel", 96, 2UL)]
    [InlineData("ffa-4", 96, 2UL)]
    public void TheFiller_NeverFillsAPath_AClearing_APassage_ARoad_ARiver_OrAnObjectsCell(string key, int size, ulong seed)
    {
        var map = MapGenerator.Generate(WithDensity(Shipped(key), ObstacleDensity.Dense), size, seed);
        var scenery = SceneryCells(map);
        var others = map.Objects.Where(o => o.Kind != MapObjectKind.Scenery).SelectMany(o => o.OccupiedCells()).Select(c => c.Position).ToList();

        Assert.NotEmpty(scenery);
        Assert.NotEmpty(map.Paths);
        Assert.NotEmpty(map.Clearings);
        Assert.Empty(scenery.Intersect(map.Paths));
        Assert.Empty(scenery.Intersect(map.Clearings));
        Assert.Empty(scenery.Intersect(map.PassageTiles));
        Assert.Empty(scenery.Intersect(map.Roads));
        Assert.Empty(scenery.Intersect(map.Rivers));
        Assert.Empty(scenery.Intersect(others));
        Assert.Equal(map.Objects.OfType<Scenery>().Sum(s => s.Footprint.OccupiedCells.Count), scenery.Count); // no two pieces share a tile
        Assert.All(scenery, c => Assert.True(map.Terrains.IsPassable(map.Map.GetTerrain(c)) && map.Map.GetTerrain(c) != TerrainPainter.WallTerrain));
    }

    [Theory]
    [InlineData(1UL)]
    [InlineData(2UL)]
    [InlineData(3UL)]
    [InlineData(4UL)]
    public void OnDenseMaps_EveryObjectStaysReachableFromTheStarts(ulong seed)
    {
        foreach (var (key, shipped) in BuiltInTemplates.Keys.Zip(BuiltInTemplates.All))
        {
            var map = MapGenerator.Generate(WithDensity(shipped, ObstacleDensity.Dense), shipped.Sizes.Min(), seed);

            Assert.Empty(Unreached(map).Select(o => $"{key} seed {seed}: {o}"));
            Assert.DoesNotContain(map.Problems, p => p.Contains("walk", StringComparison.Ordinal));
        }
    }

    /// <summary>
    /// The objects no start town walks to, as <see cref="MapFairness"/> walks: around blocked cells and through guards, a visit ends the move
    /// (but for guards, piles, chests, artifacts and garrisons, which go or are fought), a gate leads to its partner.
    /// </summary>
    private static List<MapObject> Unreached(GeneratedMap map)
    {
        var blocked = map.Objects.SelectMany(o => o.OccupiedCells()).Where(c => c.Cell == FootprintCell.Blocked).Select(c => c.Position).ToHashSet();
        var byId = map.Objects.ToDictionary(o => o.Id);
        var teleports = new Dictionary<MapPosition, MapPosition>();
        var stops = new HashSet<MapPosition>();
        foreach (var o in map.Objects.Where(o => o.Footprint.HasVisit))
        {
            if (o.TeleportTarget is { } target && byId.TryGetValue(target, out var exit))
            {
                teleports[o.VisitPosition] = exit.VisitPosition;
            }
            else if (o is not (MonsterGuard or ResourcePile or TreasureChest or ArtifactPickup or MapGarrison) && o.EndsRoute)
            {
                stops.Add(o.VisitPosition);
            }
        }

        bool Open(MapPosition p) => map.Map.Contains(p) && map.Map.GetTerrain(p) != TerrainPainter.WallTerrain && map.Terrains.IsPassable(map.Map.GetTerrain(p)) && !blocked.Contains(p);
        var starts = map.Towns.Where(t => t.Slot is not null).Select(t => t.Town.VisitPosition).ToList();
        var seen = starts.ToHashSet();
        var queue = new Queue<MapPosition>(starts);
        while (queue.TryDequeue(out var at))
        {
            foreach (var next in DirectionExtensions.All.Select(at.Step).Where(n => Open(n) && seen.Add(n)))
            {
                if (teleports.TryGetValue(next, out var exit))
                {
                    if (seen.Add(exit))
                    {
                        queue.Enqueue(exit);
                    }
                }
                else if (!stops.Contains(next))
                {
                    queue.Enqueue(next);
                }
            }
        }

        return [.. Placed(map).Where(o => !seen.Contains(o.VisitPosition))];
    }

    [Fact]
    public void EveryTown_KeepsItsClearing()
    {
        var map = MapGenerator.Generate(WithDensity(Shipped("duel"), ObstacleDensity.Dense), 96, 2);
        var scenery = SceneryCells(map);

        foreach (var town in map.Towns.Select(t => t.Town))
        {
            var ring = town.OccupiedCells().SelectMany(c => Enumerable.Range(-SettlementPlacer.ClearingWidth, (2 * SettlementPlacer.ClearingWidth) + 1)
                .SelectMany(dy => Enumerable.Range(-SettlementPlacer.ClearingWidth, (2 * SettlementPlacer.ClearingWidth) + 1).Select(dx => c.Position.Offset(dx, dy))))
                .Where(t => map.Map.Contains(t) && ZoneOf(map, t) == ZoneOf(map, town.VisitPosition) && map.Map.GetTerrain(t) != TerrainPainter.WallTerrain).ToList();

            Assert.Contains(ring, map.Clearings.Contains);
            Assert.DoesNotContain(ring, scenery.Contains);
        }
    }

    [Theory]
    [InlineData(ObstacleDensity.Sparse, 25, 35)]
    [InlineData(ObstacleDensity.Normal, 45, 60)]
    [InlineData(ObstacleDensity.Dense, 65, 80)]
    public void TheObstacleDensity_IsTheShareOfTheFillableGroundUnderScenery(ObstacleDensity density, double low, double high)
    {
        var map = MapGenerator.Generate(WithDensity(Shipped("duel"), density), 96, 2);
        var zones = MapDensity.Measure(map);

        Assert.All(zones, z => Assert.InRange(z.SceneryShare, low, high));
        Assert.Contains(map.Objects.OfType<Scenery>(), s => s.Footprint.OccupiedCells.Count >= ObstacleFiller.LargePiece);
    }

    [Fact]
    public void WithoutObstacles_AZoneGetsNoPathsAndNoScenery()
    {
        var map = MapGenerator.Generate(WithDensity(Shipped("duel"), ObstacleDensity.None), 96, 2);

        Assert.Empty(map.Objects.OfType<Scenery>());
        Assert.Empty(map.Paths);
    }

    [Fact]
    public void WoodedGround_IsFilledMoreThanSand()
    {
        var map = MapGenerator.Generate(WithDensity(Shipped("duel"), ObstacleDensity.None), 96, 2);
        var tiles = ObstacleFiller.Fillable(map, 0).Take(1000).ToList();
        int On(TerrainType terrain)
        {
            tiles.ForEach(t => map.Map.SetTerrain(t, terrain));
            return ObstacleFiller.Target(map, tiles, ObstacleDensity.Normal);
        }

        Assert.Equal(1000 * 525 * 110 / 100 / 1000, On(TerrainType.ForestFloor)); // 110 % of 52.5 %
        Assert.True(On(TerrainType.ForestFloor) > On(TerrainType.Highlands));
        Assert.True(On(TerrainType.Highlands) > On(TerrainType.Dirt));
        Assert.True(On(TerrainType.Dirt) > On(TerrainType.Sand));
        Assert.Equal(0, ObstacleFiller.Target(map, tiles, ObstacleDensity.None));
    }

    [Theory]
    [InlineData("ffa-4", 96, 2UL)]
    [InlineData("mirror-duel", 72, 3UL)]
    public void MirroredZones_AreFilledAlike(string key, int size, ulong seed)
    {
        var template = WithDensity(Shipped(key), ObstacleDensity.Normal);
        var map = MapGenerator.Generate(template, size, seed);
        var scenery = SceneryCells(map);
        var layout = map.Layout;
        var density = MapDensity.Measure(map);

        for (var zone = 0; zone < template.Zones.Count; zone++)
        {
            var source = template.RollZone(zone);
            if (source == zone || layout.MirrorSteps(zone) == 0)
            {
                continue;
            }

            var mine = scenery.Where(c => ZoneOf(map, c) == source).ToList();
            var images = mine.Select(c =>
            {
                var (x, y) = (c.X, c.Y);
                for (var step = 0; step < layout.MirrorSteps(zone); step++)
                {
                    (x, y) = ZoneLayout.Image(layout.Symmetry, x, y, layout.Size);
                }

                return new MapPosition(x, y, c.Level);
            }).ToList();
            // The objects of a mirrored zone need not be exact images (their footprints are not mirrored), so the paths and the
            // fillable ground differ a little: the share filled is the same, and many pieces are the source's, copied (fewer as the zones
            // fill with piles by density, ADR-422: over two fifths of the cells). A start zone's image has its own town's terrain, whose share
            // differs (ADR-555: at most 4.0 points over seeds 2–9 of both templates, before the nature rows 3.8; a point's margin).
            Assert.InRange(density[zone].SceneryShare, density[source].SceneryShare - 5, density[source].SceneryShare + 5);
            Assert.True(images.Count(scenery.Contains) * 5 >= mine.Count * 2, $"{template.Zones[zone].Id}: {images.Count(scenery.Contains)} of {mine.Count} cells mirrored");
        }
    }

    /// <summary>
    /// An image's paths, objects and (in start zones) terrain are not exact images, yet it keeps its first zone's look (ADR-425): a piece that
    /// does not fit lies as near as it can, as a piece made for the image's ground where the terrain differs, so the large pieces and the
    /// number of pieces stay close to the first zone's. The maps have towns drawn per slot, as Generate many does, so the starts' terrains differ.
    /// </summary>
    [Theory]
    [InlineData("deep-roots", 128, 1UL)]
    [InlineData("deep-roots", 160, 2UL)]
    [InlineData("ffa-4", 96, 3UL)]
    [InlineData("mirror-duel", 96, 1UL)]
    public void MirroredZones_KeepTheirLargePieces_AndAboutTheirNumberOfPieces(string key, int size, ulong seed)
    {
        var template = Shipped(key);
        var map = TemplateBatch.Generate(template, size, seed).Generation.Map;
        var layout = map.Layout;
        // Ponds and lakes become water (ADR-478): each body of water counts as the piece it was.
        var pieces = map.Objects.OfType<Scenery>().Select(s => (Zone: ZoneOf(map, s.Position), Cells: s.OccupiedCells().Count()))
            .Concat(WaterBodiesOf(map.Map).Select(body => (Zone: ZoneOf(map, body[0]), Cells: body.Count))).ToList();
        int Large(int zone) => pieces.Count(p => p.Zone == zone && p.Cells >= ObstacleFiller.LargePiece);
        int All(int zone) => pieces.Count(p => p.Zone == zone);
        // Some grounds have no large kind (dirt, for one), or only one a fill lays a few of (shallow water's fisher stilts, ADR-560): a start of
        // such a town's terrain has small pieces where its first zone's landmarks are.
        var large = new SceneryPieces(map.Map, map.Content.Objects, seed).Definitions
            .Where(d => d.Footprint.OccupiedCells.Count >= ObstacleFiller.LargePiece
            && SceneryPlacer.MostOf(SceneryPlacer.KindOf(d)) == int.MaxValue).ToList();
        bool HasLargeKinds(int zone) => map.Layout.Tiles(zone).GroupBy(t => map.Map.GetTerrain(new MapPosition(t.X, t.Y, t.Level)))
            .MaxBy(g => g.Count()) is { } main && large.Any(d => d.Terrains.Contains(main.Key));

        var compared = 0;
        for (var zone = 0; zone < template.Zones.Count; zone++)
        {
            var source = template.RollZone(zone);
            if (source == zone || layout.MirrorSteps(zone) == 0 || Large(source) < 5 || !HasLargeKinds(zone))
            {
                continue;
            }

            Assert.True(Large(zone) * 4 >= Large(source) * 3, $"{template.Zones[zone].Id}: {Large(zone)} large pieces, its first zone {Large(source)}");
            Assert.True(All(zone) * 2 <= All(source) * 3, $"{template.Zones[zone].Id}: {All(zone)} pieces, its first zone {All(source)}");
            compared++;
        }

        Assert.True(compared > 0);
    }

    [Fact]
    public void ThePieces_AreCopiedTurned_SoTheyLieAsTheImage()
    {
        var wood = MapObjectCatalog.Default.Get("scenery.tree.wood"); // BBB/BB.
        var cells = new[] { new MapPosition(10, 5), new MapPosition(9, 5), new MapPosition(8, 5), new MapPosition(10, 6), new MapPosition(9, 6) }; // mirrored left to right

        var (orientation, topLeft) = ObstacleFiller.Lying(wood, cells)!.Value;

        Assert.Equal(new MapPosition(8, 5), topLeft);
        Assert.Equal(cells.ToHashSet(), new Scenery(default, wood, topLeft, orientation).OccupiedCells().Select(c => c.Position).ToHashSet());
        Assert.Null(ObstacleFiller.Lying(wood, [new MapPosition(0, 0), new MapPosition(5, 5)]));
    }

    [Fact]
    public void TheSameSeed_GivesTheSamePathsAndScenery()
    {
        string Describe(GeneratedMap m) =>
            string.Join(';', m.Objects.OfType<Scenery>().Select(s => $"{s.Definition.Id}@{s.Position}/{s.Orientation}")) + "|" + string.Join(';', m.Paths.OrderBy(p => p.Level).ThenBy(p => p.Y).ThenBy(p => p.X));

        var template = WithDensity(Shipped("ffa-4"), ObstacleDensity.Normal);

        Assert.Equal(Describe(MapGenerator.Generate(template, 96, 5)), Describe(MapGenerator.Generate(template, 96, 5)));
        Assert.NotEqual(Describe(MapGenerator.Generate(template, 96, 5)), Describe(MapGenerator.Generate(template, 96, 6)));
    }

    [Fact]
    public void TheDensity_LeavesThePathsAndClearingsOutOfTheFillableGround()
    {
        var map = MapGenerator.Generate(WithDensity(Shipped("duel"), ObstacleDensity.Normal), 96, 2);
        var zones = MapDensity.Measure(map);
        var scenery = SceneryCells(map);

        for (var zone = 0; zone < zones.Count; zone++)
        {
            Assert.Equal(ObstacleFiller.Fillable(map, zone).Count + scenery.Count(c => ZoneOf(map, c) == zone), zones[zone].Fillable);
        }
    }

    [Fact]
    public void ADense192Map_PlacesMoreThanAThousandObstacles()
    {
        var template = WithDensity(Shipped("ffa-8"), ObstacleDensity.Dense);

        var map = MapGenerator.Generate(template, 192, 1);

        Assert.True(map.Objects.OfType<Scenery>().Count() > 1000);
    }
}
