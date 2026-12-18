using System.Globalization;
using System.Text.Json;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Common;

namespace EternalWars.Core.Data.Records;

/// <summary>The two ranking tables (ADR-101): random maps, and the maps shipped with the game together with the maps made in the editor.</summary>
public enum RankingTable
{
    RandomMaps,
    Maps,
}

/// <summary>One row of a ranking table (ADR-101, FLOW-4 g).</summary>
/// <param name="Player">The name the winner gave on the victory screen.</param>
/// <param name="Faction">The town type the winner started with.</param>
/// <param name="Map">The map's name.</param>
/// <param name="Template">The template of a random map; null for a hand-made map.</param>
/// <param name="Size">The size of a random map.</param>
/// <param name="Custom">A map made in the editor, not shipped with the game (the maps table only).</param>
/// <param name="Difficulty">The difficulty the score counted.</param>
/// <param name="TurnTimerMinutes">The game's turn timer; null is off.</param>
/// <param name="Days">The day the game was won.</param>
/// <param name="Score">The points.</param>
/// <param name="Title">The rank title: the creature's name.</param>
/// <param name="Date">When the game was won, UTC, ISO 8601.</param>
/// <param name="Replay">The game's record, relative to the ranking folder (<see cref="RankingFile.ReplayFolder"/>).</param>
public sealed record RankingEntry(
    string Player,
    Domain.Common.TownTypeId Faction,
    string Map,
    string? Template,
    int? Size,
    bool Custom,
    Difficulty Difficulty,
    int? TurnTimerMinutes,
    int Days,
    int Score,
    string Title,
    string Date,
    string? Replay = null);

/// <summary>Both ranking tables, best first.</summary>
public sealed record Ranking(IReadOnlyList<RankingEntry> RandomMaps, IReadOnlyList<RankingEntry> Maps)
{
    /// <summary>The file's format: 2 names the difficulty HoMM3's way (ADR-225); a file without a version is 1, its names one step lower.</summary>
    public const int CurrentFormatVersion = 2;

    public static Ranking Empty { get; } = new([], []);

    /// <summary>Written first in the file; a file read through <see cref="RankingFile.Read"/> is upgraded to the current one.</summary>
    [System.Text.Json.Serialization.JsonPropertyOrder(-1)]
    public int FormatVersion { get; init; } = CurrentFormatVersion;

    public IReadOnlyList<RankingEntry> this[RankingTable table] => table == RankingTable.RandomMaps ? RandomMaps : Maps;

    public Ranking With(RankingTable table, IReadOnlyList<RankingEntry> rows) =>
        table == RankingTable.RandomMaps ? this with { RandomMaps = rows } : this with { Maps = rows };
}

/// <summary>A row a won game added: which table and where (0 is the best), for the victory screen to highlight.</summary>
public sealed record RankingPlace(RankingTable Table, int Row, RankingEntry Entry);

/// <summary>
/// The ranking tables (ADR-101, FLOW-4): <c>ranking.json</c> in the user data folder, kept per computer, the best <see cref="MaxRows"/> games
/// per table. Each row keeps its game's record in <see cref="ReplayFolder"/> (a game with several human winners shares one file), so "Save
/// replay" can copy it out later; a record no row names any more is deleted. A missing or unreadable file is an empty ranking.
/// </summary>
public static class RankingFile
{
    public const string FileName = "ranking.json";

    public const string ReplayFolder = "ranking";

    public const int MaxRows = 20;

    public static Ranking Load(string path)
    {
        try
        {
            return File.Exists(path) ? Read(File.ReadAllText(path)) : Ranking.Empty;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return Ranking.Empty;
        }
    }

