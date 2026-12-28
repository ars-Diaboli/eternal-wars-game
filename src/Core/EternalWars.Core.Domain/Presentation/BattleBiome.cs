using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using static EternalWars.Core.Domain.Map.TerrainType;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>Art roles for one battlefield (ADR-737). The same scenery family can have very different horizons.</summary>
public sealed record BattleBiome(
    TerrainType Wear, string Skyline, string Landmark, string Brush, string Small, string Big,
    string Litter, string Tuft, string? Flank, int Density = 70)
{
    public static BattleBiome Of(TerrainType terrain) => terrain switch
    {
        Grass => new(Dirt, "tree_pedunculate_oak", "tree_silver_birch", "shrub_common_hazel",
            "obstacle_ivy_boulder", "obstacle_ivy_crag", "clutter_white_clover", "clutter_meadow_grass", null, 100),
        Dirt => new(Grass, "tree_scots_pine", "tree_rowan", "shrub_common_barberry",
            "obstacle_split_stump", "obstacle_earth_root_plate", "clutter_wood_chips", "clutter_seed_grass", "obstacle_timber_stack"),
        ForestFloor => new(Dirt, "tree_european_beech", "tree_silver_fir", "shrub_black_elder",
            "obstacle_ivy_boulder", "obstacle_strangler_roots", "clutter_oak_litter", "clutter_wood_fern", null, 100),
        Highlands => new(RockyGround, "tree_windswept_pine", "obstacle_perched_granite", "shrub_mountain_pine",
            "obstacle_lichen_erratic", "obstacle_gneiss_fold", "clutter_trumpet_gentian", "clutter_alpine_fescue", "tree_subalpine_fir", 56),

        Snow => new(Ice, "scenery_landmark_snowbound_fir", "scenery_landmark_hoarfrost_thicket", "obstacle_white_snags",
            "scenery_landmark_glacial_lone_boulder", "obstacle_snow_tor", "clutter_frost_rosette", "clutter_frost_ridge", "deadtree_winter_elm", 58),
        Ice => new(Snow, "scenery_landmark_rime_needles", "scenery_landmark_calving_cathedral", "obstacle_blue_fissure",
            "scenery_landmark_glacial_lone_boulder", "scenery_landmark_glacial_stepped_ledges", "clutter_quartz_scatter", "clutter_frost_ridge", "obstacle_tilted_slate", 42),
        Tundra => new(Highlands, "tree_mountain_birch", "obstacle_amber_larch", "shrub_dwarf_birch",
            "obstacle_lichen_crown", "obstacle_twin_tors", "clutter_crowberry", "clutter_heather", "shrub_downy_willow", 59),
        StoneCircles => new(Tundra, "tree_alpine_larch", "scenery_landmark_crown_of_stones", "shrub_common_juniper",
            "obstacle_glacial_erratic", "obstacle_riven_tor", "clutter_lichen_plates", "clutter_split_granite", "obstacle_balanced_cairn", 44),

        Rough => new(Dirt, "obstacle_ochre_hoodoos", "obstacle_fortress_mesa", "obstacle_rye_scarp",
            "obstacle_sandstone_steps", "obstacle_caprock", "clutter_chalk_chips", "clutter_wind_tussock", "obstacle_sage_crown", 47),
        Wasteland => new(Rough, "deadtree_dry_thorn", "obstacle_clay_spires", "obstacle_ivory_thorn",
            "obstacle_iron_nodules", "obstacle_fault_block", "clutter_ash_gravel", "clutter_burnt_stubble", "obstacle_bleached_ribs", 48),
        Sand => new(Rough, "tree_date_palm", "obstacle_wind_arch", "obstacle_blue_agave",
            "obstacle_sandstone_wave", "obstacle_caprock_twins", "clutter_sandstone_flakes", "clutter_needlegrass", "obstacle_caravan_cart", 37),
        Beach => new(Sand, "tree_coconut_palm", "obstacle_wave_arch", "obstacle_sea_holly",
            "obstacle_sea_cobbles", "obstacle_mussel_outcrop", "clutter_tide_pebbles", "clutter_marram", "obstacle_grounded_skiff", 51),

        Swamp => new(Dirt, "tree_bald_cypress", "obstacle_curtain_willow", "obstacle_cypress_knees",
            "obstacle_moss_twins", "obstacle_peat_bluff", "clutter_marsh_marigold", "clutter_sedge", "obstacle_pitcher_bog", 62),
        ShallowWater or Water => new(Beach, "tree_red_mangrove", "obstacle_sunken_arcade", "obstacle_reed_crescent",
            "obstacle_reed_shingle", "obstacle_rockbound_mangrove", "clutter_duckweed", "clutter_ribbon_weed", "obstacle_broken_jetty", 48),
        CursedLands => new(Wasteland, "deadtree_gnarled_oak", "obstacle_chapel_fall", "obstacle_mourning_broom",
            "obstacle_ram_cairn", "obstacle_bound_menhir", "clutter_raven_moult", "clutter_grey_tussock", "obstacle_leaning_graves", 60),
        Lava => new(CoalMine, "scenery_landmark_ashen_chimneys", "scenery_landmark_furnace_crown", "obstacle_obsidian_scree",
            "scenery_landmark_smoky_lone_boulder", "obstacle_volcanic_teeth", "clutter_ash_gravel", "clutter_split_basalt", "obstacle_roped_lava", 58),
        Subterranean => new(RockyGround, "scenery_landmark_dripstone_organ", "scenery_landmark_amethyst_grotto", "scenery_landmark_glowcap_court",
            "scenery_landmark_veined_lone_boulder", "obstacle_karst_needles", "clutter_quartz_splinter", "clutter_split_shale", "obstacle_amethyst_pocket", 85),
        CoalMine => new(Subterranean, "scenery_landmark_anthracite_fins", "scenery_landmark_pithead_gallows", "scenery_landmark_buried_rails",
            "obstacle_iron_nodules", "scenery_landmark_slack_mountain", "clutter_pit_spoil", "clutter_split_coal", "obstacle_broken_rails", 43),
        RockyGround or Rock => new(Highlands, "obstacle_karst_needles", "obstacle_basalt_organ", "obstacle_lichen_wall",
            "obstacle_granite_erratic", "obstacle_folded_gneiss", "clutter_granite_pebbles", "clutter_scree", "obstacle_violet_schist", 55),
        _ => throw new ArgumentOutOfRangeException(nameof(terrain)),
    };

    // Preserve the family when a custom map supplies an otherwise impassable terrain.
    public static TerrainType Surface(TerrainType terrain) => TerrainCatalog.Default.IsPassable(terrain)
        ? terrain : SceneryFamilies.Of(terrain) == SceneryFamilies.Wet ? ShallowWater : RockyGround;

    public static bool Bright(TerrainType terrain) => terrain is Snow or Ice or Sand or Beach or Rough or Wasteland or ShallowWater;
}
