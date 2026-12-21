namespace EternalWars.Core.Domain.Presentation;

/// <summary>Shared stone and nature meshes, fitted to each original footprint. Nature finishes are PBR sets, landmarks use scenery textures.</summary>
public sealed record ScreeArt(string Texture, int Degrees, float Width, float Height, float Depth)
{
    public const string Shared = "obstacle_obsidian_scree";
    public string Mesh { get; init; } = Shared;
    public string? EmissionTexture { get; init; }

    public static ScreeArt? For(string name) => name switch
    {
        Shared => new("obstacle_obsidian_scree_rock", 0, 1.57f, 0.53f, 1.4642f),
        "obstacle_salt_ridge" => new("obstacle_salt_ridge_badlands", 180, 3.84f, 0.9709f, 2.3335f) { Mesh = "scenery_talus" },
        "obstacle_river_shingle" => new("obstacle_river_shingle_rock", 90, 1.28f, 0.42f, 1.2486f),
        "scenery_landmark_sulphur_throat" => new("textures/fire_sinkhole.png", 45, 2f, 0.6698f, 1.9591f),
        "scenery_landmark_broken_caldera" => new("textures/wall_fire.png", 135, 3f, 0.8513f, 2.9387f) { EmissionTexture = TerrainArt.RiftEmission },
        "scenery_landmark_ochre_erratic_field" => new("textures/wall_dry.png", 225, 2f, 0.7148f, 1.9591f),
        "scenery_landmark_slack_mountain" => new("textures/adit_coal.png", 180, 3f, 1.0201f, 2.9509f) { Mesh = "scenery_erratics" },
        "scenery_landmark_frozen_rootball" => new("textures/frozen_rootball_albedo.png", 0, 1.9998f, 0.71f, 1.9998f) { Mesh = "scenery_knolls" },
        "scenery_volcano_medium_fire" => new("textures/volcano_medium_fire_albedo.png", 0, 3.8455f, 1.8239f, 3.9047f) { Mesh = "scenery_volcanic_cone" },
        "scenery_volcano_medium_fire_caldera" => new("textures/volcano_medium_fire_caldera_albedo.png", 180, 3.8413f, 1.9238f, 3.9009f) { Mesh = "scenery_volcanic_cone" },
        "scenery_volcano_large_fire" => new("textures/volcano_large_fire_albedo.png", 90, 4.9359f, 2.4181f, 4.8864f) { Mesh = "scenery_volcanic_cone" },
        "scenery_landmark_buried_rails" => new("textures/buried_rails_albedo.png", 0, 2.9998f, 0.4175f, 1.9998f) { Mesh = "scenery_shingle" },
        "clutter_ochre_gravel" => new("textures/clutter_ochre_gravel_albedo.png", 270, 0.233f, 0.037f, 0.1672f) { Mesh = "scenery_shingle" },
        "clutter_ash_gravel" => new("textures/clutter_ash_gravel_albedo.png", 0, 0.239f, 0.032f, 0.1797f) { Mesh = "scenery_shingle" },
        "clutter_flint_shingle" => new("textures/clutter_flint_shingle_albedo.png", 180, 0.297f, 0.032f, 0.197f) { Mesh = "scenery_shingle" },
        "scenery_landmark_sootbriar" => new("textures/sootbriar_albedo.png", 90, 1.9998f, 0.4931f, 1.9898f) { Mesh = "scenery_brake" },
        "scenery_landmark_charred_coppice" => new("textures/charred_coppice_albedo.png", 270, 1.9998f, 0.513f, 1.9591f) { Mesh = "scenery_brake" },
        "scenery_landmark_brash_ice_field" => new("textures/brash_ice_field_albedo.png", 0, 1.9998f, 0.6505f, 1.9689f) { Mesh = "scenery_moraine" },
        "scenery_landmark_ochre_river_stones" => new("textures/ochre_river_stones_albedo.png", 180, 0.9998f, 0.4423f, 0.9895f) { Mesh = "scenery_moraine" },
        "clutter_fossil_bed" => new("textures/clutter_fossil_bed_albedo.png", 0, 0.269f, 0.047f, 0.1867f) { Mesh = "scenery_fossil" },
        "clutter_sandstone_flakes" => new("textures/clutter_sandstone_flakes_albedo.png", 180, 0.281f, 0.048f, 0.2087f) { Mesh = "scenery_fossil" },
        "obstacle_iron_nodules" => new("textures/obstacle_iron_nodules_albedo.png", 180, 1.37f, 0.76f, 1.2129f) { Mesh = "scenery_hummock" },
        "tree_blue_spruce" => new("textures/tree_blue_spruce_albedo.png", 0, 8.1543f, 12.0f, 7.2331f) { Mesh = "tree_engelmann_spruce" },
        "tree_engelmann_spruce" => new("textures/tree_engelmann_spruce_albedo.png", 180, 10.384f, 16.0f, 10.6719f) { Mesh = "tree_engelmann_spruce" },
        "tree_black_spruce" => new("textures/tree_black_spruce_albedo.png", 0, 5.5339f, 15.0f, 5.7009f) { Mesh = "tree_subalpine_fir" },
        "tree_subalpine_fir" => new("textures/tree_subalpine_fir_albedo.png", 180, 6.3576f, 16.0f, 6.2931f) { Mesh = "tree_subalpine_fir" },
        "tree_european_larch" => new("textures/tree_european_larch_albedo.png", 0, 7.4862f, 16.0f, 7.7024f) { Mesh = "tree_eastern_hemlock" },
        "tree_western_redcedar" => new("textures/tree_western_redcedar_albedo.png", 180, 8.2794f, 18.0f, 9.0183f) { Mesh = "tree_eastern_hemlock" },
        "tree_norway_spruce" => new("textures/tree_norway_spruce_albedo.png", 90, 9.1614f, 16.0f, 8.3091f) { Mesh = "tree_eastern_hemlock" },
        "tree_silver_fir" => new("textures/tree_silver_fir_albedo.png", 270, 9.7431f, 19.0f, 10.244f) { Mesh = "tree_eastern_hemlock" },
        "tree_eastern_hemlock" => new("textures/tree_eastern_hemlock_albedo.png", 0, 8.8323f, 17.0f, 9.0823f) { Mesh = "tree_eastern_hemlock" },
        "obstacle_lichen_crown" => new("obstacle_lichen_crown_tundra", 90, 5.6631f, 3.9052f, 4.798f) { Mesh = "obstacle_riven_tor" },
        "obstacle_moss_matriarch" => new("obstacle_moss_matriarch_foliage", 180, 6.6f, 9.5154f, 6.2292f) { Mesh = "obstacle_bald_cypress" },
        _ => null,
    };
}
