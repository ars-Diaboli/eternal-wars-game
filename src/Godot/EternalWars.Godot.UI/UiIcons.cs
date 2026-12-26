using System.Collections.Generic;
using Godot;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Godot.Shared.Art;
using EternalWars.Godot.Shared.Controls;

namespace EternalWars.Godot.UI;

/// <summary>The UI icons of <c>res://shared/textures/ui/icons/</c>, each found by its file name (<see cref="IconLibrary"/>, ADR-421).</summary>
public enum UiIcon
{
    Close,
    Confirm,
    ArrowLeft,
    ArrowRight,
    ArrowUp,
    ArrowDown,
    Plus,
    Minus,
    Ban,
    Settings,
    Hourglass,
    Move,
    SpellBook,
    Spells,
    Quests,
    PuzzleMap,
    Dig,
    EndTurn,
    SwitchLevel,
    Kingdom,
    Marketplace,
    ThievesGuild,
    Defend,
    Warcry,
    Retreat,
    Surrender,
    QuickCombat,
    AutoCombat,
    Cast,
    Hero,
    Undo,
    Redo,
    ZoomIn,
    ZoomOut,
    Save,
    Load,
    Lock,
    Unlock,
    Menu,

    // The adventure HUD's marks (icon-prompts.md, "Marks" and "Buttons"): the town list, the levels, the replay bar, the route's end.
    TownCanBuild,
    TownFullyBuilt,
    LevelSurface,
    LevelUnderground,
    Pause,
    NextTurn,
    NextDay,
    SkipToResult,
    TakeOver,
    RouteAttack,
    RouteVisit,
    RoutePickUp,
    RouteEnterTown,
    RouteMeetHero,

    // The map and template editor's icons (editor-icon-prompts.md): the tools, then the template's parts, then the plain commands and options.
    ToolTerrain,
    ToolRoad,
    ToolRiver,
    ToolHeight,
    ToolStartZone,
    ToolScatter,
    ToolObject,
    ToolMonster,
    ToolGrail,
    ToolLinkGates,
    ToolStamp,
    ToolMeasure,
    ToolSelect,
    ToolMove,
    ToolErase,
    ToolFill,
    ZoneStart,
    ZoneAiStart,
    ZoneTreasure,
    ZoneJunction,
    ConnectionNormal,
    ConnectionWide,
    ConnectionGate,
    ConnectionPortal,
    GuardGarrison,
    GuardBorder,
    GuardBorderGate,
    Cut,
    Copy,
    Paste,
    Duplicate,
    Delete,
    SelectAll,
    Deselect,
    Rotate,
    Mirror,
    Crop,
    Resize,
    Link,
    New,
    SaveAs,
    Quit,
    Play,
    Help,
    CommandPalette,
    PanelLeft,
    PanelBottom,
    PanelRight,
    PanelsHide,
    Eye,
    EyeOff,
    Inspector,
    Layers,
    Events,
    History,
    Output,
    Filter,
    Error,
    Warning,
    Favourite,
    FavouriteOff,
    HeightRaise,
    HeightLower,
    HeightLevel,
    HeightSmooth,
    BrushRound,
    BrushSquare,
    Generate,
    NewSeed,
    Arrange,
    MirrorVertical,
    MirrorHorizontal,
    MirrorDiagonal,
    StrengthNone,
    StrengthWeak,
    StrengthAverage,
    StrengthStrong,
    Grid,
    TopDown,
    Focus,
    WholeMap,
    GoTo,
    Bookmark,
    Map,
    Players,
    Conditions,
    WeekEvents,
    Rumours,
    Texts,
    ToolPanel,
    Overlays,
    Fairness,
    Minimap,
    ExportReport,
    ExportPicture,
    MapTab,
    TemplateTab,
    SampleMaps,
    Find,

    // The hero and exchange screens' buttons (icon-prompts.md, "Army and artifact buttons"): the action strip, the spine's swap, the hero's and its gear's.
    Split,
    SplitOne,
    Spread,
    Singles,
    Gather,
    Send,
    SendAll,
    GiveAll,
    Swap,
    Dismiss,
    DismissHero,
    Sort,
    TakeOffAll,
    Join,
    TakeApart,
    LevelUpOpen,
    FormationLoose,
    FormationTight,

    // The town screen's button grids (icon-prompts.md, "Town buttons"): its windows, its buildings, then its heroes' and armies' buttons.
    TownHall,
    Recruit,
    MageGuild,
    Tavern,
    Blacksmith,
    TownFort,
    Caravan,
    Transformer,
    BuildingInfo,
    UpgradeAll,
    Exchange,
    GarrisonEnter,
    GarrisonLeave,
    Governor,

