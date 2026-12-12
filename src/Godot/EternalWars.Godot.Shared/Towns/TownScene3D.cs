using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Settings;
using EternalWars.Core.Domain.Towns;
using EternalWars.Godot.Shared.Effects;
using EternalWars.Godot.Shared.Events;
using EternalWars.Godot.Shared.Map;
using Godot;

namespace EternalWars.Godot.Shared.Towns;

/// <summary>
/// The town screen's 3D scene (the town screen plan's step 3, ADR-297): a town's layout (<c>scenes/towns/&lt;town&gt;.tscn</c>, <see cref="TownLayout"/>)
/// with its own camera, light and <see cref="WorldEnvironment"/>, shown behind the town screen's bars while that screen is open; the game app hides the
/// adventure world meanwhile, as it does for a battle (<see cref="Opened"/>, <see cref="Closed"/>). The layout's <c>Marker3D</c> plots are named after
/// <see cref="TownOverview.PlotNode"/>; each shows its building as the town's <see cref="TownOverview"/> has it (<see cref="TownPlot"/>). Input is mapped
/// by the screen that holds it: <see cref="Hover"/> raises <see cref="BuildingHovered"/>, <see cref="Pick"/> raises <see cref="BuildingPicked"/>. The
/// plots follow <see cref="TownBuilt"/>, <see cref="DwellingBuilt"/>, <see cref="TownBuildingDowngraded"/> and the new day while it is open. One layout
/// stays loaded, out of the tree while the scene is closed. A layout missing a plot for one of the town type's buildings or lines reports an error
/// when it loads (smoke <c>game-town-layouts</c>). Besides the plots the layout shows the town's <see cref="TownScenery"/> (<see cref="TownDressing"/>,
/// ADR-301): streets and houses by the town hall's level, the walls as the siege has them, banners in the owner's colour and the garrison hero's
/// banner on the keep; they follow the owner and the garrison hero too.
/// The scene composes its parts (ADR-456): the camera (<see cref="TownCamera"/>, TOWN-14, ADR-302) starts at the hero shot each time a town opens;
/// the player turns it (<see cref="Turn"/>) and zooms it (<see cref="Zoom"/>); <see cref="FocusOn"/> eases it toward a building whose window has
/// opened, and <see cref="Unfocus"/> back. Hover and pick (<see cref="TownHover"/>, ADR-304): <see cref="Step"/> walks the pickable plots as a ring
/// round the plots' middle (the controller's way in) and <see cref="PickHovered"/> picks the one reached; <see cref="ShowGhost"/> ("Show in town" in
/// the Hall) keeps a ghost of a level not built yet on its plot, the camera eased toward it, until <see cref="HideGhost"/>. The construction scene
/// (<see cref="ConstructionScene"/>, ADR-304): on <see cref="TownBuilt"/> or <see cref="DwellingBuilt"/> for the town shown, the camera eases to the
/// plot while the new building rises, then eases back: 1.5 s at normal speed, shorter or longer by <see cref="Speed"/> (ADR-090), none at instant
/// speed; a click cuts it short (<see cref="FinishConstruction"/>). Loading (<see cref="TownLayoutLoader"/>, TOWN-23, ADR-306): <see cref="Prepare"/>
/// loads a town's layout in the background while the scene is closed, so it opens at once. The sky (<see cref="TownSky"/>).
/// </summary>
public partial class TownScene3D : Node3D
{
    /// <summary>Where the layouts are: one scene per town type.</summary>
    public const string LayoutFolder = "res://shared/scenes/towns/";

    /// <summary>Where the town types' sky paintings are (<c>bg_town_&lt;town&gt;.jpg</c>, ui-element-prompts.md).</summary>
    public const string SkyFolder = "res://shared/textures/ui/backgrounds/towns/";

    /// <summary>How far the player may turn the hero shot either way (TOWN-14).</summary>
    public const float MaxTurnDegrees = TownCamera.MaxTurnDegrees;

