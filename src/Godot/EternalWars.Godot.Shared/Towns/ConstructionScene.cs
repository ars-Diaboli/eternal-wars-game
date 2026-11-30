using EternalWars.Core.Domain.Towns;
using Godot;

namespace EternalWars.Godot.Shared.Towns;

/// <summary>
/// The town scene's construction scene playing (ADR-304): the plot built rises out of the ground through its scaffolding in a cloud of dust
/// (with the Capitol, the citizens' homes rise too) while <see cref="TownScene3D"/> eases its camera to the plot (ADR-456).
/// </summary>
internal sealed class ConstructionScene
{
    private static Texture2D? _puff;

    private readonly IReadOnlyList<TownPlot> _rising;
    private readonly CpuParticles3D _dust;
    private readonly double _seconds;
    private double _elapsed;

    private ConstructionScene(TownPlot plot, IReadOnlyList<TownPlot> rising, CpuParticles3D dust, double seconds) =>
        (Plot, _rising, _dust, _seconds) = (plot, rising, dust, seconds);

    /// <summary>The plot built.</summary>
    public TownPlot Plot { get; }

    /// <summary>
    /// Starts the construction scene of <paramref name="plot"/> (shown, with its building), playing <paramref name="seconds"/>: it sinks into the
    /// ground and the dust rises; with the Capitol, the citizens' homes among <paramref name="plots"/> sink as well.
    /// </summary>
    public static ConstructionScene Start(TownPlot plot, IEnumerable<TownPlot> plots, double seconds)
    {
        var rising = new List<TownPlot>();
        if (plot.BeginRise())
        {
            rising.Add(plot);
        }

        if (plot.Info is { } info && info.Building.Value == BuiltInBuildings.TownHall && info.Level >= BuiltInBuildings.CapitolLevel)
        {
            rising.AddRange(plots.Where(p => p.Info?.State == PlotState.CitizensHomes && p.BeginRise()));
        }

        return new ConstructionScene(plot, rising, Dust(plot, seconds), seconds);
    }

    /// <summary>Plays <paramref name="delta"/> seconds on: the camera arrives first, then the building comes up. True once it has played out.</summary>
    public bool Advance(double delta)
    {
        _elapsed += delta;
        var progress = _elapsed / _seconds;
        var rise = Mathf.SmoothStep(0.2f, 0.9f, (float)progress);
        foreach (var plot in _rising)
        {
            plot.Rise(rise);
        }

        return progress >= 1;
    }

    /// <summary>The building stands; the dust stops and goes once the last of it has settled (a timer of <paramref name="tree"/>).</summary>
    public void End(SceneTree tree)
    {
        foreach (var plot in _rising)
        {
            plot.EndRise();
        }

        if (GodotObject.IsInstanceValid(_dust))
        {
            _dust.Emitting = false;
            var dust = _dust;
            tree.CreateTimer(dust.Lifetime).Timeout += () =>
            {
                if (GodotObject.IsInstanceValid(dust))
                {
                    dust.QueueFree(); // the last of the dust settles first
                }
            };
        }
    }

    /// <summary>The construction scene's dust: soft puffs rising round the plot's foot while the building comes up.</summary>
    private static CpuParticles3D Dust(TownPlot plot, double seconds)
    {
        _puff ??= new GradientTexture2D
        {
            Width = 64,
            Height = 64,
            Fill = GradientTexture2D.FillEnum.Radial,
            FillFrom = new Vector2(0.5f, 0.5f),
            FillTo = new Vector2(0.5f, 0f),
            Gradient = new Gradient { Colors = [Colors.White, new Color(1, 1, 1, 0)], Offsets = [0f, 1f] },
        };
        var bounds = plot.ShownBounds;
        var dust = new CpuParticles3D
        {
            Name = "Dust",
            Amount = 96,
            Lifetime = Math.Clamp(seconds * 0.8, 0.5, 1.6),
            Explosiveness = 0.15f,
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Box,
            EmissionBoxExtents = new Vector3((bounds.Size.X / 2) + 0.6f, 0.2f, (bounds.Size.Z / 2) + 0.6f),
            Direction = Vector3.Up,
            Spread = 75,
            InitialVelocityMin = 1.5f,
            InitialVelocityMax = 4f,
            Gravity = new Vector3(0, -0.6f, 0),
            ScaleAmountMin = 2f,
            ScaleAmountMax = 4f,
            Color = new Color(0.78f, 0.71f, 0.6f, 0.85f),
            ColorRamp = new Gradient { Colors = [Colors.White, new Color(1, 1, 1, 0)], Offsets = [0.35f, 1f] },
            Position = new Vector3(bounds.GetCenter().X, 0.3f, bounds.GetCenter().Z),
            Mesh = new QuadMesh
            {
                Size = new Vector2(1.2f, 1.2f),
                Material = new StandardMaterial3D
                {
                    AlbedoTexture = _puff,
                    Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                    ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                    BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles,
                    BillboardKeepScale = true,
                    VertexColorUseAsAlbedo = true,
                },
            },
            Emitting = true,
        };
        plot.Marker.AddChild(dust);
        return dust;
    }
}
