using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Towns;
using EternalWars.Godot.Shared.Map;
using Godot;

namespace EternalWars.Godot.Shared.Towns;

/// <summary>
/// The town scene's background loads (TOWN-23, ADR-306, ADR-456, ADR-558): a town type's layout and its cloud texture on loader threads, so that its
/// town screen opens at once. While the scene keeps one layout (<see cref="Many"/> off) the latest town wins: a load no longer wanted is let go once
/// it is in, so the loader keeps nothing for it. While it keeps more, the loads wanted wait in a queue, the one asked for last first and those
/// asked for <c>later</c> at its end, the first in the queue loading (and one asked for ahead of a load already running beside it).
/// </summary>
internal sealed class TownLayoutLoader
{
    // Only the chosen town's built levels. Fetch consumes each request while
    // dressing. Drop any that were superseded, skipped or abandoned.
    private readonly HashSet<string> _models = [];

    private SceneryModels? _scenery;
    private MapObjectId? _loadingTown;

    private MapObjectId? _next;
    private int _idleFrames;

    // With only one layout, use idle frames to read one neighbour's imports.
    // No layout, nodes, lights or plot state are created. Follow the town list
    // in the direction the player last used, wrapping at either end.
    public void LookAhead(GameState state, Town shown, MapObjectId? previous)
    {
        if (shown.Owner is not { } owner) return;
        var towns = state.ObjectsOf<Town>().Where(t => t.Owner == owner).OrderBy(t => t.Id.Value).ToList();
        if (towns.Count < 2) return;
        var index = towns.FindIndex(t => t.Id == shown.Id);
        var forward = towns[(index + 1) % towns.Count];
        var next = previous == forward.Id ? towns[(index + towns.Count - 1) % towns.Count] : forward;
        if (next.TownType == shown.TownType || !TownScene3D.HasLayout(next.TownType.Value)) return;
        _next = next.Id;
        _idleFrames = 2;
    }

    public void Advance(GameState state)
    {
        if (_next is { } id && --_idleFrames == 0)
        {
            _next = null;
            if (state.FindObject(id) is Town next)
            {
                var type = next.TownType.Value;
                RequestModels(type, id, TownOverview.PlotsOf(state, next));
                // Keep the packed data only. Instantiation waits for an actual
                // visit, and an abandoned prediction drops its loads with the props.
                Start(TownScene3D.LayoutPath(type));
                if (ResourceLoader.Exists(TownScene3D.SkyPath(type))) Start(TownScene3D.SkyPath(type));
            }
        }
        else _scenery?.AdvanceTown();
    }

    public void RequestModels(string type, MapObjectId town, IEnumerable<PlotInfo> plots)
    {
        if (_loadingTown == town) return;
        ReleaseModels();
        _loadingTown = town;
        _scenery = TownDressing.RequestScenery(type);
        foreach (var path in TownGround.Textures(type))
            if (ResourceLoader.Exists(path)) Start(path);
        foreach (var plot in plots)
        {
            if (plot.State is not (PlotState.Built or PlotState.BuiltToday)
                || TownPlot.ModelPath(type, plot) is not { } path) continue;
            // Buildings share imported finishes. Wait for the normal synchronous
            // load when two workers could contend for an uncached dependency.
            if (ResourceLoader.GetDependencies(path).All(ResourceLoader.HasCached)) Start(path);
        }
    }

    private void Start(string path)
    {
        if (!ResourceLoader.HasCached(path) && ResourceLoader.LoadThreadedGetStatus(path) == ResourceLoader.ThreadLoadStatus.InvalidResource
            && ResourceLoader.LoadThreadedRequest(path) == Error.Ok) _models.Add(path);
    }

    public SceneryModels TakeScenery(string type)
    {
        var models = _scenery ?? TownDressing.RequestScenery(type);
        _scenery = null;
        return models;
    }

    public void ReleaseModels()
    {
        _next = null;
        _loadingTown = null;
        _scenery?.ReleaseModels();
        _scenery = null;
        foreach (var path in _models) Drop(path);
        _models.Clear();
    }

    private readonly HashSet<string> _abandoned = [];
    private readonly HashSet<string> _failed = [];
    private readonly HashSet<string> _requested = [];
    private readonly List<(string Type, MapObjectId Town)> _wanted = [];
    private bool _many;