    // Distinct commands that use the shared two-tone artwork (ADR-700).
    Wait,
    PlayFromHere,
    Trash,
    Resume,
    RecruitAll,
    TransferSelected,
    SplitSend,
    TransferArmy,
    TransferArtifacts,
    TransferMachines,
    SwapArmies,
    SwapGear,
    ReverseDirection,

    /// <summary>A globe: the language (ADR-773).</summary>
    Language,
}

/// <summary>
/// Puts the UI icons on buttons and tabs. The 128 px art is scaled down once per size with Lanczos (the canvas has no
/// mipmaps, so letting the button shrink it looked ragged) and cached. A missing file leaves the control as it was: the
/// apps still run before <c>tools/link-shared-assets.ps1</c>.
/// </summary>
public static class UiIcons
{
    /// <summary>The icon size next to a button's text.</summary>
    public const int ButtonSize = 18;

    private static readonly Dictionary<(UiIcon, int), Texture2D?> Cache = [];

    static UiIcons() => IconLibrary.StyleChanged += Cache.Clear;

    /// <summary>The icon at <paramref name="size"/> pixels, or null if its file is missing.</summary>
    public static Texture2D? Get(UiIcon icon, int size = ButtonSize)
    {
        if (Cache.TryGetValue((icon, size), out var cached))
        {
            return cached;
        }

        var texture = CommandIcons.Get(icon, size);
        if (texture is null && IconLibrary.Path(FileName(icon)) is { } path)
        {
            texture = LoadScaled(path, size, command: !UiTheme.Compact);
        }
        Cache[(icon, size)] = texture;
        return texture;
    }

    /// <summary>The icon named <paramref name="name"/> (<see cref="IconLibrary"/>) scaled to <paramref name="size"/> pixels square, or null if it is missing.</summary>
    internal static Texture2D? LoadNamed(string name, int size) => IconLibrary.Path(name) is { } path ? LoadScaled(path, size) : null;

    /// <summary>The image at <paramref name="path"/> scaled to <paramref name="size"/> pixels square, or null if the file is missing.</summary>
    internal static Texture2D? LoadScaled(string path, int size, bool command = false)
    {
        if (!ResourceLoader.Exists(path) || GD.Load<Texture2D>(path)?.GetImage() is not { } image)
        {
            return null;
        }

        if (image.IsCompressed())
        {
            image.Decompress();
        }

        image.Resize(size, size, Image.Interpolation.Lanczos);
        if (command && path.Contains("/alu/", StringComparison.Ordinal))
        {
            CommandIcons.Finish(image);
        }

        return ImageTexture.CreateFromImage(image);
    }

    /// <summary>An icon button's size in a bar or panel: the side panel's actions, the battle bar, the turn block (ADR-204).</summary>
    public const int BarSize = 48;

    /// <summary>An icon button's size inside a window or a row (ADR-204).</summary>
    public const int WindowSize = 32;

    /// <summary>An icon button's size on the status bar, whose line is <see cref="Hud.StatusBar.Height"/> tall.</summary>
    public const int StatusBarSize = 20;

    /// <summary>
    /// The metadata holding an icon-only button's label (its text and hotkey), which the <see cref="Hud.StatusBar"/> shows while the pointer is
    /// over it (ADR-204).
    /// </summary>
    public const string StatusLabelMeta = "status_label";

    /// <summary>Detail shown only in the status bar, without a hover popup.</summary>
    internal const string StatusDetailMeta = "status_detail";

    /// <summary>
    /// Whether the app shows an icon-only button's label on a status bar (the game, ADR-204); false (the map editor, which has none) puts the
    /// label into the button's tooltip instead. The app sets it before it builds its controls.
    /// </summary>
    public static bool LabelsOnStatusBar { get; set; } = true;

    /// <summary>The room round an icon-only button's icon, on each side: the button is the icon plus twice this, square.</summary>
    public const int IconPadding = 6;

    /// <summary>
    /// Shows <paramref name="icon"/> alone on a square button at <paramref name="size"/> pixels (ADR-204), which keeps its size in any
    /// container: its text becomes the label the status bar shows on hover (<see cref="StatusLabelMeta"/>; the tooltip when
    /// <see cref="LabelsOnStatusBar"/> is off), and the name smoke scripts press it by. With <paramref name="keepText"/> (the buttons along a
    /// window's bottom: OK, Cancel, Start, Back) the icon stands small before the text instead. The text stays if the icon is missing.
    /// </summary>
    public static T WithIcon<T>(this T button, UiIcon icon, int size = WindowSize, bool keepText = false) where T : Button =>
        Get(icon, keepText ? ButtonSize : size) is { } texture ? button.WithIcon(texture, size, keepText) : button;

