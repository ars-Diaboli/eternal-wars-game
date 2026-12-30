using EternalWars.Core.Domain.Towns;
using EternalWars.Godot.Shared.Map;
using Godot;

namespace EternalWars.Godot.Shared.Towns;

/// <summary>
/// At 1440p allow 28k triangles for the 900 × 170 px ridges, 49k for the
/// 400 × 320 px rocky shore and 18k for the 200 × 140 px glacier.
/// The groups share one surface. Allow up to 153k for 51 spruces.
/// </summary>
internal static class TownLakeside
{
    public static void Dress(Node3D layout, string townType, SceneryModels models, TownLanes lanes)
    {
        if (townType is not (TownIds.Haven or TownIds.Academy)) return;
        var winter = townType == TownIds.Academy;
        var stone = new Stone();
        Skyline(stone, winter);
        Shore(stone, winter);
        if (winter) Icefall(stone);
        else Landing(layout);
        using var finish = TownGround.Rock();
        finish.SetShaderParameter("shelf", new Color(winter ? "c4d2e0" : "798645"));
        finish.SetShaderParameter("cover", winter ? .53f : .38f);
        finish.SetShaderParameter("bedding", .72f);
        stone.Add(layout, "Lakeside", finish);
        Groves(layout, models, winter, lanes);
    }

    private static void Groves(Node3D layout, SceneryModels models, bool winter, TownLanes lanes)
    {
        if (models.BattleProp("tree_engelmann_spruce") is not { } trees) return;
        if (winter) trees = models.SnowCovered(trees);
        var places = new List<Transform3D>();
        void Pine(float x, float z, float height)
        {
            if (!winter && x >= 40 && z > -300) x += 25;
            var foot = new Vector3(x, -.14f, z);
            foot.X = Mathf.Max(foot.X, Bank(foot.Z, winter) + 1.5f);
            foot.Y += lanes.Height(foot.X, foot.Z);
            places.Add(TownWoodland.Place(trees, foot, height * .48f, height, x + z));
        }

        // Two sheltered groves in the hollows between the rear ridges.
        Pine(-61, -382, 24);
        Pine(-51, -386, 31);
        Pine(-73, -379, 17);
        Pine(-49, -375, 19);
        Pine(29, -395, 21);
        Pine(39, -389, 32);
        Pine(47, -390, 26);
        Pine(44, -381, 15);
        // Keep the near stands low where they frame the foot of the approach.
        Pine(43, 42, 4);
        Pine(47, 39, 6);
        Pine(40, 45, 3);
        Pine(52, 34, 5);
        Pine(61, 25, 6);
        Pine(66, 24, 9);
        Pine(60, 30, 4);
        Pine(71, 3, 10);
        Pine(106, -64, 17);
        Pine(72, 10, 7);
        Pine(67, 13, 5);
        Pine(116, -94, 18);
        Pine(139, -153, 24);
        Pine(87, -46, 11);
        Pine(122, -114, 22);
        Pine(128, -126, 28);
        Pine(130, -137, 16);
        Pine(164, -203, 30);
        Pine(156, -193, 21);
        Pine(189, -268, 27);
        Pine(198, -282, 32);

        // Place the coastal stands inland from the same bank used for roads.
        void ShorePine(float z, float inland, float height) => Pine(Bank(z, winter) + inland, z, height);
        if (winter)
        {
            ShorePine(-260, 5, 19);
            ShorePine(-252, 8, 24);
            ShorePine(-246, 4, 13);
            // Keep the Dwarf entrance visible from the far side of the ice.
            ShorePine(-141, 5, 9);
            ShorePine(-132, 6, 6);
            ShorePine(-124, 4, 8);
            ShorePine(-68, 4, 12);
            ShorePine(-61, 5, 10);
            ShorePine(-55, 3, 7);
            ShorePine(-29, 7, 9);
            ShorePine(-24, 3, 6);
        }
        else
        {
            ShorePine(-349, 5, 21);
            ShorePine(-355, 5, 32);
            ShorePine(-283, 5, 19);
            ShorePine(-272, 8, 14);
            ShorePine(-244, 4, 25);
            ShorePine(-252, 8, 19);
            ShorePine(-170, 5, 13);
            ShorePine(-163, 3, 9);
            ShorePine(-72, 4, 12);
            ShorePine(-65, 8, 15);
            ShorePine(-59, 5, 9);
            ShorePine(-45, 4, 5);
        }

        // Slender silhouettes above the shoulders of the inlet, below the Griffin and Dwarf doors.
        ShorePine(-317, 6, 25);
        ShorePine(-310, 5, 18);
        ShorePine(-301, 3, 26);
        ShorePine(-296, 5, 14);
        ShorePine(-236, 5, 19);
        ShorePine(-232, 4, 17);
        ShorePine(-228, 6, 9);
        ShorePine(-107, 3, 8);
        ShorePine(-104, 4, 6);
        TownWoodland.Plant(layout, trees, places);
    }

