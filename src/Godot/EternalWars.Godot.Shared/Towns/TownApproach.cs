using EternalWars.Core.Domain.Towns;
using EternalWars.Godot.Shared.Map;
using Godot;

namespace EternalWars.Godot.Shared.Towns;

/// <summary>
/// The rock shelf below the keep and a descending street from its gate. About 850 × 320 px at 1440p,
/// aiming for 10–17k triangles for both surfaces together, with a ceiling of 20k.
/// </summary>
internal static class TownApproach
{
    private static readonly StandardMaterial3D Finish = new()
    {
        VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, Roughness = .96f,
    };

    private readonly record struct Ground(Color Crag, Color Shelf, Color Road)
    {
        public Ground(string crag, string shelf, string road)
            : this(new Color(crag), new Color(shelf), new Color(road)) { }
    }

    private static Ground Palette(string town) => town switch
    {
        TownIds.Academy => new("697784", "dee5ec", "a6acb9"),
        TownIds.Inferno => new("463639", "614539", "916452"),
        TownIds.Dungeon => new("464056", "635674", "897c92"),
        TownIds.Stronghold => new("995837", "be8958", "d3a779"),
        TownIds.Necropolis => new("4b4951", "68665e", "928e88"),
        TownIds.Sylvan => new("505853", "526742", "918975"),
        TownIds.SwampBestiary => new("515542", "495932", "b1ab80"),
        _ => new("77766d", "738348", "b3ab93"),
    };

    public static void Dress(Node3D root, string townType)
    {
        if (root.GetNodeOrNull<Marker3D>("Town/plot_fort") is not { } marker)
        {
            return;
        }

        var land = root.GetNodeOrNull<Node3D>(townType == TownIds.Haven ? "Town" : "Land");
        var marsh = townType == TownIds.SwampBestiary;
        if (land?.GetNodeOrNull<Node3D>(marsh ? "Platform" : "Rise") is not { } rise)
        {
            return;
        }

        var ground = Palette(townType);
        var height = marker.Position.Y;
        // The doors are offset from the ward's centre. Leave the smithy to the left of the stair foot
        // and the stable or dwelling on the right, with several metres of road between the plots.
        var gate = new Vector2(marker.Position.X + (townType == TownIds.Sylvan ? .37f : 2), marker.Position.Z + 7);
        var shoulder = gate + (marsh ? new Vector2(0, 3.13f) : new Vector2(-.42f, 2.67f));
        var foot = new Vector2(14.03f, marsh ? -2.91f : -.81f);
        var masonry = new RelicMesh();
        Street(masonry, ground, gate, shoulder, foot, height);
        if (marsh)
        {
            // The shell wall's two runs flank the archway at x = 24. End the arcade
            // before the bend and let the existing house at (17, 1) face the lower steps.
            Arcade(masonry, ground, 10.77f, 21.51f, 4);
            Arcade(masonry, ground, 26.19f, 33.44f, 3);
        }

        var mesh = (ArrayMesh)masonry.Finish(Finish);
        var hillside = new Hillside(ground, height, shoulder, foot, marsh);
        hillside.AddTo(mesh);

        root.AddChild(new MeshInstance3D { Name = "CastleApproach", Mesh = mesh });
        rise.Visible = false;
        if (marsh)
        {
            Hide(land, "PlatformSteps");
            for (var i = 0; i < 7; i++)
            {
                Hide(land, $"Colonnade{i}");
            }
        }
        else
        {
            Hide(land, "RiseSlope");
            Hide(land, "RiseSnow");
            Hide(land, "RiseRock1");
            Hide(land, "RiseRock2");
        }

        if (townType == TownIds.Academy)
        {
            Summit(root, land, ground, "Peak", "plot_dwelling-academy_colossus", temple: true);
            Summit(root, land, ground, "Spur", "plot_observatory", temple: false);
        }
        else if (townType == TownIds.Sylvan)
        {
            Summit(root, land, ground, "Ledge", "plot_dwelling-sylvan_pegasus", temple: false);
        }
    }

    private static void Hide(Node3D land, string name)
    {
        if (land.GetNodeOrNull<Node3D>(name) is { } piece)
        {
            piece.Visible = false;
        }
    }

