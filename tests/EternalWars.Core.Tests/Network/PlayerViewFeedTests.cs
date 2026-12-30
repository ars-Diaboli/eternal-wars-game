using EternalWars.Core.Data.Templates;
using EternalWars.Core.Domain.AI;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Decisions;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Events;
using EternalWars.Core.Generation;
using EternalWars.Core.Network;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Network;

/// <summary>
/// A client's view feed (ADR-193) looks again only at what the events since its last update name, unless one of them may change more: what it
/// sends is always what looking at every piece sends.
/// </summary>
public class PlayerViewFeedTests
{
    [Fact]
    public void JoiningAfterRefogShowsOnlyTheLastSeenFortUntilRediscoveryThenTracksConstruction()
    {
        var row = new string('.', 30);
        var options = new GameOptions(FogMode.ShroudWithRefog);
        var field = new[] { row, row, row, row, "A" + new string('.', 28) + "B", row, row, row, row };
        var state = Create(options, field);
        var town = AddTown(state, TownIds.Haven, 9, 1, Red);
        town.SetLevel(BuiltInBuildings.Fort, 0);
        state.GetPlayer(Red).Resources = new ResourceSet(Gold: 20_000, Lumber: 50, Ore: 50);
        var session = Start(state, revealAll: false);
        var near = new MapPosition(5, 4);
        Assert.True(session.MoveTo(A, near).Arrived);
        Assert.True(session.MoveTo(A, new MapPosition(0, 4)).Arrived);
        session.EndTurn();
        session.Execute(new BuildCommand(Red, town.Id, BuiltInBuildings.Fort)).ThrowIfRejected();
        session.EndTurn();

        var feed = new PlayerViewFeed(state, Blue);
        var bus = new EventBus();
        var client = GameSession.FollowingHost(Create(options, field), bus);
        var mirror = new ViewMirror(client.State, client.ViewSink!, Blue, bus);
        mirror.Apply(feed.First());
        session.Events.Subscribe<IEvent>(e => feed.Capture(e, []));
        Assert.Equal(1, state.Memory.Get(Red, town.Id)!.Look.FortLevel);
        Assert.Equal(0, client.State.Memory.Get(Blue, town.Id)!.Look.FortLevel);
        Assert.Equal(0, Assert.IsType<Town>(client.State.GetObject(town.Id)).Level(BuiltInBuildings.Fort));

        Assert.True(session.MoveTo(A, near).Arrived);
        mirror.Apply(Assert.IsType<ViewUpdate>(feed.Next()));
        Assert.Equal(1, client.State.Memory.Get(Blue, town.Id)!.Look.FortLevel);
        session.EndTurn();
        mirror.Apply(Assert.IsType<ViewUpdate>(feed.Next()));
        session.Execute(new BuildCommand(Red, town.Id, BuiltInBuildings.Fort)).ThrowIfRejected();
        mirror.Apply(Assert.IsType<ViewUpdate>(feed.Next()));
        Assert.Equal(2, client.State.Memory.Get(Blue, town.Id)!.Look.FortLevel);
    }

    [Fact]
    public void RefogSendsOneSnapshotThenAppliesTheEntireWalkBeforePublishing()
    {
        const string row = "A......................";
        var options = new GameOptions(FogMode.ShroudWithRefog, RefogMargin: 0);
        var session = Start(Create(options, row), revealAll: false);
        var feed = new PlayerViewFeed(session.State, Blue);
        var bus = new EventBus();
        var client = GameSession.FollowingHost(Create(options, row), bus);
        var mirror = new ViewMirror(client.State, client.ViewSink!, Blue, bus);
        var first = feed.First();
        Assert.NotEmpty(first.Sight!);
        mirror.Apply(first);
        var moves = 0;
        session.Events.Subscribe<IEvent>(e => feed.Capture(e, []));
        client.Events.Subscribe<HeroMoved>(_ =>
        {
            moves++;
            Assert.Equivalent(session.State.Fog.SightOf(Blue), client.State.Fog.SightOf(Blue), strict: true);
        });

        // Tile 8 enters and leaves sight between two polls, then comes back on the return trip.
        for (var step = 0; step < 14; step++)
        {
            session.Step(A, Direction.East);
        }

        Receive();
        Assert.False(client.State.Fog.IsInSight(Blue, new MapPosition(8, 0)));
        session.Step(A, Direction.West);
        Receive();
        Assert.True(client.State.Fog.IsInSight(Blue, new MapPosition(8, 0)));
        Assert.Equal(15, moves);
        Assert.Null(feed.Next());

        void Receive()
        {
            var delta = Assert.IsType<ViewUpdate>(feed.Next());
            Assert.Null(delta.Sight);
            mirror.Apply(Assert.IsType<ViewUpdate>(NetSerializer.Deserialize(NetSerializer.Serialize(delta), fromClient: false)));
        }
    }

