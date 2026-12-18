using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Domain.Visibility;
using EternalWars.Core.Events;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Domain;

/// <summary>The minimap kept change by change (<see cref="MinimapLayer"/>) is, after every step, what a whole build gives.</summary>
public class MinimapLayerTests
{
    // 30×12: Blue at (0, 9), Red at (29, 9), row 9 clear to walk; a mine, a pile, a chest and a town above it, out of both start sights.
    private static string[] Field()
    {
        var rows = Enumerable.Repeat(new string('.', 30), 12).Select(r => r.ToCharArray()).ToArray();
        rows[9][0] = 'A';
        rows[9][29] = 'B';
        return [.. rows.Select(r => new string(r))];
    }

    private sealed class Followed(GameState state, PlayerId? viewer)
    {
        public MinimapLayer Layer { get; } = new(state, viewer, 0);

        public MinimapCell[] Drawn { get; set; } = Minimap.Build(state, viewer, 0);
    }

    [Fact]
    public void StrategicSymbols_KeepTheResourceOwnerAndGuard_AndLeaveTreesInTheLandscape()
    {
        var state = Create(Field());
        var mine = Add<Mine>(state, BuiltInMapObjects.MineId(ResourceType.Crystal), 1, 1);
        mine.Owner = Red;
        mine.Guard = new GuardStack(BuiltInCreatures.Wolf, 5);
        Add<MonsterGuard>(state, BuiltInMapObjects.Monster, 6, 1);
        Add<TwoWayGate>(state, BuiltInMapObjects.TwoWayMonolith, 8, 1);
        Add<OneWayGateEntrance>(state, BuiltInMapObjects.OneWayMonolithEntrance, 12, 1);
        Add<OneWayGateExit>(state, BuiltInMapObjects.OneWayMonolithExit, 16, 1);
        Add<TwoWayGate>(state, BuiltInMapObjects.SubterraneanGate, 20, 1);
        Add<TownGate>(state, BuiltInMapObjects.TownGate, 24, 1);
        Add<Scenery>(state, "scenery.forest.medium", 3, 5);
        Add<Scenery>(state, "scenery.tree.small", 8, 5);
        Add<TreasureChest>(state, BuiltInMapObjects.TreasureChest, 9, 5);

        var layer = new MinimapLayer(state, null, 0);

        Assert.Equal(Minimap.Pictograms(state, null, 0), layer.Pictograms);
        Assert.Equal(9, layer.Pictograms.Count);
        var symbol = Assert.Single(layer.Pictograms, p => p.Kind == MinimapPictogramKind.Mine);
        Assert.Equal(Red, symbol.Owner);
        Assert.Equal(ResourceType.Crystal, symbol.Resource);
        Assert.True(symbol.Guarded);
        Assert.Single(layer.Pictograms, p => p.Kind == MinimapPictogramKind.Guard);
        Assert.Single(layer.Pictograms, p => p.Kind == MinimapPictogramKind.Underground);
        Assert.Equal(4, layer.Pictograms.Count(p => p.Kind == MinimapPictogramKind.Portal));
        Assert.Equal([A, B], layer.Pictograms.Where(p => p.Hero.HasValue).Select(p => p.Hero!.Value));
        Assert.True(layer.Cells[(5 * 30) + 3].Forest);
        Assert.False(layer.Cells[(5 * 30) + 6].Forest); // open corner of the forest's footprint
        Assert.True(layer.Cells[(5 * 30) + 8].Forest);
        Assert.False(layer.Cells[(5 * 30) + 9].Forest);
    }

    [Fact]
    public void Refog_TracksSightEvenWhenTheSiteIsUnchanged_AndNeverShowsAnUnseenCapture()
    {
        var state = Create(new GameOptions(FogMode.ShroudWithRefog, RefogMargin: 0),
            "....................",
            "....................",
            "....................",
            "A.............B.....");
        var mine = Add<Mine>(state, BuiltInMapObjects.MineId(ResourceType.Gold), 10, 1);
        var crossing = new MapPosition(10, 3);
        state.Map.SetRoad(crossing, RoadType.Gravel);
        state.Map.SetRiver(crossing, RiverType.Clear);
        state.Map.SetCorner(0, 10, 3, 4);
        var session = Start(state, revealAll: false);
        var layer = new MinimapLayer(state, Blue, 0);
        session.Events.Subscribe<IEvent>(e => layer.Note(e));
        MinimapPictogram MineSymbol() => Assert.Single(layer.Pictograms, p => p.Kind == MinimapPictogramKind.Mine);
        var changed = new List<int>();
        const int index = (3 * 20) + 10;

        Assert.Equal(default(MinimapCell), layer.Cells[index]);
        Assert.DoesNotContain(layer.Pictograms, p => p.Kind == MinimapPictogramKind.Mine);
        session.MoveTo(A, new MapPosition(5, 3));
        layer.Apply(changed);
        Assert.Contains(index, changed);
        Assert.True(layer.Cells[index] is { Explored: true, Remembered: false, Road: RoadType.Gravel, River: RiverType.Clear, Height: > 0 });
        Assert.False(MineSymbol().Remembered);

        changed.Clear();
        session.MoveTo(A, new MapPosition(0, 3));
        layer.Apply(changed);
        Assert.Contains(index, changed);
        Assert.True(layer.Cells[index].Remembered);
        Assert.True(MineSymbol().Remembered);
        session.EndTurn();
        session.MoveTo(B, mine.VisitPosition);
        layer.Apply(changed);
        Assert.Equal(Red, mine.Owner);
        Assert.Null(MineSymbol().Owner);
        Assert.DoesNotContain(layer.Pictograms, p => p.Hero == B);

        session.EndTurn();
        session.MoveTo(A, new MapPosition(5, 3));
        layer.Apply(changed);
        Assert.False(layer.Cells[index].Remembered);
        Assert.False(MineSymbol().Remembered);
        Assert.Equal(Red, MineSymbol().Owner);
        Assert.Equal(1, layer.WholeBuilds);
    }

