using EternalWars.Core.Data.Maps;
using EternalWars.Core.Data.Records;
using EternalWars.Core.Data.Templates;
using EternalWars.Core.Domain.AI;
using EternalWars.Core.Domain.Artifacts;
using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Cursors;
using EternalWars.Core.Domain.Decisions;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Info;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Magic;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.MapEvents;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Scenarios;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Events;
using EternalWars.Core.Generation;
using EternalWars.Core.Network;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Domain;

/// <summary>The tests that set <see cref="Texts.Language"/> or <see cref="Texts.Catalog"/>, which every other test reads: they run alone, after the others.</summary>
[CollectionDefinition(nameof(ShownLanguage), DisableParallelization = true)]
public sealed class ShownLanguage;

/// <summary>The language chosen changes what the screens say and nothing the rules do (ADR-496).</summary>
[Collection(nameof(ShownLanguage))]
public sealed class ShownLanguageTests : IDisposable
{
    public void Dispose() => (Texts.Language, Texts.Catalog) = (TextCatalog.English, TextCatalog.BuiltIn);

    /// <summary>
    /// The computer plays both sides of the same game in English, in a language with other words for the content (ADR-773) and in the
    /// pseudo-language: the whole state is the same after every turn, so a replay, a save and a LAN client agree whatever language each computer shows.
    /// </summary>
    [Fact]
    public void AGame_IsTheSame_InEveryLanguage()
    {
        var english = Play(TextCatalog.English);
        var pseudo = Play(TextCatalog.Pseudo);

        Assert.Equal(english, pseudo);
        Assert.Equal(english, Play("ru"));
        Assert.DoesNotContain(pseudo, state => state.Contains('⟦', StringComparison.Ordinal));

        static List<string> Play(string language)
        {
            Texts.Language = language;
            var session = new GameSession(DemoScenario.Create(width: 36, height: 28));
            session.Start();
            var ai = new AdventureAi(session, controlHumanSlots: true);
            var states = new List<string>();
            for (var turn = 0; turn < 12 && ai.PlayTurns(limit: 1) > 0; turn++)
            {
                states.Add(GameStateDigest.Describe(session.State));
            }

            Assert.True(states.Count > 6, $"only {states.Count} turns were played");
            return states;
        }
    }

    /// <summary>
    /// The teams a generated map is made fair between are told apart by their numbers, not by the words that name them: a table that calls
    /// every team the same changes what a problem says and not one tile.
    /// </summary>
    [Fact]
    public void AGeneratedMap_IsTheSame_WhateverTheTablesCallItsTeams()
    {
        var plain = Made();
        Texts.Catalog = TextCatalog.BuiltIn.With([TextTable.Parse("key,other\ngen.team,the team\n", TextCatalog.English)]);
        Assert.Equal("the team", Texts.Line("gen.team", ("team", 1)));

        Assert.Equal(plain, Made());

        (Texts.Catalog, Texts.Language) = (TextCatalog.BuiltIn, "de"); // nor are its name, its quests and its signs: they are English in the file (ADR-773)
        Assert.Equal(plain, Made());

        static string Made()
        {
            var (state, _) = MapGenerator.Build(BuiltInTemplates.Find("2v2")!, 96, 10, // a seed whose map either use of a team's name would change
                [.. Enumerable.Range(0, 4).Select(i => new PlayerSetup(i, $"P{i}", false, TownIds.Haven, Team: i / 2))]);
            return MapSerializer.Serialize(MapConverter.ToDocument(state));
        }
    }

    /// <summary>Lines kept in tables and made once would stay in the language the game started in.</summary>
    [Fact]
    public void TheTablesOfNames_FollowTheLanguage()
    {
        Assert.Equal("Spell book", AdventureHotkeys.Of(AdventureAction.SpellBook).Name);
        Assert.Equal("World map", SpellCategories.Title(SpellCategory.WorldMap));

        Texts.Language = TextCatalog.Pseudo;

        Assert.All(
            [
                AdventureHotkeys.Of(AdventureAction.SpellBook).Name, BattleHotkeys.Of(BattleHotkeyAction.Wait).Name, SpellCategories.Title(SpellCategory.WorldMap),
                HeroStatSources.Base, InfoPart.NameOf(InfoStat.Luck), TerrainType.ForestFloor.Name(), Formations.Describe(ArmyFormation.Tight),
                MoveOutcomeText.Describe(MoveResult.Blocked), Texts.Date(GameDate.First),
            ],
            shown => Assert.StartsWith("⟦", shown, StringComparison.Ordinal));
    }

