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
    private readonly Dictionary<(Look Look, Color Color), StandardMaterial3D> _materials = [];

    private enum Look
    {
        Solid,
        Glass,
        Bright,
    }

    /// <summary>A field zone (ADR-149) as a translucent block over its cells, in its spell's placeholder look (<see cref="ZoneLook"/>).</summary>
    public MeshInstance3D Zone(int id, string spell, CellRect rect)
    {
        var height = ZoneLook.Height(spell);
        var node = new MeshInstance3D
        {
            Name = $"Zone_{id}",
            Mesh = new BoxMesh
            {
                Size = new Vector3(rect.Width * BattleSpace.CellSize, height, rect.Height * BattleSpace.CellSize),
                Material = Material(Look.Glass, ZoneLook.Of(spell)),
            },
            Position = BattleSpace.Center(rect) + (Vector3.Up * ((height / 2) + 0.01f)),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        field.AddChild(node);
        return node;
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
                    Material = Material(Look.Solid, new Color(0.36f, 0.32f, 0.28f)),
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
        mesh.Material = Material(Look.Solid, new Color(0.40f, 0.36f, 0.31f));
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
        foreach (var info in layout.Structures)
        {
            var node = new BattleFortification();
            node.Bind(info, layout, masonry);
            field.AddChild(node);
            yield return (info, node);
        }
    }

    /// <summary>A hidden projectile at <paramref name="at"/>; the animation shows it, moves it and frees it.</summary>
    public MeshInstance3D Projectile(Vector3 at)
    {
        var projectile = new MeshInstance3D
        {
            Mesh = new SphereMesh { Radius = 0.06f, Height = 0.12f, Material = Material(Look.Bright, new Color(1f, 0.9f, 0.6f)) },
            Position = at,
            Visible = false,
        };
        field.AddChild(projectile);
        return projectile;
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
        field.AddChild(label);
        return label;
    }

    /// <summary>The material of <paramref name="look"/> in <paramref name="color"/>, made on first use.</summary>
    private StandardMaterial3D Material(Look look, Color color)
    {
        if (_materials.TryGetValue((look, color), out var cached))
        {
            return cached;
        }

        var material = look switch
        {
            Look.Glass => new StandardMaterial3D
            {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                AlbedoColor = color,
            },
            Look.Bright => new StandardMaterial3D { AlbedoColor = color, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded },
            _ => new StandardMaterial3D { AlbedoColor = color, Roughness = 1f },
        };
        _materials[(look, color)] = material;
        return material;
    }
}
