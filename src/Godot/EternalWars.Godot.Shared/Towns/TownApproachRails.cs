using EternalWars.Core.Domain.Towns;
using Godot;

namespace EternalWars.Godot.Shared.Towns;

/// <summary>
/// Stone piers and open balustrades, fitted to the same bends as the keep road and hall stair.
/// At 2560 × 1440 the keep run spans roughly 40–300 × 140–240 px and the hall run 50–150 × 60–145 px.
/// Allow 85k triangles across the two runs, including their lamps. Keep the existing street
/// and trestle shadow casters. The smaller openwork receives shadows but casts none.
/// </summary>
internal sealed class TownApproachRails
{
    private readonly record struct Finish(string Shaft, string Rim, string Glazing);

    private readonly string _town;
    private readonly bool _hall;
    private readonly Color _shaft;
    private readonly Color _rim;
    private readonly Color _glass;
    private readonly Batch _work = new();
    private readonly Batch _lit;

    private TownApproachRails(string town, bool hall)
    {
        _town = town;
        _hall = hall;
        Finish finish = town switch
        {
            TownIds.Sylvan => new("604126", "c39d64", "ffdc76"),
            TownIds.Academy => new("adbccd", "cda669", "9cebff"),
            TownIds.Necropolis => new("484552", "837f7b", "7eefff"),
            TownIds.Dungeon => new("363047", "9986a1", "cb89ff"),
            TownIds.Inferno => new("553733", "ad6245", "ff641a"),
            TownIds.Stronghold => new("76492f", "d8b484", "ffac43"),
            TownIds.SwampBestiary => new("717754", "d1aa54", "53edd4"),
            _ => new("b8ad96", "dfb467", "ffe3a2"),
        };
        _shaft = new Color(finish.Shaft);
        _rim = new Color(finish.Rim);
        _glass = new Color(finish.Glazing);
        _lit = new Batch(town == TownIds.Dungeon ? 2 : 3);
    }

    internal static void Dress(Node3D plots, Transform3D bed, string town, float height, float half,
        Func<float, Vector2> centre, bool hall) => Prepare(bed, town, height, half, centre, hall)(plots);

    internal static Action<Node3D> Prepare(Transform3D bed, string town, float height, float half,
        Func<float, Vector2> centre, bool hall)
    {
        var railing = new TownApproachRails(town, hall);
        var bays = hall ? 6 : 12;
        var divisions = hall ? 6 : 10;
        // Interpolate on the actual curve even between adjacent arches. The posts
        // meet the beam ends as the road changes direction and the stair drops.
        for (var side = -1; side <= 1; side += 2)
        {
            Vector3 Edge(float station)
            {
                var t = station / bays;
                var forward = (centre(t + .001f) - centre(t - .001f)).Normalized();
                var point = centre(t) + new Vector2(forward.Y, -forward.X) * (side * (half + .13f));
                return new(point.X, (1 - t) * height, point.Y);
            }

            for (var i = 0; i <= bays; i++)
            {
                var start = Edge(i);
                var cross = (start - Edge(i + .01f)).Cross(Vector3.Up).Normalized() * side;
                var main = i == 0 || i == bays || (!hall && i % 4 == 0);
                railing.Pier(start, cross, main);
                if (i == bays) break;
                var previous = start;
                for (var j = 1; j <= divisions; j++)
                {
                    var next = Edge(i + (float)j / divisions);
                    railing.Bay(previous, next, j, divisions);
                    previous = next;
                }
            }
        }

        return plots => railing.Attach(plots, bed, height, half, centre);
    }

    private void Attach(Node3D plots, Transform3D bed, float height, float half, Func<float, Vector2> centre)
    {
        var name = _hall ? "Hall" : "Castle";
        using var stone = TownGround.Rock();
        _work.Attach(plots, bed, name + "Balustrade", stone);
        using var glazing = TownFinishes.Light(_town);
        var lamps = _lit.Attach(plots, bed, name + "Lanterns", glazing);
        // A pool on either side of each landing. Keep the centre of the
        // staircase in shadow so the lit steps remain legible from a distance.
        foreach (float t in new[] { 0f, 1f })
        {
            var landing = centre(t);
            var across = (centre(Mathf.Min(1, t + .01f)) - centre(Mathf.Max(0, t - .01f))).Normalized().Orthogonal();
            for (int side = -1; side <= 1; side += 2)
            {
                var place = landing + across * ((half - .54f) * side);
                var at = new Vector3(place.X, (1 - t) * height + (_hall ? 3.2f : 4.1f), place.Y);
                lamps.AddChild(TownFinishes.Spill(at, _glass, _hall ? 6.6f : 8.5f));
            }
        }
    }

    private bool Timber => _town is TownIds.Stronghold or TownIds.Sylvan;

