using EternalWars.Core.Domain.Towns;
using Godot;

namespace EternalWars.Godot.Shared.Towns;

/// <summary>Two continuous mountain slopes behind the playable site. The half-rings follow
/// the orbit pivot so even at +/-25 degrees the view stays inside the returns. At 1440p,
/// allow 50k triangles across the 2560 x ~400 px skyline, including treetops.</summary>
internal static class TownRidges
{
    private const int Columns = 464, Rows = 18;

    private readonly record struct Range(string Stone, string Cover, string Haze, float Relief,
        float Terraces, float Trees, int Seed);

    private static Range Palette(string town) => town switch
    {
        TownIds.Haven => new("516168", "203f39", "b3c9de", 1f, 0f, .9f, 13),
        TownIds.Sylvan => new("525d47", "2e502f", "b4d7b2", .85f, .1f, 1f, 31),
        TownIds.Academy => new("505e72", "9eb2c7", "a1b9d1", .93f, .12f, 0f, 47),
        TownIds.Necropolis => new("393540", "484550", "868492", .94f, .42f, 0f, 59),
        TownIds.Inferno => new("382a2a", "292021", "986559", 1.06f, .55f, 0f, 67),
        TownIds.Dungeon => new("2a263c", "493e5b", "605382", 1.12f, .25f, 0f, 73),
        TownIds.Stronghold => new("854523", "ac6535", "cf966a", .94f, .93f, 0f, 83),
        TownIds.SwampBestiary => new("484e40", "213c2c", "9fb7a5", .68f, .05f, .87f, 97),
        _ => new("565860", "424b40", "aab9cf", 1f, 0f, .35f, 7)
    };

    public static void Dress(Node3D layout, string town)
    {
        var range = Palette(town);
        const int terrain = 2 * (Columns + 1) * (Rows + 1);
        int crowns = range.Trees > 0 ? 2 * Columns * 5 : 0;
        var vertices = new List<Vector3>(terrain + crowns * 4);
        var uvs = new List<Vector2>(vertices.Capacity);
        var indices = new List<int>(12 * Columns * Rows + crowns * 9);
        for (int layer = 0; layer < 2; layer++)
        {
            int start = vertices.Count;
            for (int i = 0; i <= Columns; i++)
            {
                float angle = (i / (float)Columns - .5f) * 3.4f;
                var ray = new Vector3(Mathf.Sin(angle), 0, -Mathf.Cos(angle));
                float u = angle * 4.3f + range.Seed + 29f * layer;
                float shoulder = Mathf.SmoothStep(.15f, .75f, Mathf.Abs(angle));
                float crest = Noise(u, 0);
                float height = (layer == 0 ? 39 + shoulder * 19 : 73 + shoulder * 24)
                    + (crest * 18 + Noise(u * 3, 0) * 7 + Noise(u * 12, 0) * 2.8f) * (1 + layer * .64f);
                height *= range.Relief;
                for (int j = 0; j <= Rows; j++)
                {
                    float t = j / (float)Rows;
                    float r = (layer == 0 ? 356 + t * 153 : 555 + t * 283)
                        + t * (Noise(u * 1.6f, t) * 36 + Noise(u * 7, t * 4) * 11);
                    float y = height * t + Mathf.Sin(t * Mathf.Pi) *
                        (Noise(u * 2.5f, t * 3) * 13 + Noise(u * 7, t * 6) * 6 + Noise(u * 17, t * 9) * 3);
                    float step = y / 16f;
                    y += range.Terraces * 16 * (Mathf.Floor(step) + Mathf.SmoothStep(.32f, .68f, step - Mathf.Floor(step)) - step);
                    vertices.Add(new Vector3(3, y - 11 * (1 - t), -165) + ray * r);
                    uvs.Add(new Vector2(layer, 0));
                    if (i == 0 || j == 0) continue;
                    int d = vertices.Count - 1, b = d - Rows - 1;
                    indices.AddRange([b - 1, b, d, b - 1, d, d - 1]);
                }
            }

            if (range.Trees > 0)
            {
                Canopy(range, town == TownIds.Haven, layer, start, vertices, uvs, indices);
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
        mat.SetShaderParameter("volcanic", town == TownIds.Inferno);
        mat.SetShaderParameter("snowline", town == TownIds.Haven ? 109f : town == TownIds.Academy ? 65f : 400f);
        mat.SetShaderParameter("cliff", GD.Load<Texture2D>("res://shared/textures/terrain/cliff.png"));
        layout.AddChild(new MeshInstance3D
        {
            Name = "DistantRidges", Mesh = mesh, MaterialOverride = mat,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        });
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

    private static void Canopy(Range range, bool spruce, int layer, int start,
        List<Vector3> vertices, List<Vector2> uvs, List<int> indices)
    {
        // Root small groups directly on sampled vertices so no crowns float above the ridge.
        for (int i = 0; i < Columns; i++)
        for (int k = 0; k < 5; k++)
        {
            float n = Hash(i + range.Seed, k + layer * 6);
            if (n > range.Trees) continue;
            int row = k == 0 ? Rows : 3 + (int)((Rows - 3) * Hash(i, k));
            var root = vertices[start + i * (Rows + 1) + row];
            float h = (3 + 6 * n) * (1f - .28f * layer);
            float w = h * (spruce ? .19f : .36f);
            int a = vertices.Count;
            vertices.Add(root + Vector3.Up * h);
            for (int j = 0; j < 3; j++)
            {
                float theta = j * Mathf.Tau / 3 + n;
                vertices.Add(root + new Vector3(Mathf.Sin(theta) * w, -2, Mathf.Cos(theta) * w));
            }
            for (int j = 0; j < 4; j++) uvs.Add(new Vector2(layer, 1));
            indices.AddRange([a, a + 1, a + 2, a, a + 2, a + 3, a, a + 3, a + 1]);
        }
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
