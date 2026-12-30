using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Godot.Shared.Art;
using Godot;

namespace EternalWars.Godot.Shared.Map;

/// <summary>Mounted map figure with its own detail history through movement and turns (ADR-842).</summary>
internal partial class RiderFigure : Node3D
{
    // Measure horse and rider without the projecting staff or pennant (1.86 m in all).
    private const float BodySpan = 1.5f;
    private MeshInstance3D _surface = null!;
    private Mesh _travel = null!;
    private Lazy<Mesh?>? _close;
    private Aabb _bounds;
    private float _bias;
    private SceneryDetail? _detail;

    internal void Bind(GameState state, Hero hero, Color colour)
    {
        if (MountedHero.Create(state, hero, colour, combat: false, travel: true) is { } actor)
        {
            AddChild(actor);
            _surface = MountedHero.MeshOf(actor);
            // Both cuts share skin, materials and animation. Only load the close mesh
            // when the rider first fills the full-detail band in a visible view.
            _close = new Lazy<Mesh?>(() => MountedHero.CloseMesh(state, hero));
            _bias = BodySpan / 150f;
        }
        else
        {
            Scale = Vector3.One * 1.2f;
            _surface = Sketch(hero.Class, colour);
            AddChild(_surface);
            _bias = SceneryLod.BiasOf(_surface.Mesh);
        }

        _travel = _surface.Mesh;
        _bounds = _travel.GetAabb();
        SetNotifyTransform(_bias > 0);
    }

    internal void SetSelected(bool value) => _surface.SetInstanceShaderParameter("selected", value);

    private static MeshInstance3D Sketch(HeroClass heroClass, Color colour)
    {
        var trim = colour.Lightened(0.25f);
        var source = FigureMesh.GeometryOf(PlaceholderFigure.Hero(heroClass), colour, trim, rider: true);
        var key = heroClass == HeroClass.Mage ? "hero_mage" : "hero_warrior";
        var mesh = SceneryLod.ActorLevels(key) is { } path && GD.Load<Resource>(path) is { } levels
            ? SceneryLod.PrepareActor(source, levels, skinned: false) : source;
        var sketch = new MeshInstance3D { Mesh = mesh };
        FigureMesh.Body(sketch, colour);
        FigureMesh.Side(sketch, trim);
        return sketch;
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
        if (_close is not null)
        {
            var mesh = _detail == SceneryDetail.Full ? _close.Value ?? _travel : _travel;
            if (_surface.Mesh != mesh) _surface.Mesh = mesh;
        }
        else if (_surface.LodBias != bias)
        {
            _surface.LodBias = bias;
        }
    }
}