    [Fact]
    public void Editor_UpdatesPathsReliefForestsAndHeroPositions_AndUndoRestoresTheOriginalMap()
    {
        var state = Create(Field());
        var editor = new MapEditorSession(state);
        editor.Heights.AutoHeight = false;
        var layer = new MinimapLayer(state, null, 0);
        editor.Events.Subscribe<IEvent>(e => layer.Note(e));
        var before = layer.Cells.ToArray();
        var changed = new List<int>();
        var at = new MapPosition(9, 7);
        const int index = (7 * 30) + 9;
        editor.Terrain.PaintRoad(at, RoadType.Dirt);
        editor.Terrain.PaintRiver(at, RiverType.Icy);
        editor.Heights.Raise(at, radius: 0, strength: 4, falloff: 0);
        editor.Terrain.Paint(new MapPosition(4, 4), TerrainType.ForestFloor);
        Assert.Equal(EditResult.Ok, editor.Heroes.Move(A, new MapPosition(1, 9)));
        Assert.Equal(EditResult.Ok, editor.Objects.Place("scenery.tree.small", new MapPosition(5, 5), out _));
        layer.Apply(changed);

        Assert.True(layer.Cells[index] is { Road: RoadType.Dirt, River: RiverType.Icy, Height: > 0 });
        Assert.Contains(index - 31, changed); // north-west neighbour touches the same raised corner
        Assert.True(layer.Cells[(4 * 30) + 4].Forest);
        Assert.True(layer.Cells[(5 * 30) + 5].Forest);
        Assert.Contains(layer.Pictograms, p => p.Hero == A && p.X == 1);
        Assert.Equal(Minimap.Build(state, null, 0), layer.Cells);
        while (editor.Undo())
        {
            layer.Apply(changed);
            Assert.Equal(Minimap.Build(state, null, 0), layer.Cells);
        }

        Assert.Equal(before, layer.Cells);
        Assert.Equal(1, layer.WholeBuilds);
    }

    [Fact]
    public void MovingFlagsOnKnownGroundLeavesTheChartAloneAndHiddenMovesKeepTheSymbols()
    {
        var state = Create(Field());
        var session = Start(state, revealAll: false);
        var own = new MinimapLayer(state, Blue, 0);
        var opponent = new MinimapLayer(state, Red, 0);
        var editor = new MinimapLayer(state, null, 0);
        session.Events.Subscribe<IEvent>(e =>
        {
            own.Note(e);
            opponent.Note(e);
            editor.Note(e);
        });
        var before = opponent.Pictograms;

        session.Step(A, Direction.East);
        own.Apply([]);
        opponent.Apply([]);
        editor.Apply([]);

        Assert.True(own.GroundChanged); // The move reveals new ground to Blue.
        Assert.False(opponent.GroundChanged);
        Assert.Same(before, opponent.Pictograms);
        Assert.False(editor.GroundChanged);
        Assert.Contains(editor.Pictograms, flag => flag.Hero == A && flag.X == 1);
    }

    [Fact]
    public void ViewerSwitch_ReusesStorage_AndReplacesThePreviousPlayersKnowledge()
    {
        var state = Create(Field());
        Start(state, revealAll: false);
        var layer = new MinimapLayer(state, Blue, 0);
        var cells = layer.Cells;
        var pixels = cells.ToArray();
        foreach (var viewer in new PlayerId?[] { Red, null, Blue })
        {
            var changed = new List<int>();
            Assert.True(layer.TryRebuild(state, viewer, 0, changed));
            Assert.Same(cells, layer.Cells);
            foreach (var index in changed)
            {
                pixels[index] = cells[index];
            }

            Assert.Equal(Minimap.Build(state, viewer, 0), pixels);
            Assert.Equal(Minimap.Pictograms(state, viewer, 0), layer.Pictograms);
        }

        Assert.False(layer.TryRebuild(Create(Field()), Blue, 0, new List<int>()));
    }

