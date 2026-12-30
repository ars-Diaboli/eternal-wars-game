using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Settings;
using EternalWars.Godot.Shared.Cameras;
using EternalWars.Godot.Shared.Effects;
using EternalWars.Godot.Shared.Events;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>
/// The adventure map's light and air (ADR-488, ADR-489): the environment the strategy camera draws through and the sun.
/// <list type="bullet">
///   <item>The week's light (<see cref="WeekLight"/>): dawn on day 1, full day on days 2–5, a golden afternoon on day 6, dusk on day 7, eased over
///   a few seconds when a day starts; the underground keeps a steady light.</item>
///   <item>A bloom tuned so the pickups' glow, sparkles and spells bloom softly, nothing else.</item>
///   <item>With the atmosphere on (<see cref="Enabled"/>, a graphics setting): ambient occlusion so objects sit on the ground; a low mist in the
///   valleys (a volume of fog thickest at the bottom, thicker at dawn and dusk); a colour grade by the ground the camera looks at
///   (<see cref="ColourGrade"/>, a lookup table eased towards the new ground); cloud shadows drifting over the ground and water; the wind in the
///   trees, grass and banners; a few birds circling near the camera; fireflies over grass, forest and marsh at dusk.</item>
/// </list>
/// The graphics level (<see cref="Graphics"/>, ADR-530) decides how: the occlusion and the bloom only where it draws them, the mist as a volume of
/// fog or as the environment's height fog (which leaves the low ground mistiest too), the share of the fireflies, and the sun's shadows.
/// Looks only: it reads the state, the view context and the camera, and changes nothing.
/// </summary>
public partial class AtmosphereView : Node3D
{
    /// <summary>How long a change of day's light takes, in seconds.</summary>
    private const float DayChangeSeconds = 3f;

    /// <summary>How often the ground under the camera is looked at again for the grade, in seconds.</summary>
    private const float GradeEvery = 0.4f;

    /// <summary>The size of the grade's lookup table along each axis.</summary>
    private const int LutSize = 17;

    /// <summary>How dark the darkest cloud's shadow is (a share of the light taken).</summary>
    private const float CloudShadow = 0.2f;

    private static readonly StringName CloudShadowParameter = "cloud_shadow";
    private static readonly StringName AerialLightParameter = "aerial_light";

    private readonly global::Godot.Environment _environment = new();
    private readonly List<Flock> _flocks = [];
    private ImageTexture3D? _lut;
    private readonly global::Godot.Collections.Array<Image> _slices = [];
    private readonly byte[] _sliceBytes = new byte[LutSize * LutSize * 3];
    private readonly ShaderMaterial _gradeMaterial = new() { RenderPriority = -128 };
    private MeshInstance3D _gradePass = null!;
    private MapViewContext _context = null!;
    private DirectionalLight3D _sun = null!;
    private StrategyCamera? _strategy;
    private MapMistHistory? _history;
    private MapAntialiasing? _antialiasing;
    private MapAmbientLight? _ambientLight;
    private bool _nativeOcclusion;
    private Func<Vector3> _focus = () => Vector3.Zero;
    private FogVolume _mist = null!;
    private FogMaterial _mistMaterial = null!;
    private GpuParticles3D _fireflies = null!;
    private Node3D _birds = null!;
    private WeekLight _light = WeekLight.Day;
    private WeekLight _from = WeekLight.Day;
    private WeekLight _to = WeekLight.Day;
    private float _change = 1f;
    private ColourGrade _grade = ColourGrade.Neutral;
    private ColourGrade _gradeShown = ColourGrade.Neutral;
    private ColourGrade _gradeTarget = ColourGrade.Neutral;
    private float _gradeTimer;
    private float _fertile;
    private bool _editor;
    private float _elapsed;
    private AirMix _air = Atmospheres.Neutral;
    private AirMix _target = Atmospheres.Neutral;
    private WeekLight _lit = WeekLight.Day;
    private readonly WeatherParticles _weather = new();
    private readonly WeatherPatches _patches = new();
    private readonly ParticleBudget _particles = new();
    private readonly MapIrradiance _irradiance = new();

