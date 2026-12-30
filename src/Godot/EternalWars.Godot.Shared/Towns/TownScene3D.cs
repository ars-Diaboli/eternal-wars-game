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
/// plots follow <see cref="TownBuilt"/>, <see cref="DwellingBuilt"/>, <see cref="TownBuildingDowngraded"/> and the new day while it is open. The layouts
/// the memory setting keeps (<see cref="KeptLayouts"/>, ADR-558; one by ADR-308) stay built, out of the tree while not shown, the one used last first.
/// A town whose layout is neither built nor loaded opens once its layout is in (<see cref="Open"/> says <see cref="TownSceneShow.Loading"/>, the
/// screen shows a loading panel, <see cref="LayoutLoaded"/>). A layout missing a plot for one of the town type's buildings or lines reports an error
/// when it loads (smoke <c>game-town-layouts</c>). Besides the plots the layout shows the town's <see cref="TownScenery"/> (<see cref="TownDressing"/>,
/// ADR-301, ADR-809, ADR-844). Streets follow the hall's level and the pair of flags on the fort follows the owner.
/// The scene composes its parts (ADR-456): the camera (<see cref="TownCamera"/>, TOWN-14, ADR-302) starts at the hero shot each time a town opens;
/// the player turns it (<see cref="Turn"/>) and zooms it (<see cref="Zoom"/>); <see cref="FocusOn"/> eases it toward a building whose window has
/// opened, and <see cref="Unfocus"/> back. Hover and pick (<see cref="TownHover"/>, ADR-304): <see cref="Step"/> walks the pickable plots as a ring
/// round the plots' middle (the controller's way in) and <see cref="PickHovered"/> picks the one reached; <see cref="ShowGhost"/> ("Show in town" in
/// the Hall) keeps a ghost of a level not built yet on its plot, the camera eased toward it, until <see cref="HideGhost"/>. The construction scene
/// (<see cref="ConstructionScene"/>, ADR-304): on <see cref="TownBuilt"/> or <see cref="DwellingBuilt"/> for the town shown, the camera eases to the
/// plot while the new building rises, then eases back: 1.5 s at normal speed, shorter or longer by <see cref="Speed"/> (ADR-090), none at instant
/// speed; a click cuts it short (<see cref="FinishConstruction"/>). Loading (<see cref="TownLayoutLoader"/>, TOWN-23, ADR-306): <see cref="Prepare"/>
/// loads a town's layout in the background while the scene is closed, so it opens at once; <see cref="PrepareLater"/> queues another to keep
/// (ADR-558). The sky (<see cref="TownSky"/>).
/// </summary>
public partial class TownScene3D : Node3D
{
    /// <summary>Where the layouts are: one scene per town type.</summary>
    public const string LayoutFolder = "res://shared/scenes/towns/";

    /// <summary>Cloud lighting data for the 3D town environments.</summary>
    public const string SkyFolder = "res://shared/textures/towns/";

    /// <summary>How far the player may turn the hero shot either way (TOWN-14).</summary>
    public const float MaxTurnDegrees = TownCamera.MaxTurnDegrees;

    /// <summary>How long the construction scene plays at normal speed (TOWN-14).</summary>
    public const double ConstructionSeconds = 1.5;

    private readonly TownCamera _camera = new() { Name = "TownCamera", Fov = 40, Far = 1500 };
    private readonly TownLayoutLoader _loads = new();
    private readonly TownHover _hover;
    private readonly List<string> _builds = [];
    private readonly KeptTownLayouts _kept;
    private GameSession _session = null!;
    private TownLayout? _layout;
    private MapObjectId? _town;

    /// <summary>
    /// A town asked to open whose layout is not built (ADR-558), when it was asked (<see cref="Time.GetTicksUsec"/>), and how many of the scene's
    /// frames have passed since.
    /// </summary>
    private (MapObjectId Town, string Type, ulong Since, int Frames)? _opening;

    /// <summary>The town whose layout <see cref="LayoutLoaded"/> says is built, while the event is raised, and when it was asked to open.</summary>
    private (MapObjectId Town, ulong Since)? _loaded;

    /// <summary>A layout built in the background whose plots are dressed in the next frame, not in the frame it was built in (ADR-558).</summary>
    private (TownLayout Layout, MapObjectId Town)? _undressed;

    private ConstructionScene? _construction;
    private GraphicsLevel _graphics = GraphicsLevel.High;
    private bool _atmosphere = true;

    public TownScene3D()
    {
        _hover = new TownHover(_camera, () => _layout?.Plots.Values ?? [], info => BuildingHovered?.Invoke(info));
        _kept = new KeptTownLayouts(gone => _undressed = _undressed is var (layout, _) && layout == gone ? null : _undressed);
    }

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

