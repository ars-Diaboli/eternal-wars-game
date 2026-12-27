using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Settings;
using EternalWars.Core.Events;
using EternalWars.Godot.Shared.Events;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>
/// Presentation state shared by the adventure-map views: whose eyes the map is drawn through and which level is
/// shown. Plain view-side state (not game state), so a C# event is enough to tell the views it changed.
/// </summary>
public sealed class MapViewContext(GameState state, IEventSubscriber events, PlayerId? viewer = null)
{
    private readonly WalkPlayback _walks = new();
    private MapEdgeStyle _mapEdge = MapEdgeStyle.CliffsAndMist;
    private FogLook _fogLook = FogLook.Dark;
    private bool _showGrid;
    private bool _atmosphere;

    public event Action? AtmosphereChanged;

    internal event Action? GroundQualityChanged;

    /// <summary>Use the Low preset's single pattern per terrain, including on levels built later.</summary>
    public bool LowGround
    {
        get;
        set
        {
            if (field != value)
            {
                field = value;
                GroundQualityChanged?.Invoke();
            }
        }
    }

    // The active level's precipitation mask is also sampled by camera-local particles.
    internal Dictionary<int, (Texture2D Rates, Texture2D Footprints, bool Rain, bool Snow)> WeatherMaps { get; } = [];

    // All levels of the Low adventure view sample the same decorative sky and cliff cells.
    internal EdgeFogField? EdgeField { get; set; }

    internal Camera3D? TemporalCamera { get; private set; }
    internal event Action? TemporalViewChanged;

    internal void UpdateTemporalView(Camera3D? camera)
    {
        TemporalCamera = camera;
        TemporalViewChanged?.Invoke();
    }

    public bool AtmosphereEnabled
    {
        get => _atmosphere;
        set
        {
            if (_atmosphere != value)
            {
                _atmosphere = value;
                AtmosphereChanged?.Invoke();
            }
        }
    }

    private bool _groundClutter = true;
    private bool _showObjectLabels = viewer is null; // Editor annotations stay on. The game applies its saved preference.

    public event Action? ObjectLabelsChanged;

    private bool _hideAnnotations;
    internal bool AnnotationsHidden => _hideAnnotations;
    internal event Action<bool>? AnnotationsHiddenChanged;

    internal void HideAnnotations(bool hide)
    {
        _hideAnnotations = hide;
        AnnotationsHiddenChanged?.Invoke(hide);
        if (_showGrid) ShowGridChanged?.Invoke();
        if (_showObjectLabels) ObjectLabelsChanged?.Invoke();
        if (hide) Point(null);
    }

    public bool ShowObjectLabels
    {
        get => _showObjectLabels && !_hideAnnotations;
        set
        {
            if (_showObjectLabels != value)
            {
                _showObjectLabels = value;
                ObjectLabelsChanged?.Invoke();
            }
        }
    }
    private bool _ghostOtherLevel;
    private MapLayer _hidden;

    public GameState State { get; } = state;

    public IEventSubscriber Events { get; } = events;

    /// <summary>The player whose knowledge is drawn; null = omniscient (map editor).</summary>
    public PlayerId? Viewer { get; private set; } = viewer;

    /// <summary>
    /// Whether a player plays on another computer of a LAN game (ADR-192): on the host the remote colours, on a client every colour but its own.
    /// The app sets it; nobody does on one computer.
    /// </summary>
    public Func<PlayerId, bool> PlaysElsewhere { get; set; } = _ => false;

    /// <summary>
    /// Whose heroes, towns and resources the HUD lists: the current player's, unless it plays on another computer or is the computer; then the
    /// viewer's (a computer's heroes and armies are not shown in its turn).
    /// </summary>
    public PlayerId ListedPlayer =>
        Viewer is { } viewer && (PlaysElsewhere(State.CurrentPlayer.Id) || !State.CurrentPlayer.IsHuman) ? viewer : State.CurrentPlayer.Id;

    /// <summary>
    /// Whether a player plays at this screen, so its questions and screens open here: every human on one computer (hot-seat), in a LAN game only
    /// this computer's colours.
    /// </summary>
    public bool PlaysHere(PlayerId player) => State.GetPlayer(player).IsHuman && !PlaysElsewhere(player);

    /// <summary>
    /// Whether the scene's sun casts shadows, so the ground builds its shadow casters (ADR-534); the editor's sun casts none, and its ground
    /// builds none (ADR-533). Set before the views are made.
    /// </summary>
    public bool CastsShadows { get; init; } = true;

    internal SceneryVisibility SceneryVisibility { get; } = new();

    /// <summary>
    /// The side of a ground chunk, in tiles: a reshape rebuilds the chunks it reaches whole, so the editor, whose brushes reshape the ground
    /// while it is shown, cuts it finer than the game's <see cref="AdventureMapView.ChunkTiles"/> (ADR-533). Set before the views are made.
    /// </summary>
    public int GroundChunkTiles { get; init; } = AdventureMapView.ChunkTiles;

