using EternalWars.Core.Data.Maps;
using EternalWars.Core.Domain.Artifacts;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Scenarios;
using EternalWars.Core.Domain.Towns;

namespace EternalWars.Core.Tests.Domain;

/// <summary>
/// Where the editor lets things lie (<see cref="PlacementRules"/>, ADR-250): the one fit check placing, the browser's ghost, pasting and moving
/// ask, each with its own differences as parameters, and the map's limits of Eyes and obelisks.
/// </summary>
public class PlacementRulesTests
{
    private static readonly BrowserCatalog Browser = new(MapObjectCatalog.Default, CreatureCatalog.Default, ArtifactCatalog.Default);

    private static readonly string[] Definitions =
        [BuiltInMapObjects.TreasureChest, BuiltInMapObjects.SubterraneanGate, BuiltInMapObjects.Obelisk, BuiltInMapObjects.TownId(TownIds.Haven)];

    [Fact]
    public void AnObjectCell_IsRefusedOffTheMap_OnAnObjectOrHero_AndAsAnEntranceOnImpassableGround()
    {
        var (editor, chest, hero) = World();
        var scenario = editor.Scenario;

        Assert.Equal(EditResult.OutOfBounds, PlacementRules.Fits(scenario, new MapPosition(-1, 0), FootprintCell.Blocked));
        Assert.Equal(EditResult.Overlaps, PlacementRules.Fits(scenario, chest.Position, FootprintCell.Blocked));
        Assert.Equal(EditResult.Overlaps, PlacementRules.Fits(scenario, hero.Position, FootprintCell.Blocked));
        Assert.Equal(EditResult.ImpassableTerrain, PlacementRules.Fits(scenario, Water, FootprintCell.Visit));
        Assert.Equal(EditResult.Ok, PlacementRules.Fits(scenario, Water, FootprintCell.Blocked)); // only an entrance needs passable ground
        Assert.Equal(EditResult.Ok, PlacementRules.Fits(scenario, new MapPosition(0, 0), FootprintCell.Visit));
    }

    [Fact]
    public void WhatMovesAlong_DoesNotStandInTheWay_AndPaintedGround_IsReadBeforeTheMaps()
    {
        var (editor, chest, hero) = World();
        var scenario = editor.Scenario;

        Assert.Equal(EditResult.Ok, PlacementRules.Fits(scenario, chest.Position, FootprintCell.Visit, moving: new HashSet<MapObject> { chest }));
        Assert.Equal(EditResult.Ok, PlacementRules.Fits(scenario, hero.Position, FootprintCell.Visit, movingHeroes: new HashSet<Hero> { hero }));
        Assert.Equal(EditResult.Overlaps, PlacementRules.Fits(scenario, chest.Position, FootprintCell.Visit, movingHeroes: new HashSet<Hero> { hero }));

        var grass = new Dictionary<MapPosition, TerrainType> { [Water] = TerrainType.Grass };
        var water = new Dictionary<MapPosition, TerrainType> { [new MapPosition(0, 0)] = TerrainType.Water };
        Assert.Equal(EditResult.Ok, PlacementRules.Fits(scenario, Water, FootprintCell.Visit, painted: grass));
        Assert.Equal(EditResult.ImpassableTerrain, PlacementRules.Fits(scenario, new MapPosition(0, 0), FootprintCell.Visit, painted: water));
    }

