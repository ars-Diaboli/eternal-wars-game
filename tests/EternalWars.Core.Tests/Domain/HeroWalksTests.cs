using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Events;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Domain;

/// <summary>
/// A player's walk over the map, a step at a time (ADR-761): what a visit brings comes when the hero stands next to the place, a new order takes
/// the hero from the tile it has reached, and a route ends where the rules' whole move would end it.
/// </summary>
public class HeroWalksTests
{
    private static readonly GameOptions Refog = new(FogMode.ShroudWithRefog);

    // When things happen ---------------------------------------------------------------------------------------

    [Fact]
    public void APile_IsCollected_WhenTheHeroStandsNextToIt_NotOnTheClick()
    {
        var state = Create("A....", "....B");
        Add<ResourcePile>(state, BuiltInMapObjects.PileId(ResourceType.Gold), 4, 0);
        var screen = new Screen(state);
        var gold = state.GetPlayer(Blue).Resources.Gold;
        var collected = new List<double>();
        screen.Session.Events.Subscribe<ResourcePileCollected>(_ => collected.Add(screen.Playback.Now));

        screen.Walks.Walk(Blue, A, new MapPosition(4, 0));
        screen.Play(2.5); // the hero is still approaching the neighbouring tile
        Assert.Equal(gold, state.GetPlayer(Blue).Resources.Gold);
        Assert.Empty(collected);
        Assert.Empty(screen.Told);

        screen.Play(0.5);
        Assert.Equal(new MapPosition(3, 0), screen.ShownAt);
        Assert.Equal(2.75, Assert.Single(collected)); // the pickup command runs a frame before the last stride ends
        Assert.True(state.GetPlayer(Blue).Resources.Gold > gold);
        Assert.Equal(new MovementOutcome(3, MoveResult.CollectedFromAdjacent, Arrived: false), Assert.Single(screen.Told));
    }

    [Fact]
    public void ABattle_Starts_WhenTheHeroStandsNextToTheEnemy()
    {
        var state = Create("A...B", ".....");
        var screen = new Screen(state);

        screen.Walks.Walk(Blue, A, new MapPosition(4, 0));
        screen.Play(2.5);
        Assert.Null(state.DecidingBattle);
        Assert.Null(state.PendingDecision);

        screen.Play(0.5);
        Assert.Equal(new MapPosition(3, 0), screen.ShownAt);
        Assert.True(state.PendingDecision is not null || state.DecidingBattle is not null);
        Assert.Equal(new MovementOutcome(3, MoveResult.BattleStarted, Arrived: false), Assert.Single(screen.Told));
    }

    [Fact]
    public void AStep_IsMadeAFrameBeforeTheLastOneEnds_SoTheWalkDoesNotPause()
    {
        var screen = new Screen(Create("A....", "....B"));

        screen.Walks.Walk(Blue, A, new MapPosition(4, 0));
        screen.Play(4);

        Assert.Equal([0d, 1, 2, 3], screen.StepStarts);
        Assert.False(screen.Walks.IsWalking);
    }

    // Another destination --------------------------------------------------------------------------------------

    [Fact]
    public void ANewDestination_TakesTheHero_FromTheTileItIsSteppingOnto()
    {
        var state = Create(".....", "A....", ".....", "....B");
        var pile = Add<ResourcePile>(state, BuiltInMapObjects.PileId(ResourceType.Gold), 4, 1);
        var screen = new Screen(state);

        screen.Walks.Walk(Blue, A, pile.VisitPosition);
        screen.Play(1.5); // on the way from (1, 1) to (2, 1)
        screen.Walks.Walk(Blue, A, new MapPosition(2, 3));
        Assert.Equal(new MapPosition(2, 1), state.GetHero(A).Position);
        Assert.Equal(new MapPosition(2, 3), screen.Walks.DestinationOf(A));

        screen.Play(5);
        Assert.Equal([new(1, 1), new(2, 1), new(2, 2), new(2, 3)], screen.Tiles);
        Assert.Equal([0d, 1, 2, 3], screen.StepStarts); // the new way goes on where the old one was left, without a pause
        Assert.NotNull(state.FindObject(pile.Id));
        Assert.Equal(new MovementOutcome(2, MoveResult.Moved, Arrived: true), Assert.Single(screen.Told)); // the order called off tells nothing
    }

