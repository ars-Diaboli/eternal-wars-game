using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Settings;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>Resolution of the adventure map's 3D buffer, separate from the HUD (ADR-725).</summary>
public sealed class MapResolution
{
    private double _pressure;
    private double _headroom;
    private int _settle;
    private bool _integratedAuto;
    private float _floor;
    private float _ceiling;

    public float Scale { get; private set; } = 1f;
    public MapScaling Mode { get; private set; } = MapScaling.Fixed;
    public double TargetMs { get; private set; }

    public void Configure(MapScaling preference, GraphicsLevel level, bool integrated, int outputHeight, int fpsLimit)
    {
        Mode = preference switch
        {
            MapScaling.Auto => integrated ? MapScaling.Dynamic : MapScaling.Fixed,
            MapScaling.Dynamic or MapScaling.Fsr2 => preference,
            _ => MapScaling.Fixed,
        };
        // Auto spends the integrated frame budget on detail. Explicit modes keep their
        // faster response and preset ceiling as an opt-in performance option (ADR-752).
        _integratedAuto = integrated && preference == MapScaling.Auto;
        var fps = _integratedAuto ? GameTimings.IntegratedFps
            : integrated || level == GraphicsLevel.Low ? 30 : 60;
        TargetMs = 1000d / (fpsLimit > 0 ? Math.Min(fpsLimit, fps) : fps);
        // FSR2 at native resolution is an expensive second AA option. Keep the preset's
        // normal AA for fixed rendering and reserve FSR2 for actual reconstruction.
        var minimum = level == GraphicsLevel.High ? 2f / 3 : 0.5f;
        _ceiling = Mode == MapScaling.Fsr2 ? 0.75f : level.RenderScale;
        if (_integratedAuto)
        {
            minimum = 0.75f;
            _ceiling = 1f;
        }

        _floor = Math.Clamp(540f / Math.Max(1, outputHeight), minimum, _ceiling);
        Scale = _ceiling;
        Settle();
    }

    private void Settle()
    {
        _pressure = _headroom = 0;
        _settle = 10; // discard delayed GPU samples and buffer allocations after a resize
    }

    /// <summary>Only GPU work counts. A slow CPU frame, a cap or a VSync wait cannot trigger downscaling.</summary>
    public bool Observe(double gpuMs)
    {
        if (Mode == MapScaling.Fixed || _floor == _ceiling || !(gpuMs > 0) || !double.IsFinite(gpuMs)) return false;
        if (_settle > 0)
        {
            _settle--;
            return false;
        }

        // A handful of very slow frames can skip a step. Require sustained room for
        // the additional pixels before moving up to avoid rebuilding targets in a loop.
        var next = Math.Min(Scale + 0.125f, _ceiling);
        var ratio = gpuMs / TargetMs;
        var duration = Math.Min(gpuMs, 80);
        _pressure = ratio > 1.08 ? _pressure + duration : Math.Max(0, _pressure - 2 * TargetMs);
        // At 6 fps a few fast frames could otherwise count as seconds of recovery.
        var recovery = _integratedAuto ? Math.Min(TargetMs, gpuMs) : TargetMs;
        _headroom = ratio * next * next < 0.88 * Scale * Scale ? _headroom + recovery : 0;
        if (_pressure >= 520 && Scale > _floor)
        {
            Scale = Math.Max(_floor, Scale - (ratio > 1.8 ? 0.25f : 0.125f));
        }
        else if (_headroom >= 3500 && Scale < _ceiling)
        {
            Scale = next;
        }
        else
        {
            return false;
        }

        Settle();
        return true;
    }
}
