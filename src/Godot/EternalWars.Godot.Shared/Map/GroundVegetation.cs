using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>Two small meshes shared by every patch and runner. UV.x measures the free part of a blade.</summary>
internal sealed class GroundVegetation
{
    private readonly List<Vector3> _positions = [];
    private readonly List<Vector3> _normals = [];
    private readonly List<Color> _colours = [];
    private readonly List<Vector2> _uv = [];
    private readonly List<int> _indices = [];

    public static Mesh Grass()
    {
        var mesh = new GroundVegetation();
        // An open, asymmetric fan. Short blades fill the gaps at the base of longer, bent blades.
        for (var i = 0; i < 24; i++)
        {
            var angle = i * 2.39996f;
            var direction = new Vector3(MathF.Cos(angle), 0, MathF.Sin(angle));
            var width = direction.Cross(Vector3.Up) * (0.016f + (0.011f * Wave(i, 2.13f)));
            var root = (direction * new Vector3(0.18f, 0, 0.112f) * MathF.Sqrt(i / 24f)) - (Vector3.Up * 0.031f);
            var height = Vector3.Up * (0.103f + (0.135f * Wave(i, 5.26f)));
            var lean = (direction * (0.05f + (0.092f * Wave(i, 0.68f)))) + (Vector3.Right * 0.034f);
            var normal = (Vector3.Up + (direction * 0.44f)).Normalized();
            var tint = new Color(0.76f, 0.84f, 0.64f).Lerp(Colors.White, Wave(i, 3.7f));
            var baseColour = tint * new Color(0.21f, 0.3f, 0.15f);
            var tip = tint.Lerp(new Color(1f, 0.91f, 0.50f), Wave(i, 2.4f) * 0.6f);
            var start = mesh.Vertex(root - width, normal, baseColour);
            mesh.Vertex(root + width, normal, baseColour);
            if (i % 2 == 0)
            {
                mesh.Vertex(root + (height * 0.75f) + lean, normal, tint, 0.7f);
                mesh.Triangle(start, 0, 1, 2);
                continue;
            }

            var middle = root + (height * 0.64f) + (lean * 0.31f);
            mesh.Vertex(middle - (width * 0.68f), normal, tint * new Color(0.64f, 0.72f, 0.45f), 0.53f);
            mesh.Vertex(middle + (width * 0.68f), normal, tint * new Color(0.76f, 0.82f, 0.59f), 0.53f);
            mesh.Vertex(root + height + lean, normal, tip, 1f);
            mesh.Triangle(start, 0, 1, 2);
            mesh.Triangle(start, 1, 3, 2);
            mesh.Triangle(start, 2, 3, 4);
        }

        return mesh.MakeMesh(false);

        static float Wave(int i, float frequency) => (1f + MathF.Sin(i * frequency)) * 0.5f;
    }

    /// <summary>A stem from x=0 to x=1 with staggered, folded heart-shaped leaves. The view fits x to each bend.</summary>
    public static Mesh Vine()
    {
        var mesh = new GroundVegetation();
        var stem = new Color(0.45f, 0.34f, 0.15f);
        mesh.Vertex(new(-0.04f, 0, -0.01f), Vector3.Up, stem);
        mesh.Vertex(new(-0.04f, 0, 0.01f), Vector3.Up, stem);
        mesh.Vertex(new(1.04f, 0, -0.009f), Vector3.Up, stem);
        mesh.Vertex(new(1.04f, 0, 0.009f), Vector3.Up, stem);
        mesh.Triangle(0, 0, 1, 2);
        mesh.Triangle(0, 1, 2, 3);
        mesh.Leaf(0.24f, 1f);
        mesh.Leaf(0.63f, -0.82f);
        return mesh.MakeMesh(true);
    }

    private void Leaf(float x, float side)
    {
        var root = new Vector3(x, 0, 0);
        var up = Vector3.Up;
        var normal = new Vector3(-0.12f, 1, side * 0.36f).Normalized();
        var a = Vertex(root, up, new(0.24f, 0.28f, 0.16f));
        Vertex(root + new Vector3(-0.17f, 0.019f, 0.03f * side), normal, new(0.43f, 0.61f, 0.47f));
        Vertex(root + new Vector3(-0.09f, 0.024f, 0.077f * side), normal, new(0.64f, 0.80f, 0.52f));
        Vertex(root + new Vector3(0.35f, 0.012f, 0.135f * side), up, new(0.85f, 0.93f, 0.61f));
        Vertex(root + new Vector3(0.34f, 0.008f, 0.041f * side), up, new(0.37f, 0.47f, 0.27f));
        Vertex(root + new Vector3(0.19f, 0.008f, 0.009f * side), up, new(0.52f, 0.62f, 0.37f));
        Vertex(root + new Vector3(0.12f, 0.039f, 0.059f * side), normal, Colors.White);
        for (var i = 0; i < 6; i++)
        {
            Triangle(a, i, (i + 1) % 6, 6);
        }
    }

    private int Vertex(Vector3 point, Vector3 normal, Color colour, float height = 0)
    {
        _positions.Add(point);
        _normals.Add(normal);
        _colours.Add(colour);
        _uv.Add(new(height, 0));
        return _positions.Count - 1;
    }

    private void Triangle(int start, int a, int b, int c)
    {
        _indices.Add(start + a);
        _indices.Add(start + b);
        _indices.Add(start + c);
    }

    private Mesh MakeMesh(bool runner)
    {
        using var arrays = new global::Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = _positions.ToArray();
        arrays[(int)Mesh.ArrayType.Normal] = _normals.ToArray();
        arrays[(int)Mesh.ArrayType.Color] = _colours.ToArray();
        arrays[(int)Mesh.ArrayType.TexUV] = _uv.ToArray();
        arrays[(int)Mesh.ArrayType.Index] = _indices.ToArray();
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        var finish = new ShaderMaterial { Shader = GD.Load<Shader>("res://shared/shaders/ground_cover.gdshader") };
        finish.SetShaderParameter("runner", runner);
        mesh.SurfaceSetMaterial(0, finish);
        return mesh;
    }
}