    private bool _enabled = true;
    private GraphicsLevel _level = GraphicsLevel.High;

    /// <summary>The environment the strategy camera draws through.</summary>
    public global::Godot.Environment Environment => _environment;

    public MapScaling Scaling { get; set; }

    /// <summary>Whether the atmosphere is drawn (the setting, ADR-488): off, the map is drawn plainly in the day's light with the bloom.</summary>
    public bool Enabled
    {
        get => _enabled;
        set
        {
            _enabled = value;
            Apply();
        }
    }

    /// <summary>What the graphics level draws (ADR-530).</summary>
    public GraphicsLevel Graphics
    {
        get => _level;
        set
        {
            _level = value;
            Apply();
        }
    }

    /// <summary>The light now (the week's, eased), for the sounds' dusk and the tests of the look.</summary>
    public WeekLight Light => _lit;

    public AirMix Air => _air;

    /// <summary>
    /// Draws the map of <paramref name="context"/> through <paramref name="camera"/> with <paramref name="sun"/>; <paramref name="focus"/> is the
    /// ground point the camera looks at (asked every frame); <paramref name="enabled"/> is the atmosphere setting, <paramref name="level"/> the
    /// graphics level.
    /// </summary>
    public void Bind(MapViewContext context, DirectionalLight3D sun, Camera3D camera, Func<Vector3> focus, bool enabled, GraphicsLevel level, bool editor = false)
    {
        _editor = editor;
        _shown?._history?.Enable(false);
        _shown?._antialiasing?.Release();
        _shown?._irradiance.Release();
        MapSpecular.Apply(false);
        _shown = this;
        _context = context;
        _sun = sun;
        if (!editor && camera is StrategyCamera strategy)
        {
            _strategy = strategy;
            if (RenderingServer.GetCurrentRenderingMethod() == "forward_plus")
            {
                var history = _history = new MapMistHistory(_environment, strategy);
                var viewport = strategy.GetViewport();
                var aa = _antialiasing = new MapAntialiasing(strategy, viewport, context);
                this.WhileInTree(() =>
                {
                    strategy.Moved += aa.CameraMoved;
                    strategy.Moved += history.CameraMoved;
                    viewport.SizeChanged += history.Invalidate;
                    viewport.SizeChanged += aa.Resize;
                }, () =>
                {
                    strategy.Moved -= aa.CameraMoved;
                    strategy.Moved -= history.CameraMoved;
                    viewport.SizeChanged -= history.Invalidate;
                    viewport.SizeChanged -= aa.Resize;
                });
            }
            this.WhileInTree(() => strategy.Zoomed += ApplySun, () => strategy.Zoomed -= ApplySun);
            context.SceneryVisibility.Bind(this, strategy, context);
        }

        _focus = focus;
        _enabled = enabled;
        _level = level;
        Name = "Atmosphere";
        ProcessPriority = 1; // after the camera has moved this frame, wherever the view stands in the tree: the grade reads where it looks
        Build();
        camera.Environment = _environment;
        _light = _to = _from = LightNow();
        _air = _target = SampleAir(_focus());
        _irradiance.Bind(this, context);
        ShowLight(_light);
        _gradeTarget = _gradeShown = _grade = GradeNow();
        UpdateLut(_grade);
        this.WhileInTree(() => context.ViewerChanged += ViewerChanged, () => context.ViewerChanged -= ViewerChanged);
        this.SubscribeWhileInTree<DayStarted>(context.Events, _ => ChangeLight());
        this.WhileInTree(() => context.LevelChanged += LevelChanged, () => context.LevelChanged -= LevelChanged);
        Apply();
    }

