using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Localisation;
using Godot;

namespace EternalWars.Godot.UI.Widgets;

/// <summary>
/// The buttons that act on the stack picked in an <see cref="ArmyBarGroup"/> (ADR-407), so the keyboard and the controller reach every army
/// gesture: Split (the split dialog into a free slot), One, Spread, Singles and Gather where the group arranges, Send and Send all toward the
/// group's other army, and Dismiss (Delete, or a stack dragged onto it; asks first). Each greys with the reason the core gives, in its tooltip.
/// It reads the pick anew whenever the pick changes or a bar of the group shows its army again.
/// </summary>
public partial class ArmyActionStrip : HFlowContainer
{
    private readonly ArmyBarGroup _group;
    private readonly Button _split = new Button { Text = "Split" }.WithIcon(UiIcon.Split, keepText: true);
    private readonly Button _one = new Button { Text = "One" }.WithIcon(UiIcon.SplitOne, keepText: true);
    private readonly Button _spread = new Button { Text = "Spread" }.WithIcon(UiIcon.Spread, keepText: true);
    private readonly Button _singles = new Button { Text = "Singles" }.WithIcon(UiIcon.Singles, keepText: true);
    private readonly Button _gather = new Button { Text = "Gather" }.WithIcon(UiIcon.Gather, keepText: true);
    private readonly Button _send = new Button { Text = "Send" }.WithIcon(UiIcon.Send, keepText: true);
    private readonly Button _sendKind = new Button { Text = "Send all" }.WithIcon(UiIcon.SendAll, keepText: true);
    private readonly Button _dismiss = new Button { Text = "Dismiss" }.WithIcon(UiIcon.Dismiss, keepText: true);

    private readonly bool _separateTransfer;

    public ArmyActionStrip(ArmyBarGroup group, bool separateTransfer = false)
    {
        _group = group;
        _separateTransfer = separateTransfer;
        _split.Pressed += Split;
        _one.Pressed += () => Arrange(ArmyArrangement.SplitOne);
        _spread.Pressed += () => Arrange(ArmyArrangement.Spread);
        _singles.Pressed += () => Arrange(ArmyArrangement.Singles);
        _gather.Pressed += () => Arrange(ArmyArrangement.Gather);
        _send.Pressed += () => Arrange(ArmyArrangement.SendStack);
        _sendKind.Pressed += () => Arrange(ArmyArrangement.SendKind);
        _dismiss.Pressed += () =>
        {
            if (_group.Picked is { } picked)
            {
                AskDismiss(picked);
            }
        };
        _dismiss.SetDragForwarding(
            Callable.From<Vector2, Variant>(_ => default),
            Callable.From<Vector2, Variant, bool>((_, data) => data.Obj is StackDragPayload held && held.Group == _group && _group.Dismiss(held.From!) is not null),
            Callable.From<Vector2, Variant>((_, data) =>
            {
                if (data.Obj is StackDragPayload { From: { } from } held && held.Group == _group)
                {
                    AskDismiss(from);
                }
            }));
        foreach (var button in Buttons)
        {
            AddChild(button);
        }
    }

    /// <summary>
    /// Whether Delete may act now, besides the strip showing and no question open: the screen's own gate (the town screen's: no window open and
    /// nothing over it), so a stack picked there is not dismissed from a screen that covers it. Null: always.
    /// </summary>
    public Func<bool>? KeysAllowed { get; set; }

    /// <summary>
    /// Lays the buttons out <paramref name="columns"/> to a row, each <paramref name="width"/> wide, so the strip stands beside the rows as a
    /// block instead of under them (the town screen's).
    /// </summary>
    public void InColumns(int columns, float width)
    {
        foreach (var button in Buttons)
        {
            button.CustomMinimumSize = new Vector2(width, button.CustomMinimumSize.Y);
            button.Alignment = HorizontalAlignment.Left;
        }

        // Room for the gaps even before the theme's are known (outside the tree): a column more would still not fit.
        CustomMinimumSize = new Vector2((columns * width) + ((columns - 1) * Math.Max(GetThemeConstant("h_separation"), 12)), 0);
    }

