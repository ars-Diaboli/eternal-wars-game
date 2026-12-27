using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Pathfinding;
using EternalWars.Core.Domain.Players;
using EternalWars.Core.Network;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Domain;

/// <summary>
/// A player's routes are planned over what the player remembers of the map's objects, and the hero that walks one meets the map as it is
/// (ADR-542): what changed out of sight does not show in a route; what the walk meets in truth is the rule's outcome; what comes into sight on
/// the way stops the walk where the rest of the route no longer holds.
/// </summary>
public class RouteMemoryTests
{
    private static readonly PlayerId Green = new(2);

    private static readonly GameOptions Refog = new(FogMode.ShroudWithRefog, RefogMargin: 0);

    /// <summary>A corridor along row 1, rock above and below; Blue's A at x 10, Red's B at x 38. Every tile explored, objects seen only in sight.</summary>
    private static GameState Corridor(GameOptions options)
    {
        var rock = new string('#', 40);
        return Create(options, rock, "..........A...........................B.", rock);
    }

    [Fact]
    [Trait("Category", "Guard")]
    public void InSight_TheRememberedMap_IsTheLiveMap()
    {
        // Every kind of cell a route asks about, all in Blue's sight: the memory's indexes answer as the live map's.
        var state = Create(Refog, "........", "........", "....A...", "........", "........");
        var monster = Add<MonsterGuard>(state, BuiltInMapObjects.Monster, 6, 1);
        (monster.Creature, monster.Count) = (BuiltInCreatures.Footman, 1);
        Add<MapGarrison>(state, BuiltInMapObjects.Garrison, 0, 4).Owner = Red;
        Add<BorderPost>(state, BuiltInMapObjects.ColouredId(BuiltInMapObjects.BorderGuard, ObjectColour.Green), 4, 4);
        Add<TwoWayGate>(state, BuiltInMapObjects.TwoWayMonolith, 7, 3);
        Start(state);
        var known = RouteMap.Of(state, Blue, RouteView.Owner);
        var live = RouteMap.Live(state);

        for (var y = 0; y < state.Map.Height; y++)
        {
            for (var x = 0; x < state.Map.Width; x++)
            {
                var tile = new MapPosition(x, y);
                Assert.True(state.Fog.IsInSight(Blue, tile));
                Assert.Equal(live.IsGuarded(tile), known.IsGuarded(tile));
                Assert.Equal(Describe(live.CellAt(tile)), Describe(known.CellAt(tile)));
            }
        }

        static string Describe(RouteCell? cell) => cell is { } c ? $"{c.Id} {c.Kind} {c.Cell} {c.Owner} {c.VisitPosition}" : "-";
    }

    [Fact]
    public void ABorderGuardThatLeftUnseen_StillBarsTheRoute_UntilTheHeroSeesItGone()
    {
        var state = Corridor(Refog);
        var guard = Add<BorderPost>(state, BuiltInMapObjects.ColouredId(BuiltInMapObjects.BorderGuard, ObjectColour.Green), 14, 1);
        state.GetPlayer(Red).AddKey(ObjectColour.Green);
        var session = Start(state);
        var target = new MapPosition(20, 1);
        Walk(session, A, new MapPosition(1, 1)); // the guard out of Blue's sight

        NextTurnOf(session, Red);
        Walk(session, B, new MapPosition(15, 1));
        session.Visit(B, guard); // Red's key holder clears the guard, unseen by Blue
        Walk(session, B, new MapPosition(13, 1));
        Walk(session, B, new MapPosition(30, 1));
        Assert.Null(state.FindObject(guard.Id));
        NextTurnOf(session, Blue);

        Assert.Null(session.Movement.FindPath(A, target)); // Blue holds no key and remembers the guard standing
        Assert.NotNull(new PathFinder(state).FindPath(A, target, respectFog: false));

        Walk(session, A, new MapPosition(10, 1)); // the guard's tile in sight: seen gone
        Assert.NotNull(session.Movement.FindPath(A, target));
    }

    [Fact]
    public void AnAllysGarrisonRetakenUnseen_StillLetsTheRouteThrough_AndTheWalkStopsWhenItComesIntoSight()
    {
        var state = Allied(Corridor(Refog));
        var garrison = Add<MapGarrison>(state, BuiltInMapObjects.VerticalGarrison, 14, 0); // entrance (14, 1), across the corridor
        garrison.Owner = Green;
        var session = Start(state);
        var target = new MapPosition(20, 1);
        Walk(session, A, new MapPosition(1, 1));

        NextTurnOf(session, Red);
        Walk(session, B, garrison.VisitPosition); // Red never saw it: its route ran over the entrance, and the visit takes the empty garrison
        Walk(session, B, new MapPosition(30, 1));
        Assert.Equal(Red, garrison.Owner);
        NextTurnOf(session, Blue);

        var route = session.Movement.FindPath(A, target);
        Assert.NotNull(route); // Blue remembers its ally's flag: a pass (ADR-070)
        Assert.Contains(route.Steps, s => s.Position == garrison.VisitPosition);
        Assert.Null(new PathFinder(state).FindPath(A, target, respectFog: false));

        state.GetHero(A).MovementPoints = 10_000;
        var outcome = session.MoveTo(A, target);

        // Seen in time: the rest of the route ran through an enemy's garrison, so the hero stopped before it.
        Assert.Equal(MoveResult.Interrupted, outcome.StopReason);
        Assert.InRange(state.GetHero(A).Position.X, 8, 13);
        Assert.Null(session.Movement.FindPath(A, target));
        Assert.Equal(garrison.VisitPosition, session.Movement.FindPath(A, garrison.VisitPosition)?.Destination);
    }

