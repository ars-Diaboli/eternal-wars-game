using EternalWars.Core.Domain.AI;
using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Artifacts;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Decisions;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Pathfinding;
using EternalWars.Core.Domain.Players;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Events;
using EternalWars.Core.Data.Templates;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Generation;
using EternalWars.Core.Network;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Network;

/// <summary>
/// LAN games (ADR-192, ADR-193): a host runs the game, a client sends its own colour's commands and keeps only its player's view, which the host
/// sends as it changes: nothing under the fog, events only where the player sees them.
/// </summary>
public partial class LanGameTests
{
    /// <summary>Wide enough that a hero at one end does not see the other end (sight 5, refog margin 2).</summary>
    private const string Wide = "A..................B";

    private static readonly GameOptions Refog = new(FogMode.ShroudWithRefog);

    [Fact]
    public void MirroredMarket_ChangesItsPaidVisitorOnlyInTheOwnersView()
    {
        var state = Create(Refog, "......", "......", ".CA.B.");
        var market = new Marketplace(state.NextObjectId(), MapObjectCatalog.Default.Get(BuiltInMapObjects.Marketplace), new MapPosition(2, 0));
        market.WithOrientation(new Orientation(0, mirrored: true));
        state.AddObject(market);
        var (_, host) = HostGame(state, remote: [Blue, Red]);
        using var owner = Join(host, "Blue", Blue);
        using var other = Join(host, "Red", Red);
        var own = owner.Session!;
        var seen = other.Session!.State;
        var mirrored = Assert.IsType<Marketplace>(own.State.GetObject(market.Id));
        Assert.Equal(["BB", "AB"], mirrored.Footprint.Rows);
        Assert.Equal(market.VisitPosition, seen.GetObject(market.Id).VisitPosition);
        Assert.Null(MapObjectVisitors.At(own.State, mirrored, Blue));
        own.Execute(new StepHeroCommand(Blue, A, Direction.North)).ThrowIfRejected();
        Pump(host, owner, other);
        Assert.Equal(new MapPosition(2, 2), own.State.GetHero(A).Position);
        Assert.Equal(A, MapObjectVisitors.At(own.State, mirrored, Blue)!.Id);
        Assert.Null(seen.GetHero(A).AdjacentVisit);
        own.Execute(new StepHeroCommand(Blue, C, Direction.NorthEast)).ThrowIfRejected();
        Pump(host, owner, other);
        Assert.Null(own.State.GetHero(A).AdjacentVisit);
        Assert.Equal(C, MapObjectVisitors.At(own.State, mirrored, Blue)!.Id);
        Assert.Null(seen.GetHero(C).AdjacentVisit);
        own.Execute(new StepHeroCommand(Blue, C, Direction.West)).ThrowIfRejected();
        Pump(host, owner, other);
        Assert.Null(MapObjectVisitors.At(own.State, mirrored, Blue));
    }

    [Theory]
    [InlineData(14, true)]
    [InlineData(30, false)]
    public void JoiningAfterRefog_RoutesThroughRememberedGatesOnlyToExploredExits(int exitX, bool explored)
    {
        var row = new string('.', 35);
        var state = Create(Refog, row, "A..........B.......................", row, row);
        var gate = Add<TwoWayGate>(state, BuiltInMapObjects.TwoWayMonolith, 8, 2);
        var exit = Add<TwoWayGate>(state, BuiltInMapObjects.TwoWayMonolith, exitX, 2);
        Link(gate, exit);
        var session = Start(state, revealAll: false);
        session.EndTurn();
        for (var i = 0; i < 8; i++)
        {
            session.Step(B, Direction.East);
        }

        Assert.NotNull(state.Memory.Get(Red, gate.Id));
        Assert.False(state.Fog.IsInSight(Red, gate.VisitPosition));
        using var host = new GameHost(session, [Red]);
        var view = Join(host).Session!.State;
        MapPosition? Destination(GameState world) =>
            RouteRules.TeleportExit(RouteMap.Of(world, Red, RouteView.Owner), world.GetHero(B), gate.Id);

        Assert.Equal(explored ? exit.VisitPosition : (MapPosition?)null, Destination(state));
        Assert.Equal(Destination(state), Destination(view));
        Assert.Equal(explored, view.FindObject(exit.Id) is not null);
    }

    [Fact]
    public void AClientJoins_WithItsOwnHeroesAndResources_AndNothingUnderItsFog()
    {
        var (session, host) = HostGame(Create(Refog, Wide), remote: [Red]);
        var client = Join(host);
        var view = client.Session!.State;

        Assert.Equal(Red, client.Seat);
        Assert.Equal(session.State.Date, view.Date);
        Assert.Equal(session.State.CurrentPlayer.Id, view.CurrentPlayer.Id);
        Assert.Equal(new MapPosition(19, 0), view.GetHero(B).Position);
        Assert.DoesNotContain(view.Heroes, h => h.Id == A);
        Assert.Equal(session.State.GetPlayer(Red).Resources, view.GetPlayer(Red).Resources);
        Assert.Equal(default, view.GetPlayer(Blue).Resources);
        Assert.False(view.Fog.IsExplored(Red, new MapPosition(0, 0)));
        Assert.True(view.Fog.IsExplored(Red, new MapPosition(19, 0)));
        Assert.Equal(0ul, view.Options.Seed);
    }

