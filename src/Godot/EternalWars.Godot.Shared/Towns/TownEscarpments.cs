using EternalWars.Core.Domain.Towns;
using Godot;

namespace EternalWars.Godot.Shared.Towns;

/// <summary>
/// Rock spurs at the sides of the basin. At 1440p frame roughly 340 x 1200 px on either
/// flank. Allow 320k triangles including talus, plus up to
/// 11,600 triangles for the silhouettes at the centre of each outcrop.
/// </summary>
internal sealed class TownEscarpments(string town, TownLanes lanes)
{
    private readonly List<Vector3> _points = new(160000);
    private readonly List<Color> _colours = new(160000);
    private readonly List<int> _indices = new(840000);
    private readonly TownWoodland.Shadows _shadows = new(580);

    private readonly record struct Stone(Color Base, Color Cap, float Bedding, float Taper, float Lean, float Aspect);
    private readonly Stone _stone = town switch
    {
        TownIds.Stronghold => new(new("724632"), new("dca472"), 1, .17f, .14f, .83f),
        TownIds.Necropolis => new(new("2b292e"), new("766f70"), .83f, .49f, .84f, .45f),
        TownIds.Dungeon => new(new("242231"), new("625b77"), .24f, .8f, .37f, .68f),
        _ => new(new("231f23"), new("53443f"), .05f, .35f, .44f, .87f),
    };

    internal static Action<Node3D> Prepare(string town, TownLanes lanes)
    {
        if (town is not (TownIds.Stronghold or TownIds.Necropolis or TownIds.Dungeon or TownIds.Inferno))
            return static _ => { };
        var cliffs = new TownEscarpments(town, lanes);
        cliffs.Headlands();
        cliffs.Foothills();
        var shadows = cliffs._shadows;
        var stone = cliffs._stone;
        var points = cliffs._points.ToArray();
        var colours = cliffs._colours.ToArray();
        var indices = cliffs._indices.ToArray();
        var normals = Normals(points, indices);
        return layout => Attach(layout, shadows, stone, points, normals, colours, indices);
    }

    private void Headlands()
    {
        // The tall stacks are beyond the rear arc. Leave the pass behind the keep
        // clear and let the breaks in the skyline expose the further ranges.
        switch (town)
        {
            case TownIds.Stronghold:
                Spur(-304, -522, 43, 109, 171);
                Spur(-231, -543, 27, 73, 113);
                Spur(307, -516, 54, 80, 182);
                Spur(235, -512, 16, 51, 101);
                break;
            case TownIds.Necropolis:
                Spur(-310, -514, 39, 93, 161);
                Spur(-229, -532, 21, 54, 117);
                Spur(297, -503, 41, 118, 183);
                Spur(191, -546, 18, 59, 105);
                break;
            case TownIds.Inferno:
                Spur(-319, -536, 35, 122, 172);
                Spur(-257, -519, 28, 83, 106);
                Spur(312, -513, 44, 104, 189);
                Spur(252, -508, 23, 68, 122);
                break;
            case TownIds.Dungeon:
                Spur(-290, -504, 37, 137, 152);
                Spur(304, -532, 46, 118, 164);
                break;
        }

        // Shorter, offset formations carry the geology around the camera returns.
        Spur(-284, -381, 27, 54, 105);
        Spur(262, -334, 26, 47, 111);
        Spur(-196, -219, 16, 24, 81);
        Spur(176, -174, 13, 16, 76);
        Spur(-129, -76, 8, 8, 54);
        Spur(141, -94, 8, 10, 52);
    }

    private void Foothills()
    {
        // Small eroded exposures in the unused shoulders of the site. Reject
        // whole groups close to paths, doors, dry banks or future plots.
        int groups = 0;
        for (int i = 0; i < 180 && groups < 33; i++)
        {
            int side = i % 2 == 0 ? -1 : 1;
            float age = Sample(i, 61);
            float z = 25 - 432 * age;
            float x = 3 + side * (64 + age * 158) * (.59f + .41f * Sample(i, 41));
            float width = 2.2f + age * 5.3f;
            if (!lanes.Clear(new Vector2(x, z), width * 1.65f)) continue;
            Spur(x, z, width, width * (.55f + Sample(i, 4)), 32, small: true);
            groups++;
        }
    }

    private void Spur(float x, float z, float spread, float height, int pieces, bool small = false)
    {
        int seed = (int)(x * 41 + z * 31);
        float tilt = (Sample(seed, 51) - .5f) * 1.1f;
        bool mesa = town == TownIds.Stronghold;
        for (int i = 0; i < pieces; i++)
        {
            float angle = i * 2.39996f;
            float d = Mathf.Sqrt(i / (float)pieces);
            float px = x + d * spread * Mathf.Cos(angle);
            float pz = z + d * spread * Mathf.Sin(angle) * .81f;
            float radius = spread * (.048f + .29f * (1 - d)) * (.65f + .68f * Sample(seed, i));
            float level = mesa ? 1 - Mathf.SmoothStep(.38f, 1, d) : 1 - d;
            float scale = (.13f + .87f * level) * (.5f + .54f * Sample(seed + 11, i));
            if (mesa)
            {
                // Wind cuts a saddle into each mesa. Alternate broad benches
                // and short eroded teeth along the prevailing joint direction.
                float shelf = (px - x + tilt * (pz - z)) / spread;
                float notch = Mathf.SmoothStep(.06f, .43f, Mathf.Abs(shelf - tilt * .83f));
                scale = .07f + Mathf.Round(level * (2.9f + 2.1f * notch)) * .156f + .13f * Sample(seed, i);
            }
            float top = height * (i == 0 && !mesa ? 1 : scale);
            if (small)
            {
                var point = new Vector2(px, pz);
                if (!lanes.Clear(point, radius * 2 + 1)) continue;
                lanes.Shade(point, radius * 2.9f);
            }

            float baseY = lanes.Height(px, pz);
            var centre = new Vector3(px, baseY, pz);
            Column(centre, radius, top, seed + 347 * i, tilt, d);
        }
    }

