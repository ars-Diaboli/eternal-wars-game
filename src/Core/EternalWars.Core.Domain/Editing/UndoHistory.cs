namespace EternalWars.Core.Domain.Editing;

/// <summary>A reversible edit. <see cref="Execute"/> is also used for redo, so it must be repeatable after <see cref="Undo"/>.</summary>
public interface IEditorCommand
{
    string Description { get; }

    /// <summary>
    /// About how many bytes the step keeps to undo and redo itself, for the history's byte cap (ADR-467): a whole map's copy for a resize, the
    /// tiles a paint stroke changed. A small edit (a property, an object placed) counts as <see cref="UndoHistory.SmallStep"/>. Read once, when
    /// the step is recorded (after it first ran).
    /// </summary>
    long Bytes => UndoHistory.SmallStep;

    void Execute();

    void Undo();
}

/// <summary>An edit made of two closures; <paramref name="bytes"/> tells its size once it has run (<see cref="IEditorCommand.Bytes"/>).</summary>
internal sealed class DelegateCommand(string description, Action execute, Action undo, Func<long>? bytes = null) : IEditorCommand
{
    public string Description { get; } = description;

    public long Bytes => bytes?.Invoke() ?? UndoHistory.SmallStep;

    public void Execute() => execute();

    public void Undo() => undo();
}

/// <summary>Several commands undone/redone as one (e.g. a paint stroke made while dragging).</summary>
internal sealed class CompositeCommand(string description, IReadOnlyList<IEditorCommand> commands) : IEditorCommand
{
    public string Description { get; } = description;

    public long Bytes => commands.Sum(command => command.Bytes);

    public void Execute()
    {
        foreach (var command in commands)
        {
            command.Execute();
        }
    }

    public void Undo()
    {
        for (var i = commands.Count - 1; i >= 0; i--)
        {
            commands[i].Undo();
        }
    }
}

/// <summary>
/// Linear undo/redo history: its steps in the order they were made, and how many of them are applied now (<see cref="Position"/>).
/// Recording a new command discards the steps after the position; a command is recorded once it has run, so one that throws is not. The
/// position moves once a step has undone or redone, so a step that throws stays where it was. That holds for a step's own failure, before it
/// changes the map; a handler of its events throws after the change (the event bus finishes dispatching first), and the history, not counting
/// the step, then disagrees with the map: a view's bug, which surfaces as the step's exception. It also remembers the position the map was saved at
/// (<see cref="MarkSaved"/>): the map has unsaved work whenever it is not there (<see cref="IsDirty"/>). It keeps at most
/// <paramref name="capacity"/> steps and, as far as their <see cref="IEditorCommand.Bytes"/> tell, at most <paramref name="byteBudget"/> bytes
/// (ADR-467): the oldest steps fall out first, and the newest step stays however large it is.
/// </summary>
public sealed class UndoHistory(int capacity = 200, long byteBudget = UndoHistory.DefaultByteBudget)
{
    /// <summary>What a step that does not say counts for (<see cref="IEditorCommand.Bytes"/>): a closure and a few values.</summary>
    public const long SmallStep = 256;

    /// <summary>The default byte cap: room for some 35 resizes of the largest map (two levels of 256 × 256, about 3.6 MiB a resize).</summary>
    public const long DefaultByteBudget = 128L * 1024 * 1024;

    private readonly List<IEditorCommand> _steps = [];

    /// <summary>Each step's <see cref="IEditorCommand.Bytes"/>, read when it was recorded.</summary>
    private readonly List<long> _bytes = [];

    /// <summary>The position the map was saved at; null when no undo or redo leads back to the saved map.</summary>
    private int? _saved = 0;

    /// <summary>The descriptions of all steps, oldest first: the first <see cref="Position"/> are applied, the rest are undone.</summary>
    public IReadOnlyList<string> Steps => [.. _steps.Select(step => step.Description)];

    /// <summary>How many of the <see cref="Steps"/> are applied: 0 when everything is undone, the steps' count when nothing is.</summary>
    public int Position { get; private set; }

    public int Count => _steps.Count;

    /// <summary>The bytes the steps keep, as their <see cref="IEditorCommand.Bytes"/> tell.</summary>
    public long Bytes { get; private set; }

    /// <summary>
    /// The map differs from the one last saved (<see cref="MarkSaved"/>; a new history counts as saved). Undoing or redoing back to the
    /// saved step makes it clean again; a step recorded over the saved one, or the saved one falling out of a full history, leaves it
    /// dirty until the next save.
    /// </summary>
    public bool IsDirty => _saved != Position;

    public bool CanUndo => Position > 0;

    public bool CanRedo => Position < _steps.Count;

    public string? UndoDescription => CanUndo ? _steps[Position - 1].Description : null;

    public string? RedoDescription => CanRedo ? _steps[Position].Description : null;

    /// <summary>Records an already executed command.</summary>
    public void Record(IEditorCommand command)
    {
        if (_saved > Position)
        {
            _saved = null; // the saved map was among the undone steps this one replaces
        }

        var bytes = Math.Max(0, command.Bytes); // read before anything changes, so a getter that throws leaves the history as it was
        Drop(Position, _steps.Count - Position);
        _steps.Add(command);
        _bytes.Add(bytes);
        Bytes += bytes;
        var (dropped, kept) = (0, Bytes);
        while (_steps.Count - dropped > capacity || (kept > byteBudget && _steps.Count - dropped > 1))
        {
            kept -= _bytes[dropped++];
            _saved = _saved > 0 ? _saved - 1 : null; // saved before the dropped step: no undo reaches it any more
        }

        Drop(0, dropped);
        Position = _steps.Count;
    }

    public bool Undo()
    {
        if (!CanUndo)
        {
            return false;
        }

        _steps[Position - 1].Undo(); // the position moves once the step is undone, as for a redo: a step that throws stays applied
        Position--;
        return true;
    }

    public bool Redo()
    {
        if (!CanRedo)
        {
            return false;
        }

        _steps[Position].Execute();
        Position++;
        return true;
    }

    /// <summary>
    /// Undoes or redoes one step at a time until <paramref name="position"/> steps are applied; returns whether anything changed. A step that
    /// throws stops the jump at it: the steps before it stay moved, the history and the map agreeing on each.
    /// </summary>
    public bool MoveTo(int position)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(position);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(position, _steps.Count);
        if (position == Position)
        {
            return false;
        }

        while (Position > position)
        {
            Undo();
        }

        while (Position < position)
        {
            Redo();
        }

        return true;
    }

    /// <summary>The map as it is now was saved.</summary>
    public void MarkSaved() => _saved = Position;

    /// <summary>The map as it is now is in no file (one restored from an autosave): it is unsaved work until the next save.</summary>
    public void MarkUnsaved() => _saved = null;

    /// <summary>Forgets every step; unsaved work stays unsaved.</summary>
    public void Clear()
    {
        _saved = IsDirty ? null : 0;
        Drop(0, _steps.Count);
        Position = 0;
    }

    private long Sum(int index, int count)
    {
        var sum = 0L;
        for (var i = index; i < index + count; i++)
        {
            sum += _bytes[i];
        }

        return sum;
    }

    private void Drop(int index, int count)
    {
        Bytes -= Sum(index, count);
        _steps.RemoveRange(index, count);
        _bytes.RemoveRange(index, count);
    }
}
