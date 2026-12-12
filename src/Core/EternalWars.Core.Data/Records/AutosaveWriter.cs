using System.Collections.Concurrent;

namespace EternalWars.Core.Data.Records;

/// <summary>
/// Writes autosaves off the game's thread (ADR-058, ADR-532). The game's thread takes an <see cref="AutosaveSnapshot"/>, the only part that reads
/// the game, and hands it here; a worker serializes and writes it. One write runs at a time, in the order the snapshots were handed, so a newer
/// autosave is never overwritten by an older one. Of the snapshots waiting for one folder the newest two are kept: they are what its two slots
/// (the start of the latest turn and of the turn before) would hold had every one been written, so a worker that falls behind skips only writes
/// that would be overwritten at once. A write that fails is kept for the game's thread to report (<see cref="TryTakeFailure"/>), and the writes
/// after it still run. <see cref="WaitForWrites"/> waits until every snapshot handed is written or failed: before the save folder is read, a game
/// begins or the game quits.
/// </summary>
public sealed class AutosaveWriter
{
    private readonly Lock _gate = new();
    private readonly List<(string Folder, AutosaveSnapshot Snapshot)> _waiting = [];
    private readonly ConcurrentQueue<Exception> _failures = new();
    private readonly Action<Action> _start;
    private readonly Action<string, AutosaveSnapshot> _write;
    private WorkerState _state;
    private TaskCompletionSource _idle = new();

    /// <summary>
    /// A writer whose worker runs as <paramref name="start"/> runs it (a task on the thread pool when left out: tests keep the work and run it by
    /// hand) and writes a snapshot as <paramref name="write"/> does (<see cref="AutosaveSnapshot.WriteTo"/> when left out).
    /// </summary>
    public AutosaveWriter(Action<Action>? start = null, Action<string, AutosaveSnapshot>? write = null)
    {
        _start = start ?? (work => Task.Run(work));
        _write = write ?? ((folder, snapshot) => snapshot.WriteTo(folder));
        _idle.SetResult();
    }

    private enum WorkerState
    {
        /// <summary>Nothing waits or runs.</summary>
        Idle,

        /// <summary>Snapshots wait and the worker was started, but has not begun.</summary>
        Started,

        /// <summary>A thread writes the waiting snapshots, one after another.</summary>
        Running,
    }

    /// <summary>Whether a snapshot handed is not written yet (or has not failed).</summary>
    public bool Writing
    {
        get
        {
            lock (_gate)
            {
                return _state != WorkerState.Idle;
            }
        }
    }

    /// <summary>The snapshots waiting, oldest first, with their folders (not the one being written).</summary>
    internal IReadOnlyList<(string Folder, AutosaveSnapshot Snapshot)> Waiting
    {
        get
        {
            lock (_gate)
            {
                return [.. _waiting];
            }
        }
    }

    /// <summary>
    /// Hands <paramref name="snapshot"/> to be written into <paramref name="folder"/>'s autosave slots once the snapshots handed before it are; of
    /// those still waiting for the same folder only the newest stays, to become the previous slot.
    /// </summary>
    public void Write(string folder, AutosaveSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(folder);
        ArgumentNullException.ThrowIfNull(snapshot);
        var target = Path.GetFullPath(folder);
        bool start;
        lock (_gate)
        {
            var kept = false;
            for (var i = _waiting.Count - 1; i >= 0; i--)
            {
                if (_waiting[i].Folder == target)
                {
                    if (kept)
                    {
                        _waiting.RemoveAt(i);
                    }

                    kept = true;
                }
            }

            _waiting.Add((target, snapshot));
            start = _state == WorkerState.Idle;
            if (start)
            {
                _state = WorkerState.Started;
                _idle = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            }
        }

        if (start)
        {
            _start(Work);
        }
    }

    /// <summary>
    /// Waits until every snapshot handed so far is written or has failed. When the worker has not begun yet, this thread writes what waits
    /// itself.
    /// </summary>
    public void WaitForWrites()
    {
        Task idle;
        bool here;
        lock (_gate)
        {
            here = _state == WorkerState.Started;
            if (here)
            {
                _state = WorkerState.Running;
            }

            idle = _idle.Task;
        }

        if (here)
        {
            WriteWaiting();
        }

        idle.Wait();
    }

    /// <summary>The oldest failure of a write not taken yet: the game's thread reports it as it would have reported a write of its own.</summary>
    public bool TryTakeFailure([System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out Exception? failure) => _failures.TryDequeue(out failure);

    /// <summary>The worker: writes what waits, unless a wait for the writes began writing it first.</summary>
    private void Work()
    {
        lock (_gate)
        {
            if (_state != WorkerState.Started)
            {
                return;
            }

            _state = WorkerState.Running;
        }

        WriteWaiting();
    }

    /// <summary>Writes the waiting snapshots one after another, the oldest first, until none waits.</summary>
    private void WriteWaiting()
    {
        TaskCompletionSource idle;
        while (true)
        {
            (string Folder, AutosaveSnapshot Snapshot) next;
            lock (_gate)
            {
                if (_waiting.Count == 0)
                {
                    _state = WorkerState.Idle;
                    idle = _idle;
                    break;
                }

                next = _waiting[0];
                _waiting.RemoveAt(0);
            }

            try
            {
                _write(next.Folder, next.Snapshot);
            }
            catch (Exception e)
            {
                _failures.Enqueue(e);
            }
        }

        idle.SetResult();
    }
}
