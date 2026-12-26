using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Settings;

namespace EternalWars.Core.Tests.Domain;

/// <summary>
/// The renderer's and the tree's numbers in the timing reports (ADR-521): a frame over its draw-call, primitive or video-memory budget is a
/// miss, and so are nodes that pile up or stay outside the tree over the turn switches.
/// </summary>
public class RenderLoadTests
{
    private const long Megabyte = 1024 * 1024;
    private static readonly FrameStats Smooth = FrameStats.Of([10, 10, 10, 10]);

    private static readonly RenderLoad Within = new(
        GameTimings.DrawCallBudget, GameTimings.PrimitiveBudget, 1_900L * Megabyte, Nodes: 9000, OrphanNodes: 3, Batches: 400);

    private static GameTimings Game(RenderLoad? idle = null, RenderLoad? peak = null, RenderLoad? end = null) =>
        new("test map", 3000, Smooth, Smooth, FrameStats.Of([120, 80]), Smooth, Kept: 4, Redrawn: 20)
        {
            IdleLoad = idle ?? Within, PanningPeak = peak ?? Within, EndLoad = end ?? Within,
        };

    [Fact]
    public void Max_TakesTheLargerOfEachNumber()
    {
        var one = new RenderLoad(DrawCalls: 10, Primitives: 500, VideoMemoryBytes: 7, Nodes: 3, OrphanNodes: 9, Batches: 1);
        var other = new RenderLoad(DrawCalls: 12, Primitives: 400, VideoMemoryBytes: 8, Nodes: 2, OrphanNodes: 9, Batches: 5);

        Assert.Equal(new RenderLoad(12, 500, 8, 3, 9, 5), one.Max(other));
    }

    [Fact]
    public void Text_NamesEveryNumber() =>
        Assert.Equal(
            "  1,234 draw calls    2,000,000 primitives      512 MB video     9,000 nodes (3 orphans)      400 batches",
            new RenderLoad(1234, 2_000_000, 512 * Megabyte, 9000, 3, 400).Text());

    [Fact]
    public void TheShadowPasses_WhenRead_AreTheLastNumbers_AndTheirPeakIsKept()
    {
        var one = new RenderLoad(1234, 2_000_000, 512 * Megabyte, 9000, 3, 400) { ShadowDrawCalls = 800, ShadowPrimitives = 1_500_000 };

        Assert.Equal(
            "  1,234 draw calls    2,000,000 primitives      512 MB video     9,000 nodes (3 orphans)      400 batches   (shadows 800 / 1,500,000)",
            one.Text());
        var peak = one.Max(one with { ShadowDrawCalls = 900, ShadowPrimitives = 10 });
        Assert.Equal((900L, 1_500_000L), (peak.ShadowDrawCalls, peak.ShadowPrimitives));
    }

    [Fact]
    public void TheGame_WithItsIdleRenderTimes_ReportsTheGpuAndTheCpu()
    {
        var timings = Game() with { IdleRender = (FrameStats.Of([15, 15, 16]), FrameStats.Of([2, 2, 3])) };

        Assert.Contains("idle render GPU mean   15.3 ms   p95   16.0 ms;   CPU mean    2.3 ms   p95    3.0 ms", timings.Text(), StringComparison.Ordinal);
        Assert.DoesNotContain("idle render", Game().Text(), StringComparison.Ordinal);
    }

    [Fact]
    public void MedianUsesTheSameRankAsTheGeometryProbe()
    {
        Assert.Equal(0, FrameStats.None.P50Ms);
        Assert.Equal(2, FrameStats.Of([4, 1, 2, 3]).P50Ms);
        Assert.Equal(3, FrameStats.Of([4, 1, 2, 3, 5]).P50Ms);
    }

    [Fact]
    public void MotionReportsItsOwnRenderDistribution()
    {
        var gpu = FrameStats.Of([14, 16, 20]);
        var cpu = FrameStats.Of([1, 3, 5]);
        var text = (Game() with { IdleRender = (Smooth, Smooth), PanRender = (gpu, cpu) }).Text();
        var pan = Assert.Single(text.Split('\n'), line => line.StartsWith("pan render", StringComparison.Ordinal));
        Assert.Contains("p50 GPU 16.0 ms CPU 3.0 ms", pan, StringComparison.Ordinal);
        Assert.Contains("p95   20.0 ms", pan, StringComparison.Ordinal);
        Assert.DoesNotContain("pan render", Game().Text(), StringComparison.Ordinal);
    }

    [Fact]
    public void ABudget_NamesEachNumberOverIt()
    {
        var budget = new RenderBudget(DrawCalls: 1000, Primitives: 50_000, VideoMemoryBytes: 256 * Megabyte);

        Assert.Empty(budget.Over("a frame", new RenderLoad(1000, 50_000, 256 * Megabyte, 1, 0, 1)));
        Assert.Equal(
            ["a frame took 1,001 draw calls, over 1,000", "a frame drew 50,001 primitives, over 50,000", "a frame held 300 MB of video memory, over 256 MB"],
            budget.Over("a frame", new RenderLoad(1001, 50_001, 300 * Megabyte, 1, 0, 1)));
    }

    [Fact]
    public void TheGame_AtItsBudgets_MissesNothing_AndReportsTheLoads()
    {
        var timings = Game();

        Assert.Empty(timings.Misses());
        Assert.Contains("idle frame  " + Within.Text(), timings.Text(), StringComparison.Ordinal);
        Assert.Contains("pan peak    " + Within.Text(), timings.Text(), StringComparison.Ordinal);
        Assert.Contains("at the end  " + Within.Text(), timings.Text(), StringComparison.Ordinal);
        Assert.Contains("frame budget", timings.Text(), StringComparison.Ordinal);
    }

