using EternalWars.Core.Domain.Artifacts;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Decisions;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Events;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Domain;

/// <summary>
/// The windows a hero's visit opens over the adventure map (ADR-754): what gets a card and what only a line on the status bar, that a card and a
/// question open once the hero has walked there, and that the map waits until the card is read.
/// </summary>
public class MapWindowTests
{
    // The walk's clock ----------------------------------------------------------------------------------------

    [Fact]
    public void WhatAVisitOpens_WaitsForTheStepsBookedBeforeIt_NotForLaterOnes()
    {
        var walks = new WalkPlayback();
        var opened = new List<string>();
        walks.Book(0, 1, computer: false);
        walks.After(() => opened.Add("mine"));
        walks.Book(0, 1, computer: false); // another person's hero walks on, on a simultaneous day
        walks.After(() => opened.Add("theirs"));

        walks.Advance(0.5);
        Assert.Empty(opened);
        walks.Advance(0.5);
        Assert.Equal(["mine"], opened);
        walks.Advance(1);
        Assert.Equal(["mine", "theirs"], opened);
    }

    [Fact]
    public void WithNoStepLeftToPlay_AVisitOpensAtOnce()
    {
        var walks = new WalkPlayback();
        var opened = 0;

        walks.After(() => opened++); // nothing booked: instant speed, or a hero already there
        walks.Book(0, 1, computer: false);
        walks.Advance(1);
        walks.After(() => opened++);

        Assert.Equal(2, opened);
    }

    [Fact]
    public void StepsPlayOneAfterAnother_AndTheComputersEndIsKeptApart()
    {
        var walks = new WalkPlayback();

        Assert.Equal(0, walks.Book(0, 2, computer: true));
        Assert.Equal(2, walks.Book(1, 1, computer: false)); // behind the computer's, though asked for earlier
        Assert.Equal((2d, 3d, 2d), (walks.LastStepStart, walks.End, walks.ComputerEnd));
        Assert.Equal(5, walks.Book(5, 1, computer: false));
    }

    // The question --------------------------------------------------------------------------------------------

    [Fact]
    public void AQuestion_ShowsOnceTheHeroHasWalkedToIt()
    {
        var state = Create("A...", "...B");
        var chest = Add<TreasureChest>(state, BuiltInMapObjects.TreasureChest, 3, 0);
        chest.FixedValues = new(1000, 500);
        var session = Start(state);
        var screen = new Screen(session);

        session.MoveTo(A, chest.VisitPosition);

        Assert.IsType<TreasureChestDecision>(state.PendingDecision); // the rules ask at once
        Assert.False(screen.QuestionShows());
        Assert.True(screen.Question.IsAhead);
        screen.Walks.Advance(1.5); // the second stride ends beside the chest
        Assert.False(screen.QuestionShows());
        screen.Walks.Advance(0.5);
        Assert.True(screen.QuestionShows());
        Assert.False(screen.Question.IsAhead);
        Assert.Equal(1, screen.Asked); // told once that it may show
    }

    [Fact]
    public void AQuestionAnsweredOnTheWay_NeverShows()
    {
        PendingDecision? pending = new TreasureChestDecision(A, new(1), 1000, 500);
        var walks = new WalkPlayback();
        walks.Book(0, 1, computer: false);
        var question = new ArrivingQuestion(() => pending, walks.After);
        var asked = 0;

        Assert.False(question.Reached(() => asked++));
        pending = null; // the turn timer ran out, or a defeat took the hero
        Assert.False(question.IsAhead);
        Assert.True(question.Reached(() => asked++));
        walks.Advance(1);

        Assert.Equal(0, asked);
    }

    [Fact]
    public void AQuestionThatFollowsAnother_WaitsForItsOwnWalkOnly()
    {
        PendingDecision? pending = new TreasureChestDecision(A, new(1), 1000, 500);
        var walks = new WalkPlayback();
        var question = new ArrivingQuestion(() => pending, walks.After);
        Assert.True(question.Reached(() => { })); // the hero stands there: at once
        walks.Book(0, 1, computer: false); // somebody else walks

        Assert.True(question.Reached(() => { })); // the open question stays open
        pending = new TreasureChestDecision(A, new(2), 1000, 500);
        Assert.False(question.Reached(() => { }));
        walks.Advance(1);
        Assert.True(question.Reached(() => { }));
    }

