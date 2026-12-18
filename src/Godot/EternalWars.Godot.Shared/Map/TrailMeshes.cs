using EternalWars.Core.Domain.Map;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>
/// Reusable sections of passable debris. X spans one bend, Z is metres either side, and the tallest
/// parts are just a few centimetres high. Separate pieces leave the ground visible between them.
/// </summary>
internal sealed class TrailMeshes
{
    private const float Step = 0.27f;
    private static readonly StandardMaterial3D Finish = new()
    {
        VertexColorUseAsAlbedo = true,
        VertexColorIsSrgb = true,
        CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        Roughness = 0.94f,
    };

    private readonly List<Vector3> _points = [];
    private readonly List<Vector3> _normals = [];
    private readonly List<Color> _colours = [];

    public static Mesh Create(TrailKind kind)
    {
        var mesh = new TrailMeshes();
        switch (kind)
        {
            case TrailKind.Root:
            case TrailKind.DeadRoot:
                mesh.Root(kind == TrailKind.DeadRoot);
                break;
            case TrailKind.Branch:
                mesh.Branch();
                break;
            case TrailKind.Leaves:
                mesh.Leaves();
                break;
            case TrailKind.Ivy:
                mesh.Ivy();
                break;
            case TrailKind.Gravel:
            case TrailKind.Moss:
                mesh.Outwash(kind == TrailKind.Moss);
                break;
            case TrailKind.Wrack:
                mesh.Wrack();
                break;
            case TrailKind.Straw:
                mesh.Straw();
                break;
            case TrailKind.Thorn:
                mesh.Thorn();
                break;
            case TrailKind.Timber:
                mesh.Timber();
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(kind));
        }

