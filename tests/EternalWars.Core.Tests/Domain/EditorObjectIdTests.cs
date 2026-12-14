using EternalWars.Core.Data.Maps;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;

namespace EternalWars.Core.Tests.Domain;

/// <summary>
/// An object id is given once in a scenario (ADR-522): removing the newest object does not free its id, so a condition or an event that named
/// the removed object never names the next one placed; an undone placement gives its id back, and the highest id is kept in the map file.
/// </summary>
public class EditorObjectIdTests
{
    private static readonly string Haven = BuiltInMapObjects.TownId(TownIds.Haven);

    [Fact]
    public void RemovingTheNewestObject_DoesNotFreeItsId_SoAConditionNamingItStillNamesNothing()
    {
        var editor = TestEditor.Blank(30, 20);
        var first = Place(editor, Haven, 2, 2);
        var newest = Place(editor, Haven, 12, 2);
        Assert.Equal(EditResult.Ok, editor.Map.SetRules(new ScenarioRules([ScenarioCondition.CaptureTown(newest)], [])));
        Assert.Equal(EditResult.Ok, editor.Objects.Remove(newest));

        var next = Place(editor, Haven, 20, 10);

        Assert.NotEqual(newest, next);
        Assert.NotEqual(first, next);
        Assert.Contains(MapValidator.Validate(editor.Scenario), i => i.Message.Contains("points at a town that does not exist", StringComparison.Ordinal));
    }

    [Fact]
    public void AnUndonePlacement_GivesItsIdBack_AndRedoAndTheSameEditMadeAgainGiveTheSameIds()
    {
        var editor = TestEditor.Blank(30, 20);
        Place(editor, Haven, 2, 2);
        var before = editor.Scenario.HighestObjectId;
        var placed = Place(editor, BuiltInMapObjects.TreasureChest, 12, 2);

        Assert.True(editor.Undo());
        Assert.Equal(before, editor.Scenario.HighestObjectId);
        Assert.True(editor.Redo());
        Assert.Equal(placed, Assert.Single(editor.Scenario.Objects, o => o.Definition.Id == BuiltInMapObjects.TreasureChest).Id);

        Assert.True(editor.Undo());
        Assert.Equal(placed, Place(editor, BuiltInMapObjects.TreasureChest, 12, 2));
    }

    [Fact]
    public void AnUndonePaste_GivesItsIdsBack()
    {
        var editor = new MapEditorSession(EternalWars.Core.Domain.Scenarios.BlankScenario.Create(30, 20), copier: MapObjectCopier.Instance);
        var chest = Place(editor, BuiltInMapObjects.TreasureChest, 2, 2);
        var before = editor.Scenario.HighestObjectId;
        editor.Selecting.Set(SelectionItems.Of(chest));

        Assert.Equal(EditResult.Ok, editor.Fragments.DuplicateAt(new MapPosition(10, 10)));
        var pasted = editor.Scenario.HighestObjectId;
        Assert.True(editor.Undo());

        Assert.Equal(before, editor.Scenario.HighestObjectId);
        Assert.True(editor.Redo());
        Assert.Equal(pasted, editor.Scenario.HighestObjectId);
    }

    [Fact]
    public void TheHighestId_IsSavedWithTheMap_WhenARemovedObjectHadIt()
    {
        var editor = TestEditor.Blank(30, 20);
        Place(editor, Haven, 2, 2);
        var newest = Place(editor, BuiltInMapObjects.TreasureChest, 12, 2);
        Assert.Equal(EditResult.Ok, editor.Objects.Remove(newest));

        var document = MapSerializer.Deserialize(MapSerializer.Serialize(MapConverter.ToDocument(editor.Scenario)));
        var reloaded = new MapEditorSession(MapConverter.ToGameState(document, checkEvents: false));

        Assert.Equal(newest.Value, document.HighestObjectId);
        Assert.True(Place(reloaded, BuiltInMapObjects.TreasureChest, 12, 2).Value > newest.Value);
    }

    [Fact]
    public void AMapWhoseNewestObjectIsOnIt_WritesNoHighestId()
    {
        var editor = TestEditor.Blank(30, 20);
        Place(editor, Haven, 2, 2);

        Assert.Null(MapConverter.ToDocument(editor.Scenario).HighestObjectId);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(GameState.MaxObjectId + 1)]
    [InlineData(int.MaxValue)]
    public void AMapWhoseHighestId_LeavesNoIdsToGive_IsRefused(int highest)
    {
        var editor = TestEditor.Blank(30, 20);
        Place(editor, Haven, 2, 2);
        var document = MapConverter.ToDocument(editor.Scenario) with { HighestObjectId = highest };

        Assert.Throws<FormatException>(() => MapConverter.ToGameState(document, checkEvents: false));
    }

    [Fact]
    public void AGame_NeverGivesARemovedObjectsIdAgain()
    {
        var state = TestWorld.Create(
            "......",
            "......");
        var pile = TestWorld.Add<ResourcePile>(state, BuiltInMapObjects.PileId(EternalWars.Core.Domain.Economy.ResourceType.Gold), 4, 1);
        state.RemoveObject(pile);

        Assert.Equal(pile.Id.Value + 1, state.NextObjectId().Value);
    }

    [Fact]
    public void RemovedHero_StaysMissingAfterSaveReloadAndPlacement_ButUndoReturnsAnUnusedId()
    {
        var editor = TestEditor.Blank(30, 20);
        var owner = editor.Scenario.Players[0].Id;
        var tile = new MapPosition(2, 2);
        Assert.Equal(EditResult.Ok, editor.Heroes.Place(owner, tile, "First", out var first));
        Assert.Null(MapConverter.ToDocument(editor.Scenario).HighestHeroId);
        Assert.Equal(EditResult.Ok, editor.Map.SetRules(new ScenarioRules([], [ScenarioCondition.LoseHero(first, owner)])));
        Assert.Equal(EditResult.Ok, editor.Heroes.Remove(first));
        Assert.True(editor.Scenario.NextHeroId().Value > first.Value);

        var document = MapSerializer.Deserialize(MapSerializer.Serialize(MapConverter.ToDocument(editor.Scenario)));
        var loaded = new MapEditorSession(MapConverter.ToGameState(document, checkEvents: false));
        Assert.Equal(first.Value, document.HighestHeroId);
        Assert.Equal(EditResult.Ok, loaded.Heroes.Place(owner, tile, "Next", out var next));
        Assert.True(next.Value > first.Value);
        Assert.Null(loaded.Scenario.FindHero(first));
        Assert.True(loaded.Undo());
        Assert.Equal(next, loaded.Scenario.NextHeroId());
        Assert.True(loaded.Redo());
        Assert.Equal("Next", loaded.Scenario.GetHero(next).Name);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(int.MaxValue)]
    public void InvalidHeroCounter_IsRejected(int highest)
    {
        var document = MapConverter.ToDocument(TestEditor.Blank(30, 20).Scenario) with { HighestHeroId = highest };
        Assert.Throws<FormatException>(() => MapConverter.ToGameState(document, checkEvents: false));
    }

    private static MapObjectId Place(MapEditorSession editor, string definition, int x, int y)
    {
        Assert.Equal(EditResult.Ok, editor.Objects.Place(definition, new MapPosition(x, y), out var id));
        return id;
    }
}
