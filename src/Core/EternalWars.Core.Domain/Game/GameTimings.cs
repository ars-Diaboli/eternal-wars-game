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
    public const double SwitchBudgetMs = 500;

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
        var misses = Misses();
        lines.AddRange(misses.Count == 0 ? ["every budget met"] : misses.Select(m => $"MISSED: {m}"));
        return string.Join('\n', lines);
    }

    private static string Invariant(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);
}
