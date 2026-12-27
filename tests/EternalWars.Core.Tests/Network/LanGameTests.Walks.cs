using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Events;
using EternalWars.Core.Network;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Network;

/// <summary>A LAN client's walk, a step at a time (ADR-761): each step goes to the host and is walked when it has come back.</summary>
public partial class LanGameTests
{
    [Fact]
    public void AClientsHero_CollectsAPile_WhenItStandsNextToIt_OnTheHostToo()
    {
        var state = Create("A....", "....B");
        var pile = Add<ResourcePile>(state, BuiltInMapObjects.PileId(ResourceType.Gold), 4, 0);
        var (session, host) = HostGame(state, remote: [Blue]);
        var client = Join(host);
        var screen = new ClientScreen(host, client);

        Assert.NotNull(client.Session!.RoutePlans.Plan(Blue, A, pile.VisitPosition));
        var visits = new List<MapObjectVisited>();
        client.Session.Events.Subscribe<MapObjectVisited>(visits.Add);
        var rewards = new List<ResourcePileCollected>();
        client.Session.Events.Subscribe<ResourcePileCollected>(rewards.Add);
        screen.Walks.Walk(Blue, A, pile.VisitPosition);
        screen.Play(2.5);
        Assert.Equal(new MapPosition(3, 0), client.Session!.State.GetHero(A).Position);
        Assert.NotNull(session.State.FindObject(pile.Id));

        screen.Play(2);
        Assert.Null(session.State.FindObject(pile.Id));
        Assert.Null(client.Session.State.FindObject(pile.Id));
        Assert.Equal(new MapPosition(3, 0), session.State.GetHero(A).Position);
        Assert.Equal(session.State.GetHero(A).Position, client.Session.State.GetHero(A).Position);
        Assert.Equal(session.State.GetHero(A).MovementPoints, client.Session.State.GetHero(A).MovementPoints);
        Assert.True(Assert.Single(screen.Told).IsSent); // the host sends the visit and reward, without a fourth stride
        Assert.Contains(new MapObjectVisited(A, pile.Id), visits);
        Assert.Equal(pile.Id, Assert.Single(rewards).Object);
        Assert.Null(client.Session.RoutePlans.Destination(Blue, A));
        Assert.Null(session.RoutePlans.Destination(Blue, A));
        Assert.Equal([true, true, true], screen.Steps.Select(s => s.Passing));

        // The first step comes back a frame late; the later ones are sent that much ahead, so the walk does not falter.
        Assert.Equal([1d, 1], screen.Starts.Zip(screen.Starts.Skip(1), (first, second) => second - first));
    }

    [Fact]
    public void AClientsNewDestination_WaitsForTheStepUnderWay()
    {
        var state = Create("A....", ".....", ".....", "....B");
        var (session, host) = HostGame(state, remote: [Blue]);
        var client = Join(host);
        var screen = new ClientScreen(host, client);

        screen.Walks.Walk(Blue, A, new MapPosition(4, 0)); // sent, not back yet
        screen.Walks.Walk(Blue, A, new MapPosition(1, 2));
        screen.Play(5);

        Assert.Equal([new(1, 0), new(1, 1), new(1, 2)], screen.Steps.Select(s => s.To));
        Assert.Equal(new MapPosition(1, 2), session.State.GetHero(A).Position);
        Assert.Equal(new MovementOutcome(2, MoveResult.Moved, Arrived: true), Assert.Single(screen.Told).Outcome);
    }

    [Fact]
    public void AClientsHeroThatMeetsAnEnemy_Stops_WithNothingToTell()
    {
        var (session, host) = HostGame(Create("A..B", "...."), remote: [Blue]);
        var client = Join(host);
        var screen = new ClientScreen(host, client);

        screen.Walks.Walk(Blue, A, new MapPosition(3, 0));
        screen.Play(5);

        Assert.Equal(new MapPosition(2, 0), session.State.GetHero(A).Position);
        Assert.True(session.State.PendingDecision is not null || session.State.DecidingBattle is not null);
        var told = Assert.Single(screen.Told);
        Assert.True(told.IsSent);
        Assert.Equal("", MoveOutcomeText.Of(told));
        Assert.False(screen.Walks.IsWalking);
    }