    [Fact]
    public void AHero_MayStandOnItsOwnTownsEntrance_NotOnAnothers()
    {
        var (editor, _, hero) = World();
        var scenario = editor.Scenario;
        var town = scenario.ObjectsOf<Town>().Single();
        var (own, other) = (town.Owner!.Value, scenario.Players.First(p => p.Id != town.Owner).Id);

        Assert.Equal(EditResult.Ok, PlacementRules.FitsHero(scenario, town.VisitPosition, own));
        Assert.Equal(EditResult.Overlaps, PlacementRules.FitsHero(scenario, town.VisitPosition, other));
        Assert.Equal(EditResult.Overlaps, PlacementRules.FitsHero(scenario, town.OccupiedCells().First(c => c.Cell == FootprintCell.Blocked).Position, own));
        Assert.Equal(EditResult.Overlaps, PlacementRules.FitsHero(scenario, hero.Position, own));
        Assert.Equal(EditResult.Ok, PlacementRules.FitsHero(scenario, hero.Position, own, movingHeroes: new HashSet<Hero> { hero }));
        Assert.Equal(EditResult.ImpassableTerrain, PlacementRules.FitsHero(scenario, Water, own));
        Assert.Equal(EditResult.OutOfBounds, PlacementRules.FitsHero(scenario, new MapPosition(0, 99), own));
    }

    [Fact]
    public void ObjectsFit_AsTheObjectEditorsOwnCheckHad_EveryWhere()
    {
        var (editor, _, _) = World();
        foreach (var id in Definitions)
        {
            var definition = MapObjectCatalog.Default.Get(id);
            foreach (var at in Around(editor.Scenario.Map))
            {
                var expected = FormerCanPlace(editor.Scenario, definition, at);
                Assert.Equal(expected, PlacementRules.Fits(editor.Scenario, definition, at));
                Assert.Equal(expected, editor.Objects.CanPlace(definition, at));
            }
        }
    }

    [Fact]
    public void HeroesFit_AsTheHeroEditorsOwnCheckHad_EveryWhere()
    {
        var (editor, _, _) = World();
        foreach (var player in editor.Scenario.Players)
        {
            foreach (var at in Around(editor.Scenario.Map))
            {
                Assert.Equal(FormerHeroFits(editor.Scenario, player.Id, at), PlacementRules.FitsHero(editor.Scenario, at, player.Id));
            }
        }
    }

    [Fact]
    public void TheBrowsersGhost_MarksTheCellsAndGivesTheResult_AsItsOwnCheckHad()
    {
        var (editor, _, _) = World();
        foreach (var id in Definitions)
        {
            var entry = Browser.Find(id)!;
            var definition = entry.Definition!;
            foreach (var at in Around(editor.Scenario.Map))
            {
                var check = editor.Placing.Check(entry, at);
                var cells = MapObject.Create(default, definition, at).OccupiedCells().ToList();
                var fits = cells.Select(c => FormerCellFits(editor.Scenario, c.Position, c.Cell)).ToList();
                var result = FormerCanPlace(editor.Scenario, definition, at) is var placed and not EditResult.Ok ? placed : editor.Objects.CheckLimit(definition);
                Assert.Equal(result, check.Result);
                Assert.Equal(
                    cells.Select((c, i) => new MoveCell(c.Position, fits[i] && (result == EditResult.Ok || !fits.All(f => f)))),
                    check.Cells);
            }
        }
    }

    [Fact]
    public void AMove_ChecksEachCell_AsTheMoversOwnCheckHad()
    {
        var (editor, chest, hero) = World();
        editor.Selecting.Set(SelectionItems.Of(chest.Id) with { Heroes = [hero.Id] });
        var moving = new HashSet<MapObject> { chest };
        var movingHeroes = new HashSet<Hero> { hero };
        for (var dx = -6; dx <= 6; dx++)
        {
            for (var dy = -6; dy <= 6; dy++)
            {
                var expected = chest.OccupiedCells().Select(c => (c.Position.Offset(dx, dy), FormerMovedCell(editor.Scenario, c.Position.Offset(dx, dy), c.Cell, moving, movingHeroes)))
                    .Append((hero.Position.Offset(dx, dy), FormerMovedHero(editor.Scenario, hero, hero.Position.Offset(dx, dy), moving, movingHeroes)))
                    .ToList();
                var check = editor.Selecting.CheckMove(dx, dy);

                Assert.Equal(expected.Select(e => new MoveCell(e.Item1, e.Item2 == EditResult.Ok)), check.Cells);
                Assert.Equal(expected.Select(e => e.Item2).FirstOrDefault(r => r != EditResult.Ok), check.Result);
            }
        }
    }

