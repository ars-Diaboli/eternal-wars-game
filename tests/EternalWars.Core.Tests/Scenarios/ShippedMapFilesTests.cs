using EternalWars.Core.Data.Maps;
using EternalWars.Core.Domain.Analysis;
using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Decisions;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.MapEvents;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Players;
using EternalWars.Core.Domain.Scenarios;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Generation;

namespace EternalWars.Core.Tests.Scenarios;

/// <summary>
/// What every map file that ships with the game promises (ADR-759): it loads in the current format, has no problem the editor would name, leads every
/// hero to everything on it, treats its starts alike and is as full of sites and scenery as the others. A new file in <c>src/Core/data/maps</c> is
/// held to the same by being there.
/// </summary>
public class ShippedMapFilesTests
{
    public static TheoryData<string> Keys => [.. BuiltInMaps.All.Select(m => m.Key)];

    private static GameState Create(string key) => BuiltInMaps.Find(key)!.Create();

    [Fact]
    public void TheShippedMaps_TeachEverySchoolAndWarcryLevel()
    {
        var schools = BuiltInSkills.Schools.Keys.SelectMany(school =>
            Enumerable.Range(1, ShrineRules.Levels).Select(level => BuiltInMapObjects.ShrineId(level, school))).ToHashSet();
        var warcries = Enumerable.Range(1, ShrineRules.Levels).Select(BuiltInMapObjects.WarcrySiteId).ToHashSet();
        var expected = schools.Union(warcries).ToHashSet();
        var found = new HashSet<string>();
        foreach (var map in BuiltInMaps.All)
        {
            var sites = map.Load().Objects.OfType<ShrineDocument>().ToList();
            var kinds = sites.Select(site => site.Definition).ToHashSet();
            Assert.True(kinds.Overlaps(schools) && kinds.Overlaps(warcries), map.Key);
            Assert.All(sites, site => Assert.Null(site.Spell));
            found.UnionWith(kinds);
        }

        Assert.Equal(expected, found);
    }

    [Fact]
    public void TheSilentMoot_CanBeDeclinedAndPaysOnceAfterWinning()
    {
        var stones = Create("the-singing-stones");
        var marker = Assert.Single(stones.Objects.OfType<CombatPlace>());
        var tile = marker.Position.Step(Direction.South);
        var challenge = stones.MapEvents.Set.Find(stones.MapEvents.Cells[tile])!;
        Assert.All(stones.Heroes, h => Assert.True(MapConnectivity.Reachable(stones, h.Position).Contains(tile)));

        // Play the shipped event on a short approach with a known army.
        var state = TestWorld.Create(".....", "A....", "....B");
        TestWorld.Add<CombatPlace>(state, BuiltInMapObjects.CombatPlace, 1, 0);
        state.GetHero(TestWorld.A).Army.Set(0, new CreatureStack(BuiltInCreatures.Footman, 200));
        state.Setup.SetMapEvents(new MapEventSet { Events = [challenge], Cells = [new EventCell(1, 1, 0, challenge.Name)] });
        var session = TestWorld.Start(state);
        var player = state.GetPlayer(TestWorld.Blue);
        var gold = player.Resources.Gold;
        session.Step(TestWorld.A, Direction.East);
        Assert.IsType<MapEventDecision>(state.PendingDecision);
        session.Execute(new AnswerMapEventCommand(player.Id, 1)).ThrowIfRejected();
        Assert.Null(state.PendingDecision);
        Assert.Equal(gold, player.Resources.Gold);

        session.Step(TestWorld.A, Direction.West);
        session.Step(TestWorld.A, Direction.East);
        session.Execute(new AnswerMapEventCommand(player.Id, 0)).ThrowIfRejected();
        Assert.IsType<BattleDecision>(state.PendingDecision);
        Assert.Equal(gold, player.Resources.Gold);
        session.AutoResolve();
        Assert.Equal(gold + 2000, player.Resources.Gold);
        Assert.Empty(state.MapEvents.Cells);
    }

