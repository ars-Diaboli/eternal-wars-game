using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>ADR-581. One batch of animated lights per level and a reusable extruded mesh for each action.</summary>
internal sealed class RouteMarkers
{
    internal enum Kind { Wisp, Destination, Blocked, Encounter, Visit }

    internal readonly record struct Light(int Level, Vector3 At, Color Colour, int Step, bool Later, Kind Marker);

    private readonly Dictionary<Kind, ArrayMesh> _signs = [];
    private readonly QuadMesh _quad = new()
    {
        Size = Vector2.One,
        Material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shared/shaders/route_wisp.gdshader"), RenderPriority = 8 },
    };

    public MultiMeshInstance3D Wisps(Light[] lights)
    {
        var batch = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            UseColors = true,
            UseCustomData = true,
            Mesh = _quad,
            InstanceCount = lights.Length,
        };
        for (var i = 0; i < lights.Length; i++)
        {
            var light = lights[i];
            batch.SetInstanceTransform(i, new Transform3D(Basis.Identity, light.At));
            batch.SetInstanceColor(i, light.Colour.SrgbToLinear());
            batch.SetInstanceCustomData(i, new Color(light.Step, light.Later ? 0.71f : 1f, (float)light.Marker, 0));
        }

        return new MultiMeshInstance3D
        {
            Multimesh = batch,
            ExtraCullMargin = 1,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
    }

    public MeshInstance3D Sign(Kind kind, Color colour)
    {
        if (!_signs.TryGetValue(kind, out var mesh))
        {
            mesh = BuildSign(kind, colour);
            _signs.Add(kind, mesh);
        }

        return new MeshInstance3D
        {
            Mesh = mesh,
            ExtraCullMargin = 0.5f,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
    }

    // Local XZ is the tangent plane. One design unit is 1/40 of a map cell.
    private static ArrayMesh BuildSign(Kind kind, Color colour)
    {
        using var surface = new SurfaceTool();
        surface.Begin(Mesh.PrimitiveType.Triangles);
        for (var i = 0; i < 3; i++)
        {
            Vector2[] arc = new Vector2[46];
            for (var j = 0; j <= 22; j++)
            {
                var ray = Vector2.FromAngle((i * Mathf.Tau / 3) + (1.3f * j / 22));
                arc[j] = ray * 10.7f;
                arc[45 - j] = ray * 9.3f;
            }

            Extrude(surface, arc, ring: true);
        }

        switch (kind)
        {
            case Kind.Blocked:
                Extrude(surface, [new(-6, -4), new(-4, -6), new(0, -2), new(4, -6), new(6, -4), new(2, 0),
                    new(6, 4), new(4, 6), new(0, 2), new(-4, 6), new(-6, 4), new(-2, 0)]);
                break;
            case Kind.Encounter:
                Extrude(surface, [new(-2, -7), new(2, -7), new(1, 1), new(-1, 1)]);
                Extrude(surface, Enumerable.Range(0, 12).Select(i => new Vector2(0, 5) + Vector2.FromAngle(i * Mathf.Tau / 12) * 1.8f).ToArray());
                break;
            case Kind.Visit:
                Extrude(surface, [new(0, -8), new(2, -2), new(7, 0), new(2, 2), new(0, 8), new(-2, 2), new(-7, 0), new(-2, -2)]);
                break;
        }

        var material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shared/shaders/route_sign.gdshader"), RenderPriority = 9 };
        material.SetShaderParameter("accent", colour);
        surface.SetMaterial(material);
        return surface.Commit();
    }

    private static void Extrude(SurfaceTool surface, Vector2[] outline, bool ring = false)
    {
        var bottom = ring ? 0.04f : 0.105f;
        var top = bottom + (ring ? 0.028f : 0.06f);
        void Vertex(Vector2 point, float height, float brightness)
        {
            surface.SetUV(new Vector2(ring ? 1 : 0, brightness));
            surface.AddVertex(new Vector3(point.X / 40, height, point.Y / 40));
        }

        for (var i = 0; i < outline.Length; i++)
        {
            var a = outline[i];
            var b = outline[(i + 1) % outline.Length];
            Vertex(a, bottom, 0.12f);
            Vertex(b, bottom, 0.12f);
            Vertex(b, top, 0.48f);
            Vertex(b, top, 0.48f);
            Vertex(a, top, 0.48f);
            Vertex(a, bottom, 0.12f);
        }

        foreach (var index in Geometry2D.TriangulatePolygon(outline))
        {
            Vertex(outline[index], top, 1);
        }
    }
}
