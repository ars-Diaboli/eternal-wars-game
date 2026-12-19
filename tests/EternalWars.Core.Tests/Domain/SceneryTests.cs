using EternalWars.Core.Data.Templates;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Generation;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Domain;

/// <summary>Scenery (ADR-079, MAP-25): blocking decoration from <c>scenery.csv</c>, several sizes per kind, walls as 1×N pieces.</summary>
public class SceneryTests
{
    [Fact]
    public void DressingComesFromTheCatalogEvenForCustomIds()
    {
        var rows = SceneryTable.Parse("id,name,footprint,dressing\ncustom,Trees,B,Wood\nscenery.tree.test,Grass,B,Tussock");
        Assert.Equal(SceneryTreatment.Wood, rows[0].Dressing);
        Assert.Equal(SceneryTreatment.Tussock, rows[1].Dressing);
    }

    private static IReadOnlyList<MapObjectDefinition> All => MapObjectCatalog.Default.OfKind(MapObjectKind.Scenery).ToList();

    private static string KindOf(MapObjectDefinition d) => d.Id.Split('.')[1];

    [Fact]
    public void TheTable_HasItsColumns_EveryKindInSeveralSizes_AndNoEntrances()
    {
        Assert.Equal(SceneryTable.Columns, CsvTable.Parse(SceneryTable.EmbeddedTable(), "Scenery", []).Header);
        string[] kinds =
        [
            "rock", "tree", "dead-tree", "pond", "bush", "mushrooms", "flowers", "fissure", "mound", "ruins", "bones", "wall",
            "mountain", "forest", "lake", "crater", "volcano", "ice-ridge", "dune", "pillars", "mire", // the large kinds (ADR-416)
        ];
        // The nature obstacles (ADR-554): each row is one model of its own, its footprint one cell (the fallen tree two) or its model's outline:
        // the giant skeletons, the hamlet's buildings, the set pieces of shallow water and the tundra (ADR-561), of the thin grounds (ADR-562)
        // and of the ridges and red rock (ADR-564), from one cell to twelve.
        string[] obstacles =
        [
            "outcrop", "cactus", "marsh", "thicket", "relic", "deadwood", "skeleton", "hamlet", "farmyard", "backwater", "tor", "treeline",
            "scrub", "shore", "blight", "graveyard", "butte",
        ];
        Assert.Equal(kinds.Concat(obstacles).Order(StringComparer.Ordinal), All.Select(KindOf).Distinct().Order(StringComparer.Ordinal));
        Assert.All(kinds, kind => Assert.True(All.Where(d => KindOf(d) == kind).Select(d => d.Footprint.OccupiedCells.Count).Distinct().Count() >= 2, kind));
        Assert.All(All, d =>
        {
            Assert.False(d.Footprint.HasVisit);
            Assert.All(d.Footprint.OccupiedCells, c => Assert.Equal(FootprintCell.Blocked, c.Cell));
            Assert.NotEmpty(d.Terrains);
            Assert.All(d.Terrains, t => Assert.True(TerrainCatalog.Default.IsPassable(t), $"{d.Id} on {t}"));
        });
    }

    [Fact]
    public void NamedVariants_KeepTheBaseFootprintAndCoverEachWalkableGround()
    {
        var rows = All.ToDictionary(d => d.Id, StringComparer.Ordinal);
        var map = Create("A......B").Map;
        var at = new MapPosition(1, 0, 0);
        foreach (var variant in SceneryVariants.All)
        {
            var named = rows[variant.Definition.Id];
            Assert.Equal(rows[variant.Row].Footprint.Rows, named.Footprint.Rows);
            Assert.Equal(variant.Model, SceneryVariants.Select(map, named, at, named.Footprint));
            Assert.False(string.IsNullOrWhiteSpace(named.Name));
        }

        foreach (var terrain in Enum.GetValues<TerrainType>().Where(t => TerrainCatalog.Default.IsPassable(t)))
        {
            var pieces = SceneryVariants.All.Where(v => v.Definition.Terrains.Contains(terrain) && KindOf(v.Definition) != "wall");
            Assert.True(pieces.Select(v => v.Model).Distinct().Count() >= 25, terrain.ToString());
        }
    }

