using EternalWars.Core.Domain.Towns;
using EternalWars.Godot.Shared.Map;
using Godot;

namespace EternalWars.Godot.Shared.Towns;

/// <summary>
/// At 1440p the outer ridges cover about 900 × 170 px, the rocky shore 400 × 320
/// (20k ceiling apiece), the ice or landing about 200 × 100 (14k ceiling).
/// The two rock groups share a surface. Allow up to 126k for 42 spruces.
/// </summary>
internal static class TownLakeside
{
    public static void Dress(Node3D layout, string townType, SceneryModels models)
    {
        if (townType is not (TownIds.Haven or TownIds.Academy)) return;
        var winter = townType == TownIds.Academy;
        using var stone = new SurfaceTool();
        stone.Begin(Mesh.PrimitiveType.Triangles);
        Skyline(stone, winter);
        Shore(stone, winter);
        if (winter) Icefall(stone);
        else Landing(layout);
        using var finish = TownGround.Rock();
        finish.SetShaderParameter("shelf", new Color(winter ? "c4d2e0" : "798645"));
        finish.SetShaderParameter("cover", winter ? .53f : .38f);
        finish.SetShaderParameter("bedding", .72f);
        stone.SetMaterial(finish);
        layout.AddChild(new MeshInstance3D
        {
            Name = "Lakeside", Mesh = stone.Commit(), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
        Groves(layout, models, winter);
    }

    private static void Groves(Node3D layout, SceneryModels models, bool winter)
    {
        if (models.BattleProp("tree_engelmann_spruce") is not { } trees) return;
        if (winter) trees = models.SnowCovered(trees);
        var places = new List<Transform3D>();
        void Pine(float x, float z, float height)
        {
            if (!winter && x >= 40 && z > -300) x += 25;
            var foot = new Vector3(x, -.14f, z);
            foot.X = Mathf.Max(foot.X, Bank(foot.Z, winter) + 1.5f);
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
        Pine(78, 1, 17);
        Pine(72, 10, 7);
        Pine(67, 13, 5);
        Pine(92, -54, 18);
        Pine(97, -62, 24);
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

        TownWoodland.Plant(layout, trees, places);
    }

    // Let the painted mountains show through the two saddles behind the spires.
    private static void Skyline(SurfaceTool surface, bool winter)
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

    private static void Shore(SurfaceTool surface, bool winter)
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

    private static void Icefall(SurfaceTool surface)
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

    private static float Noise(float seed) => .5f + .5f * Mathf.Sin(seed * 32.43f + 1.4f);

    // Seven irregular radial sections, with an inclined shoulder and a distinct cap.
    private static void Crag(SurfaceTool surface, Vector2 centre, float radius, float height,
        Color rock, Color cap, float seed)
    {
        const int Sides = 7;
        Span<Vector3> corners = stackalloc Vector3[Sides * 3];
        var lean = Vector2.FromAngle(seed) * (.28f * radius);
        for (var i = 0; i < Sides; i++)
        {
            var direction = Vector2.FromAngle(seed + i * Mathf.Tau / Sides);
            var ray = direction * (radius * (.83f + .36f * Noise(seed + i)));
            corners[i] = Point(centre + ray * 1.35f, -.18f);
            corners[i + Sides] = Point(centre + ray + lean * .6f, height * (.41f + .23f * Noise(seed - i)));
            corners[i + 2 * Sides] = Point(centre + ray * .56f + lean, height * (.73f + .22f * Noise(seed + 3 * i)));
        }

        for (var i = 0; i < Sides; i++)
        {
            var next = (i + 1) % Sides;
            var tint = rock.Darkened(.22f * Noise(seed + i));
            for (var ring = 0; ring < 2; ring++)
            {
                var a = ring * Sides + i;
                var b = ring * Sides + next;
                Face(corners[a], corners[b], corners[b + Sides], tint);
                Face(corners[a], corners[b + Sides], corners[a + Sides], tint.Lightened(.036f));
                tint = tint.Lerp(cap, .36f);
            }

            Face(Point(centre + lean, height), corners[i + 2 * Sides], corners[next + 2 * Sides], cap);
        }

        static Vector3 Point(Vector2 p, float y) => new(p.X, y, p.Y);

        void Face(Vector3 a, Vector3 b, Vector3 c, Color color)
        {
            surface.SetNormal((c - a).Cross(b - a).Normalized());
            surface.SetColor(color);
            surface.AddVertex(a);
            surface.AddVertex(b);
            surface.AddVertex(c);
        }
    }
}