    /// <summary>How long the construction scene plays at normal speed (TOWN-14).</summary>
    public const double ConstructionSeconds = 1.5;

    private readonly TownCamera _camera = new() { Name = "TownCamera", Fov = 40, Far = 1500 };
    private readonly TownLayoutLoader _loads = new();
    private readonly TownHover _hover;
    private readonly List<string> _builds = [];
    private GameSession _session = null!;
    private TownLayout? _layout;
    private MapObjectId? _town;
    private ConstructionScene? _construction;
    private GraphicsLevel _graphics = GraphicsLevel.High;

    public TownScene3D() => _hover = new TownHover(_camera, () => _layout?.Plots.Values ?? [], info => BuildingHovered?.Invoke(info));

    /// <summary>The scene was shown (the app hides the adventure world, its light and its camera).</summary>
    public event Action? Opened;

    /// <summary>The scene was taken down (the app shows the adventure world again).</summary>
    public event Action? Closed;

    /// <summary>The pointer came to a shown plot, or left every plot (null).</summary>
    public event Action<PlotInfo?>? BuildingHovered;

    /// <summary>A shown plot, or land the town can still build on, was clicked (or reached by <see cref="Step"/> and picked).</summary>
    public event Action<PlotInfo>? BuildingPicked;

    /// <summary>The construction scene of a new building began (the screen closes the window over it).</summary>
    public event Action<PlotInfo>? ConstructionStarted;

    /// <summary>The colour of the outline round the building under the pointer: the UI's bronze, set by the screen.</summary>
    public Color HighlightColour
    {
        get => _hover.Colour;
        set => _hover.Colour = value;
    }

    /// <summary>How fast the construction scene plays (ADR-090): the own heroes' speed, set by the app.</summary>
    public Func<AnimationSpeed> Speed { get; set; } = () => AnimationSpeed.Normal;

    /// <summary>What the graphics level draws (ADR-530): the layout's own ambient occlusion and bloom only where it draws them; set by the app.</summary>
    public GraphicsLevel Graphics
    {
        get => _graphics;
        set
        {
            _graphics = value;
            if (IsOpen)
            {
                ApplyGraphics();
            }
        }
    }

    /// <summary>A construction scene is playing.</summary>
    public bool IsConstructing => _construction is not null;

    /// <summary>
    /// Whether a building put up on the plot <paramref name="plotId"/> (a building's or a line's) of the town shown plays its construction scene:
    /// at every speed but instant, on a plot the layout has. Asked as the building goes up, before the plots show it;
    /// <see cref="StartConstruction"/> asks again once they do (the plot shown, with its info), which holds for a building the town has.
    /// </summary>
    public bool PlaysConstruction(string plotId) => SpeedSettings.Seconds(Speed(), ConstructionSeconds) > 0 && _layout?.Plot(plotId) is not null;

    /// <summary>A ghost of a building shows on its plot ("Show in town", <see cref="ShowGhost"/>).</summary>
    public bool HasGhost => _hover.Pinned is not null;

    public bool IsOpen => _town is not null;

    /// <summary>The town shown, while open.</summary>
    public MapObjectId? Town => _town;

    /// <summary>The town type whose layout is loaded (shown, or kept out of the tree while closed), if any.</summary>
    public string? LoadedType => _layout?.Type;

    /// <summary>The town type whose layout is loading in the background (<see cref="Prepare"/>), if any.</summary>
    public string? PreparingType => _loads.PreparingType;

    /// <summary>
    /// How long the last <see cref="Open"/> of a town took, from the map or switched to, in milliseconds (TOWN-23: under a second; the budget
    /// overlay shows it, ADR-308).
    /// </summary>
    public double LastOpenMilliseconds { get; private set; }

    public Camera3D Camera => _camera;

    /// <summary>
    /// How far the player has turned the hero shot, in degrees: + circles the camera to the right, as E turns the adventure map's; at most
    /// <see cref="MaxTurnDegrees"/> either way.
    /// </summary>
    public float TurnDegrees => _camera.TurnDegrees;

