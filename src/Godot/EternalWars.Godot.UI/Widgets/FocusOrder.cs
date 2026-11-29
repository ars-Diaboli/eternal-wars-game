using Godot;

namespace EternalWars.Godot.UI.Widgets;

/// <summary>
/// A window's focus order for the keyboard and the controller (ADR-294): Tab and Shift+Tab, and the pad's directions, walk the controls in the
/// order given, wrapping at the ends. Controls added later (a section rebuilt) are chained again by the window that owns them.
/// </summary>
public static class FocusOrder
{
    /// <summary>Chains <paramref name="controls"/> (the hidden and the disabled left out) in this order, and lets each take the focus.</summary>
    public static void Chain(params Control?[] controls) => Chain((IEnumerable<Control?>)controls);

    /// <inheritdoc cref="Chain(Control?[])"/>
    public static void Chain(IEnumerable<Control?> controls)
    {
        var chain = controls.OfType<Control>().Where(c => c.FocusMode != Control.FocusModeEnum.None || c is BaseButton or global::Godot.Slider or SpinBox or LineEdit)
            .Where(c => c is not BaseButton { Disabled: true }).ToList();
        for (var i = 0; i < chain.Count; i++)
        {
            var control = chain[i];
            if (control.FocusMode == Control.FocusModeEnum.None)
            {
                control.FocusMode = Control.FocusModeEnum.All;
            }

            var next = chain[(i + 1) % chain.Count];
            var previous = chain[(i - 1 + chain.Count) % chain.Count];
            if (control.IsInsideTree() && next.IsInsideTree())
            {
                control.FocusNext = control.GetPathTo(next);
                control.FocusPrevious = control.GetPathTo(previous);
            }
            else
            {
                // Paths need the tree: chained once both are in it.
                var (from, to, back) = (control, next, previous);
                void Link()
                {
                    if (from.IsInsideTree() && to.IsInsideTree() && back.IsInsideTree())
                    {
                        from.FocusNext = from.GetPathTo(to);
                        from.FocusPrevious = from.GetPathTo(back);
                    }
                }

                Callable.From(Link).CallDeferred();
            }
        }
    }

    /// <summary>Whether <paramref name="event"/> moves the focus: Tab or Shift + Tab (exactly), an arrow or the d-pad.</summary>
    public static bool IsFocusKey(InputEvent @event) =>
        @event.IsActionPressed("ui_focus_next", exactMatch: true) || @event.IsActionPressed("ui_focus_prev", exactMatch: true)
        || @event.IsActionPressed("ui_left") || @event.IsActionPressed("ui_right") || @event.IsActionPressed("ui_up") || @event.IsActionPressed("ui_down");

    /// <summary>
    /// A focus key (<see cref="IsFocusKey"/>) while the focus is outside <paramref name="root"/> (the map's button that opened a screen, or none):
    /// <paramref name="chain"/>'s first control takes it, its last for a key going back. Whether it did; the caller then marks the key handled.
    /// </summary>
    public static bool Enter(Control root, IReadOnlyList<Control> chain, InputEvent @event)
    {
        if (chain.Count == 0 || (root.GetViewport().GuiGetFocusOwner() is { } owner && root.IsAncestorOf(owner)))
        {
            return false;
        }

        var backward = @event.IsActionPressed("ui_focus_prev", exactMatch: true) || @event.IsActionPressed("ui_up") || @event.IsActionPressed("ui_left");
        (backward ? chain[^1] : chain[0]).GrabFocus();
        return true;
    }

    /// <summary>The focusable controls under <paramref name="root"/> in tree order: what <see cref="Chain(IEnumerable{Control?})"/> takes for a window.</summary>
    public static IEnumerable<Control> Focusable(Node root)
    {
        foreach (var child in root.GetChildren())
        {
            if (child is Control { Visible: false })
            {
                continue;
            }

            if (child is BaseButton or global::Godot.Slider or SpinBox or LineEdit or TextEdit or ItemList or Tree)
            {
                yield return (Control)child;
                continue; // a button's own parts (the cost row) are not stops
            }

            foreach (var inner in Focusable(child))
            {
                yield return inner;
            }
        }
    }
}
