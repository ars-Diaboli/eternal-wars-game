using EternalWars.Core.Domain.Towns;
using Godot;

namespace EternalWars.Godot.Shared.Towns;

internal static partial class TownApproach
{
    // One contiguous terrain batch. At 1440p the keep and its foothills span about
    // 950 × 380 px. Allow 225k triangles across all terraces, both stair banks and talus.
    private sealed class Terraces
    {
        private readonly record struct Site(Vector2 Centre, Vector2 Right, Vector2 Front, Vector2 Half, float Height)
        {
            public Vector2 Local(Vector2 point) => new((point - Centre).Dot(Right), (point - Centre).Dot(Front));
            public Vector2 World(Vector2 point) => Centre + Right * point.X + Front * point.Y;
        }

        private readonly Ground _ground;
        private readonly Route _route;
        private readonly Transform3D _bed;
        private readonly Transform3D _inverse;
        private readonly float _height;
        private readonly List<Site> _sites = [];
        private readonly List<(Site Site, string Name)> _raised = [];
        private readonly Site _hall;

        public Terraces(Node3D plots, Ground ground, Transform3D bed, Route route, float height)
        {
            _ground = ground;
            _route = route;
            _bed = bed;
            _inverse = bed.AffineInverse();
            _height = height;
            foreach (var marker in plots.GetChildren().OfType<Marker3D>())
            {
                var name = marker.Name.ToString();
                if (name == "plot_shell-wall") continue;
                bool raised = marker.Position.Y > .5f && name.StartsWith(TownOverview.PlotNodePrefix, StringComparison.Ordinal);
                bool sized = marker.HasMeta("size");
                if (!sized && !raised) continue;
                var site = Bounds(marker);
                if (raised) _raised.Add((site, name));
                if (!sized) continue;
                _sites.Add(site);
                if (name == "plot_town-hall")
                {
                    _hall = site;
                }
            }
        }

        private static Vector2 Horizontal(Vector3 point) => new(point.X, point.Z);

        private static Site Bounds(Marker3D marker)
        {
            var size = (Vector3)marker.GetMeta("size", new Vector3(6.8f, 0, 6.8f));
            return new(Horizontal(marker.Position), Horizontal(marker.Basis.X).Normalized(),
                Horizontal(marker.Basis.Z).Normalized(), Horizontal(size * marker.Scale) * .5f, marker.Position.Y);
        }

        public Surface Build()
        {
            // Each plot only reads the site's bounds. Collect the independent
            // batches in marker order, retaining the original single surface.
            var parts = new StoneSurface[_raised.Count];
            Parallel.For(0, parts.Length, new ParallelOptions { MaxDegreeOfParallelism = 3 }, i =>
            {
                var (site, name) = _raised[i];
                var stone = new StoneSurface(_ground);
                Raise(stone, site, name);
                parts[i] = stone;
            });
            return StoneSurface.Combine(parts);
        }

        // Cut the shared surface around lower foundations and both paths. The margin is the
        // actual radius of any projecting outcrop, in metres regardless of its plot scale.
        private float Limit(Vector2 point, float level, float margin)
        {
            foreach (var site in _sites)
            {
                if (site.Height >= level)
                {
                    continue;
                }
                var gap = site.Local(point).Abs() - site.Half;
                level = Mathf.Min(level, site.Height - .22f + 1.8f * Mathf.Max(0, Mathf.Max(gap.X, gap.Y) - margin - .7f));
            }
            var p = Horizontal(_inverse * At(point, 0));
            if (p.Y + margin * _route.Metre >= _route.Point(0).Y - .5f && p.Y <= _route.Point(1).Y + 1)
            {
                var t = _route.Progress(p);
                var edge = (Mathf.Abs(p.X - _route.Point(t).X) - _route.HalfWidth) / _route.Metre;
                level = Mathf.Min(level, _height * (1 - t) - .55f + Mathf.Max(0, edge - margin) * 1.6f);
            }
            var hall = _hall.Local(point);
            var run = hall.Y - _hall.Half.Y - 4;
            if (run > -5 && run < 2 * _hall.Height + 4)
            {
                var tread = _hall.Height - .5f * Mathf.Max(0, run);
                level = Mathf.Min(level, tread - .28f + Mathf.Max(0, Mathf.Abs(hall.X) - 5 - margin) * 1.6f);
            }
            return level;
        }

