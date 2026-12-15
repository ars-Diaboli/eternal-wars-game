using EternalWars.Core.Domain.Achievements;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.Shared.Map;
using Godot;

namespace EternalWars.Godot.UI.Hud;

/// <summary>
/// The end of the game (ADR-057): victory, defeat or a draw, why, and who won. Shown over everything by the app once
/// the game is over (and a battle screen, if one is open, has been closed). Commands are refused from then on, so
/// what is left is to look at the map or go back to the main menu.
/// A won game on a map that is not campaign-like also shows each human winner's score and rank title (ADR-101, <see cref="ScoreRules"/>): the
/// winners type their names, and "Enter the ranking" (or leaving the panel) puts the game into the ranking table, which is then shown with the
/// new rows highlighted. Every end screen offers "Save replay"; an arena's or a tournament's also says who fought and offers "Play again"
/// (ADR-159, ADR-366); a tournament's names its length.
/// Under it the game's summary (ADR-490): graphs of each player's army strength, gold and territory week by week (<see cref="ChronicleChart"/>),
/// a table of what each did, and the achievements this game earned the person at this computer (ADR-491), one tab each.
/// </summary>
public partial class GameResultPanel : CenterContainer
{
    private readonly Label _title = new() { HorizontalAlignment = HorizontalAlignment.Center };
    private readonly Label _text = new() { HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = UiSizes.Width(UiSizes.DialogTextWidth) };
    private readonly VBoxContainer _scores = new();
    private readonly Button _enter = new() { Text = Texts.Key("result.enter-ranking") };
    private readonly RankingTableView _table = new();
    private readonly LineEdit _replayName = new() { PlaceholderText = Texts.Key("result.replay-name"), CustomMinimumSize = UiSizes.Width(UiSizes.NameFieldWidth) };
    private readonly Label _message = new() { HorizontalAlignment = HorizontalAlignment.Center };
    private readonly Dictionary<PlayerId, LineEdit> _names = [];
    private readonly TabContainer _summary = new() { CustomMinimumSize = UiSizes.Size(660, 270) };
    private readonly Dictionary<ChronicleMetric, ChronicleChart> _charts = [];
    private readonly HBoxContainer _legend = new() { Alignment = BoxContainer.AlignmentMode.Center };
    private readonly GridContainer _statistics = new() { Columns = StatisticsColumns.Length + 1 };
    private readonly VBoxContainer _achievements = new();

    /// <summary>The statistics table's columns: a heading, its tooltip and what it shows of a player's chronicle.</summary>
    private static readonly (string Heading, string Tip, Func<PlayerChronicle, long> Value)[] StatisticsColumns =
    [
        (Texts.Key("statistics.won"), Texts.Key("statistics.won.tip"), c => c.BattlesWon),
        (Texts.Key("statistics.lost"), Texts.Key("statistics.lost.tip"), c => c.BattlesLost),
        (Texts.Key("statistics.killed"), Texts.Key("statistics.killed.tip"), c => c.CreaturesKilled),
        (Texts.Key("statistics.fallen"), Texts.Key("statistics.fallen.tip"), c => c.CreaturesLost),
        (Texts.Key("statistics.towns"), Texts.Key("statistics.towns.tip"), c => c.TownsCaptured),
        (Texts.Key("statistics.flagged"), Texts.Key("statistics.flagged.tip"), c => c.ObjectsFlagged),
        (Texts.Key("statistics.artifacts"), Texts.Key("statistics.artifacts.tip"), c => c.ArtifactsFound),
        (Texts.Key("statistics.spells"), Texts.Key("statistics.spells.tip"), c => c.SpellsCast),
        (Texts.Key("statistics.built"), Texts.Key("statistics.built.tip"), c => c.BuildingsBuilt),
        (Texts.Key("statistics.best-army"), Texts.Key("statistics.best-army.tip"), c => c.StrongestArmy),
    ];
    private Func<IReadOnlyDictionary<PlayerId, string>, RankingView?> _enterRanking = _ => null;
    private Func<string, string> _saveReplay = _ => string.Empty;
    private bool _entered = true;

    private readonly Button _playAgain = new() { Text = Texts.Key("result.play-again"), Visible = false };
    private readonly Button _campaignOn = new() { Visible = false };
    private readonly Button _campaignRetry = new() { Text = Texts.Key("result.campaign-retry"), Visible = false };

    /// <summary>The player asked to go back to the main menu (the game is entered into the ranking first).</summary>
    public event Action? MainMenuRequested;

