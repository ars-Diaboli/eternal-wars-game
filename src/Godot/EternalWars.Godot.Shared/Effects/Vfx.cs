using Godot;

namespace EternalWars.Godot.Shared.Effects;

/// <summary>
/// The game's particle effects (ADR-487), made in code from a soft round dot and a spark, no art files: dust under a walking hero, sparkles
/// over things to pick up, smoke from a town's chimneys, a spell's burst in its element's colour, fireflies at dusk. Each is a
/// <see cref="GpuParticles3D"/> placed by its caller; a one-shot effect frees itself when it has played. Their materials and meshes are made
/// once and shared. The adventure map's lasting effects (smoke, sparkles) are drawn under the fog of war, whatever their distance to the camera
/// (<see cref="UnderFogPriority"/>), so a remembered town or pickup out of sight does not smoke or sparkle through it.
/// </summary>
public static class Vfx
{
    /// <summary>
    /// The map effects' place among transparent things: before the fog (<see cref="Map.FogView"/>, at the default 0), which otherwise draws
    /// under those nearer the camera than its own anchor.
    /// </summary>
    private const int UnderFogPriority = -1;

    private static StandardMaterial3D? _soft;
    private static StandardMaterial3D? _glowing;
    private static StandardMaterial3D? _softUnderFog;
    private static StandardMaterial3D? _glowingUnderFog;
    private static QuadMesh? _dot;
    private static QuadMesh? _spark;

    /// <summary>A puff of dust where a hero's step lands, in the ground's colour.</summary>
    public static GpuParticles3D Dust(Color ground)
    {
        var process = new ParticleProcessMaterial
        {
            EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Ring,
            EmissionRingRadius = 0.18f,
            EmissionRingInnerRadius = 0.05f,
            EmissionRingHeight = 0.02f,
            EmissionRingAxis = Vector3.Up,
            Direction = Vector3.Up,
            Spread = 70f,
            InitialVelocityMin = 0.25f,
            InitialVelocityMax = 0.55f,
            Gravity = new Vector3(0, -0.4f, 0),
            DampingMin = 1.5f,
            DampingMax = 2.5f,
            ScaleMin = 0.6f,
            ScaleMax = 1.1f,
            ScaleCurve = Grow(0.5f, 1.4f),
            ColorRamp = Fade(ground.Lightened(0.15f) with { A = 0.5f }),
        };

        return OneShot(process, Dot(), Soft(), amount: 7, lifetime: 0.7f, size: 0.22f);
    }

    /// <summary>A few slow golden sparkles rising over a thing to pick up, all the time.</summary>
    public static GpuParticles3D Sparkles()
    {
        var process = new ParticleProcessMaterial
        {
            EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Box,
            EmissionBoxExtents = new Vector3(0.32f, 0.15f, 0.32f),
            Direction = Vector3.Up,
            Spread = 15f,
            InitialVelocityMin = 0.08f,
            InitialVelocityMax = 0.2f,
            Gravity = Vector3.Zero,
            ScaleMin = 0.5f,
            ScaleMax = 1f,
            ScaleCurve = Twinkle(),
            ColorRamp = Fade(new Color(1f, 0.9f, 0.55f, 1f), fadeIn: true),
        };

        var sparkles = new GpuParticles3D
        {
            Name = "Sparkles",
            ProcessMaterial = process,
            DrawPass1 = Spark(),
            MaterialOverride = _glowingUnderFog ??= UnderFog(Glowing()),
            Amount = 4,
            Lifetime = 1.6f,
            Preprocess = 1.6f,
            Randomness = 0.6f,
            Position = new Vector3(0, 0.35f, 0),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            VisibilityAabb = new Aabb(new Vector3(-0.6f, -0.3f, -0.6f), new Vector3(1.2f, 1.2f, 1.2f)),
        };
        return sparkles;
    }

    /// <summary>A thin column of grey smoke drifting with the wind, from a chimney.</summary>
    public static GpuParticles3D Smoke()
    {
        var process = new ParticleProcessMaterial
        {
            Direction = Vector3.Up,
            Spread = 8f,
            InitialVelocityMin = 0.22f,
            InitialVelocityMax = 0.32f,
            Gravity = new Vector3(0.12f, 0.02f, 0.05f), // the wind takes it
            DampingMin = 0.05f,
            DampingMax = 0.1f,
            ScaleMin = 0.7f,
            ScaleMax = 1f,
            ScaleCurve = Grow(0.4f, 2.6f),
            ColorRamp = Fade(new Color(0.72f, 0.7f, 0.68f, 0.38f), fadeIn: true),
            AngleMin = 0f,
            AngleMax = 360f,
        };

        return new GpuParticles3D
        {
            Name = "Smoke",
            ProcessMaterial = process,
            DrawPass1 = Dot(),
            MaterialOverride = _softUnderFog ??= UnderFog(Soft()),
            Amount = 10,
            Lifetime = 3.2f,
            Preprocess = 3.2f,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            VisibilityAabb = new Aabb(new Vector3(-1f, -0.2f, -1f), new Vector3(3f, 2.4f, 3f)),
        };
    }

