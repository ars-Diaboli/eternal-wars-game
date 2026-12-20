using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Godot.Shared.Events;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>
/// The whole adventure map as seen through a <see cref="MapViewContext"/>: terrain + roads, ground clutter, objects and fog per
/// level (only the context's level is shown, with the other level's terrain faintly through its ground while the context ghosts it),
/// hero markers, and the path preview. Used by the game and the
/// editor; heroes appearing or leaving (editor placement, undo, defeat) get or lose their view automatically. With
/// <see cref="MapViewContext.BuildsHiddenLevelsLater"/> (the editor) opens the shown level's visible area first; its remaining work and
/// other levels continue in small slices, with the shown level and newly visible areas preferred (ADR-670).
/// </summary>
public partial class AdventureWorldView : Node3D
{
    private readonly Dictionary<HeroId, HeroView> _heroes = [];
    private HeroId? _selected;
    private bool _cleanView;
    /// <summary>The work a frame on the levels built later, in microseconds: a step may run past it.</summary>
    private const ulong LaterBudget = 6000;

    /// <summary>The chunks of ground a step builds, and the objects a step draws, on a level built later.</summary>
    private const int ChunksAStep = 6;

    private const int ObjectsAStep = 400;

    private readonly List<Node3D> _levels = [];
    private AdventureMapView?[] _grounds = [];
    private GroundClutterView?[] _clutter = [];
    private MapObjectsView?[] _objects = [];
    private readonly List<FogView> _fog = [];
    private MapViewContext _context = null!;
    private SceneryModels _scenery = null!;

    /// <summary>Whether each level's views are all made and bound.</summary>
    private bool[] _built = [];

    /// <summary>The steps building the levels left for later; one resumable job per editor level.</summary>
    private IEnumerator<int>?[]? _levelBuilds;
    private bool[]? _levelBuildsFinished;
    private IEnumerator<int>? _later;
    private int _nextLevelBuild;
    private int _activeLevelSteps;
    private CornerArea _openingArea;

    /// <summary>The frame of <see cref="Bind"/>: the levels left for later are built from the frame after the first one drawn.</summary>
    private ulong _boundFrame;

    public PathPreview PathPreview { get; } = new() { Name = "Path" };

    public void Bind(MapViewContext context)
    {
        _context = context;
        var state = context.State;
        var levels = state.Map.Levels;
        (_grounds, _clutter, _objects) = (new AdventureMapView?[levels], new GroundClutterView?[levels], new MapObjectsView?[levels]);
        _built = new bool[levels];
        _scenery = new SceneryModels(context.ModelTextures); // the models one level loads, the other draws too (ADR-552: in the set asked for)
        // Do not preload scenes while the ground shaders and materials are built (ADR-572).
        // The shared model cache loads each model on first use. Later bulk redraws may prefetch.
        var shown = Math.Clamp(context.Level, 0, levels - 1);
        for (var level = 0; level < levels; level++)
        {
            var root = new Node3D { Name = $"Level{level}", Visible = level == shown || !context.BuildsHiddenLevelsLater }; // none half built on screen
            AddChild(root);
            _levels.Add(root);
        }

        var prioritizedOpening = BeginOpening(shown);
        if (!prioritizedOpening)
        {
            var now = Enumerable.Range(0, levels).Where(level => !context.BuildsHiddenLevelsLater || level == shown);
            foreach (var level in now)
            {
                Build(level, later: false);
            }
        }

        _later = !prioritizedOpening && context.BuildsHiddenLevelsLater && levels > 1
            ? Enumerable.Range(0, levels).Where(level => level != shown).SelectMany(level => BuildSteps(level)).GetEnumerator()
            : null;
        _boundFrame = Engine.GetProcessFrames();

        var grail = new GrailView { Name = "Grail" }; // the holes (and in the editor the buried Grail) on the shown level
        AddChild(grail);
        grail.Bind(context);
        AddChild(PathPreview);
        PathPreview.Bind(context);
        var reactions = new MapReactionsView { Name = "Reactions" };
        AddChild(reactions);
        reactions.Bind(context);
        // A level-up can immediately follow a battle. Hold the reopening until the map is clear.
        void CheckChoice() => context.Choosing = context.Viewer is { } viewer && state.DecisionFor(viewer) is not null;
        this.SubscribeWhileInTree<DecisionRequested>(context.Events, _ => CheckChoice());
        this.SubscribeWhileInTree<DecisionResolved>(context.Events, _ => CheckChoice());
        this.WhileInTree(() => context.ViewerChanged += CheckChoice, () => context.ViewerChanged -= CheckChoice);
        CheckChoice();
        foreach (var hero in state.Heroes)
        {
            AddHero(hero.Id);
        }

        this.SubscribeWhileInTree<HeroPlaced>(context.Events, e => AddHero(e.Hero));
        this.SubscribeWhileInTree<HeroRemoved>(context.Events, e => RemoveHero(e.Hero));
        this.SubscribeWhileInTree<HeroDefeated>(context.Events, e => RemoveHero(e.Hero));
        this.SubscribeWhileInTree<HeroDismissed>(context.Events, e => RemoveHero(e.Hero));
        this.SubscribeWhileInTree<HeroEnteredGarrison>(context.Events, e => RemoveHero(e.Hero));
        this.SubscribeWhileInTree<HeroLeftGarrison>(context.Events, e => AddHero(e.Hero));
        // A hero that joins the map in play (ADR-465): hired in a tavern, freed from a prison, given by a map event. AddHero skips one it has.
        this.SubscribeWhileInTree<HeroHired>(context.Events, e => AddHero(e.Hero));
        this.SubscribeWhileInTree<HeroFreed>(context.Events, e => AddHero(e.Hero));
        this.SubscribeWhileInTree<MapEventHeroGiven>(context.Events, e => AddHero(e.Hero));
        this.WhileInTree(
            () =>
            {
                context.LevelChanged += ShowLevel;
                context.GhostOtherLevelChanged += ShowLevel;
            },
            () =>
            {
                context.LevelChanged -= ShowLevel;
                context.GhostOtherLevelChanged -= ShowLevel;
            });
        ShowLevel();
    }

