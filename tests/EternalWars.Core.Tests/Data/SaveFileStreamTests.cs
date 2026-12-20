using System.Text;
using System.Text.Json;
using EternalWars.Core.Data.Maps;
using EternalWars.Core.Data.Records;
using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Game;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Data;

/// <summary>Saves written straight to a file stream, and save lists read from the label only (ADR-224).</summary>
public sealed class SaveFileStreamTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "ew-save-stream-" + Guid.NewGuid().ToString("N"));

    public SaveFileStreamTests() => Directory.CreateDirectory(_folder);

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    private static (GameSession Session, MapDocument Initial) NewGame()
    {
        var state = Create("A.B", "...");
        state.GetHero(A).Army.Set(0, new CreatureStack(BuiltInCreatures.Champion, 10));
        var initial = MapConverter.ToDocument(state);
        return (Start(state, revealAll: false), initial);
    }

    private static GameRecordDocument SavedRecord(string name = "evening")
    {
        var (session, initial) = NewGame();
        session.Step(A, Direction.East);
        session.EndTurn();
        return GameReplay.Record(initial, session, name);
    }

    /// <summary>A record of <paramref name="commands"/> end-turn commands: several megabytes, its label before the command log.</summary>
    private static GameRecordDocument LargeRecord(int commands) => SavedRecord() with
    {
        Commands = [.. Enumerable.Range(0, commands).Select(i => new EndTurnCommand(new PlayerId(i % 2)))],
    };

    [Fact]
    public void Save_WritesTheBytesOfTheSerializedText()
    {
        var record = SavedRecord();
        var path = Path.Combine(_folder, "a" + GameRecordSerializer.SaveExtension);

        GameRecordSerializer.Save(record, path);

        // The bytes File.WriteAllText wrote before (UTF-8, no byte order mark).
        Assert.Equal(new UTF8Encoding(encoderShouldEmitUTF8Identifier: false).GetBytes(GameRecordSerializer.Serialize(record)), File.ReadAllBytes(path));
    }

    /// <summary>A command the record format does not know, so writing a record that holds it fails part way.</summary>
    private sealed record UnlistedCommand(PlayerId Player) : GameCommand(Player);

    [Fact]
    public void ASaveThatFailsPartWay_LeavesTheFileAtItsPathAsItWas()
    {
        var path = Path.Combine(_folder, "kept" + GameRecordSerializer.SaveExtension);
        GameRecordSerializer.Save(SavedRecord(), path);
        var before = File.ReadAllBytes(path);
        var broken = LargeRecord(20_000) with { Commands = [.. LargeRecord(20_000).Commands, new UnlistedCommand(new PlayerId(0))] };

        Assert.ThrowsAny<NotSupportedException>(() => GameRecordSerializer.Save(broken, path));

        Assert.Equal(before, File.ReadAllBytes(path));
        Assert.Equal([path], Directory.GetFiles(_folder));
    }

    [Fact]
    public void Autosave_WritesTheSameFileAsSerializingItsRecord()
    {
        var (session, initial) = NewGame();
        session.EndTurn();
        GameSaves.Autosave(_folder, initial, session);
        var path = GameSaves.PathFor(_folder, GameSaves.AutosaveCurrentName);

        var bytes = File.ReadAllBytes(path);

        Assert.Equal(Encoding.UTF8.GetBytes(GameRecordSerializer.Serialize(GameRecordSerializer.Load(path))), bytes);
        Assert.Empty(Directory.GetFiles(_folder, "*.tmp"));
    }

    [Fact]
    public void ALargeSave_IsWrittenAndListedWhole()
    {
        var record = LargeRecord(100_000);
        var path = GameSaves.SaveRecord(_folder, "large", record);

        Assert.True(new FileInfo(path).Length > 2_000_000);
        Assert.Equal(Encoding.UTF8.GetBytes(GameRecordSerializer.Serialize(record)), File.ReadAllBytes(path));
        Assert.Equal(100_000, GameRecordSerializer.Load(path).Commands.Count);
        Assert.Equal(record.Save, Assert.Single(GameSaves.List(_folder)).Info);
    }

    [Theory]
    [InlineData("utf8")]
    [InlineData("bom")]
    [InlineData("utf16")]
    [InlineData("brokenUtf8")]
    public void Load_ReadsTheBytesOnce_AsTheTextOfTheFileReads(string encoding)
    {
        var text = GameRecordSerializer.Serialize(SavedRecord());
        var utf8 = Encoding.UTF8.GetBytes(text);
        var at = text.IndexOf("\"evening\"", StringComparison.Ordinal) + 2;
        var path = Path.Combine(_folder, "a" + GameRecordSerializer.SaveExtension);
        File.WriteAllBytes(path, encoding switch
        {
            "bom" => [.. Encoding.UTF8.GetPreamble(), .. utf8],
            "utf16" => [.. Encoding.Unicode.GetPreamble(), .. Encoding.Unicode.GetBytes(text)],
            "brokenUtf8" => [.. utf8[..at], 0xC3, 0x28, .. utf8[at..]],
            _ => utf8,
        });

        var loaded = GameRecordSerializer.Load(path);

        Assert.Equal(GameRecordSerializer.Serialize(GameRecordSerializer.Deserialize(File.ReadAllText(path))), GameRecordSerializer.Serialize(loaded));
        Assert.Equal(encoding == "brokenUtf8" ? "e\uFFFD(vening" : "evening", loaded.Save!.Name);
    }

    [Theory]
    [InlineData("trailing", "'x' is invalid after a single JSON value")]
    [InlineData("cutWithAnOldMap", "Expected depth to be zero")]
    [InlineData("empty", "does not contain any JSON tokens")]
    public void Load_ABrokenRecord_IsRefusedByTheJsonReader(string damage, string error)
    {
        var text = GameRecordSerializer.Serialize(SavedRecord());
        var path = Path.Combine(_folder, "a" + GameRecordSerializer.SaveExtension);
        File.WriteAllText(path, damage switch
        {
            "trailing" => text + "x",
            "cutWithAnOldMap" => text.Replace("\"map\": {", "\"map\": {\"formatVersion\": 1,", StringComparison.Ordinal)[..^2],
            _ => "",
        });

        Assert.Contains(error, Assert.Throws<JsonException>(() => GameRecordSerializer.Load(path)).Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(16)]
    [InlineData(17)]
    [InlineData(100)]
    [InlineData(4096)]
    public void ReadLabel_CutByAnyBufferSize_GivesTheRecordsLabel(int bufferSize)
    {
        var record = LargeRecord(300) with { Generated = GenerationInfo.Of("Duel", 72, 9, 0) };
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(GameRecordSerializer.Serialize(record)));

        var label = GameRecordLabel.Read(stream, bufferSize);

        Assert.Equal(record.Save, label.Save);
        Assert.Equal(record.Map.Name, label.MapName);
        Assert.True(stream.Position < stream.Length / 2);
    }

    [Fact]
    public void ReadLabel_AReplaySummaryProvidesItsPreviewBeforeTheCommandLog()
    {
        var (session, initial) = NewGame();
        var record = GameReplay.Record(initial, session) with
        {
            Commands = [.. Enumerable.Range(0, 100_000).Select(i => new EndTurnCommand(new PlayerId(i % 2)))],
        };
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(GameRecordSerializer.Serialize(record)));

        var label = GameRecordLabel.Read(stream, 17);

        Assert.Equal(record.Replay, label.Replay);
        Assert.Equal(record.Replay!.Map, label.MapName);
        Assert.True(stream.Position < stream.Length / 2);
    }

    [Fact]
    public void List_ASaveWhoseCommandsAreDamaged_StillListsFromItsLabel()
    {
        var path = GameSaves.SaveRecord(_folder, "damaged", SavedRecord("damaged"));
        File.WriteAllText(path, File.ReadAllText(path).Replace("\"type\": \"step\"", "\"type\": \"no-such-command\"", StringComparison.Ordinal));
        Assert.ThrowsAny<Exception>(() => GameRecordSerializer.Load(path));

        var entry = Assert.Single(GameSaves.List(_folder));

        Assert.Null(entry.Error);
        Assert.Equal("damaged", entry.Info!.Name);
        Assert.True(SaveSlotText.Lines([entry])[0].Loadable);
    }

    [Fact]
    public void List_ASaveCutOffAfterItsLabel_StillLists()
    {
        var record = SavedRecord("cut") with { Generated = GenerationInfo.Of("Duel", 72, 9, 0) };
        var text = GameRecordSerializer.Serialize(record);
        var path = GameSaves.PathFor(_folder, "cut");
        File.WriteAllText(path, text[..(text.IndexOf("\"generated\"", StringComparison.Ordinal) + 5)]);

        Assert.Equal(record.Save, Assert.Single(GameSaves.List(_folder)).Info);
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("{ \"map\": { \"name\": \"x\" }, \"commands\": [ { ")]
    [InlineData("{ \"map\": { \"name\": \"x\" }, \"commands\": [] ] }")]
    public void List_AFileWhoseLabelCannotBeRead_IsListedWithItsError(string text)
    {
        File.WriteAllText(GameSaves.PathFor(_folder, "broken"), text);

        var entry = Assert.Single(GameSaves.List(_folder));

        Assert.Null(entry.Info);
        Assert.False(string.IsNullOrEmpty(entry.Error));
        Assert.Contains("unreadable", SaveSlotText.Lines([entry])[0].Label, StringComparison.Ordinal);
    }

    [Fact]
    public void List_AnOldSaveWithoutALabel_ShowsItsFileNameAndMap()
    {
        // A version 1 record: no save label, a version 1 map, a byte order mark.
        var map = File.ReadAllText(Path.Combine(Pinned.Folder(), "FormatSamples", "v01.ewmap.json"));
        var path = GameSaves.PathFor(_folder, "old");
        File.WriteAllText(path, $"{{ \"formatVersion\": 1, \"map\": {map}, \"options\": {{ \"seed\": 3 }}, \"commands\": [] }}", new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));

        var info = Assert.Single(GameSaves.List(_folder)).Info!;

        Assert.Equal("old", info.Name);
        Assert.Equal("Version 1 sample", info.Map);
        Assert.Equal(GameRecordSerializer.Load(path).Map.Name, info.Map);
    }

    [Fact]
    public void ListReplays_NamesAReplayByItsFileAndMap()
    {
        var (session, initial) = NewGame();
        var saved = GameSaves.SaveReplay(_folder, "final", initial, session);
        Assert.Equal(saved, GameSaves.ReplayPathFor(_folder, " final. "));

        var entry = Assert.Single(GameSaves.ListReplays(_folder));
        var info = entry.Info!;

        Assert.Equal("final", info.Name);
        Assert.Equal(initial.Name, info.Map);
        Assert.Equal(session.State.Date.ToString(), info.Date);
        Assert.Equal(session.State.CurrentPlayer.Name, info.Player);
        Assert.NotEmpty(info.SavedAt);
        Assert.Equal(GameRecordDocument.CurrentFormatVersion, entry.FormatVersion);
        Assert.Null(GameRecordSerializer.Load(entry.Path).Save); // a replay still has no save label
    }

    [Fact]
    public void ListReplays_AnOlderRecordWithoutASummaryUsesItsMapAndFileTime()
    {
        var (session, initial) = NewGame();
        var path = Path.Combine(_folder, "old" + GameRecordSerializer.FileExtension);
        GameRecordSerializer.Save(GameReplay.Record(initial, session) with { FormatVersion = 8, Replay = null }, path);

        var entry = Assert.Single(GameSaves.ListReplays(_folder));

        Assert.Equal("old", entry.Info!.Name);
        Assert.Equal(initial.Name, entry.Info.Map);
        Assert.Empty(entry.Info.Date);
        Assert.Empty(entry.Info.Player);
        Assert.NotEmpty(entry.Info.SavedAt);
        Assert.Equal(8, entry.FormatVersion);
        Assert.True(SaveSlotText.Lines([entry]).Single().Loadable);
    }

    [Fact]
    public void SaveReplayRecord_UsesTheNewReplayTimeInsteadOfTheSourceSaveTime()
    {
        var record = SavedRecord();
        var oldSave = record.Save! with { SavedAt = "2001-01-01T00:00:00.0000000+00:00" };
        GameSaves.SaveReplayRecord(_folder, "from-old-save", record with { Save = oldSave, Replay = null });

        var info = Assert.Single(GameSaves.ListReplays(_folder)).Info!;

        Assert.NotEqual(oldSave.SavedAt, info.SavedAt);
        Assert.Equal(oldSave.Date, info.Date);
        Assert.Equal(oldSave.Player, info.Player);
        Assert.Equal(oldSave.Map, info.Map);
    }

    [Fact]
    public void List_ARecordWithANewerHeaderVersion_RemainsVisibleButCannotBeLoaded()
    {
        var record = SavedRecord("future");
        var text = GameRecordSerializer.Serialize(record).Replace(
            $"\"formatVersion\": {GameRecordDocument.CurrentFormatVersion}", "\"formatVersion\": 99", StringComparison.Ordinal);
        File.WriteAllText(GameSaves.PathFor(_folder, "future"), text);

        var entry = Assert.Single(GameSaves.List(_folder));
        var line = Assert.Single(SaveSlotText.Lines([entry]));

        Assert.Null(entry.Info);
        Assert.Contains("newer", entry.Error, StringComparison.OrdinalIgnoreCase);
        Assert.False(line.Loadable);
        Assert.Equal(99, line.FormatVersion);
    }

    [Fact]
    public void Delete_RefusesToRemoveEitherAutosaveSlot()
    {
        var paths = new[]
        {
            GameSaves.PathFor(_folder, GameSaves.AutosaveCurrentName),
            GameSaves.PathFor(_folder, GameSaves.AutosavePreviousName),
        };
        foreach (var path in paths)
        {
            GameRecordSerializer.Save(SavedRecord(), path);
        }

        foreach (var path in paths)
        {
            Assert.Throws<ArgumentException>(() => GameSaves.Delete(path));
            Assert.True(File.Exists(path));
        }
    }
}