    /// <summary>A battle's log keeps who fights: a side without a hero is named in the language chosen when it is told, not when the battle began.</summary>
    [Fact]
    public void ABattlesSides_ReadInTheLanguageChosen_WhileItLasts()
    {
        var state = Create("A..", "...");
        state.AddObject(new MonsterGuard(state.NextObjectId(), MapObjectCatalog.Default.Get(BuiltInMapObjects.Monster), new MapPosition(2, 0), BuiltInCreatures.Wolf, 5));
        var session = Start(state);
        BattleStarted? started = null;
        session.Events.Subscribe<BattleStarted>(e => started = e);
        session.MoveTo(A, new MapPosition(2, 0));
        var narrator = new BattleNarrator(() => state);
        narrator.Line(started!);
        Assert.Equal("Neutral Timber Wolf", narrator.SideName(BattleSide.Defender));

        Texts.Language = TextCatalog.Pseudo;

        var shown = narrator.SideName(BattleSide.Defender);
        Assert.StartsWith("⟦", shown, StringComparison.Ordinal);
        Assert.Contains(TextCatalog.Pseudolocalise("Timber Wolf"), shown, StringComparison.Ordinal);
    }

    /// <summary>
    /// The content stays in English, and a screen shows its names in the language chosen (ADR-773): alone, as an argument of a line, inside a
    /// sentence, joined with more, and where the game filled something in. A word its author wrote stays as it is.
    /// </summary>
    [Fact]
    public void TheContentsNames_ReadInTheLanguageChosen()
    {
        Texts.Catalog = TextCatalog.BuiltIn.With(
            [TextTable.Parse("key,other\ncommon.as-written,{text}\nnotice.nothing,{hero}: nichts\n", "de")],
            [ContentTexts.Parse("english,text\nGriffin,Greif\nBless,Segen\nNaga bank,Nagabank\nOrrin,Orrin der Zweite\nScroll of {spell},Schriftrolle: {spell}\n", "de")]);
        var scroll = KeyedLine.Written("Scroll of Bless");
        var bank = KeyedLine.NameInSentence("Naga bank");
        Assert.Equal(("Griffin", "naga bank", "Scroll of Bless"), (Texts.Shown("Griffin"), bank.Text, scroll.Text));

        Texts.Language = "de";

        Assert.Equal("Greif", Texts.Shown("Griffin"));
        Assert.Equal("Orrin der Zweite: nichts", Texts.Line("notice.nothing", ("hero", "Orrin")));
        Assert.Equal("Bob: nichts", Texts.Line("notice.nothing", ("hero", "Bob")));
        Assert.Equal("Schriftrolle: Segen", scroll.Text);
        Assert.Equal("Nagabank", bank.Text); // a German noun keeps its capital
        Assert.Equal("naga bank", bank.Canonical); // what the digest keeps
        Assert.Equal("Nagabank", EnumNames.InSentence("Naga bank"));

        Texts.Language = "fr";

        Assert.NotEqual("Griffin", Texts.Shown("Griffin"));
        Assert.Equal(Texts.Shown("Griffin").ToLowerInvariant(), EnumNames.InSentence("Griffin"));
    }

    /// <summary>The result window names the map and the players in the language chosen (ADR-773).</summary>
    [Fact]
    public void AResult_NamesItsMapAndPlayers_InTheLanguageChosen()
    {
        var state = DemoScenario.Create();
        var outcome = new GameOutcome([Red], KeyedLine.Written("Red wins."), new GameDate(3));
        Texts.Language = "de";

        var result = ResultSummary.Of(state, outcome);

        Assert.NotEqual(state.Map.Name, Texts.Shown(state.Map.Name));
        Assert.StartsWith(Texts.Shown(state.Map.Name), result.Detail, StringComparison.Ordinal);
        Assert.Equal("Rot", result.Players);
    }