    /// <summary>
    /// The encounter surface colours the ambient fill on shaded faces. Keep the preset's spell bloom
    /// independent of the atmosphere switch (ADR-488, ADR-530).
    /// </summary>
    internal static void BattleEnvironment(global::Godot.Environment environment, bool atmosphere, GraphicsLevel level, TerrainType terrain)
    {
        environment.BackgroundMode = global::Godot.Environment.BGMode.ClearColor;
        Ambient(environment, atmosphere ? BattleFill(terrain) : new Rgb(0.62f, 0.68f, 0.78f), 1f);
        Bloom(environment);
        environment.GlowEnabled = level.Bloom;
        Occlusion(environment, atmosphere && level.Occlusion);
    }

    private static Rgb BattleFill(TerrainType terrain) => SceneryFamilies.Of(terrain) switch
    {
        SceneryFamilies.Green when terrain == TerrainType.ForestFloor => new(0.59f, 0.72f, 0.68f),
        SceneryFamilies.Green => new(0.69f, 0.73f, 0.74f),
        SceneryFamilies.Cold => new(0.64f, 0.74f, 0.89f),
        SceneryFamilies.Dry => new(0.76f, 0.69f, 0.62f),
        SceneryFamilies.Wet => new(0.57f, 0.72f, 0.77f),
        SceneryFamilies.Dead => new(0.65f, 0.61f, 0.74f),
        SceneryFamilies.Fire => new(0.78f, 0.60f, 0.57f),
        SceneryFamilies.Deep => new(0.55f, 0.63f, 0.83f),
        _ => new(0.65f, 0.67f, 0.74f),
    };

    /// <summary>The view whose game is shown: one freed after a new game began must not reset that game's sky.</summary>
    private static AtmosphereView? _shown;

    public override void _ExitTree()
    {
        _ambientLight?.Detach(_strategy!);
        _ambientLight = null;
        foreach (var slice in _slices)
        {
            slice.Dispose();
        }

        _slices.Clear();
        if (_shown != this)
        {
            return;
        }

        _history?.Enable(false);
        _antialiasing?.Release();
        _irradiance.Release();
        MapSpecular.Apply(false);
        _shown = null;
        RenderingServer.GlobalShaderParameterSet("map_grading", false);
        RenderingServer.GlobalShaderParameterSet("map_lut", default);
        RenderingServer.GlobalShaderParameterSet(CloudShadowParameter, 0f);
        RenderingServer.GlobalShaderParameterSet(Foliage.Wind, 0.6f);
    }

    /// <summary>Hidden with the map (a town scene or a battle in its place, ADR-530): nothing of it moves until the map shows again.</summary>
    public override void _Notification(int what)
    {
        if (what == NotificationVisibilityChanged)
        {
            _ambientLight?.Invalidate();
            SetProcess(IsVisibleInTree());
            RefreshScreenEffects();
        }
    }

