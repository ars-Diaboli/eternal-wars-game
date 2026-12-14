using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Domain;

/// <summary>The hero and artifact conditions (ADR-057, ADR-073) count a hero in a town's garrison (ADR-112) as one of its owner's heroes.</summary>
public class GarrisonConditionTests
{
    /// <summary>Blue's Haven at the top left with A on its entrance (3, 6), Red's B in the bottom right corner.</summary>
    private static (GameState State, Town Town) TownMap(ScenarioRules rules)
    {
        var state = Create("..........", "..........", "..........", "..........", "..........", "..........", "..........", ".........B");
        var town = AddTown(state, TownIds.Haven, 0, 0, Blue);
        state.AddHero(new Hero(A, "Alpha", Blue, town.VisitPosition, DefaultArmy()));
        state.Setup.SetRules(rules);
        return (state, town);
    }

    private static GameSession EnterGarrison(GameState state, Town town)
    {
        var session = Start(state);
        session.Execute(new EnterGarrisonCommand(Blue, town.Id)).ThrowIfRejected();
        Assert.Equal(A, town.GarrisonHero?.Id);
        return session;
    }

    [Fact]
    public void TheInitialRoster_IncludesAHeroAlreadyInAGarrison()
    {
        var (state, town) = TownMap(new ScenarioRules([], [ScenarioCondition.LoseHero(A, Blue)]));
        var hero = state.GetHero(A);
        state.RemoveHero(hero);
        town.GarrisonHero = hero;

        Start(state);

        Assert.Equal(hero.Name, state.Tracking.Heroes[A].Name);
    }

    [Fact]
    public void LoseHero_DoesNotDefeat_WhenTheHeroEntersAGarrison()
    {
        var (state, town) = TownMap(new ScenarioRules([], [ScenarioCondition.LoseHero(A, Blue)]));

        var session = EnterGarrison(state, town);
        session.EndTurn();

        Assert.False(state.GetPlayer(Blue).IsDefeated);
        Assert.False(state.IsOver);
    }

    [Fact]
    public void DefeatHero_IsNotWon_WhenTheHeroEntersAGarrison()
    {
        var (state, town) = TownMap(new ScenarioRules([ScenarioCondition.DefeatHero(A)], [], StandardVictory: false, Elimination: false));

        var session = EnterGarrison(state, town);
        session.EndTurn();

        Assert.False(state.IsOver);
    }

    [Fact]
    public void ObtainArtifact_IsWon_ByAGarrisonHeroCarryingIt()
    {
        var (state, town) = TownMap(new ScenarioRules([ScenarioCondition.ObtainArtifact("rusted-blade")], []));
        var session = EnterGarrison(state, town);

        town.GarrisonHero!.Artifacts.AddToBackpack("rusted-blade");
        session.EndTurn();

        Assert.Equal([Blue], state.Outcome?.Winners);
    }

    [Fact]
    public void ReleaseHero_IsWon_WhileTheFreedHeroSitsInAGarrison()
    {
        var (state, town) = TownMap(new ScenarioRules([], []));
        var prison = Add<Prison>(state, BuiltInMapObjects.Prison, 7, 1);
        prison.Hero = state.HeroRoster.All.First().Id;
        state.Setup.SetRules(new ScenarioRules([ScenarioCondition.ReleaseHero(prison.Id)], []));
        var session = Start(state);
        Assert.False(state.IsOver);

        // The prisoner is free and has gone into Blue's garrison before the conditions are looked at again.
        state.RemoveObject(prison);
        town.GarrisonHero = Hero.Create(new HeroId(9), Blue, town.VisitPosition, null, state.HeroRoster.Get(state.Tracking.Prisoners[prison.Id]));
        session.EndTurn();

        Assert.Equal([Blue], state.Outcome?.Winners);
    }
}
