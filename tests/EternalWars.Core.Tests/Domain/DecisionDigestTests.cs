using System.Collections;
using System.Reflection;
using EternalWars.Core.Data.Maps;
using EternalWars.Core.Data.Records;
using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Decisions;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.MapEvents;
using EternalWars.Core.Domain.Objects;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Domain;

/// <summary>
/// The state digest writes a pending decision whole (ADR-523): every field of every decision type changes its text, so two questions that
/// differ never digest alike. Goes over the decision types by reflection, so a new one is checked as it is added.
/// </summary>
public class DecisionDigestTests
{
    /// <summary>
    /// Fields the digest leaves out on purpose: the heroes as they stood when an exchange opened, which the replayed log rebuilds; two exchanges
    /// are equal, and digested, by their heroes and town (ADR-407). And whether a question is the game's own about completing a quest: that only
    /// tells the screen whose words the text and the answers are, and both are digested (ADR-756).
    /// </summary>
    private static readonly HashSet<string> LeftOut =
        [$"{nameof(HeroExchangeDecision)}.{nameof(HeroExchangeDecision.Opened)}", $"{nameof(MapEventDecision)}.{nameof(MapEventDecision.CompletesQuest)}"];

    public static TheoryData<string> DecisionTypes() =>
        [.. typeof(PendingDecision).Assembly.GetTypes().Where(t => t.IsSubclassOf(typeof(PendingDecision)) && !t.IsAbstract).Select(t => t.Name).Order()];

    [Theory]
    [MemberData(nameof(DecisionTypes))]
    public void EveryFieldOfADecision_ChangesItsDigestText(string name)
    {
        var type = typeof(PendingDecision).Assembly.GetTypes().Single(t => t.Name == name && t.IsSubclassOf(typeof(PendingDecision)));
        var text = Text(Make(type, changed: null));

        Assert.DoesNotContain("System.", text, StringComparison.Ordinal); // a list or a class written as its type's name
        Assert.DoesNotContain("EternalWars.", text, StringComparison.Ordinal);
        foreach (var field in Fields(type).Where(f => !LeftOut.Contains($"{name}.{f}")))
        {
            var other = Text(Make(type, changed: field));
            Assert.True(other != text, $"{name}.{field} does not change the digest's text: {text}");
        }
    }

    [Fact]
    public void VersionThree_WritesADecisionAsItDid_SoOlderRecordsStillCheck()
    {
        var hero = new HeroId(1);

        Assert.Equal(
            "LevelUpDecision { Hero = Hero#1, Level = 2, Options = System.Collections.Generic.List`1[EternalWars.Core.Domain.Common.SkillId], Stat = Knowledge }",
            GameStateDigest.DecisionText(new LevelUpDecision(hero, 2, new List<SkillId> { "a", "b" }, PrimaryStat.Knowledge), 3));
        Assert.Equal(
            "SphinxDecision { Hero = Hero#1, Sphinx = Object#4, Question = Q?, Options = x | y | z }",
            GameStateDigest.DecisionText(new SphinxDecision(hero, new MapObjectId(4), "Q?", ["x", "y", "z"], 2), 3));
        Assert.Equal(
            "MapEventDecision { Hero = Hero#1, Event = ev, Text = t, Place = (1,2,L0), Lines = l1 | l2, Answers = a1, Dialogue = s: t }",
            GameStateDigest.DecisionText(new MapEventDecision(hero, "ev", "t", [KeyedLine.Written("l1"), KeyedLine.Written("l2")], ["a1"]) { Place = new MapPosition(1, 2), Dialogue = [new("s", "t")], Hint = true }, 3));
        Assert.Equal(
            "LevelUpDecision { Hero = Hero#1, Level = 2, Options = a | b, Stat = Knowledge }",
            GameStateDigest.DecisionText(new LevelUpDecision(hero, 2, new List<SkillId> { "a", "b" }, PrimaryStat.Knowledge), 4));
    }