    [Fact]
    public void AClientsCommand_RunsOnTheHost_AndItsViewFollows()
    {
        var (session, host) = HostGame(Create("A...B"), remote: [Blue]);
        var client = Join(host);
        var view = client.Session!;

        var result = view.Execute(new StepHeroCommand(Blue, A, Direction.East));

        // Sent, not run: the view waits for the host.
        Assert.True(result.IsSent);
        Assert.Equal(new MapPosition(0, 0), view.State.GetHero(A).Position);

        var moved = Record<HeroMoved>(view);
        var figure = view.State.GetHero(A);
        Pump(host, client);

        // The hero the views hold is the one that moved: the view takes the host's values in place.
        Assert.Same(figure, view.State.GetHero(A));

        Assert.Equal(new MapPosition(1, 0), session.State.GetHero(A).Position);
        Assert.Equal(new MapPosition(1, 0), view.State.GetHero(A).Position);
        Assert.Equal(view.State.GetHero(A).MovementPoints, session.State.GetHero(A).MovementPoints);
        Assert.Equal([new HeroMoved(A, new MapPosition(0, 0), new MapPosition(1, 0), session.State.GetHero(A).MovementPoints)], moved);
    }

    [Fact]
    public void Fly_TheOwnersRouteAndLandingAgreeWithTheHost()
    {
        var state = Create(Refog, "A~~..B");
        var hero = state.GetHero(A);
        hero.HasSpellBook = true;
        hero.Knowledge = 10;
        hero.Learn(EternalWars.Core.Domain.Magic.AdventureMagic.Fly);
        var (session, host) = HostGame(state, remote: [Blue]);
        var client = Join(host);
        var view = client.Session!;
        var target = new MapPosition(3, 0);
        Assert.True(view.Execute(new CastAdventureSpellCommand(Blue, A, EternalWars.Core.Domain.Magic.AdventureMagic.Fly, null)).IsSent);
        Pump(host, client);
        Assert.True(view.State.GetHero(A).IsFlying);
        Assert.Equal(300, view.Queries.FindPath(A, target)?.TotalCost);
        var moves = Record<HeroMoved>(view);
        Assert.True(view.Execute(new MoveHeroCommand(Blue, A, target)).IsSent);
        Pump(host, client);
        Assert.Equal(target, session.State.GetHero(A).Position);
        Assert.Equal(target, view.State.GetHero(A).Position);
        Assert.Equal([new MapPosition(1, 0), new MapPosition(2, 0)], Assert.Single(moves).FlightPath);
    }

    [Fact]
    public void Fly_SeeingTheLandingDoesNotRevealTheRouteToAnOpponent()
    {
        var state = Create(Refog, "A~~~.....B");
        var hero = state.GetHero(A);
        hero.HasSpellBook = true;
        hero.Knowledge = 10;
        hero.Learn(EternalWars.Core.Domain.Magic.AdventureMagic.Fly);
        var (session, host) = HostGame(state, remote: [Red]);
        var client = Join(host);
        var moves = Record<HeroMoved>(client.Session!);
        session.Execute(new CastAdventureSpellCommand(Blue, A, EternalWars.Core.Domain.Magic.AdventureMagic.Fly, null)).ThrowIfRejected();
        Assert.True(session.MoveTo(A, new MapPosition(4, 0)).Arrived);
        Pump(host, client);
        Assert.Null(Assert.Single(moves).FlightPath);
    }

    [Fact]
    public void AHeroMovedByTheHost_IsFoundOnItsNewTile_InTheClientsView()
    {
        var (session, host) = HostGame(Create("A...B"), remote: [Blue]);
        var client = Join(host);
        var view = client.Session!.State;

        Assert.True(client.Session.Execute(new StepHeroCommand(Blue, A, Direction.East)).IsSent);
        host.Poll();
        Assert.Equal(new MapPosition(1, 0), session.State.GetHero(A).Position);

        // The client looks before the host's update reaches it, so its lookup is built after the host's move but from the old places.
        Assert.Equal(A, view.HeroAt(new MapPosition(0, 0))?.Id);
        Pump(host, client);

        Assert.Equal(new MapPosition(1, 0), view.GetHero(A).Position);
        Assert.Equal(A, view.HeroAt(new MapPosition(1, 0))?.Id);
        Assert.Null(view.HeroAt(new MapPosition(0, 0)));
    }

    [Fact]
    public void AnEnemyHero_ComesIntoTheView_WhenSeen_AndLeavesItWhenOutOfSight()
    {
        var (session, host) = HostGame(Create(Refog, "A...........B"), remote: [Red]);
        var client = Join(host);
        var view = client.Session!;
        var placed = Record<HeroPlaced>(view);
        var removed = Record<HeroRemoved>(view);
        var moves = Record<HeroMoved>(view);

        Assert.DoesNotContain(view.State.Heroes, h => h.Id == A);
        for (var i = 0; i < 7; i++)
        {
            session.Step(A, Direction.East);
        }

        Pump(host, client);
        Assert.Equal(new MapPosition(7, 0), view.State.GetHero(A).Position);
        Assert.Equal([A], placed.Select(e => e.Hero));
        Assert.All(moves, m => Assert.True(m.To.X >= 7 || m.From.X >= 7)); // only the steps in Red's sight (B at 12, sight 5)

        for (var i = 0; i < 7; i++)
        {
            session.Step(A, Direction.West);
        }

        Pump(host, client);
        Assert.DoesNotContain(view.State.Heroes, h => h.Id == A);
        Assert.Equal([A], removed.Select(e => e.Hero));
    }

