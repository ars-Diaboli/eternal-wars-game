using EternalWars.Core.Domain.Game;
using Godot;

namespace EternalWars.Godot.UI;

/// <summary>Reads a <see cref="RenderLoad"/> from the renderer and the engine's monitors, for the timing probes (ADR-521).</summary>
public static class RenderLoads
{
    /// <summary>
    /// The last frame's draw calls and primitives, the video memory held and the nodes alive now, with the map's <paramref name="batches"/>.
    /// The node counts come from the engine's debug monitors, which a release export leaves at zero; the probes run under the editor's build.
    /// </summary>
    public static RenderLoad Sample(long batches) => new(
        (long)RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame),
        (long)RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame),
        (long)RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.VideoMemUsed),
        (long)Performance.GetMonitor(Performance.Monitor.ObjectNodeCount),
        (long)Performance.GetMonitor(Performance.Monitor.ObjectOrphanNodeCount),
        batches);
}
