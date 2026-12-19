using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Visibility;
using EternalWars.Godot.Shared.Events;
using Godot;

namespace EternalWars.Godot.Shared.Map;

internal sealed partial class SiteEffects
{
    private readonly Dictionary<SiteMechanism, Mesh> _motion = [];
    private readonly Dictionary<SceneryModel, Vector3> _lips = [];
    private ShaderMaterial? _motionMaterial;
    private Func<MapPosition, bool> _explored = null!;
    private float _growth;

    private readonly Dictionary<MapObjectId, MapPosition> _observatories = [];
    private readonly List<MapObjectId> _newBeacons = [];

    public void ForgetMotion(MapObjectId id) => _observatories.Remove(id);

    public void FollowMotion(Node node, MapViewContext context, Action<MapObjectId> redraw)
    {
        _explored = context.IsExplored;
        _growth = EnvironmentalMotion.Regrowth(context.State.Date);
        node.SubscribeWhileInTree<TilesRevealed>(context.Events, change =>
        {
            if (change.Player != context.Viewer || _observatories.Count == 0) return;
            _newBeacons.Clear();
            foreach (var (id, position) in _observatories)
            {
                if (EnvironmentalMotion.RevealsShore(context.State.Map, position, change.Positions, _explored))
                    _newBeacons.Add(id);
            }
            // Redrawing removes the site from the pending observatories.
            foreach (var id in _newBeacons) redraw(id);
        });
        node.SubscribeWhileInTree<DayStarted>(context.Events, day =>
        {
            _growth = EnvironmentalMotion.Regrowth(day.Date);
            _motionMaterial?.SetShaderParameter("regrowth", _growth);
        });
    }

    public void AddMotion(MapViewContext context, KnownObject known, SceneryModel model, Transform3D place,
        List<(CellBatch Batch, int Slot)> cells)
    {
        if (EnvironmentalMotion.Select(context.State.Map, known, _explored) is not { } kind)
        {
            if (known.Definition.Id == BuiltInMapObjects.Observatory)
                _observatories[known.Id] = known.Position;
            return;
        }
        if (!_motion.TryGetValue(kind, out var mesh))
        {
            if (_motionMaterial is null)
            {
                _motionMaterial = new ShaderMaterial { Shader = GD.Load<Shader>("res://shared/shaders/site_motion.gdshader") };
                if (mask is not null) _motionMaterial.SetShaderParameter("fog_mask", mask);
                _motionMaterial.SetShaderParameter("regrowth", _growth);
            }

            mesh = WorkingDetails.Create(kind, _motionMaterial);
            _motion.Add(kind, mesh);
        }

        if (kind is SiteMechanism.Scree or SiteMechanism.Thaw)
        {
            // Anchor to the actual camera-facing rock lip, including the fitted ridge height.
            if (!_lips.TryGetValue(model, out var lip))
            {
                lip = WorkingDetails.Lip(model);
                _lips.Add(model, lip);
            }

            var at = place * lip;
            var height = at.Y - MapSpace.GroundY(context.State.Map, known.Position.Level, at.X, at.Z);
            if (height < .32f) return;
            place = new Transform3D(place.Basis.Orthonormalized() * Basis.FromScale(new Vector3(1, Math.Min(height, 1.65f), 1)), at);
        }
        else if (kind == SiteMechanism.Litter)
        {
            var at = place * model.Bounds.GetCenter();
            at.Y = MapSpace.GroundY(context.State.Map, known.Position.Level, at.X, at.Z);
            place = new Transform3D(Basis.Identity, at);
        }

        cells.Add(batch(mesh, place.Origin).Add(place, Colors.White));
    }
}
