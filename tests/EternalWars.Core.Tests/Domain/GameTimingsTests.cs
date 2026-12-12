using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Game;

namespace EternalWars.Core.Tests.Domain;

/// <summary>The game's timing report (ADR-472): a hot-seat game's start, frames and turn switches against their budgets.</summary>
public class GameTimingsTests
{
    private static readonly FrameStats Smooth = FrameStats.Of([10, 10, 10, 10]);

    private static GameTimings Timings(double startMs = 3000, FrameStats? idle = null, FrameStats? panning = null, FrameStats? switches = null) =>
        new("test map", startMs, idle ?? Smooth, panning ?? Smooth, switches ?? FrameStats.Of([120, 80]), Smooth, Kept: 4, Redrawn: 20);

    [Fact]
    public void WithinEveryBudget_NothingIsMissed()
    {
        var timings = Timings();

        Assert.Empty(timings.Misses());
        Assert.EndsWith("every budget met", timings.Text());
        Assert.Contains("4 kept, 20 drawn again", timings.Text(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(7001, 10, 10, 120, "starting took 7001 ms, over 7000 ms")]
    [InlineData(3000, 17, 10, 120, "idle frames ran at 58.8 fps, under 60")]
    [InlineData(3000, 10, 17, 120, "panning ran at 58.8 fps, under 60")]
    [InlineData(3000, 10, 10, 401, "a switch took 401 ms, over 400 ms")]
    public void EachBudget_IsReportedWhenMissed(double startMs, double idleMs, double panMs, double switchMs, string miss)
    {
        var timings = Timings(startMs, FrameStats.Of([idleMs]), FrameStats.Of([panMs]), FrameStats.Of([40, switchMs]));

        Assert.Equal(miss, Assert.Single(timings.Misses()));
        Assert.Contains($"MISSED: {miss}", timings.Text(), StringComparison.Ordinal);
    }

    [Fact]
    public void NoTurnHandedOver_IsAMiss() =>
        Assert.Equal("no turn was handed over", Assert.Single(Timings(switches: FrameStats.None).Misses()));

    [Fact]
    public void NoTimedFrames_MissTheFrameBudgets() =>
        Assert.Equal(
            ["idle frames ran at 0 fps, under 60", "panning ran at 0 fps, under 60"],
            Timings(idle: FrameStats.None, panning: FrameStats.None).Misses());
}