    /// <summary>
    /// The layout of the town <see cref="Open"/> waits for is built and dressed (or it failed to load in the background): the screen opens the
    /// town again.
    /// </summary>
    public event Action? LayoutLoaded;

    /// <summary>
    /// The memory setting's policy (ADR-558), set by the app when a game begins and when the setting or the graphics level changes: how many
    /// layouts stay built (<see cref="KeptLayouts"/>, <c>MemoryUses.TownLayouts</c>), and the video memory checks a layout is loaded to keep and
    /// let go by. Lowered, the layouts used longest ago go at once.
    /// </summary>
    public MemoryPolicy Memory
    {
        get => _kept.Policy;
        set
        {
            _kept.Set(value);
            _loads.Many = _kept.Most > 1;
            _kept.Trim(_layout is not null);
        }
    }

    /// <summary>How many layouts stay built at most: one keeps only the layout used last (ADR-308).</summary>
    public int KeptLayouts => _kept.Most;

    /// <summary>The town types whose layouts are built: the one used last, then those kept, the one used last first.</summary>
    public IReadOnlyList<string> BuiltTypes => _layout is null ? [.. _kept.Types] : [_layout.Type, .. _kept.Types];

    /// <summary>A town waits for its layout to load (<see cref="Open"/> said <see cref="TownSceneShow.Loading"/>).</summary>
    public bool IsLoading => _opening is not null;

    /// <summary>Whether layouts wait to load or to be dressed in the background (the game's timing waits for them before it times idle frames).</summary>
    public bool IsPreparing => _loads.Waiting > 0 || _undressed is not null;

    /// <summary>The colour of the outline round the building under the pointer: the UI's bronze, set by the screen.</summary>
    public Color HighlightColour
    {
        get => _hover.Colour;
        set => _hover.Colour = value;
    }

    /// <summary>How fast the construction scene plays (ADR-090): the own heroes' speed, set by the app.</summary>
    public Func<AnimationSpeed> Speed { get; set; } = () => AnimationSpeed.Normal;

