using Godot;

namespace EternalWars.Godot.Shared.Art;

/// <summary>One opaque surface per figure. UV carries the paint role and the rider flag.
/// The geometry is rigid. The root still owns the hop, turn and attack animations.</summary>
internal static class FigureMesh
{
    private static ShaderMaterial? _material;
    private static readonly Dictionary<(FigureShape Shape, Vector3 Size), Geometry> Shapes = [];

    public static MeshInstance3D Build(IReadOnlyList<FigurePart> parts, float scale, Color body, Color side, bool rider = false)
    {
        var mesh = GeometryOf(parts, body, side, rider);
        var figure = new MeshInstance3D { Name = "Figure", Scale = Vector3.One * scale, Mesh = mesh };
        Body(figure, body);
        Side(figure, side);
        return figure;
    }

    internal static ArrayMesh GeometryOf(IReadOnlyList<FigurePart> parts, Color body, Color side, bool rider = false)
    {
        var vertices = 0;
        var indices = 0;
        foreach (var part in parts)
        {
            var geometry = Shape(part);
            vertices += geometry.Vertices.Length;
            indices += geometry.Indices.Length;
        }

        var points = new Vector3[vertices];
        var normals = new Vector3[vertices];
        var colours = new Color[vertices];
        var roles = new Vector2[vertices];
        var triangles = new int[indices];
        var vertex = 0;
        var index = 0;
        foreach (var part in parts)
        {
            var source = Shape(part);
            var transform = part.Transform;
            var colour = PlaceholderFigure.Colour(part.Paint, body, side);
            var role = part.Paint switch
            {
                FigurePaint.Body => 1,
                FigurePaint.Side => 2,
                FigurePaint.Glow => 3,
                FigurePaint.Metal or FigurePaint.Gold => 4,
                _ => 0,
            };
            foreach (var local in source.Indices)
            {
                triangles[index++] = vertex + local;
            }

            for (var i = 0; i < source.Vertices.Length; i++, vertex++)
            {
                points[vertex] = transform * source.Vertices[i];
                normals[vertex] = transform.Basis * source.Normals[i];
                colours[vertex] = colour;
                roles[vertex] = new Vector2(role, rider ? 1 : 0);
            }
        }

        using var arrays = new global::Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = points;
        arrays[(int)Mesh.ArrayType.Normal] = normals;
        arrays[(int)Mesh.ArrayType.Color] = colours;
        arrays[(int)Mesh.ArrayType.TexUV] = roles;
        arrays[(int)Mesh.ArrayType.Index] = triangles;
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        mesh.SurfaceSetMaterial(0, _material ??= new ShaderMaterial { Shader = GD.Load<Shader>("res://shared/shaders/figure.gdshader") });
        return mesh;
    }

    public static void Body(MeshInstance3D figure, Color colour) => figure.SetInstanceShaderParameter("body_colour", Linear(colour));

    public static void Side(MeshInstance3D figure, Color colour) => figure.SetInstanceShaderParameter("side_colour", Linear(colour));

    private static Vector3 Linear(Color colour)
    {
        var linear = colour.SrgbToLinear();
        return new Vector3(linear.R, linear.G, linear.B);
    }

    // Only the fixed sketch dimensions are cached. Release the primitive's GPU resource immediately.
    private static Geometry Shape(FigurePart part)
    {
        var key = (part.Shape, part.Size);
        if (!Shapes.TryGetValue(key, out var geometry))
        {
            using var primitive = PlaceholderFigure.Mesh(part.Shape, part.Size);
            using var arrays = primitive.GetMeshArrays();
            var vertices = arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            var index = arrays[(int)Mesh.ArrayType.Index];
            Shapes[key] = geometry = new Geometry(vertices, arrays[(int)Mesh.ArrayType.Normal].AsVector3Array(),
                index.VariantType == Variant.Type.Nil ? [.. Enumerable.Range(0, vertices.Length)] : index.AsInt32Array());
        }

        return geometry;
    }

    private sealed record Geometry(Vector3[] Vertices, Vector3[] Normals, int[] Indices);
}