    [Fact]
    public void ARecordStoppedAtALevelUp_ChecksWithTheVersionItWasWrittenWith()
    {
        var state = Create("A..", "..B");
        var chest = Add<TreasureChest>(state, BuiltInMapObjects.TreasureChest, 1, 0);
        chest.FixedValues = new ChestValues(0, 2000);
        var map = MapConverter.ToDocument(state);
        var session = GameSession.FromRecord(MapConverter.ToGameState(map), GameStateDigest.SixthVersion);
        session.Start();
        session.MoveTo(A, chest.VisitPosition);
        session.ResolveChest(TreasureChestReward.Experience);
        Assert.IsType<LevelUpDecision>(session.State.PendingDecision);

        var record = GameRecordSerializer.Deserialize(GameRecordSerializer.Serialize(GameReplay.Record(map, session)));
        var third = record with { DigestVersion = GameStateDigest.ThirdVersion, FinalDigest = GameStateDigest.Compute(session.State, GameStateDigest.ThirdVersion) };

        Assert.Equal(GameStateDigest.SixthVersion, record.DigestVersion);
        var fifth = record with { DigestVersion = GameStateDigest.FifthVersion, FinalDigest = GameStateDigest.Compute(session.State, GameStateDigest.FifthVersion) };
        var resumed = GameReplay.Replay(fifth);
        Assert.Equal(GameStateDigest.FifthVersion, GameReplay.Record(map, resumed).DigestVersion);
        Assert.Equal(GameStateDigest.FifthVersion, ReplayPlayer.Open(fifth).Session.RecordDigestVersion);
        Assert.NotEqual(record.FinalDigest, third.FinalDigest);
        GameReplay.Replay(record);
        GameReplay.Replay(third); // a save of version 3 loads as it did
        ReplayPlayer.Open(third);
    }

    [Theory]
    [InlineData(GameStateDigest.SixthVersion, BuiltInCreatures.Footman, 1, 3)]
    [InlineData(GameStateDigest.SeventhVersion, BuiltInCreatures.Footman, 1, 3)]
    [InlineData(GameStateDigest.EighthVersion, BuiltInCreatures.Footman, 2, 2)]
    [InlineData(GameStateDigest.EighthVersion, BuiltInCreatures.Imp, 2, 3)]
    [InlineData(GameStateDigest.CurrentVersion, BuiltInCreatures.Footman, 2, 2)]
    [InlineData(GameStateDigest.CurrentVersion, BuiltInCreatures.Imp, 2, 2)]
    public void ReplayingADwellingVisit_PreservesTheVisitorAndOccupiedCells(int version, string creature, int y, int width)
    {
        var state = Create(".....", ".....", ".A...", "....B");
        var site = AddDwelling(state, creature, 0, 0);
        var map = MapConverter.ToDocument(state);
        var session = GameSession.FromRecord(MapConverter.ToGameState(map, options: new GameOptions(Difficulty: Difficulty.Normal)), version);
        session.Start();
        session.Step(A, Direction.North);
        session.Execute(new RecruitAtDwellingCommand(Blue, site.Id, 1)).ThrowIfRejected();

        var record = GameReplay.Record(map, session);
        var loaded = GameReplay.Replay(GameRecordSerializer.Deserialize(GameRecordSerializer.Serialize(record)));
        var dwelling = Assert.Single(loaded.State.ObjectsOf<CreatureDwelling>());
        Assert.Equal(version, loaded.RecordDigestVersion);
        Assert.Equal(width, dwelling.Footprint.Width);
        Assert.Equal(width == 3, loaded.State.ObjectCellAt(new MapPosition(2, 1)) is not null);
        Assert.Equal(new MapPosition(1, y), loaded.State.GetHero(A).Position);
        Assert.Equal(A, MapObjectVisitors.At(loaded.State, dwelling, Blue)?.Id);
        loaded.Execute(new RecruitAtDwellingCommand(Blue, site.Id, 1)).ThrowIfRejected();
    }

    [Theory]
    [InlineData(GameStateDigest.SixthVersion, 1)]
    [InlineData(GameStateDigest.CurrentVersion, 0)]
    public void ReplayingThePickup_PreservesTheRecordedPositionAndFollowingStep(int version, int x)
    {
        var state = Create("A...", "...B");
        var pile = Add<ResourcePile>(state, BuiltInMapObjects.PileId(ResourceType.Gold), 1, 0);
        var map = MapConverter.ToDocument(state);
        var session = GameSession.FromRecord(MapConverter.ToGameState(map), version);
        session.Start();
        session.MoveTo(A, pile.VisitPosition);
        session.Step(A, Direction.South);

        var record = GameReplay.Record(map, session);
        var loaded = GameReplay.Replay(record);
        Assert.Equal(version, loaded.RecordDigestVersion);
        Assert.Equal(new MapPosition(x, 1), loaded.State.GetHero(A).Position);
        Assert.Null(loaded.State.FindObject(pile.Id));
    }