    public override void _Process(double delta)
    {
        if (_context is null)
        {
            return;
        }

        _history?.Advance();
        var dt = (float)delta;
        if (_change < 1f)
        {
            _change = Math.Min(1f, _change + (dt / DayChangeSeconds));
            _light = _from.Towards(_to, StepEasing.Smooth(_change));
        }

        var focus = _focus();
        var budget = _antialiasing?.Advance(_particles, delta) ?? ParticleTier.Full;
        _gradeTimer -= dt;
        if (_gradeTimer <= 0f)
        {
            _gradeTimer = GradeEvery;
            _target = SampleAir(focus);
            _patches.Place(_context, focus, _enabled ? _level.Fireflies : 0f, _lit.Dusk, budget);
            var mix = Mix(focus);
            _gradeTarget = _enabled ? ColourGrade.For(mix) : ColourGrade.Neutral;
            _fertile = mix[TerrainType.Grass] + mix[TerrainType.ForestFloor] + mix[TerrainType.Swamp] + mix[TerrainType.Dirt];
        }

        _elapsed += dt;
        _air = _enabled ? _air.Towards(_target, 1f - MathF.Exp(-dt * 1.15f)) : Atmospheres.Neutral;
        ShowLight(_light);
        _grade = _grade.Towards(_gradeTarget, Math.Min(1f, dt * 1.5f));
        if (!_grade.Near(_gradeShown))
        {
            UpdateLut(_grade);
        }

        var ground = new Vector3(focus.X, MapSpace.GroundY(_context.State.Map, _context.Level, focus.X, focus.Z), focus.Z);
        _weather.ShowAt(ground, _air, _enabled ? _level.Fireflies : 0f, _context, budget);
        _fireflies.Position = ground + new Vector3(0, 0.7f, 0);
        var fireflies = _enabled && _context.Level == 0 ? Math.Clamp((_lit.Dusk - 0.5f) * 2f * _fertile * 1.4f, 0f, 1f) * _level.Fireflies * _air.Particles : 0f; // evening only
        WeatherParticles.Fireflies(_fireflies, fireflies, budget);
        var levelY = -_context.Level * MapSpace.LevelSpacing;
        var mistY = levelY + 0.3f + (_air.Mist * _air.Strength * 0.92f);
        _mist.Position = _mist.Position with { Y = mistY };
        _environment.FogHeight = mistY + (_mist.Size.Y / 2f);
        _mistMaterial.Density = _context.Level == 0 ? 0.018f + (0.13f * _lit.Mist) : 0.035f + (0.24f * _lit.Mist);
        _environment.FogHeightDensity = _mistMaterial.Density; // the height fog as thick, where the level draws the mist as that
        if (_birds.Visible)
        {
            foreach (var flock in _flocks)
            {
                flock.Fly(dt, ground);
            }
        }
    }

    private void Build()
    {
        _environment.BackgroundMode = global::Godot.Environment.BGMode.ClearColor;
        Bloom(_environment);
        // Grade the opaque map before transparent effects and fog of war. An Environment
        // adjustment would also tint the stars and clouds covering unexplored tiles.
        _gradeMaterial.Shader = GD.Load<Shader>("res://shared/shaders/map_grade.gdshader");
        _gradePass = new MeshInstance3D
        {
            Name = "MapGrade",
            Mesh = new QuadMesh { Size = new Vector2(2, 2) },
            MaterialOverride = _gradeMaterial,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            ExtraCullMargin = 16384f,
        };
        AddChild(_gradePass);
        _environment.VolumetricFogDensity = 0f; // only the mist's volume
        _environment.VolumetricFogAlbedo = new Color(0.92f, 0.94f, 0.98f);
        _environment.VolumetricFogLength = 56f;
        _environment.VolumetricFogDetailSpread = 2f;
        _environment.VolumetricFogTemporalReprojectionEnabled = true;
        _environment.VolumetricFogAmbientInject = 0.6f;

        // The mist as height fog, where the graphics level has no volume of fog (ADR-530): no fog over distance, only under the mist's top, the
        // thicker the lower the ground.
        _environment.FogMode = global::Godot.Environment.FogModeEnum.Exponential;
        _environment.FogDensity = 0f;
        _environment.FogLightColor = new Color(0.9f, 0.92f, 0.96f);
        _environment.FogSunScatter = 0f;
        _environment.FogAerialPerspective = 0f;
        _environment.FogSkyAffect = 0f;

        var map = _context.State.Map;
        _mistMaterial = new FogMaterial { Density = 0.05f, Albedo = new Color(0.9f, 0.92f, 0.96f), HeightFalloff = 2.2f, EdgeFade = 0.2f };
        _mist = new FogVolume
        {
            Name = "Mist", Shape = RenderingServer.FogVolumeShape.Box, Material = _mistMaterial,
            Size = new Vector3(map.Width + 4, 1.6f, map.Height + 4) * MapSpace.TileSize,
        };
        AddChild(_mist);
        PlaceMist();

        _fireflies = Vfx.Fireflies(new Vector3(7f, 0.5f, 6f));
        _fireflies.Emitting = false;
        WeatherParticles.Prepare(_fireflies);
        AddChild(_fireflies);
        AddChild(_weather);
        AddChild(_patches);
        _patches.Bind(_context);
        _weather.Build();

        _birds = new Node3D { Name = "Birds" };
        AddChild(_birds);
        var mesh = BirdMesh();
        var random = new Random(_context.State.Map.Width * 31 + _context.State.Map.Height); // looks only: not the game's randomness
        for (var i = 0; i < 3; i++)
        {
            _flocks.Add(new Flock(_birds, mesh, 3 + i, random));
        }
    }

