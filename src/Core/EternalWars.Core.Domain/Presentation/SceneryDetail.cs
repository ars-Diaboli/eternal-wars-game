namespace EternalWars.Core.Domain.Presentation;

public enum SceneryDetail { Full, Medium, Low }

public static class SceneryDetailBands
{
    /// <summary>Keep the current level inside its overlap. A new batch starts on the more detailed side.</summary>
    public static SceneryDetail Select(float pixels, SceneryDetail? previous) => pixels switch
    {
        > 160 => SceneryDetail.Full,
        > 150 when previous is null or SceneryDetail.Full => SceneryDetail.Full,
        < 45 => SceneryDetail.Low,
        < 50 when previous is SceneryDetail.Low => SceneryDetail.Low,
        _ => SceneryDetail.Medium,
    };
}
