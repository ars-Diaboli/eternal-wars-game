using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using EternalWars.Godot.Shared.Map;
using Godot;

namespace EternalWars.Godot.UI.Widgets;

/// <summary>
/// The small things laid over a slot's face (<see cref="ArmyBar"/>'s stacks, <see cref="ArtifactTile"/>): a count, a badge to click, a mark, each in
/// a corner a little inside the frame, outlined in black so it reads on any picture.
/// </summary>
internal static class SlotOverlay
{
    /// <summary>Selection and drop targets use the owner's assigned colour, with no inferred seat colour for unowned slots.</summary>
    public static Color SelectionColour(GameState state, PlayerId? owner) =>
        !UiTheme.HighContrast && owner is { } id && state.HasPlayer(id) ? Palette.ForPlayer(state, id) : UiTheme.BorderBright;

    /// <summary>A clickable badge: <paramref name="text"/> in <paramref name="color"/>, with its tooltip.</summary>
    public static Label Badge(string text, string tooltip, Color color)
    {
        var badge = new Label { Text = text, TooltipText = tooltip, MouseFilter = Control.MouseFilterEnum.Stop };
        badge.AddThemeColorOverride("font_color", color);
        Outline(badge);
        return badge;
    }

    /// <summary>A black outline round the label's letters.</summary>
    public static void Outline(Label label)
    {
        label.AddThemeColorOverride("font_outline_color", Colors.Black);
        label.AddThemeConstantOverride("outline_size", 4);
    }

    /// <summary>
    /// <paramref name="control"/> laid over the slot at <paramref name="corner"/> (a corner, or <see cref="Control.LayoutPreset.FullRect"/> for the
    /// whole face), <paramref name="inset"/> inside its frame. It lets the mouse through unless it stops it itself (a badge).
    /// </summary>
    public static Control Place(Control control, Control.LayoutPreset corner, int inset = 4)
    {
        if (control.MouseFilter != Control.MouseFilterEnum.Stop)
        {
            control.MouseFilter = Control.MouseFilterEnum.Ignore;
        }

        var margin = new MarginContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        foreach (var side in new[] { "left", "right", "top", "bottom" })
        {
            margin.AddThemeConstantOverride($"margin_{side}", inset);
        }

        margin.AddChild(control);
        margin.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        control.SizeFlagsHorizontal = corner switch
        {
            Control.LayoutPreset.BottomRight or Control.LayoutPreset.TopRight => Control.SizeFlags.ShrinkEnd,
            Control.LayoutPreset.TopLeft or Control.LayoutPreset.BottomLeft => Control.SizeFlags.ShrinkBegin,
            Control.LayoutPreset.Center => Control.SizeFlags.ShrinkCenter,
            _ => Control.SizeFlags.Fill,
        };
        control.SizeFlagsVertical = corner switch
        {
            Control.LayoutPreset.BottomRight or Control.LayoutPreset.BottomLeft => Control.SizeFlags.ShrinkEnd,
            Control.LayoutPreset.TopRight or Control.LayoutPreset.TopLeft => Control.SizeFlags.ShrinkBegin,
            Control.LayoutPreset.Center => Control.SizeFlags.ShrinkCenter,
            _ => Control.SizeFlags.Fill,
        };
        return margin;
    }

    /// <summary>Whether the mouse is over <paramref name="control"/> now (a hover badge stays while it is, even over the badge itself).</summary>
    public static bool Hovered(Control control) =>
        GodotObject.IsInstanceValid(control) && control.IsVisibleInTree() && control.GetGlobalRect().HasPoint(control.GetGlobalMousePosition());
}