    [Fact]
    public void CallingOff_StopsTheHeroOnTheTileItIsSteppingOnto()
    {
        var state = Create("A....", "....B");
        var screen = new Screen(state);

        screen.Walks.Walk(Blue, A, new MapPosition(4, 0));
        screen.Play(1.5);
        screen.Walks.CallOff(A);
        Assert.True(screen.Walks.IsWalking); // the step is walked to its end

        screen.Play(3);
        Assert.False(screen.Walks.IsWalking);
        Assert.Null(screen.Walks.DestinationOf(A));
        Assert.Equal(new MapPosition(2, 0), state.GetHero(A).Position);
        Assert.Empty(screen.Told);
    }

    [Fact]
    public void AnotherHerosOrder_WaitsForTheFirstToArrive()
    {
        var state = Create("A....", "C....", "....B");
        var screen = new Screen(state);

        screen.Walks.Walk(Blue, A, new MapPosition(3, 0));
        screen.Play(1.5);
        screen.Walks.Walk(Blue, C, new MapPosition(2, 1));
        Assert.Equal(new MapPosition(3, 0), screen.Walks.DestinationOf(A));
        screen.Play(4);

        Assert.Equal([A, A, A, C, C], screen.Walkers);
        Assert.Equal(new MapPosition(3, 0), state.GetHero(A).Position);
        Assert.Equal(new MapPosition(2, 1), state.GetHero(C).Position);
        Assert.Equal(2, screen.Told.Count);
    }

