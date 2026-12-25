using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Events;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Domain;

/// <summary>The town screen's building tree and dwelling choice warnings (ADR-114).</summary>
public class BuildingTreeTests
{
    private static (GameSession Session, Town Town) Haven(ResourceSet resources)
    {
        var state = Create([.. Enumerable.Repeat("....................", 8), "A..................B"]);
        var town = AddTown(state, TownIds.Haven, 0, 0, Blue);
        var session = Start(state);
        state.GetPlayer(Blue).Resources = resources;
        return (session, town);
    }

    private static readonly ResourceSet Rich = new(Gold: 100000, Lumber: 100, Ore: 100, Crystal: 100, Mercury: 100, Sulfur: 100);

    private static BuildingNode Node(GameSession session, Town town, BuildingId building) =>
        BuildingTree.For(session.State, town).Single(n => n.Building == building);

    [Fact]
    public void TheTree_ListsEveryTownBuilding_ByTheDepthOfItsRequirements()
    {
        var (session, town) = Haven(Rich);
        var tree = BuildingTree.For(session.State, town);

        Assert.Equal(TownRules.Buildings(session.State, town).TownBuildings.Order(), tree.Select(n => n.Building).Order());
        Assert.Equal(tree.Select(n => n.Depth).Order(), tree.Select(n => n.Depth));
        Assert.Equal(0, Node(session, town, BuiltInBuildings.Tavern).Depth);
        Assert.Equal(1, Node(session, town, BuiltInBuildings.Fort).Depth); // needs the tavern
        Assert.Equal(1, Node(session, town, BuiltInBuildings.Caravan).Depth); // needs town hall 2
        Assert.Equal(1, Node(session, town, BuiltInBuildings.SpellSchool(TownIds.Academy)).Depth); // needs guild 2
        Assert.Equal(3, Node(session, town, BuiltInBuildings.Growth(1)).Depth); // tier-1 dwelling → fort → tavern
    }

    [Fact]
    public void ANode_ShowsItsNextLevel_CostAndWhichRequirementsAreMet()
    {
        var (session, town) = Haven(Rich);

        var caravan = Node(session, town, BuiltInBuildings.Caravan);
        Assert.Equal((BuildingStatus.NeedsBuildings, 0, "Caravan"), (caravan.Status, caravan.Level, caravan.Name));
        Assert.Equal([("Town Hall", false)], caravan.Requires.Select(r => (r.Name, r.Met)));
        Assert.Equal(new ResourceSet(Gold: 1000, Lumber: 5), caravan.Cost);

        var fort = Node(session, town, BuiltInBuildings.Fort);
        Assert.Equal((BuildingStatus.Available, 1, "Citadel"), (fort.Status, fort.Level, fort.Name));
        Assert.Null(fort.Refusal);

        var growth = Node(session, town, BuiltInBuildings.Growth(1));
        Assert.Equal([("a tier 1 dwelling", false)], growth.Requires.Select(r => (r.Name, r.Met)));
    }

    [Fact]
    public void AfterABuild_TheOthersWaitForTomorrow_AndTheTownKnowsWhatItBuilt()
    {
        var (session, town) = Haven(Rich);

        session.Execute(new BuildCommand(Blue, town.Id, BuiltInBuildings.MageGuild)).ThrowIfRejected();

        Assert.Equal("Mage Guild", town.LastBuiltName?.Text);
        Assert.Equal(BuildingStatus.BuiltToday, Node(session, town, BuiltInBuildings.Blacksmith).Status);
        Assert.Equal(BuildingStatus.NeedsBuildings, Node(session, town, BuiltInBuildings.Caravan).Status); // missing buildings say so first
        Assert.Contains("already built something today", Node(session, town, BuiltInBuildings.Blacksmith).Refusal?.Text, StringComparison.Ordinal);
        Assert.Contains("needs", Node(session, town, BuiltInBuildings.Caravan).Refusal?.Text, StringComparison.Ordinal); // and why, not that it built today
        Assert.Equal((BuildingStatus.BuiltToday, 1, "Mage Guild 2"), (Node(session, town, BuiltInBuildings.MageGuild).Status, Node(session, town, BuiltInBuildings.MageGuild).Level, Node(session, town, BuiltInBuildings.MageGuild).Name));

        session.Execute(new BuildDwellingCommand(Blue, town.Id, "haven.footman"));
        Assert.Equal("Mage Guild", town.LastBuiltName?.Text); // refused: one a day
    }

