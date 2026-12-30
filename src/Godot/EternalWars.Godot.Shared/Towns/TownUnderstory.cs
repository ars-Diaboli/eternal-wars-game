using EternalWars.Core.Domain.Towns;
using Godot;

namespace EternalWars.Godot.Shared.Towns;

/// <summary>
/// Low cover between the named plots. At 1440p a 0.4–3 m tussock fills about 6–24 px.
/// Use up to 36 triangles for a fan of bent blades, 5 for a flower and 30 for a 1–5 m
/// boulder. Two visible batches share a ceiling of 186k triangles per town and
/// the largest boulders use up to 6k additional shadow triangles.
/// </summary>
internal static class TownUnderstory
{
    private readonly record struct Habitat(string Rock, string Stem, string Tip, string Flower, int Seed, int RockBudget);

    public static Action<Node3D> Prepare(string town, TownLanes lanes)
    {
        var habitat = town switch
        {
            TownIds.Haven => new Habitat("928875", "586337", "c4c56e", "fff2ce", 47, 36_000),
            TownIds.Academy => new Habitat("949ba6", "656458", "c3cdd6", "e1f3ff", 29, 86_000),
            TownIds.Sylvan => new Habitat("767456", "3e612e", "a7cf5c", "edb4f2", 73, 31_000),
            TownIds.Stronghold => new Habitat("a36d42", "8b5825", "f7c874", "f08539", 93, 73_000),
            TownIds.Necropolis => new Habitat("696469", "463f3e", "968677", "b3bec3", 51, 79_000),
            TownIds.Dungeon => new Habitat("534866", "39304a", "955cbd", "e2a6ff", 65, 123_000),
            TownIds.Inferno => new Habitat("4a3834", "322421", "8c4732", "ff8534", 89, 154_000),
            _ => new Habitat("716a53", "3b5731", "afb855", "dabd82", 35, 29_000),
        };
        return new Cover(town, habitat, lanes).Scatter();
    }

    private sealed class Cover(string town, Habitat habitat, TownLanes lanes)
    {
        private readonly Color _stone = new(habitat.Rock);
        private readonly Color _stem = new(habitat.Stem);
        private readonly Color _tip = new(habitat.Tip);
        private readonly Color _bloom = new(habitat.Flower);
        private bool Mineral => town is TownIds.Inferno or TownIds.Dungeon;
        private bool Dry => town is TownIds.Necropolis or TownIds.Academy;
        private readonly Batch _rocks = new(habitat.RockBudget);
        private readonly Batch _leaves = new(186_000 - habitat.RockBudget);
        private readonly TownWoodland.Shadows _shadows = new(300);
        private readonly float _scree = habitat.RockBudget / 131000f;
        private uint _seed = (uint)habitat.Seed;

        // Local variation is stable on reopening the town and independent of play.
        private float Next()
        {
            _seed = unchecked(_seed * 1664525u + 1013904223u);
            return (_seed >> 8) * (1f / 16777216);
        }

        private float Signed() => 2 * Next() - 1;

        public Action<Node3D> Scatter()
        {
            // Concentrate detail towards the camera. The distant clumps have a broader
            // silhouette to keep the smaller leaves and flowers from sparkling.
            for (int i = 0; i < 1600 && (_rocks.Room >= 15 || _leaves.Room >= 40); i++)
            {
                float t = Next();
                float z = 26 - 357 * t * t;
                float half = 70 + (36 - z) * .37f;
                float x = 3 + Signed() * half;
                var banks = TownLanes.BanksAt(town, z);
                if (i % 7 == 0 && banks.Left > -250) x = banks.Left + 2 + Next() * 7;
                if (i % 11 == 0 && banks.Right < 250) x = banks.Right - 2 - Next() * 7;
                var p = new Vector2(x, z);
                if (!lanes.Clear(p, 1.65f)) continue;
                bool bank = Math.Min(x - banks.Left, banks.Right - x) < 11;
                Drift(p, .85f + 1.6f * t * t, bank);
            }

            var rocks = _rocks.Finish();
            var leaves = _leaves.Finish();
            var shadows = _shadows;
            return layout => Attach(layout, rocks, leaves, shadows);
        }

