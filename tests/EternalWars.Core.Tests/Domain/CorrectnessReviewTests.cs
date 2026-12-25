using System.Text;
using EternalWars.Core.Data.Records;
using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Decisions;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Events;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Domain;

public class CorrectnessReviewTests
{
    [Fact]
    public void NeitherStartingTwiceNorNestedExecutionAddsACommand()
    {
        var session = Start(Create(".A..B"));
        var before = GameStateDigest.Compute(session.State);
        Assert.Throws<InvalidOperationException>(session.Start);
        Assert.Equal(before, GameStateDigest.Compute(session.State));
        bool? nested = null;
        using var sub = session.Events.Subscribe<HeroMoved>(_ => nested = session.Execute(new EndTurnCommand(Blue)).IsAccepted);
        session.Execute(new StepHeroCommand(Blue, A, Direction.West)).ThrowIfRejected();
        Assert.False(nested);
        Assert.Single(session.CommandLog);
    }

    [Fact]
    public void ARuleRefusingAfterAnEventIsABug()
    {
        var bus = new EventBus();
        var session = new GameSession(Create(".A..B"), bus);
        session.Start();
        using var sub = bus.Subscribe<HeroMoved>(_ => throw new CommandRefusedException(KeyedLine.Written("late")));
        var error = Assert.Throws<InvalidOperationException>(() => session.Execute(new StepHeroCommand(Blue, A, Direction.West)));
        Assert.IsType<CommandRefusedException>(error.InnerException);
    }

    [Fact]
    public void UnknownArtifactsAreRefused()
    {
        var session = Start(Create("AC..B"));
        GameCommand[] commands =
        [
            new EquipArtifactCommand(Blue, A, "unknown"),
            new UnequipArtifactCommand(Blue, A, "unknown"),
            new AssembleRelicCommand(Blue, A, "unknown"),
            new TakeRelicApartCommand(Blue, A, "unknown"),
            new GiveArtifactCommand(Blue, A, "unknown", C),
        ];
        foreach (var command in commands)
        {
            Assert.False(session.Execute(command).IsAccepted);
        }

        Assert.Empty(session.CommandLog);
    }

    [Fact]
    public void InvalidAnswersAndOverlappingQuestionsKeepTheOriginalChest()
    {
        var state = Create("A...", "...B");
        var chest = Add<TreasureChest>(state, BuiltInMapObjects.TreasureChest, 2, 0);
        chest.FixedValues = new ChestValues(1500, 1000);
        var session = Start(state);
        session.MoveTo(A, chest.VisitPosition);
        var pending = Assert.IsType<TreasureChestDecision>(state.PendingDecision);
        Assert.False(session.Execute(new ResolveTreasureChestCommand(Blue, (TreasureChestReward)99)).IsAccepted);
        Assert.Throws<InvalidOperationException>(() => new DecisionSteps(state, new EventBus()).Ask(pending with { Gold = 0 }));
        Assert.Same(pending, state.PendingDecision);
        Assert.Same(chest, state.FindObject(chest.Id));
    }

    [Fact]
    public void OverflowSaturates()
    {
        var army = Army.Of(new CreatureStack(BuiltInCreatures.Footman, int.MaxValue));
        Assert.True(army.TryAdd(new CreatureStack(BuiltInCreatures.Footman, 1)));
        Assert.Equal(int.MaxValue, Assert.Single(army.Stacks).Stack.Count);
        Assert.Equal(int.MinValue, (new ResourceSet(int.MinValue) - new ResourceSet(1)).Gold);
        Assert.Equal(int.MaxValue, (new ResourceSet(int.MinValue) * -1).Gold);
        var state = Create("A..B");
        var hero = state.GetHero(A);
        hero.Experience = int.MaxValue - 1;
        new ProgressionService(state, new EventBus()).GrantExperience(hero, 30);
        Assert.Equal(int.MaxValue, hero.Experience);
    }

