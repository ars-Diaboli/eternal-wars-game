using EternalWars.Core.Domain.Achievements;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Godot.UI.Hud;
using Godot;

namespace EternalWars.Godot.UI.Setup;

/// <summary>
/// "Leaderboard" in the main menu (ADR-101): the ranking tables, one tab each, best first; then the person's achievements, the earned ones first
/// with the day each was earned, and the lifetime statistics (ADR-491). Back (or Escape, which the app maps) returns.
/// </summary>
public partial class LeaderboardPanel : PanelContainer
{
    private readonly TabContainer _tabs = new() { CustomMinimumSize = UiSizes.Size(UiSizes.TableWindowSize) };
    private readonly Button _back = new Button { Text = Texts.Key("leaderboard.back") }.WithIcon(UiIcon.ArrowLeft, keepText: true);

    public event Action? BackRequested;

    public LeaderboardPanel()
    {
        this.UseMenuPanel();
        var rows = new VBoxContainer();
        rows.AddThemeConstantOverride("separation", UiSpacing.Gap);
        AddChild(rows);
        rows.AddChild(new Label { Text = Texts.Key("leaderboard.title"), HorizontalAlignment = HorizontalAlignment.Center });
        rows.AddChild(_tabs);
        _back.Pressed += () => BackRequested?.Invoke();
        rows.AddChild(Screens.ButtonRow(_back));
        _back.CallDeferred(Control.MethodName.GrabFocus);
    }

    /// <summary>Shows the tables; the tab is named after the table.</summary>
    public void Bind(IReadOnlyList<RankingView> tables)
    {
        foreach (var table in tables)
        {
            var scroll = new ScrollContainer();
            var view = new RankingTableView { SizeFlagsHorizontal = SizeFlags.ExpandFill };
            scroll.AddChild(view);
            view.Display(table);
            _tabs.AddChild(scroll);
            _tabs.SetTabTitle(_tabs.GetTabCount() - 1, table.Table);
        }
    }

    /// <summary>Adds the achievements' and the lifetime statistics' tabs for <paramref name="records"/> (ADR-491).</summary>
    public void BindRecords(ProfileRecords records)
    {
        var list = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        list.AddThemeConstantOverride("separation", UiSpacing.Gap);
        foreach (var achievement in AchievementCatalog.All.OrderBy(a => records.Unlocked.ContainsKey(a.Id) ? 0 : 1))
        {
            var earned = records.Unlocked.TryGetValue(achievement.Id, out var day);
            var row = new VBoxContainer();
            row.AddThemeConstantOverride("separation", 0);
            var name = new Label { Text = earned ? Texts.Line("achievement.earned", ("name", achievement.Name), ("day", day)) : achievement.Name };
            name.AddThemeColorOverride("font_color", earned ? UiTheme.TextHeroName : UiTheme.TextDone);
            row.AddChild(name);
            var description = new Label { Text = achievement.Description };
            description.AddThemeColorOverride("font_color", earned ? UiTheme.TextQuiet : UiTheme.TextDone);
            row.AddChild(description);
            list.AddChild(row);
        }

        AddTab(Texts.Line("leaderboard.achievements", ("earned", records.Unlocked.Keys.Count(id => AchievementCatalog.Find(id) is not null)), ("all", AchievementCatalog.All.Count)), list);

        var grid = new GridContainer { Columns = 2, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        grid.AddThemeConstantOverride("h_separation", UiSpacing.Gap * 4);
        foreach (var (caption, value) in LifetimeLines(records.Statistics))
        {
            var label = new Label { Text = caption };
            label.AddThemeColorOverride("font_color", UiTheme.TextQuiet);
            grid.AddChild(label);
            grid.AddChild(new Label { Text = value });
        }

        AddTab(Texts.Line("leaderboard.statistics"), grid);
    }

    /// <summary>The lifetime statistics as caption and value, in the order shown.</summary>
    public static IReadOnlyList<(string Caption, string Value)> LifetimeLines(LifetimeStatistics s) =>
    [
        (Texts.Line("lifetime.games-played"), $"{s.GamesPlayed}"),
        (Texts.Line("lifetime.games-won"), $"{s.GamesWon}"),
        (Texts.Line("lifetime.games-lost"), $"{s.GamesLost}"),
        (Texts.Line("lifetime.fastest-win"), s.FastestWin is { } days ? Texts.Line("leaderboard.days", ("days", days)) : "-"),
        (Texts.Line("lifetime.days-played"), $"{s.DaysPlayed}"),
        (Texts.Line("lifetime.battles-won"), $"{s.BattlesWon}"),
        (Texts.Line("lifetime.battles-lost"), $"{s.BattlesLost}"),
        (Texts.Line("lifetime.creatures-killed"), $"{s.CreaturesKilled}"),
        (Texts.Line("lifetime.creatures-lost"), $"{s.CreaturesLost}"),
        (Texts.Line("lifetime.towns-captured"), $"{s.TownsCaptured}"),
        (Texts.Line("lifetime.artifacts-found"), $"{s.ArtifactsFound}"),
        (Texts.Line("lifetime.spells-cast"), $"{s.SpellsCast}"),
        (Texts.Line("lifetime.buildings-built"), $"{s.BuildingsBuilt}"),
        (Texts.Line("lifetime.highest-hero-level"), $"{s.HighestHeroLevel}"),
        (Texts.Line("lifetime.strongest-army"), ChronicleChart.Short(s.StrongestArmy)),
        (Texts.Line("lifetime.grails-found"), $"{s.GrailsFound}"),
    ];

    private void AddTab(string title, Control content)
    {
        var margin = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        margin.AddThemeConstantOverride("margin_left", UiSpacing.Gap * 2);
        margin.AddThemeConstantOverride("margin_top", UiSpacing.Gap);
        margin.AddChild(content);
        var scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        scroll.AddChild(margin);
        _tabs.AddChild(scroll);
        _tabs.SetTabTitle(_tabs.GetTabCount() - 1, title);
    }
}
