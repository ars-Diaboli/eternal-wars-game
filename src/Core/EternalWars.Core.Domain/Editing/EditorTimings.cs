using System.Globalization;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Settings;

namespace EternalWars.Core.Domain.Editing;

/// <summary>Frame times over a stretch of frames, in milliseconds (ADR-278).</summary>
/// <param name="Frames">How many frames were timed.</param>
/// <param name="MeanMs">The mean frame time.</param>
/// <param name="P95Ms">The frame time 95 % of the frames stay within.</param>
/// <param name="WorstMs">The longest frame.</param>
public sealed record FrameStats(int Frames, double MeanMs, double P95Ms, double WorstMs)
{
    public static FrameStats None { get; } = new(0, 0, 0, 0);

    /// <summary>Nearest-rank median, matching the geometry probe's p50 convention.</summary>
    public double P50Ms { get; private init; }

    /// <summary>The frames per second the mean frame time gives (0 when nothing was timed).</summary>
    public double MeanFps => MeanMs > 0 ? 1000 / MeanMs : 0;

    public static FrameStats Of(IReadOnlyCollection<double> milliseconds)
    {
        if (milliseconds.Count == 0)
        {
            return None;
        }

        var sorted = milliseconds.Order().ToArray();
        var p95 = sorted[Math.Min(sorted.Length - 1, (int)Math.Ceiling(sorted.Length * 0.95) - 1)];
        return new FrameStats(sorted.Length, sorted.Average(), p95, sorted[^1]) { P50Ms = sorted[(sorted.Length - 1) / 2] };
    }

    internal string Text(string name) => FormattableString.Invariant(
        $"{name,-12}{MeanFps,8:0.0} fps   mean {MeanMs,6:0.0} ms   p95 {P95Ms,6:0.0} ms   worst {WorstMs,6:0.0} ms   ({Frames} frames)   p50 {P50Ms,6:0.0} ms");

    internal static string RenderText(string name, FrameStats gpu, FrameStats cpu) => FormattableString.Invariant(
        $"{name,-11} GPU mean {gpu.MeanMs,6:0.0} ms   p95 {gpu.P95Ms,6:0.0} ms;   CPU mean {cpu.MeanMs,6:0.0} ms   p95 {cpu.P95Ms,6:0.0} ms   p50 GPU {gpu.P50Ms:0.0} ms CPU {cpu.P50Ms:0.0} ms");
}

