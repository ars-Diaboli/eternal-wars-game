using System.Runtime.CompilerServices;
using EternalWars.Core.Domain.Presentation;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>
/// Makes a model's mesh sway in the wind (ADR-489): a copy of it whose materials are <c>shaders/foliage.gdshader</c> carrying the plain
/// material's colour, texture, vertex colours, roughness, metalness and alpha cut-out. Trees and the ground clutter are made so when loaded;
/// rocks and the rest keep their materials. How strongly everything sways is the global <c>wind_strength</c> (<see cref="Wind"/>).
/// </summary>
internal static class Foliage
{
    private const string ShaderPath = "res://shared/shaders/foliage.gdshader";
    internal const string SceneryShaderPath = "res://shared/shaders/scenery_detail.gdshader";
    internal const string OpaqueShaderPath = "res://shared/shaders/scenery_opaque.gdshader";
    private const string OpaqueBackShaderPath = "res://shared/shaders/scenery_opaque_back.gdshader";

    /// <summary>The global the foliage shader reads for the wind's strength (0: still).</summary>
    public static readonly StringName Wind = "wind_strength";
    internal const float RiderStrength = 1.65f;
    internal const float PeakGust = 200f * 100f / 5000f * 1.35f;

    private static Shader? _shader;
    private static Shader? _millShader;
    private static Shader? _sceneryShader;
    private static Shader? _opaqueShader;
    private static Shader? _opaqueBackShader;
    private static readonly ConditionalWeakTable<Mesh, Mesh> TextureMeshes = new();
    private static readonly ConditionalWeakTable<Mesh, Mesh> SiteMeshes = new();
    private static readonly ConditionalWeakTable<Material, Dictionary<(float BaseY, float Height), Material>> TextureMaterials = new();

    // The nature pack's two-surface trees use opaque wood followed by cutout leaf cards.
    public static bool HasSeparateWood(ArrayMesh mesh) =>
        _shader is not null && mesh.GetSurfaceCount() == 2 &&
        mesh.SurfaceGetMaterial(0) is ShaderMaterial wood && wood.Shader == _shader &&
        mesh.SurfaceGetMaterial(1) is ShaderMaterial leaves && leaves.Shader == _shader &&
        wood.GetShaderParameter("alpha_scissor").AsSingle() == 0f &&
        leaves.GetShaderParameter("alpha_scissor").AsSingle() > 0f;

    public static bool SupportsBatchParameters(Mesh mesh) => mesh.GetSurfaceCount() > 0 &&
        Enumerable.Range(0, mesh.GetSurfaceCount()).All(i => mesh.SurfaceGetMaterial(i) is ShaderMaterial material && SupportsSurfaceParameters(material));

    /// <summary>Share the static scenery shader for seasonal finishes on reviewed meshes.</summary>
    public static Mesh ScenerySurface(Mesh source, bool site)
    {
        if (SceneryLod.BiasOf(source) <= 0f || SupportsBatchParameters(source))
        {
            return source;
        }

        return site ? SiteMeshes.GetValue(source, static mesh => Adapt(mesh, true))
            : TextureMeshes.GetValue(source, static mesh => Adapt(mesh, false));

        static Mesh Adapt(Mesh mesh, bool site)
        {
            if (mesh is not ArrayMesh sourceArray)
            {
                throw new InvalidDataException("A reviewed scenery LOD needs an array mesh for scenery finishes.");
            }

            ArrayMesh? copy = null;
            var bounds = sourceArray.GetAabb();
            for (var surface = 0; surface < sourceArray.GetSurfaceCount(); surface++)
            {
                var original = sourceArray.SurfaceGetMaterial(surface);
                var adapted = ScenerySurface(original, bounds, site);
                if (adapted == original) continue;
                copy ??= (ArrayMesh)sourceArray.Duplicate();
                copy.SurfaceSetMaterial(surface, adapted);
            }

            return copy ?? sourceArray;
        }
    }