    private void Pier(Vector3 at, Vector3 outward, bool main)
    {
        // A battered shoe bears against the outer side of the ramp. The outer
        // spur stays clear of the street, even on the narrow wooden bridges.
        float r = main ? .79f : .45f;
        var n = Timber ? 6 : 8;
        var rise = main ? (_hall ? 2.75f : 3.65f) : 1.67f;
        var shoe = at + outward * r * .34f;
        _work.Post(shoe, n, _shaft.Darkened(.26f),
            [(-1.95f, 1.45f * r), (-.47f, 1.26f * r), (-.23f, 1.36f * r), (.33f, 1.27f * r), (.52f, 1.08f * r)]);
        _work.Post(at, n, _shaft,
            [(-.71f, r), (.48f, r * 1.07f), (.66f, r * 1.13f), (.79f, r * .92f),
             (rise - .42f, r * .81f), (rise - .27f, r * 1.06f), (rise, r * 1.1f)]);
        _work.Post(at, n, _rim,
            [(rise - .26f, r * 1.12f), (rise - .15f, r * 1.19f), (rise - .07f, r * 1.15f)]);
        var crown = at + Vector3.Up * rise;
        if (!main)
        {
            var spire = _town is TownIds.Inferno or TownIds.Dungeon or TownIds.Necropolis;
            _work.Post(crown, n, _shaft.Lightened(.11f),
                [(0, .51f), (.15f, .52f), (.29f, .36f), (spire ? 1.15f : .48f, .07f)]);
            return;
        }

        // Chamfered ribs spring out of the larger bases to catch the capital.
        for (var i = 0; i < 4; i++)
        {
            var offset = new Vector3(Mathf.Cos(i * Mathf.Pi / 2), 0, Mathf.Sin(i * Mathf.Pi / 2));
            _work.Beam(at + offset * r + Vector3.Up * .48f,
                crown + offset * (.8f * r) + Vector3.Down * .21f, .19f, _shaft.Lightened(.18f));
        }

        if (_town is TownIds.Inferno or TownIds.Stronghold or TownIds.Necropolis)
        {
            Brazier(crown, outward);
        }
        else
        {
            Beacon(crown);
        }
    }

    private void Brazier(Vector3 at, Vector3 outward)
    {
        _work.Post(at, 10, _shaft.Darkened(.51f),
            [(0, .63f), (.17f, .61f), (.47f, 1.11f), (.74f, 1.17f), (.85f, .96f)]);
        _work.Post(at, 10, _rim, [(.62f, 1.19f), (.77f, 1.23f), (.83f, 1.18f)]);
        var flame = at + Vector3.Up * .79f;
        for (var i = -1; i <= 1; i++)
        {
            var tip = flame + outward * (.47f * i);
            var h = i == 0 ? 1.72f : 1.14f;
            _lit.Post(tip, 6, i == 0 ? _glass.Lightened(.32f) : _glass,
                [(0, .31f), (.41f, .38f), (h, .032f)], flame: true);
        }

        if (_town == TownIds.Stronghold)
        {
            // Paired horns on either side of the fire.
            var across = outward.Cross(Vector3.Up);
            for (var i = -1; i <= 1; i += 2)
            {
                var elbow = flame + across * (i * 1.39f);
                _work.Beam(at + across * (i * .53f), elbow, .27f, _rim);
                _work.Beam(elbow, elbow + Vector3.Up * 1.07f - across * (i * .24f), .19f, _rim.Lightened(.18f), .15f);
            }
        }
        else
        {
            var cage = _town == TownIds.Necropolis;
            for (var i = 0; i < 6; i++)
            {
                var ray = new Vector3(Mathf.Sin(i * Mathf.Tau / 6), 0, Mathf.Cos(i * Mathf.Tau / 6));
                var elbow = flame + ray * 1.19f + Vector3.Up * 1.16f;
                _work.Beam(at + ray * .86f, elbow, .19f, _shaft, cage ? .81f : .12f);
                if (cage) _work.Beam(elbow, flame + Vector3.Up * 2.71f, .15f, _shaft, .24f);
            }
        }
    }

