using EternalWars.Core.Domain.Localisation;
using EternalWars.Godot.UI.Widgets;
using Godot;

namespace EternalWars.Godot.UI.Hud;

/// <summary>Shared look of the screens that cover the map (town, hero, kingdom, ...).</summary>
public static class Screens
{
    /// <summary>
    /// Gives the panel a window's frame drawn by the shader (ADR-310), opaque whatever the panel opacity setting: the map and the HUD do not
    /// show through a screen or a question. Inside the frame it keeps <paramref name="padding"/> (by default a screen's,
    /// <see cref="UiSpacing.ScreenPadding"/>).
    /// </summary>
    public static void UseOpaqueBackground(this PanelContainer panel, int padding = UiSpacing.ScreenPadding)
    {
        panel.AddThemeStyleboxOverride("panel", UiFrames.Themed(BevelKind.Panel, padding, flat: UiFrames.Window(UiTheme.BorderBright, padding)));
    }

    /// <summary>
    /// Puts a screen's <paramref name="page"/> into <paramref name="panel"/> inside a scroll box that scrolls only when the page needs more room than
    /// the window leaves (ADR-460): the page fills the screen whenever it fits, so the screen looks as before, and on a small window or at a
    /// large UI scale nothing is out of reach. The box follows the focus, so the keyboard and the controller scroll it too.
    /// </summary>
    public static void AddScrollingPage(this PanelContainer panel, Control page)
    {
        var scroll = new ScrollContainer { FollowFocus = true };
        page.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        page.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        scroll.AddChild(page);
        panel.AddChild(scroll);
    }

    /// <summary>
    /// The panel of a screen before a game, over the <see cref="Setup.MenuBackground"/> picture: dark enough to read, a little of the picture
    /// showing through, with a screen's padding.
    /// </summary>
    public static void UseMenuPanel(this PanelContainer panel)
    {
        panel.AddThemeStyleboxOverride("panel", UiFrames.Themed(BevelKind.Panel, UiSpacing.ScreenPadding, opacity: UiTheme.MenuBackground.A,
            flat: UiTheme.Box(UiTheme.MenuBackground, UiTheme.Border, UiSpacing.ScreenPadding)));
    }

    /// <summary>
    /// The row of buttons along a window's bottom (OK, Cancel, Start, Back; ADR-204): with their text, as wide as their text, at the right.
    /// </summary>
    public static HBoxContainer ButtonRow(params Button[] buttons)
    {
        var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.End, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        row.AddThemeConstantOverride("separation", UiSpacing.Gap);
        foreach (var button in buttons)
        {
            button.SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd;
            row.AddChild(button);
        }

        return row;
    }

    /// <summary>
    /// A window's close button (ADR-225): the icon-only "×" (<see cref="UiIcon.Close"/>) at the end of its title row, which a spacer pushes to
    /// the window's top-right corner, as tall as the row's other buttons (<see cref="CloseButton"/>). Escape still closes the window where it did.
    /// </summary>
    public static Button AddCloseButton(this HBoxContainer header, Action close)
    {
        header.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        header.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore });
        var button = CloseButton(close);
        header.AddChild(button);
        return button;
    }

    /// <summary>
    /// The icon-only "×" (<see cref="UiIcon.Close"/>) for the end of a row: square and as tall as the other buttons of the row it is put in,
    /// so its top and bottom line up with theirs (a text button's height in a row without one: a window's title), its "×" in the same
    /// proportion as the other icons. It follows the row as its buttons change.
    /// </summary>
    public static Button CloseButton(Action close, string? label = null)
    {
        var button = new Button { Text = label ?? Texts.Key("common.close") }.WithIcon(UiIcon.Close);
        button.Pressed += close;
        button.TreeEntered += () =>
        {
            if (button.GetParent() is Container row && !button.HasMeta(FittedMeta))
            {
                button.SetMeta(FittedMeta, true);
                row.SortChildren += () => FitToRow(button, row);
            }
        };
        return button;
    }

    private const string FittedMeta = "close_fitted";

    /// <summary>
    /// Sizes the "×" to the tallest other (unflat, shown) button of its row as the row lays it out (one that fills the row's height is as
    /// tall as the row's other controls make it), or to a text button's height when there is none.
    /// </summary>
    private static void FitToRow(Button button, Container row)
    {
        var controls = row.GetChildren().OfType<Control>().Where(c => c != button && c.Visible).ToList();
        var rowHeight = controls.Select(c => c.GetCombinedMinimumSize().Y).DefaultIfEmpty(0).Max();
        var others = controls.OfType<Button>()
            .Where(b => !b.Flat)
            .Select(b => (b.SizeFlagsVertical & ~Control.SizeFlags.Expand) == Control.SizeFlags.Fill ? rowHeight : b.GetCombinedMinimumSize().Y)
            .ToList();
        var side = Mathf.Ceil(others.Count > 0 ? others.Max() : TextButtonHeight(button));
        if (Mathf.IsEqualApprox(button.CustomMinimumSize.Y, side))
        {
            return;
        }

        button.CustomMinimumSize = new Vector2(side, side);
        button.Icon = UiIcons.Get(UiIcon.Close, Math.Max(UiIcons.ButtonSize, (int)side - (2 * UiIcons.IconPadding))) ?? button.Icon;
    }

    /// <summary>How tall a button with one line of text is in the theme: its font's line and its frame's margins.</summary>
    private static float TextButtonHeight(Button button) =>
        button.GetThemeFont("font").GetHeight(button.GetThemeFontSize("font_size")) + button.GetThemeStylebox("normal").GetMinimumSize().Y;

    /// <summary>
    /// An opaque panel held in the middle of the screen. It grows to both sides as its content grows; with only the Center
    /// preset it grew right and down from the middle, past the screen's edge.
    /// </summary>
    public static void CenterAsScreen(this PanelContainer panel)
    {
        panel.UseOpaqueBackground();
        panel.GrowHorizontal = Control.GrowDirection.Both;
        panel.GrowVertical = Control.GrowDirection.Both;
        panel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center);
    }
}
