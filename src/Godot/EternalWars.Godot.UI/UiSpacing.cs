using Godot;

namespace EternalWars.Godot.UI;

/// <summary>
/// The one set of margins and gaps every panel uses (the spacing pass, ADR-118, ADR-163). <see cref="CreateTheme"/> turns them into theme
/// constants that <see cref="UiTheme"/> merges, with the colours, into the default theme at start, so containers space their children alike
/// without overrides of their own. Code that places controls itself (the HUD's corners, the battle HUD, the information window)
/// uses the same numbers.
/// </summary>
public static class UiSpacing
{
    /// <summary>Between the cells of a grid or a flow and between slots: army slots, paper-doll slots, the backpack.</summary>
    public const int Cell = 4;

    /// <summary>Fits eight 64 px slots in the single-row exchange backpack at 720p.</summary>
    public const int CompactBackpackGap = 3;

    /// <summary>Between hero portraits on screens below 768 px high.</summary>
    public const int CompactHeroGap = 3;

    /// <summary>Between the rows of a panel.</summary>
    public const int Row = 6;

    /// <summary>Between controls side by side in a row.</summary>
    public const int Gap = 8;

    /// <summary>Above a section's heading, so a panel's parts read as groups.</summary>
    public const int Section = 16;

    /// <summary>Inside a panel's border.</summary>
    public const int Padding = 8;

    /// <summary>Inside a hero screen panel's border, at its left and right (ADR-463).</summary>
    public const int PanelSide = 16;

    /// <summary>Inside a hero screen panel's border, at its top and bottom (ADR-463).</summary>
    public const int PanelEnd = 12;

    /// <summary>Inside the border of a screen or window over the map (town, hero, kingdom, menu, ...).</summary>
    public const int ScreenPadding = 16;

    /// <summary>From the window's edge to the HUD parts, and between them.</summary>
    public const int ScreenEdge = 8;

    /// <summary>Between the rows of a panel in the compact variant (the map editor).</summary>
    public const int CompactRow = 4;

    /// <summary>Between controls side by side in the compact variant.</summary>
    public const int CompactGap = 6;

    /// <summary>Inside a panel's border in the compact variant.</summary>
    public const int CompactPadding = 6;

    /// <summary>
    /// The spacing as a theme: containers' separations and panels' inner margins (the default panel box with margins added; <see cref="UiTheme"/>
    /// replaces it with its own). <paramref name="compact"/>: the tighter rows and gaps of a tool (the map editor).
    /// </summary>
    public static Theme CreateTheme(bool compact = false)
    {
        var theme = new Theme();
        var row = compact ? CompactRow : Row;
        theme.SetConstant("separation", "BoxContainer", row);
        theme.SetConstant("separation", "VBoxContainer", row);
        theme.SetConstant("separation", "HBoxContainer", compact ? CompactGap : Gap);
        foreach (var type in new[] { "GridContainer", "FlowContainer", "HFlowContainer", "VFlowContainer" })
        {
            theme.SetConstant("h_separation", type, Cell);
            theme.SetConstant("v_separation", type, Cell);
        }

        theme.SetConstant("separation", "HSplitContainer", Gap);
        theme.SetConstant("separation", "VSplitContainer", Gap);
        if (ThemeDB.GetDefaultTheme().GetStylebox("panel", "PanelContainer").Duplicate() is StyleBox panel)
        {
            panel.SetContentMarginAll(compact ? CompactPadding : Padding);
            theme.SetStylebox("panel", "PanelContainer", panel);
        }

        return theme;
    }

    /// <summary>Spaces a row of slots (an army) like the cells of a grid, <see cref="Cell"/> apart, as the paper doll beside it.</summary>
    public static T WithCellGap<T>(this T box) where T : BoxContainer
    {
        box.AddThemeConstantOverride("separation", Cell);
        return box;
    }

    /// <summary>A section's heading: <see cref="Section"/> of room above it, then the text in the heading face (<see cref="UiTheme.HeadingLabel"/>).</summary>
    public static Label AddHeading(this BoxContainer box, string text)
    {
        box.AddChild(Space(Section - Row));
        var label = new Label { Text = text, ThemeTypeVariation = UiTheme.HeadingLabel };
        box.AddChild(label);
        return label;
    }

    /// <summary>Room of <paramref name="height"/> pixels in a vertical box, between rows that belong to different groups.</summary>
    public static Control Space(float height) => new() { CustomMinimumSize = new Vector2(0, height), MouseFilter = Control.MouseFilterEnum.Ignore };
}
