using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Presentation;

namespace EternalWars.Core.Tests.Domain;

/// <summary>
/// The nature catalog and the look it gives the scenery (ADR-554): every model made for several grounds and there on disk, every dressed row
/// drawn on each of its grounds, the same piece looking the same every time, each model within a tenth of its size and turned at random (one
/// made to be seen from the front within 45° of the way it lies, one larger than a tile along its footprint), woods mixed by stands.
/// </summary>
public class SceneryArtTests
{
    private static readonly SceneryArt Art = SceneryArt.Default;

    private static MapObjectDefinition Row(string id) => MapObjectCatalog.Default.Get(id);

    private static IReadOnlyList<DressedModel> Dress(AdventureMap map, string id, int x, int y, Orientation orientation = default)
    {
        var definition = Row(id);
        return SceneryDressing.Of(map, definition, new MapPosition(x, y), definition.Footprint.Oriented(orientation), orientation);
    }

    [Fact]
    public void EveryModel_SuitsTwoGroundsOrMore_AndItsFileIsThere()
    {
        Assert.NotEmpty(Art.Models);
        var root = Root();
        Assert.All(Art.Models, m =>
        {
            Assert.True(m.Terrains.Count >= 2, $"{m.Model} suits {m.Terrains.Count} ground");
            Assert.True(File.Exists(Path.Combine(root, "src/Godot/EternalWars.Godot.Assets/models", m.Folder, m.Model + ".glb")), $"{m.Model}.glb is missing");
        });
    }

    [Fact]
    public void EveryRowOfItsOwn_IsARow_AndEveryDressedRow_IsDrawnOnEachOfItsGrounds()
    {
        Assert.All(Art.Models.Where(m => m.Row is not null), m => Assert.True(MapObjectCatalog.Default.TryGet(m.Row!, out _), m.Row));
        foreach (var definition in MapObjectCatalog.Default.OfKind(MapObjectKind.Scenery).Where(d => SceneryDressing.Dresses(d)))
        {
            foreach (var terrain in definition.Terrains)
            {
                var map = new AdventureMap(12, 12, fill: terrain);
                Assert.True(SceneryDressing.Of(map, definition, new MapPosition(3, 3), definition.Footprint, default).Count > 0, $"{definition.Id} on {terrain}");
            }
        }
    }

    [Fact]
    public void APiece_LooksTheSameEveryTime_EachModelWithinATenthOfItsSize()
    {
        var map = new AdventureMap(20, 20, fill: TerrainType.ForestFloor);

        var first = Dress(map, "scenery.forest.large", 4, 4);
        Assert.Equal(first, Dress(map, "scenery.forest.large", 4, 4));
        Assert.NotEqual(first, Dress(map, "scenery.forest.large", 9, 4));
        Assert.True(first.Count >= Row("scenery.forest.large").Footprint.OccupiedCells.Count); // a tree a cell, and more where four meet
        Assert.All(first.Where(m => m.Model.Role == SceneryRole.Tree), m => Assert.InRange(m.Size, 0.85f * 0.9f, 1.1f));

        var mushrooms = Enumerable.Range(0, 40).SelectMany(i => Dress(map, "scenery.mushrooms.small", i % 20, i / 20)).ToList();
        Assert.All(mushrooms, m => Assert.InRange(m.Size, 1 - SceneryDressing.SizeJitter, 1 + SceneryDressing.SizeJitter));
        Assert.True(mushrooms.Select(m => m.Size).Distinct().Count() > 20);
        Assert.True(mushrooms.Select(m => (int)(m.Turn * 8)).Distinct().Count() >= 6, "turned every way");
    }

    [Fact]
    public void AFrontFacingModel_TurnsWithin45Degrees_OfTheWayItsPieceLies()
    {
        var map = new AdventureMap(30, 30, fill: TerrainType.Highlands);
        var front = Art.Models.First(m => m.Row is not null && m.Facing == SceneryFacing.Front && Row(m.Row).Footprint.OccupiedCells.Count == 1);

        foreach (var turns in new[] { 0, 1, 3 })
        {
            var drawn = Enumerable.Range(0, 60).Select(i => Assert.Single(Dress(map, front.Row!, i % 30, i / 30, new Orientation(turns)))).ToList();
            Assert.All(drawn, d => Assert.True(Off(d.Turn, turns / 4f) <= SceneryDressing.FrontJitter + 1e-4f, $"{d.Turn} for {turns}"));
            Assert.True(drawn.Max(d => Off(d.Turn, turns / 4f)) > SceneryDressing.FrontJitter / 2, "not all the same way");
        }
    }