    /// <summary>The atmosphere's parts on or off, the globals the shaders read set.</summary>
    private void Apply()
    {
        if (_context is null)
        {
            return;
        }

        var surface = _context.Level == 0;
        _irradiance.Enable(_enabled && _level == GraphicsLevel.High && !LaunchArguments.NoMapBounce);
        ApplyOcclusion();
        _environment.GlowEnabled = _level.Bloom;
        var volume = _enabled && _level.VolumetricMist;
        _environment.VolumetricFogEnabled = volume;
        _mist.Visible = volume;
        RefreshScreenEffects();
        _gradePass.Visible = _enabled;
        RenderingServer.GlobalShaderParameterSet("map_grading", _enabled);
        _context.LowGround = _level == GraphicsLevel.Low;
        _environment.FogEnabled = _enabled && !volume;
        _context.AtmosphereEnabled = _enabled;
        if (!_editor)
        {
            ApplySun();
        }
        _birds.Visible = _enabled && surface;
        RenderingServer.GlobalShaderParameterSet(CloudShadowParameter, _enabled && surface ? CloudShadow : 0f);
        RenderingServer.GlobalShaderParameterSet(Foliage.Wind, _enabled ? 1f : 0f);
        _gradeTimer = 0f;
    }

    private float? _battleDepth;
    private float _mapShadowBlur = 1f;

    public void SetBattleDepth(float? depth)
    {
        _battleDepth = depth;
        UpdateShadowBlur();
        ApplySun();
    }

    // Angular soft shadows leave diagonal pinholes at our sample count. Vary the
    // fixed filter width with the sky and keep the default width in battle.
    private void UpdateShadowBlur() => _sun.ShadowBlur = _battleDepth.HasValue ? 1f : _mapShadowBlur;

    private void ApplySun() => GraphicsLevels.ApplyToSun(_sun, _level, _strategy?.FocusDistance, _battleDepth,
        fitOverview: _strategy is { Cinematic: false } && !LaunchArguments.GeometryReferenceCamera);

    private void ApplyOcclusion()
    {
        var on = _enabled && _level.Occlusion;
        if (on && !_nativeOcclusion && _strategy is { } camera && _history is not null)
        {
            _ambientLight ??= MapAmbientLight.Attach(camera, () =>
            {
                if (!IsInstanceValid(this) || !IsInsideTree()) return;
                _nativeOcclusion = true;
                ApplyOcclusion();
            });
        }
        else if (_ambientLight is not null)
        {
            _ambientLight.Detach(_strategy!);
            _ambientLight = null;
        }
        Occlusion(_environment, on && _ambientLight is null);
    }

    // The battle borrows the map sun. Keep screen-space contacts on the adventure map (ADR-719).
    private void RefreshScreenEffects()
    {
        if (_shown != this || _strategy is null) return;
        var active = _enabled && IsVisibleInTree();
        _sun.ShadowContactShadowsAllow = active && _history is not null && _level.Occlusion && !LaunchArguments.NoContactShadows;
        _sun.ShadowContactShadowsBlur = 0.35f;
        MapSpecular.Apply(active && _history is not null && _level != GraphicsLevel.Low && !LaunchArguments.LegacySpecular);
        _antialiasing?.Configure(IsVisibleInTree(), _enabled, _level, Scaling);
        _context.SceneryVisibility.SetTemporalTrees(Scaling == MapScaling.Fsr2);
        _history?.Enable(active && _level.VolumetricMist);
    }

