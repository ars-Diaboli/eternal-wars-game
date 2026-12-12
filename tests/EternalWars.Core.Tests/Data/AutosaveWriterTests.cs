using System.Text;
using EternalWars.Core.Data.Maps;
using EternalWars.Core.Data.Records;
using EternalWars.Core.Domain.Game;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Data;

/// <summary>
/// Autosaves serialized and written off the game's thread (ADR-532): the snapshot is the game as it was taken, the writes run one at a time in
/// order, a worker that falls behind keeps the newest two of a folder, a wait for the writes leaves none behind, failures are told to the game's
/// thread. The worker is run by hand where the order matters, so nothing here depends on timing.
/// </summary>
public sealed class AutosaveWriterTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "ew-autosaves-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
        else if (File.Exists(_folder))
        {
            File.Delete(_folder);
        }
    }

    private string Current => GameSaves.PathFor(_folder, GameSaves.AutosaveCurrentName);

    private string Previous => GameSaves.PathFor(_folder, GameSaves.AutosavePreviousName);

    private static (GameSession Session, MapDocument Initial) NewGame()
    {
        var state = Create("A.B");
        var initial = MapConverter.ToDocument(state);
        return (Start(state), initial);
    }

    /// <summary>Snapshots of one game, told apart by reference.</summary>
    private static AutosaveSnapshot[] Snapshots(int count)
    {
        var (session, initial) = NewGame();
        return [.. Enumerable.Range(0, count).Select(_ => AutosaveSnapshot.Take(initial, session))];
    }

    /// <summary>A writer whose worker is run by hand (<paramref name="worker"/>'s Run), which notes what it writes in <paramref name="written"/>.</summary>
    private static AutosaveWriter HandRun(HandWorker worker, List<AutosaveSnapshot> written, Action<AutosaveSnapshot>? writing = null) =>
        new(start: worker.Keep, write: (_, snapshot) =>
        {
            writing?.Invoke(snapshot);
            written.Add(snapshot);
        });

    [Fact]
    public void TheSnapshot_IsTheFileTheAutosaveWrites()
    {
        var (session, initial) = NewGame();
        session.EndTurn();

        var snapshot = AutosaveSnapshot.Take(initial, session);
        var writer = new AutosaveWriter();
        writer.Write(_folder, snapshot);
        writer.WaitForWrites();

        Assert.Equal(Encoding.UTF8.GetBytes(GameRecordSerializer.Serialize(snapshot.Record)), File.ReadAllBytes(Current));
        var (loaded, record) = GameSaves.Load(Current);
        Assert.Equal(AutosaveSnapshot.Name, record.Save!.Name);
        Assert.Equal(GameStateDigest.Compute(session.State), GameStateDigest.Compute(loaded.State));
        Assert.False(writer.Writing);
        Assert.False(writer.TryTakeFailure(out _));
    }

    [Fact]
    public void TheSnapshot_IsTheGameAsItWasTaken_WhileTheGameGoesOn()
    {
        var (session, initial) = NewGame();
        session.EndTurn();
        var digest = GameStateDigest.Compute(session.State);
        var commands = session.CommandLog.Count;

        var snapshot = AutosaveSnapshot.Take(initial, session);
        session.EndTurn();
        session.EndTurn();
        snapshot.WriteTo(_folder);

        var (loaded, record) = GameSaves.Load(Current);
        Assert.Equal(commands, record.Commands.Count);
        Assert.Equal(digest, record.FinalDigest);
        Assert.Equal(digest, GameStateDigest.Compute(loaded.State));
        Assert.NotEqual(commands, session.CommandLog.Count);
    }

    [Fact]
    public void SnapshotsHandedInARow_LeaveTheNewestCurrentAndTheOneBeforePrevious()
    {
        // The thread pool's worker: however far it falls behind, the slots end as if every snapshot had been written.
        var snapshots = Snapshots(30);
        var writer = new AutosaveWriter(write: (folder, snapshot) =>
            GameSaves.WriteAutosave(folder, stream => stream.Write(Encoding.UTF8.GetBytes($"turn {Array.IndexOf(snapshots, snapshot) + 1}"))));
        foreach (var snapshot in snapshots)
        {
            writer.Write(_folder, snapshot);
        }

        writer.WaitForWrites();

        Assert.Equal("turn 30", File.ReadAllText(Current));
        Assert.Equal("turn 29", File.ReadAllText(Previous));
        Assert.Equal(2, Directory.GetFiles(_folder).Length); // no part or temporary file left
        Assert.False(writer.Writing);
    }

    [Fact]
    public void AWorkerThatFallsBehind_WritesTheNewestTwoWaitingForTheFolder_InOrder()
    {
        var s = Snapshots(5);
        var worker = new HandWorker();
        var written = new List<AutosaveSnapshot>();
        var writer = HandRun(worker, written);

        foreach (var snapshot in s)
        {
            writer.Write(_folder, snapshot);
        }

        Assert.Equal([s[3], s[4]], writer.Waiting.Select(w => w.Snapshot));
        Assert.Equal(1, worker.Started); // started once, for the first
        Assert.True(writer.Writing);

        worker.Run();

        Assert.Equal([s[3], s[4]], written);
        Assert.False(writer.Writing);
        Assert.Empty(writer.Waiting);
    }

    [Fact]
    public void SnapshotsHandedWhileOneIsWritten_WaitBehindIt_AndOneWriteRunsAtATime()
    {
        var s = Snapshots(4);
        var worker = new HandWorker();
        var written = new List<AutosaveSnapshot>();
        AutosaveWriter writer = null!;
        var writing = 0;
        writer = HandRun(worker, written, snapshot =>
        {
            Assert.Equal(1, Interlocked.Increment(ref writing));
            if (snapshot == s[0])
            {
                writer.Write(_folder, s[1]); // the game goes on while the first is written
                writer.Write(_folder, s[2]);
                writer.Write(_folder, s[3]);
                Assert.Equal([s[2], s[3]], writer.Waiting.Select(w => w.Snapshot));
            }

            Interlocked.Decrement(ref writing);
        });

        writer.Write(_folder, s[0]);
        worker.Run();

        Assert.Equal([s[0], s[2], s[3]], written);
        Assert.Equal(1, worker.Started); // the snapshots handed meanwhile went to the running worker
        Assert.False(writer.Writing);
    }

    [Fact]
    public void EachFolderKeepsItsOwnNewestTwo_AndTheOrderTheyWereHanded()
    {
        var s = Snapshots(5);
        var other = Path.Combine(_folder, "other");
        var worker = new HandWorker();
        var writes = new List<(string Folder, AutosaveSnapshot Snapshot)>();
        var writer = new AutosaveWriter(start: worker.Keep, write: (folder, snapshot) => writes.Add((folder, snapshot)));

        writer.Write(_folder, s[0]);
        writer.Write(other, s[1]);
        writer.Write(_folder, s[2]);
        writer.Write(other, s[3]);
        writer.Write(_folder, s[4]);
        worker.Run();

        var (a, b) = (Path.GetFullPath(_folder), Path.GetFullPath(other));
        Assert.Equal([(b, s[1]), (a, s[2]), (b, s[3]), (a, s[4])], writes);
    }

    [Fact]
    public void WaitingForTheWrites_WritesWhatWaits_WhenTheWorkerHasNotBegun()
    {
        var s = Snapshots(2);
        var worker = new HandWorker();
        var written = new List<AutosaveSnapshot>();
        var writer = HandRun(worker, written);
        writer.Write(_folder, s[0]);
        writer.Write(_folder, s[1]);

        writer.WaitForWrites();

        Assert.Equal([s[0], s[1]], written);
        Assert.False(writer.Writing);
        worker.Run(); // the worker begins late and finds nothing to write
        Assert.Equal([s[0], s[1]], written);
    }

    [Fact]
    public async Task WaitingForTheWrites_WaitsForTheWriteRunning()
    {
        var cancel = TestContext.Current.CancellationToken;
        var s = Snapshots(1);
        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var done = false;
        var writer = new AutosaveWriter(write: (_, _) =>
        {
            entered.Set();
            release.Wait(cancel);
            Volatile.Write(ref done, true);
        });
        writer.Write(_folder, s[0]);
        entered.Wait(cancel);
        Assert.True(writer.Writing);

        var waited = Task.Run(
            () =>
            {
                writer.WaitForWrites();
                return Volatile.Read(ref done);
            },
            cancel);
        release.Set();

        Assert.True(await waited);
        Assert.False(writer.Writing);
    }

    [Fact]
    public void AWriteThatFails_IsToldToTheGameThread_AndTheWritesAfterItStillRun()
    {
        var s = Snapshots(2);
        var worker = new HandWorker();
        var written = new List<AutosaveSnapshot>();
        var writer = HandRun(worker, written, snapshot =>
        {
            if (snapshot == s[0])
            {
                throw new IOException("the disk is full");
            }
        });
        writer.Write(_folder, s[0]);
        writer.Write(_folder, s[1]);

        worker.Run();

        Assert.Equal([s[1]], written);
        Assert.True(writer.TryTakeFailure(out var failure));
        Assert.Equal("the disk is full", failure.Message);
        Assert.False(writer.TryTakeFailure(out _));
        Assert.False(writer.Writing);
    }

    [Fact]
    public void AFileThatCannotBeWritten_IsToldToTheGameThread_AndTheNextWriteStillGoesOut()
    {
        File.WriteAllText(_folder, "a file where the folder should be");
        var (session, initial) = NewGame();
        var writer = new AutosaveWriter();

        writer.Write(_folder, AutosaveSnapshot.Take(initial, session));
        writer.WaitForWrites();

        Assert.True(writer.TryTakeFailure(out var failure));
        Assert.IsAssignableFrom<IOException>(failure);
        Assert.False(writer.TryTakeFailure(out _));

        File.Delete(_folder);
        session.EndTurn();
        writer.Write(_folder, AutosaveSnapshot.Take(initial, session));
        writer.WaitForWrites();
        Assert.Equal(GameStateDigest.Compute(session.State), GameSaves.Load(Current).Record.FinalDigest);
        Assert.False(writer.TryTakeFailure(out _));
    }

    /// <summary>A worker run by hand: <see cref="Keep"/> is the writer's start, <see cref="Run"/> runs the work kept.</summary>
    private sealed class HandWorker
    {
        private Action? _work;

        public int Started { get; private set; }

        public void Keep(Action work)
        {
            _work = work;
            Started++;
        }

        public void Run() => _work!();
    }
}
