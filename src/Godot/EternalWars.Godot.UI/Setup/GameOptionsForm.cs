using EternalWars.Core.Domain.Localisation;
using System.Globalization;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Turns;
using EternalWars.Godot.Shared.Controls;
using Godot;

namespace EternalWars.Godot.UI.Setup;

/// <summary>
/// The new-game screen's game options (ADR-225), in two columns: fog of war (Permanent reveal or Refog), the difficulty as five chess-piece buttons,
/// the turn timer as a checkbox with its minutes (ADR-091), and the seed in debug builds only (a release build draws one for every game).
/// </summary>
internal sealed class GameOptionsForm
{
    /// <summary>The turn timer's minutes when it is first ticked.</summary>
    private const int FirstTimerMinutes = 5;

    private readonly OptionButton _fog = new();
    private readonly DifficultyRow _difficulty = new();
    private readonly CheckBox _timerOn = new() { Text = "Turn timer", FocusMode = Control.FocusModeEnum.None };
    private readonly SpinBox _timerMinutes = new() { MinValue = 1, MaxValue = TurnTimer.MaxMinutes, Step = 1, Value = FirstTimerMinutes, Format = Texts.Line("number.minutes", ("value", "%d")), Visible = false };
    private readonly LineEdit _seed = new() { CustomMinimumSize = UiSizes.Width(UiSizes.SeedFieldWidth) };

    /// <summary>The seed is shown, and may be typed, only in a debug build (ADR-225); a release build draws one for every game.</summary>
    public static bool ShowsSeed => OS.IsDebugBuild();

    /// <summary>An option changed (the seed too).</summary>
    public event Action? Changed;

    public string FogText => _fog.GetItemText(_fog.Selected);

    public Difficulty Difficulty => _difficulty.Selected;

    /// <summary>The turn timer in words: its minutes, or off.</summary>
    public string TimerText => _timerOn.ButtonPressed ? $"{(int)_timerMinutes.Value} min" : "off";

    /// <summary>
    /// The grid: fog of war with <paramref name="besideFog"/> beside it (a random map's hero limit), the difficulty with
    /// <paramref name="besideDifficulty"/> (its monster strength); the turn timer, and the seed in a debug build.
    /// </summary>
    public GridContainer Build(Control besideFog, Control besideDifficulty)
    {
        var grid = new GridContainer { Columns = 2 };
        grid.AddThemeConstantOverride("h_separation", UiSpacing.Section * 3);
        grid.AddThemeConstantOverride("v_separation", UiSpacing.Row);

        _fog.AddItem("Permanent reveal", (int)FogMode.PermanentReveal);
        _fog.SetItemTooltip(0, "HoMM3's fog: once explored, the land and everything on it stays in view.");
        _fog.AddItem("Refog", (int)FogMode.ShroudWithRefog);
        _fog.SetItemTooltip(1, "Explored land stays in view, but other players' heroes are seen only while one of yours is near.");
        _fog.TooltipText = "Permanent reveal: once explored, everything stays in view. Refog: other players' heroes only while yours are near.";
        _fog.ItemSelected += _ => Changed?.Invoke();
        var fogRow = grid.AddRow("Fog of war", _fog, NewGameScreen.LabelWidth);
        fogRow.AddThemeConstantOverride("separation", UiSpacing.Section);
        fogRow.AddChild(besideFog);

        _difficulty.Changed += () => Changed?.Invoke();
        var difficultyRow = grid.AddRow("Difficulty", _difficulty, NewGameScreen.LabelWidth);
        difficultyRow.AddThemeConstantOverride("separation", UiSpacing.Section);

        // The difficulty's pieces are a hero portrait tall (DifficultyIcons.Size): the controls sharing their grid row keep their own height.
        _fog.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        difficultyRow.AddChild(besideDifficulty);

        // The turn timer (ADR-091): ticked, a human player's turn lasts the minutes beside it.
        _timerOn.TooltipText = "A human player's turn lasts the minutes set beside it; then it ends.";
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
        _timerMinutes.TooltipText = $"Minutes a turn lasts, 1 to {TurnTimer.MaxMinutes}.";
        _timerMinutes.ValueChanged += _ => Changed?.Invoke();
        var timerRow = new HBoxContainer();
        timerRow.AddThemeConstantOverride("separation", UiSpacing.Gap);
        timerRow.AddChild(_timerOn);
        timerRow.AddChild(_timerMinutes);
        grid.AddRow("", timerRow, NewGameScreen.LabelWidth);

        _seed.Text = NewSeed();
        if (ShowsSeed)
        {
            _seed.TextChanged += _ => Changed?.Invoke();
            var seedRow = grid.AddRow("Seed", _seed, NewGameScreen.LabelWidth);
            var draw = new Button { Text = "New seed", FocusMode = Control.FocusModeEnum.None, TooltipText = "Draw another seed." };
            draw.Pressed += () =>
            {
                _seed.Text = NewSeed(); // setting the text from code raises no TextChanged
                Changed?.Invoke();
            };
            seedRow.AddChild(draw);
            var details = new Button { Text = Texts.Key("setup.details"), ToggleMode = true };
            timerRow.AddChild(details);
            seedRow.Visible = false;
            details.Toggled += visible => seedRow.Visible = visible;
        }

        return grid;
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
