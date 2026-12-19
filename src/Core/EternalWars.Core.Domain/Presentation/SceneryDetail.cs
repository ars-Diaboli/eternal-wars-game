using EternalWars.Core.Domain.Settings;

namespace EternalWars.Core.Domain.Presentation;

public enum SceneryDetail { Full, Medium, Low }

public static class SceneryDetailBands
{
    /// <summary>The screen-size multiplier the scenery LOD quality applies before geometry and texture selection.</summary>
    public static float ScalePixels(float pixels, SceneryLodQuality quality) => pixels * (quality switch
    {
        SceneryLodQuality.High => 1.35f,
        SceneryLodQuality.Low => 0.75f,
        _ => 1f,
    });

    /// <summary>Keep the current level inside its overlap. A new batch starts on the more detailed side.</summary>
    public static SceneryDetail Select(float pixels, SceneryDetail? previous) => pixels switch
    {
        > 160 => SceneryDetail.Full,
        > 150 when previous is null or SceneryDetail.Full => SceneryDetail.Full,
        < 45 => SceneryDetail.Low,
        < 50 when previous is SceneryDetail.Low => SceneryDetail.Low,
        _ => SceneryDetail.Medium,
    };

    /// <summary>Use the same screen-size adjustment for geometry and its texture detail.</summary>
    public static SceneryDetail Select(float pixels, SceneryDetail? previous, SceneryLodQuality quality) =>
        Select(ScalePixels(pixels, quality), previous);

    /// <summary>The largest texture side sampled by each geometry level.</summary>
    public static int TextureSide(SceneryDetail detail) => detail switch
    {
        SceneryDetail.Full => ModelTextureSets.Full,
        SceneryDetail.Medium => ModelTextureSets.Full / 2,
        _ => ModelTextureSets.Light,
    };
}
