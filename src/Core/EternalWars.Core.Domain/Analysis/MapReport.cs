using System.Globalization;
using System.Text;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;

namespace EternalWars.Core.Domain.Analysis;

/// <summary>The fairness numbers as a table (<see cref="MapReport.Table"/>): a header per column and a row of texts per start.</summary>
public sealed record FairnessTable(IReadOnlyList<string> Headers, IReadOnlyList<IReadOnlyList<string>> Rows);

/// <summary>
/// The map report (EDIT-9, ADR-266): the fairness numbers of <see cref="MapAnalysis.Fairness"/> as a table, which the editor's Fairness panel
/// shows, and the whole report as Markdown (<see cref="Markdown"/>) with the map's problems, which File → Export writes.
/// </summary>
public static class MapReport
{
    /// <summary>What a number the analysis could not find reads as: nothing of the kind is reached from the start.</summary>
    public const string NoneReached = "—";

    /// <summary>
    /// One row per start: the player, the start tile, the days to the nearest town, mine of each resource the map has and resource provider,
    /// the treasure and the guards within <see cref="MapAnalysis.NearDays"/> and <see cref="MapAnalysis.FarDays"/> days, and the mines within
    /// <see cref="MapAnalysis.NearDays"/> days (the start town's surroundings).
    /// </summary>
    public static FairnessTable Table(GameState state, FairnessAnalysis fairness)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(fairness);
        var resources = fairness.Starts.SelectMany(s => s.DaysToMine.Keys).Distinct().Order().ToList();
        var headers = new List<string> { Texts.Line("analysis.table.player"), Texts.Line("analysis.table.start"), Texts.Line("analysis.table.town") };
        headers.AddRange(resources.Select(r => Texts.Line("analysis.table.mine", ("resource", r))));
        headers.AddRange([Texts.Line("analysis.table.provider"), Texts.Line("analysis.table.treasure", ("days", MapAnalysis.NearDays)),
            Texts.Line("analysis.table.treasure", ("days", MapAnalysis.FarDays)), Texts.Line("analysis.table.guards", ("days", MapAnalysis.NearDays)),
            Texts.Line("analysis.table.guards", ("days", MapAnalysis.FarDays)), Texts.Line("analysis.table.mines", ("days", MapAnalysis.NearDays))]);

