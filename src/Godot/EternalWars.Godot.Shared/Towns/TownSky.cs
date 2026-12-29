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

        // The map's screen-space contact rays (ADR-719) leave stippled shadows on
        // distant town slopes. Use the sun's cascades and ambient occlusion here.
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
    public static bool Paint(Node3D layout, string townType, Transform3D shot)
    {
        if (!ResourceLoader.Exists(TownScene3D.SkyPath(townType))
            || layout.FindChildren("*", nameof(WorldEnvironment), recursive: false, owned: false).OfType<WorldEnvironment>().FirstOrDefault() is not { Environment: { } shared } world
            || shared.BackgroundMode != global::Godot.Environment.BGMode.Sky)
        {
            return false;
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

        // Keep Haven's painted tower beyond the left turn limit. In Inferno face
        // the lit cloud bank to leave the castle outlined against the smoke.
        if (townType == "haven")
        {
            span = 2.42f;
            azimuth -= .36f;
        }
        else if (townType is "academy" or "stronghold")
        {
            span = 3.2f;
            azimuth += .59f;
        }
        else if (townType == "inferno")
        {
            span = 2.85f;
            azimuth += .47f;
        }
        material.SetShaderParameter("azimuth", azimuth);
        material.SetShaderParameter("span", span);
        // Frame the upper landscape above the 3D ridges. Keep the painted settlement
        // below the skyline and leave the canopy intact for enclosed forest towns.
        float lift = townType switch
        {
            "sylvan" or "dungeon" => .035f,
            "swamp-bestiary" => .115f,
            "haven" or "academy" => .067f,
            _ => .12f,
        };
        material.SetShaderParameter("horizon", horizon + lift);
        material.SetShaderParameter("above", above);
        // A break in the overcast beyond the passes. Keep it tied to world azimuth
        // through a turn, with the original panorama reflected in polished surfaces.
        var (bearing, altitude, tint, energy) = townType switch
        {
            "haven" => (-.282f, .154f, "fff6da", .71f),
            "academy" => (-.361f, .124f, "fff0cf", 1.65f),
            "stronghold" => (.344f, .127f, "ffe5bb", .84f),
            "inferno" => (-.272f, .068f, "ff4b11", .91f),
            "necropolis" => (-.312f, .061f, "d79084", .24f),
            "dungeon" => (-.153f, .068f, "9980ef", .20f),
            "sylvan" => (-.218f, .164f, "ffedac", .47f),
            _ => (.309f, .154f, "ffc15d", .87f),
        };
        material.SetShaderParameter("break_angle", new Vector2(bearing, altitude));
        material.SetShaderParameter("radiance_tint", new Color(tint));
        material.SetShaderParameter("strength", energy);
        // Clear blue gaps, a cold alpine sky or reflected ash above the caldera.
        var (zenith, clarity) = townType switch
        {
            "haven" => ("4987d0", .94f),
            "academy" => ("527fae", .76f),
            "stronghold" => ("8da5bf", .89f),
            "inferno" => ("2e2429", .74f),
            _ => ("000000", 0f),
        };
        material.SetShaderParameter("zenith", new Color(zenith));
        material.SetShaderParameter("clarity", clarity);
        material.SetShaderParameter("open_sky", townType is not ("sylvan" or "swamp-bestiary" or "dungeon"));
        using var sky = new Sky { SkyMaterial = material };
        environment.Sky = sky;
        world.Environment = environment;
        shared.Dispose();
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
