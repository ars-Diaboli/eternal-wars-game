using Godot;

namespace EternalWars.Godot.Shared.Effects;

/// <summary>F3 and the map share one timing switch. Hiding either must leave the other running.</summary>
public static class ViewportTiming
{
    [Flags]
    public enum Consumer { Overlay = 1, Map = 2, Probe = 4 }

    private static readonly Dictionary<Rid, Consumer> Users = [];

    public static void Set(Rid viewport, Consumer consumer, bool enabled)
    {
        var before = Users.GetValueOrDefault(viewport);
        var after = enabled ? before | consumer : before & ~consumer;
        if (before == after) return;
        if (after == 0) Users.Remove(viewport);
        else Users[viewport] = after;
        if (before == 0 || after == 0) RenderingServer.ViewportSetMeasureRenderTime(viewport, after != 0);
    }
}
