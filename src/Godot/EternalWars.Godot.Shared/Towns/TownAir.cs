using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Towns;
using Godot;

namespace EternalWars.Godot.Shared.Towns;

/// <summary>
/// Moving air between the 3D scenery and the buildings. At 1440p allow 200
/// triangles for mist and small lights near individual scenery models (ADR-832).
/// The layout owns the batches. The shaders advance them without a simulation tick.
/// </summary>
internal static class TownAir
{
    private readonly record struct Patch(Vector3 Point, float Width, float Height, float Opacity);

    public static void Dress(Node3D root, string town, TownLanes lanes)
    {
        var (mist, density) = town switch
        {
            TownIds.Haven => ("c6deea", .16f),
            TownIds.Sylvan => ("b6dbbc", .26f),
            TownIds.Academy => ("ddebff", .29f),
            TownIds.Necropolis => ("94b2c8", .37f),
            TownIds.Inferno => ("a45035", .24f),
            TownIds.Dungeon => ("9e71dc", .27f),
            TownIds.Stronghold => ("e5a564", .34f),
            _ => ("b7d596", .31f),
        };

        float wind = town switch
        {
            TownIds.Stronghold => 5.3f,
            TownIds.Academy => -2.35f,
            TownIds.Sylvan or TownIds.Dungeon => -.74f,
            _ => 1.24f,
        };
        var veil = new List<Patch>();
        // Height below zero denotes a shaft from the break in the cloud. Negative
        // width denotes a rising plume. Positions are metres in the town layout.
        void Shaft(float x, float z, float width, float length, float alpha) =>
            veil.Add(new(new(x, lanes.Height(x, z), z), width, -length, alpha));
        void Rise(float x, float y, float z, float width, float height, float alpha) =>
            veil.Add(new(new(x, y, z), -width, height, alpha));
        void Bank(float x, float y, float z, float width, float height, float alpha) =>
            veil.Add(new(new(x, y, z), width, height, alpha));

        void DriftBank(float x, float z, float width, float height, float alpha) =>
            Bank(x, lanes.Height(x, z) + height * .38f, z, width, height, alpha);

        switch (town)
        {
            case TownIds.Haven:
                Rise(-184, 0, -267, 41, 22, .76f);
                Rise(-206, 10, -308, 23, 16, .69f);
                Bank(-110, 1, -104, 87, 11, .38f);
                Shaft(-48, -123, 32, 460, .12f);
                Shaft(19, -231, 66, 690, .095f);
                break;
            case TownIds.Sylvan:
                Shaft(-56, -92, 24, 490, .13f);
                Shaft(-18, -171, 49, 570, .135f);
                Shaft(68, -221, 37, 600, .11f);
                Bank(-89, 2, -86, 51, 13, .52f);
                Bank(-127, 2, -193, 72, 12, .43f);
                break;
            case TownIds.Academy:
                Bank(-90, 2, -61, 93, 10, .45f);
                DriftBank(51, -38, 64, 5, .31f);
                DriftBank(-29, -131, 90, 8, .37f);
                Shaft(-14, -187, 67, 620, .092f);
                break;
            case TownIds.Necropolis:
                DriftBank(-36, -21, 54, 7, .39f);
                DriftBank(39, -64, 76, 11, .38f);
                DriftBank(-58, -136, 112, 14, .42f);
                DriftBank(71, -204, 126, 16, .31f);
                break;
            case TownIds.Inferno:
                Rise(-179, .3f, -250, 47, 68, .68f);
                Rise(-206, 15, -293, 33, 54, .52f);
                Rise(107, 0, -21, 33, 39, .49f);
                Rise(157, 0, -150, 51, 48, .57f);
                break;
            case TownIds.Dungeon:
                DriftBank(17, -31, 51, 6, .29f);
                DriftBank(-61, -76, 62, 9, .34f);
                DriftBank(55, -162, 85, 10, .36f);
                break;
            case TownIds.Stronghold:
                DriftBank(43, -14, 58, 6, .36f);
                DriftBank(-58, -85, 87, 11, .43f);
                DriftBank(71, -163, 109, 16, .33f);
                break;
            case TownIds.SwampBestiary:
                DriftBank(-42, -7, 45, 6, .33f);
                DriftBank(31, -88, 83, 11, .32f);
                Shaft(53, -101, 34, 440, .13f);
                Shaft(-43, -222, 53, 530, .10f);
                Bank(-86, 1, -28, 61, 11, .48f);
                Bank(109, 1, -61, 79, 10, .47f);
                break;
        }

        // Fill recesses between the side slopes. Offset the banks so the haze
        // does not form horizontal stripes at terrace height.
        for (int i = 0; i < 38; i++)
        {
            float z = 18 - 487 * Sample(i, 1);
            float side = i % 2 == 0 ? 1 : -1;
            float x = 3 + side * (.44f + .72f * Sample(i, 2)) * (88 - .36f * z);
            float width = (29 + 55 * Sample(i, 3)) * (1 - z * .0014f);
            float height = width * (.095f + .18f * Sample(i, 4));
            float y = lanes.Height(x, z) + height * (.08f + .21f * Sample(i, 5));
            Bank(x, y, z, width, height, density * (.64f + .48f * Sample(i, 6)));
        }
        // Mist between the foot of the distant ridges and the rear arc.
        for (int i = 0; i < 12; i++)
        {
            Bank(-535 + 99 * i, 19 + 21 * Sample(i, 7), -545 - 62 * Sample(i, 8),
                223 + 124 * Sample(i, 9), 41 + 18 * Sample(i, 10), density * 1.23f);
        }

        using var haze = Material("town_mist", mist);
        haze.SetShaderParameter("wind", wind);
        if (root.GetNodeOrNull<DirectionalLight3D>("SkyRim") is { } rim)
        {
            haze.SetShaderParameter("sunward", rim.Basis.Z);
            haze.SetShaderParameter("sunlight", rim.LightColor);
        }
        Batch(root, "TownMist", haze, veil);

        switch (town)
        {
            case TownIds.Dungeon:
                Wisps(root, "wild_fungi_inkcaps", "c095ff", 2);
                break;
            case TownIds.Necropolis:
                Wisps(root, "forsaken_graves", "81eaff", 1);
                break;
            case TownIds.SwampBestiary:
                Wisps(root, "obstacle_lily_shoal", "daff81", 3);
                break;
        }
    }

