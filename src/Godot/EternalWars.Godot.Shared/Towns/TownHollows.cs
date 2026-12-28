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
            var sink = Mathf.Min(.66f, height * .105f);
            places.Add(TownWoodland.Place(model, new Vector3(x, -sink, z), width, height, yaw));
        }

        TownWoodland.Plant(land, model, places);
    }

    // A fallen procession of tombs leads to two fragments of the old arcade.
    private static void BurialGround(Node3D land, SceneryModels models)
    {
        Group(land, models, "deadtree_split_ash",
        [
            (-94, -67, 16, 23, .52f), (-94, -73, 10, 14, 2.44f), (-136, -166, 18, 26, -.6f),
            (-140, -180, 8, 13, 1.21f), (-180, -316, 26, 43, -.18f), (-171, -330, 18, 25, 2.27f),
            (-39, -382, 8, 18, -.93f), (129, -140, 15, 21, 1.4f), (123, -126, 7, 11, 1.2f),
            (-72, -5, 12, 16, 2.2f), (73, -7, 9, 13, 1.3f),
        ]);
        Group(land, models, "forsaken_arch",
        [
            (-125, -146, 24, 15, .74f), (-115, -326, 28, 20, -.22f), (110, -95, 17, 10, -.85f),
        ]);
        Group(land, models, "forsaken_graves",
        [
            (67, 11, 13, 5, -.75f), (63, 20, 9, 3.8f, -.48f), (-61, 9, 12, 4, .4f), (-183, -277, 25, 6, -.33f),
            (-77, -28, 11, 4, 1.8f), (-52, 31, 9, 4, .3f), (56, 27, 8, 3, 1.6f), (-44, 40, 10, 2.6f, .6f),
            (44, 41, 9, 2.4f, -.74f),
        ]);
        Group(land, models, "obstacle_leaning_graves",
        [
            (-103, -90, 10, 5, .82f), (-147, -199, 11, 6, -.25f), (-55, 24, 9, 5, .18f), (77, -11, 8, 4, 1.7f),
            (36, 42, 6, 2.5f, .3f), (-37, 45, 6, 2.3f, .8f),
        ]);
        Group(land, models, "obstacle_riven_tomb",
        [
            (-65, -3, 8, 4, 1.16f), (69, 9, 9, 4, -.61f),
        ]);
        Group(land, models, "wild_curse_root",
        [
            (-73, -23, 6, 3, .78f), (-100, -79, 6, 3, -1.32f), (-115, -126, 5, 3, .96f),
            (-167, -251, 7, 4, 1.14f), (-179, -267, 6, 3, -1.91f), (87, -41, 6, 3, 1.7f), (-59, 16, 6, 3, .9f),
            (58, 22, 6, 3, -.6f), (-31, 43, 5, 1.5f, .53f), (29, 44, 6, 1.8f, .1f), (43, 44, 4, 1.4f, -1.2f),
        ]);
    }

    // The crags step down into the settlement, leaving a broad saddle north of
    // the guild. The foreground amethyst shares one surface.
    private static void Cavern(Node3D land, SceneryModels models)
    {
        Group(land, models, "peak_cavern",
        [
            (-144, -163, 49, 46, .81f), (-192, -279, 59, 71, .43f), (-153, -390, 66, 48, -.32f),
            (173, -232, 35, 32, 1.5f),
        ]);
        Group(land, models, "tor_cavern",
        [
            (72, 13, 15, 7, .45f), (60, 26, 10, 5, -.44f), (-80, -23, 25, 9, 1.94f),
            (-127, -138, 19, 10, -.39f), (-79, -397, 44, 19, .86f), (108, -87, 21, 9, 2.6f),
            (-67, 15, 14, 6, -.6f), (-55, 26, 10, 4, -.23f), (-43, 42, 12, 2.4f, -.33f),
            (44, 42, 9, 2.2f, .77f),
        ]);
        Group(land, models, "obstacle_basalt_pipes",
        [
            (93, -51, 18, 21, 1.1f), (82, -25, 11, 10, -.2f), (-99, -71, 14, 17, 1.78f),
            (-97, -79, 10, 11, -.35f), (-155, -218, 18, 24, .63f), (-198, -310, 20, 22, 1.25f),
            (-104, -383, 8, 13, -.56f), (-59, -349, 14, 11, -1.34f), (150, -187, 12, 23, .54f),
        ]);
        Group(land, models, "wild_fungi_inkcaps",
        [
            (-77, -31, 9, 9, 2.62f), (-69, -13, 5, 4, .28f), (-111, -99, 8, 8, 1.42f),
            (-120, -126, 6, 4, 1.51f), (-140, -176, 8, 9, -.3f), (-183, -321, 7, 6, -.71f), (71, 4, 9, 7, 1.6f),
            (-63, 18, 8, 7, -.5f), (58, 23, 6, 4, .3f), (-39, 45, 5, 2.7f, .45f), (34, 41, 6, 2.3f, .83f),
            (-53, 34, 6, 3, -1),
        ]);
        Group(land, models, "wild_fungi_antlers",
        [
            (-61, 7, 6, 5, -.92f), (-82, -45, 5, 3, .25f), (-96, -79, 7, 6, 1.63f), (-129, -151, 6, 5, 1.58f),
            (-167, -334, 6, 4, -.49f), (67, 12, 6, 4, .2f), (-56, 23, 5, 4, .9f), (-32, 42, 6, 2, .8f),
            (40, 39, 5, 1.9f, -.72f), (22, 45, 5, 1.5f, .2f),
        ]);

        // Small seams spring from the rock foot. Each group spans ~45–95 px
        // in the hero shot. Five broken prisms cost 120 triangles per group.
        var amethyst = new RelicMesh();
        Crystals(amethyst, -67, -11, 4);
        Crystals(amethyst, -85, -42, 7);
        Crystals(amethyst, -103, -89, 5);
        Crystals(amethyst, -129, -138, 8);
        Crystals(amethyst, -181, -330, 7);
        Crystals(amethyst, 82, -34, 5);
        Crystals(amethyst, 66, 15, 3);
        Crystals(amethyst, -55, 26, 3);
        Crystals(amethyst, -44, 43, 3);
        Crystals(amethyst, 41, 44, 2);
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
        var centre = new Vector3(x, -.16f, z);
        for (var i = -2; i <= 2; i++)
        {
            var height = size * (1 - .24f * Mathf.Abs(i) + .09f * Mathf.Cos(i * 5 + z));
            var angle = -.27f * i + .11f * Mathf.Sin(x);
            var yaw = .36f * Mathf.Cos(i + x);
            var axis = (new Basis(Vector3.Up, yaw) * new Basis(Vector3.Back, angle)).Y;
            var foot = centre + new Vector3(i * size * .14f, 0, .61f * Mathf.Sin(i * 3.7f + x));
            var width = size * .16f;
            stone.Block(foot + axis * height * .36f, new(width, height * .72f, width), new Color("654181"), yaw, angle, .8f);
            stone.Block(foot + axis * height * .86f, new(width * .8f, height * .28f, width * .8f), new Color("cda3fb"), yaw, angle, .04f);
        }
    }
}