    /// <summary>
    /// Makes the buttons squares of their icons alone, <paramref name="columns"/> to a row, as the adventure HUD's action grid (the town
    /// screen's): each one's name becomes its label on the status bar and the name scripts press it by.
    /// </summary>
    public void AsIcons(int columns, int iconSize)
    {
        foreach (var (button, icon) in Icons)
        {
            button.WithIcon(icon, iconSize);
            UiFrames.Bevel(button, BevelKind.Button, padding: UiIcons.IconPadding); // the theme's wider margins would stretch it
        }

        AddThemeConstantOverride("h_separation", UiSpacing.Cell);
        AddThemeConstantOverride("v_separation", UiSpacing.Cell);
        var side = iconSize + (2 * UiIcons.IconPadding);
        CustomMinimumSize = new Vector2((columns * side) + ((columns - 1) * UiSpacing.Cell), 0);
    }

    /// <summary>
    /// The action list of the stack in <paramref name="at"/> (the Menu key, the controller's X; ADR-460): the stack is picked, then each button
    /// the strip shows for it, greyed with its reason. Empty for an empty slot.
    /// </summary>
    public IReadOnlyList<MenuAction> Actions(ArmySlot at)
    {
        if (_group.ArmyAt(at.Army)?[at.Slot] is null)
        {
            return [];
        }

        _group.Picked = at; // the strip greys its buttons for it
        Refresh();
        var actions = Buttons.Where(b => b.Visible || (_separateTransfer && b == _send))
            .Select(b => new MenuAction(b.Text.Length > 0 ? b.Text : UiIcons.StatusParts(b).Label, b.Disabled ? b.TooltipText : null, () => b.EmitSignal(BaseButton.SignalName.Pressed)))
            .ToList();
        return actions;
    }

    /// <summary>The strip's buttons, for a window's focus order.</summary>
    public IReadOnlyList<Button> Buttons => [_split, _one, _spread, _singles, _gather, _send, _sendKind, _dismiss];

    internal Button SendKind => _sendKind;

    private IEnumerable<(Button Button, UiIcon Icon)> Icons =>
    [
        (_split, UiIcon.Split), (_one, UiIcon.SplitOne), (_spread, UiIcon.Spread), (_singles, UiIcon.Singles), (_gather, UiIcon.Gather),
        (_send, UiIcon.Send), (_sendKind, UiIcon.SendAll), (_dismiss, UiIcon.Dismiss),
    ];

    public override void _EnterTree()
    {
        _group.PickChanged += Refresh; // while in the tree only: the group outlives the strip
        _group.Shown += Refresh;
        Refresh();
    }

    public override void _ExitTree()
    {
        _group.PickChanged -= Refresh;
        _group.Shown -= Refresh;
    }

    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (@event is not InputEventKey { Pressed: true, Echo: false, Keycode: Key.Delete } || !IsVisibleInTree() || ConfirmDialog.AnyOpen
            || KeysAllowed?.Invoke() == false || _group.Picked is not { } picked)
        {
            return;
        }

