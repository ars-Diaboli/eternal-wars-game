using EternalWars.Core.Domain.Towns;
using EternalWars.Godot.Shared.Map;
using Godot;

namespace EternalWars.Godot.Shared.Towns;

/// <summary>
/// At 1440p the outer ridges cover about 900 × 170 px, the rocky shore 400 × 320
/// (20k ceiling apiece), the ice or landing about 200 × 100 (14k ceiling).
/// The two rock groups share a surface. Allow up to 48k for sixteen spruces.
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
            places.Add(TownWoodland.Place(trees, new(x, -.08f, z), height * .48f, height, x + z));
        }

        Pine(-14, -43, 9.2f);
        Pine(-11.6f, -44, 7.4f);
        Pine(-16, -41, 5.5f);
        Pine(6, -41, 8.5f);
        Pine(8.7f, -42, 10.1f);
        Pine(10.8f, -40, 6);
        if (winter)
        {
            Pine(-33, -24, 6);
            Pine(-31, -25, 8);
            Pine(-35, -27, 8.8f);
            Pine(-31, -16, 5.7f);
            Pine(-28.5f, -16.9f, 6.7f);
            Pine(-25.8f, -17.7f, 4.9f);
        }
        else
        {
            Pine(-38, -40, 6.9f);
            Pine(-35, -39, 8.3f);
            Pine(-32.8f, -39.5f, 5.1f);
            Pine(-30, -36, 7.2f);
            Pine(-25.5f, -26, 8.6f);
            Pine(-22.8f, -25, 7.1f);
            Pine(-26.2f, -23.6f, 5.7f);
            Pine(-21.7f, -9, 6.2f);
            Pine(-24.4f, -10, 7.7f);
            Pine(-24, -7, 4.5f);
        }

        TownWoodland.Plant(layout, trees, places);
    }

    // Let the painted mountains show through the two saddles behind the spires.
    private static void Skyline(SurfaceTool surface, bool winter)
    {
        ReadOnlySpan<(float X, float Z, float Width, float Height)> spurs =
        [
            (-44, -44, 8, 6), (-35, -48, 10, 11), (-26, -51, 9, 7),
            (-15, -54, 14, 7), (-6, -56, 9, 4), (5, -52, 12, 6),
            (15, -53, 12, 10), (23, -58, 11, 12), (34, -56, 15, 6),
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
                var radius = width * (.23f + .19f * Noise(seed)) * (1 - .2f * step);
                var crest = height * (1 - .53f * Mathf.Abs(along) - .2f * step);
                var centre = new Vector2(x + width * along + Noise(seed), z + 2.8f * step + Noise(seed + 1));
                var summit = crest * (.78f + .42f * Noise(seed + 2)) * (winter ? 1 : .64f);
                var top = cap.Lerp(rock, .38f * Noise(seed + 3));
                Crag(surface, centre, radius, summit, rock, top, seed);
            }
        }
    }

    // Follow the smooth component of the bank in town_ground.gdshader. Scatter either
    // side of its gravel and wave displacement, leaving stretches of clear shallows.
    private static float Bank(float z) =>
        -19.55f - 13 * (1 - Mathf.SmoothStep(-11, 6, z)) - 15 * (1 - Mathf.SmoothStep(-45, -28, z))
        - 1.7f * Mathf.Sin(z * .32f) - 1.25f * Mathf.Sin(z * .11f) - .39f * Mathf.Sin(z * .83f);

    private static void Shore(SurfaceTool surface, bool winter)
    {
        var rock = new Color(winter ? "7494ab" : "756e5e");
        var top = new Color(winter ? "dceef4" : "939557");
        for (var i = 0; i < 25; i++)
        {
            var z = 2 - i * 1.47f;
            if (!winter && z > -3.4f && z < .1f) continue;
            var size = .32f + 1.5f * Noise(i) * Noise(i + 8);
            if (winter && z > -14) size *= .37f;
            var centre = new Vector2(Bank(z) + .36f, z);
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
        // A low shelf of ice under the winter cottages on the lake.
        for (var i = 0; i < 12; i++)
        {
            var p = new Vector2(-31.5f + 3.1f * (i % 4), -2 + 3 * (i / 4));
            Crag(surface, p, 3.3f, .12f + .07f * Noise(i), ice, crust, i);
        }

        // Split the frozen cascade into vertical ribs, then a fan of broken ice.
        for (var i = 0; i < 16; i++)
        {
            var x = -44 + .56f * i;
            var z = -31 + Noise(i);
            var high = 3.8f + 3 * Noise(i - 6) - .12f * i;
            Crag(surface, new(x, z), .91f, high, ice, crust, i);
            for (var j = 1; j <= 4; j++)
            {
                var seed = i * 7 + j;
                var p = new Vector2(x + Noise(seed) * j, z + j * 1.4f + Noise(seed - 1));
                Crag(surface, p, 1 + .6f * Noise(seed), high / (1 + j * j), ice, crust, seed);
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
            var x = -22.1f - .29f * i;
            var width = i < 20 ? 1.78f : 4.23f;
            pier.Block(new(x, .31f, -1.6f), new(.273f, .14f, width), wood.Darkened(.23f * Noise(i)), taper: 1);
            if (i % 5 != 0) continue;
            for (var side = -1; side <= 1; side += 2)
            {
                var z = -1.6f + side * width * .5f;
                var h = .95f + .34f * Noise(x + side);
                pier.Block(new(x, h * .5f - .1f, z), new(.21f, h, .21f), post, x);
                pier.Block(new(x, h - .24f, z), new(.255f, .12f, .255f), wood, x);
            }
        }

        for (var side = -1; side <= 1; side += 2)
        {
            pier.Block(new(-25.9f, .18f, -1.6f + side * .7f), new(7.84f, .19f, .16f), post, taper: 1);
        }

        layout.AddChild(new MeshInstance3D { Name = "FishingPier", Mesh = pier.Finish() });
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
