using EternalWars.Core.Domain.Game;
using EternalWars.Godot.Shared.Effects;
using Godot;

namespace EternalWars.Godot.UI;

/// <summary>Reads a <see cref="RenderLoad"/> from the renderer and the engine's monitors, for the timing probes (ADR-521).</summary>
public static class RenderLoads
{
    /// <summary>
    /// The last frame's draw calls and primitives, the video memory held and the nodes alive now, with the map's <paramref name="batches"/>;
    /// with <paramref name="viewport"/>, its shadow passes' share of the draw calls and primitives (ADR-529).
    /// The node counts come from the engine's debug monitors, which a release export leaves at zero; the probes run under the editor's build.
    /// </summary>
    public static RenderLoad Sample(long batches, Viewport? viewport = null) => new(
        (long)RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame),
        (long)RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame),
        (long)RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.VideoMemUsed),
        (long)Performance.GetMonitor(Performance.Monitor.ObjectNodeCount),
        (long)Performance.GetMonitor(Performance.Monitor.ObjectOrphanNodeCount),
        batches)
    {
        ShadowDrawCalls = viewport?.GetRenderInfo(Viewport.RenderInfoType.Shadow, Viewport.RenderInfo.DrawCallsInFrame) ?? 0,
        ShadowPrimitives = viewport?.GetRenderInfo(Viewport.RenderInfoType.Shadow, Viewport.RenderInfo.PrimitivesInFrame) ?? 0,
    };

    /// <summary>Starts timing <paramref name="viewport"/>'s drawing on the GPU and the CPU, for <see cref="RenderTimes"/>.</summary>
    public static void MeasureRenderTimes(Viewport viewport) => ViewportTiming.Set(viewport.GetViewportRid(), ViewportTiming.Consumer.Probe, true);

    /// <summary>What drawing <paramref name="viewport"/> took on the GPU and on the CPU in a recent frame, in milliseconds (once measured).</summary>
    public static (double GpuMs, double CpuMs) RenderTimes(Viewport viewport) =>
        (RenderingServer.ViewportGetMeasuredRenderTimeGpu(viewport.GetViewportRid()),
            RenderingServer.ViewportGetMeasuredRenderTimeCpu(viewport.GetViewportRid()) + RenderingServer.GetFrameSetupTimeCpu());
}