    [Fact]
    public void TheShippedFiles_ShowEveryColourAndResourceAndBothGarrisonLayouts()
    {
        var sites = BuiltInMaps.All.SelectMany(m => m.Load().Objects).Select(o => o.Definition).ToHashSet();
        foreach (var colour in Enum.GetValues<ObjectColour>())
        {
            foreach (var family in new[] { BuiltInMapObjects.KeymasterTent, BuiltInMapObjects.BorderGate, BuiltInMapObjects.MagiWindow, BuiltInMapObjects.MagiEye })
            {
                Assert.Contains(BuiltInMapObjects.ColouredId(family, colour), sites);
            }
        }

        foreach (var resource in Enum.GetValues<ResourceType>())
        {
            Assert.Contains(DepositRules.Id(resource), sites);
            Assert.Contains(BuiltInMapObjects.AbandonedMineId(resource), sites);
        }

        Assert.Subset(sites, new HashSet<string> { BuiltInMapObjects.Garrison, BuiltInMapObjects.VerticalGarrison, BuiltInMapObjects.OneWayMonolithEntrance,
            BuiltInMapObjects.OneWayMonolithExit, BuiltInMapObjects.QuestGate, BuiltInMapObjects.TownGate, BuiltInMapObjects.CombatPlace,
            BuiltInMapObjects.AstrologersTower });
    }

    [Theory]
    [MemberData(nameof(Keys))]
    public void TheSpecialSites_HavePartnersAndDefenders(string key)
    {
        var state = Create(key);
        var windows = state.Objects.OfType<MagiWindow>().Select(w => w.Colour).ToHashSet();
        Assert.Equal(windows, state.Objects.OfType<MagiEye>().Select(e => e.Colour).ToHashSet());
        var tents = state.Objects.OfType<KeymasterTent>().Select(t => t.Colour).ToHashSet();
        Assert.Equal(tents, state.Objects.OfType<BorderPost>().Select(g => g.Colour).ToHashSet());
        Assert.All(state.Objects.OfType<MapGarrison>().Where(g => g.Owner is null), g => Assert.False(g.Troops.IsEmpty));
        var exits = state.Objects.OfType<OneWayGateExit>().Select(e => e.Id).ToHashSet();
        Assert.Equal(exits, state.Objects.OfType<OneWayGateEntrance>().Select(e => e.Exit!.Value).ToHashSet());
        Assert.All(state.Objects.OfType<QuestSite>().Where(q => q.IsBarrier), q => Assert.NotNull(q.Quest));
    }

    [Theory]
    [MemberData(nameof(Keys))]
    public void ClosedGatesAndUndiscoveredPortals_LeaveTentsAndTownsReachable(string key)
    {
        var map = BuiltInMaps.Find(key)!.Load();
        if (!map.Objects.Any(o => IsGate(o) || o is GateEntranceDocument)) return;

        // Use the ordinary connectivity flood with impassable stops of the same shapes.
        // A garrison ends a route at its centre. An obelisk cannot teleport a hero.
        var closed = MapConverter.ToGameState(map with { Objects = [.. map.Objects.Select(Close)] });
        foreach (var hero in closed.Heroes)
        {
            var reached = MapConnectivity.Reachable(closed, hero.Position);
            foreach (var site in closed.Objects.Where(o => o is Town or KeymasterTent or OneWayGateExit))
            {
                Assert.True(reached.Contains(site.VisitPosition), $"{hero.Id} cannot reach {site.Label} without the shortcut.");
            }
        }

        static bool IsGate(MapObjectDocument o) => o.Definition == BuiltInMapObjects.QuestGate ||
            o.Definition.StartsWith(BuiltInMapObjects.BorderGate + ".", StringComparison.Ordinal);

        static MapObjectDocument Close(MapObjectDocument o) => o switch
        {
            _ when IsGate(o) => new GarrisonDocument { Definition = BuiltInMapObjects.Garrison, Id = o.Id, X = o.X, Y = o.Y, Level = o.Level, Turns = o.Turns },
            GateEntranceDocument => new ObeliskDocument { Definition = BuiltInMapObjects.Obelisk, Id = o.Id, X = o.X, Y = o.Y, Level = o.Level },
            _ => o,
        };
    }

