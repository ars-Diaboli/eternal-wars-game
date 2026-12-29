using EternalWars.Core.Domain.Towns;
using Godot;

namespace EternalWars.Godot.Shared.Towns;

/// <summary>
/// Low cover between the named plots. At 1440p a foreground clump is 5–20 px high.
/// Fit 5–9 blades to 0.3–1.2 m and 15 faces to a 0.4–5 m boulder. Two shadowless batches,
/// capped at 38k triangles. The road mask exists only while the layout is being dressed.
/// </summary>
internal static class TownUnderstory
{
    private readonly record struct Habitat(string Rock, string Stem, string Tip, string Flower, int Seed);

    public static void Dress(Node3D layout, string town, TownLanes lanes)
    {
        var habitat = town switch
        {
            TownIds.Haven => new Habitat("928875", "586337", "c4c56e", "fff2c6", 47),
            TownIds.Academy => new Habitat("949ba6", "656458", "c3cdd6", "e1f3ff", 29),
            TownIds.Sylvan => new Habitat("767456", "3e612e", "a7cf5c", "edb4f2", 73),
            TownIds.Stronghold => new Habitat("a36d42", "8b5825", "f7c874", "f08539", 93),
            TownIds.Necropolis => new Habitat("696469", "463f3e", "968677", "b3bec3", 51),
            TownIds.Dungeon => new Habitat("534866", "39304a", "955cbd", "e2a6ff", 65),
            TownIds.Inferno => new Habitat("4a3834", "322421", "8c4732", "ff8534", 89),
            _ => new Habitat("716a53", "3b5731", "afb855", "dabd82", 35),
        };
        var stone = new Color(habitat.Rock);
        var stem = new Color(habitat.Stem);
        var tip = new Color(habitat.Tip);
        var bloom = new Color(habitat.Flower);
        var mineral = town is TownIds.Inferno or TownIds.Dungeon;
        var dry = town is TownIds.Necropolis or TownIds.Academy;
        uint seed = (uint)habitat.Seed;
        var rocks = new Batch(720 * 15);
        var leaves = new Batch(3000 * 9);

        // A few long drifts broken by patches of bare ground. Increase scale with
        // distance so the upper meadow reads as shrubs instead of sparkling points.
        int clumps = 0, stones = 0;
        for (int i = 0; i < 460; i++)
        {
            float t = Next();
            float z = 36 - 350 * t * t;
            float half = 70 + (36 - z) * .37f;
            var centre = new Vector2(3 + Signed() * half, z);
            if (!lanes.Clear(centre, 2)) continue;
            var axis = Vector2.FromAngle(Next() * Mathf.Tau);
            float scale = .8f + 1.55f * t * t;
            float length = scale * (3 + 9 * Next());
            bool scree = Next() < (mineral ? .73f : dry ? .42f : .23f);
            var tint = stem.Lerp(tip, Next() * .45f);
            for (int j = 0; j < 19; j++)
            {
                float along = Signed() * Next();
                var p = centre + length * (along * axis + Signed() * .25f * axis.Orthogonal());
                float size = scale * (1 - .6f * Mathf.Abs(along)) * (.4f + .8f * Next());
                if (scree && j < 9 && stones < 720)
                {
                    var r = size * (j == 0 ? 1.3f : .25f + .6f * Next());
                    if (!lanes.Clear(p, r + .7f)) continue;
                    Boulder(p, r);
                    stones++;
                }
                else if (clumps < 3000 && lanes.Clear(p, size * .6f))
                {
                    Tuft(p, size, tint);
                    clumps++;
                }
            }
        }

        using var rock = TownGround.Rock();
        using var brush = new StandardMaterial3D
        {
            VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled, Roughness = .96f,
        };
        rocks.AddTo(layout, rock, "Talus");
        leaves.AddTo(layout, brush, "Meadow");

        // Local variation is stable on reopening the town and independent of play.
        float Next()
        {
            seed = unchecked(seed * 1664525u + 1013904223u);
            return (seed >> 8) * (1f / 16777216);
        }

        float Signed() => 2 * Next() - 1;

        void Tuft(Vector2 p, float size, Color tint)
        {
            int count = 5 + (int)(Next() * 5);
            float angle = Next() * Mathf.Tau;
            var foot = new Vector3(p.X, -.04f, p.Y);
            float h = size * (dry ? .57f : mineral ? .8f : 1);
            var gradient = tint.Lerp(tip, .48f + Next() * .5f);
            lanes.Shade(p, .85f + size);
            for (int k = 0; k < count; k++)
            {
                angle += 2.4f;
                var dir = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                float outward = k / (float)count;
                var basePoint = foot + dir * (.38f * outward * size);
                var edge = dir.Cross(Vector3.Up) * (size * (mineral ? .21f : .1f));
                var end = basePoint + h * (Vector3.Up * (1.1f - .74f * outward + .17f * Signed()) + dir * (.48f * outward));
                leaves.Face(basePoint - edge, basePoint + edge, end, (Vector3.Up + dir * .4f).Normalized(),
                    tint.Darkened(.38f), k == 0 && Next() < .36f ? bloom : gradient);
            }
        }

        void Boulder(Vector2 p, float r)
        {
            var centre = new Vector3(p.X, 0, p.Y);
            float height = r * (.48f + Next() * (mineral ? 1.5f : .66f));
            var top = centre + new Vector3(.3f * Signed() * r, height, .2f * r);
            var colour = stone.Lightened(.11f * Next());
            var cap = town == TownIds.Academy ? new Color("d0deeb") : colour;
            float phase = Next() * Mathf.Tau;
            lanes.Shade(p, 1 + r * 2.45f);
            Span<Vector3> rim = stackalloc Vector3[5];
            Span<Vector3> foot = stackalloc Vector3[5];
            for (int k = 0; k < 5; k++)
            {
                float a = phase + k * (Mathf.Tau / 5);
                var spoke = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a) * .8f) * r;
                foot[k] = centre + spoke - Vector3.Up * .15f;
                rim[k] = centre + spoke * (.5f + Next() * .45f) + Vector3.Up * (height * (.35f + Next() * .5f));
            }
            for (int k = 0; k < 5; k++)
            {
                int n = (k + 1) % 5;
                Face(foot[k], foot[n], rim[n], colour);
                Face(foot[k], rim[n], rim[k], colour);
                Face(rim[k], rim[n], top, cap);
            }
        }

        void Face(Vector3 a, Vector3 b, Vector3 c, Color tint)
        {
            rocks.Face(a, b, c, (c - a).Cross(b - a).Normalized(), tint, tint);
        }
    }

    // Send each surface to Godot once, avoiding a native call per blade vertex.
    private sealed class Batch(int triangles)
    {
        private readonly List<Vector3> _points = new(3 * triangles);
        private readonly List<Vector3> _normals = new(3 * triangles);
        private readonly List<Color> _colours = new(3 * triangles);

        public void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 normal, Color baseColour, Color tip)
        {
            _points.Add(a);
            _points.Add(b);
            _points.Add(c);
            _normals.Add(normal);
            _normals.Add(normal);
            _normals.Add(normal);
            _colours.Add(baseColour);
            _colours.Add(baseColour);
            _colours.Add(tip);
        }

        public void AddTo(Node3D layout, Material material, string name)
        {
            if (_points.Count == 0) return;
            using var mesh = new ArrayMesh();
            using var arrays = new global::Godot.Collections.Array();
            arrays.Resize((int)Mesh.ArrayType.Max);
            arrays[(int)Mesh.ArrayType.Vertex] = _points.ToArray();
            arrays[(int)Mesh.ArrayType.Normal] = _normals.ToArray();
            arrays[(int)Mesh.ArrayType.Color] = _colours.ToArray();
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
            layout.AddChild(new MeshInstance3D
            {
                Name = name, Mesh = mesh, MaterialOverride = material,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            });
        }
    }
}
