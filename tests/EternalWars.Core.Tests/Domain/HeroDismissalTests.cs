using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Campaigns;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Events;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Domain;

/// <summary>
/// Dismissing a hero (HXS-10, ADR-407): <see cref="DismissHeroCommand"/> takes the hero out of the game with everything it has; a roster hero is
/// offered in the taverns again as a new hire. The refusals are <see cref="HeroDismissal.Check"/>'s.
/// </summary>
public class HeroDismissalTests
{
    private static readonly CreatureId Footman = BuiltInCreatures.Footman;

    /// <summary>Blue's Haven town at (0, 0) with a tavern and 10,000 gold; A and C are Blue's heroes, B is Red's.</summary>
    private static (GameState State, Town Town) World(GameOptions? options = null)
    {
        var rows = new[] { "............", "............", "............", "............", "............", "............", "............", "............", "A.C.......B." };
        var state = options is null ? Create(rows) : Create(options, rows);
        var town = AddTown(state, TownIds.Haven, 0, 0, Blue);
        town.SetLevel(BuiltInBuildings.Tavern, 1);
        state.GetPlayer(Blue).Resources = new ResourceSet(Gold: 10_000);
        return (state, town);
    }

    private static string Refusal(GameSession session, HeroId hero, PlayerId? player = null) =>
        session.Execute(new DismissHeroCommand(player ?? Blue, hero)).Error ?? "(accepted)";

    [Fact]
    public void Dismissing_TakesTheHeroOffTheMap_WithItsArmyMachinesAndArtifacts_AndNothingDrops()
    {
        var (state, _) = World();
        var a = state.GetHero(A);
        a.Army.Set(0, new CreatureStack(Footman, 20));
        a.SetWarMachines([WarMachineSlot.Offensive, WarMachineSlot.Tent]);
        a.Artifacts.ReplaceWith(["centaurs-ax", "ring-of-conjuring"], ["iron-band"], state.Artifacts);
        var session = Start(state);
        var objects = state.Objects.Count;
        var events = new List<IEvent>();
        session.Events.Subscribe<HeroDismissed>(events.Add);

        session.Execute(new DismissHeroCommand(Blue, A)).ThrowIfRejected();

        Assert.Null(state.FindHero(A));
        Assert.Null(state.HeroAt(a.Position));
        Assert.DoesNotContain(state.RetiredHeroes, h => h.Id == A); // not kept as a retreating hero is (ADR-081)
        Assert.Equal(objects, state.Objects.Count); // nothing dropped
        Assert.Equal([new HeroDismissed(A, Blue, null)], events);
    }

    [Fact]
    public void ADismissedRosterHero_IsOfferedAgain_AsANewHireAtLevelOneWithAStarterArmy()
    {
        var (state, town) = World();
        var session = Start(state);
        var offer = TavernRules.Offers(state, Blue, town)[0];
        session.Execute(new HireHeroCommand(Blue, town.Id, offer.Id)).ThrowIfRejected();
        var hired = state.Heroes.Single(h => h.Definition == offer.Id);
        hired.Experience = 5_000;
        hired.Level = 6;
        hired.Attack += 4;
        hired.Army.Set(3, new CreatureStack(Footman, 50));
        hired.Artifacts.ReplaceWith(["centaurs-ax"], [], state.Artifacts);
        session.Execute(new MoveHeroCommand(Blue, hired.Id, new MapPosition(town.VisitPosition.X + 1, town.VisitPosition.Y + 1))).ThrowIfRejected();

        session.Execute(new DismissHeroCommand(Blue, hired.Id)).ThrowIfRejected();

        Assert.Contains(TavernRules.Offers(state, Blue, town), o => o.Id == offer.Id);
        session.Execute(new HireHeroCommand(Blue, town.Id, offer.Id)).ThrowIfRejected();
        var again = state.Heroes.Single(h => h.Definition == offer.Id);
        Assert.NotEqual(hired.Id, again.Id); // a new hero, never the old id
        Assert.Equal((1, 0, offer.Attack), (again.Level, again.Experience, again.Attack));
        Assert.Equal(TavernRules.StarterArmy(state, offer), again.Army.Stacks.Select(s => s.Stack));
        Assert.Empty(again.Artifacts.AllWorn);
    }