    /// <summary>Queue model files for small local starting areas after the first reveal (ADR-642).
    /// Use a separate district index for each person's memory. A long-running save may have thousands
    /// of remembered sites, so leave large areas to the usual on-demand load.</summary>
    public void PrepareViewers(IEnumerable<PlayerId> viewers)
    {
        var state = _context.State;
        foreach (var player in viewers.Where(id => id != _context.Viewer))
        {
            const int maxStartingObjects = 128;
            var known = state.Memory.Of(player).Take(maxStartingObjects + 1).ToList();
            if (known.Count is > 0 and <= maxStartingObjects)
            {
                var architecture = new RegionalArchitecture(state.Map, state.Creatures);
                architecture.Reset(known);
                _scenery.PrepareViewer(state.Map, known, architecture);
            }
        }
    }

    public bool PreparingViewers => _scenery?.IsPreparing == true;

    public override void _ExitTree() => _scenery?.CollectBatch();

    /// <summary>Called only for a retiring game. A temporarily detached world must keep its batches.</summary>
    public void ReleaseResources()
    {
        Visible = false;
        foreach (var objects in _objects.OfType<MapObjectsView>())
        {
            objects.ReleaseModels();
        }

        _scenery?.ReleaseModels();
        foreach (var clutter in _clutter.OfType<GroundClutterView>())
        {
            clutter.ReleaseResources();
        }

        foreach (var ground in _grounds.OfType<AdventureMapView>())
        {
            ground.ReleaseResources();
        }

        foreach (var fog in _fog)
        {
            fog.ReleaseResources();
        }
    }

    /// <summary>The context's clock runs on the frame time, like the hero views' tweens; the levels left for later are built on.</summary>
    public override void _Process(double delta)
    {
        _context?.Advance(delta);
        _scenery?.Advance();
        if (_levelBuilds is not null && _openingViewChanged && _context is not null)
        {
            // A level change and the camera recenter arrive separately. Use only the final camera pose.
            _openingViewChanged = false;
            var level = _context.Level;
            _openingArea = CurrentOpeningArea(level);
            _activeLevelSteps = 2;
            EnsureLevelGround(level, _openingArea);
            PrioritizeLevel(level, _openingArea);
            _objects[level]?.DrawPriority(Time.GetTicksUsec() + LaterBudget);
        }
        else if (BuildingLater && Engine.GetProcessFrames() > _boundFrame + 1)
        {
            var until = Time.GetTicksUsec() + LaterBudget;
            if (_levelBuilds is not null)
            {
                if (_objects[_context!.Level]?.DrawPriority(until) == true) return;
                while (Time.GetTicksUsec() < until && AdvanceBuild())
                {
                }

                return;
            }

            do
            {
                if (_later is null || !_later.MoveNext())
                {
                    FinishLater();
                    return;
                }
            }
            while (Time.GetTicksUsec() < until);
        }
    }

