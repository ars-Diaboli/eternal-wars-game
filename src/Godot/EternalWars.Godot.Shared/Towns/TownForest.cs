using EternalWars.Core.Domain.Towns;
using Godot;

namespace EternalWars.Godot.Shared.Towns;

/// <summary>
/// Broken stands along the outer spurs. At 1440p a 14–36 m crown spans roughly 55–180 px.
/// Up to 540 trees with tapered trunks and 44–80 branch fans, under 266k triangles combined.
/// The smaller grove trees among the plots use the same height and shading as the other cover.
/// </summary>
internal sealed class TownForest
{
    private readonly List<Vector3> _points = new(310000);
    private readonly List<Vector3> _normals = new(310000);
    private readonly List<Color> _colours = new(310000);
    private readonly List<int> _indices = new(798000);
    private readonly TownWoodland.Shadows _shadows = new(540);
    private uint _seed;
    private readonly Color _dark;
    private readonly Color _light;
    private readonly bool _snow;
    private readonly bool _broad;
    private readonly TownLanes _lanes;
    private int _trees;

    private TownForest(string town, TownLanes lanes)
    {
        _lanes = lanes;
        _snow = town == TownIds.Academy;
        _broad = town is TownIds.Sylvan or TownIds.SwampBestiary;
        (_seed, _dark, _light) = town switch
        {
            TownIds.Sylvan => (859u, new Color("132f2a"), new Color("839e50")),
            TownIds.SwampBestiary => (603u, new Color("0d302c"), new Color("779c5c")),
            TownIds.Academy => (541u, new Color("263844"), new Color("bed0d9")),
            _ => (341u, new Color("14292a"), new Color("718747")),
        };
    }

    public static Action<Node3D> Prepare(string town, TownLanes lanes)
    {
        if (town is not (TownIds.Haven or TownIds.Academy or TownIds.Sylvan or TownIds.SwampBestiary))
            return static _ => { };
        var forest = new TownForest(town, lanes);
        forest.Scatter(town);
        var shadows = forest._shadows;
        var points = forest._points.ToArray();
        var normals = forest._normals.ToArray();
        var colours = forest._colours.ToArray();
        var indices = forest._indices.ToArray();
        return layout => Attach(layout, shadows, points, normals, colours, indices);
    }

    private float Next()
    {
        _seed = unchecked(_seed * 1664525u + 1013904223u);
        return (_seed >> 8) * (1f / 16777216);
    }

    private void Scatter(string town)
    {
        // Form small overlapping stands on both shoulders, with breaks where a
        // stream or inlet crosses the slope. Keep the centre of the valley open.
        for (int i = 0; i < 53 && _trees < 434; i++)
        {
            float z = -125 - 364 * Next();
            float side = i % 2 == 0 ? 1 : -1;
            float edge = 75 + (36 - z) * .374f;
            float x = 3 + side * (edge + 4 + 30 * Next());
            if (i % 7 == 0) { z = -467 - 24 * Next(); x = 360 * (Next() - .5f); }
            float height = (18 + 27 * Next()) * (_snow ? .78f : 1);
            int count = 10 + (int)(Next() * 18);
            for (int j = 0; j < count && _trees < 434; j++)
            {
                float a = j * 2.4f + Next() * .52f;
                float r = Mathf.Sqrt(j) * 7.6f;
                var p = new Vector2(x + Mathf.Cos(a) * r * .8f, z + Mathf.Sin(a) * r);
                if (Mathf.Abs(p.X - 3) > 283 || p.Y < -507) continue;
                float h = height * (.51f + Next() * .68f) * (1 - .39f * j / count);
                var banks = TownLanes.BanksAt(town, p.Y);
                if (town is TownIds.Haven or TownIds.Academy && p.X < banks.Left + 1) continue;
                if (town == TownIds.Sylvan && Mathf.Abs(p.X - banks.Left + 11) < 14) continue;
                if (town == TownIds.SwampBestiary && (Mathf.Abs(p.X - banks.Left + 5) < 7 ||
                    Mathf.Abs(p.X - banks.Right - 5) < 7 || p.Y < -426)) continue;
                float offset = Mathf.Abs(p.X - 3) - Mathf.Min(250, 75 + (36 - p.Y) * .374f);
                if (offset < 3 && p.Y > -475)
                {
                    if (!_lanes.Clear(p, h * .22f)) continue;
                    h *= .68f;
                }
                // Preserve both cascades and the ice fan.
                if (p.X < -164 && p.Y > -373 && p.Y < -213 && town is TownIds.Haven or TownIds.Academy) continue;
                Tree(p, h);
            }
        }

        // Groups below the cliffs read against their bases and catch the light
        // above the smaller shrubs. Do not scatter randomly across the roads.
        ReadOnlySpan<Vector2> pockets = town switch
        {
            TownIds.Haven => [new(151,-225), new(-72,-232), new(14,-338), new(-123,-256), new(109,-122), new(-70,-114), new(-36,-163)],
            TownIds.Sylvan => [new(-83,-252), new(116,-218), new(16,-243), new(132,-167), new(66,-116), new(-68,-81)],
            TownIds.Academy => [new(133,-285), new(-143,-283), new(-47,-209), new(96,-142), new(-72,-111)],
            _ => [new(143,-234), new(-105,-239), new(-39,-293), new(71,-206), new(-84,-125), new(56,-101)],
        };
        foreach (var centre in pockets)
        {
            float tall = Mathf.Clamp(-centre.Y * .084f, 9, 23);
            for (int i = 0; i < 21 && _trees < 540; i++)
            {
                var p = centre + Vector2.FromAngle(i * 2.4f + .54f * Next()) * (1.45f * Mathf.Sqrt(i) * Mathf.Sqrt(tall));
                float h = tall * (.38f + .62f * Next()) * (1 - i * .017f);
                if (_lanes.Clear(p, .22f * h + 1.4f)) Tree(p, h);
            }
        }
    }

