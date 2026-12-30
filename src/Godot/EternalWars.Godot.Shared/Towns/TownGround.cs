using EternalWars.Core.Domain.Towns;
using EternalWars.Godot.Shared.Map;
using Godot;

namespace EternalWars.Godot.Shared.Towns;

/// <summary>Carry the town’s paths out to the 3D horizon.</summary>
internal static class TownGround
{
    internal static ShaderMaterial Rock()
    {
        var finish = new ShaderMaterial { Shader = GD.Load<Shader>("res://shared/shaders/town_rock.gdshader") };
        finish.SetShaderParameter("cliff", GD.Load<Texture2D>("res://shared/textures/terrain/cliff.png"));
        finish.SetShaderParameter("cliff_ao", GD.Load<Texture2D>("res://shared/textures/terrain/cliff_ao.png"));
        finish.SetShaderParameter("gravel", GD.Load<Texture2D>("res://shared/textures/terrain/rocky_ground.png"));
        return finish;
    }

    private const string LavaGlow = "res://shared/textures/terrain/lava_emissive.png";

    private static (string Soil, string Track, string Terrain) Palette(string town) => town switch
        {
            TownIds.Haven => ("829344", "c0a57b", "highlands"),
            TownIds.Sylvan => ("378458", "ae946e", "forest_floor"),
            TownIds.Academy => ("cedce8", "90a3b6", "snow"),
            TownIds.Necropolis => ("474849", "777675", "cursed_lands"),
            TownIds.Dungeon => ("494451", "867d95", "subterranean"),
            TownIds.Inferno => ("462329", "666065", "lava"),
            TownIds.Stronghold => ("8f6446", "d6aa78", "wasteland"),
            _ => ("485934", "927d56", "swamp"),
        };

    public static IEnumerable<string> Textures(string town)
    {
        var terrain = Palette(town).Terrain;
        foreach (var suffix in new[] { "", "_normal", "_ao", "_roughness" })
            yield return $"res://shared/textures/terrain/{terrain}{suffix}.png";
        if (town == TownIds.Inferno) yield return LavaGlow;
    }

    public static Action<SceneryModels>? Prepare(Node3D root, string town)
    {
        var land = root.GetNodeOrNull<Node3D>(town == TownIds.Haven ? "Town" : "Land");
        if (land?.GetNodeOrNull<GeometryInstance3D>("Ground") is not { } floor)
        {
            return null;
        }

        var lanes = new TownLanes();
        var paint = lanes.Prepare(root, town);
        return models => Attach(root, town, land, floor, lanes, paint, models);
    }

    private static void Attach(Node3D root, string town, Node3D land, GeometryInstance3D floor, TownLanes lanes,
        Task<Action<Node3D, ShaderMaterial, SceneryModels>> paint, SceneryModels models)
    {
        var (soil, track, terrain) = Palette(town);
        using var mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://shared/shaders/town_ground.gdshader") };
        mat.SetShaderParameter("soil", new Color(soil));
        mat.SetShaderParameter("track", new Color(track));
        mat.SetShaderParameter("coast", town is TownIds.Haven or TownIds.Academy);
        mat.SetShaderParameter("river", town == TownIds.Sylvan);
        mat.SetShaderParameter("frozen", town == TownIds.Academy);
        mat.SetShaderParameter("marsh", town == TownIds.SwampBestiary);
        if (town == TownIds.Inferno)
        {
            mat.SetShaderParameter("lava", true);
            mat.SetShaderParameter("lava_light", TownLayoutLoader.Fetch<Texture2D>(LavaGlow));
        }
        mat.SetShaderParameter("cavern", town == TownIds.Dungeon);
        mat.SetShaderParameter("badlands", town == TownIds.Stronghold);
        if (town is TownIds.Academy or TownIds.Necropolis or TownIds.Dungeon or TownIds.Inferno &&
            root.GetNodeOrNull<Marker3D>("Town/plot_fort") is { } fort)
        {
            var axis = fort.Basis.X;
            mat.SetShaderParameter("paving", new Vector2(axis.X, axis.Z).Normalized());
        }

        mat.SetShaderParameter("earth", TownLayoutLoader.Fetch<Texture2D>($"res://shared/textures/terrain/{terrain}.png"));
        mat.SetShaderParameter("earth_normal", TownLayoutLoader.Fetch<Texture2D>($"res://shared/textures/terrain/{terrain}_normal.png"));
        mat.SetShaderParameter("earth_ao", TownLayoutLoader.Fetch<Texture2D>($"res://shared/textures/terrain/{terrain}_ao.png"));
        mat.SetShaderParameter("earth_roughness", TownLayoutLoader.Fetch<Texture2D>($"res://shared/textures/terrain/{terrain}_roughness.png"));
        mat.SetShaderParameter("gravel", GD.Load<Texture2D>("res://shared/textures/terrain/rocky_ground.png"));
        mat.SetShaderParameter("relief", GD.Load<Texture2D>("res://shared/textures/terrain/rocky_ground_normal.png"));
        mat.SetShaderParameter("cliff", GD.Load<Texture2D>("res://shared/textures/terrain/cliff.png"));
        paint.GetAwaiter().GetResult()(root, mat, models);
        TownYards.Dress(root, town, lanes);
        TownLakeside.Dress(root, town, models, lanes);
        TownCascades.Dress(root, town, lanes);
        TownAir.Dress(root, town, lanes);
        floor.Visible = false;

        // The artist can still see the fallback landscape in the editor and without the town sky.
        foreach (var piece in land.GetChildren().OfType<Node3D>())
        {
            if (piece.IsInGroup("TownBackdrop"))
            {
                piece.Visible = false;
            }
        }
    }
}
