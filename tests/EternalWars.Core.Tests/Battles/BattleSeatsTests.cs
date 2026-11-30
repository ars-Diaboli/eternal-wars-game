using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Scenarios;
using EternalWars.Core.Events;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Battles;

/// <summary>
/// The open battle's seats at a screen (ADR-452): who chooses the width, deploys or acts there, whom it waits for, who may hand the battle to
/// quick combat and which battles it opens; on one computer (hot-seat), against the computer, at each computer of a LAN game, and in the replay
/// viewer.
/// </summary>
public class BattleSeatsTests
{
    /// <summary>A LAN game's seats at Blue's computer: Red plays on another (as the game app's <c>PlaysHere</c> from the director).</summary>
    private static Func<PlayerId, bool> AtBluesComputer(GameSession session)
    {
        var director = new GameDirector(session, new LocalSeats { PlaysElsewhere = p => p == Red });
        return p => !director.PlaysElsewhere(p);
    }

    /// <summary>Hero A (Blue) attacks hero B (Red) next to it, with the given Tactics; Red is a person unless <paramref name="redIsComputer"/>.</summary>
    private static GameSession Fight(SkillLevel blueTactics = SkillLevel.None, SkillLevel redTactics = SkillLevel.None, bool redIsComputer = false)
    {
        var state = Create("A.B", "...");
        state.GetHero(A).Tactics = blueTactics;
        state.GetHero(B).Tactics = redTactics;
        state.GetPlayer(Red).IsHuman = !redIsComputer;
        var session = Start(state);
        session.MoveTo(A, new MapPosition(2, 0));
        return session;
    }

    /// <summary>Lets each person's stack defend until a stack of <paramref name="side"/> is to act.</summary>
    private static void ActUntil(GameSession session, BattleSide side)
    {
        for (var i = 0; i < 20 && session.State.Battle is { ActiveUnit: { } active } && active.Side != side; i++)
        {
            session.Execute(new BattleDefendCommand(session.Battles.Commander(active.Side)!.Value)).ThrowIfRejected();
        }

        Assert.Equal(side, session.State.Battle?.ActiveUnit?.Side);
    }

    [Fact]
    public void HotSeat_EachPersonActsAtThisScreen_AndEitherMayQuickCombat()
    {
        var session = Fight();
        var seats = session.Battles.Seats();

        ActUntil(session, BattleSide.Attacker);
        Assert.Equal((Blue, (PlayerId?)null), (seats.Commander, seats.WaitingFor));
        ActUntil(session, BattleSide.Defender);
        Assert.Equal((Red, (PlayerId?)null), (seats.Commander, seats.WaitingFor));

        Assert.Equal([Blue, Red], seats.People);
        Assert.Equal(Blue, seats.QuickCombatPlayer); // the first side's commander
        Assert.True(seats.Shows(session.State.Battle!));
        Assert.Equal([BattleSide.Attacker, BattleSide.Defender], seats.SidesPlayedHere(session.State.Battle!).Order());
        Assert.Null(seats.Deployer);
        Assert.Null(seats.WidthChooser);
    }

    [Fact]
    public void AComputerSide_IsTheAis_SoNobodyCommandsItHere()
    {
        var session = Fight(redIsComputer: true);
        var seats = session.Battles.Seats();
        var battle = session.State.Battle!;

        Assert.Equal([Blue], seats.People);
        Assert.Equal(Blue, seats.QuickCombatPlayer);
        Assert.Equal([BattleSide.Attacker], seats.SidesPlayedHere(battle));
        if (battle.ActiveUnit is { Side: BattleSide.Attacker })
        {
            Assert.Equal(Blue, seats.Commander);
        }

        Assert.Null(seats.WaitingFor); // the computer's moves are the session's own
    }

    [Fact]
    public void ALanSeat_CommandsItsOwnSide_WaitsForTheOther_AndQuickCombatIsNotOffered()
    {
        var session = Fight();
        var seats = session.Battles.Seats(AtBluesComputer(session));

        ActUntil(session, BattleSide.Attacker);
        Assert.Equal((Blue, (PlayerId?)null), (seats.Commander, seats.WaitingFor));
        ActUntil(session, BattleSide.Defender);
        Assert.Equal(((PlayerId?)null, Red), (seats.Commander, seats.WaitingFor));

        Assert.Null(seats.QuickCombatPlayer); // a side is commanded on another computer (ADR-195)
        Assert.True(seats.Shows(session.State.Battle!));
        Assert.Equal([BattleSide.Attacker], seats.SidesPlayedHere(session.State.Battle!));
        Assert.True(seats.Here(Blue));
        Assert.False(seats.Here(Red));
    }

