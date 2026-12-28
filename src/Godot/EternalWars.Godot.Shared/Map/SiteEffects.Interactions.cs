using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Visibility;
using Godot;

namespace EternalWars.Godot.Shared.Map;

internal sealed partial class SiteEffects
{
    private static readonly HashSet<MapObjectKind> GuardTowers = [MapObjectKind.QuestGuard, MapObjectKind.BorderPost];

    private QuadMesh? _entranceCue;

    public void HideCues(bool hide) => (_entranceCue?.Material as ShaderMaterial)?.SetShaderParameter("hidden", hide);

    private Mesh? _collectableLight;
    private Mesh? _sulfurVapor;
    private Mesh? _sawdust;

    // Attach the effects to the same remembered object as the pile. Removing the
    // pickup on arrival releases these slots along with its model.
    public void AddInteractions(MapViewContext context, KnownObject known, List<(CellBatch Batch, int Slot)> cells)
    {
        var definition = known.Definition;
        // The one-cell guard towers carry their own signs. Keep the cue for permanent gates.
        var guardTower = GuardTowers.Contains(definition.Kind) && definition.IsRemovable;
        if (context.Viewer.HasValue && known.Footprint.HasVisit && !guardTower)
        {
            var cue = _entranceCue ??= OcclusionCue.Create(context, mask);
            var anchor = MapSpace.ToGround(context.State.Map, known.VisitPosition()) + (Vector3.Up * 0.38f);
            cells.Add(batch(cue, anchor).Add(new Transform3D(Basis.Identity, anchor), Colors.White));
        }

        if (!MapObjectsView.IsCollectable(definition.Kind) || definition.ArtifactTier.HasValue ||
            (definition.Loot is { } loot && !LootRules.Vanishes(loot)))
        {
            return;
        }

        var ground = MapSpace.ToGround(context.State.Map, known.VisitPosition());
        var light = _collectableLight ??= LastingEffects.CollectableMesh(mask);
        // Chests and wagons cover a wider patch of their tile than resource heaps.
        var radius = definition.Resource is null ? 1.2f : 1f;
        var lightPlace = new Transform3D(Basis.FromScale(Vector3.One * radius), ground);
        cells.Add(batch(light, ground).Add(lightPlace, Palette.CollectableLight(definition.Resource)));

        var air = definition.Resource switch
        {
            ResourceType.Sulfur => _sulfurVapor ??= LastingEffects.PileAir(mask, sulfur: true),
            ResourceType.Lumber => _sawdust ??= LastingEffects.PileAir(mask, sulfur: false),
            _ => null,
        };
        if (air is not null)
        {
            var scale = definition.Resource == ResourceType.Lumber ? SceneryModel.LumberPileScale : 1f;
            var place = new Transform3D(Basis.FromScale(Vector3.One * scale), ground);
            cells.Add(batch(air, ground).Add(place, Colors.White));
        }
    }
}