    /// <summary>The town type whose layout loads first, if any.</summary>
    public string? PreparingType => _wanted.Count > 0 ? _wanted[0].Type : null;

    /// <summary>How many layouts wait to load or are loading.</summary>
    public int Waiting => _wanted.Count;

    /// <summary>
    /// Whether the scene keeps more than one layout (ADR-558): the loads wanted queue up instead of the latest letting go of the one before. Turned
    /// off, the loads but the first are let go.
    /// </summary>
    public bool Many
    {
        get => _many;
        set
        {
            _many = value;
            if (!value)
            {
                while (_wanted.Count > 1)
                {
                    Abandon(_wanted.Count - 1);
                }
            }
        }
    }

    /// <summary>Whether the layout of <paramref name="townType"/> is wanted (waiting or loading).</summary>
    public bool IsWanted(string townType) => _wanted.Exists(w => w.Type == townType);

    /// <summary>
    /// Loads the layout of <paramref name="townType"/> (for <paramref name="town"/>) and its cloud texture in the background; nothing for a type without
    /// a layout, one that failed, or one <paramref name="held"/> (built already). With one layout kept the load before is let go (only that for a
    /// type held); with more, the load goes first in the queue, or last when asked for <paramref name="later"/>.
    /// </summary>
    public void Prepare(string townType, MapObjectId town, bool held, bool later = false)
    {
        if (!TownScene3D.HasLayout(townType) || _failed.Contains(townType))
        {
            return;
        }

        var index = _wanted.FindIndex(w => w.Type == townType);
        if (!_many)
        {
            if (index == 0)
            {
                return;
            }

            while (_wanted.Count > 0)
            {
                Abandon(0); // the latest town wins: one layout is kept
            }

            if (!held)
            {
                Want(0, townType, town);
            }

            return;
        }

        if (held || (index >= 0 && (later || index == 0)))
        {
            return;
        }

        if (index > 0)
        {
            _wanted.RemoveAt(index); // asked for now: it goes first
        }

        Want(later ? _wanted.Count : 0, townType, town);
    }

    /// <summary>
    /// The layout of <paramref name="townType"/> is being built now: its load is taken (<see cref="Fetch{T}"/> waits for what is still loading); with
    /// one layout kept any other is let go.
    /// </summary>
    public void Take(string townType)
    {
        var index = _wanted.FindIndex(w => w.Type == townType);
        if (index >= 0)
        {
            _wanted.RemoveAt(index);
            _requested.Remove(townType);
        }

        if (!_many)
        {
            while (_wanted.Count > 0)
            {
                Abandon(0); // a town of another type opened: it is the layout kept
            }
        }

        Pump();
    }

    /// <summary>
    /// Lets go of the loads no longer wanted that are in; once a layout loading and its cloud texture are in, the type and town it was for (the loader
    /// has done with it), else null. A layout that failed to load is let go and not asked for again: an open loads it then, and reports why.
    /// </summary>
    public (string Type, MapObjectId Town)? Poll()
    {
        if (_abandoned.Count > 0)
        {
            _abandoned.RemoveWhere(path => ResourceLoader.LoadThreadedGetStatus(path) switch
            {
                ResourceLoader.ThreadLoadStatus.InProgress => false,
                ResourceLoader.ThreadLoadStatus.Loaded or ResourceLoader.ThreadLoadStatus.Failed => Collect(path),
                _ => true,
            });
        }

        for (var i = 0; i < _wanted.Count; i++)
        {
            var (type, town) = _wanted[i];
            if (!_requested.Contains(type))
            {
                continue;
            }

            var status = ResourceLoader.LoadThreadedGetStatus(TownScene3D.LayoutPath(type));
            var sky = ResourceLoader.Exists(TownScene3D.SkyPath(type))
                ? ResourceLoader.LoadThreadedGetStatus(TownScene3D.SkyPath(type))
                : ResourceLoader.ThreadLoadStatus.Loaded;
            if (status == ResourceLoader.ThreadLoadStatus.InProgress || sky == ResourceLoader.ThreadLoadStatus.InProgress)
            {
                continue;
            }

            _wanted.RemoveAt(i);
            _requested.Remove(type);
            if (status != ResourceLoader.ThreadLoadStatus.Loaded)
            {
                _failed.Add(type);
                _abandoned.UnionWith([TownScene3D.LayoutPath(type), TownScene3D.SkyPath(type)]);
                Pump();
                return null;
            }

            Pump();
            return (type, town);
        }

        return null;
    }