    /// <summary>The zoom step: 0 is the hero shot, 1 and 2 closer.</summary>
    public int ZoomStep => _camera.ZoomStep;

    /// <summary>The camera is easing toward, or resting at, a building (<see cref="FocusOn"/>).</summary>
    public bool IsFocused => _camera.Focus is not null;

    /// <summary>The plot under the pointer, if any.</summary>
    public PlotInfo? Hovered => _hover.Hovered?.Info;

    /// <summary>The plots of the layout shown, as the town has them.</summary>
    public IEnumerable<PlotInfo> Plots => (_layout?.Plots.Values ?? []).Where(p => p.Info is not null).Select(p => p.Info!);

    /// <summary>Whether a layout exists for the town type: the town screen shows the key painting for one without.</summary>
    public static bool HasLayout(string townType) => ResourceLoader.Exists(LayoutPath(townType));

    public static string LayoutPath(string townType) => $"{LayoutFolder}{townType}.tscn";

    public static string SkyPath(string townType) => $"{SkyFolder}bg_town_{townType}.jpg";

    public void Bind(GameSession session)
    {
        _session = session;
        AddChild(_camera);
        Visible = false;
        new RefreshScheduler(this, ShowPlots)
            .On<TownBuilt>(session.Events)
            .On<DwellingBuilt>(session.Events)
            .On<TownBuildingDowngraded>(session.Events)
            .On<ObjectOwnerChanged>(session.Events, e => e.Kind == MapObjectKind.Town)
            .On<HeroEnteredGarrison>(session.Events)
            .On<HeroLeftGarrison>(session.Events)
            .On<TurnStarted>(session.Events);

        // A building put up in the town shown plays its construction scene once the plots show it (ShowPlots, at the end of the frame).
        this.SubscribeWhileInTree<TownBuilt>(session.Events, e => Built(e.Town, e.Building.Value));
        this.SubscribeWhileInTree<DwellingBuilt>(session.Events, e => Built(e.Town, TownOverview.DwellingPlot(e.Line)));
    }

    private void Built(MapObjectId town, string plotId)
    {
        if (town == _town)
        {
            _builds.Add(plotId);
        }
    }

    /// <summary>
    /// Shows <paramref name="town"/> (or brings its plots up to date when it is shown already). False, and closed, when the town is gone or its
    /// type has no layout.
    /// </summary>
    public bool Open(MapObjectId town)
    {
        if (_session.State.FindObject(town) is not Town shown || !HasLayout(shown.TownType.Value))
        {
            Close();
            return false;
        }

        var clock = System.Diagnostics.Stopwatch.StartNew();
        var wasOpen = IsOpen;
        var another = _town != town; // opened from the map, or switched to with [ or ] (another type's layout loads then)
        if (_layout?.Type != shown.TownType.Value)
        {
            Load(shown.TownType.Value);
        }

        var layout = _layout!;
        if (!layout.PlotsChecked)
        {
            CheckPlots(layout, shown);
        }

        if (layout.Root.GetParent() is null)
        {
            AddChild(layout.Root);
        }

        ApplyGraphics();

        if (another)
        {
            FinishConstruction();
            HideGhost();
            _builds.Clear();
            _hover.Set(null);
            _camera.Reset();
        }

        _town = town;
        Visible = true;
        ShowPlots();
        _camera.MakeCurrent();
        if (another)
        {
            LastOpenMilliseconds = clock.Elapsed.TotalMilliseconds; // shown on the budget overlay (ADR-308)
            if (LastOpenMilliseconds > 1000)
            {
                GD.PushWarning($"Town scene: {shown.TownType} took {LastOpenMilliseconds:0} ms to open (TOWN-23 allows a second)");
            }
        }

        if (!wasOpen)
        {
            Opened?.Invoke();
        }

        return true;
    }

