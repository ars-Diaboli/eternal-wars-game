using EternalWars.Core.Domain.Game;

namespace EternalWars.Core.Domain.Settings;

/// <summary>
/// How the screens explain and show things (ADR-118, UI-3; ADR-154; ADR-176). <see cref="DetailedTooltips"/> adds the formulas and the raw
/// numbers to the information windows; off by default. <see cref="Fog"/> is how the fog of war looks on the adventure map;
/// <see cref="ShowGrid"/> draws the tile grid over its ground (ADR-183; off by default). <see cref="Window"/> is whether the game fills the
/// screen (ADR-186; a window by default). <see cref="MapSort"/>, <see cref="MapSortReversed"/> and <see cref="MapSizeFilter"/> are how the
/// new-game screen's map lists are sorted and filtered (ADR-204; by name, every size, by default). <see cref="UiScalePercent"/> is the size of
/// the game's UI (ADR-309, ADR-672; 100 % by default; <see cref="ScaleFor"/> lowers it on a small window). <see cref="PanelOpacityPercent"/> is how
/// opaque the adventure HUD's panels are (ADR-310; 100 % by default), their rims staying whole. <see cref="BattleGrid"/> draws the cell grid
/// over the battlefield and <see cref="BattleReach"/> lights the cells the active stack can reach (ADR-314; both on by default): the combat
/// settings, beside the battle's animation speed (<see cref="SpeedSettings.Battle"/>). <see cref="Icons"/> and <see cref="Cursors"/> are the
/// independent icon and cursor finishes (ADR-421, ADR-700), both aluminium by default. <see cref="GroundClutter"/> scatters grass tufts,
/// pebbles, flowers, reeds and bones over the map's open ground (ADR-425; on by default), a graphics setting. <see cref="Hints"/> shows the
/// map events' hints, the prologue's lessons (ADR-474; on by default); off, the game answers them unseen. <see cref="Atmosphere"/> draws the
/// adventure map's atmosphere (ADR-488, ADR-489; on by default), a graphics setting: ambient occlusion, the valley mist, cloud shadows, the
/// colour grade, the wind in the trees, the birds and the fireflies; off, the map is drawn plainly in the day's light. <see cref="Graphics"/> is how
/// much the 3D scenes may cost the graphics card (ADR-530; <see cref="GraphicsQuality.High"/>, the whole look, by default): the lower levels
/// draw the same scenes more cheaply for weaker machines (<c>GraphicsLevel</c>). <see cref="Scaling"/> controls how the adventure map adjusts
/// its drawing resolution under load. <see cref="SceneryLod"/> adjusts how far the adventure map
/// keeps each reviewed scenery detail level (ADR-673; Medium keeps the existing thresholds). <see cref="Memory"/> is how much the game keeps loaded to spare
/// a later wait (ADR-558; <see cref="MemoryMode.Auto"/>, by the machine's free memory and the graphics level, by default; <c>MemoryPolicy</c>).
/// <see cref="Language"/> is the
/// screens' language, a text table's tag (ADR-496; English by default). Kept per computer in the settings file, like <see cref="SpeedSettings"/>; it changes no rule.
/// </summary>
public sealed record InterfaceSettings(
    bool DetailedTooltips = false,
    FogLook Fog = FogLook.Dark,
    bool ShowGrid = false,
    WindowMode Window = WindowMode.Windowed,
    MapSort MapSort = MapSort.Name,
    bool MapSortReversed = false,
    int MapSizeFilter = MapListView.AllSizes,
    int UiScalePercent = 100,
    int PanelOpacityPercent = 100,
    bool BattleGrid = true,
    bool BattleReach = true,
    IconStyle Icons = IconStyle.Aluminium,
    IconStyle Cursors = IconStyle.Aluminium,
    bool GroundClutter = true,
    bool Hints = true,
    bool Atmosphere = true,
    string Language = "en",
    GraphicsQuality Graphics = GraphicsQuality.High,
    MemoryMode Memory = MemoryMode.Auto,
    bool ShowObjectLabels = false,
    MapEdgeStyle MapEdge = MapEdgeStyle.CliffsAndMist,
    TransitionMode Transitions = TransitionMode.Normal,
    bool CinematicDepthOfField = true,
    SceneryLodQuality SceneryLod = SceneryLodQuality.Medium,
    int? FpsLimit = null,
    MapScaling Scaling = MapScaling.Auto)
{
    public const int MinUiScale = 100;
    public const int MaxUiScale = 200;
    public const int MinWindowHeight = 720;
    public const int MaxWindowHeight = 2560;
    public const int UiScale125MinWidth = 1600, UiScale125MinHeight = 900;
    public const int UiScale150MinHeight = 1080;
    public const int UiScale200MinHeight = 1440;

    /// <summary>The UI scales the game offers, in percent (ADR-309, ADR-672).</summary>
    public static IReadOnlyList<int> UiScales { get; } = [100, 125, 150, 200];

    private static readonly IReadOnlyList<int> UiScalesAt720 = [100];
    private static readonly IReadOnlyList<int> UiScalesAt900 = [100, 125];
    private static readonly IReadOnlyList<int> UiScalesAt1080 = [100, 125, 150];
    private static readonly IReadOnlyList<int> NarrowAt1080 = [100, 150];
    private static readonly IReadOnlyList<int> NarrowAt1440 = [100, 150, 200];

    /// <summary>The panel opacities the game offers, in percent (ADR-310).</summary>
    public static IReadOnlyList<int> PanelOpacities { get; } = [40, 60, 80, 100];

    /// <summary>Frames per second offered in Graphics. Zero explicitly removes the cap.</summary>
    public static IReadOnlyList<int> FpsLimits { get; } = [0, 30, 60, 75, 90, 120, 144, 165, 240];

    /// <summary>Missing preferences and a category reset use the build's default.</summary>
    public int EffectiveFpsLimit(bool debugBuild) => FpsLimit ?? (debugBuild ? 0 : 120);

    /// <summary>The smallest screen, in the UI's own pixels, the adventure HUD fits on whole (ADR-309): a UI scale never leaves less.</summary>
    public const int MinScaledWidth = 960, MinScaledHeight = 540;

    public static InterfaceSettings Default { get; } = new();

    /// <summary>The UI scales offered for a window size, including 100 % below the supported windowed minimum.</summary>
    public static IReadOnlyList<int> UiScalesForWindow(int width, int height) => height switch
    {
        >= UiScale200MinHeight => width >= UiScale125MinWidth ? UiScales : NarrowAt1440,
        >= UiScale150MinHeight => width >= UiScale125MinWidth ? UiScalesAt1080 : NarrowAt1080,
        >= UiScale125MinHeight when width >= UiScale125MinWidth => UiScalesAt900,
        _ => UiScalesAt720,
    };

    /// <summary>The nearest scale in the shared list; a tie chooses the smaller scale.</summary>
    public static int NormalizeUiScale(int percent)
    {
        var scale = Math.Clamp(percent, MinUiScale, MaxUiScale);
        return UiScales.MinBy(s => Math.Abs(s - scale));
    }

    /// <summary>The largest offered scale no greater than the user's normalized preference at this window size.</summary>
    public static int EffectiveUiScale(int preferredPercent, int width, int height)
    {
        var preferred = NormalizeUiScale(preferredPercent);
        return UiScalesForWindow(width, height).Last(scale => scale <= preferred);
    }

    /// <summary>
    /// The factor the UI is drawn at in a window of <paramref name="width"/> by <paramref name="height"/> pixels: the chosen scale (normalized),
    /// lowered as far as needed to leave the UI <see cref="MinScaledWidth"/> by <see cref="MinScaledHeight"/>, never below 1.
    /// </summary>
    public float ScaleFor(int width, int height)
    {
        var chosen = EffectiveUiScale(UiScalePercent, width, height) / 100f;
        var fits = Math.Min((float)width / MinScaledWidth, (float)height / MinScaledHeight);
        return Math.Max(1f, Math.Min(chosen, fits));
    }

    /// <summary>
    /// The same settings with the UI scale inside its range, as the map editor's preferences are, then on the nearest scale offered (the
    /// smaller of two as near); the panel opacity on the nearest one offered (the smaller of two as near); a graphics level the game does not
    /// know, the whole look; a memory mode it does not know, <see cref="MemoryMode.Auto"/>.
    /// </summary>
    public InterfaceSettings Normalized()
    {
        return this with
        {
            UiScalePercent = NormalizeUiScale(UiScalePercent),
            PanelOpacityPercent = PanelOpacities.MinBy(o => Math.Abs(o - PanelOpacityPercent)),
            Language = string.IsNullOrWhiteSpace(Language) ? "en" : Language.Trim(),
            Graphics = Enum.IsDefined(Graphics) ? Graphics : GraphicsQuality.High,
            Scaling = Enum.IsDefined(Scaling) ? Scaling : MapScaling.Auto,
            Fog = Enum.IsDefined(Fog) ? Fog : FogLook.Dark,
            MapEdge = Enum.IsDefined(MapEdge) ? MapEdge : MapEdgeStyle.CliffsAndMist,
            Transitions = Enum.IsDefined(Transitions) ? Transitions : TransitionMode.Normal,
            Memory = Enum.IsDefined(Memory) ? Memory : MemoryMode.Auto,
            SceneryLod = Enum.IsDefined(SceneryLod) ? SceneryLod : SceneryLodQuality.Medium,
            Icons = Enum.IsDefined(Icons) ? Icons : IconStyle.Aluminium,
            Cursors = Cursors is IconStyle.Aluminium or IconStyle.Coloured ? Cursors : IconStyle.Aluminium,
            FpsLimit = FpsLimit is int limit && FpsLimits.Contains(limit) ? limit : null,
        };
    }

    /// <summary>These settings with the other window mode (Alt+Enter).</summary>
    public InterfaceSettings WithWindowToggled() =>
        this with { Window = Window == WindowMode.Fullscreen ? WindowMode.Windowed : WindowMode.Fullscreen };

    /// <summary>How the map lists are sorted and filtered (a size that is no preset shows every map).</summary>
    public MapListView MapList() => new MapListView(MapSort, MapSortReversed).Filtered(MapSizeFilter);

    /// <summary>These settings with the map lists sorted and filtered as <paramref name="view"/>.</summary>
    public InterfaceSettings WithMapList(MapListView view) =>
        this with { MapSort = view.Sort, MapSortReversed = view.Reversed, MapSizeFilter = view.Size };
}