        var rows = fairness.Starts.Select(s =>
        {
            var row = new List<string> { PlayerName(state, s), Texts.Position(s.Start), Days(s.DaysToTown) };
            row.AddRange(resources.Select(r => Days(s.DaysToMine.GetValueOrDefault(r))));
            var mines = s.MinesWithin3.Where(m => m.Value > 0).OrderBy(m => m.Key).Select(m => Texts.Line("analysis.table.mine-count", ("resource", m.Key), ("number", m.Value))).ToList();
            row.AddRange([Days(s.DaysToProvider), Number(s.TreasureWithin3), Number(s.TreasureWithin7), Number(s.GuardsWithin3), Number(s.GuardsWithin7),
                mines.Count == 0 ? Texts.Line("analysis.table.no-mines") : string.Join(", ", mines)]);
            return (IReadOnlyList<string>)row;
        }).ToList();
        return new FairnessTable(headers, rows);
    }

    /// <summary>
    /// The report as Markdown: the map's name and size, its problems (<paramref name="issues"/>, errors first, in the validator's order), the
    /// fairness table and its warnings. The numbers' units and ranges are explained under the table.
    /// </summary>
    public static string Markdown(GameState state, FairnessAnalysis fairness, IReadOnlyList<MapIssue> issues)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(fairness);
        ArgumentNullException.ThrowIfNull(issues);
        var map = state.Map;
        var text = new StringBuilder();
        text.Append(CultureInfo.InvariantCulture, $"# {Texts.Line("analysis.report.title", ("map", Line(map.Name)))}\n\n");
        text.Append(CultureInfo.InvariantCulture, $"{Texts.Line("analysis.report.size", ("width", map.Width), ("height", map.Height),
            ("levels", Texts.Plural("analysis.report.levels", map.Levels)), ("players", Texts.Plural("analysis.report.players", state.Players.Count)))}\n\n");

        var errors = issues.Count(i => i.Severity == IssueSeverity.Error);
        text.Append(CultureInfo.InvariantCulture, $"## {Texts.Line("analysis.report.problems")}\n\n");
        if (issues.Count == 0)
        {
            text.Append(CultureInfo.InvariantCulture, $"{Texts.Line("editor.problems.none")}\n\n");
        }
        else
        {
            text.Append(CultureInfo.InvariantCulture, $"{Texts.Line("analysis.report.counts",
                ("errors", Texts.Plural("analysis.report.errors", errors)), ("warnings", Texts.Plural("analysis.report.warnings", issues.Count - errors)))}\n\n");
            foreach (var issue in issues.OrderBy(i => i.Severity == IssueSeverity.Error ? 0 : 1))
            {
                var where = issue.Position is { } p ? $" {Texts.Position(p)}" : "";
                var fix = issue.Fix is { } f ? " " + Texts.Line("analysis.report.fix", ("fix", Line(f.Text))) : "";
                text.Append(CultureInfo.InvariantCulture, $"- **{issue.Severity.Name()}** ({issue.Kind.Name()}): {Line(issue.Message)}{where}{fix}\n");
            }

            text.Append('\n');
        }

        text.Append(CultureInfo.InvariantCulture, $"## {Texts.Line("analysis.report.fairness")}\n\n");
        if (fairness.Starts.Count == 0)
        {
            text.Append(CultureInfo.InvariantCulture, $"{Texts.Line("editor.fairness.no-start")}\n");
            return text.ToString();
        }

        var table = Table(state, fairness);
        text.Append(CultureInfo.InvariantCulture, $"| {string.Join(" | ", table.Headers.Select(Cell))} |\n");
        text.Append(CultureInfo.InvariantCulture, $"|{string.Concat(table.Headers.Select(_ => " --- |"))}\n");
        foreach (var row in table.Rows)
        {
            text.Append(CultureInfo.InvariantCulture, $"| {string.Join(" | ", row.Select(Cell))} |\n");
        }

        text.Append(CultureInfo.InvariantCulture, $"\n{Legend}\n\n");
        text.Append(CultureInfo.InvariantCulture, $"### {Texts.Line("editor.fairness.warnings")}\n\n");
        if (fairness.Warnings.Count == 0)
        {
            text.Append(fairness.Starts.Count == 1
                ? $"{Texts.Line("editor.fairness.one-start")}\n"
                : $"{Texts.Line("analysis.report.no-warning", ("percent", MapAnalysis.WarningPercent))}\n");
        }
        else
        {
            foreach (var warning in fairness.Warnings)
            {
                text.Append(CultureInfo.InvariantCulture, $"- {Line(warning)}\n");
            }
        }

        return text.ToString();
    }

    /// <summary>What the table's columns mean, under it in the report and as the panel's note.</summary>
    public static string Legend => Texts.Line("analysis.report.legend",
        ("none", NoneReached), ("near", MapAnalysis.NearDays), ("far", MapAnalysis.FarDays), ("percent", MapAnalysis.WarningPercent));

    /// <summary>"Player 1 (Blue)": the number the warnings name the player by, and its name.</summary>
    private static string PlayerName(GameState state, StartAnalysis start) =>
        state.Players.FirstOrDefault(p => p.Id == start.Player)?.Name is { Length: > 0 } name
            ? Texts.Line("analysis.table.player-named", ("number", start.Player.Value + 1), ("name", name))
            : Texts.Line("editor.players.player-name", ("number", start.Player.Value + 1));

    private static string Days(int? days) => days is { } d ? d.ToString(CultureInfo.InvariantCulture) : NoneReached;

    private static string Number(long value) => value.ToString("N0", CultureInfo.InvariantCulture);

    /// <summary>A text on one line: a line break would end a list item or a table row.</summary>
    private static string Line(string text) => text.ReplaceLineEndings(" ");

    /// <summary>A table cell: a bar would end the cell.</summary>
    private static string Cell(string text) => Line(text).Replace("|", "\\|", StringComparison.Ordinal);
}
