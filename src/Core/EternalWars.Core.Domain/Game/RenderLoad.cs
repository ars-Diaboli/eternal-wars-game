using System.Globalization;

namespace EternalWars.Core.Domain.Game;

/// <summary>
/// What one frame cost the renderer and what the scene tree held then, as the timing probes read them (ADR-521): the counts behind the frame
/// time. Unlike the times they are the same on every machine for a map, a camera and a window size, so a batch lost or a node leaked shows
/// exactly.
/// </summary>
/// <param name="DrawCalls">Draw calls in the frame, the depth pass and the shadow passes included.</param>
/// <param name="Primitives">Triangles (and lines) drawn in the frame, shadow passes included.</param>
/// <param name="VideoMemoryBytes">Video memory the game holds.</param>
/// <param name="Nodes">Nodes alive, in the tree or not.</param>
/// <param name="OrphanNodes">Nodes alive outside the tree: built and never added, or removed and never freed.</param>
/// <param name="Batches">Batches the map's object views draw their scenery and objects with, every level summed.</param>
public sealed record RenderLoad(long DrawCalls, long Primitives, long VideoMemoryBytes, long Nodes, long OrphanNodes, long Batches)
{
    /// <summary>The larger of each number: the peak over the frames sampled.</summary>
    public RenderLoad Max(RenderLoad other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return new(
            Math.Max(DrawCalls, other.DrawCalls), Math.Max(Primitives, other.Primitives), Math.Max(VideoMemoryBytes, other.VideoMemoryBytes),
            Math.Max(Nodes, other.Nodes), Math.Max(OrphanNodes, other.OrphanNodes), Math.Max(Batches, other.Batches));
    }

    /// <summary>The numbers on one line of a report.</summary>
    public string Text() => string.Create(
        CultureInfo.InvariantCulture,
        $"{DrawCalls,7:N0} draw calls   {Primitives,10:N0} primitives   {VideoMemoryBytes / (1024.0 * 1024.0),6:N0} MB video   {Nodes,7:N0} nodes ({OrphanNodes:N0} orphans)   {Batches,6:N0} batches");
}

/// <summary>The most a frame of a timed map may cost (ADR-521): set from a recorded run with a margin, and lowered when the work gets cheaper.</summary>
/// <param name="DrawCalls">Draw calls in a frame.</param>
/// <param name="Primitives">Primitives in a frame.</param>
/// <param name="VideoMemoryBytes">Video memory held.</param>
public sealed record RenderBudget(long DrawCalls, long Primitives, long VideoMemoryBytes)
{
    /// <summary>What of <paramref name="load"/> is over this budget, in words, for the frames named <paramref name="frames"/>.</summary>
    public IEnumerable<string> Over(string frames, RenderLoad load)
    {
        ArgumentNullException.ThrowIfNull(load);
        if (load.DrawCalls > DrawCalls)
        {
            yield return string.Create(CultureInfo.InvariantCulture, $"{frames} took {load.DrawCalls:N0} draw calls, over {DrawCalls:N0}");
        }

        if (load.Primitives > Primitives)
        {
            yield return string.Create(CultureInfo.InvariantCulture, $"{frames} drew {load.Primitives:N0} primitives, over {Primitives:N0}");
        }

        if (load.VideoMemoryBytes > VideoMemoryBytes)
        {
            yield return string.Create(
                CultureInfo.InvariantCulture, $"{frames} held {load.VideoMemoryBytes / (1024.0 * 1024.0):N0} MB of video memory, over {VideoMemoryBytes / (1024.0 * 1024.0):N0} MB");
        }
    }
}
