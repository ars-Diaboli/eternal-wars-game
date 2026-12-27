using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Pathfinding;
using EternalWars.Core.Events;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Domain;

public class GateTests
{
    // The one-way entrance occupies one blocked cell. The exit and two-way gates use ["B", "V"].
    private static readonly string[] Field =
    [
        "A.........",
        "..........",
        "..........",
    ];

    private static (GameState State, OneWayGateEntrance Entrance, OneWayGateExit Exit) OneWayWorld()
    {
        var state = Create(Field);
        var entrance = Add<OneWayGateEntrance>(state, BuiltInMapObjects.OneWayMonolithEntrance, 2, 0);
        var exit = Add<OneWayGateExit>(state, BuiltInMapObjects.OneWayMonolithExit, 8, 0);              // landing (8,1)
        entrance.Exit = exit.Id;
        return (state, entrance, exit);
    }

    [Fact]
    public void HoverSharesOneFloodAcrossTargetsAndRefreshesAfterMovement()
    {
        var (state, _, _) = OneWayWorld();
        var session = Start(state);
        var before = PathFinder.Counters;
        for (var x = 1; x < 10; x++)
        {
            var target = new MapPosition(x, 2);
            Assert.Equal(session.Queries.FindPath(A, target)?.Turns, session.Queries.HoverTurns(A, target));
        }

        Assert.Equal(1, (PathFinder.Counters - before).Floods);
        session.Step(A, Direction.East);
        Assert.Null(session.Queries.HoverTurns(A, state.GetHero(A).Position));
        Assert.Equal(2, (PathFinder.Counters - before).Floods);
    }

    [Fact]
    public void AOneWayLinkDoesNotFloodTheWrongLevelForRoutesOrHover()
    {
        var state = CreateLevels(Field, ["..........", "..........", ".........."]);
        var entrance = Add<OneWayGateEntrance>(state, BuiltInMapObjects.OneWayMonolithEntrance, 2, 0, 1);
        entrance.Exit = Add<OneWayGateExit>(state, BuiltInMapObjects.OneWayMonolithExit, 8, 0).Id;
        // Even a usable link on the destination level cannot get the hero there.
        var local = Add<OneWayGateEntrance>(state, BuiltInMapObjects.OneWayMonolithEntrance, 4, 0, 1);
        local.Exit = Add<OneWayGateExit>(state, BuiltInMapObjects.OneWayMonolithExit, 8, 0, 1).Id;
        var session = Start(state);
        var before = PathFinder.Counters;
        Assert.Null(session.Queries.FindPath(A, entrance.VisitPosition));
        Assert.Null(session.Queries.HoverTurns(A, entrance.VisitPosition));
        Assert.Null(session.Queries.HoverTurns(A, local.VisitPosition));
        Assert.Equal(0, (PathFinder.Counters - before).Expanded);
        Assert.Equal(1, session.Queries.HoverTurns(A, new MapPosition(1, 0)));
        Assert.Equal(1, (PathFinder.Counters - before).Floods);
        Assert.Equal(1, (PathFinder.Counters - before).Searches);
    }

    [Fact]
    public void HoverCountsAFreeCrossingWithTheLastStepOfTheDay()
    {
        const string row = "....................";
        var state = CreateLevels([row, "A..................."], [row, row]);
        var gate = Add<OneWayGateEntrance>(state, BuiltInMapObjects.OneWayMonolithEntrance, 15, 0);
        var exit = Add<OneWayGateExit>(state, BuiltInMapObjects.OneWayMonolithExit, 1, 0, 1);
        gate.Exit = exit.Id;
        var session = Start(state);
        var next = exit.VisitPosition.Step(Direction.East);
        var before = PathFinder.Counters;
        Assert.Equal(2, session.Queries.HoverTurns(A, next));
        Assert.Equal(1, session.Queries.HoverTurns(A, exit.VisitPosition));
        Assert.Equal(1, session.Queries.HoverTurns(A, gate.VisitPosition));
        Assert.Equal(1, (PathFinder.Counters - before).Floods);
        Assert.Equal(0, (PathFinder.Counters - before).Searches);
        var route = session.Queries.FindPath(A, next)!;
        Assert.Equal(2, route.Turns);
        Assert.Equal(0, Assert.Single(route.Steps, s => s.Kind == PathStepKind.Teleport).Day);
    }

    [Fact]
    public void TwoFreeJumpsCanBeatBothTheDirectWalkAndASingleGate()
    {
        var state = Create("A.............................", "..............................", "..............................");
        var first = Add<OneWayGateEntrance>(state, BuiltInMapObjects.OneWayMonolithEntrance, 2, 0);
        first.Exit = Add<OneWayGateExit>(state, BuiltInMapObjects.OneWayMonolithExit, 13, 0).Id;
        var second = Add<OneWayGateEntrance>(state, BuiltInMapObjects.OneWayMonolithEntrance, 15, 0);
        second.Exit = Add<OneWayGateExit>(state, BuiltInMapObjects.OneWayMonolithExit, 27, 0).Id;
        var session = Start(state);
        var target = new MapPosition(29, 1);
        var path = session.Queries.FindPath(A, target)!;
        Assert.Equal(2, path.Steps.Count(step => step.Kind == PathStepKind.Teleport));
        Assert.Equal(new PathFinder(state).CostsFrom(A).CostTo(target), path.TotalCost);
    }

