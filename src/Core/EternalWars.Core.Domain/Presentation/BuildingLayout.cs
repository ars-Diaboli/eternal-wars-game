using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Objects;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>A clockwise visual turn in the authored footprint, before editor rotation and reflection (ADR-627).</summary>
public readonly record struct BuildingLayout(float Degrees, float Scale, float OffsetX)
{
    public const float MaxDegrees = 15f;

    public static bool Applies(MapObjectDefinition site)
    {
        ArgumentNullException.ThrowIfNull(site);
        var drawn = site.Footprint;
        // Mines have their own fitted turn. Only paired posts turn on a single visit tile.
        return drawn.HasVisit && drawn != BuiltInMapObjects.MineFootprint && drawn != BuiltInMapObjects.CompactMineFootprint
            && (drawn.Width > 1 || drawn.Height > 1 || site.Id is BuiltInMapObjects.QuestGate or BuiltInMapObjects.QuestGuard
                || site.Id.StartsWith("border.", StringComparison.Ordinal));
    }

    // Visual sampling is stable across map loads and independent of play order and the game's random stream.
    public static float DegreesAt(MapPosition at)
    {
        var sample = (2 * SceneryDressing.Sample(at, 29)) - 1;
        return MathF.CopySign(3f + ((MaxDegrees - 3f) * MathF.Abs(sample)), sample);
    }

    /// <summary>Fit a turned site inside its cells and keep the recessed gateway in line with its approach.</summary>
    public static BuildingLayout Fit(Footprint footprint, float width, float depth, float degrees)
    {
        ArgumentNullException.ThrowIfNull(footprint);
        // Keep the rider clear of narrow passages and the inside corner of an L-shaped site.
        var (dx, dy) = footprint.VisitOffset;
        var gate = dy - ((footprint.Height - 1) * .5f);
        degrees *= (footprint.Width, footprint.Height) switch
        {
            (1, 1) => .2f,
            (1, _) or (_, 1) => .5f,
            (2, 2) => .8f,
            _ when gate > 1 => .55f,
            _ => 1f,
        };
        if (gate > 1)
        {
            // Reserve the same span for palisades as for broad bastions. Otherwise a narrow
            // town can swing its rear wall into one of the four unoccupied corner cells.
            width = Math.Max(width, footprint.Width * .98f);
        }

        var (sin, cos) = MathF.SinCos(degrees * (MathF.PI / 180));
        var shift = (2 * dx) == footprint.Width - 1 ? gate * sin : 0f;
        var across = (width * cos) + (depth * MathF.Abs(sin)) + (2 * MathF.Abs(shift));
        var along = (depth * cos) + (width * MathF.Abs(sin));
        // Even a nearly straight town needs a little room where its diagonal curtain meets the free corners.
        var scale = Math.Min(gate > 1 ? .96f : 1f, Math.Min(footprint.Width / across, footprint.Height / along));
        return new BuildingLayout(degrees, scale, shift * scale);
    }
}
