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
            material.SetShaderParameter("sway_base", baseY);
            material.SetShaderParameter("sway_height", Math.Max(height, 0.01f));
            material.SetShaderParameter("sway", sway);
            copy.SurfaceSetMaterial(surface, material);
        }

        return copy;
    }
}