    [Fact]
    public void FailedEditorStrokeRestoresEditsAndRandomNumbers()
    {
        var state = Create("A..B");
        var editor = new EditorContext(state, state.ObjectCatalog, new EventBus());
        var before = state.Random.State;
        var value = 0;
        Assert.Throws<InvalidOperationException>(() => editor.AsOneStep("bad stroke", random =>
        {
            random.Next(5);
            editor.Run("edit", () => value++, () => value--);
            throw new InvalidOperationException();
        }));
        Assert.Equal(0, value);
        Assert.Equal(before, state.Random.State);
    }

    [Fact]
    public void AViewerDoesNotGetGuardOrBoxSecrets()
    {
        var state = Create("A.....B");
        var box = Add<PandorasBox>(state, BuiltInMapObjects.PandorasBox, 1, 0);
        var monster = Add<MonsterGuard>(state, BuiltInMapObjects.Monster, 3, 0);
        monster.Count = 123;
        var before = GameStateDigest.DescribeForRefusal(state);
        box.Contents = new BoxContents { Artifacts = ["secret"] };
        Assert.NotEqual(before, GameStateDigest.DescribeForRefusal(state));
        Assert.Empty(Assert.IsType<PandorasBox>(box.ForViewer(state, Blue)).Contents.Artifacts);
        Assert.Null(Assert.IsType<MonsterGuard>(monster.ForViewer(state, Blue)).Count);
        Assert.Equal(123, monster.Count);
        Assert.Single(box.Contents.Artifacts);
    }

    [Fact]
    public void NestedDigestValuesAreInvariantAndOlderVersionsKeepTheirFormatting()
    {
        var state = Create("A.....B");
        var box = Add<PandorasBox>(state, BuiltInMapObjects.PandorasBox, 1, 0);
        box.Contents = new BoxContents { Morale = -2 };
        var previous = System.Globalization.CultureInfo.CurrentCulture;
        try
        {
            System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
            var digest = GameStateDigest.Compute(state);
            var legacy = GameStateDigest.Compute(state, 4);
            var swedish = System.Globalization.CultureInfo.GetCultureInfo("sv-SE");
            System.Globalization.CultureInfo.CurrentCulture = swedish;
            Assert.Equal(digest, GameStateDigest.Compute(state));
            Assert.Same(swedish, System.Globalization.CultureInfo.CurrentCulture);
            if (swedish.NumberFormat.NegativeSign != "-")
            {
                Assert.NotEqual(legacy, GameStateDigest.Compute(state, 4));
            }
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void NewerRecordsRemainVisibleButCannotBeLoaded()
    {
        const string json = """{"formatVersion":999,"save":{}}""";
        Assert.Throws<FormatException>(() => GameRecordSerializer.Deserialize(json));
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));
        Assert.Equal(999, GameRecordLabel.Read(stream).FormatVersion);
        using var reordered = new MemoryStream("""{"save":{"name":"x","savedAt":"","date":"","player":"","inBattle":false,"map":""},"formatVersion":999}"""u8.ToArray());
        var reorderedLabel = GameRecordLabel.Read(reordered);
        Assert.Equal(999, reorderedLabel.FormatVersion);
        Assert.Equal("x", reorderedLabel.Save!.Name);

        var folder = Path.Combine(Path.GetTempPath(), "ew-newer-record-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, "future" + GameRecordSerializer.SaveExtension);
        File.WriteAllText(path, json);
        try
        {
            var entry = Assert.Single(GameSaves.List(folder));
            var line = Assert.Single(SaveSlotText.Lines([entry]));
            Assert.Null(entry.Info);
            Assert.Equal(999, entry.FormatVersion);
            Assert.Contains("newer", entry.Error, StringComparison.OrdinalIgnoreCase);
            Assert.False(line.Loadable);
            Assert.Equal(999, line.FormatVersion);
            Assert.Throws<FormatException>(() => GameRecordSerializer.Load(path));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}