    [Fact]
    public void InvalidFogCellsRejectTheWholeBatchBeforeChangingSightOrPublishing()
    {
        var bus = new EventBus();
        var client = GameSession.FollowingHost(Create(new GameOptions(FogMode.ShroudWithRefog), "A..."), bus);
        var mirror = new ViewMirror(client.State, client.ViewSink!, Blue, bus);
        var codec = new StateCodec(client.State);
        var seen = new MapPosition(0, 0);
        var outside = new MapPosition(4, 0);
        var snapshot = new ViewUpdate(1, [], [], [seen], []);
        Assert.Throws<InvalidDataException>(() => mirror.Apply(snapshot with { Sight = [outside] }));
        Assert.Empty(client.State.Fog.SightOf(Blue));
        mirror.Apply(snapshot);
        var published = 0;
        client.Events.Subscribe<IEvent>(_ => published++);
        var first = codec.Write<IEvent>(new SightChanged(Blue, [new MapPosition(1, 0)], [seen]))!;
        IEvent[] invalid =
        [
            new SightChanged(Blue, [outside], []),
            new SightChanged(Blue, [], [new MapPosition(0, 0, 1)]),
            new SightChanged(Red, [seen], []),
            new TilesRevealed(Blue, [new MapPosition(0, -1)]),
        ];
        foreach (var e in invalid)
        {
            var delta = new ViewUpdate(2, [], [], null, [first, codec.Write(e)!]);
            Assert.Throws<InvalidDataException>(() => mirror.Apply(delta));
            Assert.Equal([seen], client.State.Fog.SightOf(Blue));
            Assert.Equal(0, published);
        }
    }

    [Fact]
    public void RiddleAnswersStayOnTheHostInObjectsQuestionsAndEvents()
    {
        var state = Create("........", "........", "........", "........", "...A...B");
        var sphinx = Add<Sphinx>(state, BuiltInMapObjects.Sphinx, 2, 0);
        sphinx.Riddle = new Riddle("Which door?", "North", "South", "West");
        var session = Start(state);
        var feed = new PlayerViewFeed(state, Blue);
        Assert.DoesNotContain("Which door?", Wire(feed.First()));
        session.Events.Subscribe<IEvent>(e => feed.Capture(e, []));
        session.Execute(new MoveHeroCommand(Blue, A, sphinx.VisitPosition)).ThrowIfRejected();
        var decision = Assert.IsType<SphinxDecision>(state.PendingDecision);
        var update = Assert.IsType<ViewUpdate>(feed.Next());
        var wire = Wire(update)!;
        Assert.Contains("Which door?", wire);
        Assert.DoesNotContain("Correct", wire);
        var game = new StateCodec(state).Read<GameView>(Assert.Single(update.Changes, c => c.Kind == "game").Value);
        Assert.Equal(decision.Options, Assert.IsType<SphinxDecision>(game!.Decision).Options);
        Assert.DoesNotContain("Which door?", Wire(new PlayerViewFeed(state, Red).First()));
        session.Execute(new AnswerSphinxCommand(Blue, decision.Correct)).ThrowIfRejected();
        Assert.DoesNotContain("Correct", Wire(feed.Next()));
        Assert.NotNull(sphinx.Riddle);
    }

    [Fact]
    public void AForeignCollectionOnlyRevealsWhetherASharedRewardIsGone()
    {
        var state = Create("..........", "..........", "...A......", "..........", ".........B");
        var stone = Add<TrainingSite>(state, BuiltInMapObjects.LearningStone, 2, 0);
        var corpse = Add<LootSite>(state, BuiltInMapObjects.Corpse, 6, 0);
        var session = Start(state);
        session.Visit(A, stone);
        session.TakeLevelUps();
        session.Visit(A, corpse);

        Assert.False(stone.ForViewer(state, Red).Visits.IsSpent);
        Assert.Equal([A], stone.ForViewer(state, Blue).Visits.Heroes);
        var shared = corpse.ForViewer(state, Red);
        Assert.True(shared.Visits.IsSpent);
        Assert.Empty(shared.Visits.Heroes);
        Assert.False(shared.CanCollect(B, state.Date));
    }