    // The broken courses, inset arches and hanging moss belong to the land even before the shell wall rises.
    private static void Arcade(RelicMesh m, Ground ground, float left, float right, int count)
    {
        const float Front = -8.67f;
        var span = (right - left) / count;
        for (var i = 0; i <= count; i++)
        {
            var x = left + span * i;
            for (var j = 0; j < 8; j++)
            {
                var tint = ground.Road.Darkened(.13f + .27f * Variation(x + j));
                m.Block(new(x, .271f + j * .56f, Front), new(.72f, .559f, 1.65f), tint, taper: .97f);
            }

            foreach (var y in new[] { .27f, 1.11f, 4.24f })
            {
                m.Block(new(x, y, Front), new(1.02f, .38f, 1.97f), ground.Road.Darkened(.16f));
            }

            if (i == count)
            {
                break;
            }

            var radius = span * .5f;
            for (var j = 0; j < 11; j++)
            {
                var angle = (j + .5f) * Mathf.Pi / 11;
                var centre = new Vector3(x + radius * (1 + Mathf.Cos(angle)), 4.31f + radius * Mathf.Sin(angle), Front);
                m.Block(centre, new(span * .124f, .58f, 1.84f), ground.Road.Darkened(.21f * Variation(x + j)),
                    roll: angle - Mathf.Pi / 2, taper: 1.33f);
            }

            // Cantilevered slab behind the parapet. Each arch bears a continuous load.
            m.Block(new(x + radius, 6.35f, Front - .79f), new(span + .01f, 1.27f, 3.27f), ground.Crag, taper: 1);
            for (var j = 0; j < 6; j++)
            {
                var u = x + span * (j + .5f) / 6;
                var seed = Variation(u);
                m.Block(new(u, 6.65f, Front + .89f), new(span / 6, .658f, .46f), ground.Road.Darkened(seed * .32f));
                m.Block(new(u, 6.91f, Front + 1.08f), new(.55f, .18f, .47f), ground.Shelf, roll: seed * .3f);
                if (seed > .36f)
                {
                    var length = 2.19f * seed;
                    m.Block(new(u, 6.92f - length * .5f, Front + 1.21f), new(.09f, length, .157f),
                        ground.Shelf.Lightened((1 - seed) * .17f), roll: .056f, taper: 3.3f);
                }
            }
        }
    }

    private static void Summit(Node3D root, Node3D land, Ground ground, string name, string plot, bool temple)
    {
        if (land.GetNodeOrNull<Node3D>(name) is not { } support ||
            root.GetNodeOrNull<Marker3D>($"Town/{plot}") is not { } marker)
        {
            return;
        }

        var stone = new StoneSurface(ground);
        var mesh = new ArrayMesh();
        stone.SummitCap(marker.Position.Y, temple);
        stone.Append(mesh);
        root.AddChild(new MeshInstance3D
        {
            Name = $"Rock{name}", Position = new Vector3(marker.Position.X, 0, marker.Position.Z), Mesh = mesh,
        });
        support.Visible = false;
        if (temple)
        {
            for (var i = 0; i < 5; i++)
            {
                Hide(land, $"Cloud{i}");
            }
        }
    }

    // A repeatable surface pattern, independent of the order in which the layouts are opened.
    private static float Variation(float index) => .5f + .5f * Mathf.Sin(index * 47.317f + Mathf.Cos(index * 1.34f) * 29);

    private static Vector3 At(Vector2 point, float y) => new(point.X, y, point.Y);

