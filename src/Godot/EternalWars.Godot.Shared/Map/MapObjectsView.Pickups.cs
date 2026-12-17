using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Visibility;
using Godot;

namespace EternalWars.Godot.Shared.Map;

public partial class MapObjectsView
{
    private Mesh? _collectableLight;
    private Mesh? _sulfurVapor;
    private Mesh? _sawdust;

    // Attach the effects to the same remembered object as the pile. Removing the
    // pickup on arrival releases these slots along with its model.
    private void AddCollectableEffects(KnownObject known, List<(CellBatch Batch, int Slot)> cells)
    {
        var definition = known.Definition;
        if (!IsCollectable(definition.Kind) || definition.ArtifactTier.HasValue ||
            (definition.Loot is { } loot && !LootRules.Vanishes(loot)))
        {
            return;
        }

        var ground = MapSpace.ToGround(_context.State.Map, known.VisitPosition());
        var light = _collectableLight ??= LastingEffects.CollectableMesh(FogMask);
        // Chests and wagons cover a wider patch of their tile than resource heaps.
        var radius = definition.Resource is null ? 1.2f : 1f;
        var lightPlace = new Transform3D(Basis.FromScale(Vector3.One * radius), ground);
        cells.Add(PickupEffect(light, ground).Add(lightPlace, Palette.CollectableLight(definition.Resource)));

        var air = definition.Resource switch
        {
            ResourceType.Sulfur => _sulfurVapor ??= LastingEffects.PileAir(FogMask, sulfur: true),
            ResourceType.Lumber => _sawdust ??= LastingEffects.PileAir(FogMask, sulfur: false),
            _ => null,
        };
        if (air is not null)
        {
            var scale = definition.Resource == ResourceType.Lumber ? SceneryModel.LumberPileScale : 1f;
            var place = new Transform3D(Basis.FromScale(Vector3.One * scale), ground);
            cells.Add(PickupEffect(air, ground).Add(place, Colors.White));
        }
    }

    private CellBatch PickupEffect(Mesh mesh, Vector3 at) => Effect(mesh, () => mesh, at);
}
