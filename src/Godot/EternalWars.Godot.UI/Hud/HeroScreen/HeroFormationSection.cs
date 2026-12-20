using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Localisation;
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
    private readonly FormationDiagram _diagram = new();
    private readonly Label _caption = new() { ThemeTypeVariation = UiTheme.QuietLabel };

    public HeroFormationSection(IHeroSectionHost panel)
        : base(panel)
    {
        Row.AddChild(_diagram);
        var choices = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        Row.AddChild(choices);
        choices.AddChild(_caption);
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
            button.MouseEntered += () => Preview(formation);
            button.FocusEntered += () => Preview(formation);
            button.MouseExited += () => Preview(null);
            button.FocusExited += () => Preview(null);
            _buttons[formation] = button;
            choices.AddChild(button);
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

        Preview(null);
    }

    protected override void Subscribe(RefreshScheduler refresh, IEventSubscriber events) =>
        refresh.On<HeroFormationChanged>(events).On<ArmyChanged>(events).On<GarrisonChanged>(events);

    private void Preview(ArmyFormation? trial)
    {
        if (Shown is not { } hero)
        {
            return;
        }

        var formation = trial ?? hero.Formation;
        _caption.Text = formation == hero.Formation ? Texts.Line("hero.formation") : Texts.Line("hero.try-formation", ("formation", Formations.Name(formation)));
        var army = State.GarrisonOf(hero.Id)?.Garrison ?? hero.Army;
        _diagram.SetStacks(army.Stacks.Select(s =>
            new BattleStackSpec(State.Creatures.Get(s.Stack.Creature), s.Stack.Count, s.Slot)), formation);
    }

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

/// <summary>Troop columns seen from the attacker's edge. Numbers correspond to slots in the adjacent army bar.</summary>
internal sealed partial class FormationDiagram : Control
{
    private const int Columns = 10;
    private IReadOnlyList<(BattleStackSpec Stack, CellPosition Position)> _positions = [];

    public FormationDiagram()
    {
        CustomMinimumSize = UiSizes.Size(70, 120);
        MouseFilter = MouseFilterEnum.Stop;
    }

    public void SetStacks(IEnumerable<BattleStackSpec> stacks, ArmyFormation formation)
    {
        _positions = BattleSetup.FormationPositions(stacks, formation).ToList();
        TooltipText = string.Join('\n', _positions.Select(p => $"{p.Stack.SourceSlot + 1}  ·  {p.Stack.Count} {p.Stack.Creature.Name}")
            .Prepend(Formations.Describe(formation)));
        QueueRedraw();
    }

    public override void _Draw()
    {
        var cell = Math.Min(Size.X / Columns, Size.Y / BattleState.Height);
        var board = new Rect2(Vector2.Zero, new Vector2(Columns, BattleState.Height) * cell);
        board.Position = (Size - board.Size) / 2;
        DrawRect(board, UiTheme.Background);
        for (var y = 0; y <= BattleState.Height; y += 2)
        {
            var start = board.Position + Vector2.Down * (y * cell);
            DrawLine(start, start + Vector2.Right * board.Size.X, UiTheme.RimDim);
        }

        for (var x = 0; x <= Columns; x += 2)
        {
            var start = board.Position + Vector2.Right * (x * cell);
            DrawLine(start, start + Vector2.Down * board.Size.Y, UiTheme.RimDim);
        }

        var font = GetThemeDefaultFont();
        foreach (var (stack, at) in _positions)
        {
            var rect = new Rect2(board.Position + new Vector2(at.X, at.Y) * cell, Vector2.One * (stack.Creature.Size.Cells() * cell));
            DrawRect(rect, UiTheme.TextCaution);
            var baseline = rect.Position + Vector2.Down * ((rect.Size.Y + font.GetAscent(UiFonts.CaptionSize) - font.GetDescent(UiFonts.CaptionSize)) / 2);
            DrawString(font, baseline, (stack.SourceSlot + 1).ToString(System.Globalization.CultureInfo.InvariantCulture),
                HorizontalAlignment.Center, rect.Size.X, UiFonts.CaptionSize, UiTheme.Face);
        }
    }
}