    private void Beacon(Vector3 at)
    {
        if (_town == TownIds.Dungeon)
        {
            _lit.Post(at, 6, _glass, [(0, .3f), (.85f, .65f), (1.7f, .47f), (3.4f, .02f)]);
            for (var i = 0; i < 6; i++)
            {
                var ray = new Vector3(Mathf.Sin(i * Mathf.Tau / 6), 0, Mathf.Cos(i * Mathf.Tau / 6));
                _work.Beam(at + ray * .51f, at + ray * .97f + Vector3.Up * 1.85f, .23f, _rim, .13f);
            }
            return;
        }

        // Armillary rings above the Academy, tall cedar caps in Sylvan, gilded lotus buds in the marsh.
        if (_town == TownIds.Academy)
        {
            var centre = at + Vector3.Up * 1.18f;
            _lit.Post(centre, 8, _glass, [(-.59f, .21f), (-.19f, .54f), (.19f, .54f), (.59f, .21f)]);
            var tilt = new Vector3(.3f, 0, .954f);
            for (var i = 0; i < 12; i++)
            {
                var angle = i * Mathf.Tau / 12;
                var next = (i + 1) * Mathf.Tau / 12;
                var a = Vector3.Up * Mathf.Cos(angle);
                var b = Vector3.Up * Mathf.Cos(next);
                foreach (var ray in (ReadOnlySpan<Vector3>)[Vector3.Right, tilt])
                {
                    _work.Beam(centre + (a + ray * Mathf.Sin(angle)) * 1.16f,
                        centre + (b + ray * Mathf.Sin(next)) * 1.16f, .107f, _rim);
                }
            }
            _work.Post(at, 6, _rim, [(0, .23f), (.28f, .13f), (.63f, .21f)]);
            return;
        }

        var y = _town switch { TownIds.Sylvan => 2.34f, TownIds.SwampBestiary => .93f, _ => 1.42f };
        _lit.Post(at, 8, _glass, [(0, .38f), (.32f, .58f), (y * .76f, .59f), (y, .41f)]);
        for (var i = 0; i < 4; i++)
        {
            var ray = new Vector3(Mathf.Sin(i * Mathf.Pi / 2), 0, Mathf.Cos(i * Mathf.Pi / 2));
            _work.Beam(at + ray * .57f, at + ray * .62f + Vector3.Up * y, .125f, _rim);
            if (_town == TownIds.SwampBestiary)
            {
                var petal = at + ray * 1.19f + Vector3.Up * .74f;
                _work.Beam(at + ray * .63f, petal, .24f, _rim);
                _work.Beam(petal, at + ray * 1.39f + Vector3.Up * 1.93f, .24f, _rim.Lightened(.11f), .09f);
            }
        }
        var lid = at + Vector3.Up * y;
        var round = _town == TownIds.SwampBestiary;
        _work.Post(lid, 8, round ? _rim : _shaft.Darkened(.48f),
            [(0, .92f), (.18f, .97f), (.39f, .74f), (.81f, round ? .61f : .38f), (1.21f, .11f)]);
        _work.Post(lid, 6, _rim, [(1.13f, .16f), (1.41f, .21f), (1.87f, .014f)]);
    }

    private void Bay(Vector3 a, Vector3 b, int i, int count)
    {
        var up = Vector3.Up;
        var wood = Timber;
        var dark = _shaft.Darkened(.37f);
        var t = (i - 1f) / count;
        var u = (float)i / count;
        float Rail(float x) => wood ? 1.57f - .43f * Mathf.Sin(Mathf.Pi * x) : 1.44f;
        _work.Beam(a - up * .22f, b - up * .22f, .36f, dark);
        _work.Beam(a + up * .26f, b + up * .26f, .29f, _shaft);
        _work.Beam(a + up * Rail(t), b + up * Rail(u), wood ? .11f : .23f, wood ? _rim : _shaft.Lightened(.18f));
        if (wood)
        {
            var root = a + up * .09f;
            _work.Beam(root, b + up * Rail(u), .13f, _shaft);
            _work.Beam(root + up * Rail(t), b + up * .08f, .12f, _shaft.Lightened(.16f));
            // Diagonal braces bear the weight of the wooden deck.
            _work.Beam(a - up * 1.62f, b - up * .26f, .19f, dark);
            _work.Post(a, 6, _shaft, [(-1.87f, .22f), (.25f, .2f), (Rail(t) + .18f, .18f)]);
            _work.Post(a, 6, _rim, [(Rail(t) - .07f, .215f), (Rail(t) + .11f, .22f)]);
        }
        else
        {
            // Offset cap joints and tapered balusters. The hanging curve below
            // the tread carries the line of thrust to the piers at either end.
            float Arch(float x) => -1.93f + 1.55f * Mathf.Sin(Mathf.Pi * x);
            _work.Beam(a + up * Arch(t), b + up * Arch(u), .23f, _shaft);
            _work.Post((a + b) * .5f, 6, _shaft,
                [(.19f, .27f), (.56f, .24f), (.76f, .14f), (1.02f, .18f), (1.18f, .26f), (1.44f, .21f)]);
        }
    }

    // Faceted courses, with one cap per end and shared corners within each face.
    // Two batches keep the shaded stone separate from the lantern glass.
    private sealed class Batch(int lightTile = 0)
    {
        private readonly List<Vector3> _points = [];
        private readonly List<Vector3> _normals = [];
        private readonly List<Color> _paint = [];
        private readonly List<int> _indices = [];
        private readonly List<Vector2>? _lightUv = lightTile == 0 ? null : [];