        return mesh.Bake();
    }

    private void Root(bool dry)
    {
        var bark = new Color(dry ? "624535" : "68452a");
        var knee = new Vector3(0.31f, dry ? 0.016f : 0.036f, 0.021f);
        var curl = new Vector3(0.68f, 0.021f, -0.015f);
        var radius = dry ? 0.021f : 0.034f;
        Ridge(new(0, 0.014f, 0), knee, radius, radius * 1.18f, bark);
        Ridge(knee, curl, radius * 1.18f, radius * 0.8f, bark.Lightened(0.1f));
        Ridge(curl, new(1, 0.014f, 0), radius * 0.8f, radius, bark);
        var fork = new Vector3(0.59f, 0.018f, 0.071f);
        Ridge(knee, fork, radius * 0.65f, 0.009f, bark);
        Ridge(fork, new(0.86f, -0.003f, 0.123f), 0.009f, 0.002f, bark.Darkened(0.13f));
        Ridge(fork, new(0.92f, 0, 0.062f), 0.006f, 0.001f, bark);
        if (!dry)
        {
            Chip(0.22f, -0.016f, 0.034f, 0.03f, new("637040"));
        }
    }

    private void Branch()
    {
        var bark = new Color("806040");
        var elbow = new Vector3(0.42f, 0.02f, -0.011f);
        Ridge(new(0, 0.012f, 0), elbow, 0.016f, 0.022f, bark);
        Ridge(elbow, new(1, 0.012f, 0), 0.022f, 0.016f, bark.Lightened(0.07f));
        var tip = new Vector3(0.67f, 0.024f, 0.068f);
        Ridge(elbow, tip, 0.012f, 0.007f, bark);
        Ridge(tip, new(0.98f, 0.031f, 0.1f), 0.007f, 0.002f, bark.Darkened(0.14f));
        Ridge(tip, new(0.64f, 0.046f, 0.131f), 0.005f, 0.002f, bark);
        Leaf(0.08f, -0.03f, 0.22f, -0.04f, 0.019f, new("97612e"));
    }

    private void Leaves()
    {
        Leaf(0.03f, -0.054f, 0.36f, 0.048f, 0.025f, new("985333"));
        Leaf(0.39f, -0.006f, -0.18f, 0.069f, 0.033f, new("a88037"));
        Leaf(0.49f, 0.007f, 0.25f, -0.099f, 0.031f, new("845632"));
        Leaf(0.41f, 0.028f, 0.36f, 0.044f, 0.029f, new("b76e2a"));
        Leaf(0.84f, 0.036f, 0.12f, -0.068f, 0.024f, new("766932"));
        Ridge(new(0.04f, 0, 0.096f), new(0.37f, 0.005f, 0.127f), 0.006f, 0.002f, new("7a4732"));
        Ridge(new(0.12f, 0, 0.127f), new(0.39f, 0.005f, 0.084f), 0.003f, 0.002f, new("a66b38"));
    }

    private void Ivy()
    {
        var stalk = new Color("455029");
        var joint = new Vector3(0.24f, 0.01f, -0.015f);
        Ridge(Vector3.Zero, joint, 0.009f, 0.009f, stalk);
        Ridge(joint, new(1, 0, 0), 0.009f, 0.009f, stalk);
        Ridge(joint, new(0.66f, 0.007f, 0.078f), 0.007f, 0.004f, stalk);
        Leaf(0.24f, -0.015f, -0.16f, -0.055f, 0.026f, new("63843e"));
        Leaf(0.28f, -0.013f, 0.33f, -0.09f, 0.044f, new("46752e"));
        Leaf(0.5f, 0.039f, -0.11f, 0.09f, 0.039f, new("537930"));
        Leaf(0.64f, 0.073f, 0.31f, 0.041f, 0.032f, new("8b9b48"));
        Leaf(0.75f, -0.004f, 0.21f, -0.051f, 0.027f, new("5e8434"));
        Chip(0.62f, 0.064f, 0.021f, 0.042f, new("96789e"));
        Chip(0.74f, 0.058f, 0.015f, 0.032f, new("aa8da5"));
    }

    private void Outwash(bool moss)
    {
        var baseColour = new Color(moss ? "516534" : "746b5c");
        var light = new Color(moss ? "839145" : "a29a8d");
        var width = moss ? 1.18f : 0.95f;
        Chip(0.25f, -0.035f, 0.05f * width, 0.035f, baseColour);
        Chip(0.41f, 0.05f, 0.042f * width, 0.026f, light);
        Chip(0.64f, -0.014f, 0.044f * width, 0.028f, baseColour.Lightened(0.07f));
        Chip(0.73f, -0.102f, 0.022f * width, 0.015f, light);
        Chip(0.86f, 0.032f, 0.027f * width, 0.019f, baseColour);
        Chip(0.6f, 0.112f, 0.016f * width, 0.01f, baseColour);
        if (moss)
        {
            Leaf(0.25f, 0.02f, -0.18f, 0.044f, 0.027f, light);
            Leaf(0.44f, -0.055f, -0.07f, -0.058f, 0.023f, light);
            Leaf(0.44f, -0.055f, 0.19f, -0.041f, 0.019f, baseColour);
        }
    }

    private void Wrack()
    {
        var weed = new Color("52502a");
        Leaf(0.1f, 0.063f, 0.47f, -0.09f, 0.025f, weed);
        Leaf(0.49f, -0.047f, 0.42f, 0.11f, 0.017f, new("656232"));
        Leaf(0.11f, -0.078f, 0.25f, 0.08f, 0.013f, new("735135"));
        Leaf(0.48f, -0.026f, 0.36f, -0.077f, 0.021f, weed);
        Ridge(new(0.17f, 0.003f, 0.11f), new(0.81f, 0.01f, 0.081f), 0.019f, 0.011f, new("8c7155"));
        Chip(0.72f, -0.001f, 0.016f, 0.016f, new("ac9c7d"));
    }

    private void Straw()
    {
        var stalk = new Color("b18c4a");
        Leaf(0.02f, 0.03f, 0.75f, 0.014f, 0.015f, stalk);
        Leaf(0.03f, 0.064f, 0.43f, -0.094f, 0.013f, new("8d6a3e"));
        Leaf(0.23f, -0.039f, 0.74f, 0.034f, 0.012f, new("c7ab69"));
        Leaf(0.17f, -0.09f, 0.42f, 0.025f, 0.014f, stalk);
        Leaf(0.49f, -0.066f, 0.47f, -0.043f, 0.013f, new("846131"));
    }

    private void Thorn()
    {
        var stalk = new Color("4a2636");
        var tip = new Color("85545c");
        var knot = new Vector3(0.42f, 0.019f, -0.037f);
        var fork = new Vector3(0.6f, 0.029f, 0.069f);
        Ridge(new(0, 0.01f, 0), knot, 0.013f, 0.019f, stalk);
        Ridge(knot, new(1, 0.01f, 0), 0.019f, 0.013f, stalk);
        Ridge(knot, fork, 0.012f, 0.008f, stalk);
        Ridge(fork, new(0.92f, 0.019f, 0.073f), 0.008f, 0.001f, stalk);
        Ridge(fork, new(0.51f, 0.058f, 0.127f), 0.008f, 0.001f, tip);
        Ridge(knot, new(0.35f, 0.037f, -0.102f), 0.013f, 0.001f, tip);
    }

    private void Timber()
    {
        // A splintered, half-buried strip of mine timber and two loose flakes of bark.
        var wood = new Color("66503e");
        Ridge(new(0.04f, 0.006f, 0), new(0.69f, 0.026f, 0.018f), 0.028f, 0.034f, wood);
        Ridge(new(0.54f, 0.022f, 0.006f), new(0.98f, 0.011f, 0), 0.018f, 0.004f, wood);
        Ridge(new(0.54f, 0.022f, 0.038f), new(0.83f, 0.012f, 0.049f), 0.012f, 0.003f, wood.Lightened(0.13f));
        Leaf(0.62f, -0.061f, -0.32f, -0.02f, 0.016f, wood);
        Leaf(0.04f, 0.042f, 0.24f, 0.057f, 0.014f, wood.Darkened(0.21f));
    }

    // Two sloping sides under a ridgeline. Width stays in metres as a segment bends or grows.
    private void Ridge(Vector3 a, Vector3 b, float width, float tip, Color colour)
    {
        var axis = b - a;
        var across = new Vector3(-axis.Z, 0, axis.X * Step).Normalized();
        var side = new Vector3(across.X / Step, 0, across.Z);
        var left = a - (side * width) - (Vector3.Up * width);
        var right = a + (side * width) - (Vector3.Up * width);
        var endLeft = b - (side * tip) - (Vector3.Up * tip);
        var endRight = b + (side * tip) - (Vector3.Up * tip);
        Face(a, b, left, colour);
        Face(left, b, endLeft, colour);
        Face(a, right, b, colour.Darkened(0.2f));
        Face(right, endRight, b, colour.Darkened(0.2f));
    }

    // A folded blade with a pronounced midrib, standing off the ground in the centre.
    private void Leaf(float x, float z, float dx, float dz, float width, Color colour)
    {
        var a = new Vector3(x, 0.003f, z);
        var along = new Vector3(dx, 0, dz);
        var b = a + along;
        var side = new Vector3(-dz, 0, dx * Step).Normalized() * width;
        side.X /= Step;
        var ridge = a + (along * 0.43f) + (Vector3.Up * width * 0.7f);
        var left = a + (along * 0.33f) - side;
        var right = a + (along * 0.46f) + side;
        Face(a, left, ridge, colour);
        Face(b, ridge, left, colour.Lightened(0.04f));
        Face(a, ridge, right, colour.Darkened(0.13f));
        Face(b, right, ridge, colour);
    }

    private void Chip(float x, float z, float r, float height, Color colour)
    {
        var a = new Vector3(x - (r / Step), 0, z - (0.32f * r));
        var b = new Vector3(x + (0.19f * r / Step), -0.006f, z - r);
        var c = new Vector3(x + (r / Step), 0, z + (0.51f * r));
        var d = new Vector3(x - (0.23f * r / Step), -0.004f, z + r);
        var top = new Vector3(x - (0.35f * r / Step), height, z);
        Face(a, b, top, colour);
        Face(b, c, top, colour.Lightened(0.11f));
        Face(c, d, top, colour.Darkened(0.13f));
        Face(d, a, top, colour);
    }

    private void Face(Vector3 a, Vector3 b, Vector3 c, Color colour)
    {
        // Clip the outer corners of bent strips to their joints. The path checks the
        // complete lateral envelope for contacts with roads, hidden cells and obstacles.
        a.X = Math.Clamp(a.X, 0, 1);
        b.X = Math.Clamp(b.X, 0, 1);
        c.X = Math.Clamp(c.X, 0, 1);
        var normal = (c - a).Cross(b - a).Normalized();
        if (normal.Y < 0)
        {
            (b, c) = (c, b);
            normal = -normal;
        }

        _points.AddRange([a, b, c]);
        _normals.AddRange([normal, normal, normal]);
        _colours.AddRange([colour, colour, colour]);
    }

    private Mesh Bake()
    {
        using var arrays = new global::Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = _points.ToArray();
        arrays[(int)Mesh.ArrayType.Normal] = _normals.ToArray();
        arrays[(int)Mesh.ArrayType.Color] = _colours.ToArray();
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        mesh.SurfaceSetMaterial(0, Finish);
        return mesh;
    }
}