    /// <summary>Apply local graphics preferences both on changes and when showing a cached town.</summary>
    public void SetGraphics(GraphicsLevel graphics, bool atmosphere)
    {
        _graphics = graphics;
        _atmosphere = atmosphere;
        if (IsOpen) ApplyGraphics();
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

    /// <summary>The town type whose layout was used last (shown, or out of the tree while closed), if any.</summary>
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

    public static string SkyPath(string townType) => $"{SkyFolder}{townType}.png";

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
    /// Shows <paramref name="town"/> (or brings its plots up to date when it is shown already): <see cref="TownSceneShow.Shown"/>. When the town
    /// type's layout is neither built nor in from the loader, <see cref="TownSceneShow.Loading"/>: the screen draws its loading panel, the layout is
    /// built in the scene's next frame but one, then <see cref="LayoutLoaded"/> (ADR-558). <see cref="TownSceneShow.None"/>, and closed,
    /// when the town is gone or its type has no layout.
    /// </summary>
    public TownSceneShow Open(MapObjectId town)
    {
        if (_session.State.FindObject(town) is not Town shown || !HasLayout(shown.TownType.Value))
        {
            Close();
            return TownSceneShow.None;
        }

        var type = shown.TownType.Value;
        var since = _loaded is var (loaded, at) && loaded == town ? at
            : _opening is var (waiting, _, asked, _) && waiting == town ? asked : Time.GetTicksUsec();
        if (_opening is { } pending && pending.Town != town) _loads.Cancel(pending.Type);
        if (Built(type) is null && !TownLayoutLoader.IsIn(type))
        {
            // The screen shows its backdrop and the loading panel until the layout is built; a town shown stays open under it, so the map does not
            // come back for the frame.
            FinishConstruction();
            HideGhost();
            _hover.Set(null);
            _loads.Prepare(type, town, held: false);
            _loads.RequestModels(type, town, TownOverview.PlotsOf(_session.State, shown));
            _opening = (town, type, since, 0);
            return TownSceneShow.Loading;
        }

        _opening = null;
        var wasOpen = IsOpen;
        var another = _town != town; // opened from the map, or switched to with [ or ] (another type's layout shows then)
        if (another)
        {
            FinishConstruction();
            HideGhost();
            _builds.Clear();
            _hover.Set(null);
        }

        if (_layout?.Type != type)
        {
            Use(type, town);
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
            _camera.Reset();
        }

        var previousTown = _town;
        _town = town;
        Visible = true;
        ShowPlots();
        _camera.MakeCurrent();
        if (another)
        {
            LastOpenMilliseconds = (Time.GetTicksUsec() - since) / 1000.0; // shown on the budget overlay (ADR-308), with the wait for a load (ADR-558)
            if (_kept.Most == 1 && KeptTownLayouts.VideoUsed() + MemoryUses.TownLayouts.VideoBytesEach <= _kept.Policy.VideoBudgetBytes)
                _loads.LookAhead(_session.State, shown, previousTown);
            if (LastOpenMilliseconds > 1000)
            {
                GD.PushWarning($"Town scene: {shown.TownType} took {LastOpenMilliseconds:0} ms to open (TOWN-23 allows a second)");
            }
        }

        if (!wasOpen)
        {
            Opened?.Invoke();
        }

        return TownSceneShow.Shown;
    }

    /// <summary>
    /// Loads the layout of <paramref name="town"/>'s type in the background (TOWN-23, ADR-306) so that its town screen opens at once: the scene and
    /// its cloud texture on loader threads, then, once they are in and the scene is still closed, the layout built out of the tree as the one used
    /// last (the one used longest ago going when <see cref="KeptLayouts"/> are built), and in the next frame its plots dressed as the town has them.
    /// A layout built already becomes the one used last and has its plots dressed in the next frame. Nothing happens while the scene is open or a
    /// town waits for its layout, or for a type without a layout.
    /// </summary>
    public void Prepare(MapObjectId town)
    {
        if (IsOpen || _opening is not null || _session.State.FindObject(town) is not Town prepared)
        {
            return;
        }

        var type = prepared.TownType.Value;
        _loads.Prepare(type, town, held: Built(type) is not null);
        if (Built(type) is not null)
        {
            Use(type, town);
            _undressed = (_layout!, town);
        }
    }

    /// <summary>
    /// <see cref="Prepare"/> queued after the loads asked for before (ADR-558), and built in its turn the same way: the towns of each person at
    /// this screen, so that a switch to them finds their layouts built. Only while more than one layout is kept, not past <see cref="KeptLayouts"/>
    /// and while the video memory leaves room for one more (<c>MemoryPolicy.HasVideoRoom</c>); nothing for a type built already.
    /// </summary>
    public void PrepareLater(MapObjectId town)
    {
        if (_kept.Most > 1 && !IsOpen && _opening is null && _session.State.FindObject(town) is Town prepared
            && Built(prepared.TownType.Value) is null && !_loads.IsWanted(prepared.TownType.Value)
            && BuiltTypes.Count + _loads.Waiting < _kept.Most && _kept.RoomForAnother)
        {
            _loads.Prepare(prepared.TownType.Value, town, held: false, later: true);
        }
    }

    /// <summary>The graphics level on the shown layout's environment (as authored where the level draws it).</summary>
    private void ApplyGraphics()
    {
        TownAir.Apply(_layout!, _graphics, _atmosphere);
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
        if (_opening is { } pending) _loads.Cancel(pending.Type);
        _opening = null; // a town waiting for its layout opens no more, and its layout is not built for it
        if (!IsOpen)
        {
            return;
        }

        FinishConstruction();
        HideGhost();
        _builds.Clear();
        _loads.ReleaseModels();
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
        _undressed = null;
        _kept.Clear(); // the kept layouts are out of the tree: they go with the scene
        if (_layout is not null && _layout.Root.GetParent() is null)
        {
            _layout.Root.Free(); // so is the one used last while the scene is closed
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
        if (_opening is not null)
        {
            BuildOpening();
            return;
        }

        if (!IsOpen)
        {
            BuildPrepared();
            return;
        }

        _loads.Advance(_session.State);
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

    /// <summary>
    /// Give the loading panel one frame while the requested assets load, then build
    /// the layout on this thread and raise <see cref="LayoutLoaded"/> (ADR-558).
    /// </summary>
    private void BuildOpening()
    {
        var (town, type, since, frames) = _opening!.Value;
        if (frames < 1 && Built(type) is null)
        {
            _opening = (town, type, since, frames + 1);
            return;
        }

        if (Built(type) is null)
        {
            var started = Time.GetTicksUsec();
            Use(type, town); // a town shown meanwhile leaves the tree; the screen opens the one waiting in its place
            AfterBuild(started);
        }

        _opening = null;
        _loaded = (town, since);
        LayoutLoaded?.Invoke();
        _loaded = null;
    }

    /// <summary>
    /// A layout loading in the background (<see cref="Prepare"/>): once its files are in, it is built while the scene is still closed, and its plots
    /// are dressed in the next frame (the two halves of the work in frames of their own, ADR-558).
    /// </summary>
    private void BuildPrepared()
    {
        if (_undressed is var (layout, town))
        {
            _undressed = null;
            if (_session.State.FindObject(town) is Town prepared && prepared.TownType.Value == layout.Type)
            {
                var started = Time.GetTicksUsec();
                Dress(layout, prepared); // the plots' models made now, not when the town opens
                if (LaunchArguments.Budget || LaunchArguments.PerfReport is not null)
                {
                    GD.Print(string.Create(System.Globalization.CultureInfo.InvariantCulture, $"Town layout {layout.Type} dressed in {(Time.GetTicksUsec() - started) / 1000.0:0.0} ms"));
                }
            }

            return;
        }

        if (_loads.Poll() is var (type, wanted))
        {
            var started = Time.GetTicksUsec();
            Use(type, wanted); // built out of the tree as the one used last (Open adds it), the one used longest ago going past those kept
            _undressed = (_layout!, wanted);
            AfterBuild(started);
        }
    }

    /// <summary>A layout was built from <paramref name="started"/> on: under <c>--budget</c> or <c>--perf</c> the log says how long it took, what is built and what the game holds.</summary>
    private void AfterBuild(ulong started)
    {
        if (LaunchArguments.Budget || LaunchArguments.PerfReport is not null)
        {
            GD.Print(string.Create(
                System.Globalization.CultureInfo.InvariantCulture,
                $"Town layout built in {(Time.GetTicksUsec() - started) / 1000.0:0.0} ms; built: {string.Join(", ", BuiltTypes)}; video memory {KeptTownLayouts.VideoUsed() / 1048576.0:0} MB, static memory {OS.GetStaticMemoryUsage() / 1048576.0:0} MB"));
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

        Dress(_layout!, town);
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

    /// <summary>The plots and the scenery of <paramref name="layout"/> as <paramref name="town"/> has them (in the tree or not).</summary>
    private void Dress(TownLayout layout, Town town)
    {
        var catalog = TownRules.Buildings(_session.State, town);
        foreach (var info in TownOverview.PlotsOf(_session.State, town))
        {
            if (layout.Plot(info.Id) is { } plot)
            {
                var tier = info.Line is { } line ? _session.State.Creatures.Get(line).Tier : (int?)null;
                plot.Show(info, catalog.KindOf(info.Building), tier, town.TownType.Value, layout.Dressing);
            }
        }

        layout.Dressing.Shadows.Finish();
        _loads.ReleaseModels();
        var scenery = TownScenery.Of(town);
        var colour = scenery.Owner is { } owner ? Palette.ForPlayer(_session.State, owner) : Palette.Neutral;
        layout.Dressing.Show(scenery.Settlement, colour);
        TownAir.ApplyBuildingAir(layout, _graphics, _atmosphere);
    }

    /// <summary>The built layout of <paramref name="townType"/> (the one used last or one kept), if any.</summary>
    private TownLayout? Built(string townType) => _layout?.Type == townType ? _layout : _kept.Find(townType);

    /// <summary>
    /// Makes the layout of <paramref name="townType"/> the one used last (<see cref="Open"/> adds it to the tree): a built one taken, else loaded now
    /// (from the loader when it is in) and built. The one used before is kept out of the tree, first, or goes when no more are kept (ADR-308,
    /// ADR-558); the camera's hero shot becomes the layout's.
    /// </summary>
    private void Use(string townType, MapObjectId town)
    {
        if (Built(townType) is null && _kept.Count > 0 && !_kept.RoomForAnother)
        {
            _kept.DropOldest(); // no video memory left for the layout about to load: the one used longest ago goes first (ADR-558)
        }

        var cached = Built(townType);
        if (cached is null && _session.State.FindObject(town) is Town shown && shown.TownType.Value == townType)
            _loads.RequestModels(townType, town, TownOverview.PlotsOf(_session.State, shown));
        var layout = cached ?? Build(townType);
        if (layout == _layout)
        {
            return;
        }

        _kept.Take(layout);
        if (_layout is { } before)
        {
            if (before.Root.GetParent() == this)
            {
                RemoveChild(before.Root); // its environment and lights leave with it
            }

            _kept.Keep(before);
        }

        _hover.Set(null); // the old layout's building leaves the status bar and the cursor
        _layout = layout;
        _kept.Trim(withLast: true);
        _camera.Frame(layout.Shot, layout.ShotFov, layout.Clip, layout.Pivot);
    }

    /// <summary>Loads and builds the layout of <paramref name="townType"/>, out of the tree and in no list yet.</summary>
    private TownLayout Build(string townType)
    {
        _loads.Take(townType);
        // Finish the scenery requests before instantiating the layout. The
        // resource workers and scene construction both bind render materials.
        var scenery = _loads.TakeScenery(townType);
        scenery.CollectBatch();
        Node3D root;
        using (var packed = TownLayoutLoader.Fetch<PackedScene>(LayoutPath(townType)))
        {
            root = packed.Instantiate<Node3D>(); // the packed scene's wrapper goes now: a layout let go takes its resources with it (ADR-308)
        }

        var layout = new TownLayout(townType, root, scenery);
        TownLayoutLoader.Drop(SkyPath(townType)); // a cloud texture loaded for a layout without a sky: the loader lets it go
        return layout;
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