    /// <summary>Whether a level is still being built after the first frame (<see cref="MapViewContext.BuildsHiddenLevelsLater"/>).</summary>
    public bool BuildingLater => _levelBuilds is not null || _later is not null;

    private bool AdvanceBuild()
    {
        if (_levelBuilds is not { } builds || _levelBuildsFinished is not { } finished)
        {
            return false;
        }

        var active = Math.Clamp(_context.Level, 0, builds.Length - 1);
        if (!finished[active] && _activeLevelSteps > 0)
        {
            EnsureLevelBuild(active, _openingArea);
            _activeLevelSteps--;
            AdvanceLevel(active);
            return true;
        }

        for (var i = 0; i < builds.Length; i++)
        {
            var candidate = _nextLevelBuild++ % builds.Length;
            if (candidate == active || finished[candidate])
            {
                continue;
            }

            EnsureLevelBuild(candidate, _openingArea);
            _activeLevelSteps = 2;
            AdvanceLevel(candidate);
            return true;
        }

        if (finished[active])
        {
            _levelBuilds = null;
            _levelBuildsFinished = null;
            return false;
        }

        EnsureLevelBuild(active, _openingArea);
        _activeLevelSteps = 1;
        AdvanceLevel(active);
        return true;
    }

    private void AdvanceLevel(int level)
    {
        if (_levelBuilds?[level] is not { } steps)
        {
            return;
        }

        if (!steps.MoveNext())
        {
            steps.Dispose();
            _levelBuilds[level] = null;
            _levelBuildsFinished![level] = true;
        }
    }

    private void EnsureLevelReady(int level, CornerArea area)
    {
        EnsureLevelBuild(level, area);
        while (!_built[level] && _levelBuilds?[level] is not null)
        {
            AdvanceLevel(level);
        }
    }

    private void EnsureLevelGround(int level, CornerArea area)
    {
        EnsureLevelBuild(level, area);
        while (_grounds[level] is null && _levelBuilds?[level] is not null)
        {
            AdvanceLevel(level);
        }
    }


    private void PrioritizeLevel(int level, CornerArea area)
    {
        if (area.IsEmpty)
        {
            return;
        }

        _grounds[level]?.BuildArea(area);
        _clutter[level]?.BuildArea(area);
        _objects[level]?.PrioritizeArea(area);
    }

    /// <summary>Every level drawn whole, the views of each in turn.</summary>
    private void Build(int level, bool later)
    {
        foreach (var _ in BuildSteps(level, later))
        {
        }
    }

    /// <summary>
    /// A level's views, made and bound one after another (each follows the events once bound, and draws the map as it is then); built later,
    /// the ground's chunks and the objects come a few at a time.
    /// </summary>
    private IEnumerable<int> BuildSteps(int level, bool later = true, CornerArea? first = null)
    {
        var root = _levels[level];
        var map = new AdventureMapView { Name = "Terrain" };
        root.AddChild(map);
        map.Bind(_context, level, chunksLater: later, first: first);
        _grounds[level] = map;
        yield return level;
        if (first is { } area)
        {
            map.BuildArea(area);
        }
        while (later && first is null && map.BuildChunks(ChunksAStep))
        {
            yield return level;
        }

        var clutter = new GroundClutterView { Name = "Clutter", Surface = map.CoverSurface, Tracks = map.ObjectGround.Tracks };
        root.AddChild(clutter);
        clutter.Bind(_context, level, first);
        _clutter[level] = clutter;
        yield return level;

        var fog = new FogView { Name = "Fog" };
        root.AddChild(fog);
        fog.Bind(_context, level);
        _fog.Add(fog);
        map.SetFog(fog.Mask, fog.Reach);
        var objects = new MapObjectsView { Name = "Objects", Ground = map.ObjectGround, FogMask = fog.Mask };
        root.AddChild(objects);
        _objects[level] = objects;
        var slice = first.HasValue ? 100 : ObjectsAStep;
        using var objectSteps = objects.BindInSteps(_context, level, _scenery, later ? slice : null, first).GetEnumerator();
        while (true)
        {
            if (!objectSteps.MoveNext())
            {
                break;
            }

            if (first is not null)
            {
                _built[level] = true;
            }

            yield return objectSteps.Current;
        }

        if (first is not null)
        {
            yield return level;
        }

        while (first is not null)
        {
            if (map.BuildChunks(ChunksAStep))
            {
                yield return level;
                continue;
            }

            if (clutter.BuildMore())
            {
                yield return level;
                continue;
            }

            break;
        }

        _built[level] = true;
        yield return level;
    }