    /// <summary>"Play again" on an arena's or a tournament's result screen (ADR-159, ADR-366): the same map with the same players, from the start.</summary>
    public event Action? PlayAgainRequested;

    /// <summary>A won campaign map's "Next map" (or "Finish the campaign" after the last one, ADR-241).</summary>
    public event Action? CampaignContinueRequested;

    /// <summary>A lost campaign map's "Try again": the map from its start, with what the campaign carried in (ADR-241).</summary>
    public event Action? CampaignRetryRequested;

    /// <summary>The game is a campaign's map (ADR-241): what its result screen offers; null for a single game.</summary>
    public CampaignResult? Campaign { get; set; }

    /// <summary>Whether this computer may start the arena or the tournament again: not a LAN client, whose host does (ADR-199).</summary>
    public bool CanPlayAgain { get; set; } = true;

    /// <summary>Whether a colour is played on this computer: in a LAN game the headline is its own players' victory or defeat (ADR-199).</summary>
    public Func<PlayerId, bool>? PlaysHere { get; set; }

    public GameResultPanel()
    {
        AnchorRight = 1;
        AnchorBottom = 1;
        Visible = false;
        MouseFilter = MouseFilterEnum.Stop;

        var panel = new PanelContainer();
        panel.UseOpaqueBackground();
        AddChild(panel);
        var rows = new VBoxContainer();
        rows.AddThemeConstantOverride("separation", UiSpacing.Gap);
        panel.AddChild(rows);
        _title.AddThemeFontSizeOverride("font_size", UiFonts.ResultTitleSize);
        rows.AddChild(_title);
        rows.AddChild(_text);
        rows.AddChild(_scores);
        BuildSummary(rows);
        _enter.Pressed += EnterRanking;
        rows.AddChild(_enter);
        rows.AddChild(_table);

        var replay = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        replay.AddChild(_replayName);
        var save = new Button { Text = Texts.Key("result.save-replay") }.WithIcon(UiIcon.Save, keepText: true);
        save.Pressed += () => _message.Text = _saveReplay(_replayName.Text);
        replay.AddChild(save);
        rows.AddChild(replay);
        rows.AddChild(_message);

        var leave = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        _playAgain.Pressed += () =>
        {
            Visible = false;
            PlayAgainRequested?.Invoke();
        };
        leave.AddChild(_playAgain);
        _campaignOn.Pressed += () =>
        {
            Visible = false;
            CampaignContinueRequested?.Invoke();
        };
        leave.AddChild(_campaignOn);
        _campaignRetry.Pressed += () =>
        {
            Visible = false;
            CampaignRetryRequested?.Invoke();
        };
        leave.AddChild(_campaignRetry);
        var close = new Button { Text = Texts.Key("result.look-at-map") };
        close.Pressed += () =>
        {
            EnterRanking();
            Visible = false;
        };
        leave.AddChild(close);
        var mainMenu = new Button { Text = Texts.Key("result.main-menu") };
        mainMenu.Pressed += () =>
        {
            EnterRanking();
            Visible = false;
            MainMenuRequested?.Invoke();
        };
        leave.AddChild(mainMenu);
        rows.AddChild(leave);
    }

    /// <summary>
    /// <paramref name="enterRanking"/> puts the game's scores into the ranking under the names typed (by player) and returns the table to show,
    /// or null when no row made it; <paramref name="saveReplay"/> writes the game's replay under a name and returns what to tell the player.
    /// </summary>
    /// <summary>A message under "Save replay" that came later (a LAN client's replay arrives from the host, ADR-196).</summary>
    public void ShowMessage(string text) => _message.Text = text;

    public void Bind(Func<IReadOnlyDictionary<PlayerId, string>, RankingView?> enterRanking, Func<string, string> saveReplay)
    {
        _enterRanking = enterRanking;
        _saveReplay = saveReplay;
    }

    /// <summary>
    /// The headline: Victory when a person won (in a LAN game, one played on this computer, <paramref name="playsHere"/>), Defeat when only others
    /// did, Draw when nobody won.
    /// </summary>
    public static string Headline(GameState state, GameOutcome outcome, Func<PlayerId, bool>? playsHere = null)
    {
        var here = state.Players.Where(p => p.IsHuman && (playsHere?.Invoke(p.Id) ?? true)).ToList();
        return Texts.Line(!outcome.HasWinner ? "result.draw"
            : here.Any(p => outcome.Won(p.Id)) ? "result.victory"
            : here.Count > 0 ? "result.defeat"
            : "result.game-over");
    }