    [Fact]
    public void AStepTheHostRefuses_EndsTheWalk()
    {
        var (session, host) = HostGame(Create("A....", "....B"), remote: [Blue]);
        var client = Join(host);
        var screen = new ClientScreen(host, client);
        client.CommandRefused += _ => screen.Walks.Refused();

        screen.Walks.Walk(Blue, A, new MapPosition(4, 0));
        host.ExecuteAsHost(new EndTurnCommand(Blue)).ThrowIfRejected(); // the turn timer runs out before the step arrives
        screen.Play(3);

        Assert.Equal(new MapPosition(0, 0), session.State.GetHero(A).Position);
        Assert.False(screen.Walks.IsWalking);
        Assert.Empty(screen.Told);
    }

    [Fact]
    public void ALinkLostDuringAStep_EndsTheWalk()
    {
        var (_, host) = HostGame(Create("A....", "....B"), remote: [Blue]);
        var client = Join(host);
        var screen = new ClientScreen(host, client);
        client.Disconnected += _ => screen.Walks.Refused();

        screen.Walks.Walk(Blue, A, new MapPosition(4, 0));
        host.Dispose();
        screen.PlayAlone(3);

        Assert.NotNull(client.Failure);
        Assert.False(screen.Walks.IsWalking);
        screen.Walks.Step(Blue, A, Direction.East);
        Assert.False(Assert.Single(screen.Told).IsAccepted); // told why not, instead of waiting for good
    }

    /// <summary>A long walk sends many commands for one click; it is the hero's movement that limits them (ADR-525, ADR-761).</summary>
    [Fact]
    public void AClientsLongWalk_IsNotRefused_ButStepsThatLeadNowhereAre()
    {
        const int Steps = NetLimits.Commands + 30;
        var state = Create("A.", "~B");
        var (session, host) = HostGame(state, remote: [Blue]);
        var client = Join(host);
        var refusals = new List<string>();
        client.CommandRefused += refusals.Add;
        session.State.GetHero(A).MovementPoints = 1_000_000;
        var logged = session.CommandLog.Count;

        for (var i = 0; i < Steps; i++)
        {
            client.Session!.Execute(new StepHeroCommand(Blue, A, i % 2 == 0 ? Direction.East : Direction.West));
            Pump(host, client);
        }

        Assert.Empty(refusals);
        Assert.Equal(logged + Steps, session.CommandLog.Count);

        for (var i = 0; i < Steps; i++)
        {
            client.Session!.Execute(new StepHeroCommand(Blue, A, Direction.South)); // into the water
            Pump(host, client);
        }

        Assert.Equal(logged + Steps + NetLimits.Commands, session.CommandLog.Count);
        Assert.Equal(Steps - NetLimits.Commands, refusals.Count);
    }

