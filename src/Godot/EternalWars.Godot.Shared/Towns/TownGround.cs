using EternalWars.Core.Domain.Towns;
using Godot;

namespace EternalWars.Godot.Shared.Towns;

/// <summary>Carry the town's paths into the painted distance. Keep the old horizon when no painting loads.</summary>
internal static class TownGround
{
    internal static ShaderMaterial Rock()
    {
        var finish = new ShaderMaterial { Shader = GD.Load<Shader>("res://shared/shaders/town_rock.gdshader") };
        finish.SetShaderParameter("cliff", GD.Load<Texture2D>("res://shared/textures/terrain/cliff.png"));
        return finish;
    }

    public static void Dress(Node3D root, string town)
    {
        var land = root.GetNodeOrNull<Node3D>(town == TownIds.Haven ? "Town" : "Land");
        if (land?.GetNodeOrNull<GeometryInstance3D>("Ground") is not { } floor)
        {
            return;
        }

        var (soil, track) = town switch
        {
            TownIds.Haven => ("738345", "b6a17a"),
            TownIds.Sylvan => ("4d6240", "907854"),
            TownIds.Academy => ("cedce8", "9c9b9b"),
            TownIds.Necropolis => ("514f4b", "82786d"),
            TownIds.Dungeon => ("494451", "787085"),
            TownIds.Inferno => ("443535", "71534a"),
            TownIds.Stronghold => ("af764a", "daa268"),
            _ => ("435335", "847550"),
        };
        using var mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://shared/shaders/town_ground.gdshader") };
        mat.SetShaderParameter("soil", new Color(soil));
        mat.SetShaderParameter("track", new Color(track));
        mat.SetShaderParameter("coast", town is TownIds.Haven or TownIds.Academy);
        mat.SetShaderParameter("frozen", town == TownIds.Academy);
        mat.SetShaderParameter("marsh", town == TownIds.SwampBestiary);
        mat.SetShaderParameter("lava", town == TownIds.Inferno);
        mat.SetShaderParameter("gravel", GD.Load<Texture2D>("res://shared/textures/terrain/rocky_ground.png"));
        floor.MaterialOverride = mat;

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