    [Fact]
    public void AWalk_EndsQuietly_WithItsTurn()
    {
        var state = Create("A....", "....B");
        var screen = new Screen(state);

        screen.Walks.Walk(Blue, A, new MapPosition(4, 0));
        screen.Play(1.5);
        screen.Session.EndTurn(); // the turn timer ran out
        screen.Play(3);

        Assert.Equal(new MapPosition(2, 0), state.GetHero(A).Position);
        Assert.Empty(screen.Told);
        Assert.False(screen.Walks.IsWalking);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)] // the game menu was open meanwhile
    public void AWalk_AndWhatWaitsForIt_AreNotTakenIntoTheNextDay(bool held)
    {
        var session = SimultaneousDayTests.Started(SimultaneousDayTests.Duel(new GameOptions(FogMode.ShroudWithRefog) { SimultaneousFirstWeek = true }));
        var state = session.State;
        var screen = new Screen(session) { Held = held };
        var from = state.GetHero(A).Position;
        var ended = 0;

        screen.Walks.Step(Blue, A, Direction.East);
        screen.Walks.Step(Blue, A, Direction.East);
        screen.Walks.WhenStill(() => ended++);
        foreach (var player in new[] { Blue, Red })
        {
            session.Execute(new EndTurnCommand(player)).ThrowIfRejected(); // the timer closes every turn, and the next day opens at once
        }

        Assert.True(state.IsTurnOf(Blue));
        screen.Play(1);
        screen.Held = false;
        screen.Play(5);

        Assert.Equal(held ? from : new MapPosition(from.X + 1, from.Y), state.GetHero(A).Position);
        Assert.Equal(0, ended);
        Assert.False(screen.Walks.IsWalking);
    }

    [Fact]
    public void AStepThatEndsTheGame_IsTheLast()
    {
        var state = Create("A....", "....B");
        var screen = new Screen(state);

        screen.Walks.Walk(Blue, A, new MapPosition(4, 0));
        screen.Play(0.5);
        state.Outcome = new GameOutcome([Blue], KeyedLine.Written("won"), state.Date);
        screen.Play(5);

        Assert.Equal(new MapPosition(1, 0), state.GetHero(A).Position);
        Assert.Empty(screen.Told); // no refusal over the result
    }

    [Fact]
    public void AViewThatFails_DoesNotMakeTheStepAgain()
    {
        var state = Create("A....", "....B");
        var screen = new Screen(state);
        using (screen.Session.Events.Subscribe<HeroMoved>(_ => throw new InvalidOperationException("a view")))
        {
            Assert.ThrowsAny<Exception>(() => screen.Walks.Step(Blue, A, Direction.East));
        }

        screen.Play(5);
        Assert.Equal(new MapPosition(1, 0), state.GetHero(A).Position);
        Assert.False(screen.Walks.IsWalking);
        screen.Walks.Step(Blue, A, Direction.East);
        Assert.Equal(new MapPosition(2, 0), state.GetHero(A).Position);
    }

    [Fact]
    public void AnotherPersonsHero_WalkingAtTheSameTime_DoesNotHoldTheHeroUp()
    {
        var screen = new Screen(Create("A....", "....B"));

        screen.Walks.Walk(Blue, A, new MapPosition(4, 0));
        for (var i = 0; i < 4; i++)
        {
            var start = screen.Playback.Book(screen.Playback.Now, 1, computer: false, aside: true);
            Assert.Equal(screen.Playback.Now, start);
            screen.Play(1);
        }

        Assert.Equal([0d, 1, 2, 3], screen.StepStarts);
    }

    [Fact]
    public void AnOrderOutOfTurn_TellsWhyNot()
    {
        var state = Create("A....", "....B");
        var screen = new Screen(state);
        var refusals = new List<string?>();
        screen.Walks.Ended += (_, result) => refusals.Add(result.IsAccepted ? null : result.Error);

        screen.Walks.Walk(Red, A, new MapPosition(4, 0)); // Red's command for Blue's hero
        screen.Walks.Step(Red, A, Direction.East);

        Assert.Equal(2, refusals.Count);
        Assert.All(refusals, Assert.NotNull);
        Assert.False(screen.Walks.IsWalking);
        Assert.Equal(new MapPosition(0, 0), state.GetHero(A).Position);
    }

    [Fact]
    public void AHeroMovedByASpell_LeavesItsRoute()
    {
        var state = Create("A....", ".....", "....B");
        var screen = new Screen(state);

        screen.Walks.Walk(Blue, A, new MapPosition(4, 0));
        screen.Play(1.5);
        state.GetHero(A).Position = new MapPosition(3, 1); // next to the route's next tile, but not on the route
        screen.Play(3);

        Assert.Equal(new MapPosition(3, 1), state.GetHero(A).Position);
        Assert.Equal(new MovementOutcome(2, MoveResult.Interrupted, Arrived: false), Assert.Single(screen.Told));
    }

    // What waits for the walk ----------------------------------------------------------------------------------

    [Fact]
    public void EndTurnWaitsForFlightAndItsFinalApproach()
    {
        var screen = new Screen(Create("A....", "....B"));
        screen.Walks.BeginFlight();
        var ended = false;
        screen.Walks.WhenStill(() => ended = true);
        screen.Play(1);
        Assert.False(ended);
        screen.Playback.Book(screen.Playback.Now, 1, computer: false);
        screen.Walks.EndFlight();
        screen.Play(0.5);
        Assert.False(ended);
        screen.Play(0.5);
        Assert.True(ended);
    }

    [Fact]
    public void TheEndOfTheTurn_WaitsForTheHero_UnlessItIsSentElsewhere()
    {
        var screen = new Screen(Create("A....", "....B"));
        var ended = 0;
        screen.Walks.WhenStill(() => ended++); // nobody walks: at once
        Assert.Equal(1, ended);

        screen.Walks.Walk(Blue, A, new MapPosition(2, 0));
        screen.Walks.WhenStill(() => ended++);
        screen.Play(1.5);
        Assert.Equal(1, ended);
        screen.Play(0.5);
        Assert.Equal(2, ended);

        screen.Walks.Walk(Blue, A, new MapPosition(4, 0));
        screen.Walks.WhenStill(() => ended++);
        screen.Play(0.5);
        screen.Walks.Walk(Blue, A, new MapPosition(0, 0));
        screen.Play(9);
        Assert.Equal(2, ended);
    }

    [Fact]
    public void AWindowAtTheEndOfTheWalk_TakesTheEndOfTheTurnBack()
    {
        var screen = new Screen(Create("A....", "....B"));
        var ended = 0;
        screen.Walks.Walk(Blue, A, new MapPosition(2, 0));
        screen.Walks.WhenStill(() => ended++);

        screen.Play(1.75); // the last step was made, and is walked to its end
        Assert.Equal(0, ended);
        screen.Held = true; // the dwelling's screen opens
        screen.Play(1);
        screen.Held = false;
        screen.Play(5);

        Assert.Equal(0, ended);
        Assert.False(screen.Walks.IsWalking);
    }

    [Fact]
    public void WhileSomethingHoldsTheMap_TheHeroStops_AndThenWalksOn()
    {
        var state = Create("A....", "....B");
        var screen = new Screen(state);
        var ended = 0;

        screen.Walks.Walk(Blue, A, new MapPosition(3, 0));
        screen.Walks.WhenStill(() => ended++);
        screen.Play(0.5);
        screen.Held = true;
        Assert.False(screen.Walks.GoesOn(A)); // so it slows to a stop
        screen.Play(5);
        Assert.Equal(new MapPosition(1, 0), state.GetHero(A).Position);
        Assert.True(screen.Walks.IsWalking);

        screen.Held = false;
        screen.Play(3);
        Assert.Equal(new MapPosition(3, 0), state.GetHero(A).Position);
        Assert.Equal(0, ended); // the window took the End turn back
    }

    // Keys -----------------------------------------------------------------------------------------------------

    [Fact]
    public void EveryKeyPress_IsAStep_ButAHeldKey_QueuesOnlyOne()
    {
        var state = Create("A.........", ".........B");
        var screen = new Screen(state);

        screen.Walks.Step(Blue, A, Direction.East);
        screen.Walks.Step(Blue, A, Direction.East);
        screen.Walks.Step(Blue, A, Direction.East);
        Assert.Equal(new MapPosition(1, 0), state.GetHero(A).Position); // the others wait for the hero
        screen.Play(4);
        Assert.Equal(new MapPosition(3, 0), state.GetHero(A).Position);

        screen.KeyDown = true;
        for (var i = 0; i < 6; i++) // held for a step and a half: the key repeats every quarter
        {
            screen.Walks.Step(Blue, A, Direction.East, isHeld: () => screen.KeyDown);
            Assert.True(screen.Walks.GoesOn(A));
            screen.Play(0.25);
        }

        screen.KeyDown = false;
        screen.Play(4);
        Assert.Equal(new MapPosition(6, 0), state.GetHero(A).Position);
        Assert.False(screen.Walks.GoesOn(A));
    }

    [Fact]
    public void AKey_EndsTheRoute()
    {
        var state = Create("A....", ".....", "....B");
        var screen = new Screen(state);

        screen.Walks.Walk(Blue, A, new MapPosition(4, 0));
        screen.Play(0.5);
        screen.Walks.Step(Blue, A, Direction.South);
        screen.Play(4);

        Assert.Equal([new(1, 0), new(1, 1)], screen.Tiles);
    }

    // As the rules' whole move ---------------------------------------------------------------------------------

    public static TheoryData<string> Situations => [.. Worlds.Keys];

    /// <summary>
    /// The same route walked step by step and in one command: it stops at the same tile for the same reason, and the game is the same after it.
    /// </summary>
    [Theory]
    [MemberData(nameof(Situations))]
    public void ARoute_EndsAsTheWholeMoveDoes(string situation)
    {
        var (whole, target) = Worlds[situation]();
        var (stepped, _) = Worlds[situation]();
        var expected = whole.MoveTo(A, target);
        var screen = new Screen(stepped);

        screen.Walks.Walk(Blue, A, target);
        screen.Play(30);

        Assert.Equal(expected, Assert.Single(screen.Told));
        Assert.Equal(GameStateDigest.Compute(whole.State), GameStateDigest.Compute(stepped.State));
        Assert.All(stepped.CommandLog, c => Assert.IsType<StepHeroCommand>(c));
        Assert.InRange(stepped.CommandLog.Count, 0, expected.StepsTaken + 1); // none for a step there is no movement for
    }

    [Fact]
    public void TheSituations_EndForEveryReasonARouteHas() =>
        Assert.Equal(
            [MoveResult.Moved, MoveResult.DecisionPending, MoveResult.Blocked, MoveResult.NotEnoughMovementPoints, MoveResult.Interrupted,
                MoveResult.BattleStarted, MoveResult.EnemySpotted, MoveResult.GuardEncountered, MoveResult.CollectedFromAdjacent],
            Worlds.Values.Select(world => world()).Select(w => w.Session.MoveTo(A, w.Target).StopReason).Distinct().Order());

    [Fact]
    public void NoRoute_TellsSo()
    {
        var screen = new Screen(Create("A~.", "B~."));

        screen.Walks.Walk(Blue, A, new MapPosition(2, 0));

        Assert.Equal(new MovementOutcome(0, MoveResult.NoPath, Arrived: false), Assert.Single(screen.Told));
        Assert.Empty(screen.Session.CommandLog);
    }

    [Fact]
    public void AtInstantSpeed_ARouteIsOneCommand()
    {
        var state = Create("A....", "....B");
        var screen = new Screen(state) { StepSeconds = 0, Instant = true };

        screen.Walks.Walk(Blue, A, new MapPosition(4, 0));

        Assert.Equal(new MapPosition(4, 0), state.GetHero(A).Position);
        Assert.Equal(new MoveHeroCommand(Blue, A, new MapPosition(4, 0)), Assert.Single(screen.Session.CommandLog));
        Assert.Equal(new MovementOutcome(4, MoveResult.Moved, Arrived: true), Assert.Single(screen.Told));
    }

    [Fact]
    public void OnlyTheLastStepOfTheRouteOrTheDay_IsTheWalksEnd()
    {
        var state = Create("A....", "....B");
        var screen = new Screen(state);
        Assert.Null(screen.Walks.GoesOn(A)); // not this screen's

        screen.Walks.Walk(Blue, A, new MapPosition(3, 0));
        Assert.True(screen.Walks.GoesOn(A));
        Assert.Null(screen.Walks.GoesOn(B));
        screen.Play(2.5);
        Assert.False(screen.Walks.GoesOn(A)); // the third step, onto the route's end

        screen.Play(1);
        state.GetHero(A).MovementPoints = 50; // one step more today
        screen.Walks.Walk(Blue, A, new MapPosition(0, 0));
        Assert.False(screen.Walks.GoesOn(A));
    }

    // The worlds a route meets ---------------------------------------------------------------------------------

    private static readonly Dictionary<string, Func<(GameSession Session, MapPosition Target)>> Worlds = new()
    {
        ["open ground"] = () => (Start(Create("A....", "....B")), new MapPosition(3, 0)),
        ["a pile"] = () => WithObject(BuiltInMapObjects.PileId(ResourceType.Lumber), Create("A....", "....B"), 4, 0),
        ["a chest asks"] = () =>
        {
            var state = Create("A....", "....B");
            var chest = Add<TreasureChest>(state, BuiltInMapObjects.TreasureChest, 4, 0);
            chest.FixedValues = new ChestValues(1500, 1000);
            return (Start(state), chest.VisitPosition);
        },
        ["a day's movement"] = () => (Start(Create("A...................", "B...................")), new MapPosition(19, 0)),
        ["an enemy hero"] = () => (Start(Create("A...B", ".....")), new MapPosition(4, 0)),
        ["an enemy comes into sight"] = () => (Start(Create(Refog, "A......B....", "############")), new MapPosition(10, 0)),
        ["through a gate"] = () =>
        {
            var state = CreateLevels(["A....", ".....", "....B"], [".....", ".....", "....."]);
            var surface = Add<TwoWayGate>(state, BuiltInMapObjects.SubterraneanGate, 2, 0);
            var underground = Add<TwoWayGate>(state, BuiltInMapObjects.SubterraneanGate, 0, 0, 1);
            Link(surface, underground);
            return (Start(state), new MapPosition(4, 2, 1));
        },
        ["onto a gate's exit"] = () =>
        {
            var state = CreateLevels(["A....", ".....", "....B"], [".....", ".....", "....."]);
            var surface = Add<TwoWayGate>(state, BuiltInMapObjects.SubterraneanGate, 2, 0);
            var underground = Add<TwoWayGate>(state, BuiltInMapObjects.SubterraneanGate, 0, 0, 1);
            Link(surface, underground);
            return (Start(state), surface.VisitPosition);
        },
        ["over a deposit"] = () =>
        {
            var state = Create("#######", "#######", "A......", "######B");
            Add<Deposit>(state, DepositRules.Id(ResourceType.Crystal), 2, 0); // entrance (3, 2)
            state.GetPlayer(Blue).Resources = new ResourceSet(Gold: 5000, Ore: 8);
            return (Start(state), new MapPosition(6, 2));
        },
        ["a cell blocked unseen"] = () =>
        {
            var session = Start(Create("##########", "A.........", "#########B"));
            Unseen(session.State, BuiltInMapObjects.TwoWayMonolith, 5, 1);
            return (session, new MapPosition(9, 1));
        },
        ["a garrison retaken unseen"] = () =>
        {
            var state = Create("##########", "A.........", "#########B");
            var garrison = Add<MapGarrison>(state, BuiltInMapObjects.VerticalGarrison, 4, 0);
            garrison.Owner = Blue;
            var session = Start(state);
            garrison.Owner = Red;
            return (session, new MapPosition(9, 1));
        },
        ["a guard unseen"] = () =>
        {
            var session = Start(Create("##########", "A.........", "#########B"));
            var monster = (MonsterGuard)Unseen(session.State, BuiltInMapObjects.Monster, 6, 0);
            (monster.Creature, monster.Count, monster.Disposition, monster.NeverFlees) = (BuiltInCreatures.Footman, 1, GuardDisposition.Savage, true);
            return (session, new MapPosition(9, 1));
        },
    };

    private static (GameSession Session, MapPosition Target) WithObject(string definition, GameState state, int x, int y)
    {
        var visited = Add<MapObject>(state, definition, x, y);
        return (Start(state), visited.VisitPosition);
    }

    /// <summary>An object no one noticed being placed: the players' memory does not know it.</summary>
    private static MapObject Unseen(GameState state, string definition, int x, int y)
    {
        var placed = MapObject.Create(state.NextObjectId(), MapObjectCatalog.Default.Get(definition), new MapPosition(x, y));
        state.AddObject(placed);
        return placed;
    }

    /// <summary>A screen that shows the walks: a second a step, four frames a second.</summary>
    private sealed class Screen
    {
        private const double Frame = 0.25;
        private readonly List<(double End, MapPosition At)> _shown = [];

        public Screen(GameState state)
            : this(Start(state))
        {
        }

        public Screen(GameSession session)
        {
            Session = session;
            Walks = new HeroWalks(session, Playback) { IsHeld = () => Held || session.State.PendingDecision is not null, IsInstant = () => Instant };
            Walks.Ended += (_, result) => Told.Add(result.Outcome);
            session.Events.Subscribe<HeroMoved>(e =>
            {
                var start = Playback.Book(Playback.Now, StepSeconds, computer: false);
                StepStarts.Add(start);
                Walkers.Add(e.Hero);
                Tiles.Add(e.To);
                _shown.Add((start + StepSeconds, e.To));
            });
        }

        public GameSession Session { get; }

        public WalkPlayback Playback { get; } = new();

        public HeroWalks Walks { get; }

        public double StepSeconds { get; init; } = 1;

        public bool Instant { get; init; }

        public bool Held { get; set; }

        public bool KeyDown { get; set; }

        /// <summary>What the status line was told of the walks.</summary>
        public List<object?> Told { get; } = [];

        public List<double> StepStarts { get; } = [];

        public List<HeroId> Walkers { get; } = [];

        public List<MapPosition> Tiles { get; } = [];

        /// <summary>The last tile a hero is seen to have reached.</summary>
        public MapPosition ShownAt => _shown.Last(s => s.End <= Playback.Now).At;

        public void Play(double seconds)
        {
            for (var played = 0d; played < seconds; played += Frame)
            {
                Playback.Advance(Frame);
                Walks.Advance(Frame);
            }
        }
    }
}
