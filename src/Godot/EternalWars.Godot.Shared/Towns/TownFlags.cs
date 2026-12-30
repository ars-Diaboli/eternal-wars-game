using EternalWars.Core.Domain.Towns;
using EternalWars.Godot.Shared.Art;
using Godot;

namespace EternalWars.Godot.Shared.Towns;

/// <summary>Two standards on the fort (ADR-844). At 1440p each cloth spans about 70 × 45 px.
/// Allow 600 triangles per complete standard including the staff and pointed finial.</summary>
internal static class TownFlags
{
    // Roof sockets in the fort GLBs' local space, with the approach facing +Z.
    private static (Vector3 Left, Vector3 Right) Sockets(string town, int level) => town switch
    {
        TownIds.Haven => (new(-3.77f, 14.77f, 7), new(10, 13.67f, -7)),
        TownIds.Sylvan => (new(-10.3f, 14.805f, 6.26f), new(10.3f, 11.765f, -7)),
        TownIds.Academy => (new(-9.83f, 9.72f, 6.47f), new(10.3f, 14.756f, -5.74f)),
        TownIds.Necropolis => (new(-7.08f, 10.82f, 6.44f), new(10.3f, 11.665f, -7)),
        TownIds.Inferno => (new(-10.3f, 14.06f, -7), new(10.3f, 14.73f, -7)),
        TownIds.Dungeon => (new(-10.3f, 13.25f, -7), new(11.30f, 13.184f, 5.21f)),
        TownIds.Stronghold => (new(-10.3f, 8.456f, -7), new(10.3f, 10.426f, 7)),
        TownIds.SwampBestiary => (new(-10.3f, level == 3 ? 11.23f : 9.94f, 3.11f), new(10.3f, 14.065f, 6.41f)),
        _ => default,
    };

    public static ShaderMaterial Cloth(string town)
    {
        using var shader = GD.Load<Shader>("res://shared/shaders/town_flag.gdshader");
        var cloth = new ShaderMaterial { Shader = shader };
        if (IconLibrary.Charge(town) is { } charge) cloth.SetShaderParameter("charge", charge);
        return cloth;
    }

    public static void Attach(Node3D fort, string town, int level, ShaderMaterial cloth)
    {
        var sockets = Sockets(town, level);
        if (sockets == default) return;

        using var fabric = Cut(town);
        using var brass = new StandardMaterial3D { AlbedoColor = new Color("cc9c52"), Metallic = .48f, Roughness = .38f };
        using var staff = new CylinderMesh { TopRadius = .038f, BottomRadius = .065f, Height = 3.65f,
            RadialSegments = 8, Rings = 0, Material = brass };
        using var tip = new CylinderMesh { TopRadius = 0, BottomRadius = .115f, Height = .32f,
            RadialSegments = 8, Rings = 0, Material = brass };
        foreach (var socket in new[] { sockets.Left, sockets.Right })
        {
            var flag = new Node3D { Name = socket == sockets.Left ? "LeftStandard" : "RightStandard", Position = socket,
                Scale = Vector3.One * .88f };
            flag.AddChild(new MeshInstance3D { Name = "Staff", Mesh = staff, Position = Vector3.Up * 1.55f });
            flag.AddChild(new MeshInstance3D { Name = "Finial", Mesh = tip, Position = Vector3.Up * 3.52f });
            flag.AddChild(new MeshInstance3D { Name = "Flag", Mesh = fabric, MaterialOverride = cloth, ExtraCullMargin = .4f,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.DoubleSided });
            fort.AddChild(flag);
        }
    }

    // Length of each row from hoist to fly, top to bottom. Keep the inner field clear for the charge.
    private static ArrayMesh Cut(string town)
    {
        float[] lengths = town switch
        {
            TownIds.Sylvan => [.59f, .71f, .82f, .93f, 1.12f, .97f, .83f, .66f, .51f], // leaf
            TownIds.Academy => [.72f, .72f, .96f, .96f, 1.08f, .96f, .96f, .72f, .72f], // stepped
            TownIds.Necropolis => [1.12f, .72f, .89f, .66f, 1, .71f, .81f, .65f, .93f], // torn
            TownIds.Inferno => [1, .86f, .66f, .88f, 1.15f, .88f, .66f, .86f, 1], // trident
            TownIds.Dungeon => [1.29f, .92f, .73f, .66f, .65f, .66f, .71f, .78f, .89f], // hooked fork
            TownIds.Stronghold => [1.06f, 1, .94f, .88f, .82f, .76f, .7f, .64f, .58f], // axe
            TownIds.SwampBestiary => [.64f, .86f, .96f, 1, .8f, 1, .96f, .86f, .64f], // lobes
            _ => [1, .92f, .84f, .76f, .68f, .76f, .84f, .92f, 1], // Haven swallowtail
        };
        const int columns = 13;
        using var surface = new SurfaceTool();
        surface.Begin(Mesh.PrimitiveType.Triangles);
        for (var row = 0; row < lengths.Length; row++)
        {
            var v = (float)row / (lengths.Length - 1);
            for (var column = 0; column < columns; column++)
            {
                var u = (float)column / (columns - 1);
                var x = u * lengths[row];
                surface.SetUV(new Vector2(x, v));
                surface.SetUV2(new Vector2(u, v));
                surface.SetNormal(Vector3.Back);
                surface.AddVertex(new Vector3(3.05f * x, 3.26f - 2 * v, 0));
                if (column == 0 || row == 0) continue;
                var i = row * columns + column;
                surface.AddIndex(i - columns - 1);
                surface.AddIndex(i - columns);
                surface.AddIndex(i);
                surface.AddIndex(i - columns - 1);
                surface.AddIndex(i);
                surface.AddIndex(i - 1);
            }
        }
        return surface.Commit();
    }
}
