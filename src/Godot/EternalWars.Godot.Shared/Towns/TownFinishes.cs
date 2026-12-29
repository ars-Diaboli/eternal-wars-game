using EternalWars.Core.Domain.Towns;
using Godot;

namespace EternalWars.Godot.Shared.Towns;

/// <summary>
/// Town-only versions of the three quarry finishes shared with adventure sites.
/// The layout owns the native materials, so eviction releases its references immediately.
/// </summary>
internal sealed class TownFinishes(Node3D layout, string townType)
{
    public void Apply(MeshInstance3D building)
    {
        if (building.Mesh is not { } mesh) return;
        for (int i = 0; i < mesh.GetSurfaceCount(); i++)
        {
            // The authored glass and fire retain their own emission and baked spill.
            if (mesh.SurfaceGetMaterial(i) is not StandardMaterial3D source ||
                source.ResourceName is not ("Weathered" or "Timber" or "Alloy")) continue;

            string key = "_town_" + source.ResourceName;
            if (!layout.HasMeta(key))
            {
                using var finish = Create(source);
                layout.SetMeta(key, finish);
                building.SetSurfaceOverrideMaterial(i, finish);
            }
            else
            {
                using var cached = layout.GetMeta(key);
                using var finish = cached.As<ShaderMaterial>();
                building.SetSurfaceOverrideMaterial(i, finish);
            }
        }
    }

    private ShaderMaterial Create(StandardMaterial3D source)
    {
        using var shader = GD.Load<Shader>("res://shared/shaders/town_building.gdshader");
        var finish = new ShaderMaterial { Shader = shader };
        finish.SetShaderParameter("paint", source.AlbedoTexture);
        finish.SetShaderParameter("relief", source.NormalTexture);
        finish.SetShaderParameter("orm", source.RoughnessTexture);
        finish.SetShaderParameter("timber", source.ResourceName == "Timber");
        finish.SetShaderParameter("alloy", source.ResourceName == "Alloy");
        finish.SetShaderParameter("damp", townType is TownIds.Sylvan or TownIds.SwampBestiary or TownIds.Dungeon);
        // Local deposits on upward faces and in joints. Alpha is the maximum coverage.
        var (pigment, coverage) = townType switch
        {
            TownIds.Academy => ("cedce8", .37f), // windblown snow
            TownIds.Sylvan => ("606537", .22f),
            TownIds.SwampBestiary => ("657937", .26f),
            TownIds.Stronghold => ("bb865a", .21f),
            TownIds.Inferno => ("594444", .17f),
            TownIds.Necropolis => ("746e69", .15f),
            TownIds.Dungeon => ("665d78", .13f),
            _ => ("b59e7c", .12f),
        };
        finish.SetShaderParameter("deposit", new Color(pigment, coverage));
        finish.SetShaderParameter("courses", townType switch
        {
            TownIds.Haven or TownIds.Academy or TownIds.Necropolis => 1f,
            TownIds.SwampBestiary or TownIds.Dungeon or TownIds.Inferno => .65f,
            _ => .21f,
        });
        return finish;
    }
}
