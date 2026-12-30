using EternalWars.Core.Domain.Towns;
using Godot;

namespace EternalWars.Godot.Shared.Towns;

/// <summary>
/// Town-only finishes for the building fabric and luminous surfaces.
/// The layout owns the native materials, so eviction releases its references immediately.
/// </summary>
internal sealed class TownFinishes(Node3D layout, string townType)
{
    public void Apply(MeshInstance3D building)
    {
        if (building.Mesh is not { } mesh) return;
        for (int i = 0; i < mesh.GetSurfaceCount(); i++)
        {
            if (mesh.SurfaceGetMaterial(i) is not StandardMaterial3D source ||
                source.ResourceName is not ("Weathered" or "Timber" or "Alloy" or "Ember" or "Glow")) continue;

            bool lit = source.ResourceName is "Ember" or "Glow";
            string key = lit ? "_town_light" : "_town_" + source.ResourceName;
            if (!layout.HasMeta(key))
            {
                using var finish = lit ? Light(townType) : Create(source, townType);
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

    public static ShaderMaterial Light(string town, bool amethyst = false)
    {
        using var shader = GD.Load<Shader>("res://shared/shaders/town_light.gdshader");
        var glass = new ShaderMaterial { Shader = shader };
        glass.SetShaderParameter("amethyst", amethyst);
        glass.SetShaderParameter("diamond_lead", town is TownIds.Haven or TownIds.Academy or TownIds.Necropolis or TownIds.Sylvan);
        glass.SetShaderParameter("gain", town switch
        {
            TownIds.Sylvan => 1.64f,
            TownIds.Dungeon or TownIds.Necropolis => 1.05f,
            TownIds.Inferno or TownIds.Stronghold => 1.2f,
            _ => 1.36f,
        });
        return glass;
    }

    // Keep these pools local to the treads or the foot of the crystal. The
    // directional light already provides the structural shadows (ADR-828).
    public static OmniLight3D Spill(Vector3 at, Color tint, float radius) => new()
    {
        Position = at, LightColor = tint, LightEnergy = .86f * radius,
        OmniRange = radius, OmniAttenuation = 1.38f, LightSpecular = .45f,
        ShadowEnabled = false, ShadowContactShadowsAllow = false,
    };

    internal static ShaderMaterial Create(StandardMaterial3D source, string townType)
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