    [Fact]
    public void WhereNoWalkIsShown_AQuestionShowsAtOnce()
    {
        var question = new ArrivingQuestion(() => new TreasureChestDecision(A, new(1), 1000, 500));

        Assert.True(question.Reached(() => Assert.Fail("nothing to wait for")));
    }

    [Fact]
    public void AStepBookedAside_PlaysAtTheSameTime_AndOnlyItsOwnChangeWaitsForIt()
    {
        var walks = new WalkPlayback();
        walks.Book(0, 4, computer: false);
        var done = new List<string>();
        walks.After(() => done.Add("window"));

        Assert.Equal(1, walks.Book(1, 1, computer: false, aside: true));
        walks.AfterLastStep(() => done.Add("another person's pile"));
        Assert.Equal(4, walks.End);

        walks.Advance(1);
        Assert.Empty(done);
        walks.Advance(1);
        Assert.Equal(["another person's pile"], done);
        walks.Advance(2);
        Assert.Equal(["another person's pile", "window"], done);
    }

    // The cards -----------------------------------------------------------------------------------------------

    [Fact]
    public void AnArtifact_OpensItsCardOnArrival_AndTheMapWaitsFromTheMoveUntilItIsRead()
    {
        var state = Create("A...", "...B");
        var pickup = Add<ArtifactPickup>(state, BuiltInMapObjects.ArtifactId(ArtifactTier.Minor), 2, 0);
        pickup.Artifact = "rusted-blade";
        var session = Start(state);
        var screen = new Screen(session);

        session.MoveTo(A, pickup.VisitPosition);

        Assert.True(screen.Cards.HoldsMap(Blue)); // still walking: no second move can be booked behind it
        Assert.Null(screen.Cards.Open(Blue));
        Assert.Equal(new MapPosition(1, 0), state.GetHero(A).Position);
        screen.Walks.Advance(0.5);
        Assert.Null(screen.Cards.Open(Blue));
        screen.Walks.Advance(0.5);
        var card = Assert.IsType<string>(screen.Cards.Open(Blue));
        Assert.Equal(state.Artifacts.Get("rusted-blade").Name, card);
        Assert.True(screen.Cards.HoldsMap(Blue));
        Assert.False(screen.Cards.HoldsMap(Red));

        Assert.True(screen.Cards.Read(Blue, card));
        Assert.Null(screen.Cards.Open(Blue));
        Assert.False(screen.Cards.HoldsMap(Blue));
    }

    [Fact]
    public void AResourcePile_OpensNoCard_AndIsToldOnArrival()
    {
        var state = Create("A...", "...B");
        var pile = Add<ResourcePile>(state, BuiltInMapObjects.PileId(ResourceType.Gold), 2, 0);
        pile.Amount = 500;
        var session = Start(state);
        var screen = new Screen(session);

        session.MoveTo(A, pile.VisitPosition);

        Assert.False(screen.Cards.HasUnread(Blue));
        Assert.False(screen.Cards.HoldsMap(Blue)); // the hero may walk on at once
        Assert.Empty(screen.Lines);
        screen.Walks.Advance(1);
        Assert.Equal([$"{state.GetHero(A).Name} collects 500 gold."], screen.Lines);
    }

    [Fact]
    public void SeveralCards_ShowOneAtATime_AndADoublePressDropsNone()
    {
        var walks = new WalkPlayback();
        var cards = new NoticeQueue<string>(walks.After);
        cards.Add(Blue, "a new week", () => { });
        cards.Add(Blue, "a quest lost", () => { });

        Assert.Equal("a new week", cards.Open(Blue));
        Assert.True(cards.Read(Blue, "a new week"));
        Assert.False(cards.Read(Blue, "a new week")); // the second press of a double click
        Assert.Equal("a quest lost", cards.Open(Blue));
        Assert.True(cards.HoldsMap(Blue));
    }

