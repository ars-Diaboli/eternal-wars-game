using EternalWars.Core.Domain.Settings;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Godot.Shared.Controls;
using Godot;

namespace EternalWars.Godot.UI.Hud;

/// <summary>What the replay viewer's bar shows (ADR-164).</summary>
/// <param name="Playing">Playing, not paused.</param>
/// <param name="Status">The line under the buttons: the date, whose turn, how far into the record.</param>
/// <param name="Day">The day being watched.</param>
/// <param name="LastDay">The last day the record reaches.</param>
/// <param name="InBattle">A battle is shown: "Skip to the result" is offered.</param>
/// <param name="CanTakeOver">
/// "Play from here" works now: in a battle, one a person commands or one only the computer fought; on the map, a game not over that a person still
/// plays.
/// </param>
/// <param name="AtEnd">The record has been played to its last command.</param>
/// <param name="FromTheStart">The battle shown is one only the computer fought: taking it over plays it again from its start (ADR-233).</param>
public sealed record ReplayBarState(bool Playing, string Status, int Day, int LastDay, bool InBattle, bool CanTakeOver, bool AtEnd, bool FromTheStart = false, int Position = 0);

/// <summary>
/// The replay viewer's controls along the bottom of the screen (ADR-101, ADR-164, ADR-309): the one Play/Pause toggle (Space), the four speeds,
/// next turn, next day, a slider by day with a mark per week ("Day 5 / 34"), whose eyes the map is seen through (the whole map or a player's), "Skip to the result" in a battle, "Play from here" (a battle
/// on by hand, or the game on from the map), and leaving for the main menu. While a battle is played on from the replay (<see cref="TakingOver"/>) only "Back to the replay" is shown. The bar
/// takeover is separate from playback and starts a distinct game without changing the saved replay (ADR-679); the app runs the replay.
/// </summary>
public partial class ReplayControlBar : PanelContainer
{
    /// <summary>The height the bar takes at the bottom of the screen, edge included; the HUDs keep it free.</summary>
    public const float ReservedHeight = 156; // two button rows, status line and screen margins

