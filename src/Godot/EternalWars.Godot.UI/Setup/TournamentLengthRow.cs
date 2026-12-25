using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;
using Godot;

namespace EternalWars.Godot.UI.Setup;

/// <summary>
/// A tournament's length on the new-game screen (ADR-366): "Shorter", the length in words ("14 days (2 weeks)"), "Longer"; a day a step up to 14
/// days, then a week a step up to 12 weeks (<see cref="TournamentRules.Step"/>). The length stays as set from one tournament map to the next.
/// </summary>
internal sealed class TournamentLengthRow
{
    private readonly Label _length = new() { HorizontalAlignment = HorizontalAlignment.Center, CustomMinimumSize = UiSizes.Width(170) };
    private readonly Button _shorter = new Button { Text = Texts.Key("setup.tournament.shorter"), FocusMode = Control.FocusModeEnum.None }.WithIcon(UiIcon.ArrowLeft);
    private readonly Button _longer = new Button { Text = Texts.Key("setup.tournament.longer"), FocusMode = Control.FocusModeEnum.None }.WithIcon(UiIcon.ArrowRight);

    public HBoxContainer Row { get; } = new() { Visible = false };

    /// <summary>The building days; the battle is on the day after the last.</summary>
    public int Days { get; private set; } = TournamentRules.DefaultDays;

    /// <summary>The player made the tournament shorter or longer.</summary>
    public event Action? Changed;

    public HBoxContainer Build()
    {
        Row.AddThemeConstantOverride("separation", UiSpacing.Gap);
        _shorter.TooltipText = Texts.Key("setup.tournament.shorter.tip");
        _longer.TooltipText = Texts.Key("setup.tournament.longer.tip");
        _shorter.Pressed += () => Set(TournamentRules.Step(Days, -1));
        _longer.Pressed += () => Set(TournamentRules.Step(Days, 1));
        _length.TooltipText = Texts.Key("setup.tournament.length.tip");
        Row.AddChild(_shorter);
        Row.AddChild(_length);
        Row.AddChild(_longer);
        Show(Days);
        return Row;
    }

    private void Set(int days)
    {
        Show(days);
        Changed?.Invoke();
    }

    private void Show(int days)
    {
        Days = days;
        _length.Text = TournamentRules.Length(days).Text;
        _shorter.Disabled = days == TournamentRules.Lengths[0];
        _longer.Disabled = days == TournamentRules.Lengths[^1];
    }
}