    // Let the painted mountains show through the two saddles behind the spires.
    private static void Skyline(Stone surface, bool winter)
    {
        ReadOnlySpan<(float X, float Z, float Width, float Height)> spurs =
        [
            (-194, -369, 45, 27), (-148, -381, 46, 46), (-113, -393, 40, 31),
            (-68, -404, 58, 38), (-29, -412, 41, 22), (21, -402, 50, 29),
            (77, -398, 51, 42), (125, -389, 58, 54), (182, -374, 66, 38),
        ];
        var rock = new Color(winter ? "74879c" : "515e56");
        var cap = new Color(winter ? "dfeaf2" : "617041");
        foreach (var (x, z, width, height) in spurs)
        {
            for (var i = 0; i < 21; i++)
            {
                var seed = x + i * 19;
                var along = i % 7 / 3f - 1;
                var step = i / 7;
                var radius = width * (.18f + .16f * Noise(seed)) * (1 - .2f * step);
                var crest = height * (1 - .53f * Mathf.Abs(along) - .2f * step);
                var centre = new Vector2(x + width * along + 3 * Noise(seed), z + 8 * step + 3 * Noise(seed + 1));
                var summit = crest * (.38f + .36f * Noise(seed + 2));
                var top = cap.Lerp(rock, .38f * Noise(seed + 3));
                Crag(surface, centre, radius, summit, rock, top, seed);
                // A broken skirt of rubble at the foot of the large plates.
                var toe = centre + new Vector2(.37f, .85f) * radius;
                Crag(surface, toe, radius * .55f, summit * .47f, rock, top, seed + 7);
            }
        }
    }

    // Follow the smooth component of the bank in town_ground.gdshader. Scatter either
    // side of its gravel and wave displacement, leaving stretches of clear shallows.
    // The lanes stop two metres inland.
    private static float Bank(float z, bool winter) => TownLanes.BanksAt(winter ? TownIds.Academy : TownIds.Haven, z).Left - 2;

    private static void Shore(Stone surface, bool winter)
    {
        var rock = new Color(winter ? "7494ab" : "756e5e");
        var top = new Color(winter ? "dceef4" : "939557");
        // Keep the landing clear, then pick up the shore again at the foreground bend.
        for (var i = -7; i < 60; i++)
        {
            var z = i < 0 ? 31 - i * 2.5f : 4 - i * (3.3f + .043f * i);
            if (!winter && z > -7 && z < .1f) continue;
            var size = .61f + (2.87f + .034f * i) * Noise(i) * Noise(i + 8);
            if (i < 0) size *= .72f;
            else if (winter && z > -30) size *= .37f;
            var centre = new Vector2(Bank(z, winter) - .6f, z);
            // Low reefs extend the wooded points into the water. Fan the ends
            // out into scattered teeth to break up the straight shoreline.
            if (z < -28 && i % 4 == 0)
            {
                for (var k = 0; k < 10; k++)
                {
                    var n = i * 31 + k;
                    var shoulder = centre + new Vector2(-1.35f * k, (Noise(n + 23) - .5f) * 9);
                    var scale = (.21f + .38f * Noise(n + 7)) * (10 - k);
                    Crag(surface, shoulder, scale, scale * (.28f + .41f * Noise(n)), rock, top, n);
                }
            }
            for (var j = 0; j < 8; j++)
            {
                var seed = 12 * i + j;
                var radius = size * (1 - j * .11f);
                var p = centre + Vector2.FromAngle(seed) * (size * j * .29f);
                var tint = rock.Darkened(.24f * Noise(seed));
                var high = radius * (.39f + .74f * Noise(seed + 4));
                Crag(surface, p, radius, high, tint, top.Lerp(tint, .65f * Noise(seed + 1)), seed);
            }
        }
    }

