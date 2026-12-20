using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>Filter highlights from unresolved map normals once, in Forward+'s own lighting pass (ADR-723).</summary>
internal static class MapSpecular
{
    private const string Limiter = "rendering/anti_aliasing/screen_space_roughness_limiter/";
    private static readonly StringName WaterSparkle = "map_specular_aa";
    private static bool _active;

    public static void Apply(bool active)
    {
        if (_active == active) return;
        _active = active;

        // The limiter sees the final normal, including normal maps and transparent water.
        // Keep the project's blur cap and restore its settings when leaving the map.
        var enabled = ProjectSettings.GetSettingWithOverride(Limiter + "enabled").AsBool();
        var amount = ProjectSettings.GetSettingWithOverride(Limiter + "amount").AsSingle();
        var limit = ProjectSettings.GetSettingWithOverride(Limiter + "limit").AsSingle();
        RenderingServer.ScreenSpaceRoughnessLimiterSetActive(enabled, active ? Math.Max(0.36f, amount) : amount, limit);
        RenderingServer.GlobalShaderParameterSet(WaterSparkle, active);
    }
}