    private static Ranking? LoadToUpdate(string path)
    {
        try
        {
            try
            {
                return Parse(File.ReadAllText(path), updating: true);
            }
            catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
            {
                return Ranking.Empty;
            }
            catch (Exception e) when (e is JsonException or ArgumentException)
            {
                File.Move(path, $"{path}.{Guid.NewGuid():N}.corrupt");
                return Ranking.Empty;
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    public static void Save(string path, Ranking ranking)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        AtomicFile.WriteAllText(path, Write(ranking));
    }

    public static string Write(Ranking ranking) => JsonSerializer.Serialize(ranking, JsonDefaults.Options);

    private static readonly string[] MapTables = ["randomMaps", "maps"];

    /// <summary>
    /// The ranking in <paramref name="json"/>; an unreadable text is an empty ranking. A file before format 2 has its rows' difficulty names moved
    /// up one (ADR-225).
    /// </summary>
    public static Ranking Read(string json) => Parse(json, updating: false) ?? Ranking.Empty;

    private static Ranking? Parse(string json, bool updating)
    {
        try
        {
            if (System.Text.Json.Nodes.JsonNode.Parse(json, new System.Text.Json.Nodes.JsonNodeOptions { PropertyNameCaseInsensitive = true })
                is not System.Text.Json.Nodes.JsonObject root)
            {
                throw new JsonException("Invalid ranking.");
            }

            if (updating && root["formatVersion"] is System.Text.Json.Nodes.JsonValue version
                && version.TryGetValue<long>(out var number) && number > Ranking.CurrentFormatVersion)
            {
                return null;
            }

            if (root["formatVersion"] is null)
            {
                foreach (var row in MapTables.SelectMany(t => root[t] as System.Text.Json.Nodes.JsonArray ?? [])
                    .OfType<System.Text.Json.Nodes.JsonObject>())
                {
                    DifficultyNames.Upgrade(row, "difficulty");
                }
            }

            var read = root.Deserialize<Ranking>(JsonDefaults.Options);
            if (read is null || (updating && (read.Maps is null || read.RandomMaps is null)))
            {
                throw new JsonException("Incomplete ranking.");
            }

            return updating && read.FormatVersion > Ranking.CurrentFormatVersion ? null : new Ranking([.. (read.RandomMaps ?? []).OfType<RankingEntry>()], [.. (read.Maps ?? []).OfType<RankingEntry>()]); // a damaged row is left out
        }
        catch (Exception e) when (!updating && e is JsonException or ArgumentException)
        {
            return Ranking.Empty;
        }
    }

    /// <summary>The table a game goes into: random maps when it was generated, the maps table otherwise.</summary>
    public static RankingTable TableOf(GameRecordDocument record) => record.Generated is null ? RankingTable.Maps : RankingTable.RandomMaps;

    /// <summary>
    /// The rows of a finished game, one per human winner (<see cref="ScoreRules.Scores"/>); none for a game that does not score.
    /// <paramref name="names"/> gives each winner's name (the victory screen asks; default: the player's name); <paramref name="custom"/> marks a
    /// hand-made map that was not shipped with the game.
    /// </summary>
    public static IReadOnlyList<RankingEntry> Entries(
        GameRecordDocument record, GameState finished, bool custom, DateTimeOffset when, Func<PlayerId, string>? names = null)
    {
        var date = when.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture);
        return ScoreRules.Scores(finished)
            .Select(s => new RankingEntry(
                names?.Invoke(s.Player) ?? finished.GetPlayer(s.Player).Name,
                s.Faction,
                record.Map.Name,
                record.Generated?.Template,
                record.Generated?.Size,
                custom && record.Generated is null,
                s.Difficulty,
                s.TurnTimerMinutes,
                s.Days,
                s.Score,
                finished.Creatures.TryGet(s.Title, out var creature) ? creature.Name : s.Title,
                date))
            .ToList();
    }

    /// <summary>
    /// Puts <paramref name="entry"/> into the table below the rows with the same or a higher score and keeps the best <see cref="MaxRows"/>.
    /// The row it got, or null when it did not make the table.
    /// </summary>
    public static (Ranking Ranking, int? Row) Insert(Ranking ranking, RankingTable table, RankingEntry entry)
    {
        var rows = ranking[table].ToList();
        var row = rows.TakeWhile(r => r.Score >= entry.Score).Count();
        if (row >= MaxRows)
        {
            return (ranking, null);
        }

        rows.Insert(row, entry);
        return (ranking.With(table, rows.Take(MaxRows).ToList()), row);
    }

    /// <summary>
    /// Adds a finished game to the ranking in <paramref name="folder"/> (the user data folder): its rows (<see cref="Entries"/>), the game's
    /// record when a row made the table, and the deletion of the records no row names any more. The places it got, best first; empty when the
    /// game does not score or no row made the table.
    /// </summary>
    public static IReadOnlyList<RankingPlace> AddGame(
        string folder, GameRecordDocument record, GameState finished, bool custom, DateTimeOffset when, Func<PlayerId, string>? names = null)
    {
        var entries = Entries(record, finished, custom, when, names);
        if (entries.Count == 0)
        {
            return [];
        }

        var path = Path.Combine(folder, FileName);
        if (LoadToUpdate(path) is not { } before)
        {
            return [];
        }
        var table = TableOf(record);
        var replay = $"{ReplayFolder}/{Guid.NewGuid():N}{GameRecordSerializer.FileExtension}";
        var ranking = before;
        foreach (var entry in entries)
        {
            ranking = Insert(ranking, table, entry with { Replay = replay }).Ranking;
        }

        var places = ranking[table].Select((e, row) => (e, row)).Where(r => r.e.Replay == replay)
            .Select(r => new RankingPlace(table, r.row, r.e)).ToList();
        if (places.Count == 0)
        {
            return [];
        }

        var replayPath = Path.Combine(folder, replay);
        Directory.CreateDirectory(Path.GetDirectoryName(replayPath)!);
        GameRecordSerializer.Save(record, replayPath);
        Save(path, ranking);
        DeleteUnused(folder, before, ranking);
        return places;
    }

    /// <summary>
    /// The full path of a row's record, or null when it has none. The file names it: a record is a plain file name in <see cref="ReplayFolder"/>
    /// (ADR-526), so a row naming anything else (another folder, a share, a device) has none.
    /// </summary>
    public static string? ReplayPath(string folder, RankingEntry entry) => entry.Replay is { } replay ? RecordPath(folder, replay) : null;

    private static string? RecordPath(string folder, string replay) =>
        replay.StartsWith(ReplayFolder + "/", StringComparison.Ordinal) ? SafePath.Child(Path.Combine(folder, ReplayFolder), replay[(ReplayFolder.Length + 1)..]) : null;

    private static void DeleteUnused(string folder, Ranking before, Ranking after)
    {
        var kept = after.RandomMaps.Concat(after.Maps).Select(e => e.Replay).ToHashSet();
        foreach (var replay in before.RandomMaps.Concat(before.Maps).Select(e => e.Replay).OfType<string>().Distinct().Where(r => !kept.Contains(r)))
        {
            if (RecordPath(folder, replay) is not { } path)
            {
                continue; // a row of a damaged or planted file naming another file: never deleted
            }

            try
            {
                File.Delete(path);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                // A record left behind takes some disk space and nothing else.
            }
        }
    }
}
