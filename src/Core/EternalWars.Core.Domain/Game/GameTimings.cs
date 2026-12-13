using System.Globalization;
using EternalWars.Core.Domain.Editing;

namespace EternalWars.Core.Domain.Game;

/// <summary>
/// The game's timing on a large map played hot-seat (ADR-472, <c>tools/perf-game.ps1</c>): starting it, the frames with nothing happening and while
/// the camera pans, and the hand-over from one person's turn to the next (the map shown from the next player's memory), against the reference PC's
/// 60 frames a second (<see cref="FrameFps"/>), a start within <see cref="StartBudgetMs"/> and a switch within <see cref="SwitchBudgetMs"/>.
/// </summary>
/// <param name="Map">What was timed (its size, levels and contents).</param>
/// <param name="StartMs">From starting the game to the end of the first frame that shows the map.</param>
/// <param name="Idle">The frames with nothing happening, the map in view.</param>
/// <param name="Panning">The frames of the camera gliding over the map.</param>
/// <param name="Switches">Each switch: from ending a turn to the end of the first frame that shows the next person's map.</param>
/// <param name="AfterSwitch">The frames after each switch, while the next turn's notices and the new view settle.</param>
/// <param name="Kept">The objects every switch kept as they were drawn (the two players know them alike), summed over the switches.</param>
/// <param name="Redrawn">The objects every switch drew again (or for the first time), summed over the switches.</param>
public sealed record GameTimings(
    string Map, double StartMs, FrameStats Idle, FrameStats Panning, FrameStats Switches, FrameStats AfterSwitch, long Kept, long Redrawn)
{
    public const double StartBudgetMs = 7000;
    public const double FrameFps = 60;
    public const double SwitchBudgetMs = 400; // ADR-531

    /// <summary>
    /// The most a frame of the timed map may cost the renderer (ADR-521). Counts, not times: they do not depend on the machine's speed (the memory a little on its driver) for the benchmark map
    /// (256 × 256, two levels, from <c>ffa-8</c>) at the project's window size. Set a tenth over what that map cost, so the frame
    /// cannot get dearer unseen; the draw calls and primitives since raised by the owner to leave room for the nature packs (ADR-563).
    /// </summary>
    public static RenderBudget FrameBudget { get; } = new(DrawCalls: DrawCallBudget, Primitives: PrimitiveBudget, VideoMemoryBytes: VideoMemoryBudgetBytes);

    public const long DrawCallBudget = 1_000; // the owner's (ADR-563): 574 at the panning peak on generator 32's map
    public const long PrimitiveBudget = 2_000_000; // the owner's (ADR-563): 1,542,182 at the panning peak on generator 32's map before ADR-563's simplification
    public const long VideoMemoryBudgetBytes = 800L * 1024 * 1024; // the nature models' full textures (ADR-554): 706–726 MB

    /// <summary>How many more nodes may be alive after the switches than before them: a view that leaks nodes on every turn passes it soon.</summary>
    public const long NodeGrowthBudget = 1_500;

    /// <summary>The renderer's and the tree's numbers on the last idle frame; null when not sampled.</summary>
    public RenderLoad? IdleLoad { get; init; }

    /// <summary>The largest of each number over the panning frames; null when not sampled.</summary>
    public RenderLoad? PanningPeak { get; init; }

    /// <summary>The numbers on the last frame after the last switch; null when not sampled.</summary>
    public RenderLoad? EndLoad { get; init; }

    /// <summary>
    /// What drawing the idle frames took on the GPU and on the CPU (ADR-529): which of the two holds the frame up, the GPU's time near the
    /// frame's when it is the GPU; null when not measured.
    /// </summary>
    public (FrameStats Gpu, FrameStats Cpu)? IdleRender { get; init; }

    /// <summary>The budgets missed, in words; empty when every one is met.</summary>
    public IReadOnlyList<string> Misses()
    {
        var misses = new List<string>();
        if (StartMs > StartBudgetMs)
        {
            misses.Add(Invariant($"starting took {StartMs:0} ms, over {StartBudgetMs:0} ms"));
        }

        if (Idle.Frames == 0 || Idle.MeanFps < FrameFps)
        {
            misses.Add(Invariant($"idle frames ran at {Idle.MeanFps:0.#} fps, under {FrameFps:0}"));
        }

        if (Panning.Frames == 0 || Panning.MeanFps < FrameFps)
        {
            misses.Add(Invariant($"panning ran at {Panning.MeanFps:0.#} fps, under {FrameFps:0}"));
        }

        if (Switches.Frames == 0)
        {
            misses.Add("no turn was handed over");
        }
        else if (Switches.WorstMs > SwitchBudgetMs)
        {
            misses.Add(Invariant($"a switch took {Switches.WorstMs:0} ms, over {SwitchBudgetMs:0} ms"));
        }

        if (IdleLoad is { } idle)
        {
            misses.AddRange(FrameBudget.Over("an idle frame", idle));
        }

        if (PanningPeak is { } peak)
        {
            misses.AddRange(FrameBudget.Over("a panning frame", peak));
        }

        if (IdleLoad is { } before && EndLoad is { } after)
        {
            if (after.Nodes - before.Nodes > NodeGrowthBudget)
            {
                misses.Add(Invariant($"{after.Nodes - before.Nodes:N0} more nodes alive after the switches than before, over {NodeGrowthBudget:N0}"));
            }

            if (after.OrphanNodes > before.OrphanNodes)
            {
                misses.Add(Invariant($"{after.OrphanNodes - before.OrphanNodes:N0} more nodes outside the tree after the switches than before (removed and never freed)"));
            }
        }

        return misses;
    }

    /// <summary>The report: one <c>name value</c> line a number, then the misses (or that every budget is met).</summary>
    public string Text()
    {
        static string Frames(string name, FrameStats f) =>
            Invariant($"{name,-12}{f.MeanFps,8:0.0} fps   mean {f.MeanMs,6:0.0} ms   p95 {f.P95Ms,6:0.0} ms   worst {f.WorstMs,6:0.0} ms   ({f.Frames} frames)");

        var lines = new List<string>
        {
            $"map         {Map}",
            Invariant($"start       {StartMs,8:0} ms (budget {StartBudgetMs:0} ms)"),
            Frames("idle", Idle),
            Frames("panning", Panning),
            Invariant(
                $"switches    {Switches.Frames,8}      mean {Switches.MeanMs,6:0.0} ms   p95 {Switches.P95Ms,6:0.0} ms   worst {Switches.WorstMs,6:0.0} ms   (budget {SwitchBudgetMs:0} ms)"),
            Frames("after", AfterSwitch),
            Invariant($"objects     {Kept,8} kept, {Redrawn} drawn again over the switches"),
        };
        foreach (var (name, load) in new[] { ("idle frame", IdleLoad), ("pan peak", PanningPeak), ("at the end", EndLoad) })
        {
            if (load is not null)
            {
                lines.Add($"{name,-12}{load.Text()}");
            }
        }

        if (IdleRender is var (gpu, cpu))
        {
            lines.Add(Invariant($"idle render GPU mean {gpu.MeanMs,6:0.0} ms   p95 {gpu.P95Ms,6:0.0} ms;   CPU mean {cpu.MeanMs,6:0.0} ms   p95 {cpu.P95Ms,6:0.0} ms"));
        }

        if (IdleLoad is not null)
        {
            lines.Add(Invariant(
                $"frame budget{FrameBudget.DrawCalls,7:N0} draw calls   {FrameBudget.Primitives,10:N0} primitives   {FrameBudget.VideoMemoryBytes / (1024.0 * 1024.0),6:N0} MB video   {NodeGrowthBudget:N0} more nodes over the switches"));
        }

        var misses = Misses();
        lines.AddRange(misses.Count == 0 ? ["every budget met"] : misses.Select(m => $"MISSED: {m}"));
        return string.Join('\n', lines);
    }

    private static string Invariant(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);
}
