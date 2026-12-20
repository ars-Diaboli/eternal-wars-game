using EternalWars.Core.Domain.Localisation;
using EternalWars.Godot.UI.Hud;
using Godot;

namespace EternalWars.Godot.UI.Widgets;

/// <summary>One line of an <see cref="ActionMenu"/>: its text, why it is refused (null: it can be chosen), and what choosing it does.</summary>
public sealed record MenuAction(string Text, string? Refusal, Action Act);

/// <summary>
/// The action list of a focused stack or artifact (ADR-407's controller X, ADR-460): the buttons the mouse reaches by gesture or on the action
/// strip, as a list under the control, walked with the d-pad and chosen with A. A refused line is greyed with its reason as its tooltip.
/// </summary>
public static class ActionMenu
{
    /// <summary>Opens the list under <paramref name="near"/>; nothing when <paramref name="actions"/> is empty.</summary>
    public static void Open(Control near, IReadOnlyList<MenuAction> actions)
    {
        ArgumentNullException.ThrowIfNull(near);
        if (actions.Count == 0)
        {
            return;
        }

        // Information uses exactly the same sheet and anchor as right-click and controller Y.
        if (InfoWindowExtensions.Registered(near))
        {
            actions = [.. actions, new MenuAction(Texts.Line("info.inspect"), null, () => InfoWindowExtensions.Inspect(near))];
        }

        var menu = new PopupMenu();
        for (var i = 0; i < actions.Count; i++)
        {
            menu.AddItem(actions[i].Text, i);
            menu.SetItemDisabled(i, actions[i].Refusal is not null);
            menu.SetItemTooltip(i, actions[i].Refusal ?? "");
        }

        menu.IdPressed += id => actions[(int)id].Act();
        menu.WindowInput += e =>
        {
            // The controller's A chooses the line the d-pad reached (the ui actions take it only where the project maps it).
            if (e is InputEventJoypadButton { Pressed: true, ButtonIndex: JoyButton.A } && menu.GetFocusedItem() is var item and >= 0
                && !menu.IsItemDisabled(item))
            {
                menu.Hide();
                actions[item].Act();
            }
            else if (e is InputEventJoypadButton { Pressed: true, ButtonIndex: JoyButton.Y })
            {
                menu.Hide();
                InfoWindowExtensions.Inspect(near);
            }
            else if (e is InputEventJoypadButton { Pressed: true, ButtonIndex: JoyButton.B or JoyButton.X })
            {
                menu.Hide(); // B (or X again) closes the list
            }
        };
        menu.PopupHide += menu.QueueFree;
        near.AddChild(menu);
        var rect = near.GetGlobalTransformWithCanvas() * new Rect2(Vector2.Zero, near.Size);
        var screen = near.GetViewportRect().Size;
        var size = menu.GetContentsMinimumSize();
        var y = rect.End.Y + size.Y <= screen.Y ? rect.End.Y : Math.Max(0, rect.Position.Y - size.Y);
        var x = Math.Clamp(rect.Position.X, 0, Math.Max(0, screen.X - size.X));
        menu.Popup(new Rect2I((int)x, (int)y, 0, 0));
    }
}