    /// <summary>
    /// The digest writes a message's rewards in these English words, an enum value by its name in the code (ADR-756). Wording one of these rows of
    /// the text table anew changes the digest of every save that waits at such a message: the digest then needs a version of its own.
    /// </summary>
    [Fact]
    public void AMessagesRewards_KeepTheirWordsInTheDigest()
    {
        var state = Create("A..", "..B");
        var artifact = new ArtifactId("centaurs-ax");
        var spell = state.Spells.All.First();
        state.Setup.SetMapEvents(new MapEventSet
        {
            Events = [new MapEventDefinition("gift", MapEventKind.Hero, [new MessageAction("A gift.")
            {
                Rewards =
                [
                    new ResourceAction(ResourceType.Gold, N(500)), new ExperienceAction(N(200)), new PrimaryStatAction(PrimaryStat.SpellPower, N(1)),
                    new ManaAction(N(-5)), new MovementAction(N(300)), new MoraleAction(1, 0), new MoraleAction(0, -1), new MoraleAction(1, 2),
                    new SkillAction(BuiltInSkills.Logistics, SkillLevel.Advanced), new ArtifactAction(artifact), new ArtifactAction(artifact, Take: true),
                    new WarMachineAction(WarMachineSlot.Offensive), new WarMachineAction(WarMachineSlot.Cart, Take: true), new SpellBookAction(),
                    new SpellAction(spell.Id), new CreaturesAction("haven.footman", N(3)),
                ],
            }])],
            Cells = [new EventCell(1, 0, 0, "gift")],
        });

        var session = Start(state);
        session.Step(A, Direction.East);

        var name = state.Artifacts.Get(artifact).Name;
        string[] words =
        [
            "+500 Gold", "+200 experience", "+1 SpellPower", "-5 mana", "+300 movement", "+1 morale", "-1 luck", "+1 morale, +2 luck", "Logistics (Advanced)",
            $"+ {name}", $"− {name}", "+ Offensive", "− Cart", "+ spell book", $"+ {spell.Name}", "+3 Footman",
        ];
        Assert.Contains($", Lines = {string.Join(" | ", words)}, Answers = ", Text(session.State.PendingDecision!), StringComparison.Ordinal);

        static NumberExpr N(int value) => new(value);
    }

    private static string Text(PendingDecision decision) => GameStateDigest.DecisionText(decision, GameStateDigest.CurrentVersion)!;

    /// <summary>The constructor's parameters and the settable properties: everything a decision holds.</summary>
    private static IEnumerable<string> Fields(Type type) =>
        Constructor(type).GetParameters().Select(p => p.Name!)
            .Concat(type.GetProperties().Where(p => p.SetMethod is { IsPublic: true } && p.Name != "EqualityContract").Select(p => p.Name))
            .Distinct();

    private static ConstructorInfo Constructor(Type type) => type.GetConstructors().OrderByDescending(c => c.GetParameters().Length).First();

    /// <summary>A decision with the first sample in every field but <paramref name="changed"/>, which gets the second.</summary>
    private static PendingDecision Make(Type type, string? changed)
    {
        var decision = (PendingDecision)Constructor(type).Invoke([.. Constructor(type).GetParameters().Select(p => Sample(p.ParameterType, p.Name != changed))]);
        foreach (var property in type.GetProperties().Where(p => p.SetMethod is { IsPublic: true } && p.Name != "EqualityContract"))
        {
            property.SetValue(decision, Sample(property.PropertyType, property.Name != changed));
        }

        return decision;
    }

    /// <summary>One of two different values of <paramref name="type"/>.</summary>
    private static object Sample(Type type, bool first)
    {
        type = Nullable.GetUnderlyingType(type) ?? type;
        if (type == typeof(int))
        {
            return first ? 1 : 2;
        }

        if (type == typeof(string))
        {
            return first ? "a" : "b";
        }

        if (type == typeof(bool))
        {
            return !first;
        }

        if (type == typeof(KeyedLine))
        {
            return KeyedLine.Written(first ? "a" : "b"); // its arguments may hold lines of their own, without end
        }

        if (type.IsEnum)
        {
            return Enum.GetValues(type).GetValue(first ? 0 : 1)!;
        }

        if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IReadOnlyList<>))
        {
            var list = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(type.GenericTypeArguments[0]))!;
            list.Add(Sample(type.GenericTypeArguments[0], first));
            return list;
        }

        var constructor = Constructor(type);
        return constructor.Invoke([.. constructor.GetParameters().Select(p => Sample(p.ParameterType, first))]);
    }
}
