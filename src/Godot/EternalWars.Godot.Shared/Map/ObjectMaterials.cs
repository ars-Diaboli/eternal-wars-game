using Godot;

namespace EternalWars.Godot.Shared.Map;

internal static class ObjectMaterials
{
    // Keep the custom surfaces independent of the textured structure and its winter finish.
    public static void Apply(Mesh mesh, string file, string? prefix, Func<string, Resource> load)
    {
        var albedo = prefix is null ? null : (Texture2D)load(prefix + "_albedo.png");
        var normal = prefix is null ? null : (Texture2D)load(prefix + "_normal.png");
        var orm = prefix is null ? null : (Texture2D)load(prefix + "_orm.png");
        for (var i = 0; i < mesh.GetSurfaceCount(); i++)
        {
            if (mesh.SurfaceGetMaterial(i) is not BaseMaterial3D material)
            {
                continue;
            }

            if (albedo is not null && normal is not null && orm is not null && Applies(file, material.ResourceName))
            {
                material = Paint(material, albedo, normal, orm);
                mesh.SurfaceSetMaterial(i, material);
            }

            var shader = material.ResourceName switch
            {
                "Sails" or "Paddles" => "site_machinery",
                "Glow" => "site_glow",
                "Rainbow" => "site_rainbow",
                "Water" or "Cascade" or "Mana" => "site_water",
                "Portal" => "site_portal",
                "MillSaw" => "mill_saw",
                "MineMotion" => "mine_motion",
                "MineAir" => "mine_air",
                "MineHeat" => "mine_heat",
                "Pickup_matte" or "Pickup_metal" when file == "object_pile_ore.glb" => "mine_mineral",
                "Pickup_metal" when file == "object_pile_mercury.glb" => "mine_mineral",
                "Pickup_metal" when mesh is ArrayMesh tagged &&
                    (tagged.SurfaceGetFormat(i) & Mesh.ArrayFormat.FormatTexUV2) != 0 => "mine_mineral",
                "Pickup_glass" when file == "object_pile_mercury.glb" => "flask_glass",
                "Pickup_fire" => "campfire",
                "Pickup_coins" => "coin_gold",
                "Pickup_jewels" => "chest_jewels",
                "Pickup_165cdc" when file == "object_loot_mages-chest.glb" => "chest_jewels",
                "Pickup_b70e31" when file is "object_pandoras-box.glb" or "object_loot_supply-crates.glb" => "chest_jewels",
                "Pickup_crystal" => "red_crystal",
                _ => null,
            };
            if (shader is not null)
            {
                var effect = new ShaderMaterial
                {
                    ResourceName = material.ResourceName,
                    Shader = GD.Load<Shader>($"res://shared/shaders/{shader}.gdshader"),
                };
                if (shader == "site_water")
                {
                    effect.SetShaderParameter("cascade", material.ResourceName == "Cascade");
                    effect.SetShaderParameter("mana", material.ResourceName == "Mana");
                }
                else if (shader == "site_portal" && file == "object_town-gate.glb")
                {
                    effect.SetShaderParameter("town_gate", true);
                }
                else if (shader == "site_machinery")
                {
                    effect.SetShaderParameter("wheel", material.ResourceName == "Paddles");
                }
                else if (shader == "chest_jewels" && file == "object_pandoras-box.glb")
                {
                    effect.SetShaderParameter("sealed_eye", true);
                }
                else if (shader == "coin_gold" && file == "object_chest.glb")
                {
                    effect.SetShaderParameter("under_lid", true);
                }
                else if (shader is "coin_gold" or "red_crystal" && file is "object_pile_gold.glb" or "object_pile_crystal.glb")
                {
                    effect.SetShaderParameter("loose_pile", true);
                }
                else if (shader == "mine_mineral")
                {
                    effect.SetShaderParameter("stone", material.AlbedoTexture);
                    effect.SetShaderParameter("relief", material.NormalTexture);
                    effect.SetShaderParameter("loose_flask", file == "object_pile_mercury.glb");
                    effect.SetShaderParameter("loose_ore", file == "object_pile_ore.glb");
                    effect.SetShaderParameter("ore_matrix", material.ResourceName == "Pickup_matte");
                }
                mesh.SurfaceSetMaterial(i, effect);
            }
            else if (mesh is ArrayMesh array && (array.SurfaceGetFormat(i) & Mesh.ArrayFormat.FormatColor) != 0)
            {
                material.VertexColorUseAsAlbedo = true;
                var accent = AccentFor(file, material.ResourceName);
                if (accent != Accent.None)
                {
                    // Set this on a model-local material before regional copies and batch caching.
                    var bounds = mesh.GetAabb();
                    if (Foliage.Surface(material, bounds.Position.Y, bounds.Size.Y, 0f, staticScenery: true) is not ShaderMaterial finish)
                        throw new InvalidDataException($"Cannot prepare {file} surface {material.ResourceName}.");
                    finish.ResourceName = material.ResourceName;
                    finish.SetShaderParameter("object_accent", (int)accent);
                    mesh.SurfaceSetMaterial(i, finish);
                }
            }
        }
    }