    [Theory]
    [InlineData(false, false, BuildingStatus.Available)]
    [InlineData(true, false, BuildingStatus.CannotAfford)]
    [InlineData(false, true, BuildingStatus.BuiltToday)]
    [InlineData(true, true, BuildingStatus.BuiltToday)] // the day comes before the price, whose lack the tile marks anyway
    public void EveryTile_SaysTheSameAsTheReasonItIsRefused(bool poor, bool builtToday, BuildingStatus open)
    {
        var (session, town) = Haven(poor ? new(Gold: 10) : Rich);
        var state = session.State;
        town.SetLevel(BuiltInBuildings.Tavern, 2); // complete
        foreach (var line in new[] { "haven.footman", "haven.pikeman", "haven.zealot", "haven.archer", "haven.monk" })
        {
            town.SetDwelling(line, 1); // no room left for the griffin
        }

        town.LastBuilt = builtToday ? state.Date : null;

        var buildings = BuildingTree.For(state, town).Select(n => (Name: n.Building.ToString(), n.Status, n.Refusal?.Key));
        var dwellings = TownRules.Lines(state, town)
            .Select(l => (Name: l.Id.ToString(), Status: BuildingTree.DwellingStatus(state, town, l), TownRules.CheckDwelling(state, town, l.Id)?.Key));
        var tiles = buildings.Concat(dwellings).ToList();

        Assert.Equal(tiles.Select(t => (t.Name, StatusOf(t.Key))), tiles.Select(t => (t.Name, t.Status)));
        Assert.Equal(
            new[] { open, BuildingStatus.Complete, BuildingStatus.NeedsBuildings, BuildingStatus.Closed, BuildingStatus.Refused }.Order(),
            tiles.Select(t => t.Status).Distinct().Order());
    }

    /// <summary>What a tile says for the reason its next level is refused.</summary>
    private static BuildingStatus StatusOf(string? refusal) => refusal switch
    {
        null => BuildingStatus.Available,
        "refusal.build.complete" or "refusal.build.dwelling-complete" => BuildingStatus.Complete,
        "refusal.build.needs-first" or "refusal.build.capitol-dwellings" => BuildingStatus.NeedsBuildings,
        "refusal.build.most-dwellings" or "refusal.build.no-room-for-tier" => BuildingStatus.Closed,
        "refusal.build.capitol" or "refusal.build.grail" => BuildingStatus.Refused,
        "refusal.build.today" => BuildingStatus.BuiltToday,
        "refusal.build.no-resources" => BuildingStatus.CannotAfford,
        _ => throw new ArgumentOutOfRangeException(nameof(refusal), refusal, "No tile says this."),
    };

    [Fact]
    public void ADwellingBuild_IsNamed_AndAPoorTownCannotAfford_AndAFullBuildingIsComplete()
    {
        var (session, town) = Haven(Rich);
        session.Execute(new BuildDwellingCommand(Blue, town.Id, "haven.footman")).ThrowIfRejected();
        Assert.Equal("Footman dwelling", town.LastBuiltName?.Text);

        session.State.GetPlayer(Blue).Resources = new(Gold: 10);
        town.LastBuilt = null;
        town.SetLevel(BuiltInBuildings.Tavern, 2);

        Assert.Equal(BuildingStatus.CannotAfford, Node(session, town, BuiltInBuildings.Blacksmith).Status);
        var tavern = Node(session, town, BuiltInBuildings.Tavern);
        Assert.Equal((BuildingStatus.Complete, null, "Brotherhood"), (tavern.Status, tavern.Next, tavern.Name));
    }

    [Fact]
    public void ADwellingChoice_NamesTheLinesItWouldClose_AndTheTiersARefusedOneWouldLeaveOut()
    {
        var (session, town) = Haven(Rich);
        foreach (var line in new[] { "haven.footman", "haven.pikeman", "haven.zealot", "haven.archer", "haven.monk" })
        {
            town.SetDwelling(line, 1);
        }

        var choices = BuildingTree.DwellingChoices(session.State, town).ToDictionary(c => c.Line.Id);

        Assert.Equal(["haven.griffin", "haven.lancer", "haven.paladin", "haven.radiant-spirit"], choices.Keys.Select(k => k.Value).Order(StringComparer.Ordinal));
        Assert.Equal([5], choices["haven.griffin"].TiersLeftOut); // refused: it leaves no room for tier 5
        Assert.NotNull(TownRules.CheckDwelling(session.State, town, "haven.griffin"));
        Assert.Empty(choices["haven.lancer"].TiersLeftOut);
        Assert.Equal(["haven.griffin", "haven.paladin"], choices["haven.lancer"].ClosedLines.Select(l => l.Id));
        Assert.Equal(["haven.griffin"], choices["haven.radiant-spirit"].ClosedLines.Select(l => l.Id)); // tier 4 still needs the last place
    }