    /// <summary>Preserve authored shaders and adapt plain surfaces for seasonal finishes.</summary>
    public static Material? ScenerySurface(Material? source, Aabb bounds, bool site)
    {
        if (source is null)
        {
            return null;
        }

        if (source is ShaderMaterial shader)
        {
            // Authored and procedural materials keep their original shading.
            if (shader.Shader?.ResourcePath is "res://shared/shaders/mine_mineral.gdshader"
                or "res://shared/shaders/artifact.gdshader" or "res://shared/shaders/guard_idle.gdshader"
                or "res://shared/shaders/site_portal.gdshader" or "res://shared/shaders/site_machinery.gdshader"
                or "res://shared/shaders/site_rainbow.gdshader" or "res://shared/shaders/site_water.gdshader"
                or "res://shared/shaders/mine_motion.gdshader" or "res://shared/shaders/mill_saw.gdshader"
                or "res://shared/shaders/coin_gold.gdshader" or "res://shared/shaders/chest_jewels.gdshader"
                or "res://shared/shaders/red_crystal.gdshader" or "res://shared/shaders/campfire.gdshader"
                or "res://shared/shaders/flask_glass.gdshader" or "res://shared/shaders/site_glow.gdshader") return shader;
            return SupportsSurfaceParameters(shader) ? shader : throw new InvalidDataException(
                $"A reviewed scenery LOD has a material without scenery surface support: {source.ResourceName}.");
        }

        if (source is not BaseMaterial3D plain)
        {
            throw new InvalidDataException($"A reviewed scenery LOD has a material without scenery surface support: {source.ResourceName}.");
        }

        // Keep the small building atlases on their original opaque
        // depth pass and avoid duplicating a mesh just to install a no-op shader.
        if (!site && plain.ResourceName is "Alloy" or "Timber" or "Weathered" &&
            SmallAtlas(plain.AlbedoTexture) && SmallAtlas(plain.NormalTexture) && SmallAtlas(plain.RoughnessTexture))
            return plain;

        // Glass, burning coals and glowing inlays have no texture and need their original blend/emission.
        if (plain.ResourceName.StartsWith("Pickup_", StringComparison.Ordinal) &&
            plain.AlbedoTexture is null && plain.NormalTexture is null && plain.RoughnessTexture is null)
            return plain;

        var variants = TextureMaterials.GetValue(source, static _ => []);
        var key = (BaseY: bounds.Position.Y, Height: bounds.Size.Y);
        if (!variants.TryGetValue(key, out var adapted))
        {
            adapted = Surface(plain, key.BaseY, key.Height, 0f, staticScenery: true);
            if (adapted is not ShaderMaterial compatible || !SupportsSurfaceParameters(compatible))
            {
                throw new InvalidDataException($"A reviewed scenery LOD could not convert material {source.ResourceName}.");
            }

            variants.Add(key, adapted);
        }

        return adapted;

        static bool SmallAtlas(Texture2D? texture) => texture is null ||
            Math.Max(texture.GetWidth(), texture.GetHeight()) <= ModelTextureSets.Light;
    }

    // Bound a gust and a passing rider in the same direction. brush_past fades to zero
    // at a squared distance of 1.18 (radius < 1.09) and foliage.gdshader scales it by 1.8.
    public static float WindReach(Mesh mesh, Material? finish, out bool bounded)
    {
        const float peak = PeakGust + RiderStrength * 1.09f * 1.8f;
        var reach = 0f;
        bounded = true;
        for (var i = 0; i < mesh.GetSurfaceCount(); i++)
        {
            if ((finish ?? mesh.SurfaceGetMaterial(i)) is not ShaderMaterial material) continue;
            var shader = material.Shader;
            if (shader is not null && shader == _shader)
            {
                reach = Math.Max(reach, material.GetShaderParameter("sway_height").AsSingle()
                    * Math.Abs(material.GetShaderParameter("sway").AsSingle()) * peak);
            }
            else if (!IsSceneryShader(shader))
            {
                // A mill's moving blades and unfamiliar vertex shaders can leave the rest box.
                bounded = false;
            }
        }

        return reach;
    }

