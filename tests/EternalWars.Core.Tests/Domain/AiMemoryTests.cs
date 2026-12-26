using EternalWars.Core.Domain.AI;
using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Objects;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Domain;

/// <summary>
/// The adventure AI reads what its player could (ADR-549): its targets are the objects its player remembers, and the monsters it values around a
/// target are the ones remembered there, at the count they were last seen with. What changed out of sight does not change its lists; in sight
/// (and so in every game without the refog) they are the live map's.
/// </summary>
public class AiMemoryTests
{
    private static readonly GameOptions Refog = new(FogMode.ShroudWithRefog, RefogMargin: 0);

    /// <summary>A corridor along row 1, rock above and below; Blue's A at x 10 (it sees x 5 to 15), Red's B at x 38. Every tile explored.</summary>
    private static GameState Corridor(GameOptions options)
    {
        var rock = new string('#', 40);
        var state = Create(options, rock, "..........A...........................B.", rock);
        Steady(state);
        return state;
    }

    private static AiContext Ai(GameSession session) => new(session, AiWeights.Default, controlHumanSlots: true);

    [Fact]
    public void MovingABlockerInvalidatesEnemyReachBeforeTheNextTurn()
    {
        var state = Create("B.A...");
        var session = Start(state);
        var threats = new ThreatMap(Ai(session));
        var enemy = state.GetHero(B);
        var beyond = new MapPosition(3, 0);
        Assert.DoesNotContain(beyond, threats.ReachOf(enemy));
        session.MoveTo(A, new MapPosition(4, 0));
        Assert.Contains(beyond, threats.ReachOf(enemy));
    }

    private static TargetValuer Valuer(GameSession session)
    {
        var ai = Ai(session);
        return new TargetValuer(ai, new ThreatMap(ai));
    }

    [Fact]
    public void AnObjectNeverSeen_IsNoTarget_UntilThePlayerSeesIt()
    {
        var state = Corridor(Refog);
        var pile = Add<ResourcePile>(state, BuiltInMapObjects.PileId(ResourceType.Gold), 25, 1);
        var session = Start(state);
        var hero = state.GetHero(A);
        Assert.True(state.Fog.IsExplored(Blue, pile.VisitPosition));

        Assert.Null(Valuer(session).ChooseTarget(hero, [])); // explored ground, but the pile was never in sight

        Walk(session, A, new MapPosition(20, 1)); // seen
        Walk(session, A, new MapPosition(10, 1)); // and out of sight again: remembered
        Assert.False(state.Fog.IsInSight(Blue, pile.VisitPosition));
        Assert.Equal(pile.VisitPosition, Valuer(session).ChooseTarget(hero, []));
    }

    [Fact]
    public void AGuardThatAppearedUnseen_GuardsNothing_InTheAisValues()
    {
        var state = Corridor(Refog);
        var pile = Add<ResourcePile>(state, BuiltInMapObjects.PileId(ResourceType.Gold), 25, 1);
        var session = Start(state);
        Walk(session, A, new MapPosition(20, 1));
        Walk(session, A, new MapPosition(10, 1));
        var monster = Unseen<MonsterGuard>(state, BuiltInMapObjects.Monster, 26, 0); // guards the pile, placed with no one noticing
        (monster.Creature, monster.Count, monster.Mode) = (BuiltInCreatures.Footman, 40, GuardMode.Area);
        Assert.Single(state.GuardsOf(pile.VisitPosition));

        Assert.Empty(Ai(session).GuardsToBeat(pile.VisitPosition, pickup: true));
        Assert.Null(Valuer(session).GuardArmy(pile.VisitPosition, pickup: true));
        Assert.Equal(pile.VisitPosition, Valuer(session).ChooseTarget(state.GetHero(A), []));
    }

