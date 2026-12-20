using System.Runtime.InteropServices;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Presentation;
using Godot;
using Point3 = System.Numerics.Vector3;

namespace EternalWars.Godot.Shared.Map;

/// <summary>Stationary building occluders follow the same per-viewer lifetime as the displayed model.</summary>
internal sealed class BuildingOccluders(MapObjectsView owner)
{
    private sealed record Geometry(Vector3[] Vertices, int[] Faces);
    private sealed class Region
    {
        public readonly Dictionary<MapObjectId, List<(Geometry Shape, Transform3D Place)>> Parts = [];
        public MapOccluder? Node;
    }

    private readonly Dictionary<MapObjectId, Vector2I> _placed = [];
    private readonly Dictionary<Vector2I, Region> _regions = [];
    private readonly HashSet<Vector2I> _dirty = [];
    private readonly List<Vector3> _vertices = [];
    private readonly List<int> _indices = [];
    private readonly Dictionary<(ArrayMesh Mesh, int Surface), Geometry?> _shapes = [];

    public void Add(MapObjectId id, MapPosition tile, SceneryModel model, Transform3D place)
    {
        if (model.Small || (place * model.Bounds).Size.Y < 1f) return;
        foreach (var (source, part) in model.Parts)
        {
            if (source is not ArrayMesh mesh || mesh.GetBlendShapeCount() != 0) continue;
            for (var i = 0; i < mesh.GetSurfaceCount(); i++)
            {
                if (mesh.SurfaceGetPrimitiveType(i) != Mesh.PrimitiveType.Triangles ||
                    (model.Material ?? mesh.SurfaceGetMaterial(i)) is not StandardMaterial3D
                    {
                        CullMode: BaseMaterial3D.CullModeEnum.Disabled, Transparency: BaseMaterial3D.TransparencyEnum.Disabled,
                        BillboardMode: BaseMaterial3D.BillboardModeEnum.Disabled, Grow: false, NextPass: null,
                    }) continue;
                if (!_shapes.TryGetValue((mesh, i), out var shape)) _shapes[(mesh, i)] = shape = Shape(mesh, i);
                if (shape is null) continue;
                var key = new Vector2I(tile.X / MapObjectsView.RegionTiles, tile.Y / MapObjectsView.RegionTiles);
                if (!_regions.TryGetValue(key, out var region)) _regions[key] = region = new();
                if (!region.Parts.TryGetValue(id, out var parts)) region.Parts[id] = parts = [];
                parts.Add((shape, place * part));
                _placed[id] = key;
                _dirty.Add(key);
            }
        }
    }

    private static Geometry? Shape(ArrayMesh mesh, int surface)
    {
        using var arrays = mesh.SurfaceGetArrays(surface);
        var points = arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var full = arrays[(int)Mesh.ArrayType.Index].AsInt32Array();
        if (full.Length == 0) return null;
        using var surfaces = mesh.Get("_surfaces").AsGodotArray();
        using var data = surfaces[surface].AsGodotDictionary();
        var levels = new List<int[]>();
        if (data.TryGetValue("lods", out var cuts))
        {
            using var lods = cuts.AsGodotArray();
            var width = data["index_data"].AsByteArray().Length / full.Length;
            if (width is not (2 or 4)) return null;
            for (var i = 1; i < lods.Count; i += 2)
            {
                var bytes = lods[i].AsByteArray();
                levels.Add(width == 4 ? MemoryMarshal.Cast<byte, int>(bytes).ToArray()
                    : Array.ConvertAll(MemoryMarshal.Cast<byte, ushort>(bytes).ToArray(), static index => (int)index));
            }
        }

        var faces = OccludingFaces.Shared(Array.ConvertAll(points, static p => new Point3(p.X, p.Y, p.Z)), full, levels);
        if (faces.Length == 0) return null;
        var vertices = new List<Vector3>();
        var remap = new Dictionary<int, int>();
        for (var i = 0; i < faces.Length; i++)
        {
            if (!remap.TryGetValue(faces[i], out var mapped))
            {
                remap[faces[i]] = mapped = vertices.Count;
                vertices.Add(points[faces[i]]);
            }
            faces[i] = mapped;
        }
        return new(vertices.ToArray(), faces);
    }

    public void Remove(MapObjectId id)
    {
        if (!_placed.Remove(id, out var key)) return;
        _regions[key].Parts.Remove(id);
        _dirty.Add(key);
    }

    // Share the visible batches' deferred upload so a reveal updates each region once.
    public void Upload()
    {
        foreach (var key in _dirty)
        {
            var region = _regions[key];
            if (region.Parts.Count == 0)
            {
                region.Node?.Retire();
                _regions.Remove(key);
                continue;
            }
            _vertices.Clear();
            _indices.Clear();
            foreach (var parts in region.Parts.Values)
            foreach (var (shape, place) in parts)
            {
                var start = _vertices.Count;
                foreach (var p in shape.Vertices) _vertices.Add(place * p);
                foreach (var i in shape.Faces) _indices.Add(start + i);
            }
            var combined = (ArrayOccluder3D?)region.Node?.Occluder ?? new ArrayOccluder3D();
            combined.SetArrays(CollectionsMarshal.AsSpan(_vertices), CollectionsMarshal.AsSpan(_indices));
            if (region.Node is not null) continue;
            region.Node = new MapOccluder { Name = "BuildingOccluder" };
            region.Node.Bind(owner, combined, Transform3D.Identity);
        }
        _dirty.Clear();
    }

    public void Release()
    {
        foreach (var region in _regions.Values) region.Node?.Retire();
        _regions.Clear();
        _dirty.Clear();
        _placed.Clear();
        _shapes.Clear();
    }
}