    [Fact]
    public void ABlockerThatAppearedUnseen_StopsTheWalk_WhenItComesIntoSight()
    {
        var state = Corridor(Refog);
        var session = Start(state);
        Unseen<TwoWayGate>(state, BuiltInMapObjects.TwoWayMonolith, 17, 1); // blocks (17, 1); its entrance below is rock
        var target = new MapPosition(20, 1);
        var route = session.Movement.FindPath(A, target);
        Assert.NotNull(route);

        state.GetHero(A).MovementPoints = 10_000;
        var outcome = session.MoveTo(A, target);

        Assert.Equal(MoveResult.Interrupted, outcome.StopReason);
        Assert.InRange(state.GetHero(A).Position.X, 11, 16);
        Assert.Null(session.Movement.FindPath(A, target)); // remembered now
    }

    // Moving meets the real map. Each world below hides a difference from Blue's memory (an object placed or changed with no one noticing), which
    // a game makes only out of sight: the walk meets it as it is.

    [Fact]
    public void ACellBlockedInTruth_StopsTheHeroBeforeIt_WithItsMovementKept()
    {
        var state = Corridor(GameOptions.Default);
        var session = Start(state);
        Unseen<TwoWayGate>(state, BuiltInMapObjects.TwoWayMonolith, 15, 1);
        var hero = state.GetHero(A);
        var route = session.Movement.FindPath(A, new MapPosition(20, 1))!;
        var before = hero.MovementPoints;

        var outcome = session.MoveTo(A, route.Destination);

        Assert.Equal(new MovementOutcome(4, MoveResult.Blocked, Arrived: false), outcome);
        Assert.Equal(new MapPosition(14, 1), hero.Position);
        Assert.Equal(before - route.Steps[3].TotalCost, hero.MovementPoints);
    }

    [Fact]
    public void ATileGuardedInTruth_StartsTheEncounter()
    {
        var state = Corridor(GameOptions.Default);
        var session = Start(state);
        var monster = Unseen<MonsterGuard>(state, BuiltInMapObjects.Monster, 16, 0); // guards (15..17, 1)
        (monster.Creature, monster.Count, monster.Disposition, monster.NeverFlees) = (BuiltInCreatures.Footman, 1, GuardDisposition.Savage, true);
        var route = session.Movement.FindPath(A, new MapPosition(20, 1));
        Assert.NotNull(route);

        var outcome = session.MoveTo(A, route.Destination);

        Assert.Equal(MoveResult.GuardEncountered, outcome.StopReason);
        Assert.Equal(new MapPosition(14, 1), state.GetHero(A).Position);
        Assert.True(state.PendingDecision is not null || state.DecidingBattle is not null);
    }

    [Fact]
    public void AnEntranceThatEndsARouteInTruth_IsVisited_AndTheWalkStopsThere()
    {
        var state = Corridor(GameOptions.Default);
        var garrison = Add<MapGarrison>(state, BuiltInMapObjects.VerticalGarrison, 14, 0);
        garrison.Owner = Blue;
        var session = Start(state);
        garrison.Owner = Red; // taken with no one noticing
        var route = session.Movement.FindPath(A, new MapPosition(20, 1));
        Assert.NotNull(route); // Blue's own garrison, as remembered: a pass

        var outcome = session.MoveTo(A, route.Destination);

        Assert.Equal(MoveResult.Interrupted, outcome.StopReason);
        Assert.Equal(garrison.VisitPosition, state.GetHero(A).Position);
        Assert.Equal(Blue, garrison.Owner); // the empty garrison was visited, so flagged again
    }

    [Fact]
    public void AGatesExitGuardedInTruth_IsMetAfterTheJump()
    {
        // The exit of a gate need not be in sight when the hero walks in: what changed beside it is met there.
        var rock = new string('#', 20);
        var state = Create(rock, "A.........#.........", rock);
        var entrance = Add<TwoWayGate>(state, BuiltInMapObjects.TwoWayMonolith, 8, 0); // entrance (8, 1)
        var exit = Add<TwoWayGate>(state, BuiltInMapObjects.TwoWayMonolith, 12, 0); // entrance (12, 1)
        Link(entrance, exit);
        var session = Start(state);
        var monster = Unseen<MonsterGuard>(state, BuiltInMapObjects.Monster, 14, 0); // guards (13..15, 1)
        (monster.Creature, monster.Count, monster.Disposition, monster.NeverFlees) = (BuiltInCreatures.Footman, 1, GuardDisposition.Savage, true);
        var route = session.Movement.FindPath(A, new MapPosition(18, 1));
        Assert.NotNull(route);
        Assert.Contains(route.Steps, s => s.Kind == PathStepKind.Teleport);

        state.GetHero(A).MovementPoints = 10_000;
        var outcome = session.MoveTo(A, route.Destination);

        Assert.Equal(MoveResult.GuardEncountered, outcome.StopReason);
        Assert.Equal(exit.VisitPosition, state.GetHero(A).Position);
    }