    private static void Street(RelicMesh m, Ground ground, Vector2 gate, Vector2 start, Vector2 foot, float height)
    {
        var direction = (foot - start).Normalized();
        var cross = new Vector2(direction.Y, -direction.X);
        var yaw = Mathf.Atan2(direction.X, direction.Y);
        var count = Mathf.CeilToInt(height / .19f);
        var run = foot.DistanceTo(start) / count;
        // The upper landing is broad enough to turn from the straight gate onto the diagonal stair.
        m.Block(At(gate + new Vector2(-.39f, 1.65f), height * .64f), new(4.39f, height * .72f, 3.78f),
            ground.Crag, taper: .97f);
        for (var j = 0; j < 11; j++)
        {
            var row = gate + new Vector2(-.35f, 3.15f - j * .651f);
            for (var k = -2; k <= 2; k++)
            {
                m.Block(At(row + Vector2.Right * (k * .72f), height - .02f), new(.715f, .115f, .647f),
                    ground.Road.Darkened(.19f * Variation(j * 5 + k)), taper: 1);
            }
        }

        for (var i = 0; i < count; i++)
        {
            var centre = start + direction * ((i + .5f) * run);
            var y = height * (1 - (float)i / count);
            // Continuous stone beneath the treads carries the stair across hollows in the scarp.
            m.Block(At(centre, y * .5f - .17f), new(3.43f, y + .14f, run + .05f), ground.Crag, yaw, taper: 1);
            for (var k = -1; k <= 1; k++)
            {
                var middle = centre + cross * (.94f * k);
                var shade = Variation(i * 3 + k);
                m.Block(At(middle, y - .088f), new(.932f, .24f, run + .044f),
                    ground.Road.Darkened(.19f * shade), yaw, taper: 1);
                m.Block(At(middle + direction * (run * .48f), y - .015f), new(.923f, .094f, .091f),
                    ground.Road.Lightened(.11f * shade), yaw, taper: 1);
            }

            for (var side = -1; side <= 1; side += 2)
            {
                var edge = centre + cross * (1.58f * side);
                m.Block(At(edge, y + .095f), new(.39f, .49f, run + .015f),
                    ground.Road.Darkened(.31f), yaw, taper: .97f);
                if (i % 7 == 0 || i == count - 1)
                {
                    m.Block(At(edge, y + .51f), new(.57f, 1.14f, .55f), ground.Road.Darkened(.11f), yaw);
                    m.Block(At(edge, y + 1.13f), new(.63f, .18f, .62f), ground.Road, yaw);
                }
            }
        }
    }

    // The steep faces and the thin soil on their shelves share a surface. Flat normals keep the
    // larger breaks in the rock readable even when the street is only a few dozen pixels across.
    private sealed class Hillside(Ground ground, float height, Vector2 shoulder, Vector2 foot, bool marsh)
    {
        private readonly StoneSurface _stone = new(ground);

        public void AddTo(ArrayMesh mesh)
        {
            Slope();
            Outcrops();
            _stone.Append(mesh);
        }

        private Vector2 NearestTread(Vector2 p)
        {
            var delta = foot - shoulder;
            return shoulder + delta * Mathf.Clamp((p - shoulder).Dot(delta) / delta.LengthSquared(), 0, 1);
        }

        private float Elevation(Vector2 p)
        {
            // A level 25 × 18 m bed for the full curtain, with a gentler slope on the front.
            // Pull in the eastern edge above the golem workshop and the west by the spell school.
            var side = Mathf.Max(0, Mathf.Abs(p.X - 22) - 12.59f) / 3.66f;
            var frontRun = marsh ? 2.67f : 3.32f + 3.13f * Mathf.Clamp((31 - p.X) / 5, 0, 1);
            var front = Mathf.Max(0, p.Y + 9.91f) / frontRun;
            var rear = Mathf.Max(0, -28.15f - p.Y) / 3.05f;
            var t = new Vector2(side, front + rear).Length();
            var ripple = Mathf.Sin(p.X * .91f + p.Y) + .71f * Mathf.Cos(p.X * 1.41f - p.Y * 1.91f);
            var level = height * (1 - t + .076f * Mathf.Sin(Mathf.Pi * Mathf.Clamp(t, 0, 1)) * ripple);
            level = Mathf.Min(level, 3.3f * (p.X - p.Y - 18.54f));
            var closest = NearestTread(p);
            if (p.DistanceSquaredTo(closest) < 6.76f && p.Y > -10.52f)
            {
                level = Mathf.Min(level, height * closest.DistanceTo(foot) / foot.DistanceTo(shoulder) - .31f);
            }

            return Mathf.Max(-.32f, level - .013f);
        }