    private static void Icefall(Stone surface)
    {
        var ice = new Color("6ab0cc");
        var crust = new Color("d7f5ff");
        // Fractured floes taper into open water. Leave channels between the outer pieces.
        ReadOnlySpan<Vector2> floes =
        [
            new(-52, -6), new(-57, -1), new(-50, 2), new(-45, 7), new(-55, 9), new(-61, 5),
            new(-67, 1), new(-65, 12), new(-74, 6), new(-78, 4), new(-71, 16), new(-60, 16),
        ];
        for (var i = 0; i < floes.Length; i++)
        {
            float radius = (i < 6 ? 4.7f : 1.15f) + 1.7f * Noise(i + 8);
            Crag(surface, floes[i], radius, .19f + .21f * Noise(i), ice, crust, i);
        }

        // Turquoise fractures and loose snowy slabs around the advancing ice tongue.
        for (var i = 0; i < 145; i++)
        {
            var t = Noise(3 * i);
            var z = -202 + 53 * Noise(i + 11);
            var x = Bank(z, true) - 46 * t;
            var radius = .72f + 4.7f * Noise(i - 8) * (1 - .5f * t);
            var height = .16f + .58f * radius * Mathf.Pow((-149 - z) / 53, 3);
            Crag(surface, new(x, z), radius, height, ice.Darkened(.22f * Noise(i)), crust, i + 527);
        }

        // Split the frozen cascade into vertical ribs, then a fan of broken ice.
        for (var i = 0; i < 16; i++)
        {
            var x = Bank(-213, true) - 34 + 2.45f * i;
            var z = -213 + 2 * Noise(i);
            var high = 16 + 9 * Noise(i - 6) - .52f * i;
            Crag(surface, new(x, z), 3.3f, high, ice, crust, i);
            for (var j = 1; j <= 4; j++)
            {
                var seed = i * 7 + j;
                var p = new Vector2(x + 2 * Noise(seed) * j, z + j * 3 + 2 * Noise(seed - 1));
                Crag(surface, p, 2 + 1.2f * Noise(seed), high / (1 + j * j), ice, crust, seed);
            }
        }
    }

    private static void Landing(Node3D layout)
    {
        var pier = new RelicMesh();
        var wood = new Color("9b7550");
        var post = new Color("55412e");
        for (var i = 0; i < 27; i++)
        {
            var x = -.29f * i;
            var width = i < 20 ? 1.78f : 4.23f;
            pier.Block(new(x, .31f, 0), new(.273f, .14f, width), wood.Darkened(.23f * Noise(i)), taper: 1);
            if (i % 5 != 0) continue;
            for (var side = -1; side <= 1; side += 2)
            {
                var z = side * width * .5f;
                var h = .95f + .34f * Noise(x + side);
                pier.Block(new(x, h * .5f - .1f, z), new(.21f, h, .21f), post, x);
                pier.Block(new(x, h - .24f, z), new(.255f, .12f, .255f), wood, x);
            }
        }

        for (var side = -1; side <= 1; side += 2)
        {
            pier.Block(new(-3.8f, .18f, side * .7f), new(7.84f, .19f, .16f), post, taper: 1);
        }

        const float PierZ = -3.4f;
        // The pier begins two metres inland. Keep its planks level across the curving bank.
        layout.AddChild(new MeshInstance3D
        {
            Name = "FishingPier", Mesh = pier.Finish(), Scale = new Vector3(1.9f, 1.55f, 1.72f),
            Position = new Vector3(Bank(PierZ, false) + 2, 0, PierZ),
        });
    }