    // Eight rings describe the buried foot, broken shoulder, recessed seam and
    // flared cap. Joints share a dip across the group but fracture independently.
    private void Column(Vector3 centre, float radius, float height, int seed, float dip, float distance)
    {
        bool quartz = town == TownIds.Dungeon && Sample(seed, 17) > .84f;
        float turn = dip + Sample(seed, 19) * .81f;
        float slant = (dip + Sample(seed, 12) - .5f) * _stone.Lean;
        var lean = new Vector3(slant, 0, dip * .23f) * radius;
        var hue = quartz ? new Color("9678b2") : _stone.Base.Lerp(_stone.Cap, Sample(seed, 45) * .47f);
        float seam = .32f + Sample(seed, 7) * .28f;
        float wear = Sample(seed, 58);
        float taper = quartz ? .96f : _stone.Taper;
        // The large inner stacks cast the group's silhouette. The broken skirt
        // under them keeps short-range shading even with sun shadows disabled.
        if (distance < .47f)
            _shadows.Rock(centre, centre + lean + Vector3.Up * height, radius, _stone.Aspect, .85f * taper);
        float exposure = Mathf.Lerp(.64f, 1, distance);
        ReadOnlySpan<float> levels = [0, .17f, seam - .04f, seam, seam + .04f, .8f, .91f, 1];
        ReadOnlySpan<float> profile = [1.32f, 1.05f, 1, .8f + .17f * wear, .98f, .89f, .84f + .2f * wear, .48f + .4f * wear];
        // Keep all eight rings and the cap. A few pixels of talus need fewer
        // facets around each ring than the large pillars. Fix the profile at
        // the 1440p hero shot so the columns never pop during a turn or zoom.
        float pixels = radius * 2687 / (171 - centre.Z);
        int sides = pixels switch { < 4 => 4, < 9 => 5, < 14 => 6, _ => 8 };
        int start = _points.Count;
        for (int i = 0; i < sides; i++)
        {
            float angle = turn + i * Mathf.Tau / sides;
            float dx = Mathf.Cos(angle), dz = Mathf.Sin(angle);
            var ray = new Vector3(dx, 0, dz * _stone.Aspect).Rotated(Vector3.Up, dip);
            float joint = .74f + Sample(seed, i + 37) * .36f;
            float bevel = (Sample(seed, i + 68) - .5f) * .132f;
            int first = _points.Count;
            for (int j = 0; j < levels.Length; j++)
            {
                float t = levels[j];
                float w = profile[j] * joint * (1 - taper * t) * (.93f + .14f * Sample(seed + i, j));
                var point = centre + lean * t + ray * (radius * w);
                float rise = t * (1 + bevel + dx * dip * .15f);
                point.Y += j == 0 ? -1.65f * radius : height * rise;
                float light = j switch { 0 => .49f, 3 => .61f, 7 => 1.18f, _ => 1 };
                light *= Mathf.Lerp(exposure, 1, t) * (.77f + .28f * joint);
                var colour = hue * light;
                colour.A = 1;
                _points.Add(point);
                _colours.Add(colour);
            }

            // The ring winds clockwise in the XZ plane.
            int next = start + (i + 1) % sides * levels.Length;
            for (int j = 0; j < levels.Length - 1; j++)
            {
                Face(first + j, next + j, first + j + 1);
                Face(first + j + 1, next + j, next + j + 1);
            }
            Face(first + levels.Length - 1, next + levels.Length - 1, start + levels.Length * sides);
        }

        _points.Add(centre + lean + Vector3.Up * height * (quartz ? 1.09f : 1.015f));
        _colours.Add(hue.Lerp(_stone.Cap, .41f));
    }

    private void Face(int a, int b, int c)
    {
        _indices.Add(a);
        _indices.Add(b);
        _indices.Add(c);
    }

    private static Vector3[] Normals(Vector3[] points, int[] indices)
    {
        var normals = new Vector3[points.Length];
        for (int i = 0; i < indices.Length; i += 3)
        {
            int a = indices[i], b = indices[i + 1], c = indices[i + 2];
            var normal = (points[c] - points[a]).Cross(points[b] - points[a]).Normalized();
            normals[a] += normal;
            normals[b] += normal;
            normals[c] += normal;
        }
        for (int i = 0; i < normals.Length; i++) normals[i] = normals[i].Normalized();
        return normals;
    }

    private static void Attach(Node3D layout, TownWoodland.Shadows shadows, Stone stone, Vector3[] points,
        Vector3[] normals, Color[] colours, int[] indices)
    {
        shadows.Attach(layout, "CragShadows");
        using var arrays = new global::Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = points;
        arrays[(int)Mesh.ArrayType.Normal] = normals;
        arrays[(int)Mesh.ArrayType.Color] = colours;
        arrays[(int)Mesh.ArrayType.Index] = indices;
        using var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        using var finish = TownGround.Rock();
        finish.SetShaderParameter("shelf", stone.Cap);
        finish.SetShaderParameter("cover", .46f);
        finish.SetShaderParameter("bedding", stone.Bedding);
        layout.AddChild(new MeshInstance3D
        {
            Name = "Escarpments", Mesh = mesh, MaterialOverride = finish,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
    }

    private static float Sample(int seed, int index)
    {
        uint h = unchecked((uint)(seed * 374761393 + index * 668265263));
        h = unchecked((h ^ (h >> 13)) * 1274126177u);
        return ((h ^ (h >> 16)) & 65535) / 65536f;
    }
}
