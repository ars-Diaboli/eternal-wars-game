using Godot;

namespace EternalWars.Godot.Shared.Effects;

/// <summary>
/// The game's particle effects (ADR-487), made in code from a soft round dot and a spark, no art files: dust under a walking hero, a spell's
/// burst in its element's colour, a column of light round a stack a spell touched, fireflies at dusk. Each is a <see cref="GpuParticles3D"/>
/// placed by its caller; a one-shot effect frees itself when it has played. Their materials and meshes are made once and shared, an effect's
/// process material once for each colour (and size) it is asked in (ADR-529), so a hero's walk or a battle's spells make none after the first.
/// The adventure map's lasting effects, a pickup's sparkles and a town's smoke, are batch instances of the map's own (<c>LastingEffects</c>).
/// </summary>
public static class Vfx
{
    private static readonly Dictionary<Color, ParticleProcessMaterial> Dusts = [];
    private static readonly Dictionary<(Color, float), ParticleProcessMaterial> Bursts = [];
    private static readonly Dictionary<Color, ParticleProcessMaterial> Auras = [];
    private static readonly Dictionary<Vector3, ParticleProcessMaterial> Swarms = [];
    private static readonly Dictionary<(Mesh, float), Mesh> Sized = [];
    private static StandardMaterial3D? _soft;
    private static StandardMaterial3D? _glowing;
    private static QuadMesh? _dot;
    private static QuadMesh? _spark;

    /// <summary>A puff of dust where a hero's step lands, in the ground's colour.</summary>
    public static GpuParticles3D Dust(Color ground) =>
        OneShot(Made(Dusts, ground, () => DustProcess(ground)), Dot(), Soft(), amount: 7, lifetime: 0.7f, size: 0.22f);

    private static ParticleProcessMaterial DustProcess(Color ground) => new()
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

    /// <summary>A spell's burst in <paramref name="colour"/>: sparks thrown out and a flash, once.</summary>
    public static GpuParticles3D Burst(Color colour, float radius = 0.45f) =>
        OneShot(Made(Bursts, (colour, radius), () => BurstProcess(colour, radius)), Spark(), Glowing(), amount: 28, lifetime: 0.75f, size: 0.16f);

    private static ParticleProcessMaterial BurstProcess(Color colour, float radius) => new()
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

    /// <summary>A slow column of light rising round a stack a spell touched (a blessing, a curse, healing), once.</summary>
    public static GpuParticles3D Aura(Color colour) =>
        OneShot(Made(Auras, colour, () => AuraProcess(colour)), Spark(), Glowing(), amount: 20, lifetime: 0.9f, size: 0.12f);

    private static ParticleProcessMaterial AuraProcess(Color colour) => new()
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

    /// <summary>Fireflies drifting low over a box of <paramref name="extents"/> round where it is placed (dusk, ADR-489).</summary>
    public static GpuParticles3D Fireflies(Vector3 extents) => new()
    {
        Name = "Fireflies",
        ProcessMaterial = Made(Swarms, extents, () => FirefliesProcess(extents)),
        DrawPass1 = Spark(),
        MaterialOverride = Glowing(),
        Amount = 60,
        Lifetime = 4f,
        Preprocess = 0.4f,
        Randomness = 0.8f,
        CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        VisibilityAabb = new Aabb(-extents * 1.5f, extents * 3f),
    };

    private static ParticleProcessMaterial FirefliesProcess(Vector3 extents) => new()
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
            mesh = Made(Sized, (quad, size), () => new QuadMesh { Size = new Vector2(size, size) });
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

    /// <summary>What <paramref name="cache"/> holds for <paramref name="key"/>, made the first time it is asked.</summary>
    private static TValue Made<TKey, TValue>(Dictionary<TKey, TValue> cache, TKey key, Func<TValue> make)
        where TKey : notnull
    {
        if (!cache.TryGetValue(key, out var value))
        {
            cache[key] = value = make();
        }

        return value;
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
    internal static GradientTexture2D RoundTexture(float core)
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
