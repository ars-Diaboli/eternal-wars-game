using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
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
