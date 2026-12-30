using Godot;

namespace EternalWars.Godot.Shared.Towns;

/// <summary>Dungeon's two colours grow in separate colonies on the rock shelves.
/// At 1440p a mature cap spans 45–135 px (400 triangles max), a button 15–75 px (180 max).</summary>
internal static class TownFungi
{
    internal const string Caps = "Glowcaps";
    private readonly record struct Mushroom(Transform3D Place, Color Tint);

    public static void Dress(Node3D root, TownLanes lanes)
    {
        if (root.GetNodeOrNull<Node3D>("Land") is not { } land) return;
        var caps = new List<Mushroom>();
        var buttons = new List<Mushroom>();
        var cyan = new Color("24cde7");
        var violet = new Color("bf53fc");

        // Leave the gate road and the inhabited slopes dark between the pools of light.
        Colony(-58, 15, 6.1f, cyan, .18f);
        Colony(61, 17, 5.3f, violet, 2.85f);
        Colony(-81, -45, 5.3f, violet, 2.2f);
        Colony(98, -120, 6.7f, cyan, -.58f);
        Colony(-104, -133, 7.4f, cyan, .93f);
        Colony(-150, -253, 10.5f, violet, -.4f);
        Colony(144, -216, 8.5f, violet, 2.75f);

        using var shader = GD.Load<Shader>("res://shared/shaders/town_fungi.gdshader");
        using var material = new ShaderMaterial { Shader = shader };
        Plant(land, Caps, material, caps, 18);
        Plant(land, "Buttons", material, buttons, 9);

        void Colony(float x, float z, float size, Color tint, float angle)
        {
            var centre = new Vector2(x, z);
            if (!lanes.Clear(centre, .54f * size)) return;
            var colour = tint.SrgbToLinear();
            var at = new Vector3(x, lanes.Height(x, z), z);
            caps.Add(new Mushroom(new Transform3D(new Basis(Vector3.Up, angle).Scaled(Vector3.One * size), at), colour));
            lanes.Shade(centre, size * .82f);
            land.AddChild(TownFinishes.Spill(at + Vector3.Up * (.56f * size), tint, size * 1.15f));

            // A short, irregular fan of younger caps follows the same shelf.
            for (int i = 0; i < 5; i++)
            {
                float yaw = angle + i * 2.4f;
                float height = size * (.66f - .082f * i + .055f * Mathf.Cos(3 * yaw));
                var p = centre + Vector2.FromAngle(yaw) * size * (.66f + .105f * i);
                if (!lanes.Clear(p, height * .48f)) continue;
                var foot = new Vector3(p.X, lanes.Height(p.X, p.Y), p.Y);
                var basis = new Basis(Vector3.Up, -yaw).Scaled(new Vector3(1, .91f + .14f * Mathf.Sin(yaw), 1) * height);
                buttons.Add(new Mushroom(new Transform3D(basis, foot), colour));
                lanes.Shade(p, height * .83f);
            }
        }
    }

    private static void Plant(Node3D land, string name, Material material, List<Mushroom> plants, int sides)
    {
        if (plants.Count == 0) return;
        using var mesh = Cap(sides);
        using var batch = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = mesh,
            UseColors = true, InstanceCount = plants.Count,
        };
        for (int i = 0; i < plants.Count; i++)
        {
            batch.SetInstanceTransform(i, plants[i].Place);
            batch.SetInstanceColor(i, plants[i].Tint);
        }
        land.AddChild(new MultiMeshInstance3D
        {
            Name = name, Multimesh = batch, MaterialOverride = material,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
    }

    // Revolve a continuous stem, flared gills and shallow convex cap. Curve the stem
    // towards the light and turn up the near lip to expose the gills at the town camera.
    private static ArrayMesh Cap(int sides)
    {
        ReadOnlySpan<Vector2> profile =
        [
            new(.13f,-.19f), new(.09f,.09f), new(.059f,.32f), new(.084f,.55f),
            new(.15f,.67f), new(.31f,.76f), new(.55f,.81f), new(.51f,.87f),
            new(.36f,.95f), new(.16f,.99f), new(0,1),
        ];
        using var surface = new SurfaceTool();
        surface.Begin(Mesh.PrimitiveType.Triangles);
        for (int j = 0; j < profile.Length; j++)
        {
            var ring = profile[j];
            var slope = profile[Math.Min(j + 1, profile.Length - 1)] - profile[Math.Max(0, j - 1)];
            for (int i = 0; i <= sides; i++)
            {
                float u = (float)i / sides;
                float angle = u * Mathf.Tau;
                var dir = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                var point = dir * ring.X * (1 + .042f * Mathf.Sin(3 * angle) + .026f * Mathf.Cos(5 * angle));
                point.Y = ring.Y + ring.X * (.12f * dir.Z + .031f * Mathf.Cos(4 * angle));
                point.X += .13f * ring.Y * ring.Y;
                surface.SetNormal((dir * slope.Y - Vector3.Up * slope.X).Normalized());
                surface.SetUV(new Vector2(u, (float)j / (profile.Length - 1)));
                surface.AddVertex(point);
                if (i == 0 || j == 0) continue;
                int k = j * (sides + 1) + i;
                surface.AddIndex(k - sides - 2);
                surface.AddIndex(k - sides - 1);
                surface.AddIndex(k - 1);
                if (j == profile.Length - 1) continue;
                surface.AddIndex(k - sides - 1);
                surface.AddIndex(k);
                surface.AddIndex(k - 1);
            }
        }
        return surface.Commit();
    }
}
