using EternalWars.Core.Domain.Common;
using Godot;

namespace EternalWars.Godot.Shared.Towns;

/// <summary>
/// The town scene's background loads (TOWN-23, ADR-306, ADR-456): a town type's layout and its sky painting on loader threads, so that its
/// town screen opens at once. The latest town wins: a load no longer wanted is let go once it is in, so the loader keeps nothing for it.
/// </summary>
internal sealed class TownLayoutLoader
{
    private readonly HashSet<string> _abandoned = [];
    private (string Type, MapObjectId Town)? _preparing;

    /// <summary>The town type whose layout is loading, if any.</summary>
    public string? PreparingType => _preparing?.Type;

    /// <summary>
    /// Loads the layout of <paramref name="townType"/> (for <paramref name="town"/>) and its painting in the background, letting go of the one
    /// loading before; nothing for a type loading already or without a layout, and only the letting go for <paramref name="loadedType"/>.
    /// </summary>
    public void Prepare(string townType, MapObjectId town, string? loadedType)
    {
        if (_preparing?.Type == townType || !TownScene3D.HasLayout(townType))
        {
            return;
        }

        Abandon(); // the latest town wins: one layout is kept
        if (townType == loadedType)
        {
            return;
        }

        _preparing = (townType, town);
        _abandoned.ExceptWith([TownScene3D.LayoutPath(townType), TownScene3D.SkyPath(townType)]);
        Request(TownScene3D.LayoutPath(townType));
        if (ResourceLoader.Exists(TownScene3D.SkyPath(townType)))
        {
            Request(TownScene3D.SkyPath(townType));
        }
    }

    /// <summary>The layout of <paramref name="townType"/> is being built now: its load is taken (<see cref="Fetch{T}"/> waits for what is still loading), any other let go.</summary>
    public void Take(string townType)
    {
        if (_preparing?.Type == townType)
        {
            _preparing = null;
        }
        else
        {
            Abandon(); // a town of another type opened: it is the layout kept
        }
    }

    /// <summary>
    /// Lets go of the loads no longer wanted that are in; once the layout loading and its painting are in, the type and town it was for (the
    /// loader has done with it), else null. A layout that failed to load is let go: an open loads it then, and reports why.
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

        if (_preparing is not var (type, town))
        {
            return null;
        }

        var status = ResourceLoader.LoadThreadedGetStatus(TownScene3D.LayoutPath(type));
        var sky = ResourceLoader.Exists(TownScene3D.SkyPath(type))
            ? ResourceLoader.LoadThreadedGetStatus(TownScene3D.SkyPath(type))
            : ResourceLoader.ThreadLoadStatus.Loaded;
        if (status == ResourceLoader.ThreadLoadStatus.InProgress || sky == ResourceLoader.ThreadLoadStatus.InProgress)
        {
            return null;
        }

        _preparing = null;
        if (status != ResourceLoader.ThreadLoadStatus.Loaded)
        {
            _abandoned.UnionWith([TownScene3D.LayoutPath(type), TownScene3D.SkyPath(type)]);
            return null;
        }

        return (type, town);
    }

    /// <summary>The game is leaving: nothing stays with the loader.</summary>
    public void Release()
    {
        Abandon();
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

    /// <summary>A background load no longer wanted is let go once it is in (<see cref="Poll"/>).</summary>
    private void Abandon()
    {
        if (_preparing is var (other, _))
        {
            _abandoned.UnionWith([TownScene3D.LayoutPath(other), TownScene3D.SkyPath(other)]);
            _preparing = null;
        }
    }

    /// <summary>
    /// Takes a finished background load from the loader and drops it, so the loader keeps nothing for it; true. Its C# wrapper is disposed at once:
    /// left to the garbage collector, it would keep the resource (a painting, a layout's meshes) in video memory until a collection (ADR-308).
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