    private void Tree(Vector2 p, float h)
    {
        _trees++;
        var root = new Vector3(p.X, _lanes.Height(p.X, p.Y) - .55f, p.Y);
        var up = new Vector3(.084f * (Next() - .5f), 1, .084f * (Next() - .5f));
        float exposure = Next();
        var tint = _dark.Lerp(_light, .12f + exposure * .38f);
        var bark = new Color("49382c");
        float width = (_broad ? .26f : .155f) * (.8f + Next() * .45f);
        _shadows.Crown(root, root + up * h, width * h, _broad);
        _lanes.Shade(p, h * width * 2.3f);
        int start = _points.Count;
        for (int i = 0; i < 6; i++)
        {
            var axis = Vector2.FromAngle(i * Mathf.Tau / 6);
            var n = new Vector3(axis.X, 0, axis.Y);
            Point(root + h * .021f * n, n, bark);
            Point(root + h * (.009f * n + up * .84f), n, tint);
            int b = start + i * 2, c = start + (i + 1) % 6 * 2;
            Quad(b, c, c + 1, b + 1);
        }

        // A broad crown fills out with fewer, wider fans. Spend the difference on
        // the shoreline willows and old oaks at the edges of the opening view.
        int fans = _broad ? (h < 17 ? 44 : 68) : (h < 17 ? 52 : 80);
        float phase = Next() * Mathf.Tau;
        float skirt = _broad ? .34f + .2f * Next() : .1f + .15f * Next();
        var sunlit = _broad ? _light.Lerp(tint, .36f * (1 - exposure)) : _light;
        for (int j = 0; j < fans; j++)
        {
            float t = (j + .45f * Next()) / fans;
            float angle = phase + 2.4f * j + .33f * Next();
            // Rounded, offset groups of limbs on the valley trees. Conifers still
            // narrow to a single leader and carry their boughs down to the ground.
            float taper = _broad
                ? Mathf.Sqrt(1 - t * t) * (.72f + .38f * Mathf.Sin(t * Mathf.Pi) + .13f * Mathf.Cos(3 * angle + phase))
                : 1 - .93f * t;
            float reach = h * width * taper * (.7f + .58f * Next());
            var axis = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
            // Front faces must wind clockwise from above. Two-sided lighting
            // reverses the normal on the reverse face of every branch.
            var right = Vector3.Up.Cross(axis);
            var stem = root + up * h * (skirt + (1 - skirt) * t);
            float drop = _broad ? .37f * Next() - .22f * t : .2f + .38f * Next();
            var end = stem + reach * (axis - Vector3.Up * drop);
            // Lower whorls sit under their neighbours. Lift the ridge of each
            // branch towards the sky and turn the two drooping edges apart.
            var normal = (Vector3.Up * (.59f + .58f * t) + axis).Normalized();
            var ridge = (normal + .65f * Vector3.Up).Normalized();
            var shade = _dark.Lerp(tint, .36f + .64f * t);
            var light = tint.Lerp(sunlit, .14f + .72f * t);
            if (_snow) light = light.Lerp(new Color("e4edf4"), .22f + Next() * .56f);
            int k = _points.Count;
            Point(stem, normal, shade.Darkened(.31f));
            Point(stem.Lerp(end, .55f) + Vector3.Up * reach * .14f, ridge, light);
            Point(end, normal, light.Lerp(shade, .24f));
            for (int sign = -1; sign <= 1; sign += 2)
            {
                var spread = right * (sign * reach);
                var edge = (normal + right * (.84f * sign)).Normalized();
                Point(stem.Lerp(end, .47f) + spread * (_broad ? .5f : .39f) - Vector3.Up * (.13f * reach), edge, shade);
                float fringe = _broad ? .26f + sign * .1f * Mathf.Sin(angle) : .18f;
                Point(stem.Lerp(end, .89f) + spread * (_broad ? .32f : .24f) - Vector3.Up * (fringe * reach), edge, light.Lerp(shade, .36f));
            }
            Triangle(k, k + 1, k + 3);
            Triangle(k, k + 5, k + 1);
            Quad(k + 3, k + 1, k + 2, k + 4);
            Quad(k + 5, k + 6, k + 2, k + 1);
        }
    }

    private void Point(Vector3 p, Vector3 n, Color colour)
    {
        _points.Add(p);
        _normals.Add(n);
        _colours.Add(colour);
    }

    private void Triangle(int a, int b, int c)
    {
        _indices.Add(a);
        _indices.Add(b);
        _indices.Add(c);
    }

    private void Quad(int a, int b, int c, int d)
    {
        Triangle(a, b, c);
        Triangle(a, c, d);
    }

    private static void Attach(Node3D layout, TownWoodland.Shadows shadows, Vector3[] points,
        Vector3[] normals, Color[] colours, int[] indices)
    {
        if (points.Length == 0) return;
        shadows.Attach(layout, "HillsideShadows");
        using var foliage = new StandardMaterial3D
        {
            VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled, Roughness = .98f,
        };
        using var mesh = new ArrayMesh();
        using var arrays = new global::Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = points;
        arrays[(int)Mesh.ArrayType.Normal] = normals;
        arrays[(int)Mesh.ArrayType.Color] = colours;
        arrays[(int)Mesh.ArrayType.Index] = indices;
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        layout.AddChild(new MeshInstance3D
        {
            Name = "HillsideGroves", Mesh = mesh, MaterialOverride = foliage,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
    }
}
