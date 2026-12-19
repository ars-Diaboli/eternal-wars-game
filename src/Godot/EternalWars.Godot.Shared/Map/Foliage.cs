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

    /// <summary>The global the foliage shader reads for the wind's strength (0: still).</summary>
    public static readonly StringName Wind = "wind_strength";
    internal const float RiderStrength = 1.65f;

    private static Shader? _shader;
    private static Shader? _millShader;

    public static bool CanSnow(Mesh mesh) => _shader is not null &&
        Enumerable.Range(0, mesh.GetSurfaceCount()).All(i => mesh.SurfaceGetMaterial(i) is ShaderMaterial material && material.Shader == _shader);

    // Bound a gust and a passing rider in the same direction. brush_past fades to zero
    // at a squared distance of 1.18 (radius < 1.09) and foliage.gdshader scales it by 1.8.
    public static float WindReach(Mesh mesh, Material? finish)
    {
        const float gust = 200f * 100f / 5000f * 1.35f;
        const float peak = gust + RiderStrength * 1.09f * 1.8f;
        var reach = 0f;
        for (var i = 0; _shader is not null && i < mesh.GetSurfaceCount(); i++)
        {
            if ((finish ?? mesh.SurfaceGetMaterial(i)) is ShaderMaterial material && material.Shader == _shader)
            {
                reach = Math.Max(reach, material.GetShaderParameter("sway_height").AsSingle()
                    * Math.Abs(material.GetShaderParameter("sway").AsSingle()) * peak);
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
    public static Material Surface(Material original, float baseY, float height, float sway, bool snow = false, int mill = 0, bool tree = false, RegionalFinish region = RegionalFinish.Plain)
    {
        if ((_shader ??= GD.Load<Shader>(ShaderPath)) is not { } shader)
        {
            return original;
        }

        var surfaceShader = mill == 0 ? shader : (_millShader ??= GD.Load<Shader>("res://shared/shaders/mill.gdshader"));
        if (original is ShaderMaterial swaying && (swaying.Shader == shader || (_millShader != null && swaying.Shader == _millShader)))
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
        material.SetShaderParameter("alpha_scissor", plain.Transparency is BaseMaterial3D.TransparencyEnum.AlphaScissor or BaseMaterial3D.TransparencyEnum.Alpha
            ? Math.Max(plain.AlphaScissorThreshold, 0.3f) : 0f);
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
}
