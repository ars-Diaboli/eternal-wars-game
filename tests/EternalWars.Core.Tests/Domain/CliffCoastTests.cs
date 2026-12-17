using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;

namespace EternalWars.Core.Tests.Domain;

/// <summary>Cliff coasts (ADR-483): the shoreline above the water as a cliff's lip, the land level up to it, the bed deep under it.</summary>
public class CliffCoastTests
{
    private const int Grass = 8;

    /// <summary>Grass with deep water in columns 8 and up.</summary>
    private static AdventureMap Lake()
    {
        var map = new AdventureMap(16, 6);
        for (var y = 0; y < 6; y++)
        {
            for (var x = 8; x < 16; x++)
            {
                map.SetTerrain(new MapPosition(x, y), TerrainType.Water);
            }
        }

        return map;
    }

    [Fact]
    public void TheCliffMaterial_FollowsWaterShareAcrossTheFaceAndStopsAtTheBeach()
    {
        var map = Lake();
        ReliefShaper.FromTerrain(map, p => p.Y < 3 && map.GetTerrain(p) == TerrainType.Water);
        var coast = Assert.IsType<CliffCoast>(ShownRelief.Coast(map, 0));
        var lip = ReliefSurface.CoastProfile(coast, map, 7.5f, 0.5f);
        Assert.Equal(0.5f, lip.Water, 4);
        Assert.Equal(ShownRelief.At(map, 0, 8, 1) / ReliefLimits.StepsPerCell, lip.Lip, 4);
        Assert.True(lip.Lip > 0);
        Assert.True(ReliefSurface.CoastProfile(coast, map, 7.33f, 0.5f).Water < lip.Water);
        Assert.True(ReliefSurface.CoastProfile(coast, map, 7.67f, 0.5f).Water > lip.Water);
        Assert.Equal(0, ReliefSurface.CoastProfile(coast, map, 7.5f, 5).Lip);
        Assert.Equal(default, ReliefSurface.CoastProfile(coast, map, 1, 1));
    }

    [Fact]
    public void TheShoreline_MayRiseAboveTheWater_BesideDryGround_NotBesideOnlyRock()
    {
        var map = Lake();
        Assert.Equal((ReliefLimits.SeaLevel, ReliefLimits.WalkableMax), ReliefLimits.RangeAt(map, 0, 8, 3));

        map.SetTerrain(new MapPosition(7, 2), TerrainType.Rock);
        map.SetTerrain(new MapPosition(7, 3), TerrainType.Rock);
        Assert.Equal((ReliefLimits.SeaLevel, ReliefLimits.SeaLevel), ReliefLimits.RangeAt(map, 0, 8, 3));
    }

    [Fact]
    public void FromTerrain_GivesACliffCoast_TheLandsHeightToTheEdge_AndADeeperBed()
    {
        var (beach, cliff) = (Lake(), Lake());
        ReliefShaper.FromTerrain(beach);
        ReliefShaper.FromTerrain(cliff, p => cliff.GetTerrain(p) == TerrainType.Water);

        Assert.Equal(ReliefLimits.SeaLevel, beach.GetCorner(0, 8, 3));
        Assert.True(beach.GetCorner(0, 7, 3) < Grass); // the bank slopes down to the beach

        Assert.Equal(Grass, cliff.GetCorner(0, 8, 3)); // the lip, level with the land behind it
        Assert.Equal(Grass, cliff.GetCorner(0, 7, 3));
        Assert.Equal(beach.GetCorner(0, 9, 3) - ReliefShaper.BedSlope, cliff.GetCorner(0, 9, 3)); // the first bed a step deeper
    }

    [Fact]
    public void AnAreaReshape_KeepsTheCliffs_AsTheWholeLevelsDoes()
    {
        var (whole, area) = (Lake(), Lake());
        bool Cliffs(MapPosition p) => p.Y < 3 && whole.GetTerrain(p) == TerrainType.Water;
        ReliefShaper.FromTerrain(whole, Cliffs);
        ReliefShaper.FromTerrain(area, 0, CornerArea.Whole(area));
        ReliefShaper.FromTerrain(area, 0, new CornerArea(5, 0, 12, 6), Cliffs);

        for (var cy = 0; cy <= 6; cy++)
        {
            for (var cx = 5; cx <= 12; cx++)
            {
                Assert.Equal(whole.GetCorner(0, cx, cy), area.GetCorner(0, cx, cy));
            }
        }
    }

    [Fact]
    public void Levelling_LeavesTheShoreline_AsItIs()
    {
        var map = Lake();
        ReliefShaper.FromTerrain(map, p => map.GetTerrain(p) == TerrainType.Water && p.Y < 3);
        var (lip, beach) = (map.GetCorner(0, 8, 1), map.GetCorner(0, 8, 5));

        ReliefShaper.Level(map, [new MapPosition(6, 1), new MapPosition(7, 1), new MapPosition(6, 5), new MapPosition(7, 5)], new MapPosition(6, 3));

        Assert.Equal(lip, map.GetCorner(0, 8, 1));
        Assert.Equal(beach, map.GetCorner(0, 8, 5));
    }
}
