using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using EternalWars.Godot.Shared.Controls;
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
/// </summary>
public partial class GameResultPanel : CenterContainer
{
    private readonly Label _title = new() { HorizontalAlignment = HorizontalAlignment.Center };
    private readonly Label _text = new() { HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = UiSizes.Width(UiSizes.DialogTextWidth) };
    private readonly VBoxContainer _scores = new();
    private readonly Button _enter = new() { Text = "Enter the ranking" };
    private readonly RankingTableView _table = new();
    private readonly LineEdit _replayName = new() { PlaceholderText = "Name of the replay", CustomMinimumSize = UiSizes.Width(UiSizes.NameFieldWidth) };
    private readonly Label _message = new() { HorizontalAlignment = HorizontalAlignment.Center };
    private readonly Dictionary<PlayerId, LineEdit> _names = [];
    private Func<IReadOnlyDictionary<PlayerId, string>, RankingView?> _enterRanking = _ => null;
    private Func<string, string> _saveReplay = _ => string.Empty;
    private bool _entered = true;

    private readonly Button _playAgain = new() { Text = "Play again", Visible = false };
    private readonly Button _campaignOn = new() { Visible = false };
    private readonly Button _campaignRetry = new() { Text = "Try again", Visible = false };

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
        _enter.Pressed += EnterRanking;
        rows.AddChild(_enter);
        rows.AddChild(_table);

        var replay = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        replay.AddChild(_replayName);
        var save = new Button { Text = "Save replay" }.WithIcon(UiIcon.Save, keepText: true);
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
        var close = new Button { Text = "Look at the map" };
        close.Pressed += () =>
        {
            EnterRanking();
            Visible = false;
        };
        leave.AddChild(close);
        var mainMenu = new Button { Text = "Main menu" };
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
        return !outcome.HasWinner ? "Draw"
            : here.Any(p => outcome.Won(p.Id)) ? "Victory"
            : here.Count > 0 ? "Defeat"
            : "Game over";
    }

    /// <summary>A score line: the points, the rank title and what they come from.</summary>
    public static string Describe(GameState state, GameScore score)
    {
        var title = state.Creatures.TryGet(score.Title, out var creature) ? creature.Name : score.Title;
        var timer = score.TurnTimerMinutes is { } minutes ? $", turn timer {minutes} min" : string.Empty;
        return $"{state.GetPlayer(score.Player).Name}: {score.Score} points, rank {title} (day {score.Days}, {score.Difficulty}{timer})";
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
            lines.Add($"Winners: {string.Join(", ", outcome.Winners.Select(w => state.GetPlayer(w).Name))}");
        }

        lines.Add(state.Rules.Tournament
            ? $"Day {outcome.Date.AbsoluteDay} ({outcome.Date}), after {TournamentRules.LengthText(TournamentRules.Days(state.Options))} of building up"
            : $"Day {outcome.Date.AbsoluteDay} ({outcome.Date})");
        var scores = ScoreRules.Scores(state);
        if (DecidingBattles.Decides(state.Rules))
        {
            var unranked = state.Rules.Tournament ? "Tournaments are not ranked." : "Arena maps are not ranked.";
            lines.Add(CanPlayAgain ? unranked : $"{unranked} The host may start the game again.");
        }
        else if (Campaign is { } campaign)
        {
            lines.Add(campaign.Won ? campaign.Next is null ? "The campaign is won." : $"Next: {campaign.Next}." : "Try the map again, or leave the campaign.");
        }
        else if (outcome.HasWinner && scores.Count == 0 && state.Players.Any(p => p.IsHuman && outcome.Won(p.Id)))
        {
            lines.Add("This map is not ranked.");
        }

        _playAgain.Visible = DecidingBattles.Decides(state.Rules) && CanPlayAgain;
        _campaignOn.Visible = Campaign is { Won: true };
        _campaignOn.Text = Campaign is { Next: null } ? "Finish the campaign" : "Next map";
        _campaignRetry.Visible = Campaign is { Won: false };

        _title.Text = Headline(state, outcome, PlaysHere);
        _text.Text = string.Join('\n', lines);
        ShowScores(state, scores);
        _table.Display(null);
        _replayName.Text = string.Empty;
        _message.Text = string.Empty;
        Visible = true;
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
            row.AddChild(new Label { Text = "Name for the ranking:" });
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

        var names = _names.ToDictionary(n => n.Key, n => string.IsNullOrWhiteSpace(n.Value.Text) ? "Player" : n.Value.Text.Trim());
        var table = _enterRanking(names);
        _table.Display(table);
        if (table is null)
        {
            _message.Text = "The score did not make the ranking.";
        }
    }
}

/// <summary>
/// A campaign map's result (ADR-241): whether the campaign's person won it and the title of the map that comes next (null after the last one).
/// </summary>
public sealed record CampaignResult(bool Won, string? Next);
