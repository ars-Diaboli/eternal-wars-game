using EternalWars.Godot.Shared.Cameras;
using EternalWars.Godot.Shared.Events;
using Godot;

namespace EternalWars.Godot.UI.Editor.Shell;

/// <summary>Cover only the opaque interiors of the editor docks in the 3D depth pass.
/// The camera and the screen coordinates used by tools and the minimap stay unchanged.</summary>
internal sealed class DockDepth
{
    private const string ShaderPath = "res://shared/shaders/ui_dock_depth.gdshader";
    private readonly EditorWorkspace _workspace;
    private readonly PanelContainer[] _panels;
    private readonly MeshInstance3D _mask = new()
    {
        Name = "DockDepth", Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        GIMode = GeometryInstance3D.GIModeEnum.Disabled,
    };
    private readonly ImmediateMesh _mesh = new();
    private readonly ShaderMaterial _material = new() { Shader = GD.Load<Shader>(ShaderPath) };
    private bool _queued;
    private bool _exporting;

    public DockDepth(EditorWorkspace workspace, PanelContainer[] panels)
    {
        _workspace = workspace;
        _panels = panels;
        _mask.Mesh = _mesh;
        workspace.AddChild(_mask);
        RenderingServer.InstanceSetIgnoreCulling(_mask.GetInstance(), true);
        var viewport = workspace.GetViewport();
        workspace.WhileInTree(() => viewport.SizeChanged += Refresh, () => viewport.SizeChanged -= Refresh);
        workspace.PageChanged += Refresh;
        workspace.MapView.ItemRectChanged += Refresh;
        foreach (var panel in panels)
        {
            panel.ItemRectChanged += Refresh;
            panel.VisibilityChanged += Refresh;
            panel.ThemeChanged += Refresh;
        }

        Refresh();
    }

    public void SetExporting(bool exporting)
    {
        _exporting = exporting;
        Refresh();
    }

    public void Refresh()
    {
        if (_queued || !_workspace.IsInsideTree() || !_mask.IsInsideTree()) return;
        // A splitter may move twice during layout. Discard its old rectangle immediately.
        _mask.Visible = false;
        _queued = true;
        Callable.From(Rebuild).CallDeferred();
        // Queue the new rectangles before the camera schedules its deferred uploads.
        if (_workspace.GetViewport().GetCamera3D() is EditorCamera camera) camera.SetOpaqueDocks([]);
    }

    private void Rebuild()
    {
        _queued = false;
        if (_exporting || !GodotObject.IsInstanceValid(_workspace) || !_workspace.IsInsideTree() ||
            !_workspace.MapView.IsVisibleInTree() || _workspace.GetViewport().GetCamera3D() is not EditorCamera { Environment: null } camera)
        {
            return;
        }

        _mesh.ClearSurfaces();
        var size = _workspace.GetViewportRect().Size;
        if (size.X <= 0 || size.Y <= 0) return;
        // Forward+ writes clip coordinates directly. The top of the editor viewport
        // is -1 on both axes here. Inverting Y would cover the map above the dock.
        if (RenderingServer.GetCurrentRenderingMethod() != "forward_plus") return;
        var scale = new Vector2(2 / size.X, 2 / size.Y);
        var interiors = new List<Rect2>();
        foreach (var panel in _panels)
        {
            if (!panel.IsVisibleInTree() || panel.SelfModulate.A < 1 ||
                panel.GetThemeStylebox("panel") is not StyleBoxFlat { DrawCenter: true, BgColor.A: 1 } style ||
                style.Skew != Vector2.Zero || !OpaqueAncestors(panel)) continue;

            var transform = panel.GetGlobalTransformWithCanvas();
            if (transform.X.Y != 0 || transform.Y.X != 0) continue;
            // Leave room for panel borders, rounded corners and nearby screen-space water samples.
            var radius = Math.Max(Math.Max(style.CornerRadiusTopLeft, style.CornerRadiusTopRight),
                Math.Max(style.CornerRadiusBottomLeft, style.CornerRadiusBottomRight));
            var border = style.GetMinimumSize();
            var inset = Math.Max(Math.Max(16, radius), Math.Max(border.X, border.Y));
            var interior = new Rect2(Vector2.Zero, panel.Size).Grow(-inset);
            if (!interior.HasArea()) continue;
            var rect = transform * interior;
            if (interiors.Count == 0) _mesh.SurfaceBegin(Mesh.PrimitiveType.Triangles, _material);
            interiors.Add(rect);
            var a = rect.Position * scale - Vector2.One;
            var b = rect.End * scale - Vector2.One;
            _mesh.SurfaceAddVertex(new Vector3(a.X, a.Y, 0));
            _mesh.SurfaceAddVertex(new Vector3(a.X, b.Y, 0));
            _mesh.SurfaceAddVertex(new Vector3(b.X, b.Y, 0));
            _mesh.SurfaceAddVertex(new Vector3(b.X, b.Y, 0));
            _mesh.SurfaceAddVertex(new Vector3(b.X, a.Y, 0));
            _mesh.SurfaceAddVertex(new Vector3(a.X, a.Y, 0));
        }

        if (interiors.Count == 0) return;
        _mesh.SurfaceEnd();
        _mask.Visible = true;
        camera.SetOpaqueDocks([.. interiors]);
    }

    private static bool OpaqueAncestors(CanvasItem panel)
    {
        for (CanvasItem? item = panel; item is not null; item = item.GetParent() as CanvasItem)
        {
            if (item.Modulate.A < 1 || item.Material is not null) return false;
        }
        return true;
    }
}