    [Fact]
    public void RegionalLandmarks_CoverTheSixGroundsAndEveryPassableGroundHasStones()
    {
        var landmarks = SceneryVariants.All.Where(v => v.Model.StartsWith("scenery_landmark_", StringComparison.Ordinal)).ToList();
        foreach (var ground in new[] { TerrainType.Ice, TerrainType.Lava, TerrainType.Subterranean, TerrainType.CoalMine, TerrainType.StoneCircles, TerrainType.Snow })
        {
            var local = landmarks.Where(v => v.Definition.Terrains.Count == 1 && v.Definition.Terrains.Contains(ground)
                && v.Definition.Footprint.OccupiedCells.Count >= 4);
            Assert.True(local.Select(v => v.Model).Distinct().Count() >= 25, ground.ToString());
        }

        foreach (var ground in Enum.GetValues<TerrainType>().Where(t => TerrainCatalog.Default.IsPassable(t)))
        {
            foreach (var size in new[] { "small", "medium", "large" })
            {
                Assert.Contains(landmarks, v => v.Row == $"scenery.rock.{size}" && v.Definition.Terrains.Contains(ground));
            }
        }
    }

    [Fact]
    public void ExistingScenery_UsesStableLocalArtWithoutChangingTheRow()
    {
        var map = Create("A......B", "........", "........").Map;
        var ruin = All.Single(d => d.Id == "scenery.ruins.small");
        var at = new MapPosition(2, 0, 0);
        var model = SceneryVariants.Select(map, ruin, at, ruin.Footprint);
        Assert.Contains(SceneryVariants.All, v => v.Model == model && v.Row == ruin.Id && v.Definition.Terrains.Contains(TerrainType.Grass));
        Assert.Equal(model, SceneryVariants.Select(map, ruin, at, ruin.Footprint));
    }

    [Fact]
    public void TheLargeKinds_AreShapesNotBoxes_LargeEnoughForTheFillersFirstPass()
    {
        string[] large = ["mountain", "forest", "lake", "crater", "volcano", "ice-ridge", "dune", "pillars", "mire"];

        Assert.All(All.Where(d => large.Contains(KindOf(d))), d =>
        {
            Assert.True(d.Footprint.OccupiedCells.Count < d.Footprint.Width * d.Footprint.Height, $"{d.Id} is a box");
            Assert.True(d.Footprint.OccupiedCells.Count >= ObstacleFiller.LargePiece, d.Id);
        });
        Assert.Contains(All, d => KindOf(d) == "mountain" && d.Footprint is { Width: 6, Height: 4 });
        Assert.Equal([TerrainType.Lava], All.Where(d => KindOf(d) == "volcano").SelectMany(d => d.Terrains).Distinct());
    }

    [Fact]
    public void Walls_AreStraightPieces_Horizontal_Vertical_AndDiagonal()
    {
        var walls = All.Where(d => KindOf(d) == "wall").ToList();
        Assert.Contains(walls, d => d.Footprint.Height == 1 && d.Footprint.Width >= 2);
        Assert.Contains(walls, d => d.Footprint.Width == 1 && d.Footprint.Height >= 2);
        Assert.Contains(walls, d => d.Footprint.Rows.SequenceEqual(["B.", ".B"]));
        Assert.Contains(walls, d => d.Footprint.Rows.SequenceEqual([".B", "B."]));
        Assert.All(walls, d => Assert.Equal(Math.Max(d.Footprint.Width, d.Footprint.Height), d.Footprint.OccupiedCells.Count)); // 1 × N
        Assert.Throws<FormatException>(() => Footprint.Obstacle(["BV"]));
        Assert.Throws<FormatException>(() => Footprint.Obstacle([".."]));
    }