        private static void Attach(Node3D layout, Surface rocks, Surface leaves, TownWoodland.Shadows shadows)
        {
            using var rock = TownGround.Rock();
            using var brush = new StandardMaterial3D
            {
                VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true,
                CullMode = BaseMaterial3D.CullModeEnum.Disabled, Roughness = .96f,
            };
            rocks.AddTo(layout, rock, "Talus");
            leaves.AddTo(layout, brush, "Meadow");
            shadows.Attach(layout, "TalusShadows");
        }

        private void Drift(Vector2 centre, float scale, bool bank)
        {
            // Keep each patch coherent in species, colour and prevailing wind. Offset
            // the smaller daughter clumps along a bent spine with a tapered fringe.
            var axis = Vector2.FromAngle(Next() * Mathf.Tau);
            var side = axis.Orthogonal();
            float bend = Signed() * .52f;
            float length = scale * (5 + 13 * Next());
            float width = .17f + .38f * Next();
            bool scree = _rocks.Room >= 15 && (_leaves.Room < 40 || Next() < _scree);
            bool reeds = town == TownIds.SwampBestiary || (bank && town is TownIds.Haven or TownIds.Sylvan);
            bool flowering = !Dry && !Mineral && (reeds || Next() < .48f);
            var tint = _stem.Lerp(_tip, .36f * Next());
            var tips = tint.Lerp(_tip, .4f + .6f * Next());
            var wind = new Vector3(axis.X, 0, axis.Y) * (.13f + .24f * Next());
            float abundance = .7f + .65f * Next();
            for (int j = 0; j < 32; j++)
            {
                float along = Signed() * (.4f + .6f * Next());
                float across = bend * along * along + Signed() * width * Next();
                var p = centre + length * (along * axis + across * side);
                float size = scale * abundance * (1 - .63f * Mathf.Abs(along)) * (.56f + .62f * Next());
                if (scree && _rocks.Room >= 15 && (j % 3 != 2 || _leaves.Room < 40))
                {
                    float r = size * (j == 0 ? 1.55f : .28f + .55f * Next());
                    if (lanes.Clear(p, 1.25f * r + .62f)) Outcrop(p, r, j % 4 == 0);
                }
                else if (_leaves.Room >= 40 && lanes.Clear(p, 1.24f * size + .22f))
                {
                    Tuft(p, size, tint, tips, wind, reeds, flowering);
                }
            }
        }

        private void Tuft(Vector2 p, float size, Color tint, Color tips, Vector3 wind, bool reeds, bool flowering)
        {
            var root = new Vector3(p.X, lanes.Height(p.X, p.Y), p.Y);
            lanes.Shade(p, .58f + 1.28f * size);
            if ((Dry || town == TownIds.Stronghold) && Next() < .36f)
            {
                Thorn(root, size, tint, tips, wind);
                return;
            }
            var dark = tint.Darkened(.45f);
            float angle = Next() * Mathf.Tau;
            float height = size * (reeds ? 1.44f : Dry ? .58f : Mineral ? .68f : 1f);
            float width = town == TownIds.Sylvan ? .16f : Dry || reeds ? .072f : .105f;
            float spread = reeds ? .45f : .85f;
            int count = 7 + (int)(Next() * 5);
            for (int k = 0; k < count; k++)
            {
                angle += 2.4f;
                var dir = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                float outward = k / (float)count;
                var foot = root + dir * (.29f * outward * size) - Vector3.Up * (.14f * size);
                var edge = dir.Cross(Vector3.Up) * (size * width * (.72f + Next() * .52f));
                var reach = (spread * outward * dir + wind) * size;
                float h = height * (1.1f - .71f * outward + .19f * Signed());
                var middle = foot + .32f * reach + Vector3.Up * (.8f * h);
                var end = foot + reach + Vector3.Up * h;
                // Blades turn outwards from a darker upright core. The arched
                // tips receive more skylight than the lower, tightly packed stems.
                var normal = (dir + Vector3.Up * (.42f + .49f * outward)).Normalized();
                var tipNormal = (normal + Vector3.Up).Normalized();
                var colour = tint.Lerp(tips, .15f + .35f * Next());
                _leaves.Face(foot - edge * .48f, foot + edge * .48f, middle + edge, normal, dark, colour);
                _leaves.Face(middle + edge, middle - edge, foot - edge * .48f, normal, colour, dark);
                _leaves.Face(middle - edge, middle + edge, end, tipNormal, colour, tips);
                if (k == 0 && flowering && Next() < .68f) Flower(end, edge.Normalized(), size, reeds);
            }
        }

