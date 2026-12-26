using EternalWars.Core.Domain.Visibility;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>One reusable outline on the explored entrance of the pointed object.</summary>
internal sealed class EntranceHighlight
{
    private MeshInstance3D? _outline;

    public void Show(Node parent, MapViewContext context, KnownObject? known)
    {
        if (known is not { Footprint.HasVisit: true } || context.Viewer is null || context.AnnotationsHidden
            || context.Pointed is not { } tile || !context.IsExplored(tile) || !context.IsExplored(known.VisitPosition))
        {
            if (_outline is not null) _outline.Visible = false;
            return;
        }

        if (_outline is null)
        {
            _outline = Build();
            parent.AddChild(_outline);
        }

        var map = context.State.Map;
        var cell = known.VisitPosition;
        _outline.Transform = new Transform3D(MapSpace.OnSlope(map, cell), MapSpace.ToGround(map, cell));
        _outline.Visible = true;
    }

    // Keep the centre clear for the route sign. A dark rim separates the mint line from bright ground.
    private static MeshInstance3D Build()
    {
        var mesh = new ImmediateMesh();
        var material = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            VertexColorUseAsAlbedo = true,
            NoDepthTest = true,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            RenderPriority = 6,
        };
        var rim = new Color("042c30ba");
        Strip(0.50f, 0.47f, rim);
        Strip(0.47f, 0.415f, new Color("62ffdf"));
        Strip(0.415f, 0.385f, rim);
        return new MeshInstance3D { Name = "EntranceOutline", Mesh = mesh, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };

        void Strip(float outer, float inner, Color colour)
        {
            mesh.SurfaceBegin(Mesh.PrimitiveType.TriangleStrip, material);
            mesh.SurfaceSetColor(colour.SrgbToLinear());
            foreach (var corner in new Vector3[] { new(-1, 0, -1), new(1, 0, -1), new(1, 0, 1), new(-1, 0, 1), new(-1, 0, -1) })
            {
                mesh.SurfaceAddVertex(corner * outer);
                mesh.SurfaceAddVertex(corner * inner);
            }

            mesh.SurfaceEnd();
        }
    }
}