    private void ViewerChanged()
    {
        _antialiasing?.Invalidate();
        _ambientLight?.Invalidate();
        _history?.Invalidate();
        _air = _target = SampleAir(_focus());
        _gradeTarget = _gradeShown = _grade = GradeNow();
        _gradeTimer = 0f;
        UpdateLut(_grade);
        _weather.Clear();
        _particles.Reset();
        WeatherParticles.Clear(_fireflies);
        _patches.Clear();
    }

    private void LevelChanged()
    {
        _light = _from = _to = LightNow();
        _change = 1f;
        ViewerChanged();
        ShowLight(_light);
        PlaceMist();
        Apply();
    }

    private void ChangeLight()
    {
        _ambientLight?.Invalidate();
        _from = _light;
        _to = LightNow();
        _change = 0f;
    }

    private WeekLight LightNow() =>
        _context.Level > 0 ? WeekLight.Underground : LaunchArguments.LightDay is { } day ? WeekLight.OfDay(day) : WeekLight.Of(_context.State.Date);

    private AirMix SampleAir(Vector3 focus) => _enabled
        ? Atmospheres.Around(_context.State.Map, _context.Level, focus.X / MapSpace.TileSize, focus.Z / MapSpace.TileSize, _context.IsExplored)
        : Atmospheres.Neutral;

    private ColourGrade GradeNow() => _enabled ? ColourGrade.For(Mix(_focus())) : ColourGrade.Neutral;

    private TerrainMix Mix(Vector3 focus) =>
        TerrainMix.Around(_context.State.Map, _context.Level, focus.X / MapSpace.TileSize, focus.Z / MapSpace.TileSize, known: _context.IsExplored);

    private void PlaceMist()
    {
        var map = _context.State.Map;
        _mist.Position = new Vector3((map.Width - 1) / 2f, (-_context.Level * MapSpace.LevelSpacing) + 0.3f, (map.Height - 1) / 2f) * MapSpace.TileSize;
        _environment.FogHeight = _mist.Position.Y + (_mist.Size.Y / 2f); // the height fog's top is the volume's
    }

    /// <summary>The sun and the sky's light of <paramref name="light"/>.</summary>
    private void ShowLight(WeekLight light)
    {
        var breeze = (MathF.Sin(_elapsed * 0.41f) + MathF.Sin(_elapsed * 0.17f)) * 0.5f;
        var air = _enabled ? _air : Atmospheres.Neutral;
        light = _lit = air.Illuminate(light, breeze);
        var lighting = MapLighting.For(light, air, _enabled && _context.Level == 0);
        _irradiance.Illuminate(lighting, light.SunElevation);
        var haze = lighting.Haze;
        RenderingServer.GlobalShaderParameterSet(AerialLightParameter, new Vector4(haze.R, haze.G, haze.B, lighting.HazeStrength));
        var tint = new Color(air.Tint.R, air.Tint.G, air.Tint.B);
        var mist = new Color(0.9f, 0.92f, 0.96f).Lerp(tint, air.Strength * 0.68f);
        if (lighting.HazeStrength > 0f)
        {
            mist = mist.Lerp(new Color(haze.R, haze.G, haze.B), 0.42f);
        }
        _mistMaterial.Albedo = mist;
        _environment.FogLightColor = mist;
        var gust = 1f + (0.35f * air.Variation * breeze);
        RenderingServer.GlobalShaderParameterSet(Foliage.Wind, _enabled ? air.Wind * gust : 0f);
        RenderingServer.GlobalShaderParameterSet(CloudShadowParameter, _enabled && _context.Level == 0 ? air.Clouds * gust : 0f);
        var rotation = new Vector3(-light.SunElevation, light.SunAzimuth, 0);
        _sun.RotationDegrees = rotation;
        var sunSettled = _change >= 1f || (_from.SunAzimuth == _to.SunAzimuth && _from.SunElevation == _to.SunElevation);
        if (_strategy is not null) _context.SceneryVisibility.SetSun(_sun, rotation, _level.ShadowSplits == 4, sunSettled);
        _sun.LightColor = new Color(lighting.Sun.R, lighting.Sun.G, lighting.Sun.B);
        _sun.LightEnergy = lighting.SunEnergy;
        _mapShadowBlur = !_editor && _level.SoftShadows ? 1f + 0.15f * lighting.SunDiameter : 1f;
        UpdateShadowBlur();
        Ambient(_environment, lighting.Sky, lighting.SkyEnergy);
    }