    /// <summary>The levels left for later built to the end now (one is shown or ghosted before they are).</summary>
    private void FinishLater()
    {
        if (_later is { } later)
        {
            _later = null; // first: ShowLevel below must not come back here
            while (later.MoveNext())
            {
            }

            later.Dispose();
            ShowLevel();
        }
    }

    public HeroView? HeroViewOf(HeroId hero) => _heroes.GetValueOrDefault(hero);

    /// <summary>How many pieces of ground clutter are drawn on every level (for the editor's timing).</summary>
    public int ClutterPieces => _clutter.OfType<GroundClutterView>().Sum(c => c.PieceCount);

    /// <summary>How long building the ground clutter has taken on every level in all, in milliseconds (for the editor's timing).</summary>
    public double ClutterBuildMs => _clutter.OfType<GroundClutterView>().Sum(c => c.BuildMs);

    /// <summary>
    /// How many objects the levels' object views drew again and kept as they were at their last change of viewer, summed (for the game's timing,
    /// ADR-472).
    /// </summary>
    public (int Redrawn, int Kept) LastObjectRebuild =>
        (_objects.OfType<MapObjectsView>().Sum(o => o.LastRebuild.Redrawn), _objects.OfType<MapObjectsView>().Sum(o => o.LastRebuild.Kept));

    /// <summary>How many batches the levels' object views draw with, summed (for the timing reports, ADR-521).</summary>
    public int ObjectBatches => _objects.OfType<MapObjectsView>().Sum(o => o.BatchCount);

    /// <summary>Highlights one hero (or none).</summary>
    public void Select(HeroId? hero)
    {
        _selected = hero;
        foreach (var (id, view) in _heroes)
        {
            view.Selected = !_cleanView && id == hero;
        }
    }

    /// <summary>Keep the route and selection intact while hiding their markers for a capture.</summary>
    public void CleanView(bool enabled)
    {
        _cleanView = enabled;
        PathPreview.Visible = !enabled;
        _context.HideAnnotations(enabled);
        Select(_selected);
    }

    private void AddHero(HeroId id)
    {
        if (_heroes.ContainsKey(id) || _context.State.MapHero(id) is not { } hero)
        {
            return;
        }

        var view = new HeroView();
        AddChild(view);
        view.Bind(hero, _context);
        _heroes[id] = view;
    }

    private void RemoveHero(HeroId id)
    {
        if (_heroes.Remove(id, out var view))
        {
            view.QueueFree();
        }
    }

    private void ShowLevel()
    {
        PathPreview.ShowLevel(_context.Level);
        var shownLevel = Math.Clamp(_context.Level, 0, _levels.Count - 1);
        if (_levelBuilds is not null)
        {
            if (_context.GhostLevel is { } ghostLevel)
            {
                EnsureLevelGround(shownLevel, _openingArea);
                EnsureLevelGround(ghostLevel, _openingArea);
            }
        }
        else if (_later is not null && (!_built.ElementAtOrDefault(shownLevel)
            || (_context.GhostLevel is { } other && _grounds.ElementAtOrDefault(other) is null)))
        {
            FinishLater(); // shows the levels again when done
            return;
        }

        for (var level = 0; level < _levels.Count; level++)
        {
            _levels[level].Visible = level == _context.Level;
            _grounds[level]?.Ghost(level == _context.Level && _context.GhostLevel is { } ghost ? _grounds[ghost]?.TerrainTexture : null);
        }

    }
}