    [Fact]
    public void TheGame_WithoutLoads_ReportsNoneAndMissesNothing()
    {
        var timings = new GameTimings("test map", 3000, Smooth, Smooth, FrameStats.Of([120, 80]), Smooth, Kept: 4, Redrawn: 20);

        Assert.Empty(timings.Misses());
        Assert.DoesNotContain("frame budget", timings.Text(), StringComparison.Ordinal);
    }

    [Fact]
    public void TheGame_OverAFrameBudget_MissesIt_ForTheIdleAndThePanningFrames()
    {
        var dear = Within with { DrawCalls = GameTimings.DrawCallBudget + 1 };

        Assert.Equal(
            [FormattableString.Invariant($"an idle frame took {dear.DrawCalls:N0} draw calls, over {GameTimings.DrawCallBudget:N0}")],
            Game(idle: dear, end: dear).Misses());
        Assert.Equal(
            [FormattableString.Invariant($"a panning frame drew {GameTimings.PrimitiveBudget + 1:N0} primitives, over {GameTimings.PrimitiveBudget:N0}")],
            Game(peak: Within with { Primitives = GameTimings.PrimitiveBudget + 1 }).Misses());
    }

    [Fact]
    public void TheGame_WithNodesPilingUpOverTheSwitches_MissesTheNodeBudget()
    {
        Assert.Empty(Game(end: Within with { Nodes = Within.Nodes + GameTimings.NodeGrowthBudget }).Misses());
        Assert.Equal(
            [FormattableString.Invariant($"{GameTimings.NodeGrowthBudget + 1:N0} more nodes alive after the switches than before, over {GameTimings.NodeGrowthBudget:N0}")],
            Game(end: Within with { Nodes = Within.Nodes + GameTimings.NodeGrowthBudget + 1 }).Misses());
    }

    [Fact]
    public void TheGame_WithMoreNodesOutsideTheTreeAfterTheSwitches_MissesIt() =>
        Assert.Equal(
            ["2 more nodes outside the tree after the switches than before (removed and never freed)"],
            Game(end: Within with { OrphanNodes = Within.OrphanNodes + 2 }).Misses());

    [Theory]
    [InlineData(GamePerfProfile.Standard, GraphicsQuality.High, 5700)]
    [InlineData(GamePerfProfile.Standard, GraphicsQuality.Medium, 3800)]
    [InlineData(GamePerfProfile.Standard, GraphicsQuality.Low, 1900)]
    [InlineData(GamePerfProfile.Rx7900XtHigh, GraphicsQuality.High, 5700)]
    [InlineData(GamePerfProfile.Zen4Low, GraphicsQuality.Low, 1900)]
    public void GameMemoryLimitFollowsGraphicsAtIdleAndDuringPanning(GamePerfProfile profile, GraphicsQuality graphics, int mb)
    {
        var exact = Within with { VideoMemoryBytes = mb * Megabyte };
        var over = exact with { VideoMemoryBytes = exact.VideoMemoryBytes + 1 };
        var fast = FrameStats.Of([6, 6]);
        var game = Game(exact, exact) with { Profile = profile, Graphics = graphics, Idle = fast, Panning = fast };
        Assert.Empty(game.Misses());
        Assert.Contains(FormattableString.Invariant($"{mb:N0} MB video"), game.Text(), StringComparison.Ordinal);
        Assert.Equal(2, (game with { IdleLoad = over, PanningPeak = over }).Misses().Count);
    }

    [Theory]
    [InlineData(true, GraphicsQuality.Medium, 5700)]
    [InlineData(false, GraphicsQuality.Medium, 5700)]
    [InlineData(true, GraphicsQuality.High, 7700)]
    [InlineData(false, GraphicsQuality.High, 7700)]
    public void EditorMemoryLimitAppliesAtIdleAndAfterPainting(bool rollout, GraphicsQuality graphics, int mb)
    {
        var limit = mb * Megabyte;
        var exact = Within with { VideoMemoryBytes = limit };
        var over = exact with { VideoMemoryBytes = limit + 1 };
        var editor = new EditorTimings("test map", 1200, 200, Smooth, FrameStats.Of([6, 6]), Smooth, 20, 90)
        {
            Rx7900Xt = true, LodRollout = rollout, Graphics = graphics, IdleLoad = exact, EndLoad = exact,
        };
        Assert.Empty(editor.Misses());
        Assert.Contains(FormattableString.Invariant($"{mb:N0} MB video"), editor.Text(), StringComparison.Ordinal);
        Assert.Equal(2, (editor with { IdleLoad = over, EndLoad = over }).Misses().Count);
    }

    [Fact]
    public void TheEditor_OverAFrameBudget_MissesIt()
    {
        var within = new RenderLoad(EditorTimings.DrawCallBudget, EditorTimings.PrimitiveBudget, 7_700L * Megabyte, 5000, 2, 300);
        var timings = new EditorTimings("test map", 1200, 200, Smooth, Smooth, Smooth, 20, 90) { IdleLoad = within, EndLoad = within };

        Assert.Empty(timings.Misses());
        Assert.Contains("idle frame  " + within.Text(), timings.Text(), StringComparison.Ordinal);
        Assert.Equal(
            [FormattableString.Invariant($"a frame after the stroke took {EditorTimings.DrawCallBudget + 1:N0} draw calls, over {EditorTimings.DrawCallBudget:N0}")],
            (timings with { EndLoad = within with { DrawCalls = EditorTimings.DrawCallBudget + 1 } }).Misses());
    }
}