    /// <summary>The colour grade's lookup table: each colour as the grade makes it (<see cref="ColourGrade.Apply"/>).</summary>
    private void UpdateLut(ColourGrade grade)
    {
        _gradeShown = grade;
        var images = _slices;
        var data = _sliceBytes;
        for (var b = 0; b < LutSize; b++)
        {
            for (var g = 0; g < LutSize; g++)
            {
                for (var r = 0; r < LutSize; r++)
                {
                    var graded = grade.Apply(new Rgb(r / (LutSize - 1f), g / (LutSize - 1f), b / (LutSize - 1f)));
                    var i = ((g * LutSize) + r) * 3;
                    data[i] = (byte)Math.Round(graded.R * 255f);
                    data[i + 1] = (byte)Math.Round(graded.G * 255f);
                    data[i + 2] = (byte)Math.Round(graded.B * 255f);
                }
            }

            if (images.Count == b)
            {
                images.Add(Image.CreateFromData(LutSize, LutSize, false, Image.Format.Rgb8, data));
            }
            else
            {
                images[b].SetData(LutSize, LutSize, false, Image.Format.Rgb8, data);
            }
        }

        if (_lut is null)
        {
            _lut = new ImageTexture3D();
            _lut.Create(Image.Format.Rgb8, LutSize, LutSize, LutSize, false, images);
            RenderingServer.GlobalShaderParameterSet("map_lut", _lut);
        }
        else
        {
            _lut.Update(images);
        }
    }

    /// <summary>The sky's light as the map had it without an environment (the clear colour's grey), tinted by the day's.</summary>
    private static void Ambient(global::Godot.Environment environment, Rgb ambient, float energy)
    {
        environment.AmbientLightSource = global::Godot.Environment.AmbientSource.Color;
        environment.AmbientLightColor = new Color(ambient.R, ambient.G, ambient.B) * 0.48f;
        environment.AmbientLightEnergy = energy;
    }

    /// <summary>The bloom: only what is brighter than white glows (the pickups' glow added onto the ground, sparkles, spells).</summary>
    private static void Bloom(global::Godot.Environment environment)
    {
        environment.GlowEnabled = true;
        environment.GlowIntensity = 0.55f;
        environment.GlowStrength = 1f;
        environment.GlowBloom = 0f;
        environment.GlowHdrThreshold = 1f;
        environment.GlowHdrScale = 2f;
        environment.GlowBlendMode = global::Godot.Environment.GlowBlendModeEnum.Additive;
        environment.SetGlowLevel(0, 0f);
        environment.SetGlowLevel(1, 1f);
        environment.SetGlowLevel(2, 0.8f);
        environment.SetGlowLevel(3, 0.4f);
        environment.SetGlowLevel(4, 0f);
    }

    /// <summary>Screen-space ambient occlusion at the map's scale (a tile a metre), or none.</summary>
    private static void Occlusion(global::Godot.Environment environment, bool on)
    {
        environment.SsaoEnabled = on;
        environment.SsaoRadius = 0.8f;
        environment.SsaoIntensity = 1.8f;
        environment.SsaoPower = 1.5f;
        environment.SsaoDetail = 0.5f;
        environment.SsaoHorizon = 0.06f;
        environment.SsaoSharpness = 0.98f;
        environment.SsaoLightAffect = 0.15f;
    }