        // Follow the rectangular building line only at the crown. The foot spreads as an uneven fan,
        // with long spurs separated by gullies and an intermittent middle shelf.
        private void Raise(StoneSurface stone, Site site, string name)
        {
            var summit = Support(name) is not null;
            var fort = name == "plot_fort";
            var hall = name == "plot_town-hall";
            var count = fort ? 188 : hall ? 124 : site.Height > 12 ? 92 : 52;
            var seed = Mathf.RoundToInt(site.Centre.X * 13 + site.Centre.Y * 7);
            var spread = (2.6f + site.Height * (summit ? 1.55f : 1.26f)) * (_ground.Bedding == 0 ? .81f : 1);
            Span<Vector3> prev = stackalloc Vector3[Profile.Length];
            Span<Vector3> next = stackalloc Vector3[Profile.Length];
            for (var i = 0; i <= count; i++)
            {
                var k = i % count;
                var side = k * 4 / count;
                var u = 8f * k / count - 2 * side - 1;
                var ray = side switch
                {
                    0 => new Vector2(1, u),
                    1 => new Vector2(-u, 1),
                    2 => new Vector2(-1, -u),
                    _ => new Vector2(u, -1),
                };
                var normal = (site.Right * ray.X + site.Front * ray.Y).Normalized();
                var rim = site.World(ray * site.Half);
                var angle = k * Mathf.Tau / count;
                var lobe = .26f * Mathf.Cos(3 * angle + seed) + .18f * Mathf.Sin(7 * angle - seed)
                    + .11f * Mathf.Cos(13 * angle + seed);
                var run = spread * (.93f + lobe + .26f * Variation(k + seed));
                // Leave the opening in front of the Bestiary's arcade clear.
                if (fort && _route.Town == TownIds.SwampBestiary && side == 1)
                {
                    run *= .15f;
                }
                Slice(next, rim, normal, run, site.Height, k + seed, lobe);
                if (i > 0)
                {
                    // The castle has its own continuous stone foundation under the courtyard.
                    if (!fort)
                    {
                        stone.Triangle(At(site.Centre, site.Height - .013f), prev[0], next[0], _ground.Shelf);
                    }
                    Stitch(stone, prev, next, k + seed, false);
                }
                if (i < count)
                {
                    Breaks(stone, next, normal, run, k + seed);
                }
                next.CopyTo(prev);
            }
            if (fort || hall)
            {
                Banks(stone, site, fort, seed);
            }
        }

        // Distance and fall as fractions of the local run and rise. Tightly clustered
        // samples mark the scarp lips. The last three spread into an alluvial apron.
        private static ReadOnlySpan<float> Profile =>
            [0, .055f, .09f, .14f, .18f, .29f, .36f, .41f, .45f, .54f, .66f, .78f, .93f, 1.06f];
        private static ReadOnlySpan<float> Fall =>
            [0, .004f, .036f, .21f, .31f, .34f, .39f, .57f, .66f, .73f, .79f, .91f, .985f, 1.06f];

        private void Slice(Span<Vector3> slice, Vector2 start, Vector2 direction, float reach, float height, int n, float drift)
        {
            for (var j = 0; j < slice.Length; j++)
            {
                var f = Profile[j];
                var shift = .024f * Variation(n * 7 + j);
                var point = start + direction * (reach * (j == 0 ? 0 : f + shift));
                var fracture = .083f * (Variation(n * 3 - j) - .5f);
                var drop = Fall[j] + (drift * .45f + fracture) * Mathf.Sin(Mathf.Pi * Fall[j]);
                var level = height * (1 - drop) - .013f;
                var y = j == 0 ? level : j == slice.Length - 1 ? -.34f : Limit(point, level, .64f);
                slice[j] = At(point, Mathf.Max(-.34f, y));
            }
        }

