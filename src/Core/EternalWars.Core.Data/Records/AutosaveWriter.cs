using System.Collections.Concurrent;

namespace EternalWars.Core.Data.Records;

/// <summary>
/// Writes autosaves off the game's thread (P27): the game's thread takes the snapshot (<see cref="GameSaves.AutosaveSnapshot"/>, the only part that
/// reads the game) and hands it here; the file is written on a task. The writes run one after another in the order they were handed, so a newer
/// autosave is never overwritten by an older one, and the slots turn as they would on the game's thread. A write that fails is kept for the game's
/// thread to report (<see cref="TryTakeFailure"/>); <see cref="WaitForWrites"/> waits until every write handed has ended, before the save folder
/// is read or the game quits.
/// </summary>
public sealed class AutosaveWriter
{
    private readonly Lock _gate = new();
    private readonly ConcurrentQueue<Exception> _failures = new();
    private Task _last = Task.CompletedTask;

    /// <summary>Whether a write handed has not ended yet.</summary>
    public bool Writing
    {
        get
        {
            lock (_gate)
            {
                return !_last.IsCompleted;
            }
        }
    }

    /// <summary>Writes <paramref name="snapshot"/> into <paramref name="folder"/>'s autosave slots once the writes handed before have ended.</summary>
    public void Write(string folder, byte[] snapshot)
    {
        ArgumentNullException.ThrowIfNull(folder);
        ArgumentNullException.ThrowIfNull(snapshot);
        lock (_gate)
        {
            _last = _last.ContinueWith(
                _ =>
                {
                    try
                    {
                        GameSaves.WriteAutosave(folder, snapshot);
                    }
                    catch (Exception e)
                    {
                        _failures.Enqueue(e);
                    }
                },
                CancellationToken.None,
                TaskContinuationOptions.None,
                TaskScheduler.Default);
        }
    }

    /// <summary>Waits until every write handed so far has ended (written or failed).</summary>
    public void WaitForWrites()
    {
        Task last;
        lock (_gate)
        {
            last = _last;
        }

        last.Wait();
    }

    /// <summary>The oldest failure of a write not taken yet: the game's thread reports it as it would have reported a write of its own.</summary>
    public bool TryTakeFailure([System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out Exception? failure) => _failures.TryDequeue(out failure);
}