    [Theory]
    [InlineData(FogMode.PermanentReveal)]
    [InlineData(FogMode.ShroudWithRefog)]
    public void ChangeByChange_IsWhatAWholeBuildGives(FogMode mode)
    {
        var state = Create(new GameOptions(mode, RefogMargin: 2), Field());
        var mine = Add<Mine>(state, BuiltInMapObjects.MineId(ResourceType.Gold), 10, 6);
        var pile = Add<ResourcePile>(state, BuiltInMapObjects.PileId(ResourceType.Gold), 14, 7);
        Add<TreasureChest>(state, BuiltInMapObjects.TreasureChest, 24, 7);
        AddTown(state, TownIds.Haven, 20, 0);
        var session = Start(state, revealAll: false);
        Followed[] followed = [new(state, Blue), new(state, Red), new(state, null)];
        session.Events.Subscribe<IEvent>(e =>
        {
            foreach (var one in followed)
            {
                Assert.Equal(MinimapLayer.Events.Contains(e.GetType()), one.Layer.Note(e));
            }
        });
        var changed = new List<int>();

        void Check(string when)
        {
            foreach (var one in followed)
            {
                changed.Clear();
                one.Layer.Apply(changed);
                var whole = Minimap.Build(state, one.Layer.Viewer, 0);
                Assert.True(whole.SequenceEqual(one.Layer.Cells), $"{when}, viewer {one.Layer.Viewer}: the cells differ");
                Assert.Equal(Minimap.Pictograms(state, one.Layer.Viewer, 0), one.Layer.Pictograms);
                var missed = Enumerable.Range(0, whole.Length).Where(i => whole[i] != one.Drawn[i] && !changed.Contains(i)).ToList();
                Assert.True(missed.Count == 0, $"{when}, viewer {one.Layer.Viewer}: changed cells not told: {string.Join(", ", missed)}");
            }

            foreach (var one in followed)
            {
                one.Drawn = Minimap.Build(state, one.Layer.Viewer, 0);
            }
        }

        void Walk(HeroId hero, int toX)
        {
            state.GetHero(hero).MovementPoints = 5000;
            while (state.GetHero(hero).Position.X != toX)
            {
                var from = state.GetHero(hero).Position;
                session.Step(hero, from.X < toX ? Direction.East : Direction.West);
                Assert.NotEqual(from, state.GetHero(hero).Position);
                Check($"{hero} at {state.GetHero(hero).Position}");
            }
        }

        Walk(A, 12);
        Assert.All(followed, f => Assert.Equal(1, f.Layer.WholeBuilds)); // the steps wrote their cells only
        Assert.NotNull(state.Memory.Get(Blue, mine.Id));
        session.MoveTo(A, pile.VisitPosition); // Blue takes the pile
        Check("pile taken");
        Assert.Null(state.FindObject(pile.Id));
        session.MoveTo(A, mine.VisitPosition); // and flags the mine
        Check("mine flagged");
        Assert.Equal(Blue, mine.Owner);
        session.EndTurn();
        Check("Red's turn");

        Walk(B, 15);
        session.EndTurn();
        Check("Blue's turn");
        session.EndTurn();
        state.GetHero(B).MovementPoints = 5000;
        session.MoveTo(B, new MapPosition(21, 9)); // back east: in refog, Blue's memory keeps where it saw Red's hero no more
        Check("Red walked back");
    }

    [Fact]
    public void ACellTwoRememberedObjectsShare_IsBuiltWhole()
    {
        var state = Create(Field());
        var chest = Add<TreasureChest>(state, BuiltInMapObjects.TreasureChest, 10, 4);
        Start(state);
        var layer = new MinimapLayer(state, Blue, 0);
        var other = new KnownObject(new MapObjectId(999), chest.Definition, chest.Position, Red);
        state.Memory.Set(Blue, other); // remembered on the chest's cell, after it
        layer.ObjectsChanged([other.Id]);
        var changed = new List<int>();

        layer.Apply(changed);

        Assert.Equal(Minimap.Build(state, Blue, 0), layer.Cells);
        Assert.Equal(Red, layer.Cells[(4 * 30) + 10].Owner);
        Assert.Equal(2, layer.WholeBuilds);

        state.Memory.Forget(Blue, other.Id);
        layer.ObjectsChanged([other.Id]);
        layer.Apply(changed);

        Assert.Equal(Minimap.Build(state, Blue, 0), layer.Cells);
        Assert.Null(layer.Cells[(4 * 30) + 10].Owner);
    }
}