    /// <summary>
    /// Loads the layout of <paramref name="town"/>'s type in the background (TOWN-23, ADR-306) so that its town screen opens at once: the scene and
    /// its sky painting on loader threads, then, once they are in and the scene is still closed, the layout built out of the tree in place of the
    /// one kept (one layout is kept), its plots showing the town as it is. Nothing happens while the scene is open, for a town whose type is loaded
    /// already, or for a type without a layout.
    /// </summary>
    public void Prepare(MapObjectId town)
    {
        if (!IsOpen && _session.State.FindObject(town) is Town prepared)
        {
            _loads.Prepare(prepared.TownType.Value, town, _layout?.Type);
        }
    }

    /// <summary>The graphics level on the shown layout's environment (as authored where the level draws it).</summary>
    private void ApplyGraphics()
    {
        foreach (var node in _layout!.Root.FindChildren("*", nameof(WorldEnvironment), recursive: false, owned: false))
        {
            if (node is WorldEnvironment world)
            {
                using var environment = world.Environment; // the wrapper goes; the layout keeps what it wraps (ADR-308)
                if (environment is not null)
                {
                    GraphicsLevels.ApplyToAuthored(environment, _graphics);
                }
            }
        }
    }

    public void Close()
    {
        if (!IsOpen)
        {
            return;
        }

        FinishConstruction();
        HideGhost();
        _builds.Clear();
        _town = null;
        _hover.Set(null);
        Visible = false;
        if (_layout?.Root.GetParent() == this)
        {
            RemoveChild(_layout.Root); // its environment and lights leave with it
        }

        Closed?.Invoke();
    }

    public override void _ExitTree()
    {
        _loads.Release(); // the game is leaving: nothing stays with the loader
        if (_layout is not null && _layout.Root.GetParent() is null)
        {
            _layout.Root.Free(); // the kept layout is out of the tree while closed: it goes with the scene (nothing is freed in a queue at exit)
            _layout = null;
        }
    }

    /// <summary>The pointer is at <paramref name="screenPoint"/> (viewport coordinates), or off the scene (null).</summary>
    public void Hover(Vector2? screenPoint)
    {
        _hover.Pointer = screenPoint;
        _hover.Set(screenPoint is { } point && IsOpen && _construction is null ? _hover.PlotAt(point) : null);
    }

    /// <summary>
    /// Turns the view by <paramref name="degrees"/> (+ circles the camera to the right), within <see cref="MaxTurnDegrees"/> of the hero shot; not
    /// while focused on a building.
    /// </summary>
    public void Turn(float degrees)
    {
        if (IsOpen && _camera.Focus is null)
        {
            _camera.Turn(degrees);
        }
    }

    /// <summary>
    /// Zooms <paramref name="steps"/> steps in (+) or out (−), between the hero shot and two steps in; not while focused on a building.
    /// </summary>
    public void Zoom(int steps)
    {
        if (IsOpen && _camera.Focus is null)
        {
            _camera.Zoom(steps);
        }
    }

    /// <summary>
    /// Eases the camera toward the plot <paramref name="plotId"/> (its <c>Focus</c> marker), keeping the view's turn: the window over it has opened
    /// already and does not wait. False, and nothing moves, for a plot the layout has not or that shows nothing.
    /// </summary>
    public bool FocusOn(string plotId)
    {
        if (!IsOpen || _layout?.Plot(plotId) is not { IsShown: true } plot)
        {
            return false;
        }

        _camera.Focus = ToLocal(plot.Focus); // the camera stands in this node's space
        return true;
    }

    /// <summary>Eases the camera back to the player's view (its turn and zoom) from a building.</summary>
    public void Unfocus() => _camera.Focus = null;

    /// <summary>
    /// "Show in town" (ADR-304): a translucent ghost of the plot <paramref name="plotId"/>'s building at <paramref name="level"/> stands on its plot,
    /// and the camera eases toward it, until <see cref="HideGhost"/>. False, and nothing shows, for a plot the layout has not.
    /// </summary>
    public bool ShowGhost(string plotId, int level)
    {
        if (!IsOpen || _layout?.Plot(plotId) is not { Info: not null } plot)
        {
            return false;
        }

        FinishConstruction();
        _hover.Pin(plot, level);
        _camera.Focus = ToLocal(plot.Focus);
        return true;
    }