    [Fact]
    public void ALanClient_AndItsHost_PlanTheSameRoutesForTheClientsPlayer()
    {
        // Red, on the client, saw a monster; Blue beat it out of Red's sight. Both plan Red's routes over Red's memory, so both still see the guard.
        var rock = new string('#', 30);
        var state = Create(Refog, rock, "............B...............A.", rock);
        var monster = Add<MonsterGuard>(state, BuiltInMapObjects.Monster, 15, 1);
        (monster.Creature, monster.Count, monster.Disposition, monster.NeverFlees) = (BuiltInCreatures.Footman, 1, GuardDisposition.Savage, true);
        state.Fog.RevealAll(Blue); // Blue's routes go anywhere; Red explores as it sees
        var session = new GameSession(state);
        session.Start();
        var host = new GameHost(session, [Red]);
        var client = Join(host);

        session.EndTurn();
        Pump(host, client);
        Assert.True(client.Session!.Execute(new MoveHeroCommand(Red, B, new MapPosition(7, 1))).IsSent);
        Pump(host, client);
        Assert.Equal(new MapPosition(7, 1), state.GetHero(B).Position); // the monster out of its sight
        client.Session.Execute(new EndTurnCommand(Red));
        Pump(host, client);

        state.GetHero(A).MovementPoints = 10_000;
        session.MoveTo(A, monster.Position);
        session.AutoResolve();
        session.TakeLevelUps();
        Assert.Null(state.FindObject(monster.Id));
        Walk(session, A, new MapPosition(28, 1));
        session.EndTurn();
        Pump(host, client);
        Assert.Equal(Red, client.Session.State.CurrentPlayer.Id);

        foreach (var x in new[] { 3, 10, 13, 14, 15, 17 })
        {
            var target = new MapPosition(x, 1);
            Assert.Equal(Steps(session.Movement.FindPath(B, target)), Steps(client.Session.Movement.FindPath(B, target)));
        }

        Assert.Null(session.Movement.FindPath(B, new MapPosition(17, 1))); // the remembered guard ends every route east at (14, 1)
        Assert.NotNull(new PathFinder(state).FindPath(B, new MapPosition(17, 1), respectFog: false));

        static string Steps(HeroPath? path) => path is null ? "none" : string.Join(" ", path.Steps.Select(s => $"{s.Position.X},{s.Position.Y}/{s.TotalCost}/{s.Day}"));
    }

    /// <summary>Walks the hero there in one go (its movement topped up), and checks it arrived.</summary>
    private static void Walk(GameSession session, HeroId hero, MapPosition to)
    {
        session.State.GetHero(hero).MovementPoints = 10_000;
        Assert.True(session.MoveTo(hero, to).Arrived);
    }

    /// <summary>Ends turns until <paramref name="player"/>'s next one.</summary>
    private static void NextTurnOf(GameSession session, PlayerId player)
    {
        do
        {
            session.EndTurn();
        }
        while (session.State.CurrentPlayer.Id != player);
    }

    /// <summary>An object put on the map with no one noticing: what a player's memory lacks until it is seen (or never, with no event).</summary>
    private static T Unseen<T>(GameState state, string definitionId, int x, int y)
        where T : MapObject
    {
        var mapObject = MapObject.Create(state.NextObjectId(), MapObjectCatalog.Default.Get(definitionId), new MapPosition(x, y));
        state.AddObject(mapObject);
        return (T)mapObject;
    }

    /// <summary><paramref name="two"/>'s map and heroes with a third player, Green, Blue's ally, whose hero waits in a pocket of rock.</summary>
    private static GameState Allied(GameState two)
    {
        var pocket = new MapPosition(0, 0);
        var players = new[] { new Player(Blue, "Blue", true, new TeamId(0)), new Player(Red, "Red", true, new TeamId(1)), new Player(Green, "Green", true, new TeamId(0)) };
        two.Map.SetTerrain(pocket, two.Map.GetTerrain(new MapPosition(0, 1)));
        var heroes = two.Heroes.Append(new Hero(new HeroId(4), "Gamma", Green, pocket, DefaultArmy()));
        return new GameState(two.Map, players, heroes, options: two.Options);
    }

    private static GameClient Join(GameHost host)
    {
        var (hostEnd, clientEnd) = LoopbackConnection.Pair();
        host.Accept(hostEnd);
        var client = new GameClient(clientEnd);
        client.Join("Bob", Red);
        Pump(host, client);
        Assert.True(client.Failure is null, client.Failure);
        return client;
    }

    private static void Pump(GameHost host, params GameClient[] clients)
    {
        for (var i = 0; i < 3; i++)
        {
            host.Poll();
            foreach (var client in clients)
            {
                client.Poll();
            }
        }
    }
}
