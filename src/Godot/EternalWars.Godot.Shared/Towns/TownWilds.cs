using EternalWars.Core.Domain.Towns;
using EternalWars.Godot.Shared.Map;
using Godot;

namespace EternalWars.Godot.Shared.Towns;

/// <summary>Open stream banks on the west and pockets of deeper forest behind the last plots.</summary>
internal static class TownWilds
{
    private readonly record struct Stand(float X, float Z, float Width, float Height, float Yaw, float Foot = -.06f);

    public static void Dress(Node3D layout, string townType, SceneryModels models)
    {
        if (layout.GetNodeOrNull<Node3D>("Land") is not { } land) return;
        switch (townType)
        {
            case TownIds.Sylvan: Grove(land, models); break;
            case TownIds.SwampBestiary: Marsh(land, models); break;
        }
    }

    private static void Grove(Node3D land, SceneryModels models)
    {
        Crossing(land);
        Cluster(land, models, "tree_pedunculate_oak",
        [
            new(-154, -189, 23, 29, .5f), new(-189, -296, 41, 52, 2.8f), new(-44, -374, 37, 44, -1.2f),
            new(18, -414, 67, 77, 1.8f), new(175, -216, 26, 37, 1.1f), new(-115, -93, 14, 16, -.83f),
            new(119, -109, 16, 21, .55f),
        ]);
        Cluster(land, models, "obstacle_old_root",
        [
            new(-113, -95, 24, 9, .4f), new(-166, -242, 36, 14, -1.3f), new(-106, -73, 13, 6, .22f),
        ]);
        Cluster(land, models, "obstacle_moss_twins",
        [
            new(-65, 16, 15, 6, .24f), new(60, 25, 12, 5, -1.1f), new(-147, -192, 21, 11, .8f),
            new(-110, -81, 15, 6, 1.2f), new(-29, -389, 41, 18, 2.8f), new(85, -31, 16, 8, .3f),
            new(-48, 41, 9, 2.6f, .42f), new(45, 42, 10, 3, -.52f),
        ]);
        Cluster(land, models, "obstacle_fern_ledge",
        [
            new(-101, -71, 14, 4, .4f), new(-148, -196, 24, 6, -1.1f), new(-171, -242, 15, 4, 2),
            new(-64, 1, 10, 4, -.3f), new(2, -391, 32, 13, -2.4f), new(68, 10, 10, 5, .9f),
            new(-67, 21, 10, 4, -.64f), new(62, 27, 9, 3, 1.2f), new(39, 43, 7, 2.3f, -1.08f),
            new(-47, 46, 7, 2, .24f),
        ]);
        Cluster(land, models, "wild_under_bracken",
        [
            new(59, 27, 8, 4, .8f), new(-60, 21, 11, 4, -.8f), new(-56, 24, 10, 2, .2f),
            new(-85, -43, 8, 4, .3f), new(-86, -56, 4, 2, -.4f), new(-131, -168, 8, 4, 1.2f),
            new(-140, -176, 6, 3, 1), new(-62, 12, 8, 4, 2.5f), new(-44, 21, 4, 2, -.4f),
            new(65, 14, 9, 5, 1.7f), new(-73, 1, 7, 3, 1.72f), new(56, 32, 5, 2, .8f),
            new(-44, 41, 6, 1.7f, -.43f), new(33, 41, 7, 2, .36f), new(25, 45, 5, 1.5f, -1.2f),
            new(-24, 45, 6, 1.8f, .4f),
        ]);
    }