    [Fact]
    public void TheShippedMaps_HaveNamesOfTheirOwn_AndDifferInSize()
    {
        var names = BuiltInMaps.All.Select(m => m.Name).Concat(SampleMaps.All.Select(m => m.Name)).Append(DemoScenario.Name).ToList();

        Assert.True(BuiltInMaps.All.Count >= 16);
        Assert.Equal(names.Count, names.Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.True(BuiltInMaps.All.Select(m => (m.Summary.Width, m.Summary.Height)).Distinct().Count() >= 12);
        Assert.All(BuiltInMaps.All, m => Assert.False(string.IsNullOrWhiteSpace(m.Description)));
    }

    [Fact]
    public void AShippedMap_IsFoundByItsFileAndByItsName()
    {
        foreach (var map in BuiltInMaps.All)
        {
            Assert.Same(map, BuiltInMaps.Find(map.Key));
            Assert.Same(map, BuiltInMaps.Find(map.Name.ToUpperInvariant()));
        }

        Assert.Null(BuiltInMaps.Find("no such map"));
    }

    /// <summary>
    /// Flags, towns and heroes are drawn in the player's colour, so a player called Yellow is yellow; and a name that is its number's colour's follows
    /// the colour chosen for a new game (<see cref="Player.Colour"/>).
    /// </summary>
    [Fact]
    public void APlayerNamedAfterAColour_IsDrawnInIt()
    {
        var maps = BuiltInMaps.All.Select(m => (m.Name, State: m.Create())).Concat(SampleMaps.All.Select(m => (m.Name, State: m.Create(null))))
            .Concat(BorderWatchCampaign.Maps.Select(m => (Name: m, State: BorderWatchCampaign.CreateMap(m)))).Append((DemoScenario.Name, State: DemoScenario.Create()));
        var wrong = maps.SelectMany(m => m.State.Players.Where(p => Player.ColourNames.Contains(p.Name) && Player.ColourNames[p.Colour] != p.Name)
            .Select(p => $"{m.Name}: {p.Name} is {Player.ColourNames[p.Colour]}"));

        Assert.Empty(wrong);
    }

    /// <summary>Written as the editor would write it, so that saving one there changes only what was changed.</summary>
    [Theory]
    [MemberData(nameof(Keys))]
    public void TheFile_IsInTheCurrentFormat_AndSavesAsItWas(string key)
    {
        var text = System.Text.Encoding.UTF8.GetString(BuiltInMaps.Bytes(key)).ReplaceLineEndings("\n");
        var document = BuiltInMaps.Find(key)!.Load();

        Assert.Contains($"\"formatVersion\": {MapDocument.CurrentFormatVersion}", text[..200], StringComparison.Ordinal);
        Assert.Equal(text, MapSerializer.Serialize(MapConverter.ToDocument(MapConverter.ToGameState(document))).ReplaceLineEndings("\n"));
    }

    [Theory]
    [MemberData(nameof(Keys))]
    public void TheSites_UseCurrentFootprintsAndLegalFacings(string key)
    {
        var state = Create(key);
        foreach (var site in state.Objects.Where(o => o.Footprint.HasVisit))
        {
            var definition = state.ObjectCatalog.Get(site.Definition.Id);
            if (site is CreatureDwelling dwelling)
                definition = BuiltInMapObjects.DwellingFor(definition, dwelling.Creature);
            Assert.True(definition.Allows(site.Orientation));
            Assert.Equal(definition.Footprint.Oriented(site.Orientation).Rows, site.Footprint.Rows);
        }
    }

    [Theory]
    [MemberData(nameof(Keys))]
    public void TheMap_HasNoProblem_AndEveryPlayerATownAndAHero(string key)
    {
        var state = Create(key);

        Assert.Empty(MapValidator.Validate(state));
        Assert.Empty(MapEventRules.Problems(state, state.MapEvents.Set));
        Assert.Empty(MapEventChecks.Warnings(state, state.MapEvents.Set));
        Assert.Equal(MapKind.Scenario, BuiltInMaps.Find(key)!.Summary.Kind);
        Assert.True(state.Players[0].IsHuman);
        Assert.All(state.Players, p => Assert.Single(state.Heroes, h => h.Owner == p.Id));
        Assert.All(state.Players, p => Assert.Contains(state.Objects.OfType<Town>(), t => t.Owner == p.Id));
    }

    [Theory]
    [InlineData("the-red-canyons", "dryland", 20)]
    [InlineData("barrowlands", "forsaken", 16)]
    [InlineData("the-singing-stones", "fell", 18)]
    [InlineData("glacier-crown", "regional-ice", 6)]
    [InlineData("the-singing-stones", "regional-moot", 4)]
    [InlineData("deepdelve", "regional-coal", 4)]
    [InlineData("cinder-caldera", "regional-lava", 4)]
    [InlineData("shattered-coast", "regional-shore", 4)]
    public void RegionalScenes_UseTheWholeSetOnSuitableGround(string key, string family, int count)
    {
        var state = Create(key);
        var pieces = state.Objects.OfType<Scenery>().Where(s => s.Definition.Id.Contains($".authored-{family}-", StringComparison.Ordinal)).ToList();

        Assert.Equal(count, pieces.Select(s => s.Definition.Id).Distinct().Count());
        Assert.All(pieces, piece =>
        {
            Assert.False(piece.Footprint.HasVisit);
            Assert.All(piece.OccupiedCells(), cell => Assert.Contains(state.Map.GetTerrain(cell.Position), piece.Definition.Terrains));
        });
    }

    [Theory]
    [MemberData(nameof(Keys))]
    public void EveryHero_ReachesEverythingOnTheMap(string key)
    {
        var state = Create(key);
        var sites = state.Objects.Where(o => o.Footprint.HasVisit).ToList();

        Assert.All(state.Heroes, hero =>
        {
            var reached = MapConnectivity.Reachable(state, hero.Position);
            Assert.All(sites, site => Assert.True(reached.Contains(site.VisitPosition), $"{site.Definition.Name} at {site.VisitPosition}"));
        });
    }

    /// <summary>
    /// What a start's hero finds within three days and within seven, against the mean of the map's starts. A gold mine is near, and the guards are no
    /// stronger than what they guard is worth: with less income or stronger guards the players' armies stand still for weeks.
    /// </summary>
    [Theory]
    [MemberData(nameof(Keys))]
    public void TheStarts_AreAlike(string key)
    {
        var starts = new MapAnalysis(Create(key)).Fairness().Starts;

        Alike(s => s.TreasureWithin3);
        Alike(s => s.TreasureWithin7);
        Assert.All(starts, s => Assert.InRange(s.DaysToTown ?? int.MaxValue, 1, 4));
        Assert.All(starts, s => Assert.InRange(s.DaysToMine[ResourceType.Gold] ?? int.MaxValue, 1, 2));
        Assert.All(starts, s => Assert.InRange(s.GuardsWithin7, 0, 1.1 * s.TreasureWithin7));

        void Alike(Func<StartAnalysis, double> number)
        {
            var mean = starts.Average(number);
            Assert.All(starts, s => Assert.InRange(number(s), 0.75 * mean, 1.25 * mean));
        }
    }

    [Theory]
    [MemberData(nameof(Keys))]
    public void TheLand_IsFull(string key)
    {
        var state = Create(key);
        var total = MapDensity.Total(MapDensity.Measure(state.Map, state.Objects, state.Terrains, ["map"], _ => 0));
        var scenery = state.Objects.OfType<Scenery>().ToList();

        Assert.InRange(total.SceneryShare, 48, 70);
        Assert.InRange(total.ObjectsPer100, 3, 7);
        Assert.True(scenery.Select(s => s.Definition.Id).Distinct().Count() >= 60);
        Assert.All(scenery.Where(s => s.Definition.Terrains.Count > 0),
            s => Assert.All(s.OccupiedCells(), c => Assert.Contains(state.Map.GetTerrain(c.Position), s.Definition.Terrains)));
    }
}
