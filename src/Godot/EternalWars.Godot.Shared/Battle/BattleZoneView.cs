using EternalWars.Core.Domain.Battles;
using EternalWars.Godot.Shared.Map;
using Godot;

namespace EternalWars.Godot.Shared.Battle;

/// <summary>A single removable root per zone, even when two spells occupy the same squares.</summary>
internal static class BattleZoneView
{
    private static ShaderMaterial? _paint;
    private static CylinderMesh? _tip;

    public static Node3D Build(Node3D field, int id, string spell, CellRect rect)
    {
        var root = new Node3D { Name = $"Zone_{id}", Position = BattleSpace.Center(rect) };
        field.AddChild(root);
        var size = new Vector2(rect.Width, rect.Height) * BattleSpace.CellSize;
        var kind = spell switch
        {
            "light.consecrate" => 1,
            "shadow.darkness" => 2,
            "chaos.fire-wall" => 3,
            _ => 0,
        };
        var colour = ZoneLook.Of(spell).SrgbToLinear();
        var height = ZoneLook.Height(spell);
        Sheet(new PlaneMesh { Size = size }, Vector3.Up * 0.018f, size, kind);
        if (kind == 3)
        {
            var span = new Vector2(size.X, height * 3.1f);
            var flame = new QuadMesh { Size = span };
            for (var i = 0; i < rect.Height * 2; i++)
            {
                Sheet(flame, new Vector3(0, span.Y / 2, ((i + 0.5f) * BattleSpace.CellSize / 2) - (size.Y / 2)), span, 4);
            }
        }
        else if (spell is "nature.thornwall" or "death.bone-wall")
        {
            Spines(root, rect, height, colour, spell == "death.bone-wall");
        }

        return root;

        void Sheet(Mesh mesh, Vector3 offset, Vector2 span, int style)
        {
            var node = new MeshInstance3D
            {
                Mesh = mesh,
                MaterialOverride = _paint ??= Paint(),
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                Position = offset,
            };
            node.SetInstanceShaderParameter("span", span);
            node.SetInstanceShaderParameter("phase", id * 1.37f + offset.Z);
            node.SetInstanceShaderParameter("kind", style);
            node.SetInstanceShaderParameter("hue", new Vector4(colour.R, colour.G, colour.B, colour.A));
            root.AddChild(node);
        }
    }

    private static ShaderMaterial Paint()
    {
        var mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://shared/shaders/battle_zone.gdshader") };
        mat.SetShaderParameter("noise_field", TerrainSplat.NoiseField);
        mat.RenderPriority = -5;
        return mat;
    }

    private static CylinderMesh Tip => _tip ??= new CylinderMesh
    {
        TopRadius = 0, BottomRadius = 0.5f, Height = 1, RadialSegments = 7, Rings = 0,
        Material = new StandardMaterial3D { VertexColorUseAsAlbedo = true, Roughness = 0.81f },
    };

    public static IEnumerable<Node3D> Samples() =>
    [
        new MeshInstance3D
        {
            Mesh = new PlaneMesh(), MaterialOverride = _paint ??= Paint(),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        },
        PieceMeshes.Sample(Tip),
    ];

    private static void Spines(Node3D root, CellRect rect, float height, Color colour, bool bone)
    {
        var spikes = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = Tip,
            InstanceCount = rect.Width * rect.Height * 6,
        };
        var n = 0;
        foreach (var cell in rect.Cells())
        {
            var center = BattleSpace.ToWorld(cell) - root.Position;
            for (var i = 0; i < 6; i++)
            {
                var sign = i % 2 == 0 ? -1 : 1;
                var z = ((i / 2) - 1) * 0.155f;
                var h = height * (1f + (0.32f * Mathf.Cos(n * 2.7f)));
                var radius = bone ? 0.123f : 0.165f;
                var x = sign * (bone ? 0.14f : 0.068f);
                var bend = bone ? 0.19f : 0.47f * Mathf.Sin(n * 4.1f);
                var pose = new Basis(Vector3.Back, sign * bend) * new Basis(Vector3.Right, bone ? 0 : 0.58f * sign)
                    * Basis.FromScale(new Vector3(radius, h, radius));
                spikes.SetInstanceTransform(n, new Transform3D(pose, center + new Vector3(x, h * 0.45f, z)));
                var tip = bone ? colour.Lightened(0.26f) : i % 3 == 0 ? new Color("814529").SrgbToLinear() : colour.Lightened(0.08f);
                spikes.SetInstanceColor(n++, tip with { A = 1 });
            }
        }

        root.AddChild(new MultiMeshInstance3D { Multimesh = spikes });
    }
}