    /// <summary>
    /// Two allies in sight of each other play the same day at once (ADR-366). The client is not told so, yet the host's hero neither holds the
    /// client's up nor makes it wait for what it visits.
    /// </summary>
    [Fact]
    public void OnASimultaneousDay_AnotherPersonsWalkAndVisit_DoNotHoldTheClientsHeroUp()
    {
        const string Open = ".................";
        var state = Create(new GameOptions { SimultaneousFirstWeek = true, HostPlayer = Blue }, Open, Open, Open, "..........A...B..");
        foreach (var tile in Enumerable.Range(0, Open.Length).SelectMany(x => Enumerable.Range(0, 4).Select(y => new MapPosition(x, y))).Where(t => t.X != 12))
        {
            state.Map.SetStartZone(tile, tile.X < 12 ? Blue : Red);
        }

        state.Setup.AssignTeams(new Dictionary<PlayerId, TeamId> { [Blue] = new(0), [Red] = new(0) });
        var theirs = Add<MapObject>(state, BuiltInMapObjects.Windmill, 7, 1); // entered at (8, 2)
        var own = Add<MapObject>(state, BuiltInMapObjects.Windmill, 9, 1); // entered at (10, 2)
        var (session, host) = HostGame(state, remote: [Red]);
        var client = Join(host);
        var view = client.Session!.State;
        var screen = new ClientScreen(host, client);
        var visits = new List<(MapObjectId Object, bool Own)>();
        client.Session.Events.Subscribe<MapObjectVisited>(e => visits.Add((e.Object, WalkOwners.IsCurrentPlayers(view, e.Hero))));
        var steps = Record<HeroMoved>(client.Session);
        Assert.True(session.State.IsSimultaneous);
        Assert.False(view.IsSimultaneous);

        screen.Walks.Walk(Red, B, own.VisitPosition);
        foreach (var direction in new[] { Direction.West, Direction.East, Direction.West, Direction.NorthWest, Direction.East })
        {
            session.Execute(new StepHeroCommand(Blue, A, direction)).ThrowIfRejected();
            screen.Play(1);
        }

        Assert.Equal(4, steps.Count(s => s.Hero == A)); // the paid visit has no stride
        Assert.Equal([1d, 1], screen.Starts.Zip(screen.Starts.Skip(1), (first, second) => second - first));
        Assert.Equal(own.VisitPosition.X + 1, session.State.GetHero(B).Position.X);
        Assert.Equal(session.State.GetHero(B).Position, view.GetHero(B).Position);
        Assert.Equal([(theirs.Id, false), (own.Id, true)], visits);
    }

    [Fact]
    public void OnlyAPersonElsewhereWhoPlaysAtTheSameTime_WalksBesideThisScreensHeroes()
    {
        var day = Create("A....", "....B");
        var none = (PlayerId _) => false;
        var red = (PlayerId player) => player == Red;
        var everyone = (PlayerId _) => true;

        Assert.False(WalkOwners.WalkBeside(day, Red, none)); // one computer
        Assert.True(WalkOwners.WalkBeside(day, Red, red)); // Blue's client, whose own turn is open
        Assert.False(WalkOwners.WalkBeside(day, Blue, red));
        Assert.False(WalkOwners.WalkBeside(day, Blue, player => player == Blue)); // Red's client in Blue's turn
        Assert.False(WalkOwners.WalkBeside(day, Red, everyone)); // a spectator sees one walk after another

        var computers = Create("A....", "....B");
        computers.GetPlayer(Red).IsHuman = false;
        Assert.False(WalkOwners.WalkBeside(computers, Red, red));
    }

    /// <summary>A client's screen that shows the walks, a second a step and four frames a second; what it sends is back a frame later.</summary>
    private sealed class ClientScreen
    {
        private const double Frame = 0.25;
        private readonly GameHost _host;
        private readonly GameClient _client;
        private readonly WalkPlayback _playback = new();

        public ClientScreen(GameHost host, GameClient client)
        {
            (_host, _client) = (host, client);
            Walks = new HeroWalks(client.Session!, _playback);
            Walks.Ended += (_, result) => Told.Add(result);
            client.Session!.Events.Subscribe<HeroMoved>(e =>
            {
                var state = client.Session.State;
                var owner = state.GetHero(e.Hero).Owner;
                var start = _playback.Book(_playback.Now, 1, computer: false, aside: WalkOwners.WalkBeside(state, owner, player => player != client.Seat));
                if (owner == client.Seat)
                {
                    Starts.Add(start);
                    Steps.Add(e);
                }
            });
            client.Session.Events.Subscribe<CommandExecuted>(e => Walks.Executed(e.Command));
        }

        public HeroWalks Walks { get; }

        public List<CommandResult> Told { get; } = [];

        public List<HeroMoved> Steps { get; } = [];

        public List<double> Starts { get; } = [];

        public void Play(double seconds)
        {
            for (var played = 0d; played < seconds; played += Frame)
            {
                _playback.Advance(Frame);
                Pump(_host, _client);
                Walks.Advance(Frame);
            }
        }

        /// <summary>As <see cref="Play"/>, with the host gone.</summary>
        public void PlayAlone(double seconds)
        {
            for (var played = 0d; played < seconds; played += Frame)
            {
                _playback.Advance(Frame);
                _client.Poll();
                Walks.Advance(Frame);
            }
        }
    }
}
