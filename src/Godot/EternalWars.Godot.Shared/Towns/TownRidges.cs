using EternalWars.Core.Domain.Towns;
using Godot;

namespace EternalWars.Godot.Shared.Towns;

/// <summary>
/// Four mountain ranges around the town's orbit pivot, covering both returns at +/-25 degrees.
/// At 1440p allow 245k triangles total for the 2560 x ~500 px backdrop. Forests trade
/// six rows per slope for up to 10,200 distant crowns. One opaque surface without shadows.
/// </summary>
internal static class TownRidges
{
    private const int Columns = 850, Layers = 4;
    private const int TreesPerColumn = 4;

    private readonly record struct Range(string Stone, string Cover, string Haze, float Relief,
        float Terraces, float Trees, int Seed);

    private static Range Palette(string town) => town switch
    {
        TownIds.Haven => new("555b61", "293e30", "aec5df", 1f, 0f, .9f, 13),
        TownIds.Sylvan => new("494f43", "244127", "b3ceab", .91f, .08f, 1f, 31),
        TownIds.Academy => new("748298", "93a8c1", "b3c2d5", 1.0f, .04f, 0f, 47),
        TownIds.Necropolis => new("302f39", "44434f", "888797", .96f, .21f, 0f, 59),
        TownIds.Inferno => new("32272a", "241c21", "a46e62", .95f, .68f, 0f, 67),
        TownIds.Dungeon => new("201e2e", "39324d", "625383", .93f, .19f, 0f, 73),
        TownIds.Stronghold => new("793c23", "ac6535", "d7a375", .94f, .95f, 0f, 83),
        TownIds.SwampBestiary => new("343e39", "213c2c", "526d60", .56f, .05f, .99f, 97),
        _ => new("565860", "424b40", "aab9cf", 1f, 0f, .35f, 7)
    };

    // Radius from the centre of orbit, rise of the passes in metres, range offset.
    // Successive watersheds alternate direction rather than tracing the front silhouette.
    private readonly record struct Belt(float Foot, float Crest, float Pass, float Shift);
    private static readonly Belt[] Belts =
    [
        new(361, 480, 17, -.08f), new(485, 637, 39, .09f),
        new(647, 817, 61, -.13f), new(831, 1024, 87, .04f),
    ];

    public static void Dress(Node3D layout, string town)
    {
        var range = Palette(town);
        int rows = range.Trees > 0 ? 26 : 32;
        int terrain = Layers * (Columns + 1) * (rows + 1);
        int crowns = range.Trees > 0 ? (Layers - 1) * Columns * TreesPerColumn : 0;
        var vertices = new List<Vector3>(terrain + crowns * 8);
        var uvs = new List<Vector2>(vertices.Capacity);
        var indices = new List<int>(6 * Layers * Columns * rows + crowns * 18);
        for (int layer = 0; layer < Layers; layer++)
        {
            int start = vertices.Count;
            var belt = Belts[layer];
            for (int i = 0; i <= Columns; i++)
            {
                float angle = (i / (float)Columns - .5f) * 3.14f;
                var ray = new Vector3(Mathf.Sin(angle), 0, -Mathf.Cos(angle));
                float u = angle * 5.3f + range.Seed + 29f * layer;
                float height = Skyline(town, angle, layer, belt, u) * range.Relief;
                bool alpine = town == TownIds.Academy || (town == TownIds.Haven && layer == 3);
                if (alpine)
                {
                    // Offset the peaks from one another and cut saddles between the snowfields.
                    float peak = 1 - Mathf.Abs(Noise(u * 3.2f, 7) + .36f * Noise(u * 8, 4));
                    height += 23 * (peak - .62f) + 5.5f * Noise(u * 21, 4) + 3 * Noise(u * 59, 2);
                }
                float radius = belt.Crest + 23 * Noise(u * 1.6f, 0) + 7 * Noise(u * 9, 0);
                float lean = Noise(u, 3) * .78f;
                for (int j = 0; j <= rows; j++)
                {
                    float t = j / (float)rows;
                    float r = Mathf.Lerp(belt.Foot, radius, t);
                    float y = Slope(height, u, lean, t, range.Terraces);
                    if (alpine)
                    {
                        // Shift the spine across the slope as we descend. Keep the crest and foot fixed.
                        float fan = Mathf.Sin(t * Mathf.Pi);
                        float rib = u * 9 + lean * 5 * t;
                        r += fan * (14 * Noise(rib, t * 5) + 5 * Noise(rib * 4, t * 11));
                        y += fan * (9 * Noise(rib * 1.4f, t * 4) + 4 * Noise(rib * 3, t * 12));
                    }
                    vertices.Add(new Vector3(3, y, -165) + ray * r);
                    uvs.Add(new Vector2(layer / (Layers - 1f), 0));
                    if (i == 0 || j == 0) continue;
                    int d = vertices.Count - 1, b = d - rows - 1;
                    Triangle(indices, b - 1, b, d);
                    Triangle(indices, b - 1, d, d - 1);
                }
            }

            if (range.Trees > 0 && layer < Layers - 1)
            {
                Canopy(range, town == TownIds.Haven, layer, rows, start, vertices, uvs, indices);
            }
        }

        using var mesh = new ArrayMesh();
        using var arrays = new global::Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = vertices.ToArray();
        arrays[(int)Mesh.ArrayType.Normal] = Normals(vertices, indices);
        arrays[(int)Mesh.ArrayType.TexUV] = uvs.ToArray();
        arrays[(int)Mesh.ArrayType.Index] = indices.ToArray();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        using var mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://shared/shaders/town_ridge.gdshader") };
        mat.SetShaderParameter("stone", new Color(range.Stone));
        mat.SetShaderParameter("cover", new Color(range.Cover));
        mat.SetShaderParameter("haze", new Color(range.Haze));
        // The distant ranges are outside the shadow maps. Light their folds from
        // the same direction as the rooftops, including the eastern swamp clearing.
        if (layout.GetNodeOrNull<DirectionalLight3D>("Sun") is { } sun)
        {
            mat.SetShaderParameter("sun_direction", sun.Basis.Z.Normalized());
            mat.SetShaderParameter("sun_tint", sun.LightColor);
        }
        mat.SetShaderParameter("volcanic", town == TownIds.Inferno);
        mat.SetShaderParameter("cavern", town == TownIds.Dungeon);
        mat.SetShaderParameter("terracing", range.Terraces);
        mat.SetShaderParameter("snowline", town == TownIds.Haven ? 114f : town == TownIds.Academy ? 44f : 400f);
        mat.SetShaderParameter("cliff", GD.Load<Texture2D>("res://shared/textures/terrain/cliff.png"));
        layout.AddChild(new MeshInstance3D
        {
            Name = "DistantRidges", Mesh = mesh, MaterialOverride = mat,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        });
    }