    /// <summary>The ghost of <see cref="ShowGhost"/> goes, and the camera eases back.</summary>
    public void HideGhost()
    {
        if (_hover.Unpin())
        {
            _camera.Focus = null;
        }
    }

    /// <summary>
    /// The controller's ring of plots (ADR-304): the next pickable plot round the plots' middle as the screen shows them, to the right along the
    /// front (+1) or to the left (−1); it becomes the plot under the pointer, outlined, with its name on the status line. False when none can be.
    /// </summary>
    public bool Step(int direction)
    {
        if (!IsOpen || _construction is not null || _hover.Ring(ToGlobal(_camera.Pivot), direction) is not { } next)
        {
            return false;
        }

        _hover.Pointer = null; // the ring, not the pointer, says what is hovered until the pointer moves
        _hover.Set(next);
        return true;
    }

    /// <summary>Picks the plot under the pointer or reached by <see cref="Step"/> (the controller's A). True when there was one.</summary>
    public bool PickHovered()
    {
        if (_construction is not null)
        {
            FinishConstruction();
            return true;
        }

        if (!IsOpen || _hover.Hovered is not { Info: { } info })
        {
            return false;
        }

        BuildingPicked?.Invoke(info);
        return true;
    }

    /// <summary>Cuts the construction scene short: the building stands, the dust goes, the camera eases back.</summary>
    public void FinishConstruction()
    {
        if (_construction is not { } scene)
        {
            return;
        }

        _construction = null;
        scene.End(GetTree());
        if (_hover.Pointer is { } pointer && IsOpen && _camera.Focus is null)
        {
            _hover.Set(_hover.PlotAt(pointer));
        }
    }

    public override void _Process(double delta)
    {
        if (!IsOpen)
        {
            BuildPrepared();
            return;
        }

        if (_construction is { } scene && scene.Advance(delta))
        {
            FinishConstruction();
        }

        if (!_camera.Advance(delta, _construction is { } building ? ToLocal(building.Plot.Focus) : null))
        {
            return;
        }

        if (_hover.Pointer is { } pointer && _camera.Focus is null && _construction is null)
        {
            _hover.Set(_hover.PlotAt(pointer)); // the building under a still pointer changes as the view moves (not under an open window)
        }
    }

    /// <summary>A layout loading in the background (<see cref="Prepare"/>): once its files are in, it is built while the scene is still closed.</summary>
    private void BuildPrepared()
    {
        if (_loads.Poll() is var (type, town) && type != _layout?.Type)
        {
            Load(type); // built out of the tree; Open adds it
            if (_session.State.FindObject(town) is Town prepared && prepared.TownType == type)
            {
                Dress(prepared); // the plots' models made now, not when the town opens
            }
        }
    }

    /// <summary>A click at <paramref name="screenPoint"/>: raises <see cref="BuildingPicked"/> for the plot there. True when one was.</summary>
    public bool Pick(Vector2 screenPoint)
    {
        if (_construction is not null)
        {
            FinishConstruction(); // a click cuts the construction scene short
            return true;
        }

        if (!IsOpen || _hover.PlotAt(screenPoint) is not { Info: { } info })
        {
            return false;
        }

        BuildingPicked?.Invoke(info);
        return true;
    }

    /// <summary>Where the camera looks at a plot (its <c>Focus</c> marker), or null for a plot the layout has not.</summary>
    public Vector3? FocusOf(string plotId) => IsOpen ? _layout?.Plot(plotId)?.Focus : null; // the layout is out of the tree while closed

