using System.Text.Json;
using EternalWars.Core.Domain.Achievements;

namespace EternalWars.Core.Data.Records;

/// <summary>
/// The person's records file (<c>records.json</c> in the user data folder; ADR-491): the lifetime statistics, the achievements unlocked and
/// the games counted. Per computer, not part of a save. A missing or unreadable file is empty records, so a broken file never stops the game;
/// an achievement id the game does not know (a newer game's) is kept as it is.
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
            var document = JsonSerializer.Deserialize<RecordsDocument>(json, JsonDefaults.Options);
            return document is null
                ? ProfileRecords.Empty
                : new(document.Statistics ?? LifetimeStatistics.None, document.Unlocked ?? new Dictionary<string, string>(), document.Counted ?? []);
        }
        catch (JsonException)
        {
            return ProfileRecords.Empty;
        }
    }

    private static class Document
    {
        public const int Version = 1;
    }

    private sealed record RecordsDocument(
        int FormatVersion, LifetimeStatistics? Statistics, IReadOnlyDictionary<string, string>? Unlocked, IReadOnlyList<string>? Counted);
}