    /// <summary>
    /// A copy of <paramref name="mesh"/> that sways from <paramref name="baseY"/> up (mesh units), <paramref name="height"/> tall, its top moving
    /// <paramref name="sway"/> of its height; the mesh itself when it has no plain material to carry over.
    /// </summary>
    public static Mesh Swaying(Mesh mesh, float baseY, float height, float sway, bool snow = false, Material? finish = null, int mill = 0, bool tree = false, bool inPlace = false, RegionalFinish region = RegionalFinish.Plain)
    {
        if (mesh is not ArrayMesh source || !ResourceLoader.Exists(ShaderPath))
        {
            return mesh;
        }

        var copy = inPlace ? source : (ArrayMesh)source.Duplicate();
        for (var surface = 0; surface < copy.GetSurfaceCount(); surface++)
        {
            var original = finish ?? copy.SurfaceGetMaterial(surface);
            copy.SurfaceSetMaterial(surface, Surface(original, baseY, height, sway, snow, mill, tree, region));
        }

        return copy;
    }

    // A single-surface model can put the finish directly on its region batch.
    public static Material Surface(Material original, float baseY, float height, float sway, bool snow = false, int mill = 0, bool tree = false,
        RegionalFinish region = RegionalFinish.Plain, bool staticScenery = false)
    {
        if ((_shader ??= GD.Load<Shader>(ShaderPath)) is not { } shader)
        {
            return original;
        }

        var sceneryShader = staticScenery ? SceneryShader(original) : null;
        var surfaceShader = mill != 0 ? (_millShader ??= GD.Load<Shader>("res://shared/shaders/mill.gdshader")) : sceneryShader ?? shader;
        if (surfaceShader is null)
        {
            return original;
        }

        if (original is ShaderMaterial swaying && SupportsSurfaceParameters(swaying))
        {
            var dressed = (ShaderMaterial)swaying.Duplicate();
            if (!snow) dressed.SetShaderParameter("region_finish", (int)region);
            if (snow)
            {
                dressed.SetShaderParameter("snow_covered", true);
            }

            if (mill != 0)
            {
                dressed.Shader = surfaceShader;
                dressed.SetShaderParameter("mill", mill);
            }

            return dressed;
        }

        // Leave mineral surfaces exposed. Timber still catches snow on its upper faces.
        if (original is not BaseMaterial3D plain || snow && plain.ResourceName != "Pickup_timber"
            && plain.ResourceName.StartsWith("Pickup_", StringComparison.Ordinal))
        {
            return original;
        }

        var material = new ShaderMaterial { Shader = surfaceShader };
        material.SetShaderParameter("albedo", plain.AlbedoColor);
        if (plain.AlbedoTexture is { } texture)
        {
            material.SetShaderParameter("albedo_texture", texture);
        }

        material.SetShaderParameter("use_vertex_colour", plain.VertexColorUseAsAlbedo);
        material.SetShaderParameter("roughness", plain.Roughness);
        material.SetShaderParameter("metallic", plain.Metallic);
        ApplyCutout(material, plain);
        material.SetShaderParameter("uv_scale", plain.Uv1Scale);
        material.SetShaderParameter("uv_offset", plain.Uv1Offset);
        if (plain.NormalEnabled && plain.NormalTexture is { } normal)
        {
            material.SetShaderParameter("use_normal_map", true);
            material.SetShaderParameter("normal_texture", normal);
            material.SetShaderParameter("normal_scale", plain.NormalScale);
        }

        if (plain.RoughnessTexture is { } rough)
        {
            material.SetShaderParameter("use_roughness_texture", true);
            material.SetShaderParameter("roughness_texture", rough);
            material.SetShaderParameter("roughness_channel", plain.RoughnessTextureChannel switch
            {
                BaseMaterial3D.TextureChannel.Red => new Vector4(1, 0, 0, 0),
                BaseMaterial3D.TextureChannel.Blue => new Vector4(0, 0, 1, 0),
                BaseMaterial3D.TextureChannel.Alpha => new Vector4(0, 0, 0, 1),
                BaseMaterial3D.TextureChannel.Grayscale => new Vector4(0.333f, 0.333f, 0.334f, 0),
                _ => new Vector4(0, 1, 0, 0),
            });
        }

        // A cut-out leaf lets a little light through (ADR-554).
        material.SetShaderParameter("backlight", plain.Transparency == BaseMaterial3D.TransparencyEnum.AlphaScissor ? 0.25f : 0f);
        if (staticScenery)
        {
            ApplyEmission(material, plain);
            material.SetShaderParameter("cull_backfaces", plain.CullMode == BaseMaterial3D.CullModeEnum.Back);
            material.SetShaderParameter("cull_frontfaces", plain.CullMode == BaseMaterial3D.CullModeEnum.Front);
        }
        material.SetShaderParameter("sway_base", baseY);
        material.SetShaderParameter("sway_height", Math.Max(height, 0.01f));
        material.SetShaderParameter("sway", sway);
        if (tree) material.SetShaderParameter("tree_canopy", true);
        material.SetShaderParameter("snow_covered", snow);
        if (!snow && region != RegionalFinish.Plain) material.SetShaderParameter("region_finish", (int)region);
        if (mill != 0)
        {
            material.SetShaderParameter("mill", mill);
        }

        return material;
    }

