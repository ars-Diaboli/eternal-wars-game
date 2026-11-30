using System.Text;
using EternalWars.Core.Data.Maps;
using EternalWars.Core.Data.Records;
using EternalWars.Core.Domain.Game;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Data;

/// <summary>Autosaves written off the game's thread (P27): the same file, the slots turned in order, failures told to the game's thread.</summary>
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

    [Fact]
    public void TheSnapshot_IsTheFileTheAutosaveWrites()
    {
        var state = Create("A.B");
        var initial = MapConverter.ToDocument(state);
        var session = Start(state);
        session.EndTurn();

        var snapshot = GameSaves.AutosaveSnapshot(initial, session);
        var writer = new AutosaveWriter();
        writer.Write(_folder, snapshot);
        writer.WaitForWrites();

        Assert.Equal(snapshot, File.ReadAllBytes(Current));
        var (loaded, record) = GameSaves.Load(Current);
        Assert.Equal("Autosave", record.Save!.Name);
        Assert.Equal(GameStateDigest.Compute(session.State), GameStateDigest.Compute(loaded.State));
        Assert.False(writer.Writing);
        Assert.False(writer.TryTakeFailure(out _));
    }

    [Fact]
    public void WritesHandedInARow_AreWrittenInOrder_TheNewestCurrentAndTheOneBeforePrevious()
    {
        var writer = new AutosaveWriter();
        for (var turn = 1; turn <= 30; turn++)
        {
            writer.Write(_folder, Encoding.UTF8.GetBytes($"turn {turn}"));
        }

        writer.WaitForWrites();

        Assert.Equal("turn 30", File.ReadAllText(Current));
        Assert.Equal("turn 29", File.ReadAllText(Previous));
        Assert.Equal(2, Directory.GetFiles(_folder).Length); // no part or temporary file left
    }

    [Fact]
    public void AWriteThatFails_IsToldToTheGameThread_AndTheNextWriteStillGoesOut()
    {
        File.WriteAllText(_folder, "a file where the folder should be");
        var writer = new AutosaveWriter();

        writer.Write(_folder, [1]);
        writer.WaitForWrites();

        Assert.True(writer.TryTakeFailure(out var failure));
        Assert.IsAssignableFrom<IOException>(failure);
        Assert.False(writer.TryTakeFailure(out _));

        File.Delete(_folder);
        writer.Write(_folder, Encoding.UTF8.GetBytes("next"));
        writer.WaitForWrites();
        Assert.Equal("next", File.ReadAllText(Current));
        Assert.False(writer.TryTakeFailure(out _));
    }
}
