using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Decisions;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Events;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Domain;

/// <summary>The arena mode (ADR-097, ADR-100): a day of preparation, then one battle at a combat place decides the game.</summary>
public class ArenaTests
{
    private static readonly ScenarioRules Arena = ScenarioRules.Default with { Arena = true };

    private static Army Strong() => Army.Of(new CreatureStack(BuiltInCreatures.Champion, 10));

    /// <summary>
    /// A (Blue) at the top left, B (Red) at the top right, a combat place at (4,4).
    /// </summary>
    private static GameState Map(out CombatPlace place, Action<GameState>? adjust = null)
    {
        var state = Create("A........B", "..........", "..........", "..........", "..........");
        state.Setup.SetRules(Arena);
        place = Add<CombatPlace>(state, BuiltInMapObjects.CombatPlace, 4, 4);
        adjust?.Invoke(state);
        return state;
    }

    /// <summary>Blue and Red end day 1; day 2 begins with the battle.</summary>
    private static void ToBattleDay(GameSession session)
    {
        session.EndTurn();
        session.EndTurn();
    }

    [Fact]
    public void TheOnlyCombatPlace_IsOneBlockedCell_AndTheHeroStaysBesideIt()
    {
        var state = Map(out var place);
        var session = Start(state);
        var definition = Assert.Single(MapObjectCatalog.Default.OfKind(MapObjectKind.CombatPlace));
        Assert.Equal(["A"], definition.Footprint.Rows);
        Assert.Equal(FootprintCell.Adjacent, state.ObjectCellAt(place.VisitPosition)!.Value.Cell);

        session.MoveTo(A, new MapPosition(3, 4));
        var points = state.GetHero(A).MovementPoints;
        session.Step(A, Direction.East);
        Assert.Equal(new MapPosition(3, 4), state.GetHero(A).Position);
        Assert.True(state.GetHero(A).MovementPoints < points);
        Assert.Same(place, state.GetObject(place.Id));
        Assert.Equal(Blue, ArenaRules.Plan(state).Defender);
    }

    [Fact]
    public void ALegacyPlace_StillRequiresStandingOnTheEntranceAndUsesTheReservedAttackCell()
    {
        var state = Create("A.....B", ".......");
        state.Setup.SetRules(Arena);
        var place = AddLegacy<CombatPlace>(state, BuiltInMapObjects.CombatPlace, 2, 1);
        var session = Start(state);
        session.MoveTo(A, new MapPosition(3, 0));
        Assert.Equal(Red, ArenaRules.Plan(state).Defender);
        session.MoveTo(A, place.VisitPosition);
        ToBattleDay(session);

        Assert.Equal(Blue, state.DecidingBattle!.Defender);
        Assert.Equal((new MapPosition(2, 1), new MapPosition(3, 1)), (state.GetHero(B).Position, state.GetHero(A).Position));
    }

    [Fact]
    public void OnThePreparationDay_HeroesMoveNearlyWithoutLimit_AndTheNextDayIsNoLongerOne()
    {
        var state = Map(out _);
        var session = Start(state);
        var hero = state.GetHero(A);

        Assert.True(ArenaRules.IsPreparationDay(state));
        Assert.Equal((ArenaRules.PreparationMovement, ArenaRules.PreparationMovement), (hero.MovementPoints, hero.MaxMovementPoints));
        session.MoveTo(A, new MapPosition(8, 0));
        session.MoveTo(A, new MapPosition(0, 3));
        Assert.Equal(new MapPosition(0, 3), hero.Position);
        Assert.True(hero.MovementPoints > ArenaRules.PreparationMovement - 3000);
    }

