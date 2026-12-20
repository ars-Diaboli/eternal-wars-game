using EternalWars.Core.Domain.Map;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>One shared mesh per growth form. UV.x measures the free part of a blade, UV.y the ripeness of a seed head.</summary>
internal sealed class GroundVegetation
{
    private readonly List<Vector3> _positions = [];
    private readonly List<Vector3> _normals = [];
    private readonly List<Color> _colours = [];
    private readonly List<Vector2> _uv = [];
    private readonly List<int> _indices = [];

    // Both halves fold independently around the body. Less than 0.14 m across, ten triangles.
    public static Mesh Wings()
    {
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        foreach (var sign in new[] { -1f, 1f })
        {
            Vector3[] edge = [new(0, 0, -0.024f), new(sign * 0.061f, 0, -0.047f),
                new(sign * 0.064f, 0, -0.013f), new(sign * 0.038f, 0, 0.005f),
                new(sign * 0.041f, 0, 0.036f), new(0, 0, 0.024f)];
            for (var i = 1; i < edge.Length; i++)
            {
                tool.AddVertex(new Vector3(0, 0.007f, 0));
                tool.AddVertex(edge[i - 1]);
                tool.AddVertex(edge[i]);
            }
        }

        var mesh = tool.Commit();
        mesh.ResourceName = "MeadowFlight";
        mesh.SurfaceSetMaterial(0, new ShaderMaterial { Shader = GD.Load<Shader>("res://shared/shaders/meadow_flight.gdshader") });
        return mesh;
    }

    public static Mesh Grass(GrassForm form)
    {
        var mesh = new GroundVegetation();
        // The long axis of each patch leans along local +X. Neighbouring tufts can share the same wind direction.
        switch (form)
        {
            case GrassForm.Tall:
                mesh.Tuft(14, radius: 0.14f, height: 0.27f, spread: 0.13f, sweep: 0.072f, width: 0.019f);
                mesh.SeedStem(new(-0.08f, -0.035f, -0.04f), new(0.16f, 0.35f, 0.07f), 0.78f);
                mesh.SeedStem(new(0.025f, -0.035f, 0.063f), new(0.15f, 0.285f, -0.06f), 0.55f);
                break;
            case GrassForm.Woodland:
                mesh.Tuft(11, radius: 0.087f, height: 0.15f, spread: 0.19f, sweep: 0.025f, width: 0.041f, folded: true);
                break;
            case GrassForm.Highland:
                mesh.Tuft(18, radius: 0.15f, height: 0.16f, spread: 0.078f, sweep: 0.17f, width: 0.021f);
                break;
            case GrassForm.Sedge:
                mesh.Tuft(18, radius: 0.09f, height: 0.31f, spread: 0.105f, sweep: 0.026f, width: 0.017f);
                mesh.SeedStem(new(-0.018f, -0.035f, -0.046f), new(0.076f, 0.37f, -0.05f), 0.32f);
                break;
            case GrassForm.Dry:
                mesh.Tuft(14, radius: 0.13f, height: 0.205f, spread: 0.16f, sweep: 0.07f, width: 0.018f, curled: true);
                break;
            case GrassForm.Tundra:
                mesh.Tuft(20, radius: 0.072f, height: 0.13f, spread: 0.11f, sweep: 0.046f, width: 0.024f);
                break;
            default:
                mesh.Tuft(22, radius: 0.18f, height: 0.185f, spread: 0.12f, sweep: 0.044f, width: 0.022f);
                break;
        }

        return mesh.MakeMesh(false);
    }

