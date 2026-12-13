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

    private static Shader? _shader;

    /// <summary>
    /// A copy of <paramref name="mesh"/> that sways from <paramref name="baseY"/> up (mesh units), <paramref name="height"/> tall, its top moving
    /// <paramref name="sway"/> of its height; the mesh itself when it has no plain material to carry over.
    /// </summary>
    public static Mesh Swaying(Mesh mesh, float baseY, float height, float sway)
    {
        if (mesh is not ArrayMesh source || (_shader ??= ResourceLoader.Exists(ShaderPath) ? GD.Load<Shader>(ShaderPath) : null) is not { } shader)
        {
            return mesh;
        }

        var copy = (ArrayMesh)source.Duplicate();
        for (var surface = 0; surface < copy.GetSurfaceCount(); surface++)
        {
            if (copy.SurfaceGetMaterial(surface) is not BaseMaterial3D plain)
            {
                continue;
            }

            var material = new ShaderMaterial { Shader = shader };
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
            copy.SurfaceSetMaterial(surface, material);
        }

        return copy;
    }
}
