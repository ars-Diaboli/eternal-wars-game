using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Events;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.Shared.Events;
using Godot;

namespace EternalWars.Godot.UI.Hud.HeroScreen;

/// <summary>
/// The army's formation on the hero screen (ADR-462): Loose and Tight as two buttons of which one is pressed, the army section's. A press sends
/// <see cref="SetFormationCommand"/>; the buttons follow <see cref="HeroFormationChanged"/>.
/// </summary>
internal sealed class HeroFormationSection : HeroSection
{
    private readonly Dictionary<ArmyFormation, Button> _buttons = [];

    public HeroFormationSection(IHeroSectionHost panel)
        : base(panel)
    {
        Row.AddThemeConstantOverride("separation", UiSpacing.Cell);
        var group = new ButtonGroup { AllowUnpress = false };
        foreach (var formation in Enum.GetValues<ArmyFormation>())
        {
            var button = new Button
            {
                Text = Formations.Name(formation),
                ToggleMode = true,
                ButtonGroup = group,
                TooltipText = Formations.Describe(formation),
            }.WithIcon(formation == ArmyFormation.Tight ? UiIcon.FormationTight : UiIcon.FormationLoose, keepText: true);
            button.SetMeta(AutoInput.LabelMeta, $"{Formations.Name(formation)} formation");
            button.Pressed += () => Choose(formation);
            _buttons[formation] = button;
            Row.AddChild(button);
        }
    }

    public HBoxContainer Row { get; } = new();

    protected override Node Anchor => Row;

    public override void Show(Hero hero)
    {
        foreach (var (formation, button) in _buttons)
        {
            button.SetPressedNoSignal(formation == hero.Formation);
            button.Modulate = formation == hero.Formation ? Colors.White : UiTheme.DimmedText; // the other one reads as not chosen
        }
    }

    protected override void Subscribe(RefreshScheduler refresh, IEventSubscriber events) => refresh.On<HeroFormationChanged>(events);

    private void Choose(ArmyFormation formation)
    {
        if (Shown is { } hero && hero.Formation != formation)
        {
            Run(new SetFormationCommand(State.CurrentPlayer.Id, hero.Id, formation));
        }
    }
}
