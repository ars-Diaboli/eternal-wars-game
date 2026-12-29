using EternalWars.Core.Domain.Towns;
using EternalWars.Godot.Shared.Map;
using Godot;

namespace EternalWars.Godot.Shared.Towns;

/// <summary>
/// The rock shelf below the keep and a descending street from its gate. About 950 × 380 px at 1440p,
/// aiming for 12–19k triangles for both surfaces together, with a ceiling of 20k.
/// </summary>
internal static class TownApproach
{
    private readonly record struct Ground(Color Crag, Color Shelf, Color Road, float Cover, float Bedding)
    {
        public Ground(string crag, string shelf, string road, float cover, float bedding)
            : this(new Color(crag), new Color(shelf), new Color(road), cover, bedding) { }
    }

    private static Ground Palette(string town) => town switch
    {
        TownIds.Academy => new("697784", "dee5ec", "a6acb9", .74f, .43f),
        TownIds.Inferno => new("43383a", "634537", "916452", 0, 0),
        TownIds.Dungeon => new("464056", "635674", "897c92", 0, .24f),
        TownIds.Stronghold => new("995837", "be8958", "d3a779", 0, 1),
        TownIds.Necropolis => new("4b4951", "68665e", "928e88", .23f, .78f),
        TownIds.Sylvan => new("505853", "526742", "918975", 1, .53f),
        TownIds.SwampBestiary => new("515542", "495932", "b1ab80", .92f, .71f),
        _ => new("77766d", "738348", "b3ab93", .73f, .67f),
    };

    // Plot yaw and horizontal scale carry the hill, too. Heights are measured from the
    // town's waterline in metres, independent of the model's vertical scale.
    private static Transform3D Bed(Marker3D marker) =>
        new(new Basis(marker.Basis.X, Vector3.Up, marker.Basis.Z), new Vector3(marker.Position.X, 0, marker.Position.Z));

    /// <summary>The point where the stairs join the streets, in the Town node's X,Z plane.</summary>
    internal static Vector2 Foot(Marker3D fort, string townType)
    {
        if (fort.HasMeta("stair_foot"))
        {
            return (Vector2)fort.GetMeta("stair_foot");
        }

        var local = townType switch
        {
            TownIds.Academy => new Vector2(8, 21),
            TownIds.Sylvan => new Vector2(-9, 18),
            TownIds.Dungeon => new Vector2(1, 21),
            TownIds.Stronghold => new Vector2(-7, 20),
            TownIds.Inferno => new Vector2(6, 20),
            TownIds.Necropolis => new Vector2(-3, 18),
            TownIds.SwampBestiary => new Vector2(-6, 17),
            _ => new Vector2(-6, 19),
        };
        var end = Bed(fort) * At(local, 0);
        return new(end.X, end.Z);
    }

    public static void Dress(Node3D root, string townType)
    {
        if (root.GetNodeOrNull<Node3D>("Town") is not { } plots ||
            plots.GetNodeOrNull<Marker3D>("plot_fort") is not { } marker)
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
        var bed = Bed(marker);
        var end = bed.AffineInverse() * At(Foot(marker, townType), 0);
        // The gate is offset in the fort model. Keep the landing square to the doors
        // before the route swings toward the town's main street.
        var gate = new Vector2(townType == TownIds.Sylvan ? .37f : 2, 7);
        var shoulder = gate + Vector2.Down * (marsh ? 4.4f : 2.9f);
        var route = new Route(shoulder, new Vector2(end.X, end.Z), townType, bed.Basis.X.Length());
        var masonry = new RelicMesh();
        Street(masonry, ground, gate, route, height);
        if (marsh)
        {
            // The shell wall's two runs flank the archway at local x = 2.
            Arcade(masonry, ground, -11.23f, -.49f, 4, height);
            Arcade(masonry, ground, 4.19f, 11.44f, 3, height);
        }

        using var facing = TownGround.Rock();
        var mesh = (ArrayMesh)masonry.Finish(facing);
        var hillside = new Hillside(ground, height, route, plots, bed);
        hillside.AddTo(mesh);

        plots.AddChild(new MeshInstance3D { Name = "CastleApproach", Transform = bed, Mesh = mesh });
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

        RaisedPlots(plots, land, ground);
    }