    [Fact]
    public void AModelLargerThanATile_LiesAlongItsFootprint()
    {
        var map = new AdventureMap(40, 40, fill: TerrainType.Sand);
        var whale = Enumerable.Range(0, 30).Select(i => Assert.Single(Dress(map, "scenery.skeleton.leviathan", i, 5))).ToList();
        Assert.All(whale, d => Assert.True(Math.Min(Off(d.Turn, 0), Off(d.Turn, 0.5f)) <= SceneryDressing.LyingJitter + 1e-4f, $"{d.Turn}"));
        Assert.Contains(whale, d => Off(d.Turn, 0.5f) < 0.1f); // end for end now and then
        Assert.All(whale, d => Assert.Equal((2f, 1f), (d.X, d.Y))); // the middle of its 5 × 3 footprint

        var grass = new AdventureMap(40, 40, fill: TerrainType.Grass);
        var cottage = Enumerable.Range(0, 30).Select(i => Assert.Single(Dress(grass, "scenery.hamlet.hearth-cottage", i, 5, new Orientation(1)))).ToList();
        Assert.All(cottage, d => Assert.True(Off(d.Turn, 0.25f) <= SceneryDressing.LyingJitter + 1e-4f, $"{d.Turn}")); // faces the way it was set
    }

    [Fact]
    public void Woods_AreMostlyTheirStandsSpecies_YetMixed()
    {
        var map = new AdventureMap(SceneryDressing.StandTiles * 2, SceneryDressing.StandTiles, fill: TerrainType.Grass);
        var trees = Enumerable.Range(0, SceneryDressing.StandTiles * SceneryDressing.StandTiles)
            .Select(i => Dress(map, "scenery.tree.small", i % SceneryDressing.StandTiles, i / SceneryDressing.StandTiles)
                .First(m => m.Model.Role == SceneryRole.Tree).Model.Model)
            .ToList();
        var counts = trees.GroupBy(t => t).Select(g => g.Count()).OrderDescending().ToList();

        Assert.True(counts[0] * 10 >= trees.Count * 4, $"the stand's first species: {counts[0]} of {trees.Count}");
        Assert.True(counts.Count >= 3, $"{counts.Count} species");
    }

    [Fact]
    public void APineRow_DrawsConifersWhereThereAreAny_ElseOtherTrees()
    {
        foreach (var terrain in Row("scenery.tree.pine-1").Terrains)
        {
            var map = new AdventureMap(10, 10, fill: terrain);
            var drawn = Dress(map, "scenery.tree.pine-1", 3, 3).First(m => m.Model.Role == SceneryRole.Tree).Model;
            Assert.Equal(Art.Dressing(SceneryArt.Pine, terrain).Count > 0, drawn.Dresses.Contains(SceneryArt.Pine));
        }
    }

    [Fact]
    public void TheCatalog_RefusesAModelForOneGround_AnUnknownRow_AnUnknownDressWord_AndAModelListedTwice()
    {
        var header = string.Join(",", SceneryArt.Columns);
        var scenery = MapObjectCatalog.Default.OfKind(MapObjectKind.Scenery);

        Assert.Throws<FormatException>(() => SceneryArt.Parse($"{header}\ntree_x,tree,,tree,grass,,10,,,\n", scenery));
        Assert.Throws<FormatException>(() => SceneryArt.Parse($"{header}\nobstacle_x,obstacle,scenery.rock.nothing,,,,10,,,\n", scenery));
        Assert.Throws<FormatException>(() => SceneryArt.Parse($"{header}\ntree_x,tree,,tree,grass; dirt,,10,,,\ntree_x,tree,,tree,grass; dirt,,10,,,\n", scenery));
        Assert.Throws<FormatException>(() => SceneryArt.Parse($"{header}\ntree_x,tree,,tree,grass; dirt,,10,-1,,\n", scenery));
        Assert.Throws<FormatException>(() => SceneryArt.Parse($"{header}\ntree_x,tree,,tre,grass; dirt,,10,,,\n", scenery));
        Assert.Throws<FormatException>(() => SceneryArt.Parse($"{header}\nclutter_x,clutter,,bones,grass; dirt,,10,,,\n", scenery));
        Assert.Equal(0.5f, SceneryArt.Parse($"{header}\ntree_x,tree,,tree,grass; dirt,,10,0.5,,\n", scenery).Models[0].Scale);
    }