    [Fact]
    public void APaste_ChecksItsObjectsCells_OnTheGroundItLays()
    {
        var (editor, chest, _) = World();
        editor.Selecting.Set(editor.Selecting.In(new TileArea(chest.Position.X, chest.Position.Y, chest.Position.X, chest.Position.Y, 0)));
        var fragment = editor.Fragments.Copy()!;

        // The chest's own tile is grass in the fragment: pasted on the water, the ground comes along and the entrance stands on grass.
        Assert.Equal(EditResult.Ok, editor.Fragments.CheckPaste(fragment, Water).Result);
        Assert.Equal(EditResult.ImpassableTerrain, editor.Fragments.CheckPaste(fragment, Water, FragmentLayers.Objects).Result);
        Assert.Equal(EditResult.Overlaps, editor.Fragments.CheckPaste(fragment, chest.Position).Result);
        Assert.Equal(EditResult.OutOfBounds, editor.Fragments.CheckPaste(fragment, new MapPosition(-1, 0)).Result);
    }

    [Fact]
    public void TheLimits_CountWhatIsAddedWithWhatTheMapHolds_EyesByColour()
    {
        var editor = TestEditor.Blank(40, 10);
        var red = MapObjectCatalog.Default.Get(BuiltInMapObjects.ColouredId(BuiltInMapObjects.MagiEye, ObjectColour.Red));
        var green = MapObjectCatalog.Default.Get(BuiltInMapObjects.ColouredId(BuiltInMapObjects.MagiEye, ObjectColour.Green));
        var obelisk = MapObjectCatalog.Default.Get(BuiltInMapObjects.Obelisk);
        var chest = MapObjectCatalog.Default.Get(BuiltInMapObjects.TreasureChest);
        for (var i = 0; i < MagiWindow.MaxEyes - 1; i++)
        {
            Assert.Equal(EditResult.Ok, editor.Objects.Place(red.Id, new MapPosition(2 * i, 0), out _));
        }

        Assert.Equal(EditResult.Ok, PlacementRules.CheckLimits(editor.Scenario, [red, green, green, chest]));
        Assert.Equal(EditResult.TooManyEyes, PlacementRules.CheckLimits(editor.Scenario, [red, red]));
        Assert.Equal(EditResult.TooManyEyes, PlacementRules.CheckLimits(editor.Scenario, Enumerable.Repeat(green, MagiWindow.MaxEyes + 1)));
        Assert.Equal(EditResult.Ok, PlacementRules.CheckLimits(editor.Scenario, Enumerable.Repeat(obelisk, GrailRules.MaxObelisks)));
        Assert.Equal(EditResult.TooManyObelisks, PlacementRules.CheckLimits(editor.Scenario, Enumerable.Repeat(obelisk, GrailRules.MaxObelisks + 1)));
        Assert.Equal(EditResult.Ok, PlacementRules.CheckLimits(editor.Scenario, []));

        Assert.Equal(EditResult.Ok, editor.Objects.CheckLimit(red));
        Assert.Equal(EditResult.Ok, editor.Objects.Place(red.Id, new MapPosition(20, 0), out _));
        Assert.Equal(EditResult.TooManyEyes, editor.Objects.CheckLimit(red));
        Assert.Equal(EditResult.Ok, editor.Objects.CheckLimit(green));
    }

    // A small map: water at (2, 6), a chest, a hero and an owned town.

    private static readonly MapPosition Water = new(2, 6);

    private static (MapEditorSession Editor, MapObject Chest, Hero Hero) World()
    {
        var editor = new MapEditorSession(BlankScenario.Create(16, 12), copier: MapObjectCopier.Instance);
        editor.Terrain.Paint(Water, TerrainType.Water);
        editor.Terrain.Paint(new MapPosition(3, 6), TerrainType.Water);
        Assert.Equal(EditResult.Ok, editor.Objects.Place(BuiltInMapObjects.TreasureChest, new MapPosition(4, 4), out var chest));
        Assert.Equal(EditResult.Ok, editor.Objects.Place(BuiltInMapObjects.TownId(TownIds.Haven), new MapPosition(8, 0), out var town));
        var owner = editor.Scenario.Players[0].Id;
        Assert.Equal(EditResult.Ok, editor.Objects.SetOwner(town, owner));
        Assert.Equal(EditResult.Ok, editor.Heroes.Place(owner, new MapPosition(5, 4), "Ann", out var hero));
        return (editor, editor.Scenario.GetObject(chest), editor.Scenario.GetHero(hero));
    }