    // Matches object_accent in scenery_detail.gdshaderinc. Several other objects use the same atlas slots.
    private enum Accent { None, BlackEye, BlueEye, GreenEye, RedEye, Leaves, Stone, Cloth, Armour }

    private static Accent AccentFor(string file, string slot) => (file, slot) switch
    {
        ("object_magi_eye_black.glb", "Weathered" or "Earth") => Accent.BlackEye,
        ("object_magi_eye_blue.glb", "Weathered" or "Earth") => Accent.BlueEye,
        ("object_magi_eye_green.glb", "Weathered" or "Earth") => Accent.GreenEye,
        ("object_magi_eye_red.glb", "Weathered" or "Earth") => Accent.RedEye,
        ("object_buff_clover-field.glb" or "object_bank_forest-glen.glb", "Earth") => Accent.Leaves,
        ("object_buff_clover-field.glb" or "object_bank_forest-glen.glb", "Weathered") => Accent.Stone,
        ("object_loot_corpse.glb", "Pickup_matte") => Accent.Cloth,
        ("object_loot_corpse.glb", "Pickup_metal") => Accent.Armour,
        _ => Accent.None,
    };

    // Opt in only meshes unwrapped for these atlases by site_uv and deposit_uv.
    public static string? Atlas(string file) => file switch
    {
        "object_buff_faerie-ring.glb" or "object_buff_clover-field.glb" or "object_buff_rainbow.glb"
            or "object_bank_forest-glen.glb" or "object_provider_mystical-garden.glb"
            or "object_training_garden-of-revelation.glb" or "object_training_tree-of-knowledge.glb" => "understory",
        // Forest Glen above keeps its bark and foliage. The other banks share the courts' masonry.
        _ when file.StartsWith("object_bank_", StringComparison.Ordinal) => "sepulchre",
        _ when file.StartsWith("object_warehouse_", StringComparison.Ordinal) => "sepulchre",
        _ when file.StartsWith("object_shrine_", StringComparison.Ordinal) => "sepulchre",
        _ when file.StartsWith("object_town_", StringComparison.Ordinal) => "sepulchre",
        "object_marketplace.glb" or "object_tavern.glb" => "sepulchre",
        "object_provider_windmill.glb" or "object_provider_water-wheel.glb" => "sepulchre",
        _ when file.StartsWith("object_border_gate_", StringComparison.Ordinal)
            || file.StartsWith("object_keymaster_", StringComparison.Ordinal)
            || file.StartsWith("object_magi_eye_", StringComparison.Ordinal)
            || file.StartsWith("object_magi_window_", StringComparison.Ordinal)
            || file.StartsWith("object_monolith_", StringComparison.Ordinal) => "sepulchre",
        "object_quest_gate.glb" or "object_garrison.glb" or "object_garrison_vertical.glb"
            or "object_combat-place.glb" or "object_gate_subterranean.glb" or "object_town-gate.glb" => "sepulchre",
        "object_training_arena.glb" or "object_training_colosseum.glb"
            or "object_artifact-merchant.glb" or "object_astrologers-tower.glb" or "object_buff_rally-flag.glb"
            or "object_buff_stables.glb" or "object_buff_temple.glb" or "object_cartographer_surface.glb"
            or "object_cartographer_underground.glb" or "object_den-of-thieves.glb" or "object_hill-fort.glb"
            or "object_loot_lean-to.glb" or "object_loot_warriors-tomb.glb" or "object_obelisk.glb"
            or "object_observatory.glb" or "object_refugee-camp.glb" or "object_sacrificial-altar.glb"
            or "object_sanctuary.glb" or "object_seer-hut.glb" or "object_sign.glb"
            or "object_sphinx.glb" or "object_training_dream-teacher.glb" or "object_training_gazebo.glb"
            or "object_training_learning-stone.glb" or "object_training_library.glb" or "object_training_marletto-tower.glb"
            or "object_training_star-axis.glb" or "object_training_training-grounds.glb" or "object_university.glb"
            or "object_war-academy.glb" or "object_war-machine-factory.glb" or "object_witch-hut.glb"
            or "object_buff_mineral-spring.glb" or "object_buff_magic-well.glb" or "object_buff_mana-vortex.glb"
            or "object_buff_fountain-of-magic.glb" or "object_buff_fountain-of-youth.glb" => "sepulchre",
        "object_deposit_lumber.glb" => "timber_relic",
        "object_deposit_crystal.glb" or "object_deposit_sulfur.glb" or "object_deposit_ore.glb"
            or "object_deposit_gold.glb" or "object_deposit_mercury.glb"
            or "object_mine_crystal.glb" or "object_mine_abandoned_crystal.glb"
            or "object_mine_sulfur.glb" or "object_mine_abandoned_sulfur.glb" => "strata",
        _ when file.StartsWith("object_mine_", StringComparison.Ordinal) => "rural_timber_wagon_fields",
        "object_pile_ore.glb" or "object_pile_sulfur.glb" or "object_pile_crystal.glb" => "strata",
        "object_pile_lumber.glb" or "object_pile_mercury.glb" => "timber_relic",
        "object_chest.glb" or "object_loot_mages-chest.glb" or "object_pandoras-box.glb"
            or "object_loot_supply-crates.glb" or "object_loot_travelers-wagon.glb"
            or "object_loot_campfire.glb" or "object_loot_corpse.glb"
            or "object_border_guard_red.glb" or "object_border_guard_blue.glb"
            or "object_border_guard_black.glb" or "object_border_guard_green.glb"
            or "object_quest_guard.glb" or "object_prison.glb" => "rural_timber_wagon_fields",
        _ => null,
    };