    [Fact]
    public void AGarrisonHero_LeavesTheGarrisonsTroopsInTheTown_AndStopsGoverning()
    {
        var (state, town) = World();
        var a = state.GetHero(A);
        a.Army.Set(0, null);
        state.RemoveHero(a);
        town.GarrisonHero = a;
        town.Garrison.Set(0, new CreatureStack(Footman, 8));
        a.Skills.Set(BuiltInSkills.Stewardship, SkillLevel.Basic);
        town.Governor = a.Id;
        var session = Start(state);
        Assert.Same(a, StewardshipRules.GovernorOf(state, town));
        var events = new List<IEvent>();
        session.Events.Subscribe<GovernorChanged>(events.Add);
        session.Events.Subscribe<HeroDismissed>(events.Add);

        var question = HeroDismissal.Question(state, a);
        Assert.DoesNotContain(question.Losses, loss => loss.StartsWith("Army", StringComparison.Ordinal));
        Assert.Contains($"Governorship of {town.Name}", question.Losses);
        Assert.Contains($"garrison stays in {town.Name}", question.Outcome);

        session.Execute(new DismissHeroCommand(Blue, A)).ThrowIfRejected();

        Assert.Null(town.GarrisonHero);
        Assert.Null(state.FindHero(A));
        Assert.Equal(new CreatureStack(Footman, 8), town.Garrison[0]);
        Assert.Null(town.Governor);
        Assert.Equal<IEvent>([new GovernorChanged(town.Id, A, null), new HeroDismissed(A, Blue, town.Id)], events);
    }

    [Fact]
    public void TheQuestion_NamesWhatIsLost_AndWhereTheHeroGoes()
    {
        var (state, _) = World();
        var a = state.GetHero(A);
        a.Name = "Orrin";
        a.Definition = state.HeroRoster.Standard.First().Id;
        a.Army.Set(0, new CreatureStack(Footman, 19));
        a.Army.Set(3, new CreatureStack(Footman, 1));
        a.SetWarMachines([WarMachineSlot.Offensive, WarMachineSlot.Tent]);
        a.Artifacts.ReplaceWith(["centaurs-ax", "ring-of-conjuring"], ["iron-band"], state.Artifacts);

        a.HasSpellBook = true;
        var question = HeroDismissal.Question(state, a);
        Assert.Equal("Dismiss Orrin?", question.Title);
        Assert.Equal("Orrin returns to the tavern at level 1.", question.Outcome);
        Assert.Contains("Army · 20 Footman", question.Losses);
        Assert.Contains($"War machines · {TownRules.WarMachineName(state, a, WarMachineSlot.Offensive)}, Healing Tent", question.Losses);
        Assert.Contains("Spell book", question.Losses);
        Assert.Contains("Worn (2) · Centaur's Axe, Ring of Conjuring", question.Losses);
        Assert.Contains("Backpack (1) · Iron Band", question.Losses);

        a.Army.Set(0, null);
        a.Army.Set(3, null);
        a.SetWarMachines([]);
        a.Artifacts.ReplaceWith(["centaurs-ax"], [], state.Artifacts);
        a.HasSpellBook = false;
        a.Definition = null;
        Assert.Equal("Worn (1) · Centaur's Axe", Assert.Single(HeroDismissal.Question(state, a).Losses));

        a.Artifacts.ReplaceWith([], [], state.Artifacts);
        Assert.Empty(HeroDismissal.Question(state, a).Losses);
        Assert.Equal("Orrin is gone for good.", HeroDismissal.Question(state, a).Outcome);

        a.Definition = state.HeroRoster.All.First(h => h.Campaign).Id; // no tavern offers a campaign's hero
        Assert.EndsWith("gone for good.", HeroDismissal.Question(state, a).Outcome, StringComparison.Ordinal);
        var standard = state.HeroRoster.Standard.First().Id;
        a.Definition = standard;
        Assert.EndsWith("at level 1.", HeroDismissal.Question(state, a).Outcome, StringComparison.Ordinal);
        state.Setup.SetRules(state.Rules with { Bans = MapBans.None.With(MapBanKind.Hero, standard.Value, banned: true) });
        Assert.EndsWith("gone for good.", HeroDismissal.Question(state, a).Outcome, StringComparison.Ordinal); // nor one the map bans
    }

    [Fact]
    public void Dismissing_IsRefused_ForAnotherPlayersHero_AndAnUnknownOne()
    {
        var (state, _) = World();
        var session = Start(state);

        Assert.Contains("not one of", Refusal(session, B), StringComparison.Ordinal);
        Assert.Contains("Unknown hero", Refusal(session, new HeroId(77)), StringComparison.Ordinal);
        Assert.NotNull(state.FindHero(B));
    }

    [Fact]
    public void Dismissing_IsRefused_ForTheLastHeroOfAPlayerWithoutATown()
    {
        var (state, town) = World();
        town.Owner = null;
        var session = Start(state);
        session.Execute(new DismissHeroCommand(Blue, C)).ThrowIfRejected(); // A is left

        Assert.Contains("lose the game", Refusal(session, A), StringComparison.Ordinal);

        town.Owner = Blue;
        Assert.Equal("(accepted)", Refusal(session, A)); // with a town the player plays on
        Assert.False(state.GetPlayer(Blue).IsDefeated);
        Assert.Empty(state.HeroesOf(Blue));
    }