        public void Beam(Vector3 a, Vector3 b, float radius, Color colour, float taper = 1)
        {
            var axis = (b - a).Normalized();
            var across = axis.Cross(Mathf.Abs(axis.Y) > .95f ? Vector3.Right : Vector3.Up).Normalized();
            var along = across.Cross(axis);
            var u = across * radius;
            var v = along * radius;
            Span<Vector3> lower = [a + u + v, a - u + v, a - u - v, a + u - v];
            Span<Vector3> upper = [b + (u + v) * taper, b + (v - u) * taper, b - (u + v) * taper, b + (u - v) * taper];
            Course(lower, upper, colour);
            Cap(lower, -axis, colour, reverse: true);
            Cap(upper, axis, colour, reverse: false);
        }

        public void Post(Vector3 at, int n, Color colour, ReadOnlySpan<(float Height, float Radius)> profile, bool flame = false)
        {
            Span<Vector3> rays = stackalloc Vector3[n];
            Span<Vector3> bottom = stackalloc Vector3[n];
            Span<Vector3> top = stackalloc Vector3[n];
            for (var i = 0; i < n; i++)
            {
                var angle = (i + .5f) * Mathf.Tau / n;
                rays[i] = new(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                bottom[i] = at + rays[i] * profile[0].Radius + Vector3.Up * profile[0].Height;
            }

            Cap(bottom, Vector3.Down, colour.Darkened(.29f), reverse: true);
            for (var j = 1; j < profile.Length; j++)
            {
                for (var i = 0; i < n; i++)
                {
                    top[i] = at + rays[i] * profile[j].Radius + Vector3.Up * profile[j].Height;
                }
                Course(bottom, top, colour);
                top.CopyTo(bottom);
            }

            Cap(top, Vector3.Up, colour.Lightened(.11f), reverse: false);
            if (_lightUv is null) return;
            // Same source-local tiles as the building glass. Keep all lamps in one batch.
            float seed = Mathf.PosMod(Mathf.FloorToInt(at.X * 5 + at.Z * 3), 16);
            float height = profile[^1].Height - profile[0].Height;
            for (int i = _lightUv.Count; i < _points.Count; i++)
            {
                float v = (_points[i].Y - at.Y - profile[0].Height) / height;
                _lightUv.Add(new Vector2(flame ? 1.5f : lightTile + .5f, seed + .0625f + v * .875f));
            }
        }

        private void Course(ReadOnlySpan<Vector3> a, ReadOnlySpan<Vector3> b, Color colour)
        {
            for (var i = 0; i < a.Length; i++)
            {
                var j = (i + 1) % a.Length;
                var normal = (b[i] - a[i]).Cross(a[j] - a[i]).Normalized();
                var tint = normal.Y < -.25f ? colour.Darkened(.31f) : colour;
                var k = _points.Count;
                Vertex(a[i], normal, tint);
                Vertex(a[j], normal, tint);
                Vertex(b[j], normal, tint);
                Vertex(b[i], normal, tint);
                Triangle(k, k + 1, k + 2);
                Triangle(k, k + 2, k + 3);
            }
        }

        private void Cap(ReadOnlySpan<Vector3> ring, Vector3 normal, Color colour, bool reverse)
        {
            var k = _points.Count;
            for (var i = 0; i < ring.Length; i++)
            {
                Vertex(ring[reverse ? ring.Length - 1 - i : i], normal, colour);
                if (i > 1) Triangle(k, k + i - 1, k + i);
            }
        }

        private void Vertex(Vector3 point, Vector3 normal, Color colour)
        {
            _points.Add(point);
            _normals.Add(normal);
            _paint.Add(colour);
        }

        private void Triangle(int a, int b, int c)
        {
            _indices.Add(a);
            _indices.Add(b);
            _indices.Add(c);
        }

        public MeshInstance3D Attach(Node3D plots, Transform3D bed, string name, Material material)
        {
            using var mesh = new ArrayMesh();
            using var arrays = new global::Godot.Collections.Array();
            arrays.Resize((int)Mesh.ArrayType.Max);
            arrays[(int)Mesh.ArrayType.Vertex] = _points.ToArray();
            arrays[(int)Mesh.ArrayType.Normal] = _normals.ToArray();
            arrays[(int)Mesh.ArrayType.Color] = _paint.ToArray();
            if (_lightUv != null) arrays[(int)Mesh.ArrayType.TexUV] = _lightUv.ToArray();
            arrays[(int)Mesh.ArrayType.Index] = _indices.ToArray();
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
            mesh.SurfaceSetMaterial(0, material);
            var node = new MeshInstance3D
            {
                Name = name, Transform = bed, Mesh = mesh,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            };
            plots.AddChild(node);
            return node;
        }
    }
}
