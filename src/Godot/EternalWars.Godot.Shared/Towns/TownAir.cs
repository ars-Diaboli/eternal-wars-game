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
            TownIds.Sylvan => ("a1deef", .26f),
            TownIds.Academy => ("ddebff", .29f),
            TownIds.Necropolis => ("94b2c8", .32f),
            TownIds.Inferno => ("912528", .21f),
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
                Shaft(-56, -92, 32, 490, .155f);
                Shaft(-18, -171, 57, 570, .14f);
                Shaft(68, -221, 42, 600, .11f);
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
                DriftBank(-36, -21, 47, 7, .31f);
                DriftBank(39, -64, 68, 11, .30f);
                // Follow the hollow behind the chapel instead of blowing through its door.
                DriftBank(-64, -181, 81, 13, .39f);
                DriftBank(71, -204, 104, 16, .28f);
                break;
            case TownIds.Inferno:
                Rise(-179, .3f, -250, 47, 68, .68f);
                Rise(-206, 15, -293, 33, 54, .52f);
                Rise(107, 0, -21, 33, 39, .49f);
                Rise(157, 0, -150, 51, 48, .57f);
                // Co-locate soot with the rear calderas and the cinder vents in TownBadlands.
                // Negative opacity selects smoke in the same transparent batch as the vapour.
                Rise(-122, lanes.Height(-122, -411) + 22, -411, 96, 143, -.84f);
                Rise(21, lanes.Height(21, -402) + 14, -402, 63, 117, -.73f);
                Rise(-103, lanes.Height(-103, -90) + 3, -90, 15, 20, -.55f);
                Rise(-76, lanes.Height(-76, -31) + 2, -31, 8, 12, -.46f);
                Rise(60, lanes.Height(60, 26) + 2, 26, 11, 14, -.48f);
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
            float width = (26 + 46 * Sample(i, 3)) * (1 - z * .0014f);
            float height = width * (.16f + .16f * Sample(i, 4));
            float y = lanes.Height(x, z) + height * (.03f + .16f * Sample(i, 5));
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
                Wisps(root, TownFungi.Caps, "cabdff", 2);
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

    // Each batch rides with its tree during construction. Positions use model
    // coordinates but the billboard width and height are measured in metres.
    internal static void GroveWisps(Node3D tree, bool elder)
    {
        var lights = new List<Patch>();
        for (int i = 0; i < (elder ? 14 : 9); i++)
        {
            float angle = i * 2.4f;
            float radius = (elder ? 4.65f : 2.26f) * (.8f + .44f * Sample(i, 22));
            var height = elder ? 5 + Sample(i, 23) * 13 : 1 + Sample(i, 24) * 6;
            var at = new Vector3(Mathf.Cos(angle) * radius, height, Mathf.Sin(angle) * radius);
            float size = (elder ? 4.4f : 2.9f) * (.74f + .53f * Sample(i, 25));
            lights.Add(new(at, size, size * 1.5f, .76f));
        }
        using var glow = Material("town_motes", "c4ffab");
        glow.SetShaderParameter("grove", true);
        Batch(tree, "TownWisps", glow, lights);
    }

    // Outlets in model space from _smith in tools/town_trades.py, shared with the map.
    internal static Vector3[] ForgeStacks(string town) =>
        town switch
        {
            TownIds.Haven => [new(.81f, 7.23f, -.72f)],
            TownIds.Academy => [new(1.912f, 7.638f, -1.23f), new(1.059f, 6.859f, -1.34f)],
            TownIds.Sylvan => [new(-.691f, 5.97f, -.934f)],
            TownIds.Necropolis => [new(-2.116f, 7.641f, -1.288f)],
            TownIds.Dungeon => [new(1.931f, 6.632f, -.791f), new(-1.945f, 6.592f, -.782f)],
            TownIds.SwampBestiary => [new(-1.851f, 6.336f, -.963f)],
            TownIds.Inferno => [new(-1.68f, 9.07f, -.78f), new(0, 10.51f, -.78f), new(1.68f, 9.07f, -.78f)],
            TownIds.Stronghold => [new(-1.12f, 5.25f, -1.226f), new(1.12f, 5.25f, -1.226f)],
            _ => [],
        };

    // One quad per flue (at most six triangles) follows the built model during construction.
    internal static void ForgeSmoke(Node3D forge, string town)
    {
        var stacks = ForgeStacks(town);
        if (stacks.Length == 0) return;
        var smoke = new List<Patch>(stacks.Length);
        for (int i = 0; i < stacks.Length; i++)
        {
            float height = (town == TownIds.Inferno ? 21 : 13) * (.8f + Sample(i, 31) * .4f);
            smoke.Add(new(stacks[i], -.69f * height, height, -.56f));
        }
        using var air = Material("town_mist", town == TownIds.Inferno ? "562b2b" : "c2b9ae");
        air.SetShaderParameter("wind", town is TownIds.Sylvan or TownIds.Academy or TownIds.Dungeon ? -1f : 1f);
        Batch(forge, "ForgeSmoke", air, smoke);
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

    public static void Apply(TownLayout layout, GraphicsLevel graphics, bool enabled)
    {
        var root = layout.Root;
        ApplyBuildingAir(layout, graphics, enabled);
        if (root.GetNodeOrNull<MultiMeshInstance3D>("TownMist") is { } mist)
            mist.Visible = enabled && graphics.VolumetricMist;
        ApplyWisps(root.GetNodeOrNull<MultiMeshInstance3D>("TownWisps"), graphics, enabled);
    }

    public static void ApplyBuildingAir(TownLayout layout, GraphicsLevel graphics, bool enabled)
    {
        if (layout.Plot(BuiltInBuildings.Blacksmith)?.Smoke is { } smoke)
            smoke.Visible = enabled && graphics.VolumetricMist;
        if (layout.Type != TownIds.Sylvan) return;
        ApplyWisps(layout.Plot(UniqueBuildings.ElderGrove)?.Wisps, graphics, enabled);
        ApplyWisps(layout.Plot(BuiltInBuildings.Grail)?.Wisps, graphics, enabled);
    }

    private static void ApplyWisps(MultiMeshInstance3D? wisps, GraphicsLevel graphics, bool enabled)
    {
        if (wisps is null) return;
        wisps.Visible = enabled && graphics.Fireflies > 0;
        using var batch = wisps.Multimesh;
        batch.VisibleInstanceCount = Mathf.RoundToInt(batch.InstanceCount * graphics.Fireflies);
    }

    // Visual phases are fixed per instance, independent of play and of town load order.
    private static float Sample(int index, int channel)
    {
        uint h = unchecked((uint)(index * 374761393 + channel * 668265263));
        h = unchecked((h ^ (h >> 13)) * 1274126177u);
        return ((h ^ (h >> 16)) & 65535) / 65536f;
    }
}
