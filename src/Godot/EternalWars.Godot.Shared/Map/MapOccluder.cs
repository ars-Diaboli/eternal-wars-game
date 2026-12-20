using System.Runtime.CompilerServices;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>Feed the viewport's native hierarchical depth buffer only while map occluders are shown (ADR-719).</summary>
internal partial class MapOccluder : OccluderInstance3D
{
    private sealed class Coverage
    {
        public int Count;
        public bool Original;
    }

    private static readonly ConditionalWeakTable<Viewport, Coverage> Views = new();
    private Viewport? _active;

    public static bool Enabled(MapViewContext context) =>
        context.CastsShadows && context.Viewer.HasValue && !LaunchArguments.NoMapOcclusion;

    public void Bind(Node3D owner, ArrayOccluder3D shape, Transform3D place)
    {
        Occluder = shape;
        Transform = place;
        owner.AddChild(this);
    }

    public override void _EnterTree() => Update(IsVisibleInTree());

    public override void _ExitTree() => Update(false);

    public override void _Notification(int what)
    {
        if (what == NotificationVisibilityChanged && IsInsideTree()) Update(IsVisibleInTree());
    }

    // Count across overlapping old/new worlds during a reload. A hidden level or
    // detached adventure map must not leave the viewport tracing an empty scene.
    private void Update(bool shown)
    {
        if (shown == (_active is not null)) return;
        var viewport = _active ?? GetViewport();
        var coverage = Views.GetValue(viewport, static _ => new Coverage());
        if (shown)
        {
            _active = viewport;
            if (++coverage.Count == 1)
            {
                coverage.Original = viewport.UseOcclusionCulling;
                viewport.UseOcclusionCulling = true;
            }
        }
        else
        {
            _active = null;
            if (--coverage.Count == 0) viewport.UseOcclusionCulling = coverage.Original;
        }
    }

    public void Retire()
    {
        Visible = false;
        var shape = Occluder;
        Occluder = null;
        shape.Dispose();
        QueueFree();
    }
}