/// <summary>
/// The icon finishes in menu order (ADR-421, ADR-700). Cursors offer the first two. Fixed artwork keeps its own colours.
/// </summary>
public enum IconStyle
{
    /// <summary>Pale satin aluminium (ADR-312).</summary>
    Aluminium,

    /// <summary>Painted in colour.</summary>
    Coloured,

    /// <summary>Beige command icons with aluminium details.</summary>
    Beige,
}

/// <summary>How much the 3D scenes may cost the graphics card (ADR-530), in the order the settings list them; what each level draws is its <c>GraphicsLevel</c>.</summary>
public enum GraphicsQuality
{
    /// <summary>The whole look.</summary>
    High,

    /// <summary>The same look a little plainer, for a modest graphics card.</summary>
    Medium,

    /// <summary>As cheap as the map stays readable, for integrated graphics.</summary>
    Low,
}

/// <summary>Adventure map resolution choices in Graphics menu order. UI resolution is independent.</summary>
public enum MapScaling
{
    /// <summary>Adapt from native resolution on integrated graphics, fixed elsewhere.</summary>
    Auto,

    /// <summary>Always use the graphics preset's resolution.</summary>
    Fixed,

    /// <summary>Adapt resolution to load and scale with bilinear filtering.</summary>
    Dynamic,

