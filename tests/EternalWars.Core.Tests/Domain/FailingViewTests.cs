using EternalWars.Core.Data.Maps;
using EternalWars.Core.Data.Records;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Events;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Domain;

/// <summary>
/// A view (a subscriber of <see cref="GameSession.Events"/>) that throws while a command runs (ADR-524): the rules finish the command, it is
/// logged and the game settled as with no failing view, so a save replays to the same game; then the failure reaches the caller of
/// <see cref="GameSession.Execute"/>.
/// </summary>
public class FailingViewTests
{
    private static readonly MapDocument Map = MapConverter.ToDocument(Create("A.....", "......", ".....B"));

    private static readonly GameCommand Walk = new MoveHeroCommand(Blue, A, new MapPosition(4, 0));

    [Fact]
    public void AViewThatThrows_OnACommandsEvent_LeavesTheCommandLoggedAndTheGameSettled_ThenTheFailureReachesTheCaller()
    {
        var clean = Session();
        clean.Execute(Walk).ThrowIfRejected();
        var failing = Session();
        var thrown = 0;
        failing.Events.Subscribe<HeroMoved>(_ =>
        {
            if (thrown++ == 0)
            {
                throw new KeyNotFoundException("a view's bug");
            }
        });

        var e = Assert.Throws<KeyNotFoundException>(() => failing.Execute(Walk));

        Assert.Equal("a view's bug", e.Message);
        Assert.Equal(4, thrown); // every step's event still reached the view
        Assert.Equal([Walk], failing.CommandLog);
        Assert.Equal(new MapPosition(4, 0), failing.State.GetHero(A).Position);
        Assert.Equal(GameStateDigest.Describe(clean.State), GameStateDigest.Describe(failing.State));
        Assert.Equal(GameStateDigest.Compute(clean.State), Replayed(failing));
    }

    [Fact]
    public void AViewThatThrows_OnTheTurnsEnd_LetsTheNextTurnStart()
    {
        var clean = Session();
        clean.Execute(new EndTurnCommand(Blue)).ThrowIfRejected();
        var failing = Session();
        failing.Events.Subscribe<TurnEnded>(_ => throw new InvalidOperationException("a view's bug"));

        Assert.Throws<InvalidOperationException>(() => failing.Execute(new EndTurnCommand(Blue)));

        Assert.True(failing.State.IsTurnOf(Red));
        Assert.Equal(GameStateDigest.Describe(clean.State), GameStateDigest.Describe(failing.State));
        Assert.Equal(GameStateDigest.Compute(clean.State), Replayed(failing));
    }

    [Fact]
    public void AViewThatRefuses_IsNotTakenForTheRulesRefusal_TheCommandStaysDone()
    {
        var clean = Session();
        clean.Execute(Walk).ThrowIfRejected();
        var failing = Session();
        var thrown = false;
        failing.Events.Subscribe<HeroMoved>(_ =>
        {
            if (!thrown)
            {
                thrown = true;
                throw new CommandRefusedException(KeyedLine.Written("Unknown map object 99.")); // an id that has just gone
            }
        });

        var e = Assert.Throws<CommandRefusedException>(() => failing.Execute(Walk));

        Assert.Equal("Unknown map object 99.", e.Message);
        Assert.Equal([Walk], failing.CommandLog);
        Assert.Equal(GameStateDigest.Describe(clean.State), GameStateDigest.Describe(failing.State));
        Assert.Equal(GameStateDigest.Compute(clean.State), Replayed(failing));
    }

    [Fact]
    public void SeveralFailures_ComeOutAsOneAggregate_InOrder_AndTheOtherViewsHearEveryEvent()
    {
        var failing = Session();
        var steps = 0;
        failing.Events.Subscribe<HeroMoved>(e => throw new InvalidOperationException($"step to {e.To.X}"));
        failing.Events.Subscribe<HeroMoved>(_ => steps++);
        var executed = 0;
        failing.Events.Subscribe<CommandExecuted>(_ => executed++);

        var all = Assert.Throws<AggregateException>(() => failing.Execute(Walk));

        Assert.Equal(["step to 1", "step to 2", "step to 3", "step to 4"], all.InnerExceptions.Select(i => i.Message));
        Assert.Equal((4, 1), (steps, executed));
        Assert.Equal([Walk], failing.CommandLog);
    }

    [Fact]
    public void ARefusal_WithAFailingView_StillChangesNothing_LogsNothing_AndThrowsNothing()
    {
        var session = Session();
        session.Events.Subscribe<IEvent>(_ => throw new InvalidOperationException("a view's bug"));
        var before = GameStateDigest.Describe(session.State);

        var result = session.Execute(new MoveHeroCommand(Blue, B, new MapPosition(4, 1))); // Red's hero

        Assert.False(result.IsAccepted);
        Assert.Empty(session.CommandLog);
        Assert.Equal(before, GameStateDigest.Describe(session.State));
    }

    [Fact]
    public void AViewThatThrows_WhileTheGameStarts_LetsItStartInFull()
    {
        var clean = Session();
        var failing = new GameSession(MapConverter.ToGameState(Map));
        failing.Events.Subscribe<GameStarted>(_ => throw new InvalidOperationException("a view's bug"));
        var turns = new List<TurnStarted>();
        failing.Events.Subscribe<TurnStarted>(turns.Add);

        Assert.Throws<InvalidOperationException>(failing.Start);

        Assert.Equal([new TurnStarted(Blue, failing.State.Date)], turns);
        Assert.Equal(GameStateDigest.Describe(clean.State), GameStateDigest.Describe(failing.State));
        failing.Execute(new EndTurnCommand(Blue)).ThrowIfRejected(); // and is played on: what the views threw was handed over once
    }

    private static GameSession Session()
    {
        var session = new GameSession(MapConverter.ToGameState(Map));
        session.Start();
        return session;
    }

    /// <summary>The digest of the game saved and loaded again (replayed from its log).</summary>
    private static string Replayed(GameSession session) =>
        GameStateDigest.Compute(GameReplay.Replay(GameRecordSerializer.Deserialize(GameRecordSerializer.Serialize(GameReplay.Record(Map, session)))).State);
}
