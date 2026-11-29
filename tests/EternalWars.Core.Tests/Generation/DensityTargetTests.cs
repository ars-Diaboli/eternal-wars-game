using EternalWars.Core.Data.Templates;
using EternalWars.Core.Generation;

namespace EternalWars.Core.Tests.Generation;

/// <summary>The density target (ADR-422): what each zone's measures should average, and the shipped templates by density.</summary>
public class DensityTargetTests
{
    [Fact]
    public void TheTarget_IsByZoneTypeObstaclesAndMonsters()
    {
        Assert.Equal(new TargetRange(25, 35), DensityTarget.Scenery(ObstacleDensity.Sparse));
        Assert.Equal(new TargetRange(65, 80), DensityTarget.Scenery(ObstacleDensity.Dense));
        Assert.Null(DensityTarget.Scenery(ObstacleDensity.None));

        Assert.Equal(new TargetRange(2, 4), DensityTarget.Objects(ZoneType.PlayerStart, ObstacleDensity.Sparse));
        Assert.Equal(new TargetRange(3, 5), DensityTarget.Objects(ZoneType.AiStart, ObstacleDensity.Normal));
        Assert.Equal(new TargetRange(3, 5), DensityTarget.Objects(ZoneType.Treasure, ObstacleDensity.Sparse));
        Assert.Equal(new TargetRange(4, 7), DensityTarget.Objects(ZoneType.Treasure, ObstacleDensity.Dense));
        Assert.Null(DensityTarget.Objects(ZoneType.Junction, ObstacleDensity.Sparse)); // a crossing: its scenery only

        Assert.Equal(new TargetRange(1, 2), DensityTarget.Guards(ZoneType.Treasure, ObstacleDensity.Sparse, MonsterStrength.Weak));
        Assert.Equal(new TargetRange(1, 2.5), DensityTarget.Guards(ZoneType.Treasure, ObstacleDensity.Normal, MonsterStrength.Strong));
        Assert.Null(DensityTarget.Guards(ZoneType.Treasure, ObstacleDensity.Sparse, MonsterStrength.None));
        Assert.Null(DensityTarget.Guards(ZoneType.PlayerStart, ObstacleDensity.Sparse, MonsterStrength.Weak));

        Assert.Equal(new TargetRange(0, 6), DensityTarget.Walk(ZoneType.PlayerStart, ObstacleDensity.Sparse));
        Assert.Equal(new TargetRange(0, 4), DensityTarget.Walk(ZoneType.Treasure, ObstacleDensity.Normal));
        Assert.Null(DensityTarget.Walk(ZoneType.Junction, ObstacleDensity.Dense));
    }

    private static ZoneDensitySpread Measured(string zone, double scenery, double objects, double guards, double? walk)
    {
        static Spread Of(double v) => new(v, v, v);
        return new ZoneDensitySpread(
            zone, 4, Of(1000), Of(60), Of(scenery), Of(50), Of(objects * 10), Of(objects), Of(2), Of(guards * 10), Of(guards), Of(walk ?? 0), walk is null ? 0 : 4);
    }

    [Fact]
    public void Check_ListsEveryMeanOffItsTarget_AndSkipsTheWholeMapAndWhatAZoneHasNoTargetFor()
    {
        var template = new MapTemplate
        {
            Name = "t",
            Zones =
            [
                new TemplateZone { Id = "start", Type = ZoneType.PlayerStart, Owner = 0, Monsters = MonsterStrength.None },
                new TemplateZone { Id = "rich", Type = ZoneType.Treasure, Monsters = MonsterStrength.Average },
                new TemplateZone { Id = "cross", Type = ZoneType.Junction },
            ],
        };

        var misses = DensityTarget.Check(template,
        [
            Measured("start", 30, 2.5, 0, 5.5), // on target; a start zone's guards are not held to one
            Measured("rich", 40, 2.9, 1.2, 6.2), // scenery, objects and walk off
            Measured("cross", 30, 0.3, 0.1, 12), // a junction: its scenery only
            Measured(MapDensity.MapName, 0, 0, 0, 0),
        ]);

        Assert.Equal(
            [("rich", DensityMeasure.Scenery), ("rich", DensityMeasure.Objects), ("rich", DensityMeasure.Walk)],
            misses.Select(m => (m.Zone, m.Measure)));
        Assert.Equal("rich: objects per 100 tiles 2.9, the target 3–5", misses[1].ToString());
        Assert.Equal("at most 6", new TargetRange(0, 6).ToString());
    }

    [Fact]
    public void AZoneCalledMap_IsCheckedOnce_AndTheWholeMapsRowAfterItIsNot()
    {
        var template = new MapTemplate
        {
            Name = "t",
            Zones = [new TemplateZone { Id = MapDensity.MapName, Type = ZoneType.Treasure, Monsters = MonsterStrength.Average }],
        };

        // As MapDensity.SpreadAndTotal lists them: the zones, then the whole map's row under the same name.
        var misses = DensityTarget.Check(template, [Measured(MapDensity.MapName, 30, 4, 1.5, 3), Measured(MapDensity.MapName, 50, 2.5, 0.4, 3)]);
        Assert.Empty(misses);

        misses = DensityTarget.Check(template, [Measured(MapDensity.MapName, 50, 2.5, 0.4, 3), Measured(MapDensity.MapName, 30, 4, 1.5, 3)]);
        Assert.Equal([DensityMeasure.Scenery, DensityMeasure.Objects, DensityMeasure.Guards], misses.Select(m => m.Measure));
    }

    [Fact]
    public void EveryShippedTemplate_GivesItsTreasureByDensity()
    {
        foreach (var template in BuiltInTemplates.All)
        {
            Assert.Equal(MapTemplate.CurrentFormatVersion, template.FormatVersion);
            Assert.All(template.Zones.SelectMany(z => z.Treasure), band => Assert.True(band is { Count: null, Density: >= 1 }, $"{template.Name}: {band}"));
        }
    }

    /// <summary>A short check of one shipped template on the target; <c>sim maps</c> checks every one over 20 maps in CI.</summary>
    [Fact]
    public void TheDuel_IsOnTheDensityTarget()
    {
        var duel = BuiltInTemplates.Find("duel")!;
        var maps = Enumerable.Range(1, 6).Select(seed => MapDensity.Measure(TemplateBatch.Generate(duel, 96, (ulong)seed).Generation.Map)).ToList();

        Assert.Empty(DensityTarget.Check(duel, MapDensity.Spread(maps)));
    }
}