        if (_group.Dismiss(picked) is not null)
        {
            AskDismiss(picked);
            GetViewport().SetInputAsHandled();
        }
        else if (!_group.Dismisses && _group.NoDismissal is { } why)
        {
            _group.Status?.Invoke(why);
            GetViewport().SetInputAsHandled();
        }
    }

    /// <summary>Greys each button with the picked stack's reason, and shows only what the group offers.</summary>
    public void Refresh()
    {
        var picked = _group.Picked;
        var stack = picked is null ? null : _group.ArmyAt(picked.Army)?[picked.Slot];
        var other = picked is null ? null : _group.Other?.Invoke(picked.Army);
        var arrow = other is null ? "" : $" {other.Arrow}"; // the arrow is the picked stack's row's
        var to = other?.Name ?? "the other army";
        _send.SetLabel($"Send{arrow}");
        _sendKind.SetLabel(_separateTransfer ? Texts.Line("exchange.kind") : $"Send all{arrow}");
        foreach (var button in new[] { _one, _spread, _singles, _gather })
        {
            button.Visible = _group.Arranges;
        }

        _sendKind.Visible = _group.Arranges && _group.Other is not null;
        _send.Visible = _sendKind.Visible && !_separateTransfer;
        _dismiss.Visible = _group.Dismisses && _group.Arranges;

        Show(_split, "Split: how many go to a free slot of the row (Shift+drag)", picked, stack, at => _group.Arrange(at, ArmyArrangement.SplitOne)?.Refusal);
        Show(_one, "One: split off one creature into the first free slot (Ctrl+click)", picked, stack, at => Reason(at, ArmyArrangement.SplitOne));
        Show(_spread, "Spread: share the stack evenly with the free slots (Alt+click)", picked, stack, at => Reason(at, ArmyArrangement.Spread));
        Show(_singles, "Singles: one creature into every free slot (Ctrl+Alt+click)", picked, stack, at => Reason(at, ArmyArrangement.Singles));
        Show(_gather, "Gather: every stack of this creature into this one (Shift+Alt+click)", picked, stack, at => Reason(at, ArmyArrangement.Gather));
        Show(_send, $"Send: the stack to {to} (the arrow badge on the stack; Shift: how many)", picked, stack,
            at => other is null ? "No army across to send to." : Reason(at, ArmyArrangement.SendStack));
        Show(_sendKind, Texts.Line("exchange.hint-kind", ("hero", to)), picked, stack,
            at => other is null ? "No army across to send to." : Reason(at, ArmyArrangement.SendKind));
        Show(_dismiss, "Dismiss: the stack leaves for good, after a question (Delete; or drag a stack here)", picked, stack,
            at => _group.Dismiss(at) is { } offer ? offer.Refusal : "Stacks are not dismissed here.");
    }

    private string? Reason(ArmySlot at, ArmyArrangement arrangement) =>
        _group.Arrange(at, arrangement) is { } offer ? offer.Refusal : "Not here.";

    private static void Show(Button button, string what, ArmySlot? picked, CreatureStack? stack, Func<ArmySlot, string?> refusal)
    {
        var reason = picked is null || stack is null ? "Pick a stack first." : refusal(picked);
        button.Disabled = reason is not null;
        button.TooltipText = reason is null ? what : $"{what}\n{reason}";
    }

    private void Arrange(ArmyArrangement arrangement)
    {
        if (_group.Picked is { } picked)
        {
            _group.Send(_group.Arrange(picked, arrangement));
        }
    }

    /// <summary>Split: the split dialog for the picked stack, into the first free slot of its row.</summary>
    private void Split()
    {
        if (_group.Picked is not { } picked || _group.ArmyAt(picked.Army) is not { } army || army[picked.Slot] is not { } stack
            || _group.State?.Invoke() is not { } state)
        {
            return;
        }

        var free = Enumerable.Range(0, Army.SlotCount).FirstOrDefault(s => army[s] is null, -1);
        if (free < 0 || stack.Count < 2)
        {
            _group.Status?.Invoke($"Refused: {_group.Arrange(picked, ArmyArrangement.SplitOne)?.Refusal ?? "The army has no free slot."}");
            return;
        }

        _group.OpenSplit(this, picked, new ArmySlot(picked.Army, free), stack.Count, state.Creatures.Get(stack.Creature).Name);
    }

    /// <summary>Dismiss: the reason it cannot, or the question, then <see cref="Core.Domain.Commands.DismissStackCommand"/> (ADR-296).</summary>
    private void AskDismiss(ArmySlot at)
    {
        if (_group.Dismiss(at) is not { } offer || _group.ArmyAt(at.Army)?[at.Slot] is not { } stack || _group.State?.Invoke() is not { } state)
        {
            return;
        }

        if (offer.Refusal is { } refusal)
        {
            _group.Status?.Invoke($"Refused: {refusal}");
            return;
        }

        var name = state.Creatures.Get(stack.Creature).Name;
        ConfirmDialog.Open(this, "Dismiss", ConfirmDialog.Lines($"Dismiss {stack.Count} {name} for good? Nothing is paid back."), "Dismiss",
            () => _group.Send(offer));
    }
}
