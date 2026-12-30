using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Settings;
using EternalWars.Godot.Shared.Map;
using Godot;

namespace EternalWars.Godot.Shared.Effects;

/// <summary>
/// A graphics level (<see cref="GraphicsLevel"/>, ADR-530) put on the renderer and on what draws the scenes. The map's environment takes it in
/// <c>AtmosphereView</c>, the battle's in <c>AtmosphereView.BattleEnvironment</c>; a town layout's authored environment here.
/// </summary>
public static class GraphicsLevels
{
    /// <summary>The shader global the fog of war reads for its nebula (declared in each app's <c>project.godot</c>, 1 there).</summary>
    public const string FogNebula = "fog_nebula";

    private const string AuthoredOcclusion = "authored_ssao";
    private const string AuthoredBloom = "authored_glow";

    /// <summary>
    /// The renderer-wide parts: the 3D scenes' resolution in <paramref name="viewport"/> (left to the budget overlay under <c>--budget</c>, which
    /// renders at a size of its own), the sun's shadow map and its filter, and the fog of war's nebula.
    /// </summary>
    public static void ApplyToRenderer(Viewport viewport, GraphicsLevel level, SceneryLodQuality sceneryLod)
    {
        SceneryBatch.SetLodQuality(viewport, sceneryLod);
        if (!LaunchArguments.Budget)
        {
            viewport.Scaling3DScale = level.RenderScale;
            SceneryBatch.Refresh(viewport);
        }

        RenderingServer.DirectionalShadowAtlasSetSize(level.ShadowAtlas, true);
        RenderingServer.DirectionalSoftShadowFilterSetQuality(level.SoftShadows ? RenderingServer.ShadowQuality.SoftLow : RenderingServer.ShadowQuality.Hard);
        RenderingServer.GlobalShaderParameterSet(FogNebula, level.Nebula ? 1f : 0f);
    }

    /// <summary>The map's sun: its cascades and how far it casts shadows.</summary>
    public static void ApplyToSun(DirectionalLight3D sun, GraphicsLevel level, float? focusDistance, float? battleDepth, bool fitOverview)
    {
        sun.DirectionalShadowMode = level.ShadowSplits switch
        {
            1 => DirectionalLight3D.ShadowMode.Orthogonal,
            2 => DirectionalLight3D.ShadowMode.Parallel2Splits,
            _ => DirectionalLight3D.ShadowMode.Parallel4Splits,
        };
        var coverage = level.SunCoverage(focusDistance, battleDepth, fitOverview);
        sun.DirectionalShadowMaxDistance = coverage.Range;
        sun.DirectionalShadowSplit3 = coverage.LastSplit;
        sun.DirectionalShadowBlendSplits = level.ShadowSplits > 1;
        sun.DirectionalShadowFadeStart = GraphicsLevel.ShadowFadeStart;
    }

    /// <summary>An authored environment (a town layout's): its ambient occlusion and bloom as authored, where the level draws them.</summary>
    public static void ApplyToAuthored(global::Godot.Environment environment, GraphicsLevel level)
    {
        if (!environment.HasMeta(AuthoredOcclusion))
        {
            environment.SetMeta(AuthoredOcclusion, environment.SsaoEnabled);
            environment.SetMeta(AuthoredBloom, environment.GlowEnabled);
        }

        environment.SsaoEnabled = level.Occlusion && (bool)environment.GetMeta(AuthoredOcclusion);
        environment.GlowEnabled = level.Bloom && (bool)environment.GetMeta(AuthoredBloom);
    }
}
