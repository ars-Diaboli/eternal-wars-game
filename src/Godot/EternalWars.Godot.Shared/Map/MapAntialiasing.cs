using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Settings;
using EternalWars.Godot.Shared.Cameras;
using EternalWars.Godot.Shared.Effects;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>Scope Forward+ temporal history and resolution to the active adventure camera (ADR-723, ADR-725).</summary>
internal sealed class MapAntialiasing(StrategyCamera camera, Viewport viewport, MapViewContext context)
{
    private readonly MapResolution _resolution = new();
    private readonly bool _integrated = RenderingServer.GetVideoAdapterType() == RenderingDevice.DeviceType.IntegratedGpu;
    private readonly Viewport.Scaling3DModeEnum _originalMode = viewport.Scaling3DMode;
    private readonly bool _budget = LaunchArguments.Budget;
    private GraphicsLevel _level = GraphicsLevel.High;
    private MapScaling _preference;
    private bool _visible;
    private bool _atmosphere;
    private bool _cinematic;
    private bool _measuring;
    private bool _fsr;
    private bool _enabled;
    private bool _original;
    private CanvasLayer? _detail;
    private Transform3D _pose;
    private float _fov;

    public void Configure(bool visible, bool atmosphere, GraphicsLevel level, MapScaling preference)
    {
        (_visible, _atmosphere, _level, _preference) = (visible, atmosphere, level, preference);
        Resize();
    }

    public void Resize()
    {
        if (!GodotObject.IsInstanceValid(viewport)) return;
        _cinematic = camera.Cinematic;
        var adaptive = _visible && !_cinematic && !_budget;
        _resolution.Configure(adaptive ? _preference : MapScaling.Fixed, _level, _integrated,
            viewport.GetTexture().GetHeight(), Engine.MaxFps);
        var measure = adaptive && (_resolution.Mode != MapScaling.Fixed ||
            (_atmosphere && _level.Fireflies > 0 && !LaunchArguments.FixedParticles));
        if (_measuring != measure)
        {
            _measuring = measure;
            ViewportTiming.Set(viewport.GetViewportRid(), ViewportTiming.Consumer.Map, measure);
        }

        _fsr = _resolution.Mode == MapScaling.Fsr2;
        if (_fsr) Enable(false);
        var mode = _fsr ? Viewport.Scaling3DModeEnum.Fsr2 : _originalMode;
        if (viewport.Scaling3DMode != mode) viewport.Scaling3DMode = mode;
        ApplyScale();
        if (!_fsr) Enable(_visible && _atmosphere && _level.Occlusion && !LaunchArguments.NoMapTaa);
        context.UpdateTemporalView(_enabled || _fsr ? camera : null);
    }

    public void Release() => Configure(false, false, _level, MapScaling.Fixed);

    public ParticleTier Advance(ParticleBudget particles, double dt)
    {
        var gpu = _measuring ? RenderingServer.ViewportGetMeasuredRenderTimeGpu(viewport.GetViewportRid()) : 0;
        if (_resolution.Observe(gpu)) ApplyScale();
        return particles.Observe(gpu, _resolution.TargetMs, dt,
            _measuring && _atmosphere && _level.Fireflies > 0 && !LaunchArguments.FixedParticles);
    }

    private void ApplyScale()
    {
        if (_budget || Mathf.IsEqualApprox(viewport.Scaling3DScale, _resolution.Scale)) return;
        viewport.Scaling3DScale = _resolution.Scale;
        SceneryBatch.Refresh(viewport);
    }

    private void Enable(bool enabled)
    {
        if (_enabled == enabled || !GodotObject.IsInstanceValid(viewport)) return;
        _enabled = enabled;
        if (enabled)
        {
            _original = viewport.UseTaa;
            _pose = camera.GetCameraTransform();
            _fov = camera.Fov;
            _detail ??= CreateDetailPass();
        }
        // Forward+ evaluates the wind vertex shader with current and previous
        // TIME to supply per-vertex motion for leaves, flags and ground cover.
        viewport.UseTaa = enabled || _original;
        if (GodotObject.IsInstanceValid(_detail)) _detail!.Visible = enabled;
    }

    private CanvasLayer CreateDetailPass()
    {
        var layer = new CanvasLayer { Name = "MapDetail", Layer = -100 };
        var quad = new ColorRect
        {
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shared/shaders/map_detail.gdshader") },
        };
        quad.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        layer.AddChild(quad);
        camera.AddChild(layer);
        return layer;
    }

    public void CameraMoved()
    {
        if (_cinematic != camera.Cinematic) Resize();
        if (!_enabled && !_fsr) return;
        context.UpdateTemporalView(camera);
        var pose = camera.GetCameraTransform();
        if (camera.Fov != _fov || pose.Origin.DistanceSquaredTo(_pose.Origin) > 16f ||
            pose.Basis.Z.Dot(_pose.Basis.Z) < 0.98f) Invalidate();
        _pose = pose;
        _fov = camera.Fov;
    }

    public void Invalidate()
    {
        if (_fsr)
        {
            // FSR2 owns its own history even when native TAA is off.
            viewport.Scaling3DMode = Viewport.Scaling3DModeEnum.Bilinear;
            viewport.Scaling3DMode = Viewport.Scaling3DModeEnum.Fsr2;
            return;
        }
        if (!_enabled) return;
        // Recreate viewport history before the first frame of a different
        // viewer or level. No previous player's colour can enter that frame.
        viewport.UseTaa = false;
        viewport.UseTaa = true;
    }
}
