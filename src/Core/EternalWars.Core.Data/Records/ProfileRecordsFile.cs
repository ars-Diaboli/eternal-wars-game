using System.Text.Json;
using EternalWars.Core.Domain.Achievements;

namespace EternalWars.Core.Data.Records;

/// <summary>
/// The person's records file (<c>records.json</c> in the user data folder; ADR-491): the lifetime statistics, the achievements unlocked and
/// the games counted. Per computer, not part of a save. A missing or unreadable file shows as empty records, so a broken file never stops the
/// game; an achievement id the game does not know (a newer game's) is kept as it is. A game's result is added only to a file read whole
/// (<see cref="LoadToUpdate"/>): one that cannot be read now (locked) or is a newer game's is left alone, and a corrupt one is kept beside it
/// (<c>records.json.bak</c>, then <c>.bak2</c> …) before the records start again, so nothing is lost by writing over it.
/// </summary>
public static class ProfileRecordsFile
{
    public const string FileName = "records.json";

    public static ProfileRecords Load(string path)
    {
        try
        {
            return File.Exists(path) ? Read(File.ReadAllText(path)) : ProfileRecords.Empty;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return ProfileRecords.Empty;
        }
    }

    /// <summary>
    /// The records to add a game to, or null when the file must not be written now: it cannot be read (locked by another program) or a newer
    /// game wrote it. A corrupt file is moved aside first and the records start empty.
    /// </summary>
    public static ProfileRecords? LoadToUpdate(string path)
    {
        string json;
        try
        {
            if (!File.Exists(path))
            {
                return ProfileRecords.Empty;
            }

            json = File.ReadAllText(path);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }

        RecordsDocument? document;
        try
        {
            document = JsonSerializer.Deserialize<RecordsDocument>(json, JsonDefaults.Options);
        }
        catch (JsonException)
        {
            return MoveAside(path) ? ProfileRecords.Empty : null;
        }

        return document is { FormatVersion: > Document.Version } ? null : Of(document);
    }

    public static void Save(string path, ProfileRecords records)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        AtomicFile.WriteAllText(path, Write(records));
    }

    public static string Write(ProfileRecords records) =>
        JsonSerializer.Serialize(new RecordsDocument(Document.Version, records.Statistics, records.Unlocked, records.Counted), JsonDefaults.Options);

    /// <summary>The records in <paramref name="json"/>; what is missing or cannot be read is empty.</summary>
    public static ProfileRecords Read(string json)
    {
        try
        {
            return Of(JsonSerializer.Deserialize<RecordsDocument>(json, JsonDefaults.Options));
        }
        catch (JsonException)
        {
            return ProfileRecords.Empty;
        }
    }

    private static ProfileRecords Of(RecordsDocument? document) => document is null
        ? ProfileRecords.Empty
        : new(document.Statistics ?? LifetimeStatistics.None, document.Unlocked ?? new Dictionary<string, string>(), document.Counted ?? []);

    /// <summary>Moves a corrupt file to the first free <c>.bak</c> name beside it; false when it cannot be moved.</summary>
    private static bool MoveAside(string path)
    {
        try
        {
            var backup = path + ".bak";
            for (var n = 2; File.Exists(backup); n++)
            {
                backup = $"{path}.bak{n}";
            }

            File.Move(path, backup);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static class Document
    {
        public const int Version = 1;
    }

    private sealed record RecordsDocument(
        int FormatVersion, LifetimeStatistics? Statistics, IReadOnlyDictionary<string, string>? Unlocked, IReadOnlyList<string>? Counted);
}