    [Fact]
    public void OneWayGate_PathTeleportsForward()
    {
        var (state, _, exit) = OneWayWorld();
        var session = Start(state);

        var path = session.Movement.FindPath(A, new MapPosition(9, 2))!;

        var teleport = Assert.Single(path.Steps, s => s.Kind == PathStepKind.Teleport);
        Assert.Equal(exit.VisitPosition, teleport.Position);
        Assert.Equal(100 + 100 + 141, path.TotalCost);
    }

    [Fact]
    public void OneWayGate_CannotBeUsedBackwards()
    {
        var (state, _, _) = OneWayWorld();
        state.GetHero(A).Position = new MapPosition(9, 2);
        var session = Start(state);

        var path = session.Movement.FindPath(A, new MapPosition(0, 2))!;

        Assert.DoesNotContain(path.Steps, s => s.Kind == PathStepKind.Teleport);
    }

    [Fact]
    public void OneWayExit_CanBeWalkedOver()
    {
        var (state, _, exit) = OneWayWorld();
        state.GetHero(A).Position = new MapPosition(7, 1);
        var session = Start(state);

        var path = session.Movement.FindPath(A, new MapPosition(9, 1))!;

        Assert.Equal(200, path.TotalCost);
        Assert.Contains(path.Steps, s => s.Position == exit.VisitPosition);
        Assert.True(session.MoveTo(A, new MapPosition(9, 1)).Arrived);
    }

    [Fact]
    public void OneWayGate_MoveToTeleportsHero()
    {
        var (state, entrance, exit) = OneWayWorld();
        var session = Start(state);
        HeroTeleported? teleported = null;
        session.Events.Subscribe<HeroTeleported>(e => teleported = e);

        var outcome = session.MoveTo(A, new MapPosition(9, 2));

        Assert.True(outcome.Arrived);
        Assert.Equal(new HeroTeleported(A, entrance.VisitPosition.Offset(-1, 0), exit.VisitPosition), teleported);
    }

    [Fact]
    public void DanglingGateLink_ActsAsDeadEndInsteadOfCrashing()
    {
        var (state, entrance, _) = OneWayWorld();
        entrance.Exit = new MapObjectId(99);
        var session = Start(state);

        Assert.DoesNotContain(session.Movement.FindPath(A, new MapPosition(9, 2))!.Steps, s => s.Kind == PathStepKind.Teleport);
        Assert.Equal(MoveResult.CollectedFromAdjacent, session.MoveTo(A, entrance.VisitPosition).StopReason);
        Assert.Equal(entrance.VisitPosition.Offset(-1, 0), state.GetHero(A).Position);
    }

    [Fact]
    public void TwoWayMonolith_WorksBothWaysOnTheSameLevel()
    {
        var state = Create(Field);
        var west = Add<TwoWayGate>(state, BuiltInMapObjects.TwoWayMonolith, 2, 0);
        var east = Add<TwoWayGate>(state, BuiltInMapObjects.TwoWayMonolith, 8, 0);
        Link(west, east);
        var session = Start(state);

        var there = session.Movement.FindPath(A, new MapPosition(9, 2))!;
        state.GetHero(A).Position = new MapPosition(9, 2);
        var back = session.Movement.FindPath(A, new MapPosition(0, 2))!;

        Assert.Contains(there.Steps, s => s.Kind == PathStepKind.Teleport && s.Position == east.VisitPosition);
        Assert.Contains(back.Steps, s => s.Kind == PathStepKind.Teleport && s.Position == west.VisitPosition);
    }

    [Fact]
    public void Editor_SetsExitAndRemovingExitUnlinksEntrancesWithUndo()
    {
        var editor = TestEditor.Blank(12, 10);
        editor.Objects.Place(BuiltInMapObjects.OneWayMonolithEntrance, new MapPosition(3, 3), out var first);
        editor.Objects.Place(BuiltInMapObjects.OneWayMonolithEntrance, new MapPosition(5, 3), out var second);
        editor.Objects.Place(BuiltInMapObjects.OneWayMonolithExit, new MapPosition(8, 3), out var exit);

        Assert.Equal(EditResult.InvalidTarget, editor.Objects.SetGateExit(first, second)); // not an exit
        Assert.Equal(EditResult.Ok, editor.Objects.SetGateExit(first, exit));
        Assert.Equal(EditResult.Ok, editor.Objects.SetGateExit(second, exit));

        editor.Objects.Remove(exit);
        Assert.Null(Entrance(editor, first).Exit);
        Assert.Null(Entrance(editor, second).Exit);

        editor.Undo();
        Assert.Equal(exit, Entrance(editor, first).Exit);
        Assert.Equal(exit, Entrance(editor, second).Exit);
    }

    [Fact]
    public void Validator_ReportsUnusedExitsAndEntrancesWithoutExit()
    {
        var editor = TestEditor.Blank(12, 10);
        editor.Objects.Place(BuiltInMapObjects.OneWayMonolithEntrance, new MapPosition(3, 3), out _);
        editor.Objects.Place(BuiltInMapObjects.OneWayMonolithExit, new MapPosition(8, 3), out _);

        var issues = MapValidator.Validate(editor.Scenario);

        Assert.Contains(issues, i => i.Message.Contains("has no exit"));
        Assert.Contains(issues, i => i.Message.Contains("not used by any entrance"));
    }

    private static OneWayGateEntrance Entrance(MapEditorSession editor, MapObjectId id) =>
        (OneWayGateEntrance)editor.Scenario.GetObject(id);
}