    /// <summary>Adapt resolution to load and reconstruct detail with FSR 2.</summary>
    Fsr2,
}

/// <summary>How far the adventure map keeps finer scenery geometry (ADR-673).</summary>
public enum SceneryLodQuality
{
    /// <summary>Keeps finer scenery farther from the camera.</summary>
    High,

    /// <summary>The existing scenery switch distances.</summary>
    Medium,

    /// <summary>Switches to coarser scenery nearer the camera for weaker hardware.</summary>
    Low,
}

/// <summary>
/// How much the game keeps loaded to spare a later wait (ADR-558), in the order the settings list them; how many of a kind of thing each keeps
/// is its <c>MemoryPolicy</c>.
/// </summary>
public enum MemoryMode
{
    /// <summary>As much as the machine's free memory allows, one of each on the Low graphics level.</summary>
    Auto,

    /// <summary>As much as the game ever keeps, whatever the machine reports.</summary>
    KeepMore,

    /// <summary>One of each: the least memory, a wait (behind "Loading the town…") where another is needed.</summary>
    KeepLess,
}

/// <summary>Motion when changing screens, independent of movement and combat speeds.</summary>
public enum TransitionMode
{
    Normal,
    Reduced,
    Instant,
}

/// <summary>How the game's window shows (ADR-186).</summary>
public enum WindowMode
{
    /// <summary>A window on the desktop.</summary>
    Windowed,

    /// <summary>The whole screen, borderless at the screen's own size.</summary>
    Fullscreen,
}

/// <summary>Permanent boundary of explored land (ADR-610).</summary>
public enum MapEdgeStyle
{
    CliffsAndMist,
    OrnamentalFrame,
}

/// <summary>How the fog of war is drawn (ADR-176). All looks hide the same tiles.</summary>
public enum FogLook
{
    /// <summary>A starry void with drifting nebulae: the map floats in space.</summary>
    Dark,

    /// <summary>Sunlit cloud banks drifting over the hidden land.</summary>
    Clouds,

    /// <summary>Ink and parchment with a compass rose.</summary>
    Parchment,
}
