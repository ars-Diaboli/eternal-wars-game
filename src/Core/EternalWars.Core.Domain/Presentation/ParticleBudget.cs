namespace EternalWars.Core.Domain.Presentation;

/// <summary>Simulation steps per second, emission share and outer radius of local weather in metres.</summary>
public readonly record struct ParticleTier(int FixedFps, float Share, float PatchRadius)
{
    public static ParticleTier Full { get; } = new(30, 1f, 11f);
    public static ParticleTier Reduced { get; } = new(24, 0.8f, 9f);
    public static ParticleTier Lean { get; } = new(15, 0.6f, 7f);
}

/// <summary>Respond to sustained GPU pressure on decorative map particles only (ADR-725).</summary>
public sealed class ParticleBudget
{
    private ParticleTier _tier = ParticleTier.Full;
    private double _seconds;

    public void Reset()
    {
        _tier = ParticleTier.Full;
        _seconds = 0;
    }

    public ParticleTier Observe(double gpuMs, double targetMs, double dt, bool enabled)
    {
        if (!enabled)
        {
            Reset();
            return _tier;
        }

        if (!double.IsFinite(gpuMs) || gpuMs <= 0 || !double.IsFinite(targetMs) || targetMs <= 0 ||
            !double.IsFinite(dt) || dt <= 0)
        {
            _seconds = 0;
            return _tier;
        }

        // A single asset upload or a long pause must never change a tier. Take a
        // fresh set of samples after each step so the renderer can settle.
        var elapsed = Math.Min(0.1, dt);
        var load = gpuMs / targetMs;
        if (_tier != ParticleTier.Lean && load > (_tier == ParticleTier.Full ? 1.08 : 1.35))
        {
            _seconds = Math.Max(0, _seconds) + elapsed;
            if (_seconds >= 0.4)
            {
                _tier = _tier == ParticleTier.Full ? ParticleTier.Reduced : ParticleTier.Lean;
                _seconds = 0;
            }
        }
        else if (_tier != ParticleTier.Full && load < (_tier == ParticleTier.Lean ? 1.05 : 0.88))
        {
            _seconds = Math.Min(0, _seconds) - elapsed;
            if (_seconds <= -2)
            {
                _tier = _tier == ParticleTier.Lean ? ParticleTier.Reduced : ParticleTier.Full;
                _seconds = 0;
            }
        }
        else
        {
            _seconds = 0;
        }

        return _tier;
    }
}
