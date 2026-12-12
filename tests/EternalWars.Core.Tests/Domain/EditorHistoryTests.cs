using EternalWars.Core.Data.Maps;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Scenarios;
using EternalWars.Core.Events;

namespace EternalWars.Core.Tests.Domain;

/// <summary>The history's steps, jumps in it and the unsaved work it tells (EDIT-1, ADR-250).</summary>
public class EditorHistoryTests
{
    private static readonly TerrainType[] Paints = [TerrainType.Water, TerrainType.Sand, TerrainType.Snow, TerrainType.Dirt];

    [Fact]
    public void Steps_ListEveryStepOldestFirstWithThePosition()
    {
        var editor = Painted();

        Assert.Equal(["Edit", "Paint Water", "Paint Sand", "Paint Snow", "Paint Dirt"], [.. editor.History.Steps.Select(Short)]);
        Assert.Equal(5, editor.History.Position);

        editor.Undo();
        editor.Undo();

        Assert.Equal(5, editor.History.Count); // undone steps stay listed
        Assert.Equal(3, editor.History.Position);
        Assert.Equal(editor.History.Steps[2], editor.History.UndoDescription);
        Assert.Equal(editor.History.Steps[3], editor.History.RedoDescription);
    }

    [Fact]
    public void Record_DropsTheStepsAfterThePosition()
    {
        var editor = Painted();
        editor.UndoTo(2);

        editor.Terrain.Paint(new MapPosition(1, 1), TerrainType.Snow);

        Assert.Equal(3, editor.History.Count);
        Assert.Equal(3, editor.History.Position);
        Assert.False(editor.History.CanRedo);
    }

    [Fact]
    public void Record_OverTheCapacityDropsTheOldestStep()
    {
        var history = new UndoHistory(capacity: 2);
        foreach (var name in new[] { "a", "b", "c" })
        {
            history.Record(new NamedStep(name));
        }

        Assert.Equal(["b", "c"], history.Steps);
        Assert.Equal(2, history.Position);
    }

    /// <summary>The byte cap (ADR-467): the oldest steps leave until the rest fit; the newest stays however large, and the saved map with them.</summary>
    [Fact]
    public void Record_OverTheByteBudgetDropsTheOldestStepsButNeverTheNewest()
    {
        var history = new UndoHistory(capacity: 10, byteBudget: 1_000);
        history.MarkSaved();
        foreach (var name in new[] { "a", "b", "c" })
        {
            history.Record(new NamedStep(name, bytes: 400));
        }

        Assert.Equal(["b", "c"], history.Steps);
        Assert.Equal(800, history.Bytes);
        Assert.True(history.IsDirty);

        history.Record(new NamedStep("huge", bytes: 5_000));

        Assert.Equal(["huge"], history.Steps);
        Assert.Equal(5_000, history.Bytes);
        Assert.True(history.CanUndo);
    }

    [Fact]
    public void Record_ForgetsTheBytesOfTheStepsItReplaces()
    {
        var history = new UndoHistory(byteBudget: 1_000);
        history.Record(new NamedStep("a", bytes: 300));
        history.Record(new NamedStep("b", bytes: 600));
        history.Undo();

        history.Record(new NamedStep("c", bytes: 600)); // b's 600 leave with it: a and c fit

        Assert.Equal(["a", "c"], history.Steps);
        Assert.Equal(900, history.Bytes);
        history.Clear();
        Assert.Equal(0, history.Bytes);
    }

    /// <summary>A resize keeps both maps for undo and redo, and tells so; a painted tile is far smaller.</summary>
    [Fact]
    public void Bytes_TellWhatAResizeAndAPaintKeep()
    {
        var editor = TestEditor.Blank(40, 30);
        var before = editor.Scenario.Map.Bytes;
        Assert.Equal(EditResult.Ok, editor.Resize(60, 50, ResizeAnchor.Centre));
        var resized = editor.History.Bytes;

        Assert.True(resized >= before + editor.Scenario.Map.Bytes, $"{resized} bytes kept for a resize");
        editor.Terrain.Paint(new MapPosition(5, 5), TerrainType.Snow);
        Assert.InRange(editor.History.Bytes - resized, 1, 4 * UndoHistory.SmallStep);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(4)]
    public void UndoTo_BackAndForth_EqualsSingleUndosAndRedos(int step)
    {
        var jumping = Painted();
        var stepping = Painted();
        var count = stepping.History.Count;

        Assert.True(jumping.UndoTo(step));
        for (var i = count; i > step; i--)
        {
            Assert.True(stepping.Undo());
        }

        Assert.Equal(Snapshot(stepping), Snapshot(jumping));
        Assert.Equal(step, jumping.History.Position);
        Assert.Equal(stepping.History.Steps, jumping.History.Steps);

        Assert.True(jumping.UndoTo(count));
        for (var i = step; i < count; i++)
        {
            Assert.True(stepping.Redo());
        }

        Assert.Equal(Snapshot(stepping), Snapshot(jumping));
        Assert.Equal(Snapshot(Painted()), Snapshot(jumping));
        Assert.Equal(count, jumping.History.Position);
    }