    [Fact]
    public void WithoutElimination_TheLastHeroOfAPlayerWithoutATown_MayGo()
    {
        var (state, town) = World();
        town.Owner = null;
        state.Setup.SetRules(state.Rules with { Elimination = false }); // nobody loses for want of heroes and towns
        var session = Start(state);
        session.Execute(new DismissHeroCommand(Blue, C)).ThrowIfRejected();

        Assert.Equal("(accepted)", Refusal(session, A));
    }

    [Fact]
    public void Dismissing_IsRefused_InATournament()
    {
        var state = Create(GameOptions.Default with { TournamentDays = 14 }, "A......B");
        state.Setup.SetRules(ScenarioRules.Default with { Tournament = true, MaxHeroes = 1 });
        var session = Start(state);

        Assert.Contains("tournament", Refusal(session, A), StringComparison.Ordinal);
    }

    [Fact]
    public void Dismissing_IsRefused_ForAHeroOrAnArtifactTheMapsConditionsName()
    {
        var (state, _) = World();
        state.Setup.SetRules(new ScenarioRules([], [ScenarioCondition.LoseHero(A, Blue), new ScenarioCondition(ConditionKind.LoseArtifact, Blue, Artifact: "iron-band")]));
        var c = state.GetHero(C);
        c.Artifacts.ReplaceWith([], ["iron-band"], state.Artifacts);
        var session = Start(state);

        Assert.Contains("conditions name", Refusal(session, A), StringComparison.Ordinal);
        Assert.Contains("Iron Band", Refusal(session, C), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Dismissing_IsRefused_ForAHeroAnEnemysVictoryNames()
    {
        var (state, _) = World();
        state.Setup.SetRules(new ScenarioRules([ScenarioCondition.DefeatHero(A, Red)], []));
        var session = Start(state);

        Assert.Contains("conditions name", Refusal(session, A), StringComparison.Ordinal); // no win handed to Red
    }

    [Fact]
    public void Dismissing_IsRefused_ForAHeroTheMapsEventsWatch()
    {
        var (state, _) = World();
        var session = Start(state);
        state.MapEvents.WatchedHeroes.Add(A); // a quest names it to be beaten

        Assert.Contains("conditions name", Refusal(session, A), StringComparison.Ordinal);
    }

    [Fact]
    public void Dismissing_IsRefused_ForAHeroTheCampaignCarries()
    {
        var roster = TestWorld.Create("A").HeroRoster.Standard.First().Id;
        var (state, _) = World(GameOptions.Default with { CarriedHeroes = [new CarriedHero(roster, "Veteran")] });
        state.GetHero(C).Definition = roster;
        var session = Start(state);

        Assert.Contains("campaign", Refusal(session, C), StringComparison.Ordinal);
    }

    [Fact]
    public void Dismissing_IsRefused_ForTheGrailsCarrier()
    {
        var (state, _) = World();
        var a = state.GetHero(A);
        a.Artifacts.ReplaceWith([], [state.Artifacts.Grail!.Id], state.Artifacts);
        var session = Start(state);

        Assert.Contains("Grail", Refusal(session, A), StringComparison.Ordinal);
    }

    [Fact]
    public void Dismissing_IsRefused_WhileADecisionIsPending_AndARefusalChangesNothing()
    {
        var state = Create("AC.B");
        var session = Start(state);
        session.Step(A, Direction.East); // A meets C: the exchange asks
        var digest = GameStateDigest.Describe(state);

        Assert.Contains("pending decision", Refusal(session, C), StringComparison.Ordinal);
        Assert.Equal(digest, GameStateDigest.Describe(state));
    }

    [Fact]
    public void ADismissal_ReplaysFromTheRecord_ToTheSameState()
    {
        var setup = Create("A.C.B");
        var map = Core.Data.Maps.MapConverter.ToDocument(setup);
        var session = new GameSession(Core.Data.Maps.MapConverter.ToGameState(map));
        session.Start();
        session.Execute(new DismissHeroCommand(Blue, C)).ThrowIfRejected();

        var json = Core.Data.Records.GameRecordSerializer.Serialize(Core.Data.Records.GameReplay.Record(map, session));
        var replayed = Core.Data.Records.GameReplay.Replay(Core.Data.Records.GameRecordSerializer.Deserialize(json));

        Assert.Contains("\"type\": \"dismissHero\"", json, StringComparison.Ordinal);
        Assert.Equal(GameStateDigest.Describe(session.State), GameStateDigest.Describe(replayed.State));
        Assert.Null(replayed.State.FindHero(C));
        var options = Core.Data.Records.GameRecordSerializer.CreateOptions();
        var command = new DismissHeroCommand(Blue, C);
        Assert.Equal(command, System.Text.Json.JsonSerializer.Deserialize<GameCommand>(System.Text.Json.JsonSerializer.Serialize<GameCommand>(command, options), options));
    }
}
