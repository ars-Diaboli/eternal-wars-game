using System.Globalization;
using System.Text.RegularExpressions;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Localisation;

namespace EternalWars.Core.Data.Records;

/// <summary>One line of the save menu or the replay list: the file, what it says, the name a save can be overwritten under, and whether it loads.</summary>
/// <param name="Path">The file.</param>
/// <param name="Label">What the list shows.</param>
/// <param name="Name">The save's name, to save over it; null for an autosave slot or an unreadable file.</param>
/// <param name="Loadable">The header version is supported and the label could be read; full compatibility is checked when opened.</param>
/// <param name="FormatVersion">The record header version, when read.</param>
/// <param name="Deletable">Whether this is not one of the protected autosave slots.</param>
public sealed record SaveSlotLine(string Path, string Label, string? Name, bool Loadable, int? FormatVersion = null, bool Deletable = true);

/// <summary>Compact columns for the record browsers and the complete text shown on selection or confirmation.</summary>
public sealed record RecordDetails(string Title, string Map, string Player, string Day, string Time, string Compatibility, string Preview);

/// <summary>Saved games and replays in words (ADR-058, ADR-101, ADR-679): the save menu's and the replay list's lines, the main menu's "Continue".</summary>
public static partial class SaveSlotText
{
    /// <summary>
    /// The lines for a folder's files (<see cref="GameSaves.List"/> or <see cref="GameSaves.ListReplays"/>), in their order; the save times in
    /// <paramref name="zone"/> (null: the computer's).
    /// </summary>
    public static List<SaveSlotLine> Lines(IReadOnlyList<SaveEntry> entries, TimeZoneInfo? zone = null) => entries
        .Select(e => e.Info is { } info
            ? new SaveSlotLine(e.Path, string.IsNullOrEmpty(info.Date)
                ? $"{info.Name}   {Texts.Shown(info.Map)}   ({LocalTime(info.SavedAt, zone)})" // a replay: no save label
                : Texts.Line(info.InBattle ? Texts.Key("save.line-battle") : Texts.Key("save.line"), ("name", Title(e.Path, info)), ("map", info.Map),
                    ("date", Day(info.Date)), ("player", info.Player), ("time", LocalTime(info.SavedAt, zone))),
                GameSaves.SlotOf(e.Path) is null ? info.Name : null,
                e.FormatVersion is null or >= 1 and <= GameRecordDocument.CurrentFormatVersion,
                e.FormatVersion,
                GameSaves.SlotOf(e.Path) is null)
            : new SaveSlotLine(e.Path, Texts.Line("save.line-unreadable", ("file", Path.GetFileName(e.Path)), ("error", e.Error)), null, false, e.FormatVersion, GameSaves.SlotOf(e.Path) is null))
        .ToList();

    /// <summary>Old replays may lack a day and player. A supported header still requires full playback verification.</summary>
    public static RecordDetails Details(SaveEntry entry, TimeZoneInfo? zone = null)
    {
        var unknown = Texts.Line("save.preview.unknown");
        if (entry.Info is not { } info)
        {
            var status = entry.FormatVersion is { } version
                ? Texts.Line("records.unsupported", ("version", version))
                : Texts.Line("records.unreadable");
            return new(Path.GetFileName(entry.Path), unknown, unknown, unknown, unknown, status,
                Texts.Line("save.preview.unreadable", ("error", entry.Error ?? unknown)));
        }

        var name = GameSaves.SlotOf(entry.Path) switch
        {
            AutosaveSlot.Current => Texts.Line("records.current"),
            AutosaveSlot.Previous => Texts.Line("records.previous"),
            _ => string.IsNullOrWhiteSpace(info.Name) ? Path.GetFileName(entry.Path) : info.Name,
        };
        var map = string.IsNullOrWhiteSpace(info.Map) ? unknown : Texts.Shown(info.Map);
        var player = string.IsNullOrWhiteSpace(info.Player) ? unknown : info.Player;
        var day = string.IsNullOrWhiteSpace(info.Date) ? unknown : Day(info.Date);
        var time = string.IsNullOrWhiteSpace(info.SavedAt) ? unknown : LocalTime(info.SavedAt, zone);
        var header = entry.FormatVersion switch
        {
            null => Texts.Line("save.compatibility.unknown"),
            < 1 or > GameRecordDocument.CurrentFormatVersion => Texts.Line("records.unsupported", ("version", entry.FormatVersion)),
            _ => Texts.Line("records.supported", ("version", entry.FormatVersion)),
        };
        var compatibility = entry.FormatVersion switch
        {
            null or < 1 => Texts.Line("save.compatibility.unknown"),
            > GameRecordDocument.CurrentFormatVersion => Texts.Line("save.compatibility.newer", ("version", entry.FormatVersion)),
            < GameRecordDocument.CurrentFormatVersion => Texts.Line("save.compatibility.legacy", ("version", entry.FormatVersion)),
            _ => Texts.Line("save.compatibility.current", ("version", entry.FormatVersion)),
        };
        var turn = Texts.Line("save.preview.detail", ("map", map), ("player", player), ("day", day));
        var file = Texts.Line("save.preview.file", ("time", time), ("compatibility", compatibility));
        var battle = info.InBattle ? "   ·   " + Texts.Line("save.preview.battle") : "";
        return new(name, map, player, day, time, header, $"{turn}{battle}\n{file}\n{Texts.Line("save.preview.header-only")}");
    }

