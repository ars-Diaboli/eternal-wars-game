using EternalWars.Core.Domain.Towns;
using EternalWars.Godot.Shared.Map;
using Godot;

namespace EternalWars.Godot.Shared.Towns;

/// <summary>Carry the town's paths into the painted distance. Keep the old horizon when no painting loads.</summary>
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

    public static void Dress(Node3D root, string town, SceneryModels models)
    {
        var land = root.GetNodeOrNull<Node3D>(town == TownIds.Haven ? "Town" : "Land");
        if (land?.GetNodeOrNull<GeometryInstance3D>("Ground") is not { } floor)
        {
            return;
        }

        var (soil, track, terrain) = town switch
        {
            TownIds.Haven => ("829344", "c0a57b", "highlands"),
            TownIds.Sylvan => ("4d663c", "a48965", "forest_floor"),
            TownIds.Academy => ("cedce8", "939399", "snow"),
            TownIds.Necropolis => ("514f4b", "857970", "cursed_lands"),
            TownIds.Dungeon => ("494451", "867d95", "subterranean"),
            TownIds.Inferno => ("4a3531", "856152", "coal_mine"),
            TownIds.Stronghold => ("ad6d43", "d9a770", "wasteland"),
            _ => ("485934", "927d56", "swamp"),
        };
        using var mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://shared/shaders/town_ground.gdshader") };
        mat.SetShaderParameter("soil", new Color(soil));
        mat.SetShaderParameter("track", new Color(track));
        mat.SetShaderParameter("coast", town is TownIds.Haven or TownIds.Academy);
        mat.SetShaderParameter("river", town == TownIds.Sylvan);
        mat.SetShaderParameter("frozen", town == TownIds.Academy);
        mat.SetShaderParameter("marsh", town == TownIds.SwampBestiary);
        mat.SetShaderParameter("lava", town == TownIds.Inferno);
        mat.SetShaderParameter("cavern", town == TownIds.Dungeon);
        if (town is TownIds.Academy or TownIds.Necropolis or TownIds.Dungeon or TownIds.Inferno &&
            root.GetNodeOrNull<Marker3D>("Town/plot_fort") is { } fort)
        {
            var axis = fort.Basis.X;
            mat.SetShaderParameter("paving", new Vector2(axis.X, axis.Z).Normalized());
        }

        mat.SetShaderParameter("earth", GD.Load<Texture2D>($"res://shared/textures/terrain/{terrain}.png"));
        mat.SetShaderParameter("earth_normal", GD.Load<Texture2D>($"res://shared/textures/terrain/{terrain}_normal.png"));
        mat.SetShaderParameter("earth_ao", GD.Load<Texture2D>($"res://shared/textures/terrain/{terrain}_ao.png"));
        mat.SetShaderParameter("earth_roughness", GD.Load<Texture2D>($"res://shared/textures/terrain/{terrain}_roughness.png"));
        mat.SetShaderParameter("gravel", GD.Load<Texture2D>("res://shared/textures/terrain/rocky_ground.png"));
        mat.SetShaderParameter("relief", GD.Load<Texture2D>("res://shared/textures/terrain/rocky_ground_normal.png"));
        mat.SetShaderParameter("cliff", GD.Load<Texture2D>("res://shared/textures/terrain/cliff.png"));
        var lanes = new TownLanes();
        lanes.Paint(mat, root, town, models);
        TownLakeside.Dress(root, town, models, lanes);
        floor.Visible = false;

        // The artist can still see the fallback landscape in the editor and without a painting.
        foreach (var piece in land.GetChildren().OfType<Node3D>())
        {
            if (piece.IsInGroup("TownBackdrop"))
            {
                piece.Visible = false;
            }
        }
    }
}