    [Fact]
    public void FullyBuilt_CountsSevenOfNineDwellings_AndLeavesOutTheGrailBuilding()
    {
        var (session, town) = Haven(Rich);
        var state = session.State;
        Assert.False(BuildingTree.IsFullyBuilt(state, town));

        var catalog = TownRules.Buildings(state, town);
        foreach (var building in catalog.TownBuildings.Where(b => b != BuiltInBuildings.Grail))
        {
            town.SetLevel(building, catalog.MaxLevel(building));
        }

        var lines = TownRules.Lines(state, town).OrderBy(l => l.Tier).ToList();
        foreach (var line in lines.Where(l => TownRules.CheckDwellingChoice(state, town, l.Id, 1) is null))
        {
            while (TownRules.NextDwellingLevel(state, town, line) is { } next)
            {
                town.SetDwelling(line.Id, next.Level);
            }
        }

        Assert.Equal(TownRules.MaxDwellings, lines.Count(l => town.DwellingLevel(l.Id) > 0));
        Assert.True(BuildingTree.IsFullyBuilt(state, town));

        var upgraded = lines.First(l => town.DwellingLevel(l.Id) > 1);
        town.SetDwelling(upgraded.Id, 1); // one upgrade still to build
        Assert.False(BuildingTree.IsFullyBuilt(state, town));
    }

    [Fact]
    public void FullyBuilt_LeavesOutASecondCapitol_AlsoOnADayTheTownBuilt()
    {
        var state = Create([.. Enumerable.Repeat("....................", 8), "A..................B"]);
        var capitol = AddTown(state, TownIds.Haven, 0, 0, Blue);
        var town = AddTown(state, TownIds.Haven, 10, 0, Blue);
        var session = Start(state);
        state.GetPlayer(Blue).Resources = Rich;
        capitol.SetLevel(BuiltInBuildings.TownHall, BuiltInBuildings.CapitolLevel);

        var catalog = TownRules.Buildings(state, town);
        foreach (var building in catalog.TownBuildings.Where(b => b != BuiltInBuildings.Grail))
        {
            town.SetLevel(building, building == BuiltInBuildings.TownHall ? BuiltInBuildings.CapitolLevel - 1 : catalog.MaxLevel(building));
        }

        foreach (var line in TownRules.Lines(state, town).OrderBy(l => l.Tier).Where(l => TownRules.CheckDwellingChoice(state, town, l.Id, 1) is null))
        {
            while (TownRules.NextDwellingLevel(state, town, line) is { } next)
            {
                town.SetDwelling(line.Id, next.Level);
            }
        }

        Assert.True(BuildingTree.IsFullyBuilt(session.State, town));
        town.LastBuilt = state.Date; // built today: the Capitol is still refused, not waiting for tomorrow
        Assert.True(BuildingTree.IsFullyBuilt(session.State, town));
        var second = Node(session, town, BuiltInBuildings.TownHall);
        Assert.Equal((BuildingStatus.Refused, TownRules.CheckCapitol(state, town, second.Next!)?.Text), (second.Status, second.Refusal?.Text));
    }

    [Fact]
    public void TheTownListsMark_IsTheHammer_ThenTheCheckMarkOnceTheTownBuilt_UntilTheNextDay()
    {
        var (session, town) = Haven(Rich);
        var built = new List<TownBuilt>();
        session.Events.Subscribe<TownBuilt>(built.Add);
        Assert.Equal(TownBuildMark.CanBuild, BuildingTree.MarkOf(session.State, town));

        session.Execute(new BuildCommand(Blue, town.Id, BuiltInBuildings.Tavern)).ThrowIfRejected();

        Assert.Single(built); // what tells the town list to look again
        Assert.Equal(TownBuildMark.BuiltToday, BuildingTree.MarkOf(session.State, town));
        session.Execute(new EndTurnCommand(Blue)).ThrowIfRejected();
        session.Execute(new EndTurnCommand(Red)).ThrowIfRejected();
        Assert.Equal(TownBuildMark.CanBuild, BuildingTree.MarkOf(session.State, town)); // a new day
    }

    [Fact]
    public void TheTownListsMark_IsTheKeepOnceFullyBuilt_AlsoOnTheDayTheLastWentUp()
    {
        var (session, town) = Haven(Rich);
        var state = session.State;
        var catalog = TownRules.Buildings(state, town);
        foreach (var building in catalog.TownBuildings.Where(b => b != BuiltInBuildings.Grail))
        {
            town.SetLevel(building, catalog.MaxLevel(building));
        }

        foreach (var line in TownRules.Lines(state, town).OrderBy(l => l.Tier).Where(l => TownRules.CheckDwellingChoice(state, town, l.Id, 1) is null))
        {
            while (TownRules.NextDwellingLevel(state, town, line) is { } next)
            {
                town.SetDwelling(line.Id, next.Level);
            }
        }

        town.LastBuilt = state.Date;
        Assert.Equal(TownBuildMark.FullyBuilt, BuildingTree.MarkOf(state, town));
    }
}
