using System.Globalization;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Settings;

namespace EternalWars.Core.Domain.Game;

/// <summary>Matched game rendering checks. The general probe keeps its 60 fps target.</summary>
public enum GamePerfProfile { Standard, Zen4Low, Rx7900XtHigh }

/// <summary>
/// The game's timing on a large map played hot-seat (ADR-472, <c>tools/perf-game.ps1</c>): starting it, the frames with nothing happening and while
/// the camera pans, and the hand-over from one person's turn to the next (the map shown from the next player's memory), against the chosen
/// <see cref="TargetFps"/>, a start within <see cref="StartBudgetMs"/> and a switch within <see cref="SwitchBudgetMs"/>.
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

    public GamePerfProfile Profile { get; init; }
    public GraphicsQuality Graphics { get; init; } = GraphicsQuality.High;

    public double TargetFps => Profile switch
    {
        GamePerfProfile.Zen4Low => 20,
        GamePerfProfile.Rx7900XtHigh => 120,
        _ => FrameFps,
    };

    public double FrameBudgetMs => 1000.0 / TargetFps;

    /// <summary>Fixed output including the HUD. The 3D buffer can be smaller (ADR-728).</summary>
    public static (int Width, int Height)? OutputSize(GamePerfProfile profile) => profile switch
    {
        GamePerfProfile.Zen4Low => (1280, 720),
        GamePerfProfile.Rx7900XtHigh => (1920, 1080),
        _ => null,
    };

    /// <summary>
    /// The most a frame of the timed map may cost the renderer (ADR-521). Counts, not times: they do not depend on the machine's speed (the memory a little on its driver) for the benchmark map
    /// (256 × 256, two levels, from <c>ffa-8</c>) at the project's window size. Set a tenth over what that map cost, so the frame
    /// cannot get dearer unseen; the draw calls and primitives since raised by the owner to leave room for the nature packs (ADR-563).
    /// </summary>
    public RenderBudget FrameBudget => Graphics switch
    {
        GraphicsQuality.High => HighBudget,
        GraphicsQuality.Medium => MediumBudget,
        _ => LowBudget,
    };

    // ADR-724. Only the video memory allowance varies with the graphics preset.
    private static readonly RenderBudget LowBudget = new(DrawCallBudget, PrimitiveBudget, VideoMemoryBudgetBytes);
    private static readonly RenderBudget MediumBudget = LowBudget with { VideoMemoryBytes = 1_900L * 1024 * 1024 };
    private static readonly RenderBudget HighBudget = LowBudget with { VideoMemoryBytes = 3_700L * 1024 * 1024 };

    public const long DrawCallBudget = 1_000; // the owner's (ADR-563): 574 at the panning peak on generator 32's map
    public const long PrimitiveBudget = 2_000_000; // the owner's (ADR-563): 1,542,182 at the panning peak on generator 32's map before ADR-563's simplification
    public const long VideoMemoryBudgetBytes = 900L * 1024 * 1024; // Low (ADR-724)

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

    /// <summary>Renderer samples during camera movement, separate from steady idle frames.</summary>
    public (FrameStats Gpu, FrameStats Cpu)? PanRender { get; init; }

    /// <summary>The budgets missed, in words; empty when every one is met.</summary>
    public IReadOnlyList<string> Misses()
    {
        var misses = new List<string>();
        if (StartMs > StartBudgetMs)
        {
            misses.Add(Invariant($"starting took {StartMs:0} ms, over {StartBudgetMs:0} ms"));
        }

        if (Idle.Frames == 0 || !(Idle.MeanMs > 0 && Idle.MeanMs <= FrameBudgetMs))
        {
            misses.Add(Invariant($"idle frames ran at {Idle.MeanFps:0.#} fps, under {TargetFps:0}"));
        }

        if (Panning.Frames == 0 || !(Panning.MeanMs > 0 && Panning.MeanMs <= FrameBudgetMs))
        {
            misses.Add(Invariant($"panning ran at {Panning.MeanFps:0.#} fps, under {TargetFps:0}"));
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
        var lines = new List<string>
        {
            $"map         {Map}",
            Invariant($"profile     {Profile}, {TargetFps:0} fps ({FrameBudgetMs:0.00} ms)"),
            Invariant($"start       {StartMs,8:0} ms (budget {StartBudgetMs:0} ms)"),
            Idle.Text("idle"),
            Panning.Text("panning"),
            Invariant(
                $"switches    {Switches.Frames,8}      mean {Switches.MeanMs,6:0.0} ms   p95 {Switches.P95Ms,6:0.0} ms   worst {Switches.WorstMs,6:0.0} ms   (budget {SwitchBudgetMs:0} ms)"),
            AfterSwitch.Text("after"),
            Invariant($"objects     {Kept,8} kept, {Redrawn} drawn again over the switches"),
        };
        foreach (var (name, load) in new[] { ("idle frame", IdleLoad), ("pan peak", PanningPeak), ("at the end", EndLoad) })
        {
            if (load is not null)
            {
                lines.Add($"{name,-12}{load.Text()}");
            }
        }

        foreach (var (name, render) in new[] { ("idle render", IdleRender), ("pan render", PanRender) })
        {
            if (render is var (gpu, cpu))
            {
                lines.Add(FrameStats.RenderText(name, gpu, cpu));
            }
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
