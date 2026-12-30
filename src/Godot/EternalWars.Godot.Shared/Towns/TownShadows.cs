using EternalWars.Core.Domain.Presentation;
using Godot;
using Point3 = System.Numerics.Vector3;

namespace EternalWars.Godot.Shared.Towns;

/// <summary>One opaque shadow surface for the fixed town sun. Built only when a plot changes model.</summary>
internal sealed class TownShadows
{
    private readonly Node3D _layout;
    private readonly Basis? _toSun;
    private readonly List<Aabb> _localLights = [];

    public TownShadows(Node3D layout)
    {
        _layout = layout;
        if (layout.GetNodeOrNull<DirectionalLight3D>("Sun") is not { ShadowEnabled: true, ShadowReverseCullFace: false } sun)
            return;
        // The layout also contains the lights that are copied onto built plots.
        // Leave the native caster intact anywhere a local shadow can reach.
        foreach (var light in layout.FindChildren("*", nameof(Light3D), owned: false).OfType<Light3D>())
        {
            if (!light.ShadowEnabled || light == sun) continue;
            if (light is not OmniLight3D point) return;
            var radius = Vector3.One * point.OmniRange;
            _localLights.Add(new Aabb(InLayout(point).Origin - radius, 2 * radius));
        }
        _toSun = sun.Basis.Inverse();
    }

    public void Attach(MeshInstance3D building)
    {
        if (_toSun is not { } toSun || building.CastShadow != GeometryInstance3D.ShadowCastingSetting.On
            || building.Skin is not null || building.Mesh is not ArrayMesh { ShadowMesh: { } source }) return;
        var place = InLayout(building);
        if (place.Basis.Determinant() <= 0) return;
        if (_localLights.Count > 0)
        {
            var bounds = place * source.GetAabb();
            foreach (var light in _localLights)
                if (bounds.Intersects(light)) return;
        }

        // Work from Godot's welded position mesh. A caster follows its parent
        // through construction, which translates the building without turning it.
        int vertices = 0, elements = 0, surfaces = source.GetSurfaceCount();
        for (int i = 0; i < surfaces; i++)
        {
            int length = source.SurfaceGetArrayIndexLen(i);
            if (source.SurfaceGetPrimitiveType(i) != Mesh.PrimitiveType.Triangles || length == 0) return;
            vertices += source.SurfaceGetArrayLen(i);
            elements += length;
        }
        var points = new Vector3[vertices];
        var indices = new int[elements];
        int offset = 0, count = 0;
        for (int i = 0; i < surfaces; i++)
        {
            using var arrays = source.SurfaceGetArrays(i);
            var positions = arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            positions.CopyTo(points, offset);
            foreach (int index in arrays[(int)Mesh.ArrayType.Index].AsInt32Array())
                indices[count++] = offset + index;
            offset += positions.Length;
        }

        var projection = toSun * place.Basis;
        var projected = new Point3[points.Length];
        for (int i = 0; i < points.Length; i++)
        {
            var p = projection * points[i];
            projected[i] = new Point3(p.X, p.Y, p.Z);
        }
        int kept = TownShadowFaces.Compact(projected, indices);
        if (kept == 0 || kept == indices.Length) return;
        // Drop unused vertices too. Renumber in source order so the copy
        // can only move points left. Never write into a shared model.
        var remap = new int[vertices];
        for (int i = 0; i < kept; i++) remap[indices[i]] = 1;
        int used = 0;
        for (int i = 0; i < vertices; i++)
        {
            if (remap[i] == 0) continue;
            points[used] = points[i];
            remap[i] = used++;
        }
        for (int i = 0; i < kept; i++) indices[i] = remap[indices[i]];
        using var surface = new global::Godot.Collections.Array();
        surface.Resize((int)Mesh.ArrayType.Max);
        surface[(int)Mesh.ArrayType.Vertex] = points[..used];
        surface[(int)Mesh.ArrayType.Index] = indices[..kept];
        using var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, surface);
        building.AddChild(new MeshInstance3D
        {
            Name = "SunShadow", Mesh = mesh, Layers = building.Layers,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.ShadowsOnly,
        });
        building.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
    }

    // Layouts may be assembled before entering the scene tree.
    private Transform3D InLayout(Node3D node)
    {
        var transform = node.Transform;
        for (var parent = node.GetParent(); parent is not null && parent != _layout; parent = parent.GetParent())
        {
            if (parent is Node3D spatial) transform = spatial.Transform * transform;
        }
        return transform;
    }
}