    /// <summary>Names joined into one text are each in the language chosen (ADR-773): what a dismissed hero loses, and who can still move.</summary>
    [Fact]
    public void AListOfNames_ReadsInTheLanguageChosen()
    {
        var state = DemoScenario.Create();
        var hero = state.HeroesOf(Blue).First();
        hero.SetWarMachines([WarMachineSlot.Tent]);
        hero.Artifacts.ReplaceWith(["centaurs-ax", "ring-of-conjuring"], ["iron-band"], state.Artifacts);
        string[] english = ["Healing Tent", "Centaur's Axe", "Ring of Conjuring", "Iron Band"];

        foreach (var language in TextCatalog.BuiltIn.Languages.Where(l => l is not (TextCatalog.English or TextCatalog.Pseudo)))
        {
            Texts.Language = language;
            var losses = string.Join('\n', HeroDismissal.Question(state, hero).Losses);
            Assert.All(english, name => Assert.DoesNotContain(name, losses, StringComparison.Ordinal));
            Assert.All(english, name => Assert.Contains(Texts.Shown(name), losses, StringComparison.Ordinal));
        }

        Assert.Equal("ru", Texts.Language);
        Assert.Contains("Синий, Красный", KeyedLine.Of("common.listed", ("first", "Blue"), ("second", KeyedLine.Written("Red"))).Text, StringComparison.Ordinal);
    }

    /// <summary>A rumour is chosen by the game's seed, so it is the same rumour in every language, its treasure and its place in that language's words.</summary>
    [Fact]
    public void ARumour_IsTheSame_InTheWordsOfTheLanguage()
    {
        var state = DemoScenario.Create();
        var english = Enumerable.Range(0, 8).Select(player => Rumours.OfWeek(state, new PlayerId(player))).OfType<string>().ToList();
        Assert.NotEmpty(english);

        Texts.Language = "de";

        Assert.Equal(english, Enumerable.Range(0, 8).Select(player => Rumours.OfWeek(state, new PlayerId(player))).OfType<string>());
        Assert.All(english, rumour => Assert.NotEqual(rumour, Texts.Shown(rumour)));
    }

    /// <summary>A German reader takes "1,500" for one and a half; French parts its thousands with a space that the game's faces have.</summary>
    [Theory]
    [InlineData("en", "12,500")]
    [InlineData("de", "12.500")]
    [InlineData("it", "12.500")]
    [InlineData("es", "12.500")]
    [InlineData("fr", "12\u00A0500")]
    [InlineData("ru", "12\u00A0500")]
    [InlineData(TextCatalog.Pseudo, "12,500")]
    public void ALargeNumber_IsWrittenAsTheLanguageWritesIt(string language, string shown)
    {
        Texts.Language = language;

        Assert.Equal(shown, Texts.Number(12_500));
    }

    [Theory]
    [InlineData("en", "1.5", "2")]
    [InlineData("de", "1,5", "2")]
    [InlineData("ru", "1,5", "2")]
    public void AFraction_IsWrittenAsTheLanguageWritesIt(string language, string half, string whole)
    {
        Texts.Language = language;

        Assert.Equal([half, whole], [Texts.Number(1.5, "0.#"), Texts.Number(2.0, "0.#")]);
    }

    /// <summary>What a player finds by name is found by the name the screen shows, and a list read by name is in that name's order.</summary>
    [Fact]
    public void WhatIsSearchedAndSortedByName_GoesByTheNameShown()
    {
        Texts.Language = "ru";
        var state = DemoScenario.Create();
        var mine = state.Objects.First(o => o.Name is null && o.Definition.Kind == MapObjectKind.Mine);
        var shown = Texts.Shown(mine.Definition.Name);

        Assert.NotEqual(mine.Definition.Name, shown);
        Assert.Contains(MapGoTo.Find(state, shown, level: 0, kinds: true), link => link.Object == mine.Id);

        var entries = new BrowserCatalog(MapObjectCatalog.Default, CreatureCatalog.Default, ArtifactCatalog.Default).Entries;
        Assert.All(entries.Zip(entries.Skip(1)).Where(pair => Place(pair.First) == Place(pair.Second)), pair => Assert.True(
            Texts.Order.Compare(Texts.Shown(pair.First.Name), Texts.Shown(pair.Second.Name)) <= 0, $"{pair.First.Name} stands before {pair.Second.Name}"));

        var artifacts = ArtifactCatalog.Default.All.Where(a => a.Slot == ArtifactSlot.Ring).ToList();
        var order = ArtifactOrder.Of(ArtifactCatalog.Default, [.. artifacts.Select(a => a.Id)], BackpackSort.Slot).Select(i => artifacts[i]).ToList();
        Assert.Equal(order.OrderBy(a => ArtifactRarities.Rank(ArtifactRarities.Of(a))).ThenBy(a => Texts.Shown(a.Name), Texts.Order), order);

        static (BrowserCategory, int, string, int) Place(BrowserEntry entry) => (entry.Category, entry.GroupOrder, entry.Group, entry.Order);
    }

