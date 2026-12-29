using System.Globalization;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Settings;

namespace EternalWars.Core.Domain.Towns;

/// <summary>One frame's rendering numbers, as the budget overlay reads them from the renderer (ADR-308).</summary>
/// <param name="Triangles">Triangles drawn in the frame, shadow passes included.</param>
/// <param name="DrawCalls">Draw calls in the frame, shadow passes included.</param>
/// <param name="VideoMemoryBytes">Video memory in use by the game.</param>
/// <param name="CpuMilliseconds">The frame's time on the processor: its game logic and the renderer's work.</param>
/// <param name="GpuMilliseconds">The frame's time on the graphics card.</param>
public sealed record FrameSample(long Triangles, long DrawCalls, long VideoMemoryBytes, double CpuMilliseconds, double GpuMilliseconds)
{
    /// <summary>The part of <see cref="DrawCalls"/> that draws the shadow maps; null when not known.</summary>
    public long? ShadowDrawCalls { get; init; }

    /// <summary>How long the town scene shown took to open (ADR-306); null when no town scene shows.</summary>
    public double? OpenMilliseconds { get; init; }

    /// <summary>What sets the frame rate: the slower of the processor and the graphics card.</summary>
    public double FrameMilliseconds => Math.Max(CpuMilliseconds, GpuMilliseconds);
}

/// <summary>Where the town scene is measured: the reference PC at 1440p, or the Steam Deck at its own 1280 × 800 with the Deck preset.</summary>
public enum BudgetTarget
{
    /// <summary>The reference PC at 2560 × 1440, 60 fps.</summary>
    ReferencePc,

    /// <summary>The Steam Deck at 1280 × 800, 40 fps.</summary>
    SteamDeck,
}

/// <summary>One line of the overlay: a number, its limit and the share of it used.</summary>
public sealed record BudgetLine(string Label, string Value, string Limit, double Share)
{
    /// <summary>A count (triangles, draw calls, memory) and not a time: a run that measures a scene fails over it (ADR-521).</summary>
    public bool IsCount { get; init; }

    /// <summary>Over the budget.</summary>
    public bool Over => Share > 1;
}

/// <summary>
/// The town scene's budget at full build (ADR-308, the town screen plan's rendering section): triangles, draw calls, video memory and frame time,
/// the whole frame counted as the renderer counts it (the scene's depth pass, its colour pass and its four shadow cascades, the bars over it,
/// and the game's video memory as a whole). The same scene runs on both targets, so the counts are the same; only the frame time differs (60
/// fps on the reference PC, 40 on the Deck). The fully built greybox towns measured against it are step 3's baseline; the art of step 4 gets
/// what is left, each model its share.
/// </summary>
public static class TownSceneBudget
{
    /// <summary>Independent ceilings for a town's source models and its complete rendered frame (ADR-828).</summary>
    public const long Triangles = 3_200_000;

    // The F3 overlay also measures map and battle frames (ADR-521).
    private const long OtherSceneTriangles = 1_500_000;

    /// <summary>Draw calls in a frame, the depth pass and the shadow cascades included (the greybox towns draw 850 to 1,450).</summary>
    public const long DrawCalls = 2_000;

    /// <summary>The time the town scene may take to open (TOWN-23, ADR-306).</summary>
    public const double OpenMilliseconds = 1000;

    /// <summary>The frame time a target's frame rate allows: 60 fps on the reference PC, 40 on the Deck.</summary>
    public static double FrameMilliseconds(BudgetTarget target) => 1000.0 / (target == BudgetTarget.SteamDeck ? 40 : 60);

    /// <summary>
    /// The overlay's lines for a frame: triangles, draw calls, video memory, frame time (with the processor's and the graphics card's), and the
    /// town scene's opening time while one shows.
    /// </summary>
    public static IReadOnlyList<BudgetLine> Lines(FrameSample sample, BudgetTarget target, GraphicsQuality graphics)
    {
        ArgumentNullException.ThrowIfNull(sample);
        var triangleLimit = sample.OpenMilliseconds.HasValue ? Triangles : OtherSceneTriangles;
        var frame = FrameMilliseconds(target);
        var videoLimit = GraphicsLevel.VideoMemoryBytes(graphics);
        List<BudgetLine> lines =
        [
            new("Triangles", Count(sample.Triangles), Count(triangleLimit), (double)sample.Triangles / triangleLimit) { IsCount = true },
            new(
                "Draw calls", sample.ShadowDrawCalls is { } shadows ? $"{Count(sample.DrawCalls)} ({Count(shadows)} shadows)" : Count(sample.DrawCalls),
                Count(DrawCalls), (double)sample.DrawCalls / DrawCalls) { IsCount = true },
            new("Video memory", Megabytes(sample.VideoMemoryBytes), Megabytes(videoLimit), (double)sample.VideoMemoryBytes / videoLimit) { IsCount = true },
            new(
                "Frame time",
                $"{Milliseconds(sample.FrameMilliseconds)} (CPU {Milliseconds(sample.CpuMilliseconds)}, GPU {Milliseconds(sample.GpuMilliseconds)})",
                Milliseconds(frame), sample.FrameMilliseconds / frame),
        ];
        if (sample.OpenMilliseconds is { } open)
        {
            lines.Add(new("Opened in", Milliseconds(open), Milliseconds(OpenMilliseconds), open / OpenMilliseconds));
        }

        return lines;
    }

    /// <summary>A frame's numbers on one line, for a log or a report.</summary>
    public static string Describe(FrameSample sample, BudgetTarget target, GraphicsQuality graphics) =>
        string.Join("; ", Lines(sample, target, graphics).Select(l => $"{l.Label.ToLowerInvariant()} {l.Value} of {l.Limit}{(l.Over ? " OVER" : "")}"));

    private static string Count(long value) => value.ToString("N0", CultureInfo.InvariantCulture);

    private static string Megabytes(long bytes) => $"{(bytes / (1024.0 * 1024.0)).ToString("N0", CultureInfo.InvariantCulture)} MB";

    private static string Milliseconds(double value) => $"{value.ToString("0.0", CultureInfo.InvariantCulture)} ms";
}