    // The asymmetric passes and headlands are composed from the hero view. Smaller
    // faults cut across them at independent scales. No gameplay building sits on this mesh.
    private static float Skyline(string town, float angle, int layer, Belt belt, float u)
    {
        float a = angle + belt.Shift + .023f * Noise(u * 3, 5);
        float hills = Noise(u, 1) * 11 + Noise(u * 2.8f, 4) * 6;
        float faults = (1 - Mathf.Abs(Noise(u * 6, 2))) * 6 + Noise(u * 15, 3) * 2.7f + Noise(u * 37, 1);
        float outcrop = Noise(u * 1.65f, 3) + .36f * Noise(u * 4, 8);
        float rise = town switch
        {
            // A low inlet beneath the western waterfall. The spruce-covered spur rises east.
            TownIds.Haven => 46 * Hill(a, .79f, .43f) + 32 * Hill(a, -.81f, .41f)
                + (layer == 3 ? Hill(a, -.27f, .32f) * (22 + 39 * (1 - Mathf.Abs(outcrop)) + faults) : 0),
            TownIds.Sylvan => 33 * Hill(a, -.55f, .41f) + 42 * Hill(a, .87f, .56f) + 9 * outcrop,
            TownIds.Academy => 28 * Hill(a, -.73f, .45f) + 19 * Hill(a, .46f, .42f)
                + 26 * (1 - Mathf.Abs(outcrop)) + faults * .42f - 24 * Hill(a, .12f, .26f),
            TownIds.Necropolis => 22 * Hill(a, -.65f, .4f) + 31 * Hill(a, .64f, .26f)
                + 22 * Mathf.SmoothStep(.22f, .84f, outcrop),
            TownIds.Inferno => 35 * Hill(a, .82f, .51f) + 40 * Mathf.SmoothStep(.39f, .72f, -a)
                + (layer == 3 ? 32 * Hill(angle, -.4f, .23f) - 19 * Hill(angle, -.4f, .1f) : 0),
            TownIds.Dungeon => 29 * Hill(a, -.83f, .43f) + 33 * Hill(a, .54f, .29f)
                + 46 * Mathf.Pow(Mathf.Max(0, 1 - Mathf.Abs(outcrop * 2)), 3),
            TownIds.Stronghold => 39 * Mathf.SmoothStep(.02f, .26f, outcrop)
                + 14 * Mathf.SmoothStep(.48f, .58f, Mathf.Abs(a)) - .58f * (faults + hills),
            TownIds.SwampBestiary => 23 * Hill(a, .57f, .35f) + 24 * Mathf.SmoothStep(.3f, .76f, outcrop),
            _ => 0
        };

        return Mathf.Max(7f, belt.Pass + rise + hills + faults);
    }