    [Fact]
    public void ARefusedMove_NamesTheReason_InTheLanguagesLine()
    {
        Texts.Language = TextCatalog.Pseudo;

        var shown = MoveOutcomeText.Of(CommandResult.Rejected(KeyedLine.Of("refusal.not-enough-gold")));

        Assert.StartsWith("⟦", shown, StringComparison.Ordinal);
        Assert.Contains(Texts.Line("refusal.not-enough-gold"), shown, StringComparison.Ordinal);
        Assert.DoesNotContain("Not enough gold", shown, StringComparison.Ordinal);
    }

    /// <summary>A rule names its reason and never reads the language (ADR-756): the same refusal reads in whatever language is chosen when it is shown.</summary>
    [Fact]
    public void ARefusal_ReadsInTheLanguageOfWhoeverShowsIt()
    {
        var refused = new GameSession(DemoScenario.Create()).Execute(new EndTurnCommand(new PlayerId(0)));
        Assert.False(refused.IsAccepted);
        var english = refused.Error!;
        Assert.DoesNotContain("⟦", english, StringComparison.Ordinal);

        Texts.Language = TextCatalog.Pseudo;

        Assert.StartsWith("⟦", refused.Error!, StringComparison.Ordinal);
        Assert.Equal(TextCatalog.Pseudolocalise(english).Length, refused.Error!.Length); // the same sentence, and no word of it left out
    }

    /// <summary>
    /// A save that waits at an event's message has the same digest whatever language is chosen, while the card names the rewards in that language
    /// (ADR-756). The map author's words stay as written.
    /// </summary>
    [Fact]
    public void AMessagesRewards_FollowTheLanguage_AndTheStatesDigestDoesNot()
    {
        var state = TestWorld.Create("A..", "..B");
        state.Setup.SetMapEvents(new MapEventSet
        {
            Events =
            [
                new MapEventDefinition("gift", MapEventKind.Hero,
                    [new MessageAction("A gift.") { Rewards = [new PrimaryStatAction(PrimaryStat.SpellPower, new NumberExpr(1))] }]),
            ],
            Cells = [new EventCell(1, 0, 0, "gift")],
        });
        var session = TestWorld.Start(state);
        session.Step(TestWorld.A, Direction.East);
        var message = Assert.IsType<MapEventDecision>(session.State.PendingDecision);
        var digest = GameStateDigest.Describe(session.State);
        Assert.Equal("A gift.\n\n+1 Spell Power", DecisionText.MapEvent(message));

        Texts.Language = TextCatalog.Pseudo;

        Assert.Equal(digest, GameStateDigest.Describe(session.State));
        Assert.StartsWith("A gift.\n\n⟦", DecisionText.MapEvent(message), StringComparison.Ordinal);
    }

