using EternalWars.Core.Domain.Towns;
using Godot;

namespace EternalWars.Godot.Shared.Towns;

/// <summary>Town sky, reflected light and the sun for layouts without one (ADR-297, ADR-456).</summary>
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

        // The map's screen-space contact rays (ADR-719) leave stippled shadows on
        // distant town slopes. Use the sun's cascades and ambient occlusion here.
        foreach (var light in layout.FindChildren("*", nameof(Light3D), owned: false).OfType<Light3D>())
        {
            light.ShadowContactShadowsAllow = false;
        }
    }

    /// <summary>Light the sky of a 3D layout. Leave a custom background or an unrecognised layout alone.</summary>
    public static bool Paint(Node3D layout, string townType, Transform3D shot)
    {
        if (!ResourceLoader.Exists(TownScene3D.SkyPath(townType))
            || layout.FindChildren("*", nameof(WorldEnvironment), recursive: false, owned: false).OfType<WorldEnvironment>().FirstOrDefault() is not { Environment: { } shared } world
            || shared.BackgroundMode != global::Godot.Environment.BGMode.Sky)
        {
            return false;
        }

        // Sky colours in sRGB. Bearing and altitude in radians from the original shot.
        // Match the backlight to the brightest break in the cloud. The shadow-casting
        // key still lights the visible side of the buildings from behind the camera.
        var (zenith, haze, shadow, sun, bearing, altitude, power, rim) = townType switch
        {
            TownIds.Haven => ("165ab3", "dde4e3", "456198", "fff0cd", -.294f, .103f, 1.14f, .38f),
            TownIds.Sylvan => ("35698e", "96cddd", "355773", "ffe3a2", -.188f, .131f, .83f, .76f),
            TownIds.Academy => ("1d518d", "c8dcf3", "5a759b", "fff2d6", -.325f, .111f, 1.14f, .38f),
            TownIds.Necropolis => ("141627", "865e5d", "252438", "d5a19a", -.302f, .091f, .18f, .29f),
            TownIds.Inferno => ("15121d", "c82716", "2e2430", "ff361c", -.269f, .101f, .35f, .54f),
            TownIds.Dungeon => ("0b1021", "482f68", "211c3e", "a583ee", .202f, .108f, .15f, .32f),
            TownIds.Stronghold => ("2e507b", "f1b878", "805c50", "ffdd94", .256f, .101f, 1.06f, .36f),
            _ => ("233d42", "858759", "414843", "ffc15e", .253f, .125f, .50f, .44f),
        };

        // Keep per-layout ownership of both the sky and its data texture (ADR-308).
        using var environment = (global::Godot.Environment)shared.Duplicate();
        using var shader = GD.Load<Shader>(SkyShader);
        using var material = new ShaderMaterial { Shader = shader };
        using var clouds = TownLayoutLoader.Fetch<Texture2D>(TownScene3D.SkyPath(townType));
        var forward = -shot.Basis.Z;
        float azimuth = Mathf.Atan2(forward.X, -forward.Z);
        material.SetShaderParameter("weather", clouds);
        material.SetShaderParameter("azimuth", azimuth);
        material.SetShaderParameter("zenith", new Color(zenith));
        material.SetShaderParameter("haze", new Color(haze));
        material.SetShaderParameter("shade", new Color(shadow));
        material.SetShaderParameter("radiance_tint", new Color(sun));
        material.SetShaderParameter("break_angle", new Vector2(bearing, altitude));
        material.SetShaderParameter("strength", power);
        material.SetShaderParameter("volcanic", townType == TownIds.Inferno);
        material.SetShaderParameter("clear_sun", townType is TownIds.Haven or TownIds.Stronghold or TownIds.Academy);
        using var sky = new Sky { SkyMaterial = material };
        environment.Sky = sky;
        world.Environment = environment;
        shared.Dispose();

        if (townType == TownIds.Sylvan)
        {
            // Warm bounced light under the three openings in the canopy.
            Clearing(new(-19, 53, -174));
            Clearing(new(38, 40, -61));
            Clearing(new(-47, 30, -35));
        }

        void Clearing(Vector3 point)
        {
            var pool = TownFinishes.Spill(point, new Color("fff1b6"), 61);
            pool.LightEnergy = 66;
            pool.OmniAttenuation = 1.16f;
            layout.AddChild(pool);
        }

        if (layout.GetNodeOrNull<DirectionalLight3D>("SkyRim") is { } light)
        {
            var angle = azimuth + bearing;
            var direction = new Vector3(Mathf.Sin(angle), Mathf.Tan(altitude), -Mathf.Cos(angle));
            light.Basis = Basis.LookingAt(-direction.Normalized());
            light.LightColor = new Color(sun);
            light.LightEnergy = rim;
        }
        return true;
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
