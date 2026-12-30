namespace EternalWars.Core.Domain.Presentation;

/// <summary>Earlier cuts that keep the projected outline at all five sun angles (ADR-859).</summary>
public readonly record struct SceneryShadowBands(bool Middle, bool Far)
{
    // At two thirds scale the existing hysteresis selects middle below 225 px
    // and far below 67.5 px. Reverse transitions occur above 240 and at 75 px.
    public const float Scale = 2f / 3f;

    public bool Allows(SceneryDetail colour, SceneryDetail shadow) =>
        (Middle && colour == SceneryDetail.Full && shadow == SceneryDetail.Medium) ||
        (Far && colour == SceneryDetail.Medium && shadow == SceneryDetail.Low);

    // Keep fine branches, cutouts and other sensitive edges on the camera
    // level for the affected transition. Living trees have their own caster.
    public static SceneryShadowBands For(string mesh) => mesh switch
    {
        "deadtree_shattered_chestnut_mesh" => new(true, true),
        "deadtree_bleached_snag_mesh" => new(true, false),
        "deadtree_charred_oak_mesh" or "deadtree_windthrow_mesh" => new(false, true),

        "obstacle_yellow_flag_mesh" or "obstacle_reed_shingle_mesh" or "obstacle_antler_mire_mesh" => default,
        "obstacle_peat_bluff_mesh" or "obstacle_grass_pedestal_mesh" or
        "object_dwelling_neutral_bandit_mesh" => new(false, true),
        "obstacle_date_palm_mesh" or "obstacle_reed_crescent_mesh" or "obstacle_straw_skirt_mesh" or
        "obstacle_windrush_mesh" or "obstacle_sea_holly_mesh" or "obstacle_abandoned_nest_mesh" or
        "obstacle_ivy_crag_mesh" or "obstacle_fan_palm_mesh" or "obstacle_swamp_arum_mesh" or
        "obstacle_bramble_wall_mesh" or "obstacle_white_snags_mesh" or "obstacle_lily_shoal_mesh" or
        "obstacle_tide_arch_mesh" or "obstacle_desert_rose_mesh" or "obstacle_straw_hummocks_mesh" or
        "obstacle_widow_oak_mesh" or "obstacle_oat_hummock_mesh" or "obstacle_lace_willow_mesh" or
        "object_training_arena_mesh" or "object_shrine_3_warcry_mesh" or "object_shrine_1_mesh" or
        "object_dwelling_inferno_mesh" or "object_dwelling_necropolis_skeleton_mesh" => new(true, false),

        _ when mesh.StartsWith("obstacle_", StringComparison.Ordinal) ||
               mesh.StartsWith("building_", StringComparison.Ordinal) || IsSite(mesh) => new(true, true),
        _ => default,
    };

    private static bool IsSite(string mesh) =>
        mesh.StartsWith("object_", StringComparison.Ordinal) &&
        mesh is not ("object_chest_mesh" or "object_pandoras-box_mesh") &&
        !mesh.StartsWith("object_artifact_", StringComparison.Ordinal) &&
        !mesh.StartsWith("object_pile_", StringComparison.Ordinal) &&
        !mesh.StartsWith("object_magi_eye_", StringComparison.Ordinal) &&
        (!mesh.StartsWith("object_loot_", StringComparison.Ordinal) ||
            mesh is "object_loot_warriors-tomb_mesh" or "object_loot_lean-to_mesh");
}
