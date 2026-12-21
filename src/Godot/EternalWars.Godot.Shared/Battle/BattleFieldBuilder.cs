using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Godot.Shared.Map;
using Godot;

namespace EternalWars.Godot.Shared.Battle;

/// <summary>
/// Builds the field's cover, fortifications, spell zones and transient effects.
/// </summary>
public sealed class BattleFieldBuilder(Node3D field)
{
    internal BattleScenery? Scenery { get; set; }
    private readonly StandardMaterial3D _rock = new() { AlbedoColor = new Color(0.40f, 0.36f, 0.31f), Roughness = 1 };
    private readonly StandardMaterial3D _ridge = new() { AlbedoColor = new Color(0.36f, 0.32f, 0.28f), Roughness = 1 };

    // Lasting zones and obstructions are siblings, so a skip clears only the short-lived effects.
    internal Node3D? Effects { get; private set; }

    internal void Begin()
    {
        Effects = new Node3D { Name = "BattleEffects" };
        field.AddChild(Effects);
    }

    internal void End()
    {
        Effects = null;
        Scenery = null;
    }

    /// <summary>Small obstacles are boulders, big ones crags, cliffs (ADR-146) long ridges, rubble (ADR-177) low heaps, wall segments blocks.</summary>
    public void Obstacle(BattleObstacle obstacle)
    {
        if (Scenery?.TryRock(obstacle) == true)
        {
            return;
        }

        var extent = obstacle.Rect.Width * BattleSpace.CellSize;
        if (obstacle.Class == ObstacleClass.Cliff)
        {
            // A ridge as long as the cliff, its top narrower than its foot: a prism along the field's depth.
            const float ridge = 1.1f;
            field.AddChild(new MeshInstance3D
            {
                Name = $"Obstacle_{obstacle.Id}",
                Mesh = new PrismMesh
                {
                    Size = new Vector3(extent, ridge, obstacle.Rect.Height * BattleSpace.CellSize),
                    Material = _ridge,
                },
                Position = BattleSpace.Center(obstacle.Rect) + (Vector3.Up * (ridge / 2)),
            });
            return;
        }

        var (mesh, height) = obstacle.Class switch
        {
            ObstacleClass.Small => ((PrimitiveMesh)new SphereMesh { Radius = extent * 0.42f, Height = extent * 0.55f }, extent * 0.2f),
            ObstacleClass.Big => (new CylinderMesh { TopRadius = extent * 0.15f, BottomRadius = extent * 0.45f, Height = extent * 0.8f }, extent * 0.4f),
            ObstacleClass.Rubble => (new CylinderMesh { TopRadius = extent * 0.2f, BottomRadius = extent * 0.48f, Height = extent * 0.35f, RadialSegments = 6 }, extent * 0.17f),
            _ => (new BoxMesh { Size = new Vector3(extent, extent * 1.5f, extent) }, extent * 0.75f),
        };
        mesh.Material = _rock;
        field.AddChild(new MeshInstance3D
        {
            Name = $"Obstacle_{obstacle.Id}",
            Mesh = mesh,
            Position = BattleSpace.Center(obstacle.Rect) + (Vector3.Up * height),
        });
    }

    /// <summary>Each layout target owns its damage state. The crossing remains after the gate falls.</summary>
    internal IEnumerable<(SiegeStructureInfo Structure, BattleFortification Node)> Siege(SiegeLayout layout)
    {
        Scenery?.Crossing(layout);
        var masonry = new ShaderMaterial { Shader = GD.Load<Shader>("res://shared/shaders/battle_masonry.gdshader") };
        masonry.SetShaderParameter("noise_field", TerrainSplat.NoiseField);
        var street = new BattleTownscape();
        street.Bind(layout, masonry);
        field.AddChild(street);
        foreach (var info in layout.Structures)
        {
            var node = new BattleFortification();
            node.Bind(info, layout, masonry);
            field.AddChild(node);
            yield return (info, node);
        }
    }

    /// <summary>A hidden caption at <paramref name="at"/> facing the camera; the animation shows it, floats it up and frees it.</summary>
    public Label3D FloatingText(string text, Vector3 at)
    {
        var label = new Label3D
        {
            Text = text,
            Position = at,
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled,
            PixelSize = 0.005f,
            FontSize = 44,
            OutlineSize = 10,
            Modulate = new Color(1f, 0.85f, 0.4f),
            NoDepthTest = true,
            Visible = false,
        };
        Effects!.AddChild(label);
        return label;
    }
}