    /// <summary>The main menu's "Continue" line for the latest readable save; null when there is none.</summary>
    public static string? Continue(SaveEntry? latest, TimeZoneInfo? zone = null) =>
        latest?.Info is { } info ? $"{Title(latest.Path, info)}, {Texts.Shown(info.Map)}, {Day(info.Date)} ({LocalTime(info.SavedAt, zone)})" : null;

    /// <summary>What Continue says of the newer saves it passed over (ADR-232): each one's title and why it did not load; empty for none.</summary>
    public static string Skipped(IReadOnlyList<SkippedSave> skipped) => string.Join(" ", skipped.Select(s =>
        Texts.Line("save.skipped", ("name", s.Entry.Info is { } info ? Title(s.Entry.Path, info) : Path.GetFileName(s.Entry.Path)), ("error", s.Error))));

    /// <summary>A save's title: what an autosave slot holds, else the name it was saved under.</summary>
    public static string Title(string path, SaveInfo info) => GameSaves.SlotOf(path) switch
    {
        AutosaveSlot.Current => Texts.Line("save.autosave-current"),
        AutosaveSlot.Previous => Texts.Line("save.autosave-previous"),
        _ => info.Name,
    };

    /// <summary>A header's day in the language chosen: it is kept in the words of <see cref="GameDate.ToString"/>, and other words stay as they are.</summary>
    private static string Day(string kept)
    {
        if (KeptDay().Match(kept) is not { Success: true } day)
        {
            return kept;
        }

        var (month, week) = (Number(1), Number(2));
        return Texts.Date(new GameDate(((((month - 1) * GameDate.WeeksPerMonth) + week - 1) * GameDate.DaysPerWeek) + Number(3)));

        int Number(int group) => int.Parse(day.Groups[group].ValueSpan, CultureInfo.InvariantCulture);
    }

    [GeneratedRegex("^Month ([1-9][0-9]{0,5}), Week ([1-4]), Day ([1-7])$")]
    private static partial Regex KeptDay();

    /// <summary>An ISO 8601 time as <c>yyyy-MM-dd HH:mm</c> in <paramref name="zone"/> (null: the computer's); the text as it is when it does not parse.</summary>
    public static string LocalTime(string iso, TimeZoneInfo? zone = null) =>
        DateTimeOffset.TryParse(iso, CultureInfo.InvariantCulture, DateTimeStyles.None, out var time)
            ? (zone is null ? time.ToLocalTime() : TimeZoneInfo.ConvertTime(time, zone)).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)
            : iso;

    /// <summary>The status line after loading <paramref name="path"/>: the save's name, and for a random map its template, size and seed.</summary>
    public static string Loaded(string path, GameRecordDocument record)
    {
        var name = record.Save?.Name ?? Path.GetFileNameWithoutExtension(path);
        return record.Generated is { } generated
            ? Texts.Line("save.loaded-random", ("name", name), ("template", generated.Template), ("size", generated.Size), ("seed", generated.Seed),
                ("warning", generated.VersionWarning()))
            : Texts.Line("save.loaded", ("name", name));
    }
}
