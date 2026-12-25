using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Magic;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Players;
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
        Assert.True(seats.Shows(session.State.Battle!, null));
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
        Assert.True(seats.Shows(session.State.Battle!, null));
        Assert.Equal([BattleSide.Attacker], seats.SidesPlayedHere(session.State.Battle!));
        Assert.True(seats.Here(Blue));
        Assert.False(seats.Here(Red));
    }

    [Fact]
    public void ALanComputerWithNoSideInTheBattle_DoesNotOpenIt()
    {
        var session = Fight();
        var seats = session.Battles.Seats(_ => false);

        Assert.False(seats.Shows(session.State.Battle!, null));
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
        Assert.True(seats.Shows(battle, Red));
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
    [InlineData(FogMode.PermanentReveal, 14, false, false)] // ground Blue has never seen
    [InlineData(FogMode.PermanentReveal, 14, true, true)] // explored once, seen for good
    [InlineData(FogMode.ShroudWithRefog, 14, true, false)] // explored, but out of sight again
    [InlineData(FogMode.ShroudWithRefog, 4, false, true)] // beside Blue's hero
    public void OnOneComputer_AComputersBattle_IsOpenedOnlyWhereTheViewerSeesIt(FogMode fog, int redAt, bool explored, bool shown)
    {
        var state = Create(GameOptions.Default with { FogMode = fog }, "A" + new string('.', redAt - 1) + "B" + new string('.', 25 - redAt));

        var (viewer, everything, watching) = OpenedWhenRedFightsTheMonster(state, redIsComputer: true, explored);

        Assert.Equal((shown, true, true), (viewer, everything, watching));
    }

    [Theory]
    [InlineData(6, 0, false)] // the guard is seen, the hero attacking it stands in the fog beyond
    [InlineData(5, 0, true)] // one tile closer: both are seen
    [InlineData(4, 3, false)] // Veil III hides the hero four tiles away, though the guard is three away
    [InlineData(3, 3, true)] // near enough to see through the veil
    public void OnOneComputer_AComputersBattle_IsNotOpened_WhenItsHeroIsNotSeen(int redAt, int veil, bool shown)
    {
        var state = Create("A" + new string('.', redAt - 1) + "B....");
        state.GetHero(B).AddStatus(new HeroStatus(AdventureMagic.Veil, HeroStatusKind.Veil, veil, StatusExpiry.EndOfWeek));

        Assert.Equal(shown, OpenedWhenRedFightsTheMonster(state, redIsComputer: true, explored: false, side: Direction.West).Viewer);
        Assert.True(state.Fog.IsInSight(Blue, new MapPosition(redAt - 1, 0)));
    }

    [Fact]
    public void OnOneComputer_ABattleAPersonFights_IsOpened_ThoughTheViewerDoesNotSeeIt()
    {
        var state = Create("A" + new string('.', 13) + "B...........");

        Assert.True(OpenedWhenRedFightsTheMonster(state, redIsComputer: false, explored: false).Viewer);
    }

    [Theory]
    [InlineData(2, true)] // Veil II hides artifacts, not the hero
    [InlineData(3, false)]
    public void OnOneComputer_AComputersBattleInSight_IsNotOpened_WhenVeilHidesItsHero(int veil, bool shown)
    {
        var state = Create("A" + new string('.', 13) + "B...........");
        state.GetHero(B).AddStatus(new HeroStatus(AdventureMagic.Veil, HeroStatusKind.Veil, veil, StatusExpiry.EndOfWeek));

        Assert.Equal(shown, OpenedWhenRedFightsTheMonster(state, redIsComputer: true, explored: true).Viewer);
    }

    [Theory]
    [InlineData(false, true)] // a person's fight
    [InlineData(true, false)] // the computer's fight in its zone
    public void OnOneComputer_ATournamentsBattleNoPersonFights_IsNotOpened(bool redIsComputer, bool shown)
    {
        var state = Create("A........B.");
        state.Setup.SetRules(ScenarioRules.Default with { Tournament = true, MaxHeroes = 1 });

        var (viewer, everything, watching) = OpenedWhenRedFightsTheMonster(state, redIsComputer, explored: true);

        Assert.Equal((shown, shown, true), (viewer, everything, watching));
    }

    [Fact]
    public void OnOneComputer_TheComputersDecidingBattle_IsOpened_ThoughTheViewerDoesNotSeeIt()
    {
        var state = Create("A........B", "..........", "..........", "..........", "..........");
        state.Setup.SetRules(ScenarioRules.Default with { Arena = true });
        Add<CombatPlace>(state, BuiltInMapObjects.CombatPlace, 4, 4);
        var onlooker = new PlayerId(2);
        state.AddPlayer(new Player(onlooker, "Green", true));
        state.GetPlayer(Blue).IsHuman = state.GetPlayer(Red).IsHuman = false;
        var session = Start(state, revealAll: false);
        bool? opened = null;
        session.Events.Subscribe<BattleStarted>(_ => opened = session.Battles.Seats().Shows(state.Battle!, onlooker));

        while (state.DecidingBattle is null)
        {
            session.EndTurn();
        }

        Assert.True(opened);
    }

    /// <summary>
    /// Red's hero is beaten by a monster on the tile beside it: whether one computer's screen opens the battle for Blue's sight, for a viewer who
    /// sees everything, and in the replay viewer.
    /// </summary>
    private static (bool? Viewer, bool? Everything, bool? Watching) OpenedWhenRedFightsTheMonster(
        GameState state, bool redIsComputer, bool explored, Direction side = Direction.East)
    {
        state.GetPlayer(Red).IsHuman = !redIsComputer;
        var at = state.GetHero(B).Position;
        var monster = Add<MonsterGuard>(state, BuiltInMapObjects.Monster, at.X + (side == Direction.East ? 1 : -1), 0);
        (monster.Creature, monster.Count, monster.Disposition) = (BuiltInCreatures.Troll, 50, GuardDisposition.Savage);
        var session = Start(state, explored);
        session.EndTurn();
        (bool?, bool?, bool?) opened = default;
        session.Events.Subscribe<BattleStarted>(_ => opened = (
            session.Battles.Seats().Shows(state.Battle!, Blue), session.Battles.Seats().Shows(state.Battle!, null),
            session.Battles.Seats(watching: true).Shows(state.Battle!, Blue)));

        session.Execute(new StepHeroCommand(Red, B, side)).ThrowIfRejected();
        return opened;
    }
}