    private static void Marsh(Node3D land, SceneryModels models)
    {
        Bends(land, "Channel0",
        [
            new(-70, 6, 24, 14, -.8f), new(-115, -95, 40, 26, .5f), new(-157, -183, 33, 23, -.8f),
            new(-158, -372, 50, 31, .26f), new(-24, -399, 46, 30, -.6f),
        ]);
        Cluster(land, models, "tree_bald_cypress",
        [
            new(105, -58, 15, 21, -.2f), new(117, -81, 12, 17, -1), new(-146, -194, 19, 26, .6f),
            new(-211, -299, 36, 55, 2.8f), new(-36, -389, 26, 50, -1.2f), new(132, -148, 21, 36, .4f),
        ]);
        Cluster(land, models, "obstacle_weeping_willow",
        [
            new(-101, -78, 14, 16, 1), new(-157, -218, 31, 34, .2f), new(-12, -393, 38, 41, -.8f),
        ]);
        Cluster(land, models, "obstacle_flooded_arch",
        [
            new(-106, -107, 24, 16, .56f, -1.3f), new(-155, -369, 38, 24, -.16f, -2.4f),
        ]);
        Cluster(land, models, "obstacle_cypress_knees",
        [
            new(68, 20, 13, 6, -1), new(62, 28, 10, 3, .9f), new(-86, -31, 15, 7, 1.7f),
            new(-202, -283, 28, 14, .6f), new(-35, -393, 24, 6, 1.4f), new(-63, 19, 10, 5, 1.62f),
            new(-58, 27, 9, 3, .82f), new(-48, 41, 9, 3.1f, -.28f), new(41, 42, 8, 2.4f, -.54f),
        ]);
        Cluster(land, models, "obstacle_lily_shoal",
        [
            new(66, 9, 12, 2, .3f, .03f), new(31, 40, 13, 2, -.4f, .03f), new(-62, 3, 12, 2, .8f, .03f),
            new(-100, -92, 18, 4, -1, .03f), new(-149, -198, 18, 3, .4f, .03f),
            new(-70, -387, 24, 4, .85f, .03f), new(-54, 30, 14, 3, .36f, .03f), new(54, 37, 8, 2, .9f, .03f),
            new(12, 40, 10, 1.5f, .4f, .03f), new(22, 44, 7, 1.2f, 1.6f, .03f),
        ]);
        Cluster(land, models, "obstacle_swamp_arum",
        [
            new(-64, 7, 10, 6, .7f), new(-96, -67, 8, 4, -1.5f), new(-119, -130, 8, 5, 1.1f),
            new(-126, -321, 18, 6, 2.8f), new(68, 16, 8, 4, 2), new(-59, 14, 7, 3, -.8f),
            new(60, 26, 8, 4, 1.3f), new(-44, 43, 6, 2, .1f), new(32, 44, 6, 2, .84f), new(47, 41, 5, 2, .36f),
            new(-22, 39, 5, 1.6f, .2f),
        ]);
    }

    private static void Cluster(Node3D land, SceneryModels models, string id, ReadOnlySpan<Stand> plants)
    {
        if (models.BattleProp(id) is not { } model) return;
        var places = new List<Transform3D>(plants.Length);
        foreach (var p in plants)
        {
            places.Add(TownWoodland.Place(model, new Vector3(p.X, p.Foot, p.Z), p.Width, p.Height, p.Yaw));
        }

        TownWoodland.Plant(land, model, places, id);
    }

    // Thin ellipses overlap the ends of the layout's square water strips. Stagger
    // their surfaces slightly above the waterline so the overlaps cannot shimmer.
    private static void Bends(Node3D land, string stream, ReadOnlySpan<Stand> bends)
    {
        if (land.GetNodeOrNull<MeshInstance3D>(stream) is not { Mesh: BoxMesh water }) return;
        var pool = new CylinderMesh { RadialSegments = 24, Rings = 0, Height = .05f, Material = water.Material };
        var places = new List<Transform3D>(bends.Length);
        foreach (var b in bends)
        {
            var basis = new Basis(Vector3.Up, b.Yaw) * Basis.FromScale(new Vector3(b.Width, 1, b.Height));
            places.Add(new Transform3D(basis, new Vector3(b.X, .15f + .012f * places.Count, b.Z)));
        }

        TownWoodland.Plant(land, new SceneryModel([(pool, Transform3D.Identity)]), places);
    }

    private static void Crossing(Node3D land)
    {
        if (land.GetNodeOrNull<MeshInstance3D>("Footbridge") is not { Mesh: BoxMesh deck } bridge) return;
        bridge.Visible = false;
        var places = new List<Transform3D>();
        var foot = new Transform3D(bridge.Basis, bridge.Position with { Y = 0 });
        for (var i = -10; i <= 10; i++)
        {
            var x = i * .65f;
            var rise = 1.55f - .033f * x * x;
            var pitch = new Basis(Vector3.Back, Mathf.Atan(-.066f * x));
            var slab = foot * new Transform3D(pitch, new Vector3(x, rise, 0));
            places.Add(slab.ScaledLocal(new Vector3(.69f, .46f, 2.7f)));
            for (var side = -1; side <= 1; side += 2)
            {
                places.Add(slab.TranslatedLocal(new Vector3(0, .88f, side * 1.21f)).ScaledLocal(new Vector3(.75f, .16f, .22f)));
                if (i % 2 != 0) continue;
                var post = foot.TranslatedLocal(new Vector3(x, rise + .53f, side * 1.21f));
                places.Add(post.ScaledLocal(new Vector3(.23f, 1.1f, .23f)));
            }
        }

        var stone = new BoxMesh { Material = deck.Material };
        TownWoodland.Plant(land, new SceneryModel([(stone, Transform3D.Identity)]), places);
    }
}