    /// <summary>A spell's burst in <paramref name="colour"/>: sparks thrown out and a flash, once.</summary>
    public static GpuParticles3D Burst(Color colour, float radius = 0.45f)
    {
        var process = new ParticleProcessMaterial
        {
            EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Sphere,
            EmissionSphereRadius = radius * 0.4f,
            Direction = Vector3.Up,
            Spread = 180f,
            InitialVelocityMin = 0.8f,
            InitialVelocityMax = 2.2f,
            Gravity = new Vector3(0, -1.5f, 0),
            DampingMin = 2f,
            DampingMax = 3f,
            ScaleMin = 0.6f,
            ScaleMax = 1.3f,
            ScaleCurve = Grow(1f, 0.1f),
            ColorRamp = Fade(colour.Lightened(0.3f), fadeIn: false),
        };

        return OneShot(process, Spark(), Glowing(), amount: 28, lifetime: 0.75f, size: 0.16f);
    }

    /// <summary>A slow column of light rising round a stack a spell touched (a blessing, a curse, healing), once.</summary>
    public static GpuParticles3D Aura(Color colour)
    {
        var process = new ParticleProcessMaterial
        {
            EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Ring,
            EmissionRingRadius = 0.42f,
            EmissionRingInnerRadius = 0.32f,
            EmissionRingHeight = 0.05f,
            EmissionRingAxis = Vector3.Up,
            Direction = Vector3.Up,
            Spread = 5f,
            InitialVelocityMin = 0.6f,
            InitialVelocityMax = 1.1f,
            Gravity = Vector3.Zero,
            ScaleMin = 0.6f,
            ScaleMax = 1f,
            ScaleCurve = Grow(1f, 0.2f),
            ColorRamp = Fade(colour, fadeIn: true),
        };

        return OneShot(process, Spark(), Glowing(), amount: 20, lifetime: 0.9f, size: 0.12f);
    }

    /// <summary>Fireflies drifting low over a box of <paramref name="extents"/> round where it is placed (dusk, ADR-489).</summary>
    public static GpuParticles3D Fireflies(Vector3 extents)
    {
        var process = new ParticleProcessMaterial
        {
            EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Box,
            EmissionBoxExtents = extents,
            Direction = Vector3.Up,
            Spread = 180f,
            InitialVelocityMin = 0.05f,
            InitialVelocityMax = 0.2f,
            Gravity = Vector3.Zero,
            TurbulenceEnabled = true,
            TurbulenceNoiseStrength = 0.6f,
            TurbulenceNoiseScale = 2.5f,
            TurbulenceInfluenceMin = 0.05f,
            TurbulenceInfluenceMax = 0.12f,
            ScaleMin = 0.6f,
            ScaleMax = 1f,
            ScaleCurve = Twinkle(),
            ColorRamp = Fade(new Color(0.85f, 1f, 0.45f, 1f), fadeIn: true),
        };

        return new GpuParticles3D
        {
            Name = "Fireflies",
            ProcessMaterial = process,
            DrawPass1 = Spark(),
            MaterialOverride = Glowing(),
            Amount = 60,
            Lifetime = 4f,
            Preprocess = 4f,
            Randomness = 0.8f,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            VisibilityAabb = new Aabb(-extents * 1.5f, extents * 3f),
        };
    }

    /// <summary>The colour of a spell's element (ADR-487): fire orange, water blue, air pale cyan, earth amber; others violet.</summary>
    public static Color ElementColour(Core.Domain.Magic.SpellElement element) => element switch
    {
        Core.Domain.Magic.SpellElement.Fire => new Color(1f, 0.45f, 0.12f),
        Core.Domain.Magic.SpellElement.Water => new Color(0.3f, 0.6f, 1f),
        Core.Domain.Magic.SpellElement.Air => new Color(0.75f, 0.95f, 1f),
        Core.Domain.Magic.SpellElement.Earth => new Color(0.85f, 0.65f, 0.3f),
        _ => new Color(0.75f, 0.5f, 1f),
    };

    /// <summary>Plays a one-shot effect at <paramref name="at"/> (global) under <paramref name="parent"/>; it frees itself when done.</summary>
    public static void Play(Node3D parent, GpuParticles3D effect, Vector3 at)
    {
        parent.AddChild(effect);
        effect.GlobalPosition = at;
        effect.Emitting = true;
    }