    private static bool Applies(string file, string surface) => file switch
    {
        "object_pile_mercury.glb" => surface == "Pickup_timber",
        _ when Atlas(file) == "understory" => surface == "Earth",
        _ when Atlas(file) == "sepulchre" => surface is "Weathered" or "Timber" or "Alloy" or "Earth",
        _ when Atlas(file) == "strata" => surface is "Weathered" or "Pickup_matte" or "Pickup_metal",
        _ => surface is "Pickup_matte" or "Pickup_metal" or "Pickup_timber" or "Timber" or "Weathered" or "Alloy",
    };

    private static BaseMaterial3D Paint(BaseMaterial3D source, Texture2D albedo, Texture2D normal, Texture2D orm)
    {
        var copy = (BaseMaterial3D)source.Duplicate();
        copy.ResourceName = source.ResourceName;
        copy.AlbedoTexture = albedo;
        copy.NormalTexture = normal;
        var metal = source.ResourceName is "Pickup_metal" or "Alloy";
        copy.NormalScale = metal ? 0.38f : 0.8f;
        copy.RoughnessTexture = orm;
        copy.RoughnessTextureChannel = BaseMaterial3D.TextureChannel.Green;
        copy.Roughness = metal ? 0.54f : 0.96f;
        copy.AOEnabled = true;
        copy.AOTexture = orm;
        copy.AOTextureChannel = BaseMaterial3D.TextureChannel.Red;
        // The blue channel in these natural atlases marks non-metal surfaces.
        copy.MetallicTexture = null;
        return copy;
    }
}