    private static float Noise(float seed) => Mathf.PosMod(Mathf.Sin(seed * 32.43f + 1.4f) * 1417, 1f);

    // One array upload per shore or headland instead of a native call per vertex attribute.
    internal sealed class Stone
    {
        private readonly List<Vector3> _points = [];
        private readonly List<Vector3> _normals = [];
        private readonly List<Color> _paint = [];

        public void Add(Node3D layout, string name, ShaderMaterial finish)
        {
            using var arrays = new global::Godot.Collections.Array();
            arrays.Resize((int)Mesh.ArrayType.Max);
            arrays[(int)Mesh.ArrayType.Vertex] = _points.ToArray();
            arrays[(int)Mesh.ArrayType.Normal] = _normals.ToArray();
            arrays[(int)Mesh.ArrayType.Color] = _paint.ToArray();
            using var mesh = new ArrayMesh();
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
            mesh.SurfaceSetMaterial(0, finish);
            layout.AddChild(new MeshInstance3D
            {
                Name = name, Mesh = mesh, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            });
        }

        public void Face(Vector3 a, Vector3 b, Vector3 c, Color tint)
        {
            var normal = (c - a).Cross(b - a).Normalized();
            Vertex(a);
            Vertex(b);
            Vertex(c);

            void Vertex(Vector3 p)
            {
                _points.Add(p);
                _normals.Add(normal);
                _paint.Add(tint);
            }
        }
    }

    // Five rings define the foot, projecting ledge, joint and broken shoulder.
    internal static void Crag(Stone surface, Vector2 centre, float radius, float height,
        Color rock, Color cap, float seed, bool basalt = false)
    {
        const int Sides = 8;
        Span<Vector3> corners = stackalloc Vector3[Sides * 5];
        var lean = Vector2.FromAngle(seed) * (basalt ? .08f : .31f) * radius;
        var joint = .24f + .34f * Noise(seed - 5);
        var flat = height < radius * .28f;
        for (var i = 0; i < Sides; i++)
        {
            var direction = Vector2.FromAngle(seed + i * Mathf.Tau / Sides);
            var ray = direction * (radius * (.79f + .32f * Noise(seed + i)));
            var cleft = .12f * Noise(seed - i);
            var lip = centre + lean * .47f;
            corners[i] = Point(centre + ray * (basalt || flat ? 1.08f : 1.45f), -.35f);
            corners[i + Sides] = Point(lip + ray * (1.13f - cleft), height * (joint + cleft));
            corners[i + 2 * Sides] = Point(lip + ray * .87f, height * (joint + cleft + .056f));
            corners[i + 3 * Sides] = Point(centre + lean + ray * (.96f - cleft), height * (.78f + .1f * Noise(seed + 3 * i)));
            corners[i + 4 * Sides] = Point(centre + lean + ray * (flat ? .82f : .57f), height * (.99f - cleft));
        }
        for (var i = 0; i < Sides; i++)
        {
            var next = (i + 1) % Sides;
            var shade = rock.Darkened(.21f * Noise(seed + i));
            for (var ring = 0; ring < 4; ring++)
            {
                var a = ring * Sides + i;
                var b = ring * Sides + next;
                var tint = ring switch
                {
                    1 => shade.Darkened(.23f),
                    3 => shade.Lerp(cap, flat ? .88f : .52f),
                    _ => shade
                };
                surface.Face(corners[a], corners[b], corners[b + Sides], tint);
                surface.Face(corners[a], corners[b + Sides], corners[a + Sides], tint.Lightened(.024f));
            }
            surface.Face(Point(centre + lean, height), corners[i + 4 * Sides], corners[next + 4 * Sides], cap);
        }

        static Vector3 Point(Vector2 p, float y) => new(p.X, y, p.Y);
    }
}
