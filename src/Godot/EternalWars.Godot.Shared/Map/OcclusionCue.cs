using Godot;

namespace EternalWars.Godot.Shared.Map;

internal static class OcclusionCue
{
    internal static QuadMesh Create(MapViewContext context, Texture2D? mask, bool rider = false)
    {
        var material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shared/shaders/occluded_anchor.gdshader") };
        material.SetShaderParameter("rider", rider);
        material.SetShaderParameter("hidden", !rider && context.AnnotationsHidden);
        if (mask is not null)
        {
            material.SetShaderParameter("fog_mask", mask);
        }

        return new QuadMesh { Size = Vector2.One * (rider ? 0.49f : 0.30f), Material = material };
    }
}