    /// <summary>A score line: the points, the rank title and what they come from.</summary>
    public static string Describe(GameState state, GameScore score)
    {
        var title = state.Creatures.TryGet(score.Title, out var creature) ? creature.Name : score.Title;
        var timer = score.TurnTimerMinutes is { } minutes ? Texts.Line("result.score.timer", ("minutes", minutes)) : string.Empty;
        return Texts.Line("result.score", ("player", state.GetPlayer(score.Player).Name), ("score", score.Score), ("title", title), ("day", score.Days),
            ("difficulty", score.Difficulty), ("timer", timer));
    }

    public void ShowOutcome(GameState state, GameOutcome outcome)
    {
        var lines = new List<string> { outcome.Reason };
        if (state.DecidingBattle?.Summary is { } battle)
        {
            lines.Add(battle);
        }

        if (outcome.HasWinner)
        {
            lines.Add(Texts.Line("result.winners", ("names", string.Join(", ", outcome.Winners.Select(w => state.GetPlayer(w).Name)))));
        }

        lines.Add(state.Rules.Tournament
            ? Texts.Line("result.day.tournament", ("day", outcome.Date.AbsoluteDay), ("date", outcome.Date), ("length", TournamentRules.LengthText(TournamentRules.Days(state.Options))))
            : Texts.Line("result.day", ("day", outcome.Date.AbsoluteDay), ("date", outcome.Date)));
        var scores = ScoreRules.Scores(state);
        if (DecidingBattles.Decides(state.Rules))
        {
            var unranked = Texts.Line(state.Rules.Tournament ? "result.tournament-unranked" : "result.arena-unranked");
            lines.Add(CanPlayAgain ? unranked : Texts.Line("result.host-may-restart", ("unranked", unranked)));
        }
        else if (Campaign is { } campaign)
        {
            lines.Add(campaign.Won ? campaign.Next is null ? Texts.Line("result.campaign-won") : Texts.Line("result.campaign-next", ("map", campaign.Next))
                : Texts.Line("result.campaign-lost"));
        }
        else if (outcome.HasWinner && scores.Count == 0 && state.Players.Any(p => p.IsHuman && outcome.Won(p.Id)))
        {
            lines.Add(Texts.Line("result.unranked"));
        }

        _playAgain.Visible = DecidingBattles.Decides(state.Rules) && CanPlayAgain;
        _campaignOn.Visible = Campaign is { Won: true };
        _campaignOn.Text = Texts.Key(Campaign is { Next: null } ? "result.campaign-finish" : "result.campaign-next-map");
        _campaignRetry.Visible = Campaign is { Won: false };

        _title.Text = Headline(state, outcome, PlaysHere);
        _text.Text = string.Join('\n', lines);
        ShowScores(state, scores);
        ShowSummary(state);
        _table.Display(null);
        _replayName.Text = string.Empty;
        _message.Text = string.Empty;
        Visible = true;
    }

    /// <summary>
    /// The achievements the game earned the person at this computer (ADR-491), in their own tab, brought to the front; none: the tab is hidden.
    /// </summary>
    public void ShowAchievements(IReadOnlyList<Achievement> earned)
    {
        _achievements.ClearChildren();
        foreach (var achievement in earned)
        {
            var name = new Label { Text = achievement.Name };
            name.AddThemeColorOverride("font_color", UiTheme.TextHeroName);
            _achievements.AddChild(name);
            var description = new Label { Text = achievement.Description };
            description.AddThemeColorOverride("font_color", UiTheme.TextQuiet);
            _achievements.AddChild(description);
        }

        var index = _achievements.GetParent<Control>().GetIndex();
        _summary.SetTabTitle(index, Texts.Line("result.tab.achievements", ("count", earned.Count)));
        _summary.SetTabHidden(index, earned.Count == 0);
        if (earned.Count > 0)
        {
            _summary.CurrentTab = index;
        }
    }