        private void Stitch(StoneSurface stone, ReadOnlySpan<Vector3> a, ReadOnlySpan<Vector3> b, int seed, bool reverse)
        {
            for (var j = 1; j < a.Length; j++)
            {
                var shelf = j is 1 or 2 or 5 or 6 or 12 or 13;
                var tint = _ground.Crag.Lerp(_ground.Shelf, shelf ? .69f : .07f);
                var shade = tint.Darkened(.04f + .18f * Variation(seed * 7 + j));
                var p = a[j - 1];
                var q = a[j];
                var r = b[j];
                var s = b[j - 1];
                stone.Triangle(p, reverse ? s : q, r, shade);
                stone.Triangle(p, r, reverse ? q : s, tint);
            }
        }

        private void Breaks(StoneSurface stone, ReadOnlySpan<Vector3> slice, Vector2 outward, float reach, int seed)
        {
            // Alternating buttresses break up the main cliff. A smaller stone is carried downslope
            // along the same fracture line into the talus. Root each below the local surface.
            var stones = reach > 19 ? 4 : 2;
            for (var i = 0; i < stones; i++)
            {
                var n = seed * 2 + i + (i >= 2 ? 713 : 0);
                var j = (i switch { 0 => 2, 1 => 8, 2 => 4, _ => 6 }) + Mathf.FloorToInt(4.99f * Variation(n + .12f));
                var radius = Mathf.Clamp(reach * (.047f + .077f * Variation(n + .44f)), .43f, 5.2f);
                if (i is 1 or 3)
                {
                    radius *= .58f;
                }
                var point = Horizontal(slice[j]);
                // Tilt the broken middle shelf across the radial fracture pattern.
                if (i >= 2) point += outward.Orthogonal() * radius * (Variation(n) - .5f);
                var lift = (i == 2 ? .88f : .39f) + .59f * Variation(n + .81f);
                var cap = Limit(point, slice[j].Y + radius * lift, radius * 1.43f);
                if (cap > .14f)
                {
                    var tint = _ground.Crag.Lerp(_ground.Shelf, .23f * Variation(n));
                    var fall = Mathf.Min(cap + .27f, radius * (1.3f + 2.45f * Variation(n + .3f)));
                    stone.Crag(point, radius, cap - fall, cap, tint, n, outward * (radius * .69f));
                }
            }
        }

        // Build lateral cuts in the same cross-sections as the road. They merge the masonry into
        // the surrounding bedrock while keeping the open trestle beneath Sylvan's wooden bridge.
        private void Banks(StoneSurface stone, Site site, bool fort, int seed)
        {
            if (fort && _route.Town == TownIds.Sylvan)
            {
                return;
            }
            var count = fort ? 74 : 40;
            var edge = fort ? _route.HalfWidth / _route.Metre : 4.65f;
            Span<Vector3> prev = stackalloc Vector3[Profile.Length];
            Span<Vector3> next = stackalloc Vector3[Profile.Length];
            for (var side = -1; side <= 1; side += 2)
            {
                var outward = site.Right * side;
                for (var i = 0; i <= count; i++)
                {
                    var t = (float)i / count;
                    var centre = fort ? Horizontal(_bed * At(_route.Point(t), 0)) :
                        site.World(new Vector2(0, site.Half.Y + 4 + t * 2 * site.Height));
                    var start = centre + outward * (edge - .47f);
                    var y = (1 - t) * site.Height - .33f;
                    var n = seed + i + 79 * side;
                    var lobe = .21f * Mathf.Cos(11 * t + side) + .09f * Mathf.Sin(26 * t + seed);
                    var run = 2.4f + y * (1.01f + lobe + .22f * Variation(n));
                    Slice(next, start, outward, run, y, n, lobe);
                    if (i > 0)
                    {
                        Stitch(stone, prev, next, n, side < 0);
                        Breaks(stone, next, outward, run, n);
                    }
                    next.CopyTo(prev);
                }
            }
        }
    }
}
