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
        // The stream turns inward under the giants, then narrows at the crossing.
        Bends(land, "Stream3",
        [
            new(-35, -42, 17, 9, -.6f), new(-35, -29, 13, 9, .3f),
            // Leave the full western building site dry, including its edge at x = -25.5.
            new(-36, -10, 15, 8, -.4f), new(-35, 1, 17, 10, .45f),
        ]);
        Crossing(land);
        Cluster(land, models, "tree_pedunculate_oak",
        [
            new(-35, -8, 15, 21, .5f), new(-28, -38, 19, 24, 2.8f),
            new(-12, -48, 12, 16, -1.2f), new(5, -56, 22, 27, 1.8f),
        ]);
        Cluster(land, models, "obstacle_old_root",
        [
            new(-33, -8, 10, 4, .4f), new(-27, -35, 12, 5, -1.3f),
        ]);
        Cluster(land, models, "obstacle_moss_twins",
        [
            new(-36, -24, 8, 4, .8f), new(-32, 2, 8, 3, 1.2f), new(-10, -44, 13, 5, 2.8f),
        ]);
        Cluster(land, models, "obstacle_fern_ledge",
        [
            new(-32, -15, 6, 2, .4f), new(-29, -26, 9, 3, -1.1f), new(-24, -31, 5, 2, 2),
            new(-29.5f, 1, 5, 1.8f, -.3f), new(1, -48, 10, 4, -2.4f),
        ]);
        Cluster(land, models, "wild_under_bracken",
        [
            new(-28, -12, 4, 2, .3f), new(-26, -13, 2, 1.2f, -.4f), new(-24, -26, 4, 2, 1.2f),
            new(-25, -24, 3, 1.5f, 1), new(-26, 6, 4, 2.2f, 2.5f), new(-23, 7, 2, 1, -.4f),
        ]);
    }

    private static void Marsh(Node3D land, SceneryModels models)
    {
        Bends(land, "Channel0",
        [
            new(-30, 2, 13, 8, -.8f), new(-35, -12, 20, 12, .5f),
            new(-29, -26, 13, 9, -.8f), new(-22, -42, 24, 11, .26f), new(-6, -45, 16, 11, -.6f),
        ]);
        Cluster(land, models, "tree_bald_cypress",
        [
            new(-37, -10, 12, 22, .6f), new(-27, -42, 14, 23, 2.8f),
            new(-9, -49, 9, 17, -1.2f),
        ]);
        Cluster(land, models, "obstacle_weeping_willow",
        [
            new(-34, 0, 10, 11, 1), new(-32, -32, 12, 13, .2f), new(1, -43, 13, 14, -.8f),
        ]);
        Cluster(land, models, "obstacle_flooded_arch",
        [
            new(-32, -23, 11, 7, .56f, -.7f), new(-19, -43, 13, 8, -.16f, -1.3f),
        ]);
        Cluster(land, models, "obstacle_cypress_knees",
        [
            new(-34, -9, 8, 4, 1.7f), new(-28, -39, 10, 5, .6f), new(-7, -44, 8, 3, 1.4f),
        ]);
        Cluster(land, models, "obstacle_lily_shoal",
        [
            new(-30, -2, 6, 1.3f, .8f, .03f), new(-32, -16, 8, 2, -1, .03f),
            new(-28, -28, 7, 1.6f, .4f, .03f), new(-14, -43, 8, 2, .85f, .03f),
        ]);
        Cluster(land, models, "obstacle_swamp_arum",
        [
            new(-29, 2, 5, 3, .7f), new(-26, -14, 4, 2, -1.5f), new(-25, -25, 4, 2.4f, 1.1f),
            new(-24, -37, 6, 3, 2.8f),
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

        TownWoodland.Plant(land, model, places);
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
            places.Add(new Transform3D(basis, new Vector3(b.X, .06f + .012f * places.Count, b.Z)));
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
