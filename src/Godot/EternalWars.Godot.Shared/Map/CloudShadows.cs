using EternalWars.Core.Domain.Presentation;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>Share one immutable cloud texture across all maps, levels and shorelines (ADR-716).</summary>
internal static class CloudShadows
{
    private static ImageTexture? _field;

    public static void Bind(ShaderMaterial material)
    {
        if (LaunchArguments.ProceduralClouds) return;
        if (_field is null)
        {
            const int side = CloudShadowField.Side;
            using var image = Image.CreateFromData(side, side, false, Image.Format.Rgh, CloudShadowField.Build());
            _field = ImageTexture.CreateFromImage(image);
        }

        material.SetShaderParameter("cloud_field", _field);
        material.SetShaderParameter("use_cloud_field", true);
    }
}
