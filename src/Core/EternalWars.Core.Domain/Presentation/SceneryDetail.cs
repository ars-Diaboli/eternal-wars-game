using EternalWars.Core.Domain.Settings;

namespace EternalWars.Core.Domain.Presentation;

public enum SceneryDetail { Full, Medium, Low }

public static class SceneryDetailBands
{
    /// <summary>Below this focus distance living trees, dead trees and ground cover use smaller spatial groups.</summary>
    public const float CloseRegionDistance = 12f;

    // The two native cuts are D and D / 3.5. Keep both away from the selected level:
    // 140 / 40 for full and lower medium, 180 / 51.4 for low and upper medium.
    // Crossing 100 changes bias within medium without changing the submitted indices.
    public static float NativeBias(SceneryDetail detail, float pixels) =>
        150f / (detail == SceneryDetail.Full || (detail == SceneryDetail.Medium && pixels <= 100f) ? 140f : 180f);

    /// <summary>The screen-size multiplier the scenery LOD quality applies before geometry selection.</summary>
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

    /// <summary>The mounted travel mesh remains in use at normal zoom (ADR-855).
    /// The intermediate mesh shares the scenery threshold for close detail.</summary>
    public static SceneryDetail SelectRider(float pixels, SceneryDetail? previous) =>
        pixels < (previous == SceneryDetail.Low ? 115f : 110f) ? SceneryDetail.Low : Select(pixels, previous);

    /// <summary>Apply the scenery distance preference before choosing geometry.</summary>
    public static SceneryDetail Select(float pixels, SceneryDetail? previous, SceneryLodQuality quality) =>
        Select(ScalePixels(pixels, quality), previous);
}