    [Fact]
    public void Scenery_BlocksEveryCell()
    {
        var state = Create(".........", ".........", "...A.....", ".........", "C.......B");
        Add<Scenery>(state, "scenery.wall.d2", 3, 0); // (3, 0) and (4, 1)
        var session = Start(state);

        Assert.Equal(MoveResult.Blocked, session.Step(A, Direction.NorthEast));
        Assert.Equal(MoveResult.Moved, session.Step(A, Direction.North)); // (3, 1) is the free corner
        Assert.Equal(MoveResult.Blocked, session.Step(A, Direction.North));
    }

    [Fact]
    public void Scenery_IsInTheMapFormat_AndTheEditorPlacesIt()
    {
        var editor = TestEditor.Blank(12, 10);
        Assert.Equal(EditResult.Ok, editor.Objects.Place("scenery.pond.medium", new(2, 2), out _));
        Assert.DoesNotContain(MapValidator.Validate(editor.Scenario), i => i.Severity == IssueSeverity.Error);

        var json = TestFormat.Save(editor.Scenario);
        var restored = TestFormat.Load(json);
        Assert.Contains("\"kind\": \"scenery\"", json, StringComparison.Ordinal);
        Assert.Equal("scenery.pond.medium", Assert.Single(restored.ObjectsOf<Scenery>()).Definition.Id);
    }

    [Fact]
    public void TheGenerator_FillsTheGroundWithScenery_ForItsTerrain_TheSameForTheSameSeed()
    {
        var template = BuiltInTemplates.All[0];
        var map = MapGenerator.Generate(template, 72, 3);
        var scenery = map.Objects.OfType<Scenery>().ToList();

        Assert.NotEmpty(scenery);
        Assert.All(scenery, s => Assert.All(s.OccupiedCells(), c => Assert.NotEqual(TerrainPainter.WallTerrain, map.Map.GetTerrain(c.Position))));
        Assert.Contains(scenery, s => s.Definition.Id != SceneryPlacer.Fallback);
        Assert.Contains(scenery, s => s.Definition.Footprint.OccupiedCells.Count > 1);
        Assert.Equal(scenery.Select(s => (s.Definition.Id, s.Position)), MapGenerator.Generate(template, 72, 3).Objects.OfType<Scenery>().Select(s => (s.Definition.Id, s.Position)));
    }

    [Theory]
    [InlineData(TerrainType.ForestFloor, "tree", "forest")]
    [InlineData(TerrainType.Highlands, "rock", "mountain")]
    [InlineData(TerrainType.Wasteland, "dead-tree", "crater")]
    public void TheGenerator_FillsAZone_MostlyWithItsTerrainsOwnScenery(TerrainType terrain, string kind, string large)
    {
        var template = BuiltInTemplates.Find("duel")!;
        template = template with { Zones = [.. template.Zones.Select(z => z with { Terrains = [terrain] })] };
        // Settlement clusters can tie a small kind on one seed. Check each map's dominant kind,
        // then compare small-kind coverage across a fixed sample (ADR-416, ADR-661).
        var totals = new Dictionary<string, int>();
        for (ulong seed = 1; seed <= 3; seed++)
        {
            var tiles = MapGenerator.Generate(template, 96, seed).Objects.OfType<Scenery>()
                .GroupBy(s => SceneryPlacer.KindOf(s.Definition)).ToDictionary(g => g.Key, g => g.Sum(s => s.Definition.Footprint.OccupiedCells.Count));
            Assert.Contains(tiles.MaxBy(t => t.Value).Key, new[] { kind, large });
            Assert.True(tiles[kind] > 0 && tiles[large] > 0);
            foreach (var (name, count) in tiles)
            {
                totals[name] = totals.GetValueOrDefault(name) + count;
            }
        }

        Assert.True(totals[kind] > totals.Where(t => t.Key != large && t.Key != kind).Max(t => t.Value));
        Assert.True(SceneryPlacer.Weight(kind, terrain) > SceneryPlacer.Weight("wall", terrain));
    }
}