    [Fact]
    public void SiteHistoriesOnlyIncludeTheViewerAndLeaveTheHostsCollectionsIntact()
    {
        var state = Create("..........", "..........", "..........", "..........", "A........B");
        var puzzle = Add<Obelisk>(state, BuiltInMapObjects.Obelisk, 0, 0);
        puzzle.WithName("The Needle");
        var shop = Add<Cartographer>(state, BuiltInMapObjects.SurfaceCartographer, 5, 0);
        puzzle.Visit(Red);
        puzzle.Visit(Blue);
        shop.Sell(Red);
        shop.Sell(Blue);
        Start(state);
        foreach (var viewer in new[] { Blue, Red })
        {
            var codec = new StateCodec(state);
            var pieces = new PlayerViewFeed(state, viewer).First().Changes.Where(c => c.Kind == "object")
                .ToDictionary(c => c.Id, c => codec.Read<MapObject>(c.Value));
            var seen = Assert.IsType<Obelisk>(pieces[puzzle.Id.Value]);
            Assert.Equal("The Needle", seen.GivenName);
            Assert.Equal([viewer], seen.VisitedBy);
            Assert.Equal([viewer], Assert.IsType<Cartographer>(pieces[shop.Id.Value]).Buyers);
        }

        Assert.Equal([Blue, Red], puzzle.VisitedBy);
        Assert.Equal(2, shop.Buyers.Count);
    }

    [Fact]
    public void BattleOnlyEventsDoNotInvalidateAnUninvolvedView()
    {
        var state = TestWorld.Create("A..B");
        TestWorld.Start(state);
        var feed = new PlayerViewFeed(state, TestWorld.Blue);
        feed.First();
        feed.Capture(new BattleUnitLeftKeep(1), [TestWorld.Red]);
        Assert.Null(feed.Next());
        Assert.Equal(1, feed.PartialUpdates);
    }

    [Theory]
    [InlineData("ffa-4", 4, FogMode.PermanentReveal, 31UL)]
    [InlineData("ffa-4", 4, FogMode.ShroudWithRefog, 7UL)]
    [InlineData("duel", 2, FogMode.PermanentReveal, 5UL)]
    public void AComputerGame_EachUpdate_IsWhatLookingAtEveryPieceSends(string template, int count, FogMode fog, ulong seed)
    {
        var players = Enumerable.Range(0, count).Select(i => new PlayerSetup(i, $"P{i}", false, "haven")).ToList();
        var (state, _) = MapGenerator.Build(BuiltInTemplates.Find(template)!, 72, seed, players, new GameOptions(fog));
        var session = new GameSession(state);
        session.Start();
        var feeds = state.Players.Select(p => (Partial: new PlayerViewFeed(state, p.Id), Whole: new PlayerViewFeed(state, p.Id) { LooksAtEverything = true }))
            .ToList();
        foreach (var (partial, whole) in feeds)
        {
            Assert.Equal(Wire(whole.First()), Wire(partial.First()));
        }

        // The sides of the battle each turn fights, as the host keeps them.
        var sides = new Dictionary<int, HashSet<PlayerId>>();
        var updates = 0;
        session.Events.Subscribe<IEvent>(e =>
        {
            var turn = state.SlotPlayer?.Value ?? -1;
            if (state.Battle is { } battle)
            {
                sides[turn] = [.. new[] { battle.Attacker.Owner, battle.Defender.Owner }.OfType<PlayerId>()];
            }

            foreach (var (partial, whole) in feeds)
            {
                partial.Capture(e, sides.GetValueOrDefault(turn) ?? []);
                whole.Capture(e, sides.GetValueOrDefault(turn) ?? []);
            }

            // The host sends the updates between commands.
            if (e is CommandExecuted executed)
            {
                foreach (var (partial, whole) in feeds)
                {
                    var expected = Wire(whole.Next());
                    var sent = Wire(partial.Next());
                    Assert.True(expected == sent, $"Day {state.Date.AbsoluteDay}, after {executed.Command}: player {partial.Viewer.Value} was sent\n{sent}\ninstead of\n{expected}");
                    updates++;
                }
            }
        });

        new AdventureAi(session).PlayTurns(limit: count * 10);

        Assert.True(state.Date.AbsoluteDay >= 8, $"The game ended on day {state.Date.AbsoluteDay}.");
        Assert.True(feeds.Sum(f => f.Partial.PartialUpdates) > updates / 2, $"Only {feeds.Sum(f => f.Partial.PartialUpdates)} of {updates} updates were partial.");
    }

    private static string? Wire(ViewUpdate? update) => update is null ? null : System.Text.Encoding.UTF8.GetString(NetSerializer.Serialize(update));
}