    private static float Hill(float a, float centre, float width) =>
        1 - Mathf.SmoothStep(0, width, Mathf.Abs(a - centre));

    private static float Slope(float height, float u, float lean, float t, float terraces)
    {
        // Follow a main gully downslope, then break it into narrower tributaries. The
        // small channels affect the flanks more than the skyline or the foot of the cliff.
        float fold = u + (1 - t) * lean + .087f * Noise(u * 2.1f, 2 * t);
        float gullies = Mathf.Abs(Noise(fold * 4, t * 1.6f)) * 14
            + Mathf.Abs(Noise(fold * 11, t * 3)) * 7 + Noise(fold * 24, t * 7) * 2.6f;
        float y = Mathf.Lerp(-13, height, t) + t * (1 - t) * 4 *
            (Noise(u * 1.7f, t * 2) * 13 + gullies - 8);
        if (terraces == 0) return y;
        float shelf = y / 22;
        float fraction = shelf - Mathf.Floor(shelf);
        return y + terraces * 22 * (Mathf.SmoothStep(.36f, .64f, fraction) - fraction);
    }

    // Area-weighted slope for the broad light on each shoulder. The shader blends
    // this with the face normal so outcrops still catch the light independently.
    private static Vector3[] Normals(List<Vector3> vertices, List<int> indices)
    {
        var normals = new Vector3[vertices.Count];
        for (int i = 0; i < indices.Count; i += 3)
        {
            int a = indices[i], b = indices[i + 1], c = indices[i + 2];
            var face = (vertices[c] - vertices[a]).Cross(vertices[b] - vertices[a]);
            normals[a] += face;
            normals[b] += face;
            normals[c] += face;
        }

        for (int i = 0; i < normals.Length; i++)
        {
            normals[i] = normals[i].Normalized();
        }

        return normals;
    }

    private static void Canopy(Range range, bool spruce, int layer, int rows, int start,
        List<Vector3> vertices, List<Vector2> uvs, List<int> indices)
    {
        for (int i = 0; i < Columns; i++)
        {
            float stand = Noise(i * .056f, layer + range.Seed);
            for (int k = 0; k < TreesPerColumn; k++)
            {
                if (Hash(i + range.Seed, k + layer * 6) > range.Trees + stand * .44f) continue;
                // Stagger the roots on the mesh, keeping groups on the crest and in clearings.
                int row = k == 0 ? rows : 3 + (int)((rows - 3) * Hash(i, k));
                int p = start + i * (rows + 1) + row;
                float n = Hash(i + k, layer + 23);
                var root = vertices[p].Lerp(vertices[p + rows + 1], n * .82f);
                if (root.Y < 1f || spruce && root.Y > 92f) continue;
                float h = (5 + 6 * n + 2 * stand) * (1f - .19f * layer);
                float w = h * (spruce ? .23f : .45f);
                int a = vertices.Count;
                for (int tier = 0; tier < 2; tier++)
                {
                    vertices.Add(root + Vector3.Up * h * (tier == 0 ? .71f : 1f));
                    float radius = tier == 0 ? w : w * .72f;
                    for (int j = 0; j < 3; j++)
                    {
                        float theta = j * Mathf.Tau / 3 + n * 4 + tier;
                        vertices.Add(root + new Vector3(Mathf.Sin(theta) * radius,
                            tier == 0 ? -1.5f : .32f * h, Mathf.Cos(theta) * radius));
                    }
                    for (int j = 0; j < 4; j++) uvs.Add(new Vector2(layer / (Layers - 1f), .7f + .3f * n));
                    Triangle(indices, a, a + 1, a + 2);
                    Triangle(indices, a, a + 2, a + 3);
                    Triangle(indices, a, a + 3, a + 1);
                    a += 4;
                }
            }
        }
    }

    private static void Triangle(List<int> indices, int a, int b, int c)
    {
        indices.Add(a);
        indices.Add(b);
        indices.Add(c);
    }

    private static float Noise(float x, float y)
    {
        int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(y);
        float s = Mathf.SmoothStep(0, 1, x - i), t = Mathf.SmoothStep(0, 1, y - j);
        return Mathf.Lerp(Mathf.Lerp(Hash(i, j), Hash(i + 1, j), s),
            Mathf.Lerp(Hash(i, j + 1), Hash(i + 1, j + 1), s), t) * 2 - 1;
    }

    private static float Hash(int x, int y)
    {
        uint h = unchecked((uint)(x * 374761393 + y * 668265263));
        h = unchecked((h ^ (h >> 13)) * 1274126177u);
        return ((h ^ (h >> 16)) & 65535) / 65536f;
    }
}
