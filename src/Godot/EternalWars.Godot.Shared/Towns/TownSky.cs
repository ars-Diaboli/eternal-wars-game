using Godot;

namespace EternalWars.Godot.Shared.Towns;

/// <summary>
/// A town layout's sky and light (ADR-297, ADR-456): an environment and a sun for a layout without its own, and the town type's painting
/// (<c>bg_town_&lt;town&gt;</c>), when there is one, as the sky of a layout with a sky, spread over the part of it the hero shot sees
/// (<c>town_sky.gdshader</c>).
/// </summary>
internal static class TownSky
{
    private const string SkyShader = "res://shared/shaders/town_sky.gdshader";

    /// <summary>A default environment and sun for <paramref name="layout"/> when it has none of its own.</summary>
    public static void AddDefaults(Node3D layout)
    {
        if (layout.FindChildren("*", nameof(WorldEnvironment), recursive: false, owned: false).Count == 0)
        {
            layout.AddChild(DefaultEnvironment());
        }

        if (layout.FindChildren("*", nameof(DirectionalLight3D), recursive: false, owned: false).Count == 0)
        {
            layout.AddChild(new DirectionalLight3D { Name = "Sun", RotationDegrees = new Vector3(-50, -35, 0), ShadowEnabled = true, LightEnergy = 1.3f });
        }

        // Contact shadows default to allowed on every light when the project enables them (ADR-719).
        foreach (var light in layout.FindChildren("*", nameof(Light3D), owned: false).OfType<Light3D>())
        {
            light.ShadowContactShadowsAllow = false;
        }
    }

    /// <summary>
    /// The town type's painting as <paramref name="layout"/>'s sky, when both exist: the middle of the painting where <paramref name="shot"/> (the
    /// hero shot) looks, its horizon on the horizon (the layout's <c>sky_span</c> and <c>sky_horizon</c> metadata: the painting's width in radians,
    /// its horizon from the bottom).
    /// </summary>
    public static void Paint(Node3D layout, string townType, Transform3D shot)
    {
        if (!ResourceLoader.Exists(TownScene3D.SkyPath(townType))
            || layout.FindChildren("*", nameof(WorldEnvironment), recursive: false, owned: false).OfType<WorldEnvironment>().FirstOrDefault() is not { Environment: { } shared } world
            || shared.BackgroundMode != global::Godot.Environment.BGMode.Sky)
        {
            return;
        }

        // Every wrapper made or fetched here is disposed once the scene holds what it wraps: a wrapper left to the garbage collector keeps its
        // resource alive after the layout is gone, the painting in video memory with it (ADR-308).
        using var environment = (global::Godot.Environment)shared.Duplicate(); // the loaded scene's own environment stays as authored
        using var authoredSky = shared.Sky;
        using var authoredMaterial = authoredSky?.SkyMaterial;
        var above = (authoredMaterial as ProceduralSkyMaterial)?.SkyTopColor ?? new Color(0.3f, 0.45f, 0.7f);
        var forward = -shot.Basis.Z;
        using var material = new ShaderMaterial { Shader = GD.Load<Shader>(SkyShader) };
        var azimuth = Mathf.Atan2(forward.X, -forward.Z);
        var span = (float)layout.GetMeta("sky_span", 2.1f);
        var horizon = (float)layout.GetMeta("sky_horizon", 0.35f);
        using (var picture = TownLayoutLoader.Fetch<Texture2D>(TownScene3D.SkyPath(townType)))
        {
            material.SetShaderParameter("picture", picture);
        }

        material.SetShaderParameter("azimuth", azimuth);
        material.SetShaderParameter("span", span);
        material.SetShaderParameter("horizon", horizon);
        material.SetShaderParameter("above", above);
        using var sky = new Sky { SkyMaterial = material };
        environment.Sky = sky;
        TownGround.Dress(layout, townType);
        world.Environment = environment;
        shared.Dispose();
    }

    private static WorldEnvironment DefaultEnvironment() => new()
    {
        Name = "Environment",
        Environment = new global::Godot.Environment
        {
            BackgroundMode = global::Godot.Environment.BGMode.Sky,
            Sky = new Sky { SkyMaterial = new ProceduralSkyMaterial() },
            AmbientLightSource = global::Godot.Environment.AmbientSource.Sky,
            TonemapMode = global::Godot.Environment.ToneMapper.Filmic,
        },
    };
}