    /// <summary>
    /// A model of shallow water stands by its waterline (ADR-561), and the catalog's stones are clutter of every ground they suit that stays
    /// still in the wind; a seat the table does not know is refused.
    /// </summary>
    [Fact]
    public void TheCatalog_ReadsASeat_AndStonyClutter_ItsWaterPiecesStandByTheirWaterline()
    {
        var header = string.Join(",", SceneryArt.Columns);
        var scenery = MapObjectCatalog.Default.OfKind(MapObjectKind.Scenery);

        Assert.Equal(ScenerySeat.Waterline, SceneryArt.Parse($"{header}\ntree_x,tree,,tree,swamp; shallow-water,,10,,waterline,\n", scenery).Models[0].Seat);
        Assert.Equal(ScenerySeat.Ground, SceneryArt.Parse($"{header}\ntree_x,tree,,tree,swamp; shallow-water,,10,,,\n", scenery).Models[0].Seat);
        Assert.Throws<FormatException>(() => SceneryArt.Parse($"{header}\ntree_x,tree,,tree,swamp; shallow-water,,10,,afloat,\n", scenery));
        Assert.Throws<FormatException>(() => SceneryArt.Parse($"{header}\nclutter_x,clutter,,reed,swamp; shallow-water,,10,,waterline,\n", scenery));
        Assert.False(SceneryArt.Parse($"{header}\nclutter_x,clutter,,pebbles,tundra; snow,,10,,,\n", scenery).Models[0].Sways);

        var water = Art.Models.Where(m => m.Row?.StartsWith("scenery.backwater.", StringComparison.Ordinal) == true).ToList();
        Assert.NotEmpty(water);
        Assert.All(water, m => Assert.Equal(ScenerySeat.Waterline, m.Seat));
        Assert.All(Art.Models.Where(m => m.Seat == ScenerySeat.Waterline), m => Assert.Contains(TerrainType.ShallowWater, m.Terrains));
        Assert.True(Art.Dressing(SceneryArt.Pebbles, TerrainType.Tundra).Count >= 8);
    }

    /// <summary>
    /// A catalog clutter piece is drawn as its ground's tufts, flowers, reeds or stones (ADR-561, ADR-562), so each ground it lists draws one of
    /// those kinds: a desert poppy or a corpse fungus listed for ground without flowers would never show.
    /// </summary>
    [Fact]
    public void EveryCatalogClutterPiece_IsDrawnOnEachGroundItLists()
    {
        var kinds = new Dictionary<string, ClutterKind>
        {
            [SceneryArt.Tuft] = ClutterKind.Tuft, [SceneryArt.Flower] = ClutterKind.Flower, [SceneryArt.Reed] = ClutterKind.Reed,
            [SceneryArt.Pebbles] = ClutterKind.Pebbles,
        };
        var missing = Art.Models.Where(m => m.Role == SceneryRole.Clutter)
            .SelectMany(m => m.Terrains.Where(t =>
                GroundClutter.Look(t) is not { } look || !m.Dresses.Any(d => kinds.TryGetValue(d, out var k) && look.Kinds.Any(c => c.Kind == k)))
                .Select(t => $"{m.Model} on {t}"))
            .ToList();

        Assert.True(missing.Count == 0, string.Join(", ", missing));
    }

    /// <summary>How far apart two turns are, either way round, in turns.</summary>
    private static float Off(float turn, float from)
    {
        var d = Math.Abs(turn - from) % 1f;
        return Math.Min(d, 1 - d);
    }

    private static string Root()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "EternalWars.sln")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("EternalWars.sln not found above the test output.");
    }
}
