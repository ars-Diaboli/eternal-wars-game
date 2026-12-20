using EternalWars.Core.Domain.Localisation;
using System.Globalization;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Turns;
using EternalWars.Godot.Shared.Controls;
using Godot;

namespace EternalWars.Godot.UI.Setup;

/// <summary>
/// The new-game screen's advanced rules (ADR-225): fog of war (Permanent reveal or Refog), the difficulty as five chess-piece buttons,
/// the turn timer as a checkbox with its minutes (ADR-091), and the seed in debug builds only (a release build draws one for every game).
/// </summary>
internal sealed class GameOptionsForm
{
    /// <summary>The turn timer's minutes when it is first ticked.</summary>
    private const int FirstTimerMinutes = 5;

    private readonly OptionButton _fog = new();
    private readonly DifficultyRow _difficulty = new();
    private readonly CheckBox _timerOn = new() { Text = Texts.Key("setup.turn-timer"), FocusMode = Control.FocusModeEnum.None };
    private readonly SpinBox _timerMinutes = new() { MinValue = 1, MaxValue = TurnTimer.MaxMinutes, Step = 1, Value = FirstTimerMinutes, Format = Texts.Line("number.minutes", ("value", "%d")), Visible = false };
    private readonly LineEdit _seed = new() { CustomMinimumSize = UiSizes.Width(UiSizes.SeedFieldWidth) };
    private readonly Button _details = new() { Text = Texts.Key("setup.details"), ToggleMode = true };
    private readonly VBoxContainer _advanced = new() { Visible = false };

    /// <summary>The seed is shown, and may be typed, only in a debug build (ADR-225); a release build draws one for every game.</summary>
    public static bool ShowsSeed => OS.IsDebugBuild();

    /// <summary>An option changed (the seed too).</summary>
    public event Action? Changed;

    public string FogText => _fog.GetItemText(_fog.Selected);

    public Difficulty Difficulty => _difficulty.Selected;

    /// <summary>The turn timer in words: its minutes, or off.</summary>
    public string TimerText => _timerOn.ButtonPressed ? $"{(int)_timerMinutes.Value} min" : "off";

    /// <summary>The collapsed advanced rules: fog of war, difficulty, turn timer, and the seed in a debug build.</summary>
    public VBoxContainer Build()
    {
        var panel = new VBoxContainer();
        panel.AddThemeConstantOverride("separation", UiSpacing.Row);
        panel.AddChild(_details);
        panel.AddChild(_advanced);

        var heading = new Label { Text = Texts.Key("setup.advanced-rules"), ThemeTypeVariation = UiTheme.HeadingLabel };
        _advanced.AddChild(heading);
        var grid = new GridContainer { Columns = 1 };
        grid.AddThemeConstantOverride("v_separation", UiSpacing.Row);
        _advanced.AddChild(grid);
        _details.Toggled += visible => _advanced.Visible = visible;

        _fog.AddItem(Texts.Key("setup.fog.permanent"), (int)FogMode.PermanentReveal);
        _fog.SetItemTooltip(0, Texts.Key("setup.fog.permanent.tip"));
        _fog.AddItem(Texts.Key("setup.fog.refog"), (int)FogMode.ShroudWithRefog);
        _fog.SetItemTooltip(1, Texts.Key("setup.fog.refog.tip"));
        _fog.TooltipText = Texts.Key("setup.fog.tip");
        _fog.ItemSelected += _ => Changed?.Invoke();
        grid.AddRow(Texts.Key("setup.fog-of-war"), _fog, NewGameScreen.LabelWidth);

        _difficulty.Changed += () => Changed?.Invoke();
        grid.AddRow(Texts.Key("setup.difficulty"), _difficulty, NewGameScreen.LabelWidth);

        // The turn timer (ADR-091): ticked, a human player's turn lasts the minutes beside it.
        _timerOn.TooltipText = Texts.Key("setup.turn-timer.tip");
        _timerMinutes.SelectAllOnFocus = true;
        _timerOn.Toggled += on =>
        {
            _timerMinutes.Visible = on;
            if (on)
            {
                _timerMinutes.GetLineEdit().CallDeferred(Control.MethodName.GrabFocus); // ready to type the minutes
            }

            Changed?.Invoke();
        };
        _timerMinutes.TooltipText = Texts.Line("setup.turn-timer.minutes-tip", ("maximum", TurnTimer.MaxMinutes));
        _timerMinutes.ValueChanged += _ => Changed?.Invoke();
        var timerRow = new HBoxContainer();
        timerRow.AddThemeConstantOverride("separation", UiSpacing.Gap);
        timerRow.AddChild(_timerOn);
        timerRow.AddChild(_timerMinutes);
        grid.AddChild(timerRow);

        _seed.Text = NewSeed();
        if (ShowsSeed)
        {
            _seed.TextChanged += _ => Changed?.Invoke();
            var seedRow = grid.AddRow(Texts.Key("setup.seed"), _seed, NewGameScreen.LabelWidth);
            var draw = new Button { Text = Texts.Key("setup.new-seed"), FocusMode = Control.FocusModeEnum.None, TooltipText = Texts.Key("setup.new-seed.tip") };
            draw.Pressed += () =>
            {
                _seed.Text = NewSeed(); // setting the text from code raises no TextChanged
                Changed?.Invoke();
            };
            seedRow.AddChild(draw);
        }

        return panel;
    }

    /// <summary>Preselects a difficulty (a map's own).</summary>
    public void ShowDifficulty(Difficulty level) => _difficulty.Show(level);

    /// <summary>
    /// The options as set; null when the seed typed is not a number. A release build draws a new seed for every game (ADR-225).
    /// </summary>
    public GameOptions? Read()
    {
        if (!ShowsSeed)
        {
            _seed.Text = NewSeed();
        }

        return ulong.TryParse(_seed.Text, CultureInfo.InvariantCulture, out var seed)
            ? new GameOptions(
                (FogMode)_fog.GetSelectedId(), GameOptions.Default.RefogMargin, seed, _difficulty.Selected,
                _timerOn.ButtonPressed ? (int)_timerMinutes.Value : null)
            : null;
    }

    /// <summary>A new seed; the one given with <c>--seed=</c> instead, so a scripted run plays the same game every time (ADR-235).</summary>
    private static string NewSeed() =>
        (Shared.LaunchArguments.Seed ?? (ulong)System.Random.Shared.NextInt64()).ToString(CultureInfo.InvariantCulture);
}