    [Fact]
    public void UndoTo_PublishesOneHistoryChange_AndNoneWhenAlreadyThere()
    {
        var editor = Painted();
        var changes = new List<UndoHistoryChanged>();
        editor.Events.Subscribe<UndoHistoryChanged>(changes.Add);

        Assert.False(editor.UndoTo(5));
        Assert.Empty(changes);

        Assert.True(editor.UndoTo(1));

        var change = Assert.Single(changes);
        Assert.Equal(editor.History.Steps[0], change.UndoDescription);
        Assert.Equal(editor.History.Steps[1], change.RedoDescription);
        Assert.Equal(1, change.Position);
        Assert.Equal(5, change.Count);
    }

    [Fact]
    public void HistoryChanged_FollowsEveryRecordUndoAndRedo()
    {
        var editor = TestEditor.Blank();
        var positions = new List<(int Position, int Count)>();
        editor.Events.Subscribe<UndoHistoryChanged>(e => positions.Add((e.Position, e.Count)));

        editor.Terrain.Paint(new MapPosition(2, 2), TerrainType.Water);
        editor.Terrain.Paint(new MapPosition(3, 2), TerrainType.Sand);
        editor.Undo();
        editor.Redo();
        editor.UndoTo(0);

        Assert.Equal([(1, 1), (2, 2), (1, 2), (2, 2), (0, 2)], positions);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(6)]
    public void UndoTo_OutsideTheHistory_Throws(int step) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Painted().UndoTo(step));

    [Fact]
    public void UndoTo_InsideAStroke_Throws()
    {
        var editor = Painted();
        editor.BeginStroke("Paint");

        Assert.Throws<InvalidOperationException>(() => editor.UndoTo(0));
    }

    [Fact]
    public void IsDirty_FollowsTheSavedStep()
    {
        var editor = TestEditor.Blank();
        Assert.False(editor.IsDirty); // a new session has nothing to save

        editor.Terrain.Paint(new MapPosition(2, 2), TerrainType.Water);
        Assert.True(editor.IsDirty);
        editor.Undo();
        Assert.False(editor.IsDirty);
        editor.Redo();

        editor.MarkSaved();
        Assert.False(editor.IsDirty);

        editor.Terrain.Paint(new MapPosition(3, 2), TerrainType.Sand);
        Assert.True(editor.IsDirty);
        editor.Undo();
        Assert.False(editor.IsDirty); // back at the saved step
        editor.Undo();
        Assert.True(editor.IsDirty); // before it
        editor.UndoTo(1);
        Assert.False(editor.IsDirty);
    }

    [Fact]
    public void IsDirty_StaysWhenANewStepReplacesTheSavedOne()
    {
        var editor = Painted();
        editor.MarkSaved();
        editor.UndoTo(3);

        editor.Terrain.Paint(new MapPosition(1, 1), TerrainType.Snow);
        editor.Terrain.Paint(new MapPosition(2, 1), TerrainType.Snow);

        Assert.Equal(5, editor.History.Position); // the saved position, but another map
        Assert.True(editor.IsDirty);
        for (var step = 0; step <= editor.History.Count; step++)
        {
            editor.UndoTo(step);
            Assert.True(editor.IsDirty);
        }

        editor.MarkSaved();
        Assert.False(editor.IsDirty);
    }

    [Fact]
    public void IsDirty_ANewStepAtTheSavedStepKeepsItReachable()
    {
        var editor = Painted();
        editor.UndoTo(3);
        editor.MarkSaved();

        editor.Terrain.Paint(new MapPosition(1, 1), TerrainType.Snow);

        Assert.True(editor.IsDirty);
        editor.Undo();
        Assert.False(editor.IsDirty);
    }

    [Fact]
    public void IsDirty_TheSavedStepFollowsAFullHistory_UntilItFallsOut()
    {
        var history = new UndoHistory(capacity: 3);
        history.Record(new NamedStep("a"));
        history.MarkSaved();
        history.Record(new NamedStep("b"));
        history.Record(new NamedStep("c"));
        history.Record(new NamedStep("d")); // drops "a": the saved map is now the history's start

        history.MoveTo(0);
        Assert.False(history.IsDirty);

        history.MoveTo(3);
        history.Record(new NamedStep("e")); // drops "b": nothing leads back to the saved map
        for (var position = 0; position <= history.Count; position++)
        {
            history.MoveTo(position);
            Assert.True(history.IsDirty);
        }
    }

    [Fact]
    public void Clear_KeepsWhetherThereIsUnsavedWork()
    {
        var history = new UndoHistory();
        history.Record(new NamedStep("a"));
        history.MarkSaved();
        history.Clear();
        Assert.False(history.IsDirty);

        history.Record(new NamedStep("b"));
        history.Clear();
        Assert.True(history.IsDirty);
        history.MarkSaved();
        Assert.False(history.IsDirty);
    }

    [Fact]
    public void MarkUnsaved_MakesTheMapUnsavedWorkUntilItIsSaved()
    {
        var editor = TestEditor.Blank();
        var changes = new List<bool>();
        editor.Events.Subscribe<UnsavedWorkChanged>(e => changes.Add(e.IsDirty));

        editor.MarkUnsaved();
        Assert.True(editor.IsDirty);
        editor.Terrain.Paint(new MapPosition(2, 2), TerrainType.Water);
        editor.Undo();
        Assert.True(editor.IsDirty); // no step leads to a saved map

        editor.MarkSaved();
        Assert.False(editor.IsDirty);
        Assert.Equal([true, false], changes);
    }

    [Fact]
    public void UnsavedWorkChanged_IsPublishedOnlyWhenTheAnswerChanges()
    {
        var editor = TestEditor.Blank();
        var changes = new List<bool>();
        editor.Events.Subscribe<UnsavedWorkChanged>(e => changes.Add(e.IsDirty));

        editor.MarkSaved(); // already clean
        editor.Terrain.Paint(new MapPosition(2, 2), TerrainType.Water);
        editor.Terrain.Paint(new MapPosition(3, 2), TerrainType.Sand); // still dirty
        editor.MarkSaved();
        editor.Undo();
        editor.Redo();

        Assert.Equal([true, false, true, false], changes);
    }

    [Fact]
    public void AStepWhoseSecondEditIsRefused_KeepsTheFirst_AsTheNamedStep_AndTheRefusedOneChangesNothing()
    {
        // What the scenery scatter relies on: each placement is tried, the refused ones are skipped, the step is what was placed.
        var editor = TestEditor.Blank();
        var results = new List<EditResult>();

        editor.AsOneStep("Two chests", random =>
        {
            results.Add(editor.Objects.Place(EternalWars.Core.Domain.Objects.BuiltInMapObjects.TreasureChest, new MapPosition(2, 2), out _));
            results.Add(editor.Objects.Place(EternalWars.Core.Domain.Objects.BuiltInMapObjects.TreasureChest, new MapPosition(2, 2), out _));
        });

        Assert.Equal(EditResult.Ok, results[0]);
        Assert.NotEqual(EditResult.Ok, results[1]);
        Assert.Single(editor.Scenario.Objects);
        Assert.Equal(1, editor.History.Count);
        Assert.Equal("Two chests", editor.History.UndoDescription);
        Assert.True(editor.Undo());
        Assert.Empty(editor.Scenario.Objects);
    }

    /// <summary>An editor with five steps: the map's name, then four paints over one another.</summary>
    private static MapEditorSession Painted()
    {
        var editor = TestEditor.Blank();
        editor.Map.SetProperties("Jumps", "");
        for (var i = 0; i < Paints.Length; i++)
        {
            editor.Terrain.Paint(new MapPosition(4 + i, 4), Paints[i], radius: 1);
        }

        return editor;
    }

    [Fact]
    public void AStepThatFailsToUndoOrRedo_StaysWhereItWas_InTheHistory()
    {
        var history = new UndoHistory();
        var failing = new FailingStep();
        history.Record(new NamedStep("First"));
        history.Record(failing);

        failing.Fails = true;
        Assert.Throws<InvalidOperationException>(() => history.Undo());
        Assert.Equal(2, history.Position); // still applied: the history and the map agree on the step that did not undo
        Assert.Equal("Failing", history.UndoDescription);

        failing.Fails = false;
        history.Undo();
        failing.Fails = true;
        Assert.Throws<InvalidOperationException>(() => history.Redo());
        Assert.Equal(1, history.Position);
        Assert.Equal("Failing", history.RedoDescription);
    }

    [Fact]
    public void AnUndoOrRedoThatThrows_LeavesTheSessionsHistoryAsItWas_AndTellsNoChange()
    {
        var editor = Painted();
        var failing = new FailingStep();
        editor.History.Record(failing);
        var changes = new List<UndoHistoryChanged>();
        editor.Events.Subscribe<UndoHistoryChanged>(changes.Add);
        var steps = editor.History.Steps;

        failing.Fails = true;
        Assert.Throws<InvalidOperationException>(() => editor.Undo());
        Assert.Equal(6, editor.History.Position);
        Assert.Equal(steps, editor.History.Steps);
        Assert.Empty(changes);

        failing.Fails = false;
        editor.Undo();
        changes.Clear();
        failing.Fails = true;
        Assert.Throws<InvalidOperationException>(() => editor.Redo());
        Assert.Equal(5, editor.History.Position);
        Assert.Equal(steps, editor.History.Steps);
        Assert.Empty(changes);
    }

    [Fact]
    public void AJumpThatFailsPartOfTheWay_StopsAtTheFailingStep_AndTellsWhereItStopped()
    {
        var editor = TestEditor.Blank();
        editor.Terrain.Paint(new MapPosition(2, 2), TerrainType.Water);
        var failing = new FailingStep();
        editor.History.Record(failing);
        editor.Terrain.Paint(new MapPosition(3, 2), TerrainType.Sand);
        var changes = new List<UndoHistoryChanged>();
        editor.Events.Subscribe<UndoHistoryChanged>(changes.Add);

        failing.Fails = true;
        Assert.Throws<InvalidOperationException>(() => editor.UndoTo(0));

        Assert.Equal(2, editor.History.Position); // the sand undone, the failing step still applied
        Assert.Equal(TerrainType.Grass, editor.Scenario.Map.GetTerrain(new MapPosition(3, 2)));
        Assert.Equal(TerrainType.Water, editor.Scenario.Map.GetTerrain(new MapPosition(2, 2)));
        var change = Assert.Single(changes);
        Assert.Equal((2, 3, "Failing"), (change.Position, change.Count, change.UndoDescription));
    }

    [Fact]
    public void ACommandThatThrowsWhenRun_IsNotRecorded_AndTellsNoChange()
    {
        var scenario = TestEditor.Blank().Scenario;
        var bus = new EventBus();
        var context = new EditorContext(scenario, EternalWars.Core.Domain.Objects.MapObjectCatalog.Default, bus);
        var changes = new List<UndoHistoryChanged>();
        bus.Subscribe<UndoHistoryChanged>(changes.Add);

        Assert.Throws<InvalidOperationException>(() => context.Run(new FailingStep { Fails = true }));

        Assert.Equal(0, context.History.Count);
        Assert.Empty(changes);
    }

    /// <summary>The paints as "Paint Water"; any other step as its first word.</summary>
    private static string Short(string description) =>
        description.StartsWith("Paint ", StringComparison.Ordinal) ? description : description.Split(' ')[0];

    private static string Snapshot(MapEditorSession editor) =>
        MapSerializer.Serialize(MapConverter.ToDocument(editor.Scenario)) + "\n---\n" + GameStateDigest.Describe(editor.Scenario);

    private sealed class FailingStep : IEditorCommand
    {
        public bool Fails { get; set; }

        public string Description => "Failing";

        public void Execute() => Fail();

        public void Undo() => Fail();

        private void Fail()
        {
            if (Fails)
            {
                throw new InvalidOperationException("The step fails.");
            }
        }
    }

    private sealed class NamedStep(string description, long bytes = UndoHistory.SmallStep) : IEditorCommand
    {
        public string Description { get; } = description;

        public long Bytes { get; } = bytes;

        public void Execute()
        {
        }

        public void Undo()
        {
        }
    }
}
