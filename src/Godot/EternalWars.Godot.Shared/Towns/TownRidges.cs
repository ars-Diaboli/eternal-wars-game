using EternalWars.Core.Domain.Towns;
using Godot;

namespace EternalWars.Godot.Shared.Towns;

/// <summary>
/// Four mountain ranges around the town's orbit pivot, covering both returns at +/-25 degrees.
/// At 1440p allow 245k triangles total for the 2560 x ~500 px backdrop. Forests trade
/// six rows per slope for up to 10,200 distant crowns. Dungeon spends eight on its ceiling.
/// The unshadowed patches share one material.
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
        TownIds.Sylvan => new("494f43", "244127", "78b4c8", .91f, .08f, 1f, 31),
        TownIds.Academy => new("748298", "93a8c1", "b3c2d5", 1.0f, .04f, 0f, 47),
        TownIds.Necropolis => new("302f39", "44434f", "888797", .96f, .21f, 0f, 59),
        TownIds.Inferno => new("30222a", "221822", "983b39", .95f, .29f, 0f, 67),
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

    private readonly record struct Patch(Vector3[] Positions, Vector3[] Normals, Vector2[] UVs, int[] Indices);

    // Only managed geometry runs on workers. Invoke the returned action on the
    // scene thread once the layout and its sun are ready.
    public static Task<Action<Node3D>> Prepare(string town) => Task.Run<Action<Node3D>>(() =>
    {
        var range = Palette(town);
        var patches = Build(town, range);
        return layout => Attach(layout, town, range, patches);
    });

    private static Patch[] Build(string town, Range range)
    {
        int rows = town == TownIds.Dungeon ? 24 : range.Trees > 0 ? 26 : 32;
        int beltSize = (Columns + 1) * (rows + 1);
        int terrain = Layers * beltSize;
        int crowns = range.Trees > 0 ? (Layers - 1) * Columns * TreesPerColumn : 0;

        // The four noise fields are independent. Write disjoint slices, then
        // interleave their canopies in belt order so normal sums and patch
        // indices never depend on which worker finished first.
        var slopes = new Vector3[terrain];
        Parallel.For(0, Layers, layer =>
        {
            int cursor = layer * beltSize;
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
                    float spine = u + .08f * Noise(u * 4, 8);
                    float peak = 1 - Mathf.Abs(Noise(spine * 2.8f, 7) + .33f * Noise(spine * 8, 4));
                    height += 14 * (peak - .61f) + 8 * Noise(spine * 5, 4) + 3 * Noise(u * 27, 2);
                    height += (layer + 1) * (8 * Noise(spine * .8f, 5) + 4 * Noise(spine * 1.8f, 6));
                    height = Mathf.Max(height, 7f);
                }
                float radius = belt.Crest + 23 * Noise(u * 1.6f, 0) + 7 * Noise(u * 9, 0);
                float lean = Noise(u, 3) * .78f;
                float bedding = 12 * Noise(u * .8f, 11) + 4 * Noise(u * 4, 12);
                for (int j = 0; j <= rows; j++)
                {
                    float t = j / (float)rows;
                    float r = Mathf.Lerp(belt.Foot, radius, t);
                    float y = Slope(height, u, lean, t, range.Terraces, bedding);
                    if (alpine)
                    {
                        // Shift the spine across the slope as we descend. Keep the crest and foot fixed.
                        float fan = Mathf.Sqrt(Mathf.Max(0, 4 * t * (1 - t)));
                        float rib = u * 5 + lean * 3 * t + .52f * Noise(u * 4, t * 3);
                        r += fan * (11 * Noise(rib, t * 4) + 4 * Noise(rib * 3, t * 9));
                        y += fan * (14 * Noise(rib * 1.4f, t * 4) + 6 * Noise(rib * 3, t * 13));
                    }
                    slopes[cursor++] = new Vector3(3, y, -165) + ray * r;
                }
            }
        });

        // Account for the vault before we append it. The original arrays
        // would otherwise double in size for the first ceiling vertex.
        int vault = town == TownIds.Dungeon ? Columns : 0;
        var vertices = new List<Vector3>(terrain + crowns * 6 + vault * 26);
        var uvs = new List<Vector2>(vertices.Capacity);
        var indices = new List<int>(6 * Layers * Columns * rows + crowns * 12 + vault * 126);
        var reduced = new List<int>(indices.Capacity * 2 / 3);
        for (int layer = 0; layer < Layers; layer++)
        {
            int start = vertices.Count;
            vertices.AddRange(slopes.AsSpan(layer * beltSize, beltSize));
            var uv = new Vector2(layer / (Layers - 1f), 0);
            for (int i = 0; i < beltSize; i++) uvs.Add(uv);
            for (int i = 1; i <= Columns; i++)
            for (int j = 1; j <= rows; j++)
            {
                int d = start + i * (rows + 1) + j, b = d - rows - 1;
                Triangle(indices, b - 1, b, d);
                Triangle(indices, b - 1, d, d - 1);
            }

            int canopyStart = indices.Count;
            var keep = new bool[beltSize];
            if (range.Trees > 0 && layer < Layers - 1)
            {
                Canopy(range, town == TownIds.Haven, layer, rows, start, vertices, uvs, indices, keep);
            }
            ReduceSlopes(vertices, start, rows, keep, reduced);
            for (int i = canopyStart; i < indices.Count; i++) reduced.Add(indices[i]);
        }

        if (town == TownIds.Dungeon)
        {
            int begin = indices.Count;
            Vault(vertices, uvs, indices);
            for (int i = begin; i < indices.Count; i++) reduced.Add(indices[i]);
        }

        // Retained vertices still receive light from the full-resolution slopes.
        return Patches(vertices, Normals(vertices, indices), uvs, reduced);
    }

    private static void Attach(Node3D layout, string town, Range range, Patch[] patches)
    {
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

        var root = new Node3D { Name = "DistantRidges" };
        layout.AddChild(root);
        foreach (var patch in patches)
        {
            using var mesh = new ArrayMesh();
            using var arrays = new global::Godot.Collections.Array();
            arrays.Resize((int)Mesh.ArrayType.Max);
            arrays[(int)Mesh.ArrayType.Vertex] = patch.Positions;
            arrays[(int)Mesh.ArrayType.Normal] = patch.Normals;
            arrays[(int)Mesh.ArrayType.TexUV] = patch.UVs;
            arrays[(int)Mesh.ArrayType.Index] = patch.Indices;
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
            root.AddChild(new MeshInstance3D
            {
                Mesh = mesh, MaterialOverride = mat,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
            });
        }
    }

    // Thin only the radial samples. Keep every angular sample, the foot, the
    // last four summit bands, and any earlier high points or sharp folds.
    private static void ReduceSlopes(List<Vector3> vertices, int start, int rows, bool[] keep, List<int> reduced)
    {
        int stride = rows + 1;
        for (int i = 0; i <= Columns; i++)
        {
            int column = i * stride;
            int first = start + column;
            float crest = vertices[first + rows].Y;
            for (int j = 1; j <= rows; j++)
            {
                if (j == 1 || j >= rows - 4 || vertices[first + j].Y >= crest - 4)
                    keep[column + j] = true;
            }

            // Tighten the sampling on the upper shoulder. Test the full 3D
            // chord so that a lateral fold in a snowfield also forces a split.
            for (int j = 1; j < rows - 4;)
            {
                bool lower = j < rows * .6f;
                float tolerance = lower ? 1.5f : .85f;
                int next = j + (lower ? 4 : 2);
                for (int k = j + 1; k < next; k++)
                    if (keep[column + k]) next = k;
                while (!FitsSlope(vertices, first + j, first + next, tolerance)) next--;
                keep[column + next] = true;
                j = next;
            }
        }

        // Both neighbouring strips use the same samples on a shared edge.
        // Advancing the nearer interval midpoint keeps tree-root edges intact
        // and recovers the original diagonal wherever the two steps match.
        for (int i = 0; i < Columns; i++)
        {
            int left = i * stride, right = left + stride;
            int a = 0, b = 0;
            while (a < rows || b < rows)
            {
                int na = a + 1, nb = b + 1;
                while (na < rows && !keep[left + na]) na++;
                while (nb < rows && !keep[right + nb]) nb++;
                if (b + nb <= a + na)
                {
                    Triangle(reduced, start + left + a, start + right + nb, start + right + b);
                    b = nb;
                }
                else
                {
                    Triangle(reduced, start + left + a, start + left + na, start + right + b);
                    a = na;
                }
            }
        }
    }

    private static bool FitsSlope(List<Vector3> vertices, int start, int end, float tolerance)
    {
        for (int i = start + 1; i < end; i++)
        {
            var chord = vertices[start].Lerp(vertices[end], (i - start) / (float)(end - start));
            if (chord.DistanceSquaredTo(vertices[i]) > tolerance * tolerance) return false;
        }
        return true;
    }

    // The full semicircle's bounds always intersect the frustum. Split it into 100 m depth bands,
    // with side patches starting just outside the default 16:9 view (roughly .48 m
    // of half-width per metre from the camera at Z=171). The inner cuts also help
    // when turning or zooming. These are batch boundaries only; the engine culls
    // the real bounds of every patch for the current camera and aspect ratio.
    private static Patch[] Patches(List<Vector3> vertices,
        Vector3[] normals, List<Vector2> uvs, List<int> indices)
    {
        var patches = new Dictionary<(int Band, int Column), List<int>>();
        for (int i = 0; i < indices.Count; i += 3)
        {
            int a = indices[i], b = indices[i + 1], c = indices[i + 2];
            var p = vertices[a];
            var q = vertices[b];
            var r = vertices[c];
            int band = (int)(-Mathf.Min(p.Z, Mathf.Min(q.Z, r.Z)) / 100);
            float edge = 88 + 48 * (band + 1);
            float left = Mathf.Min(p.X, Mathf.Min(q.X, r.X)) - 3;
            float right = Mathf.Max(p.X, Mathf.Max(q.X, r.X)) - 3;
            int column = left > edge ? 2 : right < -edge ? -2
                : left > edge * .5f ? 1 : right < -edge * .5f ? -1 : 0;
            if (!patches.TryGetValue((band, column), out var patch))
            {
                patches[(band, column)] = patch = [];
            }
            Triangle(patch, a, b, c);
        }

        // Remap each patch to local indices. A shared vertex gets its exact original
        // position and normal on both sides, including contributions across the cut.
        var result = new Patch[patches.Count];
        int index = 0;
        var local = new int[vertices.Count];
        var positions = new List<Vector3>();
        var directions = new List<Vector3>();
        var coords = new List<Vector2>();
        foreach (var patch in patches.Values)
        {
            positions.Clear();
            directions.Clear();
            coords.Clear();
            var elements = new int[patch.Count];
            for (int i = 0; i < patch.Count; i++)
            {
                int v = patch[i];
                if (local[v] == 0)
                {
                    positions.Add(vertices[v]);
                    directions.Add(normals[v]);
                    coords.Add(uvs[v]);
                    local[v] = positions.Count;
                }
                elements[i] = local[v] - 1;
            }
            foreach (int v in patch) local[v] = 0;

            result[index++] = new Patch(positions.ToArray(), directions.ToArray(), coords.ToArray(), elements);
        }
        return result;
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
            TownIds.Inferno => 38 * Hill(a, .82f, .51f) + 36 * Mathf.SmoothStep(.39f, .72f, -a)
                + 15 * outcrop + 1.3f * faults + 19 * Hill(a, .36f, .21f)
                + (layer == 3 ? 71 * Hill(angle, -.4f, .23f) - 24 * Hill(angle, -.4f, .07f) : 0),
            TownIds.Dungeon => 29 * Hill(a, -.83f, .43f) + 33 * Hill(a, .54f, .29f)
                + 24 * Mathf.Pow(Mathf.Max(0, 1 - Mathf.Abs(outcrop * 2)), 3),
            TownIds.Stronghold => 39 * Mathf.SmoothStep(.02f, .26f, outcrop)
                + 14 * Mathf.SmoothStep(.48f, .58f, Mathf.Abs(a)) - .58f * (faults + hills),
            TownIds.SwampBestiary => 23 * Hill(a, .57f, .35f) + 24 * Mathf.SmoothStep(.3f, .76f, outcrop),
            _ => 0
        };

        return Mathf.Max(7f, belt.Pass + rise + hills + faults);
    }

    private static float Hill(float a, float centre, float width) =>
        1 - Mathf.SmoothStep(0, width, Mathf.Abs(a - centre));

    private static float Slope(float height, float u, float lean, float t, float terraces, float bedding)
    {
        // Follow a main gully downslope, then break it into narrower tributaries. The
        // small channels affect the flanks more than the skyline or the foot of the cliff.
        float fold = u + (1 - t) * lean + .087f * Noise(u * 2.1f, 2 * t);
        float gullies = Mathf.Abs(Noise(fold * 4, t * 1.6f)) * 14
            + Mathf.Abs(Noise(fold * 11, t * 3)) * 7 + Noise(fold * 24, t * 7) * 2.6f;
        float y = Mathf.Lerp(-13, height, t) + t * (1 - t) * 4 *
            (Noise(u * 1.7f, t * 2) * 13 + gullies - 8);
        if (terraces == 0) return y;
        float shelf = (y + bedding) / 22;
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

    // At 1440p the cave spans the upper ~360 px, behind the furthest plots.
    // 20,400 faces enclose the rear arc. At most 15,300 form pendants rooted
    // at its folds. Even before reduction this replaces 54,400 slope faces.
    private static void Vault(List<Vector3> vertices, List<Vector2> uvs, List<int> indices)
    {
        const int rows = 12;
        int start = vertices.Count;
        for (int i = 0; i <= Columns; i++)
        {
            float angle = (i / (float)Columns - .5f) * 3.14f;
            var ray = new Vector3(Mathf.Sin(angle), 0, -Mathf.Cos(angle));
            for (int j = 0; j <= rows; j++)
            {
                float r = 416 + 55 * Mathf.Min(j, 10) + 18 * Noise(i * .05f, j);
                float baseY = j switch { 0 => 227, 11 => 144, 12 => 0, _ => 161 + 8 * j };
                float y = baseY + 13 * Noise(i * .023f, j * .41f) + 6 * Noise(i * .13f, j);
                int a = vertices.Count;
                vertices.Add(new Vector3(3, y, -165) + ray * r);
                uvs.Add(new Vector2((r - 416) / 550, -1));
                if (i == 0 || j == 0) continue;
                int b = a - rows - 1;
                Triangle(indices, b - 1, a, b);
                Triangle(indices, b - 1, a - 1, a);
            }
        }

        // A broken curtain of fluted tips. Group them along seams in the ceiling
        // and leave a pool of breathing room above the central crystal.
        for (int i = 1; i < Columns; i++)
        {
            int row = 2 + (int)(Hash(i, 1) * 6);
            float seam = Noise(i * .035f, 3);
            if (Hash(i, 2) > .28f + .43f * seam) continue;
            int anchor = start + i * (rows + 1) + row;
            var p = vertices[anchor];
            float size = (17 + 48 * Hash(i, 3) + 24 * seam) * (1 - .5f * Hill(p.X, -56, 61));
            float width = size * (.11f + .19f * Hash(i, 4));
            int tip = vertices.Count;
            vertices.Add(p + new Vector3(4 * Noise(i, 5), -size, 3 * Noise(i, 6)));
            uvs.Add(uvs[anchor]);
            for (int k = 0; k < 6; k++)
            {
                float angle = k * Mathf.Tau / 6 + i;
                var radial = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
                float r = width * (.63f + .67f * Hash(i, k + 7));
                vertices.Add(p + radial * r * .42f - Vector3.Up * size * (.27f + .19f * Hash(i, k + 17)));
                vertices.Add(p + radial * r + Vector3.Up * 16);
                uvs.Add(uvs[anchor]);
                uvs.Add(uvs[anchor]);
                int a = tip + 1 + k * 2, b = tip + 1 + (k + 1) % 6 * 2;
                Triangle(indices, tip, a, b);
                Triangle(indices, a, b + 1, b);
                Triangle(indices, a, a + 1, b + 1);
            }
        }
    }

    private static void Canopy(Range range, bool spruce, int layer, int rows, int start,
        List<Vector3> vertices, List<Vector2> uvs, List<int> indices, bool[] keep)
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
                keep[p - start] = keep[p - start + rows + 1] = true;
                float h = (5 + 6 * n + 2 * stand) * (1f - .19f * layer);
                // Fold a crown along its trunk to catch the light from either
                // side. This saves two faces per tree and keeps the silhouette
                // broad at both limits of the orbit. UV fractions locate leaves.
                float w = h * (spruce ? .29f : .53f) * (.8f + .46f * Hash(i, 13 + k));
                var inward = new Vector3(3 - root.X, 0, -165 - root.Z).Normalized();
                var across = Vector3.Up.Cross(inward);
                int a = vertices.Count;
                for (int j = -1; j <= 1; j++)
                {
                    var side = root + across * (j * w) - inward * (Mathf.Abs(j) * w * .55f);
                    vertices.Add(side - Vector3.Up * 1.5f);
                    vertices.Add(side + Vector3.Up * h + across * ((n - .5f) * w * .37f));
                    float u = layer + .5f + .45f * j;
                    uvs.Add(new Vector2(u, 2));
                    uvs.Add(new Vector2(u, 3));
                    if (j == 1) continue;
                    Triangle(indices, a, a + 1, a + 2);
                    Triangle(indices, a + 1, a + 3, a + 2);
                    a += 2;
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