    [Fact]
    public void AQuestion_ComesBeforeTheCards_AndHoldsTheMapItself()
    {
        var cards = new NoticeQueue<string>(new WalkPlayback().After);
        cards.Add(Blue, "+1 Attack", () => { });

        cards.Covered = true;
        Assert.Null(cards.Open(Blue));
        Assert.False(cards.HoldsMap(Blue)); // End turn's question can still be answered
        Assert.True(cards.HasUnread(Blue));
        Assert.False(cards.Read(Blue, "+1 Attack"));

        cards.Covered = false;
        Assert.Equal("+1 Attack", cards.Open(Blue));
    }

    [Fact]
    public void AnotherPlayersCard_WaitsForTheirTurn_AndForTheComputersHeroesToStop()
    {
        var walks = new WalkPlayback();
        var cards = new NoticeQueue<string>(walks.After);
        cards.Add(Red, "Yellow is defeated", () => { });
        Assert.False(cards.HoldsMap(Blue));

        walks.Book(0, 1, computer: true);
        var opened = 0;
        cards.AwaitWalk(() => opened++); // Red's turn starts
        Assert.Null(cards.Open(Red));
        Assert.True(cards.HoldsMap(Red));
        walks.Advance(1);

        Assert.Equal(1, opened);
        Assert.Equal("Yellow is defeated", cards.Open(Red));
    }

    [Fact]
    public void AnOpenCard_CanBeRead_WhileAnotherPersonsHeroWalks()
    {
        var walks = new WalkPlayback();
        var cards = new NoticeQueue<string>(walks.After);
        cards.Add(Blue, "Crown", () => { });
        walks.Book(0, 1, computer: false); // Red walks to the quest that Blue had too
        cards.Add(Blue, "a quest lost", () => { });

        Assert.Equal("Crown", cards.Open(Blue));
        Assert.True(cards.Read(Blue, "Crown"));
        Assert.Null(cards.Open(Blue)); // Red has not arrived
        Assert.True(cards.HoldsMap(Blue));
        walks.Advance(1);
        Assert.Equal("a quest lost", cards.Open(Blue));
    }

    // What gets a card, and what a line ------------------------------------------------------------------------

    [Fact]
    public void ResourcesAnEmptiedSiteAndAFlag_AreALine()
    {
        var state = Create("A.........", "..........", "..........", ".........B");
        var hero = state.GetHero(A).Name;
        var wheel = Add<ResourceProvider>(state, BuiltInMapObjects.WaterWheel, 3, 0);
        var mine = Add<Mine>(state, BuiltInMapObjects.MineId(ResourceType.Ore), 6, 0);
        var gone = new MapObjectId(900); // a pile and a campfire have left the map

        string? Line(IEvent e) => NoticeText.StatusLine(state, e);
        Assert.Equal($"{hero} collects 5 ore.", Line(new ResourcePileCollected(A, gone, ResourceType.Ore, 5)));
        Assert.Equal($"{hero} collects 400 gold and 5 crystal.", Line(new LootFound(A, gone, new ResourceSet(Gold: 400, Crystal: 5), null)));
        Assert.Equal($"{hero} leaves with nothing.", Line(new LootFound(A, gone, ResourceSet.Empty, null)));
        Assert.Equal($"{hero} collects 500 gold at the {wheel.Definition.Name.ToLowerInvariant()}.", Line(new ResourcesFound(A, wheel.Id, new ResourceSet(Gold: 500))));
        Assert.Equal($"Nothing more to find at the {wheel.Definition.Name.ToLowerInvariant()} for now.", Line(new MapObjectFoundEmpty(A, wheel.Id)));
        Assert.Equal($"{mine.Definition.Name} now belongs to Blue.", Line(new ObjectOwnerChanged(mine.Id, mine.Kind, null, Blue)));
    }

