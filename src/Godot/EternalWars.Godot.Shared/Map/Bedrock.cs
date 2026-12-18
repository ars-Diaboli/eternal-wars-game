using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>One instanced mesh per stone. Inclined beds break into shorter, lower shelves and chips.</summary>
internal sealed class Bedrock
{
    internal enum Kind { None, Granite, Moss, Sandstone, Slate, Basalt }

    // Straight fractures alternating with broken corners, in clockwise order seen from above.
    private static readonly Vector2[] Rim =
    [
        new(1f, 0.26f), new(0.64f, 0.88f), new(-0.15f, 1f), new(-0.94f, 0.54f),
        new(-0.84f, -0.5f), new(-0.38f, -0.92f), new(0.52f, -0.83f), new(0.89f, -0.62f),
    ];

    private readonly List<Vector3> _points = [];
    private readonly List<Vector3> _normals = [];
    private readonly List<Color> _colours = [];

    public static Mesh Make(Kind kind, bool ridge)
    {
        var rock = new Bedrock();
        var (stone, cap) = kind switch
        {
            Kind.Slate => (new Color("99a6ba"), new Color("f6fbff")),
            Kind.Sandstone => (new Color("bc6947"), new Color("e19760")),
            Kind.Moss => (new Color("746b58"), new Color("778047")),
            Kind.Basalt => (new Color("48434b"), new Color("73676c")),
            _ => (new Color("807571"), new Color("a99f89")),
        };

        // High side of a fault and its broken toe. Bury the base even on the downhill side.
        if (ridge)
        {
            var pitch = kind == Kind.Slate ? 0.35f : 0.14f;
            rock.Shelf(new(-0.04f, -0.12f), new(0.69f, 0.37f), 1f, pitch, 0.14f, stone, cap);
            rock.Shelf(new(0.08f, 0.21f), new(0.57f, 0.27f), 0.57f, -pitch, -0.25f, stone, cap);
            rock.Shelf(new(0.23f, 0.47f), new(0.36f, 0.15f), 0.38f, pitch, -0.17f, stone, cap);
            // Fragments thin out toward the toe, sharing the ridge's material and instance.
            rock.Chip(new(-0.37f, 0.53f), 0.11f, 0.22f, stone);
            rock.Chip(new(-0.21f, 0.61f), 0.055f, 0.13f, cap);
            rock.Chip(new(0.09f, 0.63f), 0.08f, 0.16f, stone);
            rock.Chip(new(0.21f, 0.67f), 0.045f, 0.09f, cap);
        }
        else
        {
            rock.Shelf(new(-0.26f, 0.21f), new(0.28f, 0.16f), 0.72f, 0.27f, 0.64f, stone, cap);
        }

        rock.Chip(new(-0.47f, 0.13f), 0.15f, 0.50f, stone);
        rock.Chip(new(-0.34f, 0.34f), 0.14f, 0.42f, stone.Lightened(0.12f));
        rock.Chip(new(-0.26f, 0.49f), 0.08f, 0.30f, stone);
        rock.Chip(new(-0.08f, 0.51f), 0.065f, 0.21f, cap);
        rock.Chip(new(0.14f, 0.52f), 0.12f, 0.24f, stone.Lightened(0.15f));
        rock.Chip(new(0.4f, -0.28f), 0.13f, 0.35f, stone);
        rock.Chip(new(0.48f, -0.18f), 0.09f, 0.22f, stone.Darkened(0.15f));
        return rock.MeshOf();
    }

    private void Shelf(Vector2 centre, Vector2 size, float height, float pitch, float angle, Color stone, Color cap)
    {
        var previous = new Vector3[Rim.Length];
        var current = new Vector3[Rim.Length];
        void Layer(float width, float rise, Color face)
        {
            for (var i = 0; i < Rim.Length; i++)
            {
                var edge = Rim[i];
                var p = centre + (edge * size * width).Rotated(angle);
                var slope = (edge.X * pitch) - (edge.Y * 0.21f) + ((i % 3) * 0.073f);
                current[i] = new Vector3(p.X, height * (rise + slope), p.Y);
            }

            if (rise > 0)
            {
                for (var i = 0; i < Rim.Length; i++)
                {
                    var j = (i + 1) % Rim.Length;
                    var colour = face.Darkened(0.042f * (i % 4));
                    Face(previous[i], previous[j], current[i], colour);
                    Face(current[i], previous[j], current[j], colour);
                }
            }

            (current, previous) = (previous, current);
        }

        Layer(1.35f, -1.6f, stone);
        Layer(0.96f, 0.18f, stone.Darkened(0.13f));
        Layer(0.80f, 0.52f, stone);
        Layer(0.85f, 0.61f, stone.Darkened(0.2f));
        Layer(0.68f, 0.86f, stone.Lightened(0.14f));
        Layer(0.48f, 1f, cap.Darkened(0.06f));
        var peak = new Vector3(centre.X, height * 1.09f, centre.Y);
        for (var i = 0; i < Rim.Length; i++)
        {
            Face(peak, previous[i], previous[(i + 1) % Rim.Length], cap);
        }
    }

    private void Chip(Vector2 centre, float radius, float height, Color stone)
    {
        var peak = new Vector3(centre.X, height, centre.Y);
        var foot = new Vector3(centre.X, -1.6f, centre.Y);
        Vector3 Edge(int i)
        {
            var index = i % Rim.Length;
            var p = centre + (Rim[index] * radius);
            return new Vector3(p.X, height * (0.32f + (0.25f * (index % 3))), p.Y);
        }

        for (var i = 0; i < Rim.Length; i += 2)
        {
            Face(peak, Edge(i), Edge(i + 2), stone);
            Face(foot, Edge(i + 2), Edge(i), stone.Darkened(0.22f));
        }
    }

    private void Face(Vector3 a, Vector3 b, Vector3 c, Color colour)
    {
        var normal = (c - a).Cross(b - a).Normalized();
        _points.AddRange([a, b, c]);
        _normals.AddRange([normal, normal, normal]);
        _colours.AddRange([colour, colour, colour]);
    }

    private Mesh MeshOf()
    {
        const string stone = SceneryModels.Folder + "textures/setpiece_stone_";
        var mesh = new ArrayMesh();
        using var arrays = new global::Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = _points.ToArray();
        arrays[(int)Mesh.ArrayType.Normal] = _normals.ToArray();
        arrays[(int)Mesh.ArrayType.Color] = _colours.ToArray();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        mesh.SurfaceSetMaterial(0, new StandardMaterial3D
        {
            VertexColorUseAsAlbedo = true,
            VertexColorIsSrgb = true,
            Uv1Triplanar = true,
            Uv1WorldTriplanar = true,
            AlbedoTexture = GD.Load<Texture2D>(stone + "albedo.png"),
            NormalEnabled = true,
            NormalTexture = GD.Load<Texture2D>(stone + "normal.png"),
            NormalScale = 0.64f,
            Roughness = 0.89f,
        });
        return mesh;
    }
}
