using EternalWars.Core.Domain.AI;
using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.MapEvents;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Pathfinding;
using EternalWars.Core.Network;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Network;

public partial class LanGameTests
{
    private static readonly MapPosition Beyond = new(8, 1);

    private static GameState Corridor(string row)
    {
        var wall = new string('#', row.Length);
        return Create(Refog, wall, row, wall);
    }

    private static QuestSite VerticalGate(GameState state, int x)
    {
        var gate = new QuestSite(state.NextObjectId(), MapObjectCatalog.Default.Get(BuiltInMapObjects.QuestGate), new MapPosition(x, 0));
        gate.WithOrientation(new Orientation(1));
        state.AddObject(gate);
        return gate;
    }

    [Fact]
    public void JoiningWithAHalfOpenPuzzle_GetsOnlyTheSeatsOpenedCells()
    {
        var rows = Enumerable.Repeat(new string('.', 30), 30).ToArray();
        rows[2] = "...B" + new string('.', 26);
        rows[29] = "A" + new string('.', 29);
        var state = Create(Refog, rows);
        Add<Obelisk>(state, BuiltInMapObjects.Obelisk, 3, 1);
        Add<Obelisk>(state, BuiltInMapObjects.Obelisk, 6, 1);
        var session = Start(state, revealAll: false);
        session.EndTurn();
        session.Step(B, Direction.North);

        using var host = new GameHost(session, [Red]);
        using var client = Join(host);
        var view = client.Session!.State;
        var puzzle = Assert.IsType<PuzzleReport>(PuzzleReport.For(view, Red));
        Assert.Equal(200, puzzle.Cells.Count);
        Assert.Equal(PuzzleReport.For(state, Red)!.Cells, puzzle.Cells);
        Assert.Null(puzzle.Mark);
        Assert.Null(puzzle.Level);
        Assert.Null(view.Grail.Position);
        Assert.Null(PuzzleReport.For(view, Blue));
    }

    private static MapEventDefinition Quest(params QuestStage[] stages) =>
        new("private-script", MapEventKind.Quest, []) { Stages = stages };

    private static (GameSession Session, QuestSite Site) Gate(EventCondition requirement, int secret = 0)
    {
        var state = Corridor("A...........B........");
        var site = VerticalGate(state, 9);
        site.Quest = "private-script";
        state.Setup.SetMapEvents(new MapEventSet
        {
            Variables = new Dictionary<string, int> { ["private-variable"] = secret },
            Events =
            [
                Quest(new QuestStage(requirement, "private-proposal", [])),
                new MapEventDefinition("switch", MapEventKind.Hero, [new EnableEventAction(site.Quest, false)]),
            ],
            Cells = [new EventCell(1, 1, 0, "switch")],
        });
        return (Start(state, revealAll: false), site);
    }

    private static void LeaveSite(GameSession session, QuestSite site)
    {
        session.EndTurn();
        for (var i = 0; i < 8; i++)
        {
            Assert.Equal(MoveResult.Moved, session.Step(B, Direction.East));
        }

        Assert.False(session.State.Fog.IsInSight(Red, site.VisitPosition));
        Assert.NotNull(session.State.Memory.Get(Red, site.Id));
        session.EndTurn();
    }

