using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Godot.Shared.Controls;
using Godot;

namespace EternalWars.Godot.UI.Hud;

/// <summary>One row of a ranking table as the screens show it (ADR-101); <see cref="Highlight"/> marks the rows this game added.</summary>
public sealed record RankingRowView(
    int Rank, string Player, string Faction, string Map, string Difficulty, int Days, int Score, string Title, string Date, bool Highlight, string? Replay = null);

/// <summary>A ranking table to show: its name and its rows, best first.</summary>
public sealed record RankingView(string Table, IReadOnlyList<RankingRowView> Rows);

/// <summary>A ranking table (ADR-101): its name, the column headings and the rows, highlighted rows in gold. Used by the victory screen and the leaderboard.</summary>
public partial class RankingTableView : VBoxContainer
{
    private static readonly string[] Headings = ["#", Texts.Key("records.player"), Texts.Key("ranking.score"), Texts.Key("ranking.days"),
        Texts.Key("records.map"), Texts.Key("ranking.faction"), Texts.Key("ranking.difficulty"), Texts.Key("ranking.title"), Texts.Key("ranking.date")];

    private readonly Label _lead = new() { ThemeTypeVariation = UiTheme.HeadingLabel, AutowrapMode = TextServer.AutowrapMode.WordSmart };
    private readonly GridContainer _grid = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill };

    public event Action<string>? WatchRequested;

    public RankingTableView()
    {
        AddChild(_lead);
        var scroll = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, FollowFocus = true };
        _grid.AddThemeConstantOverride("h_separation", UiSpacing.Section);
        scroll.AddChild(_grid);
        AddChild(scroll);
    }

    /// <summary>Show the new placement or the best victory. Keep its summary above the scrolling rows.</summary>
    public void Display(RankingView view)
    {
        _grid.ClearChildren();
        var lead = view.Rows.FirstOrDefault(row => row.Highlight) ?? (view.Rows.Count > 0 ? view.Rows[0] : null);
        if (lead is null)
        {
            _lead.Text = Texts.Line("ranking.empty");
            return;
        }

        _lead.Text = Texts.Line("ranking.lead", ("rank", lead.Rank), ("player", lead.Player), ("points", lead.Score), ("day", lead.Days));
        _grid.Columns = Headings.Length + (WatchRequested is null ? 0 : 1);
        foreach (var heading in Headings)
        {
            _grid.AddChild(new Label { Text = heading, ThemeTypeVariation = UiTheme.QuietLabel });
        }

        if (WatchRequested is not null)
        {
            _grid.AddChild(new Label { Text = Texts.Key("ranking.replay"), ThemeTypeVariation = UiTheme.QuietLabel });
        }

        foreach (var row in view.Rows)
        {
            AddRow(row);
        }
    }

    private void AddRow(RankingRowView row)
    {
        Color? color = row.Highlight ? UiTheme.TextHeroName : null;
        void Cell(string text, int width = 0, bool numeric = false, bool emphasis = false)
        {
            var label = new Label
            {
                Text = text, VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = numeric ? HorizontalAlignment.Right : HorizontalAlignment.Left,
                CustomMinimumSize = UiSizes.Width(width),
            };
            if (width > 0)
            {
                label.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
                label.SizeFlagsHorizontal = SizeFlags.ExpandFill;
                label.MouseFilter = MouseFilterEnum.Pass;
                label.TooltipText = text;
            }

            if (row.Highlight || emphasis)
            {
                label.AddThemeColorOverride("font_color", UiTheme.TextHeroName);
            }

            _grid.AddChild(label);
        }

        Cell($"{row.Rank}", numeric: true);
        Cell(row.Player, 100);
        Cell($"{row.Score}", numeric: true, emphasis: true);
        Cell($"{row.Days}", numeric: true);
        Cell(row.Map, 140);
        if (Heraldry.Crest(row.Faction) is not null)
        {
            _grid.AddChild(Heraldry.Titled(row.Faction, row.Faction, color: color));
        }
        else
        {
            Cell(row.Faction);
        }

        if (Enum.TryParse<Difficulty>(row.Difficulty, out var level))
        {
            _grid.AddChild(DifficultyIcons.Titled(level, color));
        }
        else
        {
            Cell(row.Difficulty);
        }

        Cell(row.Title);
        Cell(row.Date);
        if (WatchRequested is not null)
        {
            var watch = new Button { Text = Texts.Key("replay.list.watch"), Disabled = row.Replay is null };
            if (row.Replay is { } path)
            {
                watch.Pressed += () => WatchRequested?.Invoke(path);
            }
            else
            {
                watch.TooltipText = Texts.Key("ranking.missing");
            }

            _grid.AddChild(watch);
        }
    }
}
