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
public partial class ArmyActionStrip : GridContainer
{
    private readonly ArmyBarGroup _group;
    private readonly Button _split = new() { Text = Texts.Key("stack.split") };
    private readonly Button _one = new() { Text = Texts.Key("stack.one") };
    private readonly Button _spread = new() { Text = Texts.Key("stack.spread") };
    private readonly Button _singles = new() { Text = Texts.Key("stack.singles") };
    private readonly Button _gather = new() { Text = Texts.Key("stack.gather") };
    private readonly Button _send = new() { Text = Texts.Key("stack.send") };
    private readonly Button _sendKind = new() { Text = Texts.Key("stack.send-all") };
    private readonly Button _dismiss = new() { Text = Texts.Key("stack.dismiss") };

    private readonly bool _separateTransfer;
    private readonly int _iconSize;
    private Color? _selectionColour;

    public ArmyActionStrip(ArmyBarGroup group, bool separateTransfer = false, int iconSize = UiIcons.WindowSize, int columns = 8)
    {
        _group = group;
        _iconSize = iconSize;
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
        // The same order in a row or a narrow grid (ADR-696). Separate the last action with space, never a second frame.
        Columns = columns;
        AddThemeConstantOverride("h_separation", columns == 2 ? UiSpacing.Gap : UiSpacing.Cell);
        AddThemeConstantOverride("v_separation", UiSpacing.Cell);
        foreach (var (button, icon) in Icons)
        {
            button.WithIcon(icon, iconSize);
            UiFrames.Bevel(button, BevelKind.Button, padding: UiIcons.IconPadding);
            if (columns > 2 && button == (separateTransfer ? _sendKind : _dismiss))
            {
                var apart = new MarginContainer();
                apart.AddThemeConstantOverride("margin_left", UiSpacing.Section - UiSpacing.Cell);
                apart.AddChild(button);
                AddChild(apart);
            }
            else
            {
                AddChild(button);
            }
        }
    }

    /// <summary>
    /// Whether Delete may act now, besides the strip showing and no question open: the screen's own gate (the town screen's: no window open and
    /// nothing over it), so a stack picked there is not dismissed from a screen that covers it. Null: always.
    /// </summary>
    public Func<bool>? KeysAllowed { get; set; }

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
            _group.Status?.Invoke(Texts.Line(why));
            GetViewport().SetInputAsHandled();
        }
    }

    /// <summary>Greys each button with the picked stack's reason, and shows only what the group offers.</summary>
    public void Refresh()
    {
        var picked = _group.Picked;
        var stack = picked is null ? null : _group.ArmyAt(picked.Army)?[picked.Slot];
        if (stack is not null && _group.State?.Invoke() is { } state)
        {
            var selection = SlotOverlay.SelectionColour(state, state.CurrentPlayer.Id);
            if (selection != _selectionColour)
            {
                _selectionColour = selection;
                foreach (var button in Buttons)
                {
                    button.AddThemeColorOverride(UiTheme.SelectionColor, selection);
                }
            }
        }

        var other = picked is null ? null : _group.Other?.Invoke(picked.Army);
        var arrow = other is null ? "" : $" {other.Arrow}"; // the arrow is the picked stack's row's
        if (_group.Other is not null)
        {
            _send.Icon = CommandIcons.Facing(UiIcon.Send, _iconSize, other?.Arrow ?? "");
            _sendKind.Icon = CommandIcons.Facing(UiIcon.SendAll, _iconSize, other?.Arrow ?? "");
        }
        var to = other?.Name ?? Texts.Line("stack.other");
        _send.SetLabel(Texts.Line("stack.send") + arrow);
        _sendKind.SetLabel(_separateTransfer ? Texts.Line("exchange.kind") : Texts.Line("stack.send-all") + arrow);
        foreach (var button in new[] { _one, _spread, _singles, _gather })
        {
            button.Visible = _group.Arranges;
        }

        _sendKind.Visible = _group.Arranges && _group.Other is not null;
        _send.Visible = _sendKind.Visible && !_separateTransfer;
        _dismiss.Visible = _group.Dismisses && _group.Arranges;

        Show(_split, Texts.Line("stack.hint-split"), picked, stack, at => _group.Arrange(at, ArmyArrangement.SplitOne)?.Refusal);
        Show(_one, Texts.Line("stack.hint-one"), picked, stack, at => Reason(at, ArmyArrangement.SplitOne));
        Show(_spread, Texts.Line("stack.hint-spread"), picked, stack, at => Reason(at, ArmyArrangement.Spread));
        Show(_singles, Texts.Line("stack.hint-singles"), picked, stack, at => Reason(at, ArmyArrangement.Singles));
        Show(_gather, Texts.Line("stack.hint-gather"), picked, stack, at => Reason(at, ArmyArrangement.Gather));
        Show(_send, Texts.Line("stack.hint-send", ("to", to)), picked, stack,
            at => other is null ? Texts.Line("stack.no-target") : Reason(at, ArmyArrangement.SendStack));
        Show(_sendKind, Texts.Line("exchange.hint-kind", ("hero", to)), picked, stack,
            at => other is null ? Texts.Line("stack.no-target") : Reason(at, ArmyArrangement.SendKind));
        Show(_dismiss, Texts.Line("stack.hint-dismiss"), picked, stack,
            at => _group.Dismiss(at) is { } offer ? offer.Refusal : Texts.Line("stack.no-dismiss"));
    }

    private string? Reason(ArmySlot at, ArmyArrangement arrangement) =>
        _group.Arrange(at, arrangement) is { } offer ? offer.Refusal : Texts.Line("stack.unavailable");

    private static void Show(Button button, string what, ArmySlot? picked, CreatureStack? stack, Func<ArmySlot, string?> refusal)
    {
        var reason = picked is null || stack is null ? Texts.Line("stack.pick") : refusal(picked);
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
            _group.Status?.Invoke(Texts.Line("stack.refused", ("reason", _group.Arrange(picked, ArmyArrangement.SplitOne)?.Refusal ?? Texts.Line("stack.full"))));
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
            _group.Status?.Invoke(Texts.Line("stack.refused", ("reason", refusal)));
            return;
        }

        var name = state.Creatures.Get(stack.Creature).Name;
        ConfirmDialog.Open(this, Texts.Line("stack.amount", ("count", stack.Count), ("creature", name)),
            ConfirmDialog.Lines(Texts.Line("stack.loss")), Texts.Line("hero.dismiss-confirm"),
            () => _group.Send(offer), cancelFirst: true);
    }
}