    private readonly Button _play = new() { Text = Texts.Key("hud.replay-control-bar.play") };
    private readonly OptionButton _speed = new() { TooltipText = Texts.Key("hud.replay-control-bar.speed-tip") };
    private readonly Button _previous = new() { Text = Texts.Key("replay.previous-event") };
    private readonly Button _next = new() { Text = Texts.Key("replay.next-event") };
    private readonly Button _nextTurn = new() { Text = Texts.Key("hud.replay-control-bar.next-turn"),
        TooltipText = Texts.Key("hud.replay-control-bar.next-turn-tip") };
    private readonly Button _nextDay = new() { Text = Texts.Key("hud.replay-control-bar.next-day"), TooltipText = Texts.Key("hud.replay-control-bar.next-day-tip") };
    private readonly HSlider _day = new()
    {
        Name = "DaySlider", MinValue = 1, MaxValue = 1, Step = 1, Scrollable = false, CustomMinimumSize = UiSizes.Width(220), SizeFlagsVertical = SizeFlags.ShrinkCenter,
        TooltipText = Texts.Key("replay.scrub"),
        SizeFlagsHorizontal = SizeFlags.ExpandFill,
    };
    private readonly Label _dayText = new() { Name = "DayText", VerticalAlignment = VerticalAlignment.Center };
    private bool _dragging;
    private readonly OptionButton _viewer = new() { TooltipText = Texts.Key("hud.replay-control-bar.viewer-tip") };
    private readonly Button _skip = new() { Text = Texts.Key("hud.replay-control-bar.skip"), Visible = false };
    private readonly Button _takeOver = new() { Text = Texts.Key("hud.replay-control-bar.play-from-here") };
    private readonly Button _leave = new() { Text = Texts.Key("common.main-menu") };
    private readonly Button _back = new() { Text = Texts.Key("hud.replay-control-bar.back"), Visible = false };
    private readonly Label _status = new() { ClipText = true, SizeFlagsHorizontal = SizeFlags.ExpandFill };
    private readonly Label _branchNote = new()
    {
        Text = Texts.Key("replay.branch.note"),
        AutowrapMode = TextServer.AutowrapMode.WordSmart,
        SizeFlagsHorizontal = SizeFlags.ExpandFill,
    };
    private readonly HBoxContainer _branch = new();
    private readonly HBoxContainer _controls = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill };
    private bool _takingOver;

    public event Action? PlayToggled;

    public event Action<AnimationSpeed>? SpeedChanged;

    public event Action<int>? StepRequested;

    public event Action? NextTurnRequested;

    public event Action? NextDayRequested;

    public event Action<int>? DayRequested;

    /// <summary>0 = the whole map, else the player at that index − 1 of the names given to <see cref="Bind"/>.</summary>
    public event Action<int>? ViewerChanged;

    public event Action? SkipRequested;

    public event Action? TakeOverRequested;

    public event Action? LeaveRequested;

    public event Action? BackRequested;

    /// <summary>A battle is being played on from the replay: only "Back to the replay" and the status are shown.</summary>
    public bool TakingOver
    {
        get => _takingOver;
        set
        {
            _takingOver = value;
            _controls.Visible = !value;
            _branch.Visible = !value;
            _back.Visible = value;
        }
    }

    /// <summary>Builds the bar: the players' names for the view choice, the speed and the view (0 = the whole map) to start with.</summary>
    public void Bind(IReadOnlyList<string> players, AnimationSpeed speed, int viewer = 0)
    {
        Name = "ReplayBar";
        AnchorLeft = 0;
        AnchorRight = 1;
        AnchorTop = 1;
        AnchorBottom = 1;
        OffsetLeft = UiSpacing.ScreenEdge;
        OffsetRight = -148; // clear of the menu button
        OffsetBottom = -UiSpacing.ScreenEdge;
        OffsetTop = -ReservedHeight + UiSpacing.ScreenEdge;
        GrowVertical = GrowDirection.Begin;

        var rows = new VBoxContainer();
        AddChild(rows);
        var line = new HBoxContainer();
        rows.AddChild(line);
        line.AddChild(_controls);
        line.AddChild(_back);
        _takeOver.FocusMode = _leave.FocusMode = FocusModeEnum.None;
        _branch.AddChild(_branchNote);
        _branch.AddChild(_takeOver);
        _branch.AddChild(_leave);
        rows.AddChild(_branch);
        rows.AddChild(_status);

        foreach (var label in new[] { Texts.Key("hud.replay-control-bar.slow"), Texts.Key("hud.replay-control-bar.normal"),
            Texts.Key("hud.replay-control-bar.fast"), Texts.Key("hud.replay-control-bar.instant") })
        {
            _speed.AddItem(label);
        }

        _speed.Selected = (int)speed;
        _viewer.AddItem(Texts.Key("hud.replay-control-bar.whole-map"));
        foreach (var player in players)
        {
            _viewer.AddItem(player);
        }

        WriteViews();
        this.WhenLanguageChanges(() =>
        {
            WriteViews();
            ShowDay((int)_day.Value);
        });
        _viewer.Selected = Math.Clamp(viewer, 0, players.Count);
        _play.WithIcon(UiIcon.Play, UiIcons.WindowSize);
        _previous.WithIcon(UiIcon.ArrowLeft, UiIcons.WindowSize);
        _next.WithIcon(UiIcon.ArrowRight, UiIcons.WindowSize);
        _nextTurn.WithIcon(UiIcon.NextTurn, UiIcons.WindowSize);
        _nextDay.WithIcon(UiIcon.NextDay, UiIcons.WindowSize);
        _skip.WithIcon(UiIcon.SkipToResult, UiIcons.WindowSize);
        _takeOver.WithIcon(UiIcon.PlayFromHere, keepText: true);
        foreach (var control in new Control[] { _previous, _play, _next, _speed, _day, _dayText, _nextTurn, _nextDay, _viewer, _skip })
        {
            control.FocusMode = FocusModeEnum.None; // Space and Enter stay the viewer's keys
            if (control == _nextTurn || control == _viewer)
            {
                _controls.AddChild(new Control { MouseFilter = MouseFilterEnum.Ignore }); // separate calendar jumps from playback and view
            }

            _controls.AddChild(control);
        }

        _play.Pressed += () => PlayToggled?.Invoke();
        _speed.ItemSelected += index => SpeedChanged?.Invoke((AnimationSpeed)index);
        _previous.Pressed += () => StepRequested?.Invoke(-1);
        _next.Pressed += () => StepRequested?.Invoke(1);
        _nextTurn.Pressed += () => NextTurnRequested?.Invoke();
        _nextDay.Pressed += () => NextDayRequested?.Invoke();
        // A click or a drag goes to its day when the button is let go (a seek builds the views, this bar too, again); the day shown follows
        // the knob meanwhile, and the replay's own day does not move it.
        _day.GuiInput += e =>
        {
            if (e is not InputEventMouseButton { ButtonIndex: MouseButton.Left } button)
            {
                return;
            }

            if (button.Pressed)
            {
                _dragging = true;
            }
            else if (_dragging)
            {
                _dragging = false;
                DayRequested?.Invoke((int)_day.Value);
            }
        };
        _day.ValueChanged += value => ShowDay((int)value);
        _day.Draw += DrawWeekMarks;
        _viewer.ItemSelected += index => ViewerChanged?.Invoke((int)index);
        _skip.Pressed += () => SkipRequested?.Invoke();
        _takeOver.Pressed += () => TakeOverRequested?.Invoke();
        _leave.Pressed += () => LeaveRequested?.Invoke();
        _back.Pressed += () => BackRequested?.Invoke();

        void WriteViews()
        {
            for (var i = 0; i < players.Count; i++)
            {
                _viewer.SetItemText(i + 1, Texts.Line("hud.replay-control-bar.eyes", ("player", players[i])));
            }
        }
    }

    /// <summary>Shows where the replay is and what may be done now.</summary>
    public void Display(ReplayBarState state)
    {
        _play.SetLabel(state.AtEnd ? Texts.Key("hud.replay-control-bar.ended") : state.Playing ? Texts.Key("hud.replay-control-bar.pause")
            : Texts.Key("hud.replay-control-bar.play"));
        if (_play.Icon is not null && UiIcons.Get(state.Playing && !state.AtEnd ? UiIcon.Pause : UiIcon.Play, UiIcons.WindowSize) is { } icon)
        {
            _play.Icon = icon; // the one toggle shows what pressing it does
        }

        _previous.Disabled = state.Position == 0;
        _next.Disabled = state.AtEnd;
        _play.Disabled = state.AtEnd;
        _nextTurn.Disabled = _nextDay.Disabled = state.AtEnd;
        _day.MaxValue = Math.Max(1, state.LastDay);
        if (!_dragging)
        {
            _day.SetValueNoSignal(state.Day);
            ShowDay(state.Day);
        }

        if (_lastDay != state.LastDay)
        {
            _lastDay = state.LastDay;
            _day.QueueRedraw(); // the week marks
        }

        _skip.Visible = state.InBattle;
        _branchNote.Text = !state.InBattle ? Texts.Key("replay.branch.note")
            : state.FromTheStart ? Texts.Key("replay.branch.restart") : Texts.Key("replay.branch.battle");
        _takeOver.AccessibilityDescription = Tr(_branchNote.Text);
        _takeOver.Disabled = !state.CanTakeOver;
        _takeOver.TooltipText = (state.InBattle, state.CanTakeOver) switch
        {
            (true, true) when state.FromTheStart =>
                Texts.Key("hud.replay-control-bar.replay-battle-tip"),
            (true, true) => Texts.Key("hud.replay-control-bar.battle-tip"),
            (true, false) => Texts.Key("hud.replay-control-bar.battle-refused"),
            (false, true) => Texts.Key("hud.replay-control-bar.game-tip"),
            _ => Texts.Key("hud.replay-control-bar.game-refused"),
        };
        _status.Text = state.Status;
    }

    private int _lastDay;

    private void ShowDay(int day) => _dayText.Text = Texts.Line("hud.replay-control-bar.day", ("day", day), ("last", Math.Max(1, (int)_day.MaxValue)));

    /// <summary>Day ticks when there is room, with longer marks on the first day of each week.</summary>
    private void DrawWeekMarks()
    {
        var last = (int)_day.MaxValue;
        if (last <= 1)
        {
            return;
        }

        var size = _day.Size;
        var grabber = _day.GetThemeIcon("grabber").GetWidth();
        var colour = UiTheme.TextHeroName;
        var step = size.X / last >= 4 ? 1 : 7;
        for (var day = 1; day <= last; day += step)
        {
            var x = (grabber / 2) + ((size.X - grabber) * (day - 1) / (last - 1));
            _day.DrawLine(new Vector2(x, size.Y - ((day - 1) % 7 == 0 ? 8 : 5)), new Vector2(x, size.Y), colour, 2);
        }
    }

    /// <summary>Shows a line in the status without changing the controls (the take-over's battle).</summary>
    public void SetStatus(string text) => _status.Text = text;
}
