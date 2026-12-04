using EternalWars.Core.Data.Content;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Players;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Events;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Domain;

public class TerrainAndRoadTests
{
    [Theory]
    [InlineData(TerrainType.Grass, null, 125)]
    [InlineData(TerrainType.Grass, TownIds.Haven, 100)]
    [InlineData(TerrainType.Grass, TownIds.Sylvan, 100)]
    [InlineData(TerrainType.Dirt, TownIds.Haven, 150)] // dirt is nobody's
    [InlineData(TerrainType.Rough, TownIds.Stronghold, 100)]
    [InlineData(TerrainType.Wasteland, TownIds.Stronghold, 100)]
    [InlineData(TerrainType.Wasteland, TownIds.Necropolis, 150)]
    [InlineData(TerrainType.CursedLands, TownIds.Necropolis, 100)]
    [InlineData(TerrainType.Snow, TownIds.Academy, 100)]
    [InlineData(TerrainType.Ice, TownIds.Academy, 100)]
    [InlineData(TerrainType.Ice, null, 175)]
    [InlineData(TerrainType.ShallowWater, TownIds.SwampBestiary, 100)]
    [InlineData(TerrainType.Swamp, TownIds.Haven, 200)]
    [InlineData(TerrainType.Lava, TownIds.Inferno, 100)]
    [InlineData(TerrainType.Sand, TownIds.Stronghold, 125)] // desert has no native town
    [InlineData(TerrainType.RockyGround, TownIds.DragonUtopia, 100)]
    [InlineData(TerrainType.Tundra, TownIds.Academy, 150)] // the three cold and mining grounds have no native town (ADR-473)
    [InlineData(TerrainType.StoneCircles, null, 150)]
    [InlineData(TerrainType.CoalMine, TownIds.Inferno, 150)]
    public void TerrainCatalog_ChargesNonNativesThePenalty_AndNativesTheBaseCost(TerrainType terrain, string? armyTown, int expected)
    {
        Assert.Equal(expected, TerrainCatalog.Default.MovementCost(terrain, armyTown is null ? (TownTypeId?)null : new TownTypeId(armyTown)));
    }

    [Fact]
    public void TerrainCatalog_CoversEveryTerrainAndRejectsInconsistentDefinitions()
    {
        Assert.All(Enum.GetValues<TerrainType>(), t => Assert.NotNull(TerrainCatalog.Default.Get(t)));
        Assert.False(TerrainCatalog.Default.IsPassable(TerrainType.Water));
        Assert.False(TerrainCatalog.Default.IsPassable(TerrainType.Rock));
        Assert.True(TerrainCatalog.Default.IsPassable(TerrainType.ShallowWater));
        Assert.Throws<FormatException>(() => new TerrainCatalog([new(TerrainType.Grass, TerrainClass.Passable, 90, [])]));
        Assert.Throws<FormatException>(() => new TerrainCatalog([new(TerrainType.Water, TerrainClass.Impassable, 0, [TownIds.Haven])]));
        Assert.Throws<ArgumentException>(() => new TerrainCatalog([new(TerrainType.Grass, TerrainClass.Passable, 100, [])]));
    }

    [Fact]
    public void TerrainRules_CanBeOverriddenFromJson()
    {
        var overrides = TerrainDefinitionSerializer.Deserialize("""
            [ { "terrain": "Rough", "class": "Passable", "cost": 140 } ]
            """);
        var terrains = TerrainCatalog.Default.With(overrides);
        var state = new GameState(
            new AdventureMap(3, 1, fill: TerrainType.Rough),
            [new Player(Blue, "Blue", true)],
            [new Hero(A, "Alpha", Blue, new MapPosition(0, 0))],
            content: new ContentCatalogs(terrains: terrains));
        var session = Start(state);

        session.Step(A, Direction.East);

        Assert.Equal(1500 - 140, state.GetHero(A).MovementPoints);
        var roundTrip = TerrainDefinitionSerializer.Deserialize(TerrainDefinitionSerializer.Serialize(TerrainCatalog.Default.All));
        Assert.Equal([TownIds.Stronghold], roundTrip.Single(d => d.Terrain == TerrainType.Wasteland).NativeTowns);
    }

    [Fact]
    public void Lava_PenalisesArmiesThatAreNotNative()
    {
        var session = Start(Create("Al..", "...B"));

        session.Step(A, Direction.East);  // leaving grass: 100 (the default army is Haven, native to grass)
        session.Step(A, Direction.East);  // leaving lava: 150 (not native)

        Assert.Equal(1500 - 100 - 150, session.State.GetHero(A).MovementPoints);
    }

    [Fact]
    public void Road_CostAppliesOnlyFromRoadToRoad()
    {
        var state = Create("A....", "....B");
        Road(state, 0, 1, 2, RoadType.Gravel);
        var session = Start(state);
        var hero = state.GetHero(A);

        session.Step(A, Direction.East); // grass -> road: pays grass 100
        session.Step(A, Direction.East); // road -> road: gravel 65
        session.Step(A, Direction.East); // road -> grass: pays the terrain under the road, 100

        Assert.Equal(1500 - 100 - 65 - 100, hero.MovementPoints);
    }

    [Fact]
    public void PathFinder_PrefersRoadDetour()
    {
        var state = Create(
            "A.....",
            "......",
            ".....B");
        Road(state, 1, 0, 5);
        var session = Start(state);

        var path = session.Movement.FindPath(A, new MapPosition(5, 0))!;

        // Diagonal onto the road (141), 3 road steps (3 × 50), diagonal off it (141) = 432 < 500 straight.
        Assert.Equal(141 + 150 + 141, path.TotalCost);
        Assert.Contains(path.Steps, s => s.Position.Y == 1);
    }

    [Fact]
    public void Editor_PaintsAndErasesRoadsWithUndo()
    {
        var editor = TestEditor.Blank(10, 8);
        var painted = new List<RoadsPainted>();
        editor.Events.Subscribe<RoadsPainted>(painted.Add);

        Assert.Equal(9, editor.Terrain.PaintRoad(new MapPosition(4, 4), RoadType.Cobblestone, radius: 1));
        Assert.Equal(1, editor.Terrain.PaintRoad(new MapPosition(4, 4), RoadType.None));
        editor.Undo();
        editor.Undo();

        Assert.False(editor.Scenario.Map.HasRoads);
        Assert.Equal(4, painted.Count);
    }

    [Fact]
    public void Validator_WarnsAboutRoadsOnImpassableTerrain()
    {
        var editor = TestEditor.Blank(10, 8);
        editor.Terrain.Paint(new MapPosition(5, 5), TerrainType.Water);
        editor.Terrain.PaintRoad(new MapPosition(5, 5), RoadType.Dirt);

        Assert.Contains(MapValidator.Validate(editor.Scenario), i => i.Message.Contains("Road on impassable"));
    }
}