    private static void ApplyCutout(ShaderMaterial material, BaseMaterial3D plain)
    {
        var cut = plain.Transparency is BaseMaterial3D.TransparencyEnum.AlphaScissor or BaseMaterial3D.TransparencyEnum.Alpha
            ? Math.Max(plain.AlphaScissorThreshold, 0.3f) : 0f;
        material.SetShaderParameter("alpha_scissor", cut);
        if (cut <= 0 || LaunchArguments.LegacyLeafMips || plain.AlbedoColor.A != 1f || plain.AlbedoTexture is not { } leaves) return;
        var path = leaves.ResourcePath;
        if (!path.StartsWith(SceneryModels.NatureFolder, StringComparison.Ordinal)) return;
        var scales = LeafMipCoverage.Scales(path[SceneryModels.NatureFolder.Length..], cut);
        if (scales.IsEmpty) return;
        material.SetShaderParameter("leaf_mips_1_4", new Vector4(scales[0], scales[1], scales[2], scales[3]) / 1000f);
        material.SetShaderParameter("leaf_mips_5_8", new Vector4(scales[4], scales[5], scales[6], scales[7]) / 1000f);
    }

    // Lava rocks and rifts use white emission multiplied by the painted cracks.
    // Carry the mask through material conversion so only those cracks glow.
    private static void ApplyEmission(ShaderMaterial material, BaseMaterial3D plain)
    {
        if (!plain.EmissionEnabled) return;
        var energy = plain.EmissionEnergyMultiplier;
        var colour = plain.Emission.SrgbToLinear() * energy;
        material.SetShaderParameter("detail_emission", new Vector3(colour.R, colour.G, colour.B));
        if (plain.EmissionTexture is not { } paint) return;
        material.SetShaderParameter("emission_texture", paint);
        material.SetShaderParameter("emission_energy", energy);
        material.SetShaderParameter("multiply_emission", plain.EmissionOperator == BaseMaterial3D.EmissionOperatorEnum.Multiply);
    }

    // Opaque surfaces skip alpha testing. Keep the one-sided face test in
    // the fragment shader for matching sun coverage (ADR-594, ADR-861).
    private static Shader? SceneryShader(Material source) => source switch
    {
        BaseMaterial3D { Transparency: BaseMaterial3D.TransparencyEnum.Disabled, CullMode: BaseMaterial3D.CullModeEnum.Disabled }
            => _opaqueShader ??= GD.Load<Shader>(OpaqueShaderPath),
        BaseMaterial3D { Transparency: BaseMaterial3D.TransparencyEnum.Disabled, CullMode: BaseMaterial3D.CullModeEnum.Back }
            => _opaqueBackShader ??= GD.Load<Shader>(OpaqueBackShaderPath),
        _ => _sceneryShader ??= GD.Load<Shader>(SceneryShaderPath),
    };

    private static bool IsSceneryShader(Shader? shader) =>
        shader?.ResourcePath is SceneryShaderPath or OpaqueShaderPath or OpaqueBackShaderPath;

    private static bool SupportsSurfaceParameters(ShaderMaterial material)
    {
        var foliage = _shader ??= GD.Load<Shader>(ShaderPath);
        var mill = _millShader ??= GD.Load<Shader>("res://shared/shaders/mill.gdshader");
        var shader = material.Shader;
        return shader == foliage || shader == mill || IsSceneryShader(shader);
    }
}