    /// <summary>The game's own question whether to complete a quest and its two answers follow the language; an author's question does not.</summary>
    [Fact]
    public void AQuestsOwnQuestion_FollowsTheLanguage_AndItsAuthorsWordsDoNot()
    {
        var own = new MapEventDecision(TestWorld.A, "quest", "Bring me gold." + MapEventDecision.CompleteQuestion, [], ["Complete", "Not now"])
        {
            CompletesQuest = true,
        };
        var authors = own with { Text = "Have you the gold?" };
        var question = own with { Text = "Will you pay?", Answers = ["Yes", "No"], CompletesQuest = false };
        Assert.Equal(own.Text, DecisionText.MapEventWords(own));
        Assert.Equal(own.Answers, DecisionText.MapEventAnswers(own));

        Texts.Language = TextCatalog.Pseudo;

        Assert.StartsWith("Bring me gold.\n\n⟦", DecisionText.MapEventWords(own), StringComparison.Ordinal);
        Assert.All(DecisionText.MapEventAnswers(own), answer => Assert.StartsWith("⟦", answer, StringComparison.Ordinal));
        Assert.Equal(authors.Text, DecisionText.MapEventWords(authors));
        Assert.All(DecisionText.MapEventAnswers(authors), answer => Assert.StartsWith("⟦", answer, StringComparison.Ordinal));
        Assert.Equal(question.Text, DecisionText.MapEventWords(question));
        Assert.Equal(["Yes", "No"], DecisionText.MapEventAnswers(question));
    }

    /// <summary>A LAN host sends its reasons as keys, so two computers read the same one each in its own language.</summary>
    [Fact]
    public void AHostsLines_ReadInTheClientsLanguage()
    {
        var (host, clientEnd) = LoopbackConnection.Pair();
        var client = new GameClient(clientEnd);
        var heard = new List<string>();
        client.ChatReceived += (_, text) => heard.Add(text);
        client.CommandRefused += heard.Add;
        host.Send(new ChatNotice(KeyedLine.Of("lan.chat.joined", ("name", "Bob"))));
        host.Send(new CommandRefused(1, KeyedLine.Of("refusal.not-enough-gold")));
        host.Send(new CommandRefused(2, KeyedLine.Of("refusal.school.not-offered", ("school", KeyedLine.NameInSentence("War academy")), ("hero", "Orrin"))));
        host.Send(JoinRefused.For(KeyedLine.Of("lan.refused.all-taken")));

        Texts.Language = TextCatalog.Pseudo;
        client.Poll();

        Assert.Equal(
            [
                Texts.Line("lan.chat.joined", ("name", "Bob")), Texts.Line("refusal.not-enough-gold"),
                Texts.Line("refusal.school.not-offered", ("school", KeyedLine.NameInSentence("War academy")), ("hero", "Orrin")),
            ], heard);
        Assert.Equal(Texts.Line("lan.refused.all-taken"), client.Failure);
        Assert.All(heard.Append(client.Failure!), text => Assert.StartsWith("⟦", text, StringComparison.Ordinal));
    }

    /// <summary>A save's header keeps its day in English words; the lists show it in the language chosen, and words of another form as they are.</summary>
    [Fact]
    public void ASavesDay_ReadsInTheLanguageChosen()
    {
        Texts.Language = TextCatalog.Pseudo;

        Assert.All(Enumerable.Range(1, 60).Select(day => new GameDate(day)), date => Assert.Equal(Texts.Date(date), DayOf(date.ToString())));
        Assert.StartsWith("⟦", DayOf(new GameDate(33).ToString()), StringComparison.Ordinal);
        Assert.Equal("the 33rd day", DayOf("the 33rd day"));

        static string DayOf(string kept) =>
            SaveSlotText.Details(new SaveEntry("mine.ewsave.json", new SaveInfo("mine", "", kept, "Blue", InBattle: false, "Demo Valley"), null)).Day;
    }

    /// <summary>A host of another build may give a reason this computer's tables lack: then its own words are shown.</summary>
    [Fact]
    public void AHostThatTurnsAClientAway_IsQuoted_WhenItsReasonIsNotInTheTablesHere()
    {
        Texts.Language = TextCatalog.Pseudo;

        var quoted = KeyedLine.Written("Only in our build.").Text;

        Assert.Contains("Only in our build.", quoted, StringComparison.Ordinal);
        Assert.Equal(quoted, FailureOf(new JoinRefused("Only in our build.")));
        Assert.Equal(quoted, FailureOf(new JoinRefused("Only in our build.") { Line = new KeyedLine("lan.refused.of-another-build", []) }));

        static string? FailureOf(JoinRefused refused)
        {
            var (host, clientEnd) = LoopbackConnection.Pair();
            var client = new GameClient(clientEnd);
            host.Send(refused);
            client.Poll();
            return client.Failure;
        }
    }
}