    [Fact]
    public void AnObjectOutOfSight_StaysAsLastSeen_UntilThePlayerSeesItsPlaceAgain()
    {
        // Red's hero B stands by a pile, walks away from it, and Blue's hero takes it meanwhile.
        var state = Create(Refog, "A..........B........");
        var pile = Add<ResourcePile>(state, BuiltInMapObjects.PileId(ResourceType.Gold), 9, 0);
        var (session, host) = HostGame(state, remote: [Red]);
        var client = Join(host);
        var view = client.Session!;
        Assert.NotNull(view.State.FindObject(pile.Id));

        session.EndTurn();
        Pump(host, client);
        for (var i = 0; i < 8; i++)
        {
            view.Execute(new StepHeroCommand(Red, B, Direction.East)).ThrowIfRejected();
            Pump(host, client);
        }

        view.Execute(new EndTurnCommand(Red)).ThrowIfRejected();
        Pump(host, client);
        var collected = Record<ResourcePileCollected>(view);
        for (var i = 0; i < 9; i++)
        {
            session.Step(A, Direction.East);
        }

        Pump(host, client);
        Assert.Null(session.State.FindObject(pile.Id));
        Assert.NotNull(view.State.FindObject(pile.Id)); // as last seen
        Assert.Equal(1, view.State.Memory.Get(Red, pile.Id)?.LastSeenDay);
        Assert.Empty(collected);
        Assert.Equal(default, view.State.GetPlayer(Blue).Resources);

        session.EndTurn();
        Pump(host, client);
        for (var i = 0; i < 8; i++)
        {
            view.Execute(new StepHeroCommand(Red, B, Direction.West)).ThrowIfRejected();
            Pump(host, client);
        }

        Assert.Null(view.State.FindObject(pile.Id));
        Assert.Null(view.State.Memory.Get(Red, pile.Id));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AGarrisonTakenFromAPlayer_FliesItsNewFlagInThatPlayersView_ThoughItsSightThereEnded(bool defended)
    {
        // The garrison is out of its owner's hero's sight, and its own sight ends with its flag (ADR-520), before the host sends the change.
        // The computer plays Red, so a battle for the garrison may be a quick one.
        var row = new string('.', 26);
        var two = Create(Refog, row, "A...................B.....", row);
        var state = new GameState(two.Map, [new Player(Blue, "Blue", true), new Player(Red, "Red", false)], two.Heroes, options: two.Options);
        var garrison = Add<MapGarrison>(state, BuiltInMapObjects.Garrison, 14, 1); // entrance (15,1)
        garrison.Owner = Blue;
        if (defended)
        {
            garrison.Troops.Set(0, new CreatureStack("neutral.wolf", 1));
        }

        var (session, host) = HostGame(state, remote: [Blue]);
        var client = Join(host);
        var view = client.Session!;
        var held = (MapGarrison)view.State.GetObject(garrison.Id);
        Assert.Equal(Blue, held.Owner);
        Assert.Equal(!defended, held.Troops.IsEmpty);
        view.Execute(new EndTurnCommand(Blue)).ThrowIfRejected();
        Pump(host, client);

        session.MoveTo(B, garrison.VisitPosition);
        if (defended)
        {
            session.AutoResolve();
        }

        Pump(host, client);
        Assert.Equal(Red, garrison.Owner);
        Assert.False(view.State.Fog.IsInSight(Blue, garrison.VisitPosition));
        Assert.Equal(Red, view.State.Memory.Get(Blue, garrison.Id)!.Owner);
        held = (MapGarrison)view.State.GetObject(garrison.Id);
        Assert.Equal(Red, held.Owner);
        Assert.True(held.Troops.IsEmpty);
        Assert.DoesNotContain(view.State.Heroes, h => h.Id == B);

        // Whoever joins only now is told the same.
        var late = Join(new GameHost(session, [Blue])).Session!;
        Assert.Equal(Red, ((MapGarrison)late.State.GetObject(garrison.Id)).Owner);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void AHeroBeatenInItsTownsGarrison_IsToldOfToItsOwner_AndLeavesThatPlayersView(bool refog, bool defended)
    {
        // The computer plays Red, so a battle for the town may be a quick one. Blue has a second hero far away and stays in the game.
        var row = new string('.', 30);
        var two = Create(refog ? Refog : GameOptions.Default, row, row, row, row, row, row, "...A" + new string('.', 25) + "C", row, "...B" + new string('.', 26));
        var state = new GameState(two.Map, [new Player(Blue, "Blue", true), new Player(Red, "Red", false)], two.Heroes, options: two.Options);
        var town = AddTown(state, TownIds.Haven, 0, 0, Blue);
        state.GetHero(A).Army.Set(0, defended ? new CreatureStack(BuiltInCreatures.Footman, 1) : null);
        state.GetHero(B).Army.Set(0, new CreatureStack("dragon-utopia.black-dragon", 30));
        var (session, host) = HostGame(state, remote: [Blue]);
        var client = Join(host);
        var view = client.Session!;
        view.Execute(new EnterGarrisonCommand(Blue, town.Id)).ThrowIfRejected();
        Pump(host, client);
        Assert.Equal([C, A], view.State.AllHeroesOf(Blue).Select(h => h.Id)); // the one in the garrison last
        var told = new List<(HeroDefeated Event, bool StillThere)>();
        view.Events.Subscribe<HeroDefeated>(e => told.Add((e, view.State.FindHero(e.Hero) is not null)));
        view.Execute(new EndTurnCommand(Blue)).ThrowIfRejected();
        Pump(host, client);

        session.MoveTo(B, town.VisitPosition);
        if (defended)
        {
            session.AutoResolve();
        }

        Pump(host, client);
        Assert.Equal(Red, town.Owner);
        Assert.Equal(!refog, view.State.Fog.IsInSight(Blue, town.VisitPosition));
        Assert.Equal((new HeroDefeated(A, Blue, "Alpha", Retreated: false, town.Id), false), Assert.Single(told)); // gone before the views hear of it
        Assert.Equal([C], view.State.AllHeroesOf(Blue).Select(h => h.Id));
        Assert.Null(((Town)view.State.GetObject(town.Id)).GarrisonHero);
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(false, false, true)]
    [InlineData(false, true, false)]
    [InlineData(false, true, true)]
    [InlineData(true, false, true)]
    [InlineData(true, true, true)]
    public void AGovernorWhoIsGone_LeavesThePostInItsOwnersView_AndTheViewSaysSo(bool refog, bool garrisoned, bool beaten)
    {
        // Alpha governs Blue's second town from the map or from the garrison of the first one, then is beaten there or dismissed.
        var row = new string('.', 30);
        var two = Create(refog ? Refog : GameOptions.Default, row, row, row, row, row, row, "...A" + new string('.', 25) + "C", row, "...B" + new string('.', 26));
        var state = new GameState(two.Map, [new Player(Blue, "Blue", true), new Player(Red, "Red", false)], two.Heroes, options: two.Options);
        var first = AddTown(state, TownIds.Haven, 0, 0, Blue);
        var governed = AddTown(state, TownIds.Haven, 20, 0, Blue);
        state.GetHero(A).Skills.Set(BuiltInSkills.Stewardship, SkillLevel.Basic);
        state.GetHero(B).Army.Set(0, new CreatureStack("dragon-utopia.black-dragon", 30));
        var (session, host) = HostGame(state, remote: [Blue]);
        var client = Join(host);
        var view = client.Session!;
        view.Execute(new AppointGovernorCommand(Blue, governed.Id, A)).ThrowIfRejected();
        if (garrisoned)
        {
            view.Execute(new EnterGarrisonCommand(Blue, first.Id)).ThrowIfRejected();
        }

        Pump(host, client);
        Hero? Governor() => StewardshipRules.GovernorOf(view.State, (Town)view.State.GetObject(governed.Id));
        Assert.Equal(A, Governor()?.Id);
        var told = new List<(GovernorChanged Event, Hero? Governor)>();
        view.Events.Subscribe<GovernorChanged>(e => told.Add((e, Governor())));

        if (beaten)
        {
            view.Execute(new EndTurnCommand(Blue)).ThrowIfRejected();
            Pump(host, client);
            session.MoveTo(B, garrisoned ? first.VisitPosition : state.GetHero(A).Position);
            session.AutoResolve();
        }
        else
        {
            view.Execute(new DismissHeroCommand(Blue, A)).ThrowIfRejected();
        }

        Pump(host, client);
        Assert.Null(state.FindHero(A));
        Assert.Equal((new GovernorChanged(governed.Id, A, null), null), Assert.Single(told)); // vacant before the views hear of it
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AMineLostUnseen_FliesItsNewFlagInItsFormerOwnersView_OnceThatPlayersHeroHasPassedIt(bool joinsAgain)
    {
        // Blue's hero sees the mine only on its way: before and after that one command it is out of sight.
        var row = new string('.', 60);
        var state = Create(Refog, row, row, row, row, row.Remove(26, 1).Insert(26, "B"), row, row, row, row.Remove(10, 1).Insert(10, "A"));
        Road(state, 4, 0, 59, RoadType.Cobblestone);
        Road(state, 8, 0, 59, RoadType.Cobblestone);
        var mine = Add<Mine>(state, BuiltInMapObjects.MineId(ResourceType.Ore), 19, 2);
        mine.Owner = Blue;
        Assert.Equal(new MapPosition(20, 3), mine.VisitPosition);
        state.Fog.RevealAll(Blue);
        state.Fog.RevealAll(Red);
        var (session, host) = HostGame(state, remote: [Blue]);
        var client = Join(host);
        client.Session!.Execute(new EndTurnCommand(Blue)).ThrowIfRejected();
        Pump(host, client);
        session.MoveTo(B, mine.VisitPosition);
        session.MoveTo(B, new MapPosition(42, 4));
        session.EndTurn();
        Pump(host, client);
        if (joinsAgain)
        {
            client.Dispose();
            Pump(host);
            client = Join(host);
        }

        var view = client.Session!;
        Assert.Equal(Red, mine.Owner);
        Assert.Equal(Blue, ((Mine)view.State.GetObject(mine.Id)).Owner); // as its former owner last saw it
        view.Execute(new MoveHeroCommand(Blue, A, new MapPosition(30, 8))).ThrowIfRejected();
        Pump(host, client);

        Assert.Equal(new MapPosition(30, 8), view.State.GetHero(A).Position);
        Assert.False(view.State.Fog.IsInSight(Blue, mine.VisitPosition));
        Assert.Equal(Red, view.State.Memory.Get(Blue, mine.Id)!.Owner);
        Assert.Equal(Red, ((Mine)view.State.GetObject(mine.Id)).Owner);
    }

    [Fact]
    public void AnotherPlayersPrivateEvents_StayOnTheHost_AndTheTurnOrderReachesEveryone()
    {
        var (session, host) = HostGame(Create(Refog, Wide), remote: [Red]);
        var client = Join(host);
        var view = client.Session!;
        var resources = Record<ResourcesChanged>(view);
        var turns = Record<TurnStarted>(view);
        var executed = Record<CommandExecuted>(view);

        session.Step(A, Direction.East);
        session.EndTurn();
        Pump(host, client);
        view.Execute(new EndTurnCommand(Red)).ThrowIfRejected();
        Pump(host, client);

        Assert.Equal([Red, Blue], turns.Select(t => t.Player));
        Assert.All(resources, r => Assert.Equal(Red, r.Player));
        Assert.Equal([new EndTurnCommand(Red)], executed.Select(e => e.Command));
        Assert.Equal(2, view.State.Date.AbsoluteDay);
    }

    private static GameState ThreePlayersInSight(PlayerId green)
    {
        var two = Create("A.B..C");
        var heroes = two.Heroes.ToList();
        return new GameState(two.Map,
            [new Player(Blue, "Blue", true), new Player(Red, "Red", true), new Player(green, "Green", true)],
            [heroes[0], heroes[1], new Hero(C, "Charlie", green, heroes[2].Position, DefaultArmy())]);
    }

    [Fact]
    public void BothSidesOfABattle_SeeAllOfIt_AndAThirdPlayerOnlyItsResult()
    {
        var green = new PlayerId(2);
        var state = ThreePlayersInSight(green);
        state.GetHero(A).Army.Set(0, new CreatureStack(BuiltInCreatures.Champion, 10));
        var (session, host) = HostGame(state, remote: [Blue, Red, green]);
        var blue = Join(host, "Ann", Blue);
        var red = Join(host, "Bob", Red);
        var third = Join(host, "Cid", green);
        var redBattle = Record<BattleStarted>(red.Session!);
        var thirdBattle = Record<BattleStarted>(third.Session!);
        var thirdDefeats = Record<HeroDefeated>(third.Session!);

        blue.Session!.Execute(new MoveHeroCommand(Blue, A, new MapPosition(2, 0))).ThrowIfRejected();
        Pump(host, blue, red, third);
        Assert.IsType<BattleDecision>(blue.Session.State.PendingDecision);
        Assert.NotNull(blue.Session.State.Battle);
        Assert.NotNull(red.Session!.State.Battle);
        Assert.Null(third.Session!.State.Battle);
        Assert.Null(third.Session.State.PendingDecision);
        Assert.Single(redBattle);
        Assert.Empty(thirdBattle);

        // Two players on two computers fight by hand: no quick combat.
        var refusals = new List<string>();
        blue.CommandRefused += refusals.Add;
        blue.Session.Execute(new AutoResolveBattleCommand(Blue)).ThrowIfRejected();
        Pump(host, blue, red, third);
        Assert.StartsWith("A battle between players on two computers is fought by hand", Assert.Single(refusals));
        Assert.NotNull(session.State.Battle);

        red.Session.Execute(new BattleRetreatCommand(Red)).ThrowIfRejected();
        Pump(host, blue, red, third);

        Assert.Null(session.State.Battle);
        Assert.Null(blue.Session.State.Battle);
        Assert.Null(red.Session.State.Battle);
        Assert.DoesNotContain(red.Session.State.Heroes, h => h.Id == B);
        Assert.DoesNotContain(third.Session.State.Heroes, h => h.Id == B);
        Assert.Equal([B], thirdDefeats.Select(d => d.Hero));
        Assert.Equal(session.State.GetHero(A).Army.ToString(), blue.Session.State.GetHero(A).Army.ToString());
    }

    [Fact]
    public void AnotherColoursCommand_IsRefused_OnTheClient_OnTheHostsScreen_AndByTheHost()
    {
        var (session, host) = HostGame(Create("A...B"), remote: [Red]);
        var (hostEnd, clientEnd) = LoopbackConnection.Pair();
        host.Accept(hostEnd);
        var client = new GameClient(clientEnd);
        client.Join("Bob");
        Pump(host, client);
        session.EndTurn(); // Red's turn
        Pump(host, client);

        // The client's view refuses another colour's command; the host's own screen refuses the remote colour's.
        Assert.False(client.Session!.Execute(new EndTurnCommand(Blue)).IsAccepted);
        var onTheHost = session.Execute(new EndTurnCommand(Red));
        Assert.False(onTheHost.IsAccepted);
        Assert.Contains("another computer", onTheHost.Error);

        // A client that sends another colour's command anyway is refused by the host.
        var refusals = new List<string>();
        client.CommandRefused += refusals.Add;
        clientEnd.Send(new SendCommand(7, new StepHeroCommand(Blue, A, Direction.East)));
        Pump(host, client);

        Assert.Equal(["You play Red."], refusals);
        Assert.Equal(new MapPosition(0, 0), session.State.GetHero(A).Position);
    }

    [Fact]
    public void ARuleRefusal_ComesBackToTheClient_AndChangesNothing()
    {
        var (session, host) = HostGame(Create("A...B"), remote: [Blue]);
        var client = Join(host);
        var refusals = new List<string>();
        client.CommandRefused += refusals.Add;

        // The client runs no rules, so it sends what the host's rules refuse: buying in a town that does not exist.
        Assert.True(client.Session!.Execute(new BuySpellBookCommand(Blue, new MapObjectId(99))).IsSent);
        Pump(host, client);

        Assert.Single(refusals);
        Assert.Empty(session.CommandLog);
    }

    [Fact]
    public void AnExchange_RunsTheNewCommandsFromTheClient_AndItsRevert_TheViewFollowingEachStep()
    {
        // ADR-407: the army arrangement, the artifact and machine transfers and the revert sent by a client in an open exchange.
        var state = Create("AC...B");
        var a = state.GetHero(A);
        a.Army.Set(0, new CreatureStack(BuiltInCreatures.Footman, 10));
        a.Army.Set(1, new CreatureStack(BuiltInCreatures.Archer, 3));
        a.Artifacts.ReplaceWith(["centaurs-ax"], ["iron-band"], state.Artifacts);
        state.GetHero(C).SetWarMachines([EternalWars.Core.Domain.Battles.WarMachineSlot.Tent]);
        a.SetWarMachines([]);
        var (session, host) = HostGame(state, remote: [Blue]);
        var client = Join(host);
        var view = client.Session!;
        string Picture(GameState s, HeroId id) => $"{string.Join(",", s.GetHero(id).Army.Slots)}|{string.Join(",", s.GetHero(id).WarMachines.Order())}|{s.GetHero(id).Artifacts}";
        void Send(GameCommand command)
        {
            Assert.True(view.Execute(command).IsSent);
            Pump(host, client);
            Assert.Equal((Picture(session.State, A), Picture(session.State, C)), (Picture(view.State, A), Picture(view.State, C)));
        }

        Send(new StepHeroCommand(Blue, A, Direction.East));
        Assert.IsType<HeroExchangeDecision>(session.State.PendingDecision);
        Assert.IsType<HeroExchangeDecision>(view.State.PendingDecision);
        var opened = (Picture(session.State, A), Picture(session.State, C));

        Send(new ArrangeArmyCommand(Blue, ArmyRef.OfHero(A), 0, ArmyArrangement.GiveAll, ArmyRef.OfHero(C)));
        Send(new TransferArtifactsCommand(Blue, A, C, ArtifactTransfer.All));
        Send(new GiveWarMachinesCommand(Blue, C, A));
        Assert.Contains("centaurs-ax", session.State.GetHero(C).Artifacts.ToString());
        Assert.NotEqual(opened, (Picture(session.State, A), Picture(session.State, C)));

        var reverted = Record<ExchangeReverted>(view);
        Send(new RevertExchangeCommand(Blue));
        Assert.Equal(opened, (Picture(session.State, A), Picture(session.State, C)));
        Assert.Equal([new ExchangeReverted(A, C)], reverted);
        Assert.IsType<HeroExchangeDecision>(view.State.PendingDecision); // still open on both sides

        Send(new CompleteExchangeCommand(Blue));
        Assert.Null(session.State.PendingDecision);
        Assert.Null(view.State.PendingDecision);
    }

    [Fact]
    public void TheHostPlaysTheComputerPlayers_AndTheClientFollowsTheTurns()
    {
        var state = Create(Refog, Wide);
        state.GetPlayer(Blue).IsHuman = false;
        var (session, host) = HostGame(state, remote: [Red]);
        var client = Join(host);

        new AdventureAi(session).PlayTurns(limit: 1);
        Pump(host, client);
        Assert.Equal(Red, client.Session!.State.CurrentPlayer.Id);
        client.Session.Execute(new EndTurnCommand(Red)).ThrowIfRejected();
        Pump(host, client);

        Assert.Equal(2, client.Session.State.Date.AbsoluteDay);
        Assert.Equal(Blue, client.Session.State.CurrentPlayer.Id);
    }

    [Fact]
    public void AComputerGameOnAGeneratedMap_TheClientsViewIsAlwaysWhatItsPlayerSees()
    {
        var (state, _) = MapGenerator.Build(BuiltInTemplates.Find("duel")!, 72, 5,
            [new PlayerSetup(0, "Blue", false, "haven"), new PlayerSetup(1, "Red", true, "haven")], Refog);
        var (session, host) = HostGame(state, remote: [Red]);
        var client = Join(host);
        var view = client.Session!.State;
        var ai = new AdventureAi(session);
        var red = new PlayerId(1);

        for (var day = 0; day < 6 && !session.State.IsOver; day++)
        {
            ai.PlayTurns(limit: 1);
            Pump(host, client);
            Check();
            client.Session!.Execute(new EndTurnCommand(red));
            Pump(host, client);
            Check();
        }

        void Check()
        {
            var host = session.State;
            Assert.Equal(host.Date, view.Date);
            Assert.Equal(host.CurrentPlayer.Id, view.CurrentPlayer.Id);
            Assert.Equal(host.GetPlayer(red).Resources, view.GetPlayer(red).Resources);
            Assert.Equal(host.Heroes.Where(h => host.CanSee(red, h)).Select(h => h.Id.Value).Order(), view.Heroes.Select(h => h.Id.Value).Order());
            foreach (var hero in view.Heroes)
            {
                Assert.Equal(host.GetHero(hero.Id).Position, hero.Position);
                Assert.Equal(host.GetHero(hero.Id).Army.ToString(), hero.Army.ToString());
            }

            Assert.All(view.Objects, o => Assert.NotNull(host.Memory.Get(red, o.Id)));
            Assert.Equal(host.Memory.Of(red).Select(k => k.Id.Value).Order(), view.Memory.Of(red).Select(k => k.Id.Value).Order());
            Assert.All(host.Memory.Of(red), k => Assert.Equal(k, view.Memory.Get(red, k.Id)));
        }
    }

    [Fact]
    public void AJoin_IsRefused_ForAnotherProtocol_OrWhenNoColourIsFree()
    {
        var (_, host) = HostGame(Create("A...B"), remote: [Red]);
        Join(host);

        var full = Connect(host, out var fullEnd);
        full.Join("Late");
        Pump(host, full);
        Assert.Equal("Every colour of this game is taken.", full.Failure);
        Assert.True(fullEnd.IsClosed);

        var (hostEnd, clientEnd) = LoopbackConnection.Pair();
        host.Accept(hostEnd);
        clientEnd.Send(new JoinRequest(NetSerializer.ProtocolVersion + 1, "Future"));
        host.Poll();
        Assert.True(clientEnd.TryReceive(out var refusal));
        Assert.Contains("protocol", Assert.IsType<JoinRefused>(refusal).Reason);
    }

    [Fact]
    public void APlayerWhoLeaves_FreesTheColour_AndJoinsAgainWithTheGameAsItStandsThen()
    {
        var (session, host) = HostGame(Create("A...B"), remote: [Red]);
        var left = new List<(PlayerId, string)>();
        host.Left += (seat, name, _) => left.Add((seat, name));
        var first = Join(host, "Bob");

        first.Dispose();
        session.Step(A, Direction.East);
        host.Poll();
        Assert.Equal([(Red, "Bob")], left);
        Assert.Null(host.PlayerAt(Red));

        var again = Join(host, "Bob", Red);
        Assert.Equal(new MapPosition(1, 0), again.Session!.State.GetHero(A).Position);
    }

    [Fact]
    public void AnIdleHost_SendsNoUpdates_UntilTheGameChanges()
    {
        var (session, host) = HostGame(Create("A...B"), remote: [Red]);
        var (hostEnd, clientEnd) = LoopbackConnection.Pair();
        host.Accept(hostEnd);
        var client = new GameClient(clientEnd);
        client.Join("Bob");
        Pump(host, client);

        for (var frame = 0; frame < 5; frame++)
        {
            host.Poll();
        }

        Assert.False(clientEnd.TryReceive(out var idle), $"sent {idle}");

        session.Execute(new StepHeroCommand(Blue, A, Direction.East)).ThrowIfRejected(); // the host's own player
        host.Poll();

        Assert.True(clientEnd.TryReceive(out var update));
        Assert.IsType<ViewUpdate>(update);
    }

    [Fact]
    public void AClientThatMissesAnUpdate_StopsInsteadOfShowingAnotherGame()
    {
        var (_, host) = HostGame(Create("A...B"), remote: [Red]);
        var (hostEnd, clientEnd) = LoopbackConnection.Pair();
        host.Accept(hostEnd);
        var client = new GameClient(clientEnd);
        client.Join("Bob");
        Pump(host, client);

        hostEnd.Send(new ViewUpdate(5, [], [], null, []));
        client.Poll();

        Assert.Contains("this computer has 1", client.Failure);
        Assert.False(client.Session!.Execute(new EndTurnCommand(Red)).IsAccepted);
    }

    [Fact]
    public void OverTcp_BothBattleViewsAgreeOnTargetsEventOrderAndResult()
    {
        var green = new PlayerId(2);
        var (session, host) = HostGame(ThreePlayersInSight(green), remote: [Red, green]);
        using var listener = new TcpGameListener(port: 0, loopbackOnly: true);
        using var client = new GameClient(TcpConnection.Connect("127.0.0.1", listener.Port, TimeSpan.FromSeconds(5)));
        client.Join("Bob", Red);
        Until(() =>
        {
            while (listener.TryAccept(out var accepted)) host.Accept(accepted);
            Pump(host, client);
            return client.Session is not null;
        });

        var remote = client.Session!;
        var localEvents = Observe(session);
        var remoteEvents = Observe(remote);
        session.Execute(new MoveHeroCommand(Blue, A, new MapPosition(2, 0))).ThrowIfRejected();
        Until(() =>
        {
            Pump(host, client);
            return remote.State.Battle is not null;
        });
        var battle = session.State.Battle!;
        var view = remote.State.Battle!;
        Assert.Equal(battle.ActiveUnit?.Id, view.ActiveUnit?.Id);
        Assert.Equal(battle.Width, view.Width);
        var actions = Targets(battle).ToList();
        Assert.Contains(actions, a => a is not null);
        Assert.Equal(actions, Targets(view));

        // Join during the fight. Even a witness in sight of both heroes gets no battle
        // snapshot, decision or animation events, but must see the ensuing defeat.
        using var third = new GameClient(TcpConnection.Connect("127.0.0.1", listener.Port, TimeSpan.FromSeconds(5)));
        third.Join("Cid", green);
        Until(() =>
        {
            while (listener.TryAccept(out var accepted)) host.Accept(accepted);
            Pump(host, client, third);
            return third.Session is not null;
        });
        var witness = third.Session!;
        Assert.Contains(witness.State.Heroes, h => h.Id == B);
        Assert.Null(witness.State.Battle);
        Assert.Null(witness.State.PendingDecision);
        var hiddenEvents = Observe(witness);
        var defeats = Record<HeroDefeated>(witness);
        remote.Execute(new BattleRetreatCommand(Red)).ThrowIfRejected();
        Until(() =>
        {
            Pump(host, client, third);
            return remote.State.Battle is null && defeats.Count > 0;
        });
        Assert.Equal((B, "Bravo"), (Assert.Single(defeats).Hero, defeats[0].Name)); // the view holds the hero no more, the event names it
        Assert.Empty(hiddenEvents);
        Assert.Null(witness.State.Battle);
        Assert.DoesNotContain(witness.State.Heroes, h => h.Id == B);
        Assert.Null(session.State.Battle);
        Assert.Equal(localEvents, remoteEvents);
        Assert.Equal("start", remoteEvents[0]);
        Assert.Contains(remoteEvents, e => e.StartsWith("turn", StringComparison.Ordinal));
        Assert.StartsWith("end", remoteEvents[^1]);
        Assert.Equal(session.State.GetHero(A).Army.ToString(), remote.State.GetHero(A).Army.ToString());

        static IEnumerable<BattleAction?> Targets(BattleState state)
        {
            for (var y = 0; y < BattleState.Height; y++)
                for (var x = 0; x < state.Width; x++)
                    yield return BattleTargeting.ActionAt(state, new CellPosition(x, y));
        }

        static List<string> Observe(GameSession game)
        {
            var order = new List<string>();
            game.Events.Subscribe<BattleStarted>(_ => order.Add("start"));
            game.Events.Subscribe<BattleRoundStarted>(e => order.Add($"round {e.Round}"));
            game.Events.Subscribe<BattleTurnStarted>(e => order.Add($"turn {e.Unit} {e.Round}"));
            game.Events.Subscribe<BattleEnded>(e => order.Add($"end {e.Winner} {e.Reason} {e.Experience}"));
            return order;
        }
    }

    [Fact]
    public void OverTcp_AClientOnThisComputer_PlaysWithTheHost()
    {
        var (session, host) = HostGame(Create("A...B"), remote: [Red]);
        using var listener = new TcpGameListener(port: 0, loopbackOnly: true);
        using var connection = TcpConnection.Connect("127.0.0.1", listener.Port, TimeSpan.FromSeconds(5));
        var client = new GameClient(connection);
        client.Join("Bob");

        Until(() =>
        {
            while (listener.TryAccept(out var accepted))
            {
                host.Accept(accepted);
            }

            Pump(host, client);
            return client.Session is not null;
        });
        session.EndTurn();
        Until(() =>
        {
            Pump(host, client);
            return client.Session!.State.CurrentPlayer.Id == Red;
        });
        var destination = new MapPosition(2, 0);
        Assert.NotNull(client.Session!.RoutePlans.Plan(Red, B, destination));
        Until(() =>
        {
            Pump(host, client);
            return session.RoutePlans.Destination(Red, B) == destination;
        });
        client.Session.Execute(new StepHeroCommand(Red, B, Direction.West));
        Until(() =>
        {
            Pump(host, client);
            return client.Session.State.GetHero(B).Position == new MapPosition(3, 0);
        });

        Assert.Equal(new MapPosition(3, 0), session.State.GetHero(B).Position);
    }

    /// <summary>Starts the game the way the game app does, and hosts it.</summary>
    private static (GameSession Session, GameHost Host) HostGame(GameState state, PlayerId[] remote)
    {
        var session = new GameSession(state);
        session.Start();
        return (session, new GameHost(session, remote));
    }

    private static List<T> Record<T>(GameSession session)
        where T : IEvent
    {
        var seen = new List<T>();
        session.Events.Subscribe<T>(seen.Add);
        return seen;
    }

    private static GameClient Connect(GameHost host, out LoopbackConnection clientEnd)
    {
        var (hostEnd, end) = LoopbackConnection.Pair();
        host.Accept(hostEnd);
        clientEnd = end;
        return new GameClient(end);
    }

    private static GameClient Join(GameHost host, string name = "Bob", PlayerId? seat = null)
    {
        var client = Connect(host, out _);
        client.Join(name, seat);
        Pump(host, client);
        Assert.True(client.Failure is null, client.Failure);
        Assert.NotNull(client.Session);
        return client;
    }

    /// <summary>Lets the messages go to and fro until nothing is left in flight (loopback links deliver at once).</summary>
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

    private static void Until(Func<bool> condition) =>
        Assert.True(SpinWait.SpinUntil(condition, TimeSpan.FromSeconds(30)), "No network progress before the test watchdog expired.");
}