    private static GpuParticles3D OneShot(ParticleProcessMaterial process, Mesh mesh, Material material, int amount, float lifetime, float size)
    {
        if (mesh is QuadMesh quad)
        {
            quad = (QuadMesh)quad.Duplicate();
            quad.Size = new Vector2(size, size);
            mesh = quad;
        }

        var effect = new GpuParticles3D
        {
            ProcessMaterial = process,
            DrawPass1 = mesh,
            MaterialOverride = material,
            Amount = amount,
            Lifetime = lifetime,
            OneShot = true,
            Explosiveness = 0.9f,
            Emitting = false,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            VisibilityAabb = new Aabb(new Vector3(-2f, -1f, -2f), new Vector3(4f, 4f, 4f)),
        };
        effect.Finished += effect.QueueFree;
        return effect;
    }

    /// <summary>A copy of <paramref name="material"/> drawn under the fog of war.</summary>
    private static StandardMaterial3D UnderFog(StandardMaterial3D material)
    {
        var copy = (StandardMaterial3D)material.Duplicate();
        copy.RenderPriority = UnderFogPriority;
        return copy;
    }

    /// <summary>A soft round dot: smoke, dust and mist.</summary>
    private static QuadMesh Dot() => _dot ??= new QuadMesh { Size = new Vector2(0.3f, 0.3f) };

    /// <summary>A small bright spark: sparkles, spells and fireflies.</summary>
    private static QuadMesh Spark() => _spark ??= new QuadMesh { Size = new Vector2(0.07f, 0.07f) };

    /// <summary>Drawn over what lies behind it, lit by nothing, faded at its edges: smoke and dust.</summary>
    private static StandardMaterial3D Soft() => _soft ??= new StandardMaterial3D
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles,
        VertexColorUseAsAlbedo = true,
        AlbedoTexture = RoundTexture(0.0f),
        DepthDrawMode = BaseMaterial3D.DepthDrawModeEnum.Disabled,
    };

    /// <summary>Added onto what lies behind it, so it glows (the bloom takes it): sparkles, spells, fireflies.</summary>
    private static StandardMaterial3D Glowing() => _glowing ??= new StandardMaterial3D
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        BlendMode = BaseMaterial3D.BlendModeEnum.Add,
        BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles,
        VertexColorUseAsAlbedo = true,
        AlbedoTexture = RoundTexture(0.25f),
        AlbedoColor = new Color(1.6f, 1.6f, 1.6f), // above 1: the glow's threshold takes it
        DepthDrawMode = BaseMaterial3D.DepthDrawModeEnum.Disabled,
    };

    /// <summary>A white dot fading out to its rim; <paramref name="core"/> of its radius stays whole.</summary>
    private static GradientTexture2D RoundTexture(float core)
    {
        var gradient = new Gradient();
        gradient.SetColor(0, Colors.White);
        gradient.SetOffset(0, core);
        gradient.SetColor(1, new Color(1, 1, 1, 0));
        gradient.SetOffset(1, 1f);
        return new GradientTexture2D
        {
            Gradient = gradient, Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new Vector2(0.5f, 0.5f), FillTo = new Vector2(1f, 0.5f), Width = 64, Height = 64,
        };
    }

    /// <summary>A colour over a particle's life: (fading in and) fading out.</summary>
    private static GradientTexture1D Fade(Color colour, bool fadeIn = false)
    {
        var gradient = new Gradient();
        gradient.SetColor(0, fadeIn ? colour with { A = 0 } : colour);
        gradient.SetOffset(0, 0f);
        gradient.SetColor(1, colour with { A = 0 });
        gradient.SetOffset(1, 1f);
        if (fadeIn)
        {
            gradient.AddPoint(0.2f, colour);
        }

        return new GradientTexture1D { Gradient = gradient };
    }

    /// <summary>A size over a particle's life: from <paramref name="from"/> to <paramref name="to"/> of its own.</summary>
    private static CurveTexture Grow(float from, float to)
    {
        var curve = new Curve { MaxValue = Math.Max(from, to) };
        curve.AddPoint(new Vector2(0, from));
        curve.AddPoint(new Vector2(1, to));
        return new CurveTexture { Curve = curve };
    }

    /// <summary>A size that swells and shrinks, twice: a twinkle.</summary>
    private static CurveTexture Twinkle()
    {
        var curve = new Curve();
        curve.AddPoint(new Vector2(0f, 0f));
        curve.AddPoint(new Vector2(0.25f, 1f));
        curve.AddPoint(new Vector2(0.5f, 0.3f));
        curve.AddPoint(new Vector2(0.75f, 1f));
        curve.AddPoint(new Vector2(1f, 0f));
        return new CurveTexture { Curve = curve };
    }
}