    /// <summary>A bird: a shallow V of two wings along X, their tips beating in the shader (<c>shaders/bird.gdshader</c>).</summary>
    private static Mesh BirdMesh()
    {
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        Vector3[] spine = [new(-0.13f, 0, 0), new(0, 0, 0), new(0.13f, 0, 0)];
        float[] chord = [0.015f, 0.045f, 0.015f];
        for (var s = 0; s < 2; s++)
        {
            var (a, b) = (spine[s], spine[s + 1]);
            var (ca, cb) = (chord[s], chord[s + 1]);
            var (ua, ub) = (s / 2f, (s + 1) / 2f);
            void Vertex(Vector3 at, float u)
            {
                tool.SetUV(new Vector2(u, 0));
                tool.SetNormal(Vector3.Up);
                tool.AddVertex(at);
            }

            Vertex(a + new Vector3(0, 0, -ca), ua);
            Vertex(b + new Vector3(0, 0, -cb), ub);
            Vertex(b + new Vector3(0, 0, cb), ub);
            Vertex(a + new Vector3(0, 0, -ca), ua);
            Vertex(b + new Vector3(0, 0, cb), ub);
            Vertex(a + new Vector3(0, 0, ca), ua);
        }

        var mesh = tool.Commit();
        mesh.SurfaceSetMaterial(0, new ShaderMaterial { Shader = GD.Load<Shader>("res://shared/shaders/bird.gdshader") });
        return mesh;
    }

    /// <summary>A few birds circling a point near the camera; when the camera has gone far, they come round another.</summary>
    private sealed class Flock
    {
        private readonly List<MeshInstance3D> _birds = [];
        private readonly Random _random;
        private Vector3 _centre;
        private float _angle;
        private readonly float _radius;
        private readonly float _height;
        private readonly float _speed;

        public Flock(Node3D parent, Mesh mesh, int count, Random random)
        {
            _random = random;
            _radius = 2.2f + (random.NextSingle() * 2f);
            _height = 4.5f + (random.NextSingle() * 2f);
            _speed = (0.25f + (random.NextSingle() * 0.15f)) * (random.Next(2) == 0 ? 1f : -1f);
            _angle = random.NextSingle() * MathF.Tau;
            _centre = new Vector3(float.NaN, 0, 0);
            for (var i = 0; i < count; i++)
            {
                var bird = new MeshInstance3D { Mesh = mesh, Name = "Bird", CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
                parent.AddChild(bird);
                _birds.Add(bird);
            }
        }

        public void Fly(float dt, Vector3 focus)
        {
            if (float.IsNaN(_centre.X) || new Vector2(_centre.X - focus.X, _centre.Z - focus.Z).Length() > 13f)
            {
                _centre = focus + new Vector3((_random.NextSingle() - 0.5f) * 14f, 0, (_random.NextSingle() - 0.5f) * 10f);
            }

            _centre.Y = Mathf.Lerp(_centre.Y, focus.Y, Math.Min(1f, dt));
            _angle += _speed * dt;
            for (var i = 0; i < _birds.Count; i++)
            {
                var a = _angle - (i * 0.32f * Math.Sign(_speed));
                var r = _radius + (i % 2 * 0.35f);
                var at = _centre + new Vector3(MathF.Cos(a) * r, _height + (MathF.Sin((a * 2f) + i) * 0.25f), MathF.Sin(a) * r);
                var ahead = new Vector3(-MathF.Sin(a), 0, MathF.Cos(a)) * Math.Sign(_speed);
                var bird = _birds[i];
                bird.Position = at;
                bird.Basis = Basis.LookingAt(ahead, Vector3.Up) * new Basis(Vector3.Forward, -0.25f * Math.Sign(_speed)); // banked into the turn
            }
        }
    }
}