    // Follow the planted models after TownRelief has settled them onto the hills.
    // The light stays close to its cap, tombstone or lily even when the camera turns.
    private static void Wisps(Node3D root, string source, string tint, int perStand)
    {
        if (root.GetNodeOrNull<MultiMeshInstance3D>($"Land/{source}") is not { } stand) return;
        using var group = stand.Multimesh;
        var bounds = group.Mesh.GetAabb();
        var lights = new List<Patch>();
        // Interleave the clusters so that the medium preset still covers both banks.
        for (int j = 0; j < perStand; j++)
        for (int i = 0; i < group.InstanceCount; i++)
        {
            var site = group.GetInstanceTransform(i) * bounds;
            var at = site.GetCenter();
            if (at.Z < -210 || at.Z > 35) continue;
            int k = j * group.InstanceCount + i;
            at.X += (Sample(k, 17) - .5f) * Mathf.Min(6, site.Size.X * .72f);
            at.Y = site.End.Y + .25f + Sample(k, 18) * 1.24f;
            at.Z += (Sample(k, 19) - .5f) * 1.4f;
            float size = .78f + .38f * Sample(k, 20);
            lights.Add(new(at, 1.8f * size, 2.8f * size, .6f + .34f * Sample(k, 21)));
        }
        if (lights.Count == 0) return;
        using var air = Material("town_motes", tint);
        air.SetShaderParameter("firefly", source == "obstacle_lily_shoal");
        Batch(root, "TownWisps", air, lights);
    }

    private static ShaderMaterial Material(string name, string tint)
    {
        using var shader = GD.Load<Shader>($"res://shared/shaders/{name}.gdshader");
        // The ground uses depth_prepass_alpha at its outer edge. Composite the air
        // after that transparent pass, otherwise only fog over buildings survives.
        var material = new ShaderMaterial { Shader = shader, RenderPriority = 1 };
        material.SetShaderParameter("tint", new Color(tint));
        return material;
    }

    private static void Batch(Node3D root, string name, ShaderMaterial material, List<Patch> patches)
    {
        using var quad = new QuadMesh { Material = material };
        using var mesh = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            UseCustomData = true,
            Mesh = quad,
            InstanceCount = patches.Count,
            CustomAabb = new Aabb(-810, -40, -1100, 1620, 320, 1270),
        };
        for (int i = 0; i < patches.Count; i++)
        {
            var p = patches[i];
            mesh.SetInstanceTransform(i, new Transform3D(Basis.Identity, p.Point));
            mesh.SetInstanceCustomData(i, new Color(p.Width, p.Height, p.Opacity, Sample(i, 29)));
        }
        root.AddChild(new MultiMeshInstance3D
        {
            Name = name, Multimesh = mesh, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
    }

    public static void Apply(Node3D root, GraphicsLevel graphics, bool enabled)
    {
        if (root.GetNodeOrNull<MultiMeshInstance3D>("TownMist") is { } mist)
            mist.Visible = enabled && graphics.VolumetricMist;
        if (root.GetNodeOrNull<MultiMeshInstance3D>("TownWisps") is { } wisps)
        {
            wisps.Visible = enabled && graphics.Fireflies > 0;
            using var batch = wisps.Multimesh;
            batch.VisibleInstanceCount = Mathf.RoundToInt(batch.InstanceCount * graphics.Fireflies);
        }
    }

    // Visual phases are fixed per instance, independent of play and of town load order.
    private static float Sample(int index, int channel)
    {
        uint h = unchecked((uint)(index * 374761393 + channel * 668265263));
        h = unchecked((h ^ (h >> 13)) * 1274126177u);
        return ((h ^ (h >> 16)) & 65535) / 65536f;
    }
}