    /// <summary>
    /// Whether the levels not shown are built after the first frame (<see cref="AdventureWorldView"/>, ADR-533): the editor opens a map on the
    /// level it shows; the game builds every level before its first frame. Set before the views are made.
    /// </summary>
    public bool BuildsHiddenLevelsLater { get; init; }

    /// <summary>Override the usual group size for interactive models in the full-map editor.
    /// Reviewed models also fit their active instances in the game.</summary>
    public int? InteractiveRegionTiles { get; init; }

    // Detached effects and unreviewed motion keep broad bounds. The adaptive
    // solid batches get their own margins in MapObjectsView.
    internal int? ObjectRegionTiles(MapObjectDefinition definition) =>
        MapReactions.IsResourceSite(definition) || definition.Provider is not null || definition.Loot is not null
            ? null : InteractiveRegionTiles;

    /// <summary>
    /// Bind textures when a map opens. Medium shares ordinary model textures with High,
    /// but uses the smaller ground-cover set.
    /// </summary>
    public GraphicsQuality ModelQuality { get; init; } = GraphicsQuality.High;
    public int ModelTextures => GraphicsLevel.Of(ModelQuality).ModelTextures;

    /// <summary>0 = surface, 1 = underground.</summary>
    public int Level { get; private set; }

    /// <summary>How fast heroes walk (ADR-090, UI-1); the app sets it from the settings file.</summary>
    public SpeedSettings Speeds { get; set; } = SpeedSettings.Default;

    /// <summary>The views' clock in seconds: the frame time the world view has played (the time tweens run on).</summary>
    public double Now => _walks.Now;

    /// <summary>When the last queued hero step ends, on <see cref="Now"/>'s clock: every hero's steps play one after another.</summary>
    public double PlaybackEnd => _walks.End;

    /// <summary>When the last queued step of a computer player's hero that is shown ends.</summary>
    public double ComputerPlaybackEnd => _walks.ComputerEnd;

    public MapEdgeStyle MapEdge
    {
        get => _mapEdge;
        set
        {
            if (value != _mapEdge)
            {
                _mapEdge = value;
                FogLookChanged?.Invoke();
            }
        }
    }

    /// <summary>How the fog of war is drawn (ADR-176); the app sets it from the settings file.</summary>
    public FogLook FogLook
    {
        get => _fogLook;
        set
        {
            if (value != _fogLook)
            {
                _fogLook = value;
                FogLookChanged?.Invoke();
            }
        }
    }

    /// <summary>Whether the tile grid is drawn over the ground (ADR-183); the game sets it from the settings file, the editor from its toggle.</summary>
    public bool ShowGrid
    {
        get => _showGrid && !_hideAnnotations;
        set
        {
            if (value != _showGrid)
            {
                _showGrid = value;
                ShowGridChanged?.Invoke();
            }
        }
    }

    /// <summary>
    /// Whether the ground clutter is drawn (RMG-20, ADR-425; <see cref="GroundClutterView"/>); the game sets it from the settings file, the
    /// editor from its toggle. On by default.
    /// </summary>
    public bool GroundClutter
    {
        get => _groundClutter;
        set
        {
            if (value != _groundClutter)
            {
                _groundClutter = value;
                GroundClutterChanged?.Invoke();
            }
        }
    }

    /// <summary>Whether the map events' hints are shown (ADR-474); off, the question card answers them unseen. The game sets it from the settings file.</summary>
    public bool ShowHints { get; set; } = true;

    /// <summary>
    /// Whether the ground of the shown level mixes in the other level's terrain colours faintly (the map editor's toggle, ADR-287); the
    /// minimap of the editor does the same. Nothing on a map of one level.
    /// </summary>
    public bool GhostOtherLevel
    {
        get => _ghostOtherLevel;
        set
        {
            if (value != _ghostOtherLevel)
            {
                _ghostOtherLevel = value;
                GhostOtherLevelChanged?.Invoke();
            }
        }
    }

    /// <summary>The level whose terrain shows faintly through the shown one: the other of two while <see cref="GhostOtherLevel"/> is on, else null.</summary>
    public int? GhostLevel => _ghostOtherLevel && State.Map.Levels > 1 ? (Level == 0 ? 1 : 0) : null;

    /// <summary>The kinds the views leave out: the map editor's hidden layers (ADR-262); the game hides none.</summary>
    public MapLayer Hidden
    {
        get => _hidden;
        set
        {
            if (value != _hidden)
            {
                _hidden = value;
                HiddenChanged?.Invoke();
            }
        }
    }

    /// <summary>Whether the views draw <paramref name="layer"/>.</summary>
    public bool Shows(MapLayer layer) => (_hidden & layer) == 0;

    /// <summary>The tile under the pointer on the shown level, or null; the input sets it, and the objects view shows that tile's caption from afar.</summary>
    public MapPosition? Pointed { get; private set; }