    /// <summary>
    /// <see cref="WithIcon{T}(T, UiIcon, int, bool)"/> with a picture that is no <see cref="UiIcon"/> (a placeholder), drawn at
    /// <paramref name="size"/> pixels already.
    /// </summary>
    public static T WithIcon<T>(this T button, Texture2D texture, int size, bool keepText = false) where T : Button
    {
        button.Icon = texture;
        if (keepText)
        {
            return button;
        }

        button.IconAlignment = HorizontalAlignment.Center;
        var side = size + (2 * IconPadding);
        button.CustomMinimumSize = new Vector2(side, side);
        button.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin; // square, never stretched by its row or column
        button.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        Label(button, button.Text);
        return button;
    }

    /// <summary>
    /// Makes <paramref name="button"/> label-less like an icon-only button, for one that draws its own picture (a town list entry): its text
    /// becomes the label on the status bar.
    /// </summary>
    public static T WithoutText<T>(this T button) where T : Button
    {
        Label(button, button.Text);
        return button;
    }

    private static void Label(Button button, string label)
    {
        button.Text = "";
        button.AccessibilityName = label;
        button.SetMeta(StatusLabelMeta, label);
        button.SetMeta(Shared.Controls.AutoInput.LabelMeta, label);
        if (!LabelsOnStatusBar && string.IsNullOrEmpty(button.TooltipText))
        {
            button.TooltipText = label;
        }
    }

    /// <summary>
    /// Sets what a button says: an icon-only button's label (<see cref="WithIcon"/>), else its text. Code that renames a button after it was
    /// made ("Start anyway", the surrender's price) goes through here, so an icon-only button keeps showing only its icon.
    /// </summary>
    public static void SetLabel(this Button button, string label)
    {
        if (button.HasMeta(StatusLabelMeta))
        {
            Label(button, label);
        }
        else
        {
            button.Text = label;
        }
    }

    /// <summary>
    /// <see cref="SetLabel"/> with a label that is more than one key of the text table ("Wait [W]"), written again whenever the language changes.
    /// </summary>
    public static T WithLabel<T>(this T button, Func<string> label) where T : Button => button.Rewritten(b => b.SetLabel(label()));

    /// <summary>What the status bar says while the pointer is over <paramref name="control"/>: an icon-only button's label, then its tooltip.</summary>
    public static string StatusText(Control control)
    {
        var (label, tip) = StatusParts(control);
        return label.Length == 0 ? tip : tip.Length == 0 ? label : Texts.Labelled(label, tip);
    }

    /// <summary>
    /// The status bar's subject and detail (ADR-309). The detail comes from <see cref="StatusDetailMeta"/> when set, or from the control's tooltip.
    /// Either may be empty, and a detail that repeats the label is omitted.
    /// </summary>
    public static (string Label, string Tip) StatusParts(Control control)
    {
        var label = control.HasMeta(StatusLabelMeta) ? control.GetMeta(StatusLabelMeta).AsString() : "";
        var tip = control.HasMeta(StatusDetailMeta) ? control.GetMeta(StatusDetailMeta).AsString() : control.TooltipText;
        return (label, tip == label ? "" : tip);
    }

    /// <summary><paramref name="text"/> after <paramref name="icon"/>, for a heading that is no button; just the label if the icon is missing.</summary>
    public static Control IconLabel(UiIcon icon, string text)
    {
        var label = new Label { Text = text };
        if (Get(icon) is not { } texture)
        {
            return label;
        }

        var row = new HBoxContainer();
        row.AddChild(new TextureRect { Texture = texture, StretchMode = TextureRect.StretchModeEnum.KeepCentered });
        row.AddChild(label);
        return row;
    }

    /// <summary>Shows <paramref name="icon"/> on a tab's title.</summary>
    public static void WithTabIcon(this TabContainer tabs, int index, UiIcon icon)
    {
        if (Get(icon, 16) is { } texture)
        {
            tabs.SetTabIcon(index, texture);
        }
    }

    /// <summary>The icon's file name: its name in snake case (<see cref="UiIcon.SpellBook"/>: <c>spell_book</c>).</summary>
    public static string FileName(UiIcon icon)
    {
        var name = icon.ToString();
        var file = new System.Text.StringBuilder(name.Length + 4);
        for (var i = 0; i < name.Length; i++)
        {
            if (char.IsUpper(name[i]) && i > 0)
            {
                file.Append('_');
            }

            file.Append(char.ToLowerInvariant(name[i]));
        }

        return file.ToString();
    }
}