    [Fact]
    public void AnArtifactAMessageAndWhatChangesTheHero_AreNotALine()
    {
        var state = Create("A.........", "..........", "..........", ".........B");
        var wheel = Add<ResourceProvider>(state, BuiltInMapObjects.WaterWheel, 3, 0);
        IEvent[] cards =
        [
            new ArtifactGained(A, "rusted-blade", ArtifactSource.Pickup),
            new LootFound(A, wheel.Id, new ResourceSet(Gold: 1000), "rusted-blade"),
            new SignRead(A, wheel.Id, "Beware"),
            new MapObjectRefused(A, wheel.Id, KeyedLine.Written("Not enough resources to pay.")),
            new HeroPrimaryStatRaised(A, PrimaryStat.Attack, 1, 2),
            new CreatureBankPlundered(wheel.Id, A, new ResourceSet(Gold: 1000), null),
        ];

        Assert.All(cards, e => Assert.Null(NoticeText.StatusLine(state, e)));
        // A provider's flag is told with what it gives; an object lost to nobody has nobody to tell.
        Assert.Null(NoticeText.StatusLine(state, new ObjectOwnerChanged(wheel.Id, wheel.Kind, null, Blue)));
        // A LAN client hears of heroes its player does not know (ADR-193).
        Assert.Null(NoticeText.StatusLine(state, new ResourcePileCollected(new HeroId(99), wheel.Id, ResourceType.Ore, 5)));
    }

    [Fact]
    public void ALookoutsView_IsOneLine_HoweverManyEyesShowIt_AndComesWithTheHero()
    {
        var state = Create("A.........", "..........", "..........", ".........B");
        var window = Add<MagiWindow>(state, BuiltInMapObjects.ColouredId(BuiltInMapObjects.MagiWindow, ObjectColour.Blue), 3, 0);
        Add<MagiEye>(state, BuiltInMapObjects.ColouredId(BuiltInMapObjects.MagiEye, ObjectColour.Blue), 9, 0);
        Add<MagiEye>(state, BuiltInMapObjects.ColouredId(BuiltInMapObjects.MagiEye, ObjectColour.Blue), 0, 3);
        var session = Start(state);
        var seen = 0;
        session.Events.Subscribe<SurroundingsRevealed>(_ => seen++);
        var bar = new Bar(session);

        session.MoveTo(A, window.VisitPosition);
        Assert.Equal(2, seen);

        bar.EndFrame();
        Assert.Empty(bar.Told);
        bar.Walks.Advance(10);
        bar.EndFrame();
        Assert.Equal([(Blue, $"{window.Definition.Name} reveals the surrounding area.")], bar.Told);
    }

    [Theory]
    [InlineData(0, "surface")]
    [InlineData(1, "underground")]
    public void ABoughtMap_NamesTheLevelItShows(int level, string shown)
    {
        var state = Create("A........B", "..........", "..........", "..........");
        var seller = Add<Cartographer>(state, level == 0 ? BuiltInMapObjects.SurfaceCartographer : BuiltInMapObjects.UndergroundCartographer, 3, 1);

        Assert.Equal($"{seller.Definition.Name} reveals the {shown}.",
            NoticeText.StatusLine(state, new SurroundingsRevealed(A, seller.Id, Blue, new MapPosition(5, 0, level), 11)));
    }

    [Fact]
    public void ATownsGift_IsALine_InTheWordsOfTheMomentItIsTold()
    {
        var state = Create(".......B", "........", "........", "........", "........", "........", "........", "...A....");
        var town = AddTown(state, TownIds.Dungeon, 0, 0, Blue);
        town.SetLevel(UniqueBuildings.ManaSpring, 1);
        var hero = state.GetHero(A);
        hero.Knowledge = 4;
        var session = Start(state);
        var bar = new Bar(session);
        var before = hero.Mana;

        session.Step(A, Direction.North);
        bar.Walks.Advance(1);
        bar.EndFrame();

        Assert.True(hero.Mana > before); // given after the visit was announced
        var building = TownRules.Buildings(state, town).Get(UniqueBuildings.ManaSpring, 1).Name;
        Assert.Equal([(Blue, $"{hero.Name} visits the {building}: mana {hero.Mana}/{hero.MaxMana}.")], bar.Told);
    }

