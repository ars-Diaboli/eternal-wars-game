using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Godot.Shared.Art;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>Mounted map figure with its own detail history through movement and turns (ADR-842).</summary>
internal partial class RiderFigure : MeshInstance3D
{
    private Aabb _bounds;
    private float _bias;
    private SceneryDetail? _detail;

    internal void Bind(HeroClass heroClass, Color colour)
    {
        var trim = colour.Lightened(0.25f);
        var source = FigureMesh.GeometryOf(PlaceholderFigure.Hero(heroClass), colour, trim, rider: true);
        var key = heroClass == HeroClass.Mage ? "hero_mage" : "hero_warrior";
        Mesh = SceneryLod.ActorLevels(key) is { } path && GD.Load<Resource>(path) is { } levels
            ? SceneryLod.PrepareActor(source, levels, skinned: false) : source;
        FigureMesh.Body(this, colour);
        FigureMesh.Side(this, trim);
        _bounds = Mesh.GetAabb();
        _bias = SceneryLod.BiasOf(Mesh);
        SetNotifyTransform(_bias > 0);
    }

    public override void _EnterTree()
    {
        if (_bias > 0) SceneryBatch.Track(this);
    }

    public override void _ExitTree()
    {
        if (_bias > 0) SceneryBatch.Untrack(this);
        _detail = null;
    }

    public override void _Notification(int what)
    {
        if (_bias == 0 || (what != NotificationVisibilityChanged && what != NotificationTransformChanged)) return;
        if (what == NotificationVisibilityChanged) _detail = null;
        if (IsInsideTree()) SceneryBatch.Refresh(this);
    }

    internal void Select(in MapLodCamera camera)
    {
        if (!IsVisibleInTree()) return;
        var pose = GlobalTransform;
        var bias = camera.Select(pose * _bounds, _bias, pose.Basis.X.Length(), ref _detail);
        if (LodBias != bias) LodBias = bias;
    }
}