    // Alternate long, curved blades and short shoots. A patch totals 36–44 triangles including any seed stems.
    private void Tuft(int count, float radius, float height, float spread, float sweep, float width, bool folded = false, bool curled = false)
    {
        for (var i = 0; i < count; i++)
        {
            var angle = (i * 2.39996f) + (0.31f * MathF.Sin(i * 3.6f));
            var radial = new Vector3(MathF.Cos(angle), 0, MathF.Sin(angle));
            var distance = MathF.Sqrt(i / (float)count);
            var root = (radial * new Vector3(radius, 0, radius * 0.68f) * distance) + (Vector3.Down * 0.035f);
            var rise = Vector3.Up * (height * (0.81f + (0.48f * Wave(i, 5.26f))) * (1 - (0.23f * distance)));
            var bend = (radial * (spread * (0.52f + (0.57f * distance)))) + (Vector3.Right * (sweep * (0.62f + (0.58f * Wave(i, 1.8f)))));
            var side = bend.Normalized().Cross(Vector3.Up) * (width * (0.75f + (0.53f * Wave(i, 2.13f))));
            var normal = (Vector3.Up + (radial * 0.41f)).Normalized();
            var tint = new Color(0.69f, 0.78f, 0.6f).Lerp(Colors.White, Wave(i, 3.7f));
            var baseColour = tint * new Color(0.21f, 0.3f, 0.15f);
            var tip = tint.Lerp(new Color(1f, 0.91f, 0.50f), Wave(i, 2.4f) * 0.6f);
            if (folded)
            {
                // A raised central rib and two sloping sides catch light on the broad leaves of the woodland floor.
                var middle = root + (rise * 0.87f) + (bend * 0.52f);
                var leaf = Vertex(root, normal, baseColour);
                Vertex(middle - side, normal, tint * new Color(0.48f, 0.61f, 0.46f), 0.37f);
                Vertex(middle + (Vector3.Up * 0.021f), Vector3.Up, tint, 0.37f);
                Vertex(middle + side, normal, tint * new Color(0.67f, 0.78f, 0.6f), 0.37f);
                Vertex(root + (rise * 0.64f) + bend, Vector3.Up, tip, 0.69f);
                Triangle(leaf, 0, 2, 1);
                Triangle(leaf, 0, 3, 2);
                Triangle(leaf, 1, 2, 4);
                Triangle(leaf, 2, 3, 4);
                continue;
            }

            var start = Vertex(root - side, normal, baseColour);
            Vertex(root + side, normal, baseColour);
            if (i % 2 == 0)
            {
                Vertex(root + (rise * 0.72f) + bend, normal, tint, 0.67f);
                Triangle(start, 0, 1, 2);
                continue;
            }

            var knee = root + (rise * 0.67f) + (bend * 0.29f);
            Vertex(knee - (side * 0.68f), normal, tint * new Color(0.62f, 0.72f, 0.45f), 0.53f);
            Vertex(knee + (side * 0.68f), normal, tint * new Color(0.78f, 0.84f, 0.59f), 0.53f);
            Triangle(start, 0, 1, 2);
            Triangle(start, 1, 3, 2);
            if (curled)
            {
                var arch = root + rise + (bend * 0.78f);
                Vertex(arch - (side * 0.4f), Vector3.Up, tint, 0.76f);
                Vertex(arch + (side * 0.4f), Vector3.Up, tint, 0.76f);
                Vertex(root + (rise * 0.56f) + bend + (side * 1.7f), normal, tip, 0.83f);
                Triangle(start, 2, 3, 4);
                Triangle(start, 3, 5, 4);
                Triangle(start, 4, 5, 6);
            }
            else
            {
                Vertex(root + rise + bend, normal, tip, 1f);
                Triangle(start, 2, 3, 4);
            }
        }

        static float Wave(int i, float frequency) => (1f + MathF.Sin(i * frequency)) * 0.5f;
    }

    private void SeedStem(Vector3 root, Vector3 reach, float ripe)
    {
        var across = reach.Cross(Vector3.Up).Normalized();
        var shoulder = root + (reach * new Vector3(0.34f, 0.53f, 0.34f));
        var neck = root + (reach * 0.78f);
        var ear = root + (reach * new Vector3(0.89f, 0.87f, 0.89f));
        var stalk = Vertex(root - (across * 0.009f), Vector3.Up, new(0.38f, 0.42f, 0.15f));
        Vertex(root + (across * 0.009f), Vector3.Up, new(0.38f, 0.42f, 0.15f));
        Vertex(shoulder - (across * 0.006f), Vector3.Up, Colors.White, 0.46f);
        Vertex(shoulder + (across * 0.006f), Vector3.Up, Colors.White, 0.46f);
        Vertex(neck, Vector3.Up, Colors.White, 0.78f, ripe * 0.58f);
        Vertex(ear - (across * 0.018f), Vector3.Up, Colors.White, 0.88f, ripe);
        Vertex(ear + (across * 0.018f), Vector3.Up, Colors.White, 0.88f, ripe);
        Vertex(root + reach, Vector3.Up, Colors.White, 1f, ripe);
        Triangle(stalk, 0, 1, 2);
        Triangle(stalk, 1, 3, 2);
        Triangle(stalk, 2, 3, 4);
        Triangle(stalk, 4, 6, 5);
        Triangle(stalk, 5, 6, 7);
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

    private int Vertex(Vector3 point, Vector3 normal, Color colour, float height = 0, float ripe = 0)
    {
        _positions.Add(point);
        _normals.Add(normal);
        _colours.Add(colour);
        _uv.Add(new(height, ripe));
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
