using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Events;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.Shared.Events;
using Godot;

namespace EternalWars.Godot.UI.Hud.HeroScreen;

/// <summary>
/// The army's formation on the hero screen (ADR-462, ADR-481): Loose and Tight as two radio buttons, the army section's, each with its icon
/// before the name. A press sends
/// <see cref="SetFormationCommand"/>; the buttons follow <see cref="HeroFormationChanged"/>.
/// </summary>
internal sealed class HeroFormationSection : HeroSection
{
    private readonly Dictionary<ArmyFormation, CheckBox> _buttons = [];

    public HeroFormationSection(IHeroSectionHost panel)
        : base(panel)
    {
        Row.AddThemeConstantOverride("separation", UiSpacing.Cell);
        var group = new ButtonGroup { AllowUnpress = false };
        foreach (var formation in Enum.GetValues<ArmyFormation>())
        {
            var button = new CheckBox // in a group: drawn as a radio button
            {
                Text = Formations.Name(formation),
                ButtonGroup = group,
                TooltipText = Formations.Describe(formation),
            }.WithIcon(Icon(formation), keepText: true);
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
        }
    }

    protected override void Subscribe(RefreshScheduler refresh, IEventSubscriber events) => refresh.On<HeroFormationChanged>(events);

    private static UiIcon Icon(ArmyFormation formation) => formation switch
    {
        ArmyFormation.Tight => UiIcon.FormationTight,
        _ => UiIcon.FormationLoose,
    };

    private void Choose(ArmyFormation formation)
    {
        if (Shown is { } hero && hero.Formation != formation)
        {
            Run(new SetFormationCommand(State.CurrentPlayer.Id, hero.Id, formation));
        }
    }
}