    [Fact]
    public void AGuardBeatenUnseen_IsValuedAsRemembered_UntilItsPlaceIsSeenAgain()
    {
        var state = Corridor(Refog);
        state.GetPlayer(Red).IsHuman = true; // Red's turn played here, by commands
        state.GetHero(B).Army.Set(0, new CreatureStack(BuiltInCreatures.Footman, 200));
        var pile = Add<ResourcePile>(state, BuiltInMapObjects.PileId(ResourceType.Gold), 25, 1);
        // Leave the guard visible from the corridor while the upper row remains impassable.
        for (var x = 23; x <= 26; x++)
        {
            state.Map.SetTerrain(new MapPosition(x, 0), EternalWars.Core.Domain.Map.TerrainType.Water);
        }

        var monster = Add<MonsterGuard>(state, BuiltInMapObjects.Monster, 26, 0); // guards (25..27, 1), the pile too
        (monster.Creature, monster.Count, monster.Mode) = (BuiltInCreatures.Footman, 40, GuardMode.Area);
        var session = Start(state);
        Walk(session, A, new MapPosition(21, 1)); // both in sight
        Walk(session, A, new MapPosition(10, 1)); // both out of sight
        var remembered = Ai(session).GuardsToBeat(pile.VisitPosition, pickup: true);
        var stack = Assert.Single(remembered);
        Assert.Equal(Ai(session).Seen([new CreatureStack(BuiltInCreatures.Footman, 40)], monster.Position, null)[0], stack);

        // Red's B beats the monster out of Blue's sight, through the game's own commands and events.
        session.Execute(new EndTurnCommand(Blue)).ThrowIfRejected();
        Walk(session, B, new MapPosition(28, 1));
        session.MoveTo(B, new MapPosition(27, 1)); // into the guarded tile: the battle
        session.Execute(new RespondToGuardCommand(Red, Accept: false)).ThrowIfRejected(); // it offers to join: fight it
        Assert.NotNull(state.Battle);
        session.Execute(new AutoResolveBattleCommand(Red)).ThrowIfRejected();
        Assert.Null(state.FindObject(monster.Id));
        Assert.False(state.Fog.IsInSight(Blue, monster.Position));
        session.Execute(new EndTurnCommand(Red)).ThrowIfRejected();

        Assert.Equal(remembered, Ai(session).GuardsToBeat(pile.VisitPosition, pickup: true));
        Assert.Equal(stack, Valuer(session).GuardArmy(pile.VisitPosition, pickup: true)?[0]);

        Walk(session, A, new MapPosition(21, 1)); // its place in sight: seen gone
        Assert.Empty(Ai(session).GuardsToBeat(pile.VisitPosition, pickup: true));
        Assert.Null(Valuer(session).GuardArmy(pile.VisitPosition, pickup: true));
    }

    [Theory]
    [Trait("Category", "Guard")]
    [InlineData(FogMode.PermanentReveal)]
    [InlineData(FogMode.ShroudWithRefog)]
    public void InSight_TheAisGuardsAndTargets_AreTheLiveMaps(FogMode fog)
    {
        // Monsters of both modes, side by side and apart, around piles; every tile whose neighbours Blue sees (without the refog, all of them)
        // has the guards the live map gives, and every object of a valued kind there is remembered, so it is a candidate as before.
        var state = Create(new GameOptions(fog, RefogMargin: 0), "............", "............", ".....A......", "............", "............", "...........B");
        Steady(state);
        Guard(state, 2, 1, GuardMode.Classic, 7);
        Guard(state, 3, 1, GuardMode.Area, 30);
        Guard(state, 8, 3, GuardMode.Area, 120);
        Add<ResourcePile>(state, BuiltInMapObjects.PileId(ResourceType.Gold), 3, 2);
        Add<ResourcePile>(state, BuiltInMapObjects.PileId(ResourceType.Ore), 9, 4);
        var session = Start(state);
        var ai = Ai(session);
        var memory = state.Memory.Recall(Blue);
        var compared = 0;

        for (var y = 0; y < state.Map.Height; y++)
        {
            for (var x = 0; x < state.Map.Width; x++)
            {
                var tile = new MapPosition(x, y);
                if (!AllInSight(state, tile))
                {
                    continue;
                }

                compared++;
                foreach (var pickup in new[] { false, true })
                {
                    var live = state.GuardsOf(tile).Where(m => !pickup || m.Mode == GuardMode.Area)
                        .Select(m => ai.Seen([new CreatureStack(m.Creature, Math.Max(1, m.Count ?? 1))], m.Position, null)[0]);
                    Assert.Equal(live, ai.GuardsToBeat(tile, pickup));
                }

                if (state.ObjectCellAt(tile) is { Object: var mapObject } && AiTargetValuers.For(mapObject.Kind) is not null)
                {
                    Assert.True(memory.Remembers(mapObject.Id));
                }
            }
        }

        Assert.True(compared >= (fog == FogMode.PermanentReveal ? state.Map.Width * state.Map.Height : 20));
    }

    private static void Guard(GameState state, int x, int y, GuardMode mode, int count)
    {
        var monster = Add<MonsterGuard>(state, BuiltInMapObjects.Monster, x, y);
        (monster.Creature, monster.Count, monster.Mode) = (BuiltInCreatures.Footman, count, mode);
    }

    private static bool AllInSight(GameState state, MapPosition tile)
    {
        foreach (var direction in DirectionExtensions.All)
        {
            if (state.Map.Contains(tile.Step(direction)) && !state.Fog.IsInSight(Blue, tile.Step(direction)))
            {
                return false;
            }
        }

        return state.Fog.IsInSight(Blue, tile);
    }

    private static void Walk(GameSession session, HeroId hero, MapPosition to)
    {
        session.State.GetHero(hero).MovementPoints = 10_000;
        Assert.True(session.MoveTo(hero, to).Arrived);
    }

    /// <summary>An object put on the map with no one noticing: what a player's memory lacks until it is seen.</summary>
    private static T Unseen<T>(GameState state, string definitionId, int x, int y)
        where T : MapObject
    {
        var mapObject = MapObject.Create(state.NextObjectId(), MapObjectCatalog.Default.Get(definitionId), new MapPosition(x, y));
        state.AddObject(mapObject);
        return (T)mapObject;
    }
}
