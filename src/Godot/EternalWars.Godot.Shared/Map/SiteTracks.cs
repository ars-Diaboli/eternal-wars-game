using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Visibility;
using Godot;
using Point = System.Numerics.Vector2;

namespace EternalWars.Godot.Shared.Map;

/// <summary>One level's remembered doors and their worn paths. Resolve once the drawn footprints are indexed (ADR-632).</summary>
internal sealed class SiteTracks(AdventureMap map, ShaderMaterial terrain)
{
    private readonly List<ShaderMaterial> _surfaces = [terrain];
    private readonly Dictionary<MapObjectId, Doorway> _doors = [];
    private readonly Dictionary<MapObjectId, IReadOnlyList<EntrancePath>> _paths = [];
    private readonly HashSet<MapObjectId> _removed = [];
    private ImageTexture? _texture;
    private byte[]? _pixels;
    private bool _changed;

    // Grass reads the mask on the GPU. Larger, solid plants are culled at their
    // roots when their chunk is rebuilt, including when a path disappears.
    public event Action<EntrancePath>? WearChanged;

    public bool WornAt(Vector3 root)
    {
        if (_pixels is null || _paths.Count == 0) return false;
        var x = Mathf.FloorToInt((root.X / MapSpace.TileSize + .5f) * EntrancePath.Samples);
        var y = Mathf.FloorToInt((root.Z / MapSpace.TileSize + .5f) * EntrancePath.Samples);
        var width = map.Width * EntrancePath.Samples;
        return (uint)x < width && (uint)y < map.Height * EntrancePath.Samples && _pixels[2 * ((y * width) + x) + 1] > 45;
    }

    private void Invalidate(IReadOnlyList<EntrancePath> paths)
    {
        _changed = true;
        foreach (var path in paths) WearChanged?.Invoke(path);
    }

    private void Forget(MapObjectId id)
    {
        if (_paths.Remove(id, out var old)) Invalidate(old);
    }

    public void Release()
    {
        _surfaces.Clear();
        _texture?.Dispose();
    }

    // Each level has its own materials. A viewer change updates all three surfaces with one upload.
    public void Bind(ShaderMaterial material)
    {
        _surfaces.Add(material);
        material.SetShaderParameter("track_size", new Vector2(map.Width, map.Height));
        if (_texture is not null)
        {
            material.SetShaderParameter("yard_tracks", _texture);
            material.SetShaderParameter("has_tracks", _paths.Count > 0);
        }
    }

    public void Register(KnownObject known, Transform3D place)
    {
        var axes = place.Basis.Orthonormalized();
        var forward = new Point(axes.Z.X, axes.Z.Z);
        if (HamletYard.Supports(known.Definition.Id))
        {
            var door = place.Origin + (axes.Z * ((known.Definition.Footprint.Height * .5f) - .18f));
            _doors[known.Id] = Doorway.Hamlet(new Point(door.X, door.Z), forward, known.Position.Level);
        }
        else if (Doorway.Site(known, forward) is { } site)
        {
            _doors[known.Id] = site;
        }
    }

    public void Remove(MapObjectId id)
    {
        _doors.Remove(id);
        // A terrain edit can rebuild a standing model at exactly the same door.
        // Compare its old tracks in Connect before invalidating the entire texture.
        if (_paths.ContainsKey(id))
        {
            _removed.Add(id);
        }
    }

    public bool StraightExit(MapObjectId id)
    {
        if (_paths.TryGetValue(id, out var paths))
        {
            var door = _doors[id];
            foreach (var path in paths)
            {
                if (path.Fades) continue;
                var delta = path.End - door.Point;
                if (Point.Dot(delta, door.Facing) > .74f && Point.Dot(delta, door.Facing) > .94f * delta.Length())
                {
                    return true;
                }
            }
        }

        return false;
    }

    public void Connect(MapViewContext context, DrawnObjectTiles tiles, CornerArea changes)
    {
        if (!context.Shows(MapLayer.Roads))
        {
            foreach (var paths in _paths.Values) Invalidate(paths);
            _paths.Clear();
            return;
        }

        var area = changes.Grow(EntrancePaths.Reach);
        foreach (var (id, door) in _doors)
        {
            if (area.Touches(door.Tile))
            {
                Update(id, door, context, tiles);
            }
        }
    }

    private void Update(MapObjectId id, Doorway door, MapViewContext context, DrawnObjectTiles tiles)
    {
        // A guard, a pickup and any other known footprint interrupt the path. Only leave through our own door.
        bool Free(MapPosition p) => tiles.At(p) is not { } other || (other == id && p == door.Tile);
        Doorway? Neighbour(MapPosition p) =>
            tiles.At(p) is { } other && other != id && _doors.TryGetValue(other, out var next) ? next : null;

        var paths = new EntrancePaths(context.State.Map, door, context.IsExplored, Free, Neighbour).Approaches();
        if (paths.Count == 0)
        {
            Forget(id);
        }
        else if (!_paths.TryGetValue(id, out var previous) || !previous.SequenceEqual(paths))
        {
            if (previous is not null) Invalidate(previous);
            _paths[id] = paths;
            Invalidate(paths);
        }
    }

    public void Upload()
    {
        foreach (var id in _removed)
        {
            if (!_doors.ContainsKey(id))
            {
                Forget(id);
            }
        }
        _removed.Clear();

        if (!_changed)
        {
            return;
        }

        _changed = false;
        foreach (var surface in _surfaces)
        {
            surface.SetShaderParameter("has_tracks", _paths.Count > 0);
        }
        if (_paths.Count == 0)
        {
            return;
        }

        var width = map.Width * EntrancePath.Samples;
        var height = map.Height * EntrancePath.Samples;
        // Red feeds the road shoulders and grass as before. Green isolates the worn site paths.
        _pixels ??= new byte[width * height * 2];
        System.Array.Clear(_pixels);
        foreach (var (id, paths) in _paths)
        {
            for (var i = 0; i < paths.Count; i++)
            {
                paths[i].Paint(_pixels, width, 2, _doors[id].Worn);
            }
        }

        using var image = Image.CreateFromData(width, height, false, Image.Format.Rg8, _pixels);
        if (_texture is null)
        {
            _texture = ImageTexture.CreateFromImage(image);
            foreach (var surface in _surfaces)
            {
                surface.SetShaderParameter("yard_tracks", _texture);
            }
        }
        else
        {
            _texture.Update(image);
        }
    }
}
