using EternalWars.Godot.Shared.Cameras;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>Temporal accumulation for the map's valley fog. Never blend across players or a camera cut (ADR-719).</summary>
internal sealed class MapMistHistory(global::Godot.Environment environment, StrategyCamera camera)
{
    private readonly int _size = ProjectSettings.GetSettingWithOverride("rendering/environment/volumetric_fog/volume_size").AsInt32();
    private readonly int _depth = ProjectSettings.GetSettingWithOverride("rendering/environment/volumetric_fog/volume_depth").AsInt32();
    private bool _enabled;
    private bool _reduced;
    private Transform3D _pose;
    private float _fov;
    private float _weight = -1f;
    private int _cut = -1;
    private int _moved = -1;

    public void Enable(bool enabled)
    {
        if (_enabled == enabled) return;
        _enabled = enabled;
        CameraMoved();
        Invalidate();
    }

    public void CameraMoved()
    {
        // Grid resolution is renderer-wide. Restore the project's grid when leaving
        // the map or switching to a cinematic lens. Preserve all depth slices so the
        // thin mist layer samples the same height range during pans.
        var reduced = _enabled && camera.Current && !camera.Cinematic && !LaunchArguments.FullMistGrid;
        if (reduced != _reduced)
        {
            _reduced = reduced;
            RenderingServer.EnvironmentSetVolumetricFogVolumeSize(reduced ? Math.Min(_size, 56) : _size, _depth);
            Invalidate();
        }

        if (!_enabled) return;
        var pose = camera.GetCameraTransform();
        if (!camera.Current || camera.Fov != _fov || pose.Origin.DistanceSquaredTo(_pose.Origin) > 16f
            || pose.Basis.Z.Dot(_pose.Basis.Z) < 0.98f)
        {
            Invalidate();
        }

        _pose = pose;
        _fov = camera.Fov;
        _moved = Engine.GetFramesDrawn();
    }

    public void Invalidate()
    {
        // A zero history weight still writes the new frame for the next reprojection.
        _cut = Engine.GetFramesDrawn();
        SetWeight(0f);
    }

    public void Advance()
    {
        if (!_enabled) return;
        var frame = Engine.GetFramesDrawn();
        SetWeight(frame == _cut ? 0f : frame == _moved ? 0.65f : 0.9f);
    }

    private void SetWeight(float weight)
    {
        if (_weight == weight) return;
        _weight = weight;
        environment.VolumetricFogTemporalReprojectionAmount = weight;
    }
}