    private static void Hide(Node3D land, string name)
    {
        if (land.GetNodeOrNull<Node3D>(name) is { } piece)
        {
            piece.Visible = false;
        }
    }

    // The broken courses, inset arches and hanging moss belong to the land even before the shell wall rises.
    private static void Arcade(RelicMesh m, Ground ground, float left, float right, int count, float height)
    {
        const float Front = 10.33f;
        var span = (right - left) / count;
        var spring = height - 2.69f;
        var pitch = spring / 8;
        for (var i = 0; i <= count; i++)
        {
            var x = left + span * i;
            for (var j = 0; j < 8; j++)
            {
                var tint = ground.Road.Darkened(.13f + .27f * Variation(x + j));
                m.Block(new(x, (.5f + j) * pitch, Front), new(.72f, pitch, 1.65f), tint, taper: .97f);
            }

            foreach (var y in new[] { .27f, spring * .28f, spring - .07f })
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
                var centre = new Vector3(x + radius * (1 + Mathf.Cos(angle)), spring + radius * Mathf.Sin(angle), Front);
                m.Block(centre, new(span * .124f, .58f, 1.84f), ground.Road.Darkened(.21f * Variation(x + j)),
                    roll: angle - Mathf.Pi / 2, taper: 1.33f);
            }

            // Cantilevered slab behind the parapet. Each arch bears a continuous load.
            m.Block(new(x + radius, height - .65f, Front - .79f), new(span + .01f, 1.27f, 3.27f), ground.Crag, taper: 1);
            for (var j = 0; j < 6; j++)
            {
                var u = x + span * (j + .5f) / 6;
                var seed = Variation(u);
                m.Block(new(u, height - .35f, Front + .89f), new(span / 6, .658f, .46f), ground.Road.Darkened(seed * .32f));
                m.Block(new(u, height - .09f, Front + 1.08f), new(.55f, .18f, .47f), ground.Shelf, roll: seed * .3f);
                if (seed > .36f)
                {
                    var length = 2.19f * seed;
                    m.Block(new(u, height - .08f - length * .5f, Front + 1.21f), new(.09f, length, .157f),
                        ground.Shelf.Lightened((1 - seed) * .17f), roll: .056f, taper: 3.3f);
                }
            }
        }
    }

    // Keep the slopes in the layout when the building is absent or the player chooses its alternative.
    // One static surface for every plot outside the keep, transformed from its marker's own axes.
    private static void RaisedPlots(Node3D plots, Node3D land, Ground ground)
    {
        StoneSurface? stone = null;
        foreach (var marker in plots.GetChildren().OfType<Marker3D>())
        {
            var name = marker.Name.ToString();
            if (!name.StartsWith(TownOverview.PlotNodePrefix, StringComparison.Ordinal) ||
                name is "plot_fort" or "plot_shell-wall")
            {
                continue;
            }

            var support = name switch
            {
                "plot_dwelling-academy_colossus" => "Peak",
                "plot_observatory" => "Spur",
                "plot_dwelling-sylvan_pegasus" => "Ledge",
                _ => null,
            };
            if (support is not null)
            {
                Hide(land, support);
                if (support == "Peak")
                {
                    for (var i = 0; i < 5; i++)
                    {
                        Hide(land, $"Cloud{i}");
                    }
                }
            }

            if (marker.Position.Y <= .5f)
            {
                continue;
            }

            stone ??= new StoneSurface(ground);
            stone.Frame = Bed(marker);
            if (support is not null)
            {
                stone.SummitCap(marker.Position.Y, support == "Peak");
            }
            else
            {
                var size = (Vector3)marker.GetMeta("size", new Vector3(6.8f, 0, 6.8f));
                stone.Knoll(marker.Position.Y, new Vector2(size.X, size.Z) * .5f);
                if (name == "plot_town-hall")
                {
                    TownHallSteps.Dress(plots, marker, size.Z * marker.Scale.Z, ground.Road, ground.Crag);
                }
            }
        }

        if (stone is not null)
        {
            var hills = new ArrayMesh();
            stone.Append(hills);
            plots.AddChild(new MeshInstance3D { Name = "PlotHills", Mesh = hills });
        }
    }

    // A repeatable surface pattern, independent of the order in which the layouts are opened.
    private static float Variation(float index) => .5f + .5f * Mathf.Sin(index * 47.317f + Mathf.Cos(index * 1.34f) * 29);

    private static Vector3 At(Vector2 point, float y) => new(point.X, y, point.Y);

    // The street shader and the topography share the same endpoints. The gate stays square to its
    // landing, while the rest of the road bends independently of the orientation of the keep.
    private sealed class Route(Vector2 start, Vector2 foot, string townType, float scale)
    {
        private readonly Vector2 _axis = foot - start;
        public string Town { get; } = townType;
        public bool Earth => Town is TownIds.Haven or TownIds.Stronghold;
        // A larger courtyard still has human-sized treads, kerbs and balustrades.
        public float Metre { get; } = 1 / scale;
        public float HalfWidth { get; } = Mathf.Min(1, 1.65f / scale) * (townType switch
        {
            TownIds.Sylvan => 1.29f,
            TownIds.Academy => 2.15f,
            TownIds.Necropolis => 1.48f,
            TownIds.Stronghold => 1.93f,
            TownIds.Inferno => 1.94f,
            _ => 1.71f,
        });

        private readonly float _bend = townType switch
        {
            TownIds.Haven => -1.16f,
            TownIds.Stronghold => 1.21f,
            TownIds.Sylvan => -.86f,
            TownIds.Necropolis => .64f,
            _ => 0,
        };

        public Vector2 Point(float t)
        {
            // Both ends meet their landings squarely. The same Z gives the same
            // height along the road and in the cut through the rock underneath.
            var bend = Mathf.Sin(Mathf.Pi * t);
            return start + new Vector2(_axis.X * t * t * (3 - 2 * t) + _bend * bend * bend, t * _axis.Y);
        }

        public float Progress(Vector2 p) =>
            Mathf.Clamp((p.Y - start.Y) / Mathf.Max(.001f, _axis.Y), 0, 1);
    }

    private static void Street(RelicMesh m, Ground ground, Vector2 gate, Route route, float height)
    {
        var reach = route.Point(0).Y - gate.Y;
        var unit = route.Metre;
        var width = Mathf.Max(route.HalfWidth * 2, 3.3f);
        var timber = route.Town == TownIds.Sylvan;
        var road = timber ? new Color("946c49") : ground.Road;
        m.Block(At(gate + Vector2.Down * (reach * .5f), height * .5f - .05f), new(width, height, reach),
            ground.Crag, taper: .98f);
        var rows = Mathf.CeilToInt((reach + 1) / (.86f * unit));
        var pitch = (reach + 1) / rows;
        for (var j = 0; j < rows; j++)
        {
            var row = gate + Vector2.Down * (reach - (j + .5f) * pitch);
            for (var k = -2; k <= 2; k++)
            {
                m.Block(At(row + Vector2.Right * (k * width / 5), height - .02f), new(width / 5 - .007f, .115f, pitch - .005f),
                    road.Darkened(.19f * Variation(j * 5 + k)), taper: 1);
            }
        }

        if (route.Earth)
        {
            // Interrupt the earthen bank with isolated kerbstones instead of a paved staircase.
            for (var j = 0; j < 19; j++)
            {
                var t = (j + .5f) / 19;
                var forward = (route.Point(t + .01f) - route.Point(t)).Normalized();
                var side = new Vector2(forward.Y, -forward.X);
                var edge = route.Point(t) + side * ((j % 2 == 0 ? 1 : -1) * (route.HalfWidth + .09f));
                m.Block(At(edge, (1 - t) * height - .17f), new(.68f * unit, .57f + .44f * Variation(j), 1.14f * unit),
                    ground.Crag.Lightened(.11f * Variation(j)), Mathf.Atan2(forward.X, forward.Y), .33f * Variation(j), .67f);
            }
            return;
        }

        var count = Mathf.Clamp(Mathf.CeilToInt(height / .18f), 12, 96);
        for (var i = 0; i < count; i++)
        {
            var a = route.Point((float)i / count);
            var b = route.Point((i + 1f) / count);
            var centre = (a + b) * .5f;
            var direction = (b - a).Normalized();
            var cross = new Vector2(direction.Y, -direction.X);
            var yaw = Mathf.Atan2(direction.X, direction.Y);
            var run = a.DistanceTo(b);
            var y = height * (1 - (float)i / count);
            var half = route.HalfWidth;
            if (timber)
            {
                // Slats and exposed timber trestles over the roots.
                m.Block(At(centre, y - .095f), new(half * 2 + .28f * unit * Variation(i), .20f, run + .043f),
                    road.Darkened(.26f * Variation(i)), yaw, taper: 1);
            }
            else
            {
                // Continuous stone beneath the treads carries the stair across hollows in the scarp.
                m.Block(At(centre, y * .5f - .17f), new(half * 2, y + .14f, run + .065f), ground.Crag, yaw, taper: 1);
                var slab = (2 * half - .56f * unit) / 3;
                for (var k = -1; k <= 1; k++)
                {
                    var middle = centre + cross * (slab * k);
                    var shade = Variation(i * 3 + k);
                    m.Block(At(middle, y - .088f), new(slab - .009f, .24f, run + .044f),
                        road.Darkened(.24f * shade), yaw, taper: 1);
                }
            }

            for (var side = -1; side <= 1; side += 2)
            {
                var edge = centre + cross * ((half - .12f * unit) * side);
                if (timber)
                {
                    if (i % 5 == 0)
                    {
                        Trestle(m, route, side, height, i, count, road);
                    }
                    continue;
                }

                var worn = route.Town is TownIds.SwampBestiary or TownIds.Necropolis;
                var stone = worn ? ground.Crag.Lerp(ground.Shelf, Variation(i + side)) : road.Darkened(.29f);
                var kerb = worn ? .16f * Variation(i) : .11f;
                m.Block(At(edge, y + kerb), new(.39f * unit, .49f, run + .031f), stone, yaw, taper: .97f);
                if (i % 8 == 0 || i == count - 1)
                {
                    var spike = route.Town is TownIds.Dungeon or TownIds.Inferno;
                    m.Block(At(edge, y + .42f), new(.54f * unit, 1.02f, .55f * unit), stone.Darkened(.09f), yaw);
                    m.Block(At(edge, y + (spike ? 1.34f : 1)), new(.63f * unit, spike ? .93f : .18f, .62f * unit),
                        spike ? stone : road, yaw, taper: spike ? .037f : .91f);
                }
            }
        }
    }

    private static void Trestle(RelicMesh m, Route route, int side, float height, int i, int count, Color timber)
    {
        Vector3 Post(float t)
        {
            var dir = (route.Point(t + .01f) - route.Point(t - .01f)).Normalized();
            var offset = new Vector2(dir.Y, -dir.X) * ((route.HalfWidth - .18f * route.Metre) * side);
            return At(route.Point(t) + offset, (1 - t) * height);
        }

        var a = Post((float)i / count);
        var b = Post(Mathf.Min(1, (i + 5f) / count));
        var delta = b - a;
        var yaw = Mathf.Atan2(-delta.Z, delta.X);
        var pitch = Mathf.Atan2(delta.Y, new Vector2(delta.X, delta.Z).Length());
        var post = .25f * route.Metre;
        var beam = timber.Darkened(.36f);
        m.Block(new(a.X, a.Y * .5f + .42f, a.Z), new(post, a.Y + 1.11f, post), beam, yaw);
        if (i + 5 >= count)
        {
            m.Block(new(b.X, .43f, b.Z), new(post, 1.11f, post), beam, yaw);
        }

        var middle = (a + b) * .5f;
        m.Block(middle + Vector3.Up * .82f, new(delta.Length() + post * .5f, .12f, .13f * route.Metre), timber, yaw, pitch, 1);
        m.Block(middle + Vector3.Down * .21f, new(delta.Length() + post * .5f, .38f, .37f * route.Metre), beam, yaw, pitch, 1);
    }

    // The steep faces and the thin soil on their shelves share a surface. Flat normals keep the
    // larger breaks in the rock readable even when the street is only a few dozen pixels across.
    private sealed class Hillside(Ground ground, float height, Route route, Node3D plots, Transform3D bed)
    {
        private readonly StoneSurface _stone = new(ground);
        private readonly bool _marsh = route.Town == TownIds.SwampBestiary;
        private readonly List<(Transform3D Local, Vector3 Half, float Height)> _plots = [];

        public void AddTo(ArrayMesh mesh)
        {
            // Trim the foot of the escarpment where it meets a lower building or reserved site.
            foreach (var plot in plots.GetChildren().OfType<Marker3D>())
            {
                if (plot.Position.Y >= height || !plot.HasMeta("size"))
                {
                    continue;
                }

                // Compare in metres regardless of how the keep and its neighbour are scaled.
                var half = (Vector3)plot.GetMeta("size") * plot.Scale * .5f;
                var local = Bed(plot).Orthonormalized().Inverse() * bed;
                var centre = local.AffineInverse().Origin;
                if (Mathf.Abs(centre.X) < 26 && Mathf.Abs(centre.Z) < 24)
                {
                    _plots.Add((local, half, plot.Position.Y));
                }
            }

            Slope();
            Outcrops();
            if (route.Earth)
            {
                Ramp();
            }
            _stone.Append(mesh);
        }

        private float ClearPlots(Vector2 point, float level, float margin)
        {
            if (Mathf.Abs(point.X) < 12.46f && Mathf.Abs(point.Y) < 8.86f)
            {
                return level;
            }

            foreach (var (local, half, floor) in _plots)
            {
                var p = local * At(point, 0);
                var outside = Mathf.Max(Mathf.Abs(p.X) - half.X, Mathf.Abs(p.Z) - half.Z);
                var clearance = Mathf.Max(0, outside - margin / route.Metre);
                level = Mathf.Min(level, floor - .18f + clearance * 2.67f);
            }

            return level;
        }

        // A banked path worn into the escarpment, with a warmer crown between two darker wheel ruts.
        private void Ramp()
        {
            ReadOnlySpan<float> profile = [-1.6f, -1.05f, -.91f, -.62f, -.46f, -.31f, 0, .31f, .46f, .62f, .91f, 1.05f, 1.6f];
            Span<Vector3> prev = stackalloc Vector3[profile.Length];
            for (var i = 0; i <= 26; i++)
            {
                var t = i / 26f;
                var dir = (route.Point(t + .01f) - route.Point(t - .01f)).Normalized();
                var side = new Vector2(dir.Y, -dir.X);
                var behind = Vector3.Zero;
                var left = Vector3.Zero;
                for (var j = 0; j < profile.Length; j++)
                {
                    var width = profile[j] * route.HalfWidth;
                    var p = route.Point(t) + side * width;
                    var lip = j is 1 or 11;
                    var wheel = j is 4 or 8;
                    var drop = lip ? .06f : wheel ? .04f : 0;
                    var y = (1 - t) * (height - drop) + .061f;
                    var point = At(p, j is 0 or 12 ? -.15f : y);
                    if (i > 0 && j > 0)
                    {
                        var colour = j switch
                        {
                            1 or 12 => ground.Crag,
                            2 or 11 => ground.Shelf,
                            4 or 5 or 8 or 9 => ground.Road.Darkened(.18f),
                            _ => ground.Road,
                        };
                        colour = colour.Darkened(.11f * Variation(i + j * 7));
                        _stone.Triangle(behind, prev[j], point, colour);
                        _stone.Triangle(behind, point, left, colour);
                    }

                    behind = prev[j];
                    prev[j] = point;
                    left = point;
                }
            }
        }

        private float Elevation(Vector2 p)
        {
            // A flat 25 × 18 bed in the fort's local space. Wide shoulders on the grassy banks,
            // steeper crystalline faces underground and layered sandstone above the desert.
            var side = Mathf.Max(0, Mathf.Abs(p.X) - 12.59f) / 3.48f;
            var frontRun = route.Town switch
            {
                TownIds.SwampBestiary => 2.35f,
                TownIds.Dungeon or TownIds.Inferno => 3.43f,
                TownIds.Haven or TownIds.Sylvan => 6.22f,
                _ => 4.93f,
            };
            frontRun *= .88f + .11f * Mathf.Sin(.5f * p.X);
            var front = Mathf.Max(0, p.Y - 9.1f) / frontRun;
            var rear = Mathf.Max(0, -9.15f - p.Y) / 3.05f;
            var t = new Vector2(side, front + rear).Length();
            var ripple = Mathf.Sin(p.X * .91f + p.Y) + .71f * Mathf.Cos(p.X * 1.41f - p.Y * 1.91f);
            var mantle = Mathf.Sin(Mathf.Pi * Mathf.Clamp(t, 0, 1));
            var level = height * (1 - t + .078f * mantle * ripple);
            if (route.Town == TownIds.Stronghold)
            {
                level += .44f * mantle * Mathf.Sin(3.21f * level);
            }

            var progress = route.Progress(p);
            var margin = route.HalfWidth + .89f;
            if (p.Y > 8.49f && p.DistanceSquaredTo(route.Point(progress)) < margin * margin)
            {
                level = Mathf.Min(level, height * (1 - progress) - .39f);
            }

            return Mathf.Max(-.32f, ClearPlots(p, level - .013f, .43f));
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
                    var p = new Vector2(-17 + i * .81f, -13.11f + j * .79f)
                        + new Vector2(Variation(seed) - .5f, Variation(seed + .5f) - .5f) * .32f;
                    var point = At(p, Elevation(p));
                    var upper = previous[i];
                    if (i > 0 && j > 0 && Mathf.Max(Mathf.Max(upperLeft.Y, upper.Y), Mathf.Max(left.Y, point.Y)) > 0)
                    {
                        var steep = Mathf.Clamp(Mathf.Abs(point.Y - upperLeft.Y) / 1.6f, 0, 1);
                        var colour = ground.Shelf.Lerp(ground.Crag, steep).Darkened(.15f * Variation(seed + .27f));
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
            for (var i = 0; i < 30; i++)
            {
                var x = -12.3f + i * .85f;
                var ridge = Variation(i);
                for (var j = _marsh ? 2 : 0; j < (_marsh ? 4 : 8); j++)
                {
                    var seed = i * 9 + j;
                    var p = new Vector2(x + Variation(seed + .16f) - .5f, 9.24f + .76f * j + .39f * Variation(seed));
                    var radius = (.51f + .66f * Variation(seed + .44f)) * (1.08f - .079f * j);
                    var y = Elevation(p);
                    if (y < 0 || p.DistanceTo(route.Point(route.Progress(p))) < route.HalfWidth + .42f + radius)
                    {
                        continue;
                    }

                    var h = radius * (.52f + 1.55f * ridge);
                    var turf = route.Town is TownIds.Haven or TownIds.Sylvan or TownIds.Academy ? .86f : .31f;
                    var tint = ground.Crag.Lerp(ground.Shelf, turf * Variation(seed + .78f));
                    var cap = ClearPlots(p, Mathf.Min(height + .24f, y + h), radius + .37f);
                    if (cap > .12f)
                    {
                        _stone.Crag(p, radius, cap, tint, seed);
                    }
                }
            }

            // Large adjoining ribs keep the exposed flanks broken up when the player turns the camera.
            for (var i = 0; i < 38; i++)
            {
                var p = new Vector2((i % 2 == 0 ? 1 : -1) * (13.19f + Variation(i)), i / 2 - 8.46f);
                var width = .91f + .47f * Variation(i * 3);
                var y = Mathf.Min(height, Elevation(p) + height * .32f * Variation(i + .4f));
                var cap = ClearPlots(p, y, width + .37f);
                if (cap > .12f)
                {
                    _stone.Crag(p, width, cap, ground.Crag, i + 6, new Vector2(Mathf.Sign(p.X) * .75f, 0));
                }
            }
        }
    }

    private sealed class StoneSurface(Ground ground)
    {
        private readonly List<Vector3> _points = [];
        private readonly List<Vector3> _normals = [];
        private readonly List<Color> _paint = [];
        public Transform3D Frame { get; set; } = Transform3D.Identity;

        public void Append(ArrayMesh mesh)
        {
            using var arrays = new global::Godot.Collections.Array();
            arrays.Resize((int)Mesh.ArrayType.Max);
            arrays[(int)Mesh.ArrayType.Vertex] = _points.ToArray();
            arrays[(int)Mesh.ArrayType.Normal] = _normals.ToArray();
            arrays[(int)Mesh.ArrayType.Color] = _paint.ToArray();
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
            using var finish = TownGround.Rock();
            finish.SetShaderParameter("shelf", ground.Shelf);
            finish.SetShaderParameter("cover", ground.Cover);
            finish.SetShaderParameter("bedding", ground.Bedding);
            mesh.SurfaceSetMaterial(mesh.GetSurfaceCount() - 1, finish);
        }

        public void Triangle(Vector3 a, Vector3 b, Vector3 c, Color colour)
        {
            a = Frame * a;
            b = Frame * b;
            c = Frame * c;
            var normal = (c - a).Cross(b - a).Normalized();
            foreach (var point in (ReadOnlySpan<Vector3>)[a, b, c])
            {
                _points.Add(point);
                _normals.Add(normal);
                _paint.Add(colour);
            }
        }

        // A 7–16 m plot (typically 100–210 px wide at 1440p). Five bands of 24 points
        // and 24 crags total 1,224 triangles per hill, including its turf and broken rim.
        public void Knoll(float height, Vector2 half)
        {
            const int Sides = 24;
            var seed = Frame.Origin.X * 7.3f + Frame.Origin.Z;
            var spread = Mathf.Clamp(.33f + height * .27f, .51f, 2.8f) / Frame.Basis.X.Length();
            Span<Vector3> profile = stackalloc Vector3[5 * Sides];
            for (var i = 0; i < Sides; i++)
            {
                var axis = Vector2.FromAngle(i * Mathf.Tau / Sides);
                var ridge = Variation(i + seed);
                var cleft = Variation(i - seed * 1.33f);
                var run = spread * (.58f + .72f * ridge);
                // Follow rectangular foundations all the way to their corners. Stagger the
                // rock faces underneath and let the grassy lip project over shaded crevices.
                var edge = axis * half / Mathf.Max(Mathf.Abs(axis.X), Mathf.Abs(axis.Y));
                var rim = edge + axis * (.12f + .39f * cleft);
                profile[i] = At(rim + axis * run, -.28f);
                profile[i + Sides] = At(rim + axis * run * .62f, height * (.26f + .31f * ridge));
                profile[i + 2 * Sides] = At(rim - axis * .13f, height * (.69f + .11f * cleft));
                profile[i + 3 * Sides] = At(rim + axis * .11f, height - Mathf.Min(.41f, height * .15f));
                profile[i + 4 * Sides] = At(rim, height - .009f);
                var radius = Mathf.Min(.31f + .48f * cleft, height * .46f);
                var top = height * (.35f + .63f * ridge);
                var tint = ground.Crag.Lerp(ground.Shelf, .32f * cleft);
                Crag(rim + axis * run * .41f, radius, top, tint, i + (int)seed, axis * run * .64f);
            }

            Cap(profile, height);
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

            Cap(profile, height);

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

        private void Cap(ReadOnlySpan<Vector3> profile, float height)
        {
            var sides = profile.Length / 5;
            for (var i = 0; i < sides; i++)
            {
                var next = (i + 1) % sides;
                for (var j = 0; j < 4; j++)
                {
                    var a = profile[i + j * sides];
                    var b = profile[next + j * sides];
                    var c = profile[next + (j + 1) * sides];
                    var d = profile[i + (j + 1) * sides];
                    var tint = j switch
                    {
                        3 => ground.Shelf.Lightened(.11f * Variation(i)),
                        2 => ground.Crag.Lerp(ground.Shelf, .42f).Darkened(.23f),
                        _ => ground.Crag.Darkened(.26f * Variation(i)),
                    };
                    Triangle(a, b, c, tint);
                    Triangle(a, c, d, tint.Darkened(.053f));
                }

                Triangle(Vector3.Up * (height - .009f), profile[i + 4 * sides], profile[next + 4 * sides], ground.Shelf);
            }
        }

        public void Crag(Vector2 centre, float radius, float top, Color tint, int seed, Vector2 slope = default)
        {
            const int Sides = 6;
            // Fractured benches with a broad foot, a recessed joint and a broken cap.
            // Columnar basalt has less lateral drift and retains its hexagonal crown.
            var basalt = ground.Bedding == 0;
            var offset = Vector2.FromAngle(seed) * (basalt ? .05f : .23f) * radius;
            var high = At(centre + offset, top);
            var joint = .24f + .47f * Variation(seed + .39f);
            var cap = tint.Lerp(ground.Shelf, .29f + .68f * Variation(seed));
            Span<Vector3> corners = stackalloc Vector3[4 * Sides];
            for (var i = 0; i < Sides; i++)
            {
                var facet = Variation(seed + .41f * i);
                var ray = Vector2.FromAngle(i * Mathf.Tau / Sides + seed) * radius;
                ray *= basalt ? .78f + .11f * facet : .71f + .43f * facet;
                var split = top * (joint + .08f * facet);
                var shoulder = centre + offset + slope * (.63f * (1 - joint));
                corners[i] = At(centre + ray * 1.21f + slope, -.19f);
                corners[i + Sides] = At(shoulder + ray * 1.08f, split);
                corners[i + 2 * Sides] = At(shoulder + ray * (basalt ? .93f : .58f + .39f * facet),
                    split + top * (.04f + .09f * Variation(seed + i)));
                corners[i + 3 * Sides] = At(centre + offset + ray * (basalt ? .94f : .51f + .33f * facet),
                    top - Mathf.Min(top * .065f, radius * (.08f + .39f * Variation(seed - i))));
            }

            for (var i = 0; i < Sides; i++)
            {
                var next = (i + 1) % Sides;
                var face = tint.Darkened(.17f * Variation(seed + i));
                for (var ring = 0; ring < 3; ring++)
                {
                    var shade = ring switch { 0 => face.Darkened(.13f), 1 => face.Lerp(cap, .45f), _ => face };
                    var a = corners[i + ring * Sides];
                    var b = corners[next + ring * Sides];
                    var c = corners[next + (ring + 1) * Sides];
                    var d = corners[i + (ring + 1) * Sides];
                    Triangle(a, b, c, shade);
                    Triangle(a, c, d, shade.Lightened(.027f));
                }

                Triangle(high, corners[i + 3 * Sides], corners[next + 3 * Sides], cap);
            }
        }
    }
}