        // Woody scrub on the dry slopes. Each of the six crooked stems forks, with a
        // shorter dead spur below the fork and pale bark at the tips.
        private void Thorn(Vector3 root, float size, Color tint, Color tip, Vector3 wind)
        {
            var bark = _stone.Lerp(tint, .32f).Darkened(.32f);
            float angle = Next() * Mathf.Tau;
            for (int k = 0; k < 6; k++)
            {
                angle += 2.4f;
                var axis = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                var side = axis.Cross(Vector3.Up);
                var foot = root + size * (.16f * axis - .13f * Vector3.Up);
                float height = .47f + .38f * Next();
                var fork = foot + size * (.29f * axis + height * Vector3.Up + .52f * wind);
                var end = fork + size * (.36f * axis + .34f * Vector3.Up + wind);
                var edge = side * (.055f * size);
                var normal = (axis + .7f * Vector3.Up).Normalized();
                _leaves.Face(foot - edge, foot + edge, fork + .48f * edge, normal, bark, tint);
                _leaves.Face(fork + .48f * edge, fork - .48f * edge, foot - edge, normal, tint, bark);
                _leaves.Face(fork - .48f * edge, fork + .48f * edge, end, normal, tint, tip);
                var joint = foot.Lerp(fork, .66f);
                _leaves.Face(joint - edge, joint + edge, joint + size * (.34f * axis + .1f * wind), normal, bark, tint);
                _leaves.Face(fork - size * .05f * axis, fork + size * .05f * axis,
                    fork + size * (.26f * side + .31f * Vector3.Up + wind), normal, tint, tip);
            }
        }

        private void Flower(Vector3 head, Vector3 side, float size, bool reed)
        {
            // Face some of the seed head towards the horizon so it remains visible at
            // the shallow town camera angle. A reed instead carries a tapering spike.
            var colour = _bloom.Lerp(_tip, .34f * Next());
            var up = reed ? Vector3.Up : new Vector3(0, .8f, .6f);
            var across = up.Cross(side).Normalized();
            float r = size * (reed ? .078f : .19f);
            var point = head + up * (reed ? .39f : .07f) * size;
            for (int k = 0; k < 5; k++)
            {
                float a = k * (Mathf.Tau / 5), b = a + Mathf.Tau / 5;
                var left = head + r * (side * Mathf.Cos(a) + across * Mathf.Sin(a));
                var right = head + r * (side * Mathf.Cos(b) + across * Mathf.Sin(b));
                _leaves.Face(left, right, point, up, colour, _bloom);
            }
        }