    private static void CompareRoutes(GameSession session, GameSession view, QuestSite site, bool through)
    {
        var entrance = site.VisitPosition;
        var beyond = entrance.Offset(-1, 0);
        Assert.Equal(through, RouteRules.WalksOver(session.State, session.State.GetHero(B), entrance, RouteView.Owner));
        Assert.Equal(through, RouteRules.WalksOver(view.State, view.State.GetHero(B), entrance, RouteView.Owner));
        Assert.Equal(session.Movement.FindPath(B, entrance)!.Steps, view.Movement.FindPath(B, entrance)!.Steps);
        var route = session.Movement.FindPath(B, beyond);
        Assert.Equal(through, route is not null);
        Assert.Equal(route?.Steps, view.Movement.FindPath(B, beyond)?.Steps);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GateRoutes_FollowTheViewersDay_WithoutSendingTheScript(bool refog)
    {
        var tomorrow = new ArithmeticExpr(ArithmeticOp.Add, new QuantityExpr(Quantity.Day), new NumberExpr(1));
        var (session, site) = Gate(new AllCondition([new PlayerIsCondition(Red.Value),
            new NotCondition(new CompareCondition(tomorrow, CompareOp.Less, new NumberExpr(4)))]));
        if (refog)
        {
            LeaveSite(session, site);
        }

        using var host = new GameHost(session, [Red]);
        using var client = Join(host);
        var view = client.Session!;
        CompareRoutes(session, view, site, through: false);
        Assert.True(view.State.MapEvents.Set.IsEmpty);
        Assert.Empty(QuestObjective.For(view.State, Red));
        Assert.False(AdventureReport.CanShow(view.State, Red, new MapPosition(0, 0)));
        Assert.Null(Assert.IsType<QuestSite>(view.State.FindObject(site.Id)).Quest);
        for (var day = session.State.Date.AbsoluteDay; day < 3; day++)
        {
            session.EndTurn();
            Pump(host, client);
            view.Execute(new EndTurnCommand(Red)).ThrowIfRejected();
            Pump(host, client);
        }

        CompareRoutes(session, view, site, through: true);
        session.EndTurn();
        Pump(host, client);
        view.Execute(new MoveHeroCommand(Red, B, Beyond)).ThrowIfRejected();
        Pump(host, client);
        Assert.Equal(Beyond, session.State.GetHero(B).Position);
        Assert.Equal(Beyond, view.State.GetHero(B).Position);
        var entry = Assert.Single(QuestObjective.For(view.State, Red));
        Assert.Equal(QuestStatus.Completed, entry.Status);
        Assert.Equal(site.VisitPosition, entry.Destination(view.State, Red));
        Assert.Empty(QuestObjective.For(view.State, Blue));
        Assert.Equal(0, site.Stage);
    }

    [Fact]
    public void JoiningAfterRefog_DisablingAGateIsOnlyDiscoveredOnReturn()
    {
        var (session, site) = Gate(QuestForms.Level(1, "Pass").Requirement);
        LeaveSite(session, site);
        Assert.Equal(MoveResult.Moved, session.Step(A, Direction.East));
        Assert.False(session.State.MapEvents.IsEnabled(site.Quest!));
        Assert.False(RouteRules.Passable(session.State, session.State.GetHero(B), site.VisitPosition, RouteView.Full));
        using var host = new GameHost(session, [Red]);
        using var client = Join(host);
        var view = client.Session!;
        CompareRoutes(session, view, site, through: true);

        session.EndTurn();
        Pump(host, client);
        view.Execute(new MoveHeroCommand(Red, B, Beyond)).ThrowIfRejected();
        Pump(host, client);
        Assert.True(session.State.Fog.IsInSight(Red, site.VisitPosition));
        Assert.True(session.State.GetHero(B).Position.X > site.VisitPosition.X);
        CompareRoutes(session, view, site, through: false);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void AHiddenVariableCannotBeProbedByPlanning_TheActualStepStillChecksIt(int secret)
    {
        var variable = new ArithmeticExpr(ArithmeticOp.Add, new NumberExpr(1), new VariableExpr("private-variable"));
        var (session, site) = Gate(new NotCondition(new CompareCondition(variable, CompareOp.Equal, new NumberExpr(1))), secret);
        using var host = new GameHost(session, [Red]);
        using var client = Join(host);
        var view = client.Session!;
        CompareRoutes(session, view, site, through: false);
        Assert.Empty(view.State.MapEvents.Variables);
        session.EndTurn();
        Pump(host, client);
        view.Execute(new MoveHeroCommand(Red, B, site.VisitPosition)).ThrowIfRejected();
        Pump(host, client);
        Assert.Equal(secret == 1, session.State.GetHero(B).Position == site.VisitPosition);
        Assert.Equal(secret == 0, view.State.PendingDecision is not null);
        var entry = Assert.Single(QuestObjective.For(view.State, Red));
        Assert.DoesNotContain("private-variable", entry.Requirement);
        Assert.Contains("Checked at the site", entry.Requirement);
        Assert.Equal(secret == 0 ? QuestStatus.Active : QuestStatus.Completed, entry.Status);
    }

    [Fact]
    public void JoiningWithAGate_ToleratesUnknownResourcesAndLargeSplitStacks()
    {
        var state = Corridor("A...........B........");
        var gate = VerticalGate(state, 9);
        gate.Quest = "private-script";
        state.GetHero(B).Army.Set(1, new CreatureStack(BuiltInCreatures.Footman, int.MaxValue));
        var resource = new CompareCondition(new QuantityExpr(Quantity.Resource, "99"), CompareOp.Equal, new NumberExpr(0));
        var troops = new CompareCondition(new QuantityExpr(Quantity.Creatures, BuiltInCreatures.Footman), CompareOp.Equal, new NumberExpr(int.MaxValue));
        state.Setup.SetMapEvents(new MapEventSet { Events = [Quest(new QuestStage(new AllCondition([resource, troops]), "Pass", []))] });
        var session = Start(state, revealAll: false);
        using var host = new GameHost(session, [Red]);
        using var client = Join(host);
        CompareRoutes(session, client.Session!, gate, through: true);
    }

    [Fact]
    public void GatePasses_AreSpecificToTheHeroAndOmitUnseenGates()
    {
        var state = Corridor("A.C..............B");
        var gate = VerticalGate(state, 4);
        var hidden = VerticalGate(state, 13);
        gate.Quest = "private-script";
        hidden.Quest = "unseen";
        state.GetHero(C).Attack = 10;
        state.Setup.SetMapEvents(new MapEventSet
        {
            Events = [Quest(QuestForms.PrimaryStats(10, 0, 0, 0, "Pass")), Quest(QuestForms.Level(1, "Pass")) with { Name = "unseen" }],
        });
        var session = Start(state, revealAll: false);
        using var host = new GameHost(session, [Blue]);
        using var client = Join(host);
        var view = client.Session!;
        Assert.Null(view.State.FindObject(hidden.Id));
        var remote = Assert.IsType<QuestSite>(view.State.GetObject(gate.Id));
        Assert.Equal(new Orientation(1), remote.Orientation);
        Assert.Equal(["B", "V", "B"], remote.Footprint.Rows);
        Assert.False(RouteRules.Passable(view.State, view.State.GetHero(A), gate.VisitPosition, RouteView.Owner));
        Assert.True(RouteRules.Passable(view.State, view.State.GetHero(C), gate.VisitPosition, RouteView.Owner));
        Assert.Equal(session.Movement.FindPath(C, new MapPosition(5, 1))!.Steps, view.Movement.FindPath(C, new MapPosition(5, 1))!.Steps);
    }

    [Fact]
    public void ARevealRefreshesTheRememberedHutStageEvenOutsideSight()
    {
        var state = Create(Refog, ".....................", "........A...B........");
        var hut = Add<QuestSite>(state, BuiltInMapObjects.SeerHut, 8, 0);
        hut.Quest = "private-script";
        state.Setup.SetMapEvents(new MapEventSet
        {
            Events = [Quest(QuestForms.Level(1, "First"), QuestForms.Level(2, "Second")),
                new MapEventDefinition("look", MapEventKind.Hero, [new RevealAction(9, 1, 0, 2)])],
            Cells = [new EventCell(19, 1, 0, "look")],
        });
        var session = Start(state, revealAll: false);
        LeaveSite(session, hut);
        using var host = new GameHost(session, [Red]);
        using var client = Join(host);
        var view = client.Session!;
        session.Visit(A, hut);
        session.Execute(new AnswerMapEventCommand(Blue, 0)).ThrowIfRejected();
        session.Execute(new AnswerMapEventCommand(Blue, 0)).ThrowIfRejected();
        session.EndTurn();
        Pump(host, client);
        Assert.Equal(1, hut.Stage);
        Assert.Equal(0, Assert.IsType<QuestSite>(view.State.FindObject(hut.Id)).Stage);
        Assert.Equal(session.Movement.FindPath(B, hut.VisitPosition)!.Steps, view.Movement.FindPath(B, hut.VisitPosition)!.Steps);
        view.Execute(new StepHeroCommand(Red, B, Direction.West)).ThrowIfRejected();
        Pump(host, client);
        Assert.False(state.Fog.IsInSight(Red, hut.VisitPosition));
        Assert.Equal(1, Assert.IsType<QuestSite>(view.State.FindObject(hut.Id)).Stage);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ARememberedGuard_KeepsItsLastSeenStageAndBlocksUntilRediscovered(bool remove)
    {
        var state = Create(Refog, "........A...B........");
        var site = Add<QuestSite>(state, BuiltInMapObjects.QuestGuard, 9, 0);
        site.Quest = "private-script";
        state.Setup.SetMapEvents(new MapEventSet
        {
            Events = [Quest(QuestForms.Level(1, "First"), QuestForms.Level(1, "Second"), QuestForms.BePlayer(Blue.Value, "Third"))],
        });
        var session = Start(state, revealAll: false);
        void Complete(int stage)
        {
            Assert.Equal(MoveResult.QuestVisited, session.Step(A, Direction.East));
            session.Execute(new AnswerMapEventCommand(Blue, 0)).ThrowIfRejected();
            Assert.Equal(stage, site.Stage);
            if (stage < 3)
            {
                session.Execute(new AnswerMapEventCommand(Blue, 0)).ThrowIfRejected();
            }
        }

        Complete(1);
        LeaveSite(session, site);
        using var host = new GameHost(session, [Red]);
        using var client = Join(host);
        var view = client.Session!;
        var removed = Record<MapObjectRemoved>(view);
        var ai = new AiContext(session, AiWeights.Default, controlHumanSlots: true);
        var values = new TargetValuer(ai, new ThreatMap(ai));
        var worth = values.QuestWorth(state.GetHero(B), site);
        Assert.True(worth > 0);
        Assert.Equal(site.Position, values.ChooseTarget(state.GetHero(B), []));
        Complete(2);
        if (remove)
        {
            Complete(3);
        }

        Pump(host, client);
        CompareRoutes(session, view, site, through: false);
        Assert.Equal(1, Assert.IsType<QuestSite>(view.State.FindObject(site.Id)).Stage);
        Assert.Empty(removed);
        Assert.Equal(worth, values.QuestWorth(state.GetHero(B), site));
        Assert.Equal(site.Position, values.ChooseTarget(state.GetHero(B), []));
        Assert.True(session.MoveTo(A, new MapPosition(3, 0)).Arrived);
        session.EndTurn();
        Pump(host, client);
        view.Execute(new MoveHeroCommand(Red, B, new MapPosition(13, 0))).ThrowIfRejected();
        Pump(host, client);
        Assert.True(state.Fog.IsInSight(Red, site.Position));
        Assert.Equal(remove ? null : (int?)2, (view.State.FindObject(site.Id) as QuestSite)?.Stage);
        CompareRoutes(session, view, site, through: remove);
    }
}
