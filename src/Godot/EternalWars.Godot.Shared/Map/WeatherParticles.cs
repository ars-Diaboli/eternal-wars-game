using EternalWars.Core.Domain.Presentation;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>Separate falling and rising particles. Their emission rates crossfade without restarting the whole weather system.</summary>
internal partial class WeatherParticles : Node3D
{
    private GpuParticles3D _snow = null!;
    private GpuParticles3D _rain = null!;
    private GpuParticles3D _sparks = null!;
    private GpuParticles3D _specks = null!;

    private readonly ShaderMaterial _soft = new()
    {
        Shader = GD.Load<Shader>("res://shared/shaders/weather.gdshader"),
    };

    private Texture2D? _mask;
    private readonly ShaderMaterial _drops = new();
    private readonly ShaderMaterial _flakes = new();

    public void Build()
    {
        _snow = Layer("Snow", 650, -1.05f, 0.031f, 0.031f, new Color(0.92f, 0.96f, 1f, 0.86f));
        _rain = Layer("Rain", 1000, -6.5f, 0.012f, 0.22f, new Color(0.65f, 0.79f, 0.93f, 0.44f));
        _sparks = Layer("Embers", 300, 0.84f, 0.023f, 0.045f, new Color(3.2f, 0.61f, 0.1f, 0.92f));
        _specks = Layer("Drift", 410, -0.29f, 0.028f, 0.025f, Colors.White);
        _drops.Shader = _flakes.Shader = _soft.Shader;
        _drops.SetShaderParameter("falling", 1);
        _flakes.SetShaderParameter("falling", 2);
        _rain.MaterialOverride = _drops;
        _snow.MaterialOverride = _flakes;
    }

    private GpuParticles3D Layer(string name, int count, float speed, float width, float height, Color color)
    {
        var life = Math.Min(6f, 6f / Math.Abs(speed));
        var process = new ParticleProcessMaterial
        {
            EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Box,
            EmissionBoxExtents = new Vector3(8, 0.9f, 7),
            Direction = speed < 0 ? Vector3.Down : Vector3.Up,
            Spread = 8f, InitialVelocityMin = Math.Abs(speed) * 0.82f, InitialVelocityMax = Math.Abs(speed),
            ScaleMin = 0.55f, ScaleMax = 1.25f, Gravity = Vector3.Zero, Color = color,
        };
        var layer = new GpuParticles3D
        {
            Name = name, Emitting = false, Amount = count, Lifetime = life, Preprocess = life * 0.6f,
            Position = Vector3.Up * (speed > 0 ? 0.4f : Math.Min(4f, -speed * life * 0.7f)),
            ProcessMaterial = process, DrawPass1 = new QuadMesh { Size = new Vector2(width, height) },
            VisibilityAabb = new Aabb(-12, -9, -11, 24, 18, 22),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            MaterialOverride = _soft,
        };
        AddChild(layer);
        return layer;
    }

    public void Clear()
    {
        foreach (var layer in new[] { _snow, _rain, _sparks, _specks })
        {
            if (layer.Emitting || layer.AmountRatio > 0f)
            {
                layer.AmountRatio = 0f;
                layer.Restart();
                layer.Emitting = false;
            }
        }
    }

    public void ShowAt(Vector3 ground, AirMix air, float quality, MapViewContext context)
    {
        Position = ground;
        Visible = quality > 0;
        var weather = context.WeatherMaps.GetValueOrDefault(context.Level);
        Texture2D? mask = weather.Rates;
        if (_mask != mask)
        {
            _mask = mask;
            _drops.SetShaderParameter("precipitation", mask is null ? default(Variant) : mask);
            _flakes.SetShaderParameter("precipitation", mask is null ? default(Variant) : mask);
        }

        SetRate(_snow, weather.Snow ? quality : 0, air.Wind);
        SetRate(_rain, weather.Rain ? quality : 0, air.Wind);
        SetRate(_sparks, air.Fire * quality, air.Wind);
        SetRate(_specks, air.Specks * quality, air.Wind);
        if (_specks.Emitting)
        {
            var c = air.SpeckColor;
            ((ParticleProcessMaterial)_specks.ProcessMaterial).Color = new Color(c.R, c.G, c.B, 0.78f);
        }
    }

    private static void SetRate(GpuParticles3D layer, float rate, float wind)
    {
        layer.Emitting = rate > 0.01f;
        if (layer.Emitting)
        {
            layer.AmountRatio = rate;
            ((ParticleProcessMaterial)layer.ProcessMaterial).Gravity = new Vector3(wind * 0.12f, 0, wind * 0.04f);
        }
    }
}