    [Fact]
    public void LinesOfTheSameMoment_AreToldAsOne_ToEachPlayerTheirOwn()
    {
        var state = Create("A.C.......", "..........", "..........", ".........B");
        var bar = new Bar(new GameSession(state));
        var gone = new MapObjectId(900);
        var (first, second) = (state.GetHero(A).Name, state.GetHero(B).Name);

        Assert.True(bar.Lines.Tell(Blue, new ResourcePileCollected(A, gone, ResourceType.Ore, 5)));
        Assert.True(bar.Lines.Tell(Red, new ResourcePileCollected(B, gone, ResourceType.Ore, 7)));
        Assert.True(bar.Lines.Tell(Blue, new ResourcePileCollected(A, gone, ResourceType.Gold, 300)));
        Assert.True(bar.Lines.Tell(null, new ResourcePileCollected(A, gone, ResourceType.Sulfur, 2))); // a line, but nobody here to tell
        Assert.False(bar.Lines.Tell(Blue, new SignRead(A, gone, "Beware")));
        Assert.Empty(bar.Told);
        bar.EndFrame();

        Assert.Equal([(Blue, $"{first} collects 5 ore. {first} collects 300 gold."), (Red, $"{second} collects 7 ore.")], bar.Told);
    }

    [Fact]
    public void ALine_KeepsItsFirstWords_WhenItsPlaceIsGoneBeforeItIsTold()
    {
        var state = Create("A.........", "..........", "..........", ".........B");
        var window = Add<MagiWindow>(state, BuiltInMapObjects.ColouredId(BuiltInMapObjects.MagiWindow, ObjectColour.Blue), 3, 0);
        var bar = new Bar(new GameSession(state));

        Assert.True(bar.Lines.Tell(Blue, new SurroundingsRevealed(A, window.Id, Blue, new MapPosition(3, 0), 5)));
        state.RemoveObject(window);
        bar.EndFrame();

        Assert.Equal([(Blue, $"{window.Definition.Name} reveals the surrounding area.")], bar.Told);
    }

    /// <summary>The status bar's lines: every step of a walk takes a second, and a test ends the frames.</summary>
    private sealed class Bar
    {
        private readonly List<Action> _atFrameEnd = [];

        public Bar(GameSession session)
        {
            Lines = new StatusLines(session.State, Walks.After, _atFrameEnd.Add, (player, line) => Told.Add((player, line)));
            session.Events.Subscribe<HeroMoved>(_ => Walks.Book(Walks.Now, 1, computer: false));
            session.Events.Subscribe<SurroundingsRevealed>(e => Lines.Tell(e.Owner, e));
            session.Events.Subscribe<UniqueBuildingVisited>(e => Lines.Tell(Blue, e));
        }

        public WalkPlayback Walks { get; } = new();

        public StatusLines Lines { get; }

        public List<(PlayerId Player, string Line)> Told { get; } = [];

        public void EndFrame()
        {
            var actions = _atFrameEnd.ToList();
            _atFrameEnd.Clear();
            actions.ForEach(a => a());
        }
    }

    /// <summary>The HUD's wiring without its pictures: every step of a walk takes a second, an artifact brings a card, resources a line.</summary>
    private sealed class Screen
    {
        public Screen(GameSession session)
        {
            Cards = new NoticeQueue<string>(Walks.After);
            Question = new ArrivingQuestion(() => session.State.PendingDecision, Walks.After);
            session.Events.Subscribe<HeroMoved>(_ => Walks.Book(Walks.Now, 1, computer: false));
            session.Events.Subscribe<ArtifactGained>(e => Cards.Add(Blue, session.State.Artifacts.Get(e.Artifact).Name, () => { }));
            session.Events.Subscribe<ResourcePileCollected>(e =>
            {
                var line = NoticeText.StatusLine(session.State, e)!;
                Walks.After(() => Lines.Add(line));
            });
        }

        public WalkPlayback Walks { get; } = new();

        public NoticeQueue<string> Cards { get; }

        public ArrivingQuestion Question { get; }

        public List<string> Lines { get; } = [];

        public int Asked { get; private set; }

        public bool QuestionShows() => Question.Reached(() => Asked++);
    }
}
