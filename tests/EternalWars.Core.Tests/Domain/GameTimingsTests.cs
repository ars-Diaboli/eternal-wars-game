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
    public void InvalidFrameMeansMissBothBudgets()
    {
        var invalid = FrameStats.Of([double.NaN]);
        Assert.Equal(2, Timings(idle: invalid, panning: invalid).Misses().Count);
    }

    [Fact]
    public void NoTurnHandedOver_IsAMiss() =>
        Assert.Equal("no turn was handed over", Assert.Single(Timings(switches: FrameStats.None).Misses()));

    [Fact]
    public void IntegratedProfileUses720pWithoutChangingOtherOutputs()
    {
        Assert.Equal((1280, 720), GameTimings.OutputSize(GamePerfProfile.Zen4Low));
        Assert.Equal((1920, 1080), GameTimings.OutputSize(GamePerfProfile.Rx7900XtHigh));
        Assert.Null(GameTimings.OutputSize(GamePerfProfile.Standard));
    }

    [Theory]
    [InlineData(GamePerfProfile.Zen4Low, 20)]
    [InlineData(GamePerfProfile.Standard, 60)]
    [InlineData(GamePerfProfile.Rx7900XtHigh, 120)]
    public void ProfileChecksBothMeansAndKeepsOtherBudgets(GamePerfProfile profile, int fps)
    {
        var ms = 1000.0 / fps;
        var exact = FrameStats.Of([ms]);
        var slow = FrameStats.Of([ms + 1]);
        var timings = Timings(idle: exact, panning: exact) with { Profile = profile };
        Assert.Equal(ms, timings.FrameBudgetMs);
        Assert.Empty(timings.Misses());
        Assert.Contains($"{profile}, {fps} fps", timings.Text(), StringComparison.Ordinal);
        Assert.StartsWith("idle frames", Assert.Single((timings with { Idle = slow }).Misses()), StringComparison.Ordinal);
        Assert.StartsWith("panning", Assert.Single((timings with { Panning = slow }).Misses()), StringComparison.Ordinal);
        Assert.Equal(2, (timings with { StartMs = 7001, Switches = FrameStats.Of([401]) }).Misses().Count);
    }

    [Fact]
    public void NoTimedFrames_MissTheFrameBudgets() =>
        Assert.Equal(
            ["idle frames ran at 0 fps, under 60", "panning ran at 0 fps, under 60"],
            Timings(idle: FrameStats.None, panning: FrameStats.None).Misses());
}
