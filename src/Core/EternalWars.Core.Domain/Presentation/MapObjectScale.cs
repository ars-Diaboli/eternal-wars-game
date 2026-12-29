using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Objects;

namespace EternalWars.Core.Domain.Presentation;

/// <summary>Scale about the fitted model centre, shared by the adventure map and the geometry audit (ADR-587).</summary>
public static class MapObjectScale
{
    public const float ArtifactScale = 0.7f;
    public const float LumberPileScale = 0.8f;

    public static readonly string GoldPileId = BuiltInMapObjects.PileId(ResourceType.Gold);
    public static readonly string LumberPileId = BuiltInMapObjects.PileId(ResourceType.Lumber);

    public static float AfterFit(MapObjectDefinition site) => site.Id switch
    {
        _ when site.ArtifactTier.HasValue => ArtifactScale,
        BuiltInMapObjects.TravelersWagon => 1.5f,
        BuiltInMapObjects.PandorasBox or BuiltInMapObjects.SupplyCrates => 1.2f,
        BuiltInMapObjects.SubterraneanGate or BuiltInMapObjects.Corpse => 1.1f,
        // Preserve the reserved rider space on older walk-in versions of these sites.
        BuiltInMapObjects.Arena or BuiltInMapObjects.Churchyard or BuiltInMapObjects.CloverField
            or BuiltInMapObjects.DragonCity or BuiltInMapObjects.Lair or BuiltInMapObjects.MedusaStores
            or BuiltInMapObjects.NagaBank or BuiltInMapObjects.Rainbow or BuiltInMapObjects.TreeOfKnowledge
            when site.Footprint.IsAdjacent => 1.1f,
        var id when id == GoldPileId => 1.3f,
        var id when id == LumberPileId => LumberPileScale,
        _ => 1f,
    };
}