    /// <summary>When the last booked hero step starts, on <see cref="Now"/>'s clock (the fog opens as the hero walks).</summary>
    public double LastStepStart => _walks.LastStepStart;

    /// <summary>When the last booked hero step ends, on <see cref="Now"/>'s clock.</summary>
    public double LastStepEnd => _walks.LastStepEnd;

    /// <summary>The fog or map edge look changed.</summary>
    public event Action? FogLookChanged;

    /// <summary>The grid was switched on or off.</summary>
    public event Action? ShowGridChanged;

    /// <summary>The ground clutter was switched on or off.</summary>
    public event Action? GroundClutterChanged;

    /// <summary><see cref="GhostOtherLevel"/> was switched on or off.</summary>
    public event Action? GhostOtherLevelChanged;

    /// <summary>Other kinds are hidden (<see cref="Hidden"/>).</summary>
    public event Action? HiddenChanged;

    /// <summary>The pointer came over another tile (<see cref="Pointed"/>).</summary>
    public event Action? PointedChanged;

    /// <summary>The player whose knowledge is drawn changed: views of fog, memory and sight redraw.</summary>
    public event Action? ViewerChanged;

    /// <summary>The level shown changed: views that draw only the shown level redraw (views of one level each need not).</summary>
    public event Action? LevelChanged;

    /// <summary>A hero's step starts playing (the app follows computer heroes with the camera).</summary>
    public event Action<Hero, MapPosition>? HeroStepShown;

    internal event Action<MapPosition, MapPosition>? TrailShown;

    public bool Choosing { get; internal set; }

    internal void ShowTrail(MapPosition from, MapPosition to) => TrailShown?.Invoke(from, to);

    /// <summary>Whether computer heroes' steps are still being shown (the app holds the next turn meanwhile).</summary>
    public bool IsShowingComputer => Now < ComputerPlaybackEnd;

    /// <summary>The clock the heroes' steps are booked and played on.</summary>
    public WalkPlayback Playback => _walks;

    /// <summary>
    /// Whether a hero this screen's player sent walks on after the step it is making (<see cref="HeroWalks.GoesOn"/>, ADR-761); null for a step
    /// ordered elsewhere, or where no one orders any.
    /// </summary>
    public Func<HeroId, bool?>? WalksOn { get; set; }

    /// <summary>The views' clock has moved on by a frame's time, in seconds.</summary>
    public event Action<double>? Advanced;

    /// <summary>Moves the views' clock on by a frame's time and runs what waited for the steps that have now played (<see cref="AfterPlayback"/>).</summary>
    public void Advance(double seconds)
    {
        _walks.Advance(seconds);
        Advanced?.Invoke(seconds);
    }

    /// <summary>
    /// Runs <paramref name="action"/> once every hero step booked so far has played, at once when none is left: a screen, a question or a card
    /// that a visit opens waits until the hero has walked there (ADR-465, ADR-754).
    /// </summary>
    public void AfterPlayback(Action action) => _walks.After(action);

    /// <summary>
    /// Runs <paramref name="action"/> once the hero step booked last has played, anybody's: what that step changed on the map stays drawn until
    /// then.
    /// </summary>
    public void AfterLastStep(Action action) => _walks.AfterLastStep(action);

    /// <summary>
    /// Books a step of <paramref name="hero"/>, <paramref name="seconds"/> long, after every step booked before it and no earlier than
    /// <paramref name="earliest"/>; returns when it starts. On a simultaneous day the heroes of a person at another computer walk at the same time
    /// as this screen's.
    /// </summary>
    public double Schedule(Hero hero, double earliest, double seconds) =>
        _walks.Book(earliest, seconds, computer: seconds > 0 && !State.GetPlayer(hero.Owner).IsHuman, aside: WalkOwners.WalkBeside(State, hero.Owner, PlaysElsewhere));

    internal void ShowStep(Hero hero, MapPosition to) => HeroStepShown?.Invoke(hero, to);

    public void SetViewer(PlayerId? viewer)
    {
        if (viewer != Viewer)
        {
            Viewer = viewer;
            Point(null);
            HandlerTimes.Raise(ViewerChanged, nameof(ViewerChanged));
        }
    }

    public void Point(MapPosition? tile)
    {
        if (tile != Pointed)
        {
            Pointed = tile;
            PointedChanged?.Invoke();
        }
    }

    public void SetLevel(int level)
    {
        level = Math.Clamp(level, 0, State.Map.Levels - 1);
        if (level != Level)
        {
            Level = level;
            Point(null);
            HandlerTimes.Raise(LevelChanged, nameof(LevelChanged));
        }
    }

    public bool CanSee(Hero hero) => Viewer is not { } viewer || State.CanSee(viewer, hero);

    public bool IsExplored(MapPosition position) => Viewer is not { } viewer || State.Fog.IsExplored(viewer, position);

    public bool IsInSight(MapPosition position) => Viewer is not { } viewer || State.Fog.IsInSight(viewer, position);
}