    /// <summary>Every tile of the map and a ring of one around it.</summary>
    private static IEnumerable<MapPosition> Around(AdventureMap map)
    {
        for (var y = -1; y <= map.Height; y++)
        {
            for (var x = -1; x <= map.Width; x++)
            {
                yield return new MapPosition(x, y);
            }
        }
    }

    // The checks as the editors wrote them before PlacementRules: the reference.

    private static EditResult FormerCanPlace(GameState scenario, MapObjectDefinition definition, MapPosition topLeft)
    {
        foreach (var (position, cell) in MapObject.Create(default, definition, topLeft).OccupiedCells())
        {
            if (!scenario.Map.Contains(position))
            {
                return EditResult.OutOfBounds;
            }

            if (scenario.ObjectCellAt(position) is not null || scenario.HeroAt(position) is not null)
            {
                return EditResult.Overlaps;
            }

            if (cell is FootprintCell.Visit or FootprintCell.Adjacent && !scenario.Terrains.IsPassable(scenario.Map.GetTerrain(position)))
            {
                return EditResult.ImpassableTerrain;
            }
        }

        return EditResult.Ok;
    }

    private static bool FormerCellFits(GameState scenario, MapPosition position, FootprintCell cell) =>
        scenario.Map.Contains(position) && scenario.ObjectCellAt(position) is null && scenario.HeroAt(position) is null
        && (cell is not (FootprintCell.Visit or FootprintCell.Adjacent) || scenario.Terrains.IsPassable(scenario.Map.GetTerrain(position)));

    private static EditResult FormerHeroFits(GameState scenario, PlayerId owner, MapPosition position) =>
        !scenario.Map.Contains(position) ? EditResult.OutOfBounds
        : scenario.HeroAt(position) is not null || (scenario.ObjectCellAt(position) is { } cell && !MapValidator.IsOwnTownEntrance(cell, owner)) ? EditResult.Overlaps
        : !scenario.Terrains.IsPassable(scenario.Map.GetTerrain(position)) ? EditResult.ImpassableTerrain
        : EditResult.Ok;

    private static EditResult FormerMovedCell(GameState scenario, MapPosition to, FootprintCell kind, HashSet<MapObject> moving, HashSet<Hero> movingHeroes) =>
        !scenario.Map.Contains(to) ? EditResult.OutOfBounds
        : scenario.ObjectCellAt(to) is { } other && !moving.Contains(other.Object) ? EditResult.Overlaps
        : scenario.HeroAt(to) is { } hero && !movingHeroes.Contains(hero) ? EditResult.Overlaps
        : kind is FootprintCell.Visit or FootprintCell.Adjacent && !scenario.Terrains.IsPassable(scenario.Map.GetTerrain(to)) ? EditResult.ImpassableTerrain
        : EditResult.Ok;

    private static EditResult FormerMovedHero(GameState scenario, Hero hero, MapPosition to, HashSet<MapObject> moving, HashSet<Hero> movingHeroes) =>
        !scenario.Map.Contains(to) ? EditResult.OutOfBounds
        : scenario.HeroAt(to) is { } other && !movingHeroes.Contains(other) ? EditResult.Overlaps
        : scenario.ObjectCellAt(to) is { } cell && !moving.Contains(cell.Object) && !MapValidator.IsOwnTownEntrance(cell, hero.Owner) ? EditResult.Overlaps
        : !scenario.Terrains.IsPassable(scenario.Map.GetTerrain(to)) ? EditResult.ImpassableTerrain
        : EditResult.Ok;
}
