using EternalWars.Core.Domain.Settings;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>Texture paths relative to models/ for a named piece of the walkable pack.</summary>
public readonly record struct CoverFinish(string Albedo, string? Normal, float Strength)
{
    public static CoverFinish For(string model, string light, GraphicsQuality quality)
    {
        if (quality == GraphicsQuality.Low) return new(light, null, 0f);

        var high = quality != GraphicsQuality.Medium;
        var file = Path.GetFileName(light);
        // The small original atlases and the two woodland sheets have new paired finishes.
        // The others already have matching maps, apart from the larger alpine and scree sets.
        var painted = light.StartsWith("clutter/textures/", StringComparison.Ordinal) ||
            file.EndsWith("_woodland_albedo.png", StringComparison.Ordinal);
        var gravel = light.StartsWith("scenery/", StringComparison.Ordinal);
        var reduced = gravel || file.EndsWith("_alpine_albedo.png", StringComparison.Ordinal);
        var colour = painted || (high && reduced)
            ? (high ? "cover/" : "cover/256/") + file
            : high ? light.Replace("/256/", "/", StringComparison.Ordinal) : light;
        var strength = Relief(model, file);
        if (strength == 0f) return new(colour, null, 0f);

        var normal = colour.Replace("_albedo.png", "_normal.png", StringComparison.Ordinal);
        if (gravel)
        {
            var mesh = ScreeArt.For(model)!.Mesh["scenery_".Length..];
            normal = (high ? "cover/" : "scenery/256/textures/") + mesh + "_normal.png";
        }

        return new(colour, normal, strength);
    }

    // Thin blades, petal tips and tiny fragments lose the relief at travel distance.
    // Many share an atlas with much wider leaves or larger fragments.
    private static float Relief(string model, string file) => file switch
    {
        "clutter_bearberry_meadow_albedo.png" => model switch
        {
            "clutter_arrowhead" or "clutter_bog_arum" or "clutter_bogbean" or "clutter_frogbit" or
            "clutter_marsh_marigold" or "clutter_plantain" or "clutter_primrose" or "clutter_trailing_ivy" or
            "clutter_water_plantain" or "clutter_white_water_lily" or "clutter_wild_mint" or
            "clutter_wild_strawberry" or "clutter_wood_sorrel" => 0.8f,
            _ => 0f,
        },
        "clutter_bramble_runner_woodland_albedo.png" => model switch
        {
            "clutter_spruce_tip" or "clutter_dry_fronds" => 0f,
            "clutter_creeping_ivy" or "clutter_grapevine" or "clutter_sorrel_litter" => 0.65f,
            _ => 0.85f,
        },
        _ => model switch
        {
            "clutter_alder_snaglet" or "clutter_bark_curls" or "clutter_birch_drift" or "clutter_broken_birch" or
            "clutter_bracket_bark" or "clutter_bolete_bank" or "clutter_corpse_fingers" or "clutter_mouldwood" or
            "clutter_sallow_caps" or "clutter_saltwood" or "clutter_palm_rib" => 0.85f,
            "clutter_bladderwrack" or "clutter_frost_rosette" or "clutter_jade_rosette" or "clutter_lotus_bud" or
            "clutter_plague_dock" or "clutter_sea_kale" or "clutter_velvet_rosettes" => 0.65f,
            "clutter_rocky-ground_grit" or "clutter_ice_snow-dust" or "clutter_subterranean_silt" or
            "clutter_cursed-lands_ash" => 0f,
            "clutter_barnacle_flint" or "clutter_clay_scales" or "clutter_cotton_shingle" or
            "clutter_frost_ridge" or "clutter_granite_pebbles" or "clutter_halite_crust" or "clutter_iron_nodules" or
            "clutter_lichen_plates" or "clutter_living_stones" or "clutter_moss_talus" or "clutter_mussel_bed" or
            "clutter_pebble_crescent" or "clutter_quartz_scatter" or "clutter_quartz_splinter" or
            "clutter_rill_shingle" or "clutter_rubble_heath" or "clutter_scallop" or "clutter_scree" or
            "clutter_shale_fan" or "clutter_shield_lichen" or "clutter_silver_lichen" or "clutter_slate_teeth" or
            "clutter_split_basalt" or "clutter_split_granite" or "clutter_split_shale" or "clutter_tide_pebbles" or
            "clutter_willow_grit" => 0.9f,
            _ when file.StartsWith("cover_", StringComparison.Ordinal) || ScreeArt.For(model) is not null => 0.8f,
            _ => 0f,
        },
    };
}
