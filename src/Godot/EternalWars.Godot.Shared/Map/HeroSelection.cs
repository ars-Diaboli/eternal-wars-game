using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Towns;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>One draw per selected hero. Ground and sprite anchors follow the slope, light rises upright (ADR-595).</summary>
internal static class HeroSelection
{
    // Values match hero_selection.gdshader.
    private enum Style { Reeds, Lines, Embers, Mist, Stars }

    public static MeshInstance3D Create(TownTypeId? town, Color owner)
    {
        var style = town?.Value switch
        {
            TownIds.Haven or TownIds.Necropolis => Style.Reeds,
            TownIds.Sylvan or TownIds.Dungeon => Style.Lines,
            TownIds.Academy or TownIds.Inferno => Style.Embers,
            TownIds.Stronghold or TownIds.SwampBestiary => Style.Mist,
            TownIds.Conflux or TownIds.DragonUtopia => Style.Stars,
            _ => Style.Reeds, // Custom hero without a home town.
        };
        var material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shared/shaders/hero_selection.gdshader") };
        material.SetShaderParameter("owner_color", owner);
        material.SetShaderParameter("style", (int)style);

        using var surface = new SurfaceTool();
        surface.Begin(Mesh.PrimitiveType.Triangles);
        surface.SetMaterial(material);
        if (style is Style.Lines or Style.Mist or Style.Stars)
        {
            Quad(surface, Vector3.Zero, 0);
        }

        int count = style switch { Style.Reeds => 13, Style.Embers => 9, Style.Stars => 14, _ => 0 };
        for (int i = 0; i < count; i++)
        {
            float angle = (Mathf.Tau * i / count) + (0.09f * Mathf.Sin(i * 3.7f));
            float radius = 0.47f + (0.06f * Mathf.Sin(i * 2.4f));
            Quad(surface, new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * radius, i + 1);
        }

        return new MeshInstance3D
        {
            Mesh = surface.Commit(),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            ExtraCullMargin = 1.2f, // The shader expands each anchor into a camera-facing quad.
        };
    }

    private static void Quad(SurfaceTool surface, Vector3 anchor, int sprite)
    {
        ReadOnlySpan<Vector2> corners = [new(-1, -1), new(1, -1), new(1, 1), new(-1, -1), new(1, 1), new(-1, 1)];
        foreach (var corner in corners)
        {
            surface.SetUV(corner);
            surface.SetUV2(new Vector2(sprite, 0));
            surface.AddVertex(sprite == 0 ? new Vector3(corner.X, 0, corner.Y) * 0.64f : anchor);
        }
    }
}
