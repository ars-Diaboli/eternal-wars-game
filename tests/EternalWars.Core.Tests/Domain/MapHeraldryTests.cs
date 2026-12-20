using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Domain.Visibility;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Domain;

public class MapHeraldryTests
{
    [Fact]
    public void AFlagKeepsTheLastSeenOwnersArmsUntilTheCaptureIsSeen()
    {
        var state = Create(
            "....................", "....................", "....................",
            ".........A..........", "....................", "....................",
            "....................", "...................B");
        AddTown(state, TownIds.Haven, 0, 0, Blue);
        AddTown(state, TownIds.Inferno, 13, 0, Red);
        var mine = Add<Mine>(state, BuiltInMapObjects.MineId(ResourceType.Ore), 8, 0);
        mine.Owner = Red;
        var heraldry = new MapHeraldry(state);
        var session = Start(state);
        var before = state.Memory.Get(Blue, mine.Id)!;
        session.Step(A, Direction.North);
        var after = state.Memory.Get(Blue, mine.Id)!;

        Assert.Equal(Blue, after.Owner);
        Assert.Equal(TownIds.Inferno, heraldry.Charge(before)?.Value);
        Assert.Equal(TownIds.Haven, heraldry.Charge(after)?.Value);
        Assert.Null(heraldry.Charge(before with { Owner = null }));
    }

    [Fact]
    public void TownsKeepTheirOwnArmsWhileOtherFlagsUseTheStartingFaction()
    {
        var state = Create(
            "....................", "....................", "....................",
            "....................", "....................", "....................",
            "....................", "A..................B");
        AddTown(state, TownIds.Sylvan, 0, 0, Blue);
        var town = AddTown(state, TownIds.Academy, 7, 0, Blue);
        var dwelling = Add<CreatureDwelling>(state, BuiltInMapObjects.Dwelling, 15, 0);
        var provider = Add<ResourceProvider>(state, BuiltInMapObjects.Windmill, 15, 3);
        Start(state);
        var heraldry = new MapHeraldry(state);
        var gate = state.Memory.Get(Blue, town.Id)!;
        Assert.Equal(TownIds.Academy, heraldry.Charge(gate)?.Value);
        Assert.Equal(TownIds.Academy, heraldry.Charge(gate with { Owner = null })?.Value);
        foreach (var id in new[] { dwelling.Id, provider.Id })
        {
            var site = state.Memory.Get(Blue, id)!;
            Assert.Null(heraldry.Charge(site));
            Assert.Null(heraldry.Charge(site with { Owner = Red })); // started without a town
            Assert.Equal(TownIds.Sylvan, heraldry.Charge(site with { Owner = Blue })?.Value);
        }
    }

    [Fact]
    public void EditorPreviewFollowsTheFirstTownAndUndoWithoutGuessingARandomFaction()
    {
        var state = CreateLevels(
            ["..............", "..............", "..............", "..............",
             "..............", "..............", "..............", "A............B"],
            ["..............", "..............", "..............", "..............",
             "..............", "..............", "..............", ".............."]);
        var first = AddTown(state, TownIds.Dungeon, 0, 0, Blue);
        AddTown(state, TownIds.Sylvan, 7, 0, Blue);
        var windmill = Add<ResourceProvider>(state, BuiltInMapObjects.Windmill, 1, 1, level: 1);
        windmill.Owner = Blue;
        var editor = new MapEditorSession(state);
        var heraldry = new MapHeraldry(state);
        var site = KnownObject.Live(windmill);
        Assert.Equal(Blue, Assert.Single(heraldry.RefreshPreview()));
        Assert.Equal(TownIds.Dungeon, heraldry.Charge(site)?.Value);
        Assert.Empty(heraldry.RefreshPreview());

        Assert.Equal(EditResult.Ok, editor.Towns.SetRandom(first.Id, true));
        Assert.Equal(Blue, Assert.Single(heraldry.RefreshPreview()));
        Assert.Null(heraldry.Charge(KnownObject.Live(first)));
        Assert.Null(heraldry.Charge(site));
        Assert.True(editor.Undo());
        Assert.Equal(Blue, Assert.Single(heraldry.RefreshPreview()));
        Assert.Equal(TownIds.Dungeon, heraldry.Charge(site)?.Value);
        Assert.Equal(EditResult.Ok, editor.Objects.SetOwner(first.Id, null));
        Assert.Equal(Blue, Assert.Single(heraldry.RefreshPreview()));
        Assert.Equal(TownIds.Sylvan, heraldry.Charge(site)?.Value);
    }
}