    private void BuildSummary(VBoxContainer rows)
    {
        foreach (var metric in Enum.GetValues<ChronicleMetric>())
        {
            var chart = _charts[metric] = new ChronicleChart { Name = metric.ToString() };
            _summary.AddChild(chart);
            _summary.SetTabTitle(chart.GetIndex(), Texts.Key(ChronicleSeries.TitleKey(metric)));
        }

        var table = new ScrollContainer { Name = "Statistics" };
        _statistics.AddThemeConstantOverride("h_separation", UiSpacing.Gap * 2);
        table.AddChild(_statistics);
        _summary.AddChild(table);
        _summary.SetTabTitle(table.GetIndex(), Texts.Key("result.tab.statistics"));
        var achievements = new ScrollContainer { Name = "Achievements" };
        achievements.AddChild(_achievements);
        _summary.AddChild(achievements);
        _summary.SetTabHidden(achievements.GetIndex(), true);
        rows.AddChild(_summary);
        _legend.AddThemeConstantOverride("separation", UiSpacing.Gap * 2);
        rows.AddChild(_legend);
    }

    /// <summary>The graphs, the legend and the table of <paramref name="state"/>'s chronicle (ADR-490).</summary>
    private void ShowSummary(GameState state)
    {
        var any = state.Players.Any(p => state.Chronicle.Of(p.Id).Weeks.Count > 0);
        _summary.Visible = _legend.Visible = any;
        ShowAchievements([]);
        _summary.CurrentTab = 0;
        if (!any)
        {
            return;
        }

        foreach (var (metric, chart) in _charts)
        {
            chart.Display(state, ChronicleSeries.Of(state, metric));
        }

        _legend.ClearChildren();
        foreach (var player in state.Players)
        {
            var swatch = new Label { Text = ChronicleChart.Marker(player.Id.Value), Modulate = Palette.ForPlayer(state, player.Id) };
            swatch.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            _legend.AddChild(swatch);
            _legend.AddChild(new Label { Text = player.Name });
        }

        _statistics.ClearChildren();
        _statistics.AddChild(new Label());
        foreach (var (heading, tip, _) in StatisticsColumns)
        {
            var label = new Label { Text = heading, TooltipText = tip, MouseFilter = MouseFilterEnum.Pass, HorizontalAlignment = HorizontalAlignment.Right };
            label.AddThemeColorOverride("font_color", UiTheme.TextQuiet);
            _statistics.AddChild(label);
        }

        foreach (var player in state.Players)
        {
            var name = new Label { Text = player.Name };
            name.AddThemeColorOverride("font_color", Palette.ForPlayer(state, player.Id).Lightened(0.25f));
            _statistics.AddChild(name);
            var chronicle = state.Chronicle.Of(player.Id);
            foreach (var (_, _, value) in StatisticsColumns)
            {
                _statistics.AddChild(new Label { Text = ChronicleChart.Short(value(chronicle)), HorizontalAlignment = HorizontalAlignment.Right });
            }
        }
    }

    private void ShowScores(GameState state, IReadOnlyList<GameScore> scores)
    {
        _scores.ClearChildren();

        _names.Clear();
        foreach (var score in scores)
        {
            var line = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
            line.AddThemeConstantOverride("separation", UiSpacing.Gap);
            if (DifficultyIcons.Get(score.Difficulty) is not null)
            {
                line.AddChild(DifficultyIcons.Badge(score.Difficulty, DifficultyIcons.Size)); // the difficulty's chess piece (ADR-225)
            }
            line.AddChild(new Label { Text = Describe(state, score), VerticalAlignment = VerticalAlignment.Center });
            _scores.AddChild(line);
            var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
            row.AddChild(new Label { Text = Texts.Key("result.ranking-name") });
            var name = new LineEdit { Text = state.GetPlayer(score.Player).Name, CustomMinimumSize = UiSizes.Width(220), MaxLength = 32 };
            row.AddChild(name);
            _scores.AddChild(row);
            _names[score.Player] = name;
        }

        _entered = scores.Count == 0;
        _enter.Visible = !_entered;
    }

    /// <summary>Enters the game once; the table is shown when a row made it.</summary>
    private void EnterRanking()
    {
        if (_entered)
        {
            return;
        }

        _entered = true;
        _enter.Visible = false;
        foreach (var name in _names.Values)
        {
            name.Editable = false;
        }

        var names = _names.ToDictionary(n => n.Key, n => string.IsNullOrWhiteSpace(n.Value.Text) ? Texts.Line("result.default-name") : n.Value.Text.Trim());
        var table = _enterRanking(names);
        _table.Display(table);
        if (table is null)
        {
            _message.Text = Texts.Line("result.not-ranked");
        }
    }
}

/// <summary>
/// A campaign map's result (ADR-241): whether the campaign's person won it and the title of the map that comes next (null after the last one).
/// </summary>
public sealed record CampaignResult(bool Won, string? Next);