    /// <summary>Whether the background load of <paramref name="townType"/>'s layout and cloud texture is in (building it waits for nothing).</summary>
    public static bool IsIn(string townType) =>
        ResourceLoader.LoadThreadedGetStatus(TownScene3D.LayoutPath(townType)) == ResourceLoader.ThreadLoadStatus.Loaded
        && (!ResourceLoader.Exists(TownScene3D.SkyPath(townType))
            || ResourceLoader.LoadThreadedGetStatus(TownScene3D.SkyPath(townType)) != ResourceLoader.ThreadLoadStatus.InProgress);

    public void Cancel(string type)
    {
        ReleaseModels();
        var index = _wanted.FindIndex(w => w.Type == type);
        if (index >= 0) Abandon(index);
        Pump();
    }

    /// <summary>The game is leaving: nothing stays with the loader.</summary>
    public void Release()
    {
        ReleaseModels();
        while (_wanted.Count > 0)
        {
            Abandon(0);
        }

        foreach (var path in _abandoned)
        {
            Drop(path);
        }

        _abandoned.Clear();
    }

    /// <summary>
    /// The resource at <paramref name="path"/>: taken from the background load when one was asked for (waiting for it if it is still loading), else
    /// loaded now.
    /// </summary>
    public static T Fetch<T>(string path)
        where T : Resource =>
        ResourceLoader.LoadThreadedGetStatus(path) is ResourceLoader.ThreadLoadStatus.InProgress or ResourceLoader.ThreadLoadStatus.Loaded
            ? (T)ResourceLoader.LoadThreadedGet(path)
            : GD.Load<T>(path);

    /// <summary>A background load of <paramref name="path"/> still with the loader (in or still loading) is taken and dropped.</summary>
    public static void Drop(string path)
    {
        if (ResourceLoader.LoadThreadedGetStatus(path) is ResourceLoader.ThreadLoadStatus.InProgress or ResourceLoader.ThreadLoadStatus.Loaded)
        {
            Collect(path);
        }
    }

    /// <summary>Puts the load of <paramref name="townType"/> at <paramref name="index"/> in the queue and starts what should load.</summary>
    private void Want(int index, string townType, MapObjectId town)
    {
        _wanted.Insert(index, (townType, town));
        _abandoned.ExceptWith([TownScene3D.LayoutPath(townType), TownScene3D.SkyPath(townType)]);
        Pump();
    }

    /// <summary>The first load in the queue is asked of the loader's threads (with one asked for ahead of it, two run side by side).</summary>
    private void Pump()
    {
        if (_wanted.Count == 0 || !_requested.Add(_wanted[0].Type))
        {
            return;
        }

        var type = _wanted[0].Type;
        Request(TownScene3D.LayoutPath(type));
        if (ResourceLoader.Exists(TownScene3D.SkyPath(type)))
        {
            Request(TownScene3D.SkyPath(type));
        }
    }

    /// <summary>A load no longer wanted is let go once it is in (<see cref="Poll"/>).</summary>
    private void Abandon(int index)
    {
        var type = _wanted[index].Type;
        _wanted.RemoveAt(index);
        if (_requested.Remove(type))
        {
            _abandoned.UnionWith([TownScene3D.LayoutPath(type), TownScene3D.SkyPath(type)]);
        }
    }

    /// <summary>
    /// Takes a finished background load from the loader and drops it, so the loader keeps nothing for it; true. Its C# wrapper is disposed at once:
    /// left to the garbage collector, it would keep the resource (a cloud texture, a layout's meshes) in video memory until a collection (ADR-308).
    /// </summary>
    private static bool Collect(string path)
    {
        ResourceLoader.LoadThreadedGet(path)?.Dispose();
        return true;
    }

    private static void Request(string path)
    {
        if (ResourceLoader.LoadThreadedGetStatus(path) == ResourceLoader.ThreadLoadStatus.InvalidResource)
        {
            ResourceLoader.LoadThreadedRequest(path, useSubThreads: true);
        }
    }
}