        private void Slope()
        {
            var previous = new Vector3[43];
            for (var j = 0; j <= 38; j++)
            {
                var left = Vector3.Zero;
                var upperLeft = Vector3.Zero;
                for (var i = 0; i < previous.Length; i++)
                {
                    var seed = j * previous.Length + i;
                    var p = new Vector2(5 + i * .81f, -32.11f + j * .79f)
                        + new Vector2(Variation(seed) - .5f, Variation(seed + .5f) - .5f) * .32f;
                    var point = At(p, Elevation(p));
                    var upper = previous[i];
                    if (i > 0 && j > 0 && Mathf.Max(Mathf.Max(upperLeft.Y, upper.Y), Mathf.Max(left.Y, point.Y)) > 0)
                    {
                        var steep = Mathf.Clamp(Mathf.Abs(point.Y - upperLeft.Y) / 1.6f, 0, 1);
                        var colour = ground.Shelf.Lerp(ground.Crag, steep).Darkened(.17f * Variation(seed + .27f));
                        _stone.Triangle(upperLeft, upper, point, colour);
                        _stone.Triangle(upperLeft, point, left, colour.Darkened(.04f));
                    }

                    previous[i] = point;
                    upperLeft = upper;
                    left = point;
                }
            }
        }

        private void Outcrops()
        {
            // Vary whole groups of crags together to produce irregular ribs with low scree at their feet.
            for (var i = 0; i < 32; i++)
            {
                var x = 9.82f + i * .813f;
                var ridge = Variation(i);
                for (var j = marsh ? 3 : 0; j < (marsh ? 5 : 9); j++)
                {
                    var seed = i * 9 + j;
                    var p = new Vector2(x + Variation(seed + .16f) - .5f, -10.52f + .76f * j + .39f * Variation(seed));
                    var radius = (.51f + .66f * Variation(seed + .44f)) * (1.08f - .079f * j);
                    var y = Elevation(p);
                    if (y < 0 || p.X - p.Y < 18.51f + radius || p.DistanceTo(NearestTread(p)) < 2.05f + radius)
                    {
                        continue;
                    }

                    var h = radius * (.52f + 1.55f * ridge);
                    var tint = ground.Crag.Lerp(ground.Shelf, .31f * Variation(seed + .78f));
                    _stone.Crag(p, radius, Mathf.Min(height + .24f, y + h), tint, seed);
                }
            }
        }
    }

    private sealed class StoneSurface(Ground ground)
    {
        private readonly List<Vector3> _points = [];
        private readonly List<Vector3> _normals = [];
        private readonly List<Color> _paint = [];

        public void Append(ArrayMesh mesh)
        {
            using var arrays = new global::Godot.Collections.Array();
            arrays.Resize((int)Mesh.ArrayType.Max);
            arrays[(int)Mesh.ArrayType.Vertex] = _points.ToArray();
            arrays[(int)Mesh.ArrayType.Normal] = _normals.ToArray();
            arrays[(int)Mesh.ArrayType.Color] = _paint.ToArray();
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
            using var finish = TownGround.Rock();
            mesh.SurfaceSetMaterial(mesh.GetSurfaceCount() - 1, finish);
        }

        public void Triangle(Vector3 a, Vector3 b, Vector3 c, Color colour)
        {
            var normal = (c - a).Cross(b - a).Normalized();
            foreach (var point in (ReadOnlySpan<Vector3>)[a, b, c])
            {
                _points.Add(point);
                _normals.Add(normal);
                _paint.Add(colour);
            }
        }