    [Fact]
    public void ALanComputerWithNoSideInTheBattle_DoesNotOpenIt()
    {
        var session = Fight();
        var seats = session.Battles.Seats(_ => false);

        Assert.False(seats.Shows(session.State.Battle!));
        Assert.Null(seats.Commander);
        Assert.Null(seats.QuickCombatPlayer);
        Assert.NotNull(seats.WaitingFor);
    }

    [Fact]
    public void Watching_CommandsNothing_AndOpensEveryBattle()
    {
        var session = Fight(blueTactics: SkillLevel.Basic);
        var seats = session.Battles.Seats(watching: true);
        var battle = session.State.Battle!;

        Assert.Equal(BattlePhase.Deploying, battle.Phase);
        Assert.Equal((null, null, null, null, null), (seats.WidthChooser, seats.Deployer, seats.Commander, seats.WaitingFor, seats.QuickCombatPlayer));
        Assert.True(seats.Shows(battle));
        Assert.Empty(seats.SidesPlayedHere(battle));
        Assert.Equal([Blue, Red], seats.People); // who commands the sides, all the same
    }

    [Fact]
    public void Deploying_TheDeployerPlacesHere_OrTheOtherComputerWaitsForThem()
    {
        var session = Fight(blueTactics: SkillLevel.Basic);
        Assert.Equal(BattlePhase.Deploying, session.State.Battle!.Phase);

        var here = session.Battles.Seats();
        Assert.Equal((Blue, (PlayerId?)null, (PlayerId?)null), (here.Deployer, here.Commander, here.WaitingFor));

        var atReds = session.Battles.Seats(p => p == Red);
        Assert.Equal(((PlayerId?)null, Blue), (atReds.Deployer, atReds.WaitingFor));

        session.Execute(new BattleStartCommand(Blue)).ThrowIfRejected();
        Assert.Null(here.Deployer);
        Assert.NotNull(here.Commander);
    }

    [Fact]
    public void ChoosingTheWidth_TheChooserChoosesHere_AndNobodyDeploysOrActsYet()
    {
        var session = Fight(blueTactics: SkillLevel.Expert, redTactics: SkillLevel.Basic);
        Assert.Equal(BattlePhase.ChoosingWidth, session.State.Battle!.Phase);

        var here = session.Battles.Seats();
        Assert.Equal((Blue, (PlayerId?)null, (PlayerId?)null, (PlayerId?)null), (here.WidthChooser, here.Deployer, here.Commander, here.WaitingFor));
        Assert.Null(session.Battles.Seats(p => p == Red).WidthChooser);

        session.Execute(new ChooseBattleWidthCommand(Blue, BattleState.DefaultWidth)).ThrowIfRejected();
        Assert.Null(here.WidthChooser);
        Assert.Equal(Blue, here.Deployer); // the better Tactics also deploys (ADR-072)
    }

    [Theory]
    [InlineData(true, true)] // a person's fight
    [InlineData(false, false)] // the computer's fight in its zone
    public void OnOneComputer_ATournamentsBattleNoPersonFights_IsNotOpened(bool person, bool shown)
    {
        var state = Create("A........B");
        state.Setup.SetRules(ScenarioRules.Default with { Tournament = true, MaxHeroes = 1 });
        state.GetPlayer(Blue).IsHuman = person;
        var monster = Add<MonsterGuard>(state, BuiltInMapObjects.Monster, 1, 0);
        (monster.Creature, monster.Count, monster.Disposition) = (BuiltInCreatures.Troll, 50, GuardDisposition.Savage);
        var session = Start(state);
        bool? seen = null, watched = null;
        session.Events.Subscribe<BattleStarted>(_ => (seen, watched) = (session.Battles.Seats().Shows(state.Battle!), session.Battles.Seats(watching: true).Shows(state.Battle!)));

        session.Execute(new StepHeroCommand(Blue, A, Direction.East)).ThrowIfRejected();

        Assert.Equal((shown, true), (seen, watched));
    }
}
