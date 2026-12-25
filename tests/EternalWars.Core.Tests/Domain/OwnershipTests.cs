using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Events;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Domain;

/// <summary>
/// A town, mine, map dwelling, resource provider or map garrison changes hands through one step, in a game and in the editor, and every change
/// is told by one event, <see cref="ObjectOwnerChanged"/>, with the owner before and after.
/// </summary>
public class OwnershipTests
{
    private static readonly string[] Rows = [.. Enumerable.Repeat(new string('.', 30), 9), "A............................B"];

    /// <summary>One object of each kind that has an owner, all Red's, in the order a defeat makes them neutral.</summary>
    private static List<MapObject> RedOwnsOneOfEach(GameState state)
    {
        var town = AddTown(state, TownIds.Haven, 0, 1, Red);
        var mine = Add<Mine>(state, BuiltInMapObjects.MineId(ResourceType.Ore), 8, 1);
        var dwelling = Add<CreatureDwelling>(state, BuiltInMapObjects.Dwelling, 13, 1);
        dwelling.Creature = BuiltInCreatures.Footman;
        var provider = Add<ResourceProvider>(state, BuiltInMapObjects.WaterWheel, 18, 1);
        var garrison = Add<MapGarrison>(state, BuiltInMapObjects.Garrison, 24, 1);
        garrison.Troops.Set(0, new CreatureStack(BuiltInCreatures.Footman, 3));
        List<MapObject> owned = [town, mine, dwelling, provider, garrison];
        owned.ForEach(o => ((IFlaggable)o).Owner = Red);
        return owned;
    }

    [Fact]
    public void ADefeatedPlayer_LosesEveryKind_OneEventEach_BeforeItsDefeat()
    {
        var state = Create(Rows);
        var owned = RedOwnsOneOfEach(state);
        state.Setup.SetRules(new ScenarioRules([], [ScenarioCondition.TimeLimit(2, Red)]));
        var session = Start(state);
        var events = new List<IEvent>();
        session.Events.Subscribe<HeroDefeated>(events.Add);
        session.Events.Subscribe<ObjectOwnerChanged>(events.Add);
        session.Events.Subscribe<PlayerDefeated>(events.Add);

        for (var i = 0; i < 4; i++)
        {
            session.EndTurn();
        }

        Assert.True(state.GetPlayer(Red).IsDefeated);
        Assert.All(owned, o => Assert.Null(((IFlaggable)o).Owner));
        Assert.Equal(
            [new HeroDefeated(B, Red, "Bravo", false, null), .. owned.Select(o => (IEvent)new ObjectOwnerChanged(o.Id, o.Kind, Red, null)), events[^1]],
            events);
        Assert.IsType<PlayerDefeated>(events[^1]);
        Assert.False(((MapGarrison)owned[^1]).Troops.IsEmpty); // a garrison keeps its troops (ADR-082)
    }

    [Fact]
    public void TheEditor_GivesEveryKindAway_AsOneUndoStep_ToldByTheOneEvent()
    {
        var editor = TestEditor.Blank(44, 14);
        var changes = new List<ObjectOwnerChanged>();
        editor.Events.Subscribe<ObjectOwnerChanged>(changes.Add);
        var kinds = new (string Definition, int X, MapObjectKind Kind)[]
        {
            (BuiltInMapObjects.TownId(TownIds.Haven), 6, MapObjectKind.Town),
            (BuiltInMapObjects.MineId(ResourceType.Gold), 14, MapObjectKind.Mine),
            (BuiltInMapObjects.Dwelling, 21, MapObjectKind.Dwelling),
            (BuiltInMapObjects.WaterWheel, 28, MapObjectKind.ResourceProvider),
            (BuiltInMapObjects.Garrison, 36, MapObjectKind.Garrison),
        };

        foreach (var (definition, x, kind) in kinds)
        {
            Assert.Equal(EditResult.Ok, editor.Objects.Place(definition, new MapPosition(x, 7), out var id));
            var flagged = (IFlaggable)editor.Scenario.GetObject(id);
            var steps = editor.History.Count;
            changes.Clear();

            Assert.Equal(EditResult.Ok, editor.Objects.SetOwner(id, Red));
            Assert.Equal(Red, flagged.Owner);
            Assert.Equal(steps + 1, editor.History.Count);
            Assert.Equal([new ObjectOwnerChanged(id, kind, null, Red)], changes);

            Assert.Equal(EditResult.Ok, editor.Objects.SetOwner(id, Red)); // the same owner: no step, no event
            Assert.Equal(steps + 1, editor.History.Count);
            Assert.Equal(EditResult.UnknownPlayer, editor.Objects.SetOwner(id, new PlayerId(7)));

            Assert.True(editor.Undo());
            Assert.Null(flagged.Owner);
            Assert.True(editor.Redo());
            Assert.Equal(Red, flagged.Owner);
            Assert.Equal([new(id, kind, null, Red), new(id, kind, Red, null), new(id, kind, null, Red)], changes);
        }

        Assert.Equal(EditResult.InvalidTarget, editor.Objects.SetOwner(new MapObjectId(999), Red));
    }

    [Fact]
    public void AProviderGivenAway_InTheEditor_CountsAsClaimed_AndANeutralOneDoesNot()
    {
        var editor = TestEditor.Blank(30, 10);
        Assert.Equal(EditResult.Ok, editor.Objects.Place(BuiltInMapObjects.WaterWheel, new MapPosition(5, 4), out var id));
        var provider = (ResourceProvider)editor.Scenario.GetObject(id);

        editor.Objects.SetOwner(id, Blue);
        Assert.True(provider.WasClaimed);
        editor.Objects.SetOwner(id, null);
        Assert.False(provider.WasClaimed);
        editor.Undo();
        Assert.True(provider.WasClaimed);
    }

    [Fact]
    public void ADwellingEditedWithANewOwner_IsWholeWhenItsChangeIsHeard_ThenTellsTheOwner()
    {
        var editor = TestEditor.Blank(30, 10);
        Assert.Equal(EditResult.Ok, editor.Objects.Place(BuiltInMapObjects.Dwelling, new MapPosition(5, 4), out var id));
        var dwelling = (CreatureDwelling)editor.Scenario.GetObject(id);
        var heard = new List<string>();
        editor.Events.Subscribe<MapObjectChanged>(_ => heard.Add($"changed, owner {dwelling.Owner}, {dwelling.Available}"));
        editor.Events.Subscribe<ObjectOwnerChanged>(e => heard.Add($"owner {e.Previous} -> {e.Current}"));

        Assert.Equal(EditResult.Ok, editor.Objects.SetDwelling(id, BuiltInCreatures.Pikeman, Blue, 7));

        Assert.Equal([$"changed, owner {Blue}, 7", $"owner  -> {Blue}"], heard);
    }
}