    /// <summary>
    /// The construction scene of the plot <paramref name="plotId"/> (ADR-304), when the speed setting plays one: the building sinks into the ground and
    /// rises through its scaffolding in dust while the camera eases to it; with the Capitol, the citizens' homes rise as well.
    /// </summary>
    private void StartConstruction(string plotId)
    {
        var seconds = SpeedSettings.Seconds(Speed(), ConstructionSeconds);
        if (seconds <= 0 || _layout?.Plot(plotId) is not { IsShown: true, Info: { } info } plot)
        {
            return;
        }

        FinishConstruction();
        HideGhost();
        _hover.Set(null);
        _construction = ConstructionScene.Start(plot, _layout.Plots.Values, seconds);
        ConstructionStarted?.Invoke(info);
    }

    /// <summary>Each plot as the town has it now.</summary>
    private void ShowPlots()
    {
        if (_town is not { } id || _session.State.FindObject(id) is not Town town)
        {
            return;
        }

        Dress(town);
        if (_hover.Pinned is var (pinned, level) && pinned.Info is { } info && info.Level >= level)
        {
            HideGhost(); // what the ghost showed stands now
        }

        if (_hover.Hovered is { IsPickable: false })
        {
            _hover.Set(null);
        }

        foreach (var plot in _layout!.Plots.Values)
        {
            _hover.Highlight(plot); // a plot shown anew lost its outline and ghost
        }

        if (_builds.Count > 0)
        {
            var built = _builds[^1]; // one building a day
            _builds.Clear();
            StartConstruction(built);
        }
    }

    /// <summary>The plots and the scenery of the layout loaded as <paramref name="town"/> has them (in the tree or not).</summary>
    private void Dress(Town town)
    {
        var layout = _layout!;
        var catalog = TownRules.Buildings(_session.State, town);
        foreach (var info in TownOverview.PlotsOf(_session.State, town))
        {
            if (layout.Plot(info.Id) is { } plot)
            {
                var tier = info.Line is { } line ? _session.State.Creatures.Get(line).Tier : (int?)null;
                plot.Show(info, catalog.KindOf(info.Building), tier, town.TownType.Value);
            }
        }

        var colour = town.Owner is { } owner ? Palette.ForPlayer(_session.State, owner) : Palette.Neutral;
        layout.Dressing.Show(TownScenery.Of(_session.State, town), colour, layout.Plot(BuiltInBuildings.TownHall));
    }

    /// <summary>
    /// Loads the layout of <paramref name="townType"/> in place of the one loaded, out of the tree (<see cref="Open"/> adds it); its camera becomes
    /// the hero shot.
    /// </summary>
    private void Load(string townType)
    {
        _loads.Take(townType);
        if (_layout is { Root: var old })
        {
            if (old.GetParent() == this)
            {
                RemoveChild(old);
            }

            old.QueueFree();
        }

        _hover.Set(null); // the old layout's building leaves the status bar and the cursor
        _layout = null;
        Node3D root;
        using (var packed = TownLayoutLoader.Fetch<PackedScene>(LayoutPath(townType)))
        {
            root = packed.Instantiate<Node3D>(); // the packed scene's wrapper goes now: the next type's layout replaces this one's resources (ADR-308)
        }

        _layout = new TownLayout(townType, root);
        _camera.Frame(_layout.Shot, _layout.ShotFov, _layout.Clip, _layout.Pivot);
        TownLayoutLoader.Drop(SkyPath(townType)); // a painting loaded for a layout without a sky: the loader lets it go
    }

    /// <summary>Reports the town type's buildings and lines the layout has no plot for (the core test checks the layouts against a default town).</summary>
    private void CheckPlots(TownLayout layout, Town town)
    {
        layout.PlotsChecked = true;
        var missing = TownOverview.PlotsOf(_session.State, town).Select(p => TownOverview.PlotNode(p.Id)).Where(n => !layout.Plots.ContainsKey(n)).ToList();
        if (missing.Count > 0)
        {
            GD.PushError($"{LayoutPath(town.TownType.Value)} has no plot for: {string.Join(", ", missing)}");
        }
    }
}