        private void Outcrop(Vector2 p, float r, bool tall)
        {
            var centre = new Vector3(p.X, lanes.Height(p.X, p.Y), p.Y);
            bool crystal = town == TownIds.Dungeon && tall;
            bool basalt = town == TownIds.Inferno;
            float height = r * (.41f + .46f * Next()) * (crystal ? 3.2f : tall ? 1.43f : 1);
            var lean = new Vector3(.37f * Signed(), 0, .22f * Signed()) * r;
            var top = centre + lean + Vector3.Up * height;
            if (r > 1.1f || height > 1.6f)
                _shadows.Rock(centre, top, r, .8f, crystal ? .61f : basalt ? .12f : .38f);
            var colour = _stone.Lightened(.11f * Next());
            var cap = town switch
            {
                TownIds.Academy => new Color("d0deeb"),
                TownIds.Dungeon when crystal => _tip.Lerp(_bloom, .28f),
                TownIds.Inferno when tall => colour.Lerp(_tip, .3f),
                TownIds.Haven or TownIds.Sylvan or TownIds.SwampBestiary => colour.Lerp(_stem, Next() * .74f),
                _ => colour,
            };
            float phase = Next() * Mathf.Tau;
            lanes.Shade(p, 1 + r * 2.45f);
            int sides = r > 1 && _rocks.Room >= 30 ? 6 : 5;
            Span<Vector3> rim = stackalloc Vector3[6];
            Span<Vector3> belt = stackalloc Vector3[6];
            Span<Vector3> foot = stackalloc Vector3[6];
            for (int k = 0; k < sides; k++)
            {
                float a = phase + k * (Mathf.Tau / sides);
                var spoke = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a) * .8f) * r;
                var bottom = centre + spoke;
                bottom.Y = Math.Min(centre.Y, lanes.Height(bottom.X, bottom.Z)) - .18f;
                foot[k] = bottom;
                belt[k] = centre + .38f * lean + spoke * (.88f + Next() * .21f) + Vector3.Up * (height * .38f);
                float slope = basalt ? .89f : crystal ? .52f : .51f + Next() * .36f;
                rim[k] = centre + lean + spoke * (basalt ? .85f : .44f + Next() * .34f) + Vector3.Up * (height * slope);
            }
            for (int k = 0; k < sides; k++)
            {
                int n = (k + 1) % sides;
                var baseA = foot[k];
                var baseB = foot[n];
                if (sides == 6)
                {
                    var shade = colour.Darkened(.31f);
                    Face(baseA, baseB, belt[n], shade);
                    Face(baseA, belt[n], belt[k], shade);
                    baseA = belt[k];
                    baseB = belt[n];
                }
                var facet = crystal ? colour.Lerp(_tip, .38f + .47f * Next()) : colour;
                Face(baseA, baseB, rim[n], facet);
                Face(baseA, rim[n], rim[k], facet);
                Face(rim[k], rim[n], top, cap);
            }
        }

        private void Face(Vector3 a, Vector3 b, Vector3 c, Color tint)
        {
            _rocks.Face(a, b, c, (c - a).Cross(b - a).Normalized(), tint, tint);
        }
    }

    // Send each surface to Godot once. When a batch fills its budget we can submit the
    // backing arrays directly, avoiding a second allocation for each vertex stream.
    private sealed class Batch(int triangles)
    {
        private readonly Vector3[] _points = new Vector3[3 * triangles];
        private readonly Vector3[] _normals = new Vector3[3 * triangles];
        private readonly Color[] _colours = new Color[3 * triangles];
        private int _count;

        public int Room => (_points.Length - _count) / 3;

        public void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 normal, Color baseColour, Color tip)
        {
            _points[_count] = a;
            _points[_count + 1] = b;
            _points[_count + 2] = c;
            _normals[_count] = _normals[_count + 1] = _normals[_count + 2] = normal;
            _colours[_count] = _colours[_count + 1] = baseColour;
            _colours[_count + 2] = tip;
            _count += 3;
        }

        public Surface Finish() => Room == 0
            ? new Surface(_points, _normals, _colours)
            : new Surface(_points[.._count], _normals[.._count], _colours[.._count]);
    }

    private readonly record struct Surface(Vector3[] Points, Vector3[] Normals, Color[] Colours)
    {
        public void AddTo(Node3D layout, Material material, string name)
        {
            if (Points.Length == 0) return;
            using var mesh = new ArrayMesh();
            using var arrays = new global::Godot.Collections.Array();
            arrays.Resize((int)Mesh.ArrayType.Max);
            arrays[(int)Mesh.ArrayType.Vertex] = Points;
            arrays[(int)Mesh.ArrayType.Normal] = Normals;
            arrays[(int)Mesh.ArrayType.Color] = Colours;
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
            layout.AddChild(new MeshInstance3D
            {
                Name = name, Mesh = mesh, MaterialOverride = material,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            });
        }
    }
}
