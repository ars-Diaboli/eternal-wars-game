using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Objects;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>A clockwise visual turn in the authored footprint, before editor rotation and reflection (ADR-627).</summary>
public readonly record struct BuildingLayout(float Degrees, float Scale, float OffsetX, float OffsetZ = 0,
    float StretchX = 1, float StretchZ = 1, bool MirrorArt = false)
{
    public const float MaxDegrees = 15f;

    // Older maps can use the same model with a walk-on visit. Resolve this by
    // catalogue identity, since a BVB layout can also be a real through-passage.
    private static readonly HashSet<string> AdjacentSites = BuiltInMapObjects.All
        .Where(d => d.Footprint.IsAdjacent && !d.IsMineSite).Select(d => d.Id).ToHashSet(StringComparer.Ordinal);

    public static bool Applies(MapObjectDefinition site)
    {
        ArgumentNullException.ThrowIfNull(site);
        var drawn = site.Footprint;
        // Mines have their own fitted turn. Only paired posts turn on a single visit tile.
        return drawn.HasVisit && !site.IsMineSite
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
    public static BuildingLayout Fit(MapObjectDefinition site, float width, float depth, float degrees)
    {
        ArgumentNullException.ThrowIfNull(site);
        var footprint = site.Footprint;
        if (site.CanRotate && footprint.HasVisit)
        {
            // The paired jambs were authored on a single tile. Seat them on the two outer
            // tiles with a straight, full-width lane through the middle in either orientation.
            var size = Math.Min(1.65f, .94f / depth);
            return new(0, size, 0, StretchX: 2.76f / (width * size));
        }

        if (!footprint.IsAdjacent && AdjacentSites.Contains(site.Id) && (footprint.Width > 1 || footprint.Height > 1))
        {
            return WalkIn(footprint, width, depth);
        }

        if (footprint.Rows is ["BBB", "BA."])
        {
            // Three rear bays and a two-bay loading platform. A turn would
            // sweep the stock or eaves across the open corner.
            return new(0, Math.Min(1, Math.Min(3 / width, 2 / depth)), 0);
        }

        var shrine = site.Id.StartsWith("shrine.", StringComparison.Ordinal);
        if (shrine && footprint.Rows is ["BBB", "BVB"])
        {
            // Keep the shrine's lectern on the left of the entrance.
            return new(0, Math.Min(1, 2 / Math.Max(width, depth)), -.5f);
        }

        if (shrine && footprint.Rows is ["B", "V"] or ["BBB", ".V."])
        {
            // Leave the whole front row to the rider. The smaller shrine has only one cell behind it.
            var size = Math.Min(1f, footprint.Width / width);
            return new(0, size, 0, -.5f, StretchZ: Math.Min(1, .98f / (depth * size)));
        }

        if (site.Id == BuiltInMapObjects.TownGate && footprint.Rows is ["BBB", ".V."])
        {
            // Keep the entire threshold between the two free corners.
            return new(0, Math.Min(1, 1 / width), 0);
        }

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
        var shift = !footprint.IsAdjacent && (2 * dx) == footprint.Width - 1 ? gate * sin : 0f;
        var across = (width * cos) + (depth * MathF.Abs(sin)) + (2 * MathF.Abs(shift));
        var along = (depth * cos) + (width * MathF.Abs(sin));
        // Even a nearly straight town needs a little room where its diagonal curtain meets the free corners.
        var scale = Math.Min(gate > 1 ? .96f : 1f, Math.Min(footprint.Width / across, footprint.Height / along));
        // The source two-column sites have their door on the right. Match the default
        // footprint first, then let the instance reflect the entire assembly.
        return new BuildingLayout(degrees, scale, shift * scale, MirrorArt: footprint.Rows is ["BB", "VB" or "AB"]);
    }

    // Before format 53 the last cell of these sites held the rider (ADR-803).
    // Seat the building on the larger uninterrupted strip of blocked cells.
    // Keep a full tile clear, sharing compression between size and depth.
    private static BuildingLayout WalkIn(Footprint fp, float width, float depth)
    {
        if (fp.Height == 1 || (fp.Width == 2 && depth > width * 1.25f))
        {
            return new(0, Math.Min(1, Math.Min(1 / width, fp.Height / depth)), -.5f);
        }

        var size = Math.Min(1, Math.Min(fp.Width / width, MathF.Sqrt(1 / depth)));
        return new(0, size, 0, -.5f, StretchZ: Math.Min(1, 1 / (size * depth)));
    }
}
