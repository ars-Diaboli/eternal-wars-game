using EternalWars.Core.Domain.Towns;
using EternalWars.Godot.Shared.Map;
using Godot;

namespace EternalWars.Godot.Shared.Towns;

/// <summary>Burial grounds and cavern shelves beyond the last inhabited streets.</summary>
internal static class TownHollows
{
    // At 1440p the smallest roots and fungi span ~40 × 28 px (1,500 triangles maximum).
    // Grave groups and outcrops span at least ~88 × 52 px (6,000 maximum). Use the same
    // reviewed meshes at the horizon, with no sun passes. Leave gaps between the groups.
    public static void Dress(Node3D layout, string townType, SceneryModels models)
    {
        if (layout.GetNodeOrNull<Node3D>("Land") is not { } land) return;
        switch (townType)
        {
            case TownIds.Necropolis:
                BurialGround(land, models);
                break;
            case TownIds.Dungeon:
                Cavern(land, models);
                break;
        }
    }

    private static void Group(Node3D land, SceneryModels models, string name,
        ReadOnlySpan<(float X, float Z, float Width, float Height, float Yaw)> sites)
    {
        if (models.BattleProp(name) is not { } model) return;
        var places = new List<Transform3D>(sites.Length);
        foreach (var (x, z, width, height, yaw) in sites)
        {
            var sink = Mathf.Min(.39f, height * .062f);
            places.Add(TownWoodland.Place(model, new Vector3(x, -sink, z), width, height, yaw));
        }

        TownWoodland.Plant(land, model, places);
    }

    // A fallen procession of tombs leads to two fragments of the old arcade.
    // 58,987 source triangles including every instance.
    private static void BurialGround(Node3D land, SceneryModels models)
    {
        Group(land, models, "deadtree_split_ash",
        [
            (-36, -8, 8.6f, 12.3f, .52f), (-34, -13, 4.8f, 7.3f, 2.44f),
            (-42, -26, 6.7f, 9.7f, -.6f), (-39, -32, 4, 6.3f, 1.21f),
            (-26, -40, 8.8f, 13.9f, -.18f), (-21, -43, 4.9f, 8.2f, 2.27f),
            (-8, -40, 4.4f, 6.6f, -.93f),
        ]);
        Group(land, models, "forsaken_arch",
        [
            (-38.3f, -21.4f, 9.1f, 6.4f, .74f), (-14, -43, 8.8f, 6.1f, -.22f),
        ]);
        Group(land, models, "forsaken_graves",
        [
            (-30.8f, -7, 6.2f, 2.24f, .4f), (-32, -40, 8.2f, 2.97f, -.33f),
        ]);
        Group(land, models, "obstacle_leaning_graves",
        [
            (-31.5f, -13, 4.7f, 2.9f, .82f), (-36, -28, 4.3f, 2.9f, -.25f),
            (-23, -37.6f, 5.2f, 3.43f, .18f),
        ]);
        Group(land, models, "obstacle_riven_tomb",
        [
            (-30.4f, -.8f, 4.4f, 2.38f, 1.16f), (-18, -38, 4.9f, 2.16f, -.61f),
        ]);
        Group(land, models, "wild_curse_root",
        [
            (-31, -3.4f, 2.6f, 1.5f, .78f), (-33, -10, 3.1f, 1.48f, -1.32f),
            (-32.3f, -15.7f, 2.1f, 1.16f, .96f), (-36, -34, 3.42f, 1.79f, 1.14f),
            (-28.7f, -37.5f, 2.9f, 1.53f, -1.91f),
        ]);
    }

    // The crags step down into the settlement, leaving a broad saddle north of
    // the guild. 57,912 triangles in existing scenery plus 600 in amethyst.
    private static void Cavern(Node3D land, SceneryModels models)
    {
        Group(land, models, "peak_cavern",
        [
            (-42, -14, 17, 15, .81f), (-35, -34, 17.4f, 20.8f, .43f),
            (-29, -45, 19.5f, 13.6f, -.32f),
        ]);
        Group(land, models, "tor_cavern",
        [
            (-36, -3, 12, 4.7f, 1.94f), (-30.6f, -17.5f, 8, 4.2f, -.39f),
            (-13, -43, 13.1f, 5.2f, .86f),
        ]);
        Group(land, models, "obstacle_basalt_pipes",
        [
            (-32.5f, -8, 6.6f, 8.4f, 1.78f), (-30, -11, 4.4f, 5.3f, -.35f),
            (-28.7f, -28.4f, 6.3f, 8.3f, .63f), (-23, -36, 5.9f, 6.7f, 1.25f),
            (-19, -39, 3.7f, 4.1f, -.56f), (-10, -38, 4.7f, 3.5f, -1.34f),
        ]);
        Group(land, models, "wild_fungi_inkcaps",
        [
            (-30.7f, -3.3f, 4.51f, 4.96f, 2.62f), (-29.2f, -.64f, 2.5f, 1.9f, .28f),
            (-32, -21.6f, 4.31f, 3.89f, 1.42f), (-29.3f, -23.8f, 2.8f, 2.1f, 1.51f),
            (-25.1f, -31.4f, 3.82f, 3.2f, -.3f), (-15.3f, -37.3f, 3.4f, 2.81f, -.71f),
        ]);
        Group(land, models, "wild_fungi_antlers",
        [
            (-29.3f, 2.7f, 2.9f, 2.4f, -.92f), (-30, -5.8f, 2.6f, 1.63f, .25f),
            (-27.4f, -14.1f, 3.5f, 2.9f, 1.63f), (-24.1f, -30, 2.9f, 2.7f, 1.58f),
            (-20.7f, -35.6f, 2.6f, 1.84f, -.49f),
        ]);

        // Small seams spring from the rock foot. Each group spans ~45–95 px
        // in the hero shot. Five broken prisms cost 120 triangles per group.
        var amethyst = new RelicMesh();
        Crystals(amethyst, -29.8f, -4.7f, 2.17f);
        Crystals(amethyst, -28.6f, -12.1f, 3.8f);
        Crystals(amethyst, -28.9f, -20.6f, 2.72f);
        Crystals(amethyst, -25.6f, -28.4f, 3.95f);
        Crystals(amethyst, -17.8f, -37.3f, 2.86f);
        using var glow = new StandardMaterial3D
        {
            VertexColorUseAsAlbedo = true, VertexColorIsSrgb = true, Roughness = .38f,
            EmissionEnabled = true, Emission = new Color("854db8"), EmissionEnergyMultiplier = .65f,
        };
        land.AddChild(new MeshInstance3D
        {
            Name = "Amethyst", Mesh = amethyst.Finish(glow), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
    }

    private static void Crystals(RelicMesh stone, float x, float z, float size)
    {
        for (var i = -2; i <= 2; i++)
        {
            var height = size * (1 - .24f * Mathf.Abs(i) + .09f * Mathf.Cos(i * 5 + z));
            var angle = -.27f * i + .11f * Mathf.Sin(x);
            var yaw = .36f * Mathf.Cos(i + x);
            var axis = (new Basis(Vector3.Up, yaw) * new Basis(Vector3.Back, angle)).Y;
            var foot = new Vector3(x + i * size * .14f, -.09f, z + .34f * Mathf.Sin(i * 3.7f + x));
            var width = size * .16f;
            stone.Block(foot + axis * height * .36f, new(width, height * .72f, width), new Color("654181"), yaw, angle, .8f);
            stone.Block(foot + axis * height * .86f, new(width * .8f, height * .28f, width * .8f), new Color("cda3fb"), yaw, angle, .04f);
        }
    }
}
