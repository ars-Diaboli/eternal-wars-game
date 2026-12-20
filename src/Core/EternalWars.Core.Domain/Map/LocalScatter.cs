namespace EternalWars.Core.Domain.Map;

/// <summary>Specialist pieces scattered among the catalogue litter. Shared terrain models keep their own niches.</summary>
public enum LocalDetail
{
    DesertBloom,
    ThornPods,
    ShellDrift,
    Kelp,
    SnowStems,
    FrostBush,
    Rime,
    FrozenShale,
    Cinders,
    CharredRoot,
    WidowFlower,
    GhostFungus,
    CaveShelf,
    Calcite,
    ClayFlakes,
    Husk,
    RustSeam,
    PitSplinters,
    FrozenReeds,
    AshRosette,
    CaveMoss,
    SootGrass,
    Crowberry,
    WinterBerries,
}

public static class LocalScatter
{
    /// <summary>Reuse an existing placement, with a bias towards wrack at the tideline and stems near shelter.</summary>
    public static LocalDetail? Pick(TerrainType terrain, CoverSite site, ClutterPiece piece)
    {
        var coast = (site.Edges & CoverEdge.Shore) != 0;
        var sheltered = (site.Edges & (CoverEdge.Woods | CoverEdge.Stone)) != 0;
        var sample = (piece.Shade + (piece.Turn * 3f)) % 1;
        return terrain switch
        {
            TerrainType.Sand when sample < 0.34f => sample < 0.095f ? LocalDetail.DesertBloom : LocalDetail.ThornPods,
            TerrainType.Beach when sample < (coast ? 0.78f : 0.36f) => coast && sample > 0.24f ? LocalDetail.Kelp : LocalDetail.ShellDrift,
            TerrainType.Snow when sample < (sheltered ? 0.31f : 0.10f) => LocalDetail.WinterBerries,
            TerrainType.Snow when sample < 0.57f => sheltered || sample < 0.12f ? LocalDetail.FrostBush : LocalDetail.SnowStems,
            TerrainType.Ice when coast && sample < 0.48f => LocalDetail.FrozenReeds,
            TerrainType.Ice when sample < 0.71f => sample < 0.50f ? LocalDetail.Rime : LocalDetail.FrozenShale,
            TerrainType.Lava when sample < (sheltered ? 0.25f : 0.13f) => LocalDetail.AshRosette,
            TerrainType.Lava when sample < 0.46f => sample < 0.34f ? LocalDetail.Cinders : LocalDetail.CharredRoot,
            TerrainType.CursedLands when sample < 0.40f => sample < 0.24f ? LocalDetail.WidowFlower : LocalDetail.GhostFungus,
            TerrainType.Subterranean when sample < (sheltered ? 0.28f : 0.15f) => LocalDetail.CaveMoss,
            TerrainType.Subterranean when sample < 0.54f => sheltered || sample < 0.32f ? LocalDetail.CaveShelf : LocalDetail.Calcite,
            TerrainType.Wasteland when sample < 0.46f => sample < 0.28f ? LocalDetail.ClayFlakes : LocalDetail.Husk,
            TerrainType.CoalMine when sample < 0.19f => LocalDetail.SootGrass,
            TerrainType.CoalMine when sample < 0.58f => sample < 0.33f ? LocalDetail.RustSeam : LocalDetail.PitSplinters,
            TerrainType.StoneCircles when sample < (sheltered ? 0.51f : 0.28f) => LocalDetail.Crowberry,
            _ => null,
        };
    }
}