/// <summary>
/// The map editor's timing on a large map (ADR-278): opening it, painting the terrain and the validation after an edit, against the budgets of
/// the editor plan: open within <see cref="OpenBudgetMs"/>, paint at <see cref="PaintFps"/> frames a second, and no frame while the map is
/// validated longer than <see cref="StallMs"/>.
/// </summary>
/// <param name="Map">What was timed (its size and levels).</param>
/// <param name="OpenMs">From the open command to the end of the first frame that shows the map.</param>
/// <param name="ReadMs">Reading the file into a game state, a part of <paramref name="OpenMs"/>.</param>
/// <param name="Idle">The frames with nothing happening, the map in view.</param>
/// <param name="Painting">The frames of a terrain brush stroke.</param>
/// <param name="Validating">The frames from the end of the stroke until the problems are shown.</param>
/// <param name="SnapshotMs">The validation's part on the main thread: copying the map.</param>
/// <param name="ValidateMs">The validation's part on a task: checking the copy.</param>
/// <param name="ValidationFinished">Whether the Problems panel showed the problems after the stroke before the probe gave up waiting.</param>
public sealed record EditorTimings(
    string Map, double OpenMs, double ReadMs, FrameStats Idle, FrameStats Painting, FrameStats Validating, double SnapshotMs, double ValidateMs,
    bool ValidationFinished = true)
{
    public const double OpenBudgetMs = 3000;
    public const double PaintFps = 30;
    public const double StandbyFps = 90;
    public const double StallMs = 50;

    /// <summary>The RX 7900 XT reference applies to both supported editor texture tiers (ADR-705).</summary>
    public bool Rx7900Xt { get; init; }

    /// <summary>Only apply the standby target when the map is animating during the idle sample (ADR-776).</summary>
    public bool StandbyAnimation { get; init; }

    /// <summary>Report slow frame rates separately during rollout. Missing measurements still fail (ADR-713, ADR-776).</summary>
    public bool LodRollout { get; init; }
    private bool Advisory => LodRollout && Rx7900Xt;

    private IEnumerable<(string Phase, FrameStats Sample, double Target)> FrameTargets()
    {
        yield return ("painting", Painting, PaintFps);
        if (StandbyAnimation)
        {
            yield return ("animated standby", Idle, StandbyFps);
        }
    }

    private IEnumerable<string> FrameMisses(bool advisory)
    {
        foreach (var (phase, sample, target) in FrameTargets())
        {
            if (sample.Frames <= 0 || !double.IsFinite(sample.MeanMs) || sample.MeanMs <= 0)
            {
                if (!advisory) yield return $"{phase} has no valid frame sample";
            }
            else if (advisory == Advisory && sample.MeanMs > 1000.0 / target)
            {
                yield return Invariant($"{phase} ran at {sample.MeanFps:0.#} fps, under {target:0}");
            }
        }
    }

    /// <summary>
    /// The most a frame of the timed map may cost the renderer in the editor (ADR-521): counts, which do not depend on the machine's speed, for the benchmark
    /// map at the project's window size, set a tenth over what that map cost; the primitives and video memory since raised by the owner to leave room
    /// for the nature packs and full-map editing (ADR-563, ADR-748).
    /// </summary>
    public RenderBudget FrameBudget => new(DrawCallBudget, PrimitiveBudget,
        (Graphics == GraphicsQuality.Medium ? 5_700L : 7_700L) * 1024 * 1024);

    // The nature models (ADR-554), on generator 28's map: 3,226 draw calls, 6,452,011 primitives and 931–950 MB after the stroke; on generator
    // 32's, before ADR-563's simplification, 3,346 draw calls, 8,679,717 primitives and 1,288 MB.
    public const long DrawCallBudget = 3_550;
    public const long PrimitiveBudget = 11_000_000; // the owner's (ADR-563)
    public GraphicsQuality Graphics { get; init; } = GraphicsQuality.High;

    /// <summary>The renderer's and the tree's numbers on the last idle frame; null when not sampled.</summary>
    public RenderLoad? IdleLoad { get; init; }

    /// <summary>The numbers once the stroke is painted and checked; null when not sampled.</summary>
    public RenderLoad? EndLoad { get; init; }

    /// <summary>What drawing the idle frames took on the GPU and on the CPU (ADR-533); null when not measured.</summary>
    public (FrameStats Gpu, FrameStats Cpu)? IdleRender { get; init; }

    /// <summary>What drawing the stroke's frames took on the GPU and on the CPU; null when not measured.</summary>
    public (FrameStats Gpu, FrameStats Cpu)? PaintRender { get; init; }

    /// <summary>The frames after the first while the levels not shown are built (ADR-533); none when every level was built before it.</summary>
    public FrameStats BuiltLater { get; init; } = FrameStats.None;

    /// <summary>The frames that show the other level and then the first again, once the map is built.</summary>
    public FrameStats LevelSwitch { get; init; } = FrameStats.None;

    /// <summary>The budgets missed, in words; empty when every one is met.</summary>
    public IReadOnlyList<string> Misses()
    {
        var misses = new List<string>();
        if (OpenMs > OpenBudgetMs)
        {
            misses.Add(Invariant($"opening took {OpenMs:0} ms, over {OpenBudgetMs:0} ms"));
        }

        misses.AddRange(FrameMisses(advisory: false));

        if (!ValidationFinished)
        {
            misses.Add("the Problems panel never showed the problems after the stroke");
        }

        if (Validating.WorstMs > StallMs || SnapshotMs > StallMs)
        {
            misses.Add(Invariant($"validation stalled a frame for {Math.Max(Validating.WorstMs, SnapshotMs):0} ms, over {StallMs:0} ms"));
        }

        if (IdleLoad is { } idle)
        {
            misses.AddRange(FrameBudget.Over("an idle frame", idle));
        }

        if (EndLoad is { } end)
        {
            misses.AddRange(FrameBudget.Over("a frame after the stroke", end));
        }

        return misses;
    }

    /// <summary>The report: one <c>name value</c> line a number, then the misses (or that every budget is met).</summary>
    public string Text()
    {
        var lines = new List<string>
        {
            $"map         {Map}",
            Invariant($"profile     {(Rx7900Xt ? "Rx7900Xt" : "Standard")}, {PaintFps:0} fps painting, ") +
                (StandbyAnimation ? Invariant($"{StandbyFps:0} fps animated standby") : "standby animation off"),
            Invariant($"open        {OpenMs,8:0} ms (reading {ReadMs:0} ms; budget {OpenBudgetMs:0} ms)"),
            Idle.Text("idle"),
            Painting.Text("painting"),
            Validating.Text("validating"),
            Invariant($"validation  {SnapshotMs,8:0.0} ms copying on the main thread, {ValidateMs:0} ms checking on a task (stall budget {StallMs:0} ms)"),
        };
        if (BuiltLater.Frames > 0)
        {
            lines.Add(Invariant($"built later {BuiltLater.MeanMs * BuiltLater.Frames,8:0} ms over {BuiltLater.Frames} frames after the first, worst {BuiltLater.WorstMs:0} ms"));
        }

        if (LevelSwitch.Frames > 0)
        {
            lines.Add(Invariant($"level switch{LevelSwitch.MeanMs,7:0.0} ms mean, worst {LevelSwitch.WorstMs:0.0} ms ({LevelSwitch.Frames} frames)"));
        }

        foreach (var (name, load) in new[] { ("idle frame", IdleLoad), ("at the end", EndLoad) })
        {
            if (load is not null)
            {
                lines.Add($"{name,-12}{load.Text()}");
            }
        }

        foreach (var (name, render) in new[] { ("idle render", IdleRender), ("paint render", PaintRender) })
        {
            if (render is var (gpu, cpu))
            {
                lines.Add(FrameStats.RenderText(name, gpu, cpu));
            }
        }

        if (IdleLoad is not null)
        {
            lines.Add(Invariant(
                $"frame budget{FrameBudget.DrawCalls,7:N0} draw calls   {FrameBudget.Primitives,10:N0} primitives   {FrameBudget.VideoMemoryBytes / (1024.0 * 1024.0),6:N0} MB video"));
        }

        var misses = Misses();
        if (Advisory)
        {
            lines.AddRange(FrameMisses(advisory: true).Select(m => $"ADVISORY: {m}"));
        }

        lines.AddRange(misses.Count == 0 ? [Advisory ? "every required budget met" : "every budget met"] : misses.Select(m => $"MISSED: {m}"));
        return string.Join('\n', lines);
    }

    private static string Invariant(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);
}