    [Fact]
    public void AnOrdinaryMap_KeepsTheDailyAllowance()
    {
        var state = Create("A........B");
        Start(state);

        Assert.False(ArenaRules.IsPreparationDay(state));
        Assert.Equal(1500, state.GetHero(A).MaxMovementPoints);
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public void OnThePreparationDay_ATownBuildsAsMuchAsItCanPay(bool arena, bool secondBuilds)
    {
        var state = Create(new GameOptions(Difficulty: Difficulty.Easy), "..........", "..........", "..........", "..........", "..........", "..........", "..........", "...A.....B");
        if (arena)
        {
            state.Setup.SetRules(Arena);
        }

        var town = AddTown(state, TownIds.Haven, 0, 0, Blue);
        var session = Start(state);

        session.Execute(new BuildCommand(Blue, town.Id, BuiltInBuildings.MageGuild)).ThrowIfRejected();
        var second = session.Execute(new BuildCommand(Blue, town.Id, BuiltInBuildings.Blacksmith));

        Assert.Equal(secondBuilds, second.IsAccepted);
        Assert.Equal(secondBuilds, !TownRules.HasBuiltToday(state, town));
    }

    [Fact]
    public void DayTwo_MovesTheChampionsToTheCombatPlace_AndStartsTheBattleBeforeAnyTurn()
    {
        var state = Map(out var place);
        var session = Start(state);
        var events = new List<IEvent>();
        session.Events.Subscribe<IEvent>(events.Add);

        ToBattleDay(session);

        // Nobody stood beside the combat place. The first player attacks, the next enemy defends.
        Assert.Equal(new DecidingBattle(place.Id, Blue, A, Red, B), state.DecidingBattle! with { Summary = null });
        Assert.Equal((new MapPosition(3, 4), new MapPosition(5, 4)), (state.GetHero(A).Position, state.GetHero(B).Position));
        Assert.Null(state.HeroAt(place.VisitPosition));
        Assert.Equal(place.VisitPosition, state.Battle!.Location);
        Assert.IsType<BattleDecision>(state.PendingDecision);
        Assert.Equal((A, B), (state.Battle!.Attacker.Hero, state.Battle.Defender.Hero));
        Assert.Equal(2, state.Date.AbsoluteDay);
        var chosen = events.FindIndex(e => e is ChampionsChosen);
        Assert.True(events.FindIndex(e => e is DayStarted { Date.AbsoluteDay: 2 }) < chosen);
        Assert.True(chosen < events.FindIndex(e => e is BattleStarted));
        Assert.DoesNotContain(events, e => e is TurnStarted { Date.AbsoluteDay: 2 });
        Assert.Contains(events, e => e is HeroTeleported { Hero: var h } && h == B);
    }

    [Fact]
    public void TheBattlesWinner_WinsTheGame_WithoutExperience()
    {
        var state = Map(out _, s => s.GetHero(A).Army.Set(0, new CreatureStack(BuiltInCreatures.Champion, 10)));
        var session = Start(state);
        ToBattleDay(session);

        session.AutoResolve();

        Assert.Equal((DecidingBattleResult.Won, Blue), (state.DecidingBattle!.Result, state.DecidingBattle.Winner));
        Assert.True(state.IsOver);
        Assert.Equal([Blue], state.Outcome!.Winners);
        Assert.Equal("Blue won the arena battle.", state.Outcome.Reason.Text);
        Assert.Equal(0, state.GetHero(A).Experience);
        Assert.False(ScoreRules.IsRanked(state));
        Assert.False(session.Execute(new EndTurnCommand(Blue)).IsAccepted);
    }

    [Fact]
    public void AHeroBesideACombatPlace_MakesItsOwnerTheDefender_ThereAndNowhereElse()
    {
        CombatPlace? second = null;
        var state = Map(out var first, s => second = Add<CombatPlace>(s, BuiltInMapObjects.CombatPlace, 8, 2));
        var session = Start(state);
        session.EndTurn(); // Blue
        session.MoveTo(B, second!.VisitPosition);
        session.EndTurn(); // Red

        Assert.Equal(new DecidingBattle(second.Id, Blue, A, Red, B), state.DecidingBattle! with { Summary = null });
        Assert.NotEqual(first.Id, state.DecidingBattle!.CombatPlace);
        Assert.Equal((new MapPosition(7, 2), new MapPosition(9, 2)), (state.GetHero(A).Position, state.GetHero(B).Position));
    }

    [Fact]
    public void TheDefenderComesFromThePlayerBesideTheCombatPlace_EvenIfItIsNotFirstInTurnOrder()
    {
        var state = Map(out var place);
        var session = Start(state);
        session.EndTurn(); // Blue
        session.MoveTo(B, place.VisitPosition);
        session.EndTurn(); // Red

        Assert.Equal((Blue, Red), (state.DecidingBattle!.Attacker, state.DecidingBattle.Defender));
        Assert.Equal((Blue, Red), (state.Battle!.Attacker.Owner, state.Battle.Defender.Owner));
    }

    [Fact]
    public void EachSide_FightsWithItsStrongestHero_AndTheWeakerClaimantKeepsItsCell()
    {
        var state = Map(out var place, s =>
        {
            s.AddHero(new Hero(C, "Charlie", Blue, new MapPosition(0, 2), Strong()));
        });
        var session = Start(state);
        session.MoveTo(A, new MapPosition(5, 4)); // the weaker hero claims the place for Blue
        ToBattleDay(session);

        Assert.Equal(new DecidingBattle(place.Id, Red, B, Blue, C), state.DecidingBattle! with { Summary = null });
        Assert.Equal(new MapPosition(4, 3), state.GetHero(C).Position);
        Assert.Equal(new MapPosition(5, 4), state.GetHero(A).Position);
        Assert.Equal(new MapPosition(3, 4), state.GetHero(B).Position);
    }

    [Fact]
    public void ATeamWithoutAHeroOnTheMap_SendsItsGarrisonHero()
    {
        var state = Create("..........", "..........", "..........", "..........", "..........", "..........", "...A......", ".........B");
        state.Setup.SetRules(Arena);
        var town = AddTown(state, TownIds.Haven, 0, 0, Blue);
        var place = Add<CombatPlace>(state, BuiltInMapObjects.CombatPlace, 7, 3);
        var session = Start(state);
        session.Execute(new EnterGarrisonCommand(Blue, town.Id)).ThrowIfRejected();
        Assert.Empty(state.HeroesOf(Blue));

        ToBattleDay(session);

        var hero = state.GetHero(A);
        Assert.Null(town.GarrisonHero);
        Assert.Contains(hero, state.Heroes);
        Assert.Equal(new MapPosition(7, 2), hero.Position); // north, because the town occupies the west side
        Assert.Equal(new MapPosition(7, 4), state.GetHero(B).Position);
        Assert.Equal(10, hero.Army.Stacks.Sum(s => s.Stack.Count));
        Assert.True(town.Garrison.IsEmpty);
    }

    [Fact]
    public void ASealedPlace_LeavesBothChampionsInPlace_AndStillDecidesTheGameOnItsTerrain()
    {
        var state = Create("A...B", ".###.", ".#.#.", ".###.");
        state.Setup.SetRules(Arena);
        var place = Add<CombatPlace>(state, BuiltInMapObjects.CombatPlace, 2, 2);
        ToBattleDay(Start(state));

        Assert.Equal(place.VisitPosition, state.Battle!.Location);
        Assert.Equal((new MapPosition(0, 0), new MapPosition(4, 0)), (state.GetHero(A).Position, state.GetHero(B).Position));
        Assert.Null(state.HeroAt(place.VisitPosition));
    }

    [Fact]
    public void TwoClaims_UsePlayerOrder_AndNeitherSideEntersTheMarker()
    {
        var state = Create("A.B");
        state.Setup.SetRules(Arena);
        var place = Add<CombatPlace>(state, BuiltInMapObjects.CombatPlace, 1, 0);
        ToBattleDay(Start(state));
        Assert.Equal(new DecidingBattle(place.Id, Red, B, Blue, A), state.DecidingBattle! with { Summary = null });
        Assert.Equal((new MapPosition(0, 0), new MapPosition(2, 0)), (state.GetHero(A).Position, state.GetHero(B).Position));
    }

    [Fact]
    public void RetreatingLosesTheGame()
    {
        var state = Map(out _);
        var session = Start(state);
        ToBattleDay(session);

        session.Execute(new BattleRetreatCommand(Red)).ThrowIfRejected();

        Assert.Equal([Blue], state.Outcome!.Winners);
        Assert.Equal(DecidingBattleResult.Won, state.DecidingBattle!.Result);
    }

    [Fact]
    public void ASideWithoutAHero_IsALossForBoth()
    {
        var state = Map(out _, s => s.RemoveHero(s.GetHero(B)));
        var session = Start(state);
        ToBattleDay(session);

        Assert.Equal(DecidingBattleResult.NoBattle, state.DecidingBattle!.Result);
        Assert.Null(state.Battle);
        Assert.True(state.IsOver);
        Assert.Empty(state.Outcome!.Winners);
        Assert.Equal("Nobody was left to fight the arena battle.", state.Outcome.Reason.Text); // Red never took part
    }

    [Fact]
    public void BothArmiesGone_IsADraw_ALossForBoth()
    {
        var state = Map(out _, s =>
        {
            s.GetHero(A).Army.Set(0, null);
            s.GetHero(B).Army.Set(0, null);
        });
        var session = Start(state);
        ToBattleDay(session);

        Assert.Equal(DecidingBattleResult.Draw, state.DecidingBattle!.Result);
        Assert.Empty(state.Outcome!.Winners);
    }

    [Fact]
    public void ASideWithoutAnArmy_LosesWithoutABattle()
    {
        var state = Map(out _, s => s.GetHero(B).Army.Set(0, null));
        var session = Start(state);
        ToBattleDay(session);

        Assert.Null(state.Battle);
        Assert.Equal([Blue], state.Outcome!.Winners);
    }

    [Fact]
    public void TheMapsConditions_DoNotCount_AndNobodyIsEliminatedBeforeTheBattle()
    {
        var state = Create("A........B", "..........", "..........", "..........", "..........");
        state.Setup.SetRules(Arena with { Victory = [ScenarioCondition.SurviveUntilDay(1, Red)] });
        state.GetHero(A).Army.Set(0, new CreatureStack(BuiltInCreatures.Champion, 10));
        var session = Start(state);

        Assert.False(state.IsOver);
        session.MoveTo(A, new MapPosition(9, 0)); // Red loses its only hero on day 1
        session.AutoResolve();

        Assert.False(state.IsOver);
        Assert.False(state.GetPlayer(Red).IsDefeated);
        session.EndTurn();
        session.EndTurn();
        Assert.True(state.IsOver);
        Assert.Empty(state.Outcome!.Winners); // Red had no hero for the battle
    }

    [Fact]
    public void TheComputer_NeverRetreatsFromTheArenaBattle()
    {
        var state = Map(out _, s => s.GetHero(A).Army.Set(0, new CreatureStack(BuiltInCreatures.Champion, 20)));
        state.GetPlayer(Red).IsHuman = false;
        var session = Start(state);
        var events = new List<IEvent>();
        session.Events.Subscribe<BattleEnded>(events.Add);
        session.EndTurn(); // Blue
        session.Execute(new EndTurnCommand(Red)).ThrowIfRejected();

        session.AutoResolve();

        Assert.Equal(BattleEndReason.Defeated, Assert.IsType<BattleEnded>(Assert.Single(events)).Reason);
        Assert.Equal([Blue], state.Outcome!.Winners);
    }

    [Fact]
    public void AutoCombatsPreview_OfTheArenaBattle_PromisesNoExperience()
    {
        var state = Map(out _, s => s.GetHero(A).Army.Set(0, new CreatureStack(BuiltInCreatures.Champion, 10)));
        var session = Start(state);
        ToBattleDay(session);
        var ended = new List<BattleEnded>();
        session.Events.Subscribe<BattleEnded>(ended.Add);

        var preview = session.Battles.Preview();
        session.AutoResolve();

        Assert.Equal(0, preview.Experience);
        Assert.Equal((Assert.Single(ended).Winner, 0), (preview.Winner, Assert.Single(ended).Experience));
    }
}
