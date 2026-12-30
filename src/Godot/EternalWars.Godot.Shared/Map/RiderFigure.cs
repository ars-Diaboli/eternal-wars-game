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
    private Lazy<Mesh?>? _middle;
    private Lazy<Mesh?>? _close;
    private AnimationPlayer? _player;
    private bool _moving;
    private float _phase;
    private Aabb _bounds;
    private float _bias;
    private SceneryDetail? _detail;

    internal void Bind(GameState state, Hero hero, Color colour)
    {
        if (MountedHero.Create(state, hero, colour, combat: false, travel: true) is { } actor)
        {
            AddChild(actor);
            _surface = MountedHero.MeshOf(actor);
            _player = MountedHero.PlayerOf(actor);
            // Only load the denser surfaces on reaching their visible detail bands.
            _middle = new Lazy<Mesh?>(() => MountedHero.CloseMesh(state, hero, middle: true));
            _close = new Lazy<Mesh?>(() => MountedHero.CloseMesh(state, hero));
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
        SetNotifyTransform(TracksDetail);
    }

    private bool TracksDetail => _player is not null || _bias > 0;
    internal bool Skinned => _player is not null;

    // Sample one cycle per two metres. The walk clock already accounts for speed,
    // easing and pauses. Freeze the clip's own clock so it cannot drift between steps.
    internal void Walk(float metres, float stepSeconds, float progress)
    {
        if (_player is null) return;
        if (!_moving)
        {
            // The first sample can be most of a fast step. Godot starts the blend
            // at full idle weight, so catch it up before drawing the moving mount.
            _player.Play("Move", customBlend: Math.Min(.06, stepSeconds * .25), customSpeed: 0);
            if (progress > 0) _player.Advance(stepSeconds * progress);
            _moving = true;
        }

        _phase = (_phase + metres * .5f) % 1f;
        _player.Seek(_phase);
    }

    internal void Rest()
    {
        if (!_moving) return;
        _player!.Play("Idle", customBlend: .1);
        _moving = false;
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
        if (TracksDetail) SceneryBatch.Track(this);
    }

    public override void _ExitTree()
    {
        if (TracksDetail) SceneryBatch.Untrack(this);
        _detail = null;
    }

    public override void _Notification(int what)
    {
        if (!TracksDetail || (what != NotificationVisibilityChanged && what != NotificationTransformChanged)) return;
        if (what == NotificationVisibilityChanged) _detail = null;
        if (IsInsideTree()) SceneryBatch.Refresh(this);
    }

    internal void Select(in MapLodCamera camera)
    {
        if (!IsVisibleInTree()) return;
        var pose = GlobalTransform;
        var bounds = pose * _bounds;
        var scale = pose.Basis.X.Length();
        if (_close is null || _middle is null)
        {
            var bias = camera.Select(bounds, _bias, scale, ref _detail);
            if (_surface.LodBias != bias) _surface.LodBias = bias;
            return;
        }

        // Keep the travel mesh at normal zoom even on High.
        var pixels = camera.ProjectedPixels(bounds, BodySpan * scale) * Mathf.Min(1f, camera.DistanceScale);
        _detail = camera.Outside(bounds) ? null : SceneryDetailBands.SelectRider(pixels, _detail);
        var mesh = _detail switch
        {
            SceneryDetail.Full => _close.Value ?? _middle.Value ?? _travel,
            SceneryDetail.Medium => _middle.Value ?? _travel,
            _ => _travel,
        };
        if (_surface.Mesh != mesh) _surface.Mesh = mesh;
    }
}
