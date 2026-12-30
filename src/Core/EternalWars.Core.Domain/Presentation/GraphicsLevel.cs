using EternalWars.Core.Domain.Settings;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>
/// What a graphics level (<see cref="InterfaceSettings.Graphics"/>, ADR-530) draws, on the adventure map, in battle and in the town scene: each
/// lower level draws nothing a higher one does not, and leaves out first what costs most for the least of the look. <see cref="High"/> is the
/// whole look. Looks only; the atmosphere setting still turns the mood's parts (the occlusion, the mist, the fireflies among them) off on its own.
/// </summary>
/// <param name="Occlusion">Screen-space ambient occlusion, where the scene has it (with its depth pre-pass, the dearest part of the look).</param>
/// <param name="Bloom">The glow of what is brighter than white (pickups, lava, spells).</param>
/// <param name="VolumetricMist">The valley mist as a volume of fog; without it, the environment's height fog in its place.</param>
/// <param name="Fireflies">The share of the dusk's fireflies drawn, 0–1.</param>
/// <param name="Nebula">The fog of war's nebula behind its stars.</param>
/// <param name="ShadowAtlas">The size of the sun's shadow map, in texels a side.</param>
/// <param name="ShadowSplits">How many cascades the map's sun splits its shadows into (1, 2 or 4).</param>
/// <param name="SoftShadows">Whether shadow edges are filtered soft.</param>
/// <param name="ShadowDistance">How far from the camera the map's sun casts shadows, in metres (a tile a metre).</param>
/// <param name="RenderScale">The 3D scenes' resolution as a share of the window's (the UI stays sharp).</param>
/// <param name="ModelTextures">
/// The texture set the map's scenery and object models are drawn from (<see cref="ModelTextureSets"/>, ADR-552): their pictures' largest
/// side in pixels. Read when a map is loaded.
/// </param>
public sealed record GraphicsLevel(
    bool Occlusion, bool Bloom, bool VolumetricMist, float Fireflies, bool Nebula, int ShadowAtlas, int ShadowSplits, bool SoftShadows,
    float ShadowDistance, float RenderScale, int ModelTextures)
{
    /// <summary>The whole look (the renderer's own shadow settings, the full resolution, the models' full textures).</summary>
    public static GraphicsLevel High { get; } = new(
        Occlusion: true, Bloom: true, VolumetricMist: true, Fireflies: 1f, Nebula: true, ShadowAtlas: 4096, ShadowSplits: 4, SoftShadows: true,
        ShadowDistance: 100f, RenderScale: 1f, ModelTextures: ModelTextureSets.Full);

    /// <summary>Full textures, height fog, half the fireflies and no ambient occlusion.</summary>
    public static GraphicsLevel Medium { get; } = High with
    {
        Occlusion = false, VolumetricMist = false, Fireflies = 0.5f,
    };

    /// <summary>Also no bloom, fireflies or nebula, smaller hard shadows nearer the camera, and the 3D drawn at three quarters of the window.</summary>
    public static GraphicsLevel Low { get; } = Medium with
    {
        Bloom = false, Fireflies = 0f, Nebula = false, ShadowAtlas = 2048, ShadowSplits = 2, SoftShadows = false, ShadowDistance = 60f,
        RenderScale = 0.75f, ModelTextures = ModelTextureSets.Light,
    };

    /// <summary>Return both settings so leaving the wide map also restores the usual last split (ADR-860).</summary>
    public (float Range, float LastSplit) SunCoverage(float? focusDistance, float? battleDepth, bool fitOverview)
    {
        const float usualSplit = 0.5f;
        if (battleDepth is { } depth) return (BattleShadowRange(depth), usualSplit);
        if (ShadowSplits != 4 || focusDistance is not { } distance) return (ShadowDistance, usualSplit);

        var range = Math.Min(ShadowDistance, Math.Max(24f, distance * 2f));
        if (!fitOverview || distance <= 20f) return (range, usualSplit);

        // Ease the third boundary in as the camera tilts overhead. At 28 m the
        // lowest ground is within 38.9 m of view depth, ahead of the 39.36 m fade.
        var t = Math.Min(1f, (distance - 20f) / 8f);
        var smooth = t * t * (3f - (2f * t));
        return (Math.Min(range, 48f), float.Lerp(usualSplit, 0.33f, smooth));
    }

    public const float ShadowFadeStart = 0.82f;

    // Keep the entire board and the two metres behind the last row ahead of the fade.
    public float BattleShadowRange(float farRowDepth) => Math.Min(ShadowDistance, (farRowDepth + 2f) / ShadowFadeStart);

    /// <summary>Whole-game video memory ceiling, including any retained scenes (ADR-750).</summary>
    public static long VideoMemoryBytes(GraphicsQuality quality) => (quality switch
    {
        GraphicsQuality.Low => 1_900L,
        GraphicsQuality.Medium => 3_800L,
        _ => 5_700L,
    }) * 1024 * 1024;

    /// <summary>What <paramref name="quality"/> draws (one the game does not know draws the whole look).</summary>
    public static GraphicsLevel Of(GraphicsQuality quality) => quality switch
    {
        GraphicsQuality.Medium => Medium,
        GraphicsQuality.Low => Low,
        _ => High,
    };
}