        // The temple stairs are 7.18 m square. Keep a clear 5.3 m radius on the crown.
        // The smaller observatory and pegasus landing need 4.1 m. Use snow or moss on
        // the shelf above the exposed granite, with staggered buttresses down to the valley.
        public void SummitCap(float height, bool temple)
        {
            const int Sides = 32;
            var radius = temple ? 5.36f : 4.16f;
            var run = temple ? 4.91f : 2.86f;
            Span<Vector3> profile = stackalloc Vector3[5 * Sides];
            for (var i = 0; i < Sides; i++)
            {
                var axis = Vector2.FromAngle(i * Mathf.Tau / Sides);
                var extent = radius + .46f * Variation(i);
                profile[i] = At(axis * (extent + run), -.29f);
                profile[i + Sides] = At(axis * (extent + run * .44f), height * (.53f + .19f * Variation(i)));
                profile[i + 2 * Sides] = At(axis * (extent - .11f), height - .51f - Variation(i) * .43f);
                profile[i + 3 * Sides] = At(axis * (extent + .17f), height - .37f);
                profile[i + 4 * Sides] = At(axis * extent, height - .009f);
            }

            for (var i = 0; i < Sides; i++)
            {
                var next = (i + 1) % Sides;
                for (var j = 0; j < 4; j++)
                {
                    var a = profile[i + j * Sides];
                    var b = profile[next + j * Sides];
                    var c = profile[next + (j + 1) * Sides];
                    var d = profile[i + (j + 1) * Sides];
                    var tint = j >= 2 ? ground.Shelf : ground.Crag.Darkened(.27f * Variation(i));
                    Triangle(a, b, c, tint);
                    Triangle(a, c, d, tint.Darkened(.053f));
                }

                Triangle(Vector3.Up * (height - .009f), profile[i + 4 * Sides], profile[next + 4 * Sides], ground.Shelf);
            }

            var ridges = temple ? 57 : 43;
            for (var i = 0; i < ridges; i++)
            {
                var ridge = Variation(i * .49f);
                for (var j = 0; j < 6; j++)
                {
                    var seed = i * 6 + j;
                    var step = j / 5f;
                    var angle = (i + .56f * Variation(seed)) * Mathf.Tau / ridges + .056f * step;
                    var splay = run * (step + .23f * ridge);
                    var direction = Vector2.FromAngle(angle);
                    var centre = direction * (radius + splay + .33f);
                    var width = (.64f + .62f * Variation(seed + .233f)) * (1.12f - .35f * step);
                    var y = height * (1 - step * .94f) + (ridge - .51f) * 2.17f - .89f * Variation(seed + .3f);
                    var tint = ground.Crag.Lerp(ground.Shelf, .23f * Variation(seed + .78f));
                    var limit = splay < width ? height - .08f : height + .33f;
                    var slope = direction * (run * (1 - step) * (.47f + .33f * ridge));
                    Crag(centre, width, Mathf.Clamp(y, .37f, limit), tint, seed, slope);
                }
            }
        }

        public void Crag(Vector2 centre, float radius, float top, Color tint, int seed, Vector2 slope = default)
        {
            const int Sides = 6;
            var high = At(centre, top);
            var offset = Vector2.FromAngle(seed) * (.22f * radius);
            Vector3 Corner(int i, int ring)
            {
                var angle = i * Mathf.Tau / Sides + seed;
                var extent = radius * (.79f + .34f * Variation(seed + .41f * i));
                var ray = Vector2.FromAngle(angle) * extent;
                return ring switch
                {
                    0 => At(centre + ray * 1.21f + slope, Mathf.Min(-.09f, top - radius * 2.5f)),
                    1 => At(centre + ray + offset, top - radius * (.45f + .39f * Variation(seed + i))),
                    _ => At(centre + ray * .61f + offset, top - radius * (.04f + .25f * Variation(seed - i))),
                };
            }

            var cap = tint.Lerp(ground.Shelf, .29f + .68f * Variation(seed));
            Span<Vector3> corners = stackalloc Vector3[3 * Sides];
            for (var i = 0; i < corners.Length; i++)
            {
                corners[i] = Corner(i % Sides, i / Sides);
            }

            for (var i = 0; i < Sides; i++)
            {
                var next = (i + 1) % Sides;
                var shade = tint.Darkened(.23f * Variation(seed + i));
                for (var ring = 0; ring < 2; ring++)
                {
                    var a = corners[i + ring * Sides];
                    var b = corners[next + ring * Sides];
                    var c = corners[next + (ring + 1) * Sides];
                    var d = corners[i + (ring + 1) * Sides];
                    Triangle(a, b, c, shade);
                    Triangle(a, c, d, shade.Lightened(.027f));
                }

                Triangle(high, corners[i + 2 * Sides], corners[next + 2 * Sides], cap);
            }
        }
    }
}
