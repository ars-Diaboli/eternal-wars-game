using EternalWars.Core.Domain.AI;
using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Map;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Domain.Visibility;
using EternalWars.Core.Events;
using EternalWars.Core.Data.Templates;
using EternalWars.Core.Generation;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Domain;

public class VisibilityTests
{
    private static readonly string[] OpenField = Enumerable.Repeat(new string('.', 20), 12).ToArray();

    private static string[] WithHeroes(params (char Symbol, int X, int Y)[] heroes)
    {
        var rows = OpenField.Select(r => r.ToCharArray()).ToArray();
        foreach (var (symbol, x, y) in heroes)
        {
            rows[y][x] = symbol;
        }

        return rows.Select(r => new string(r)).ToArray();
    }

    [Fact]
    public void GameStart_RevealsRoundedCircleAroundHeroes()
    {
        var session = Start(Create(WithHeroes(('A', 0, 0), ('B', 19, 11))), revealAll: false);
        var fog = session.State.Fog;

        Assert.True(fog.IsExplored(Blue, new MapPosition(5, 0)));
        Assert.True(fog.IsExplored(Blue, new MapPosition(5, 2)));
        Assert.False(fog.IsExplored(Blue, new MapPosition(5, 3)));
        Assert.False(fog.IsExplored(Blue, new MapPosition(6, 0)));
        Assert.False(fog.IsExplored(Red, new MapPosition(0, 0)));
    }

    [Fact]
    public void GameStart_AnOwnedTownRevealsAroundItself_NotOnlyAroundItsEntrance()
    {
        // A 30×30 field: Blue's town top-left at (10, 10), middle (13, 13), entrance (13, 16) where the hero stands.
        var rows = Enumerable.Repeat(new string('.', 30), 30).Select(r => r.ToCharArray()).ToArray();
        rows[16][13] = 'A';
        rows[29][29] = 'B';
        var state = Create(rows.Select(r => new string(r)).ToArray());
        var town = AddTown(state, TownIds.Haven, 10, 10, Blue);

        var fog = Start(state, revealAll: false).State.Fog;

        Assert.Equal(new MapPosition(13, 13), town.SightCenter);
        Assert.True(fog.IsExplored(Blue, new MapPosition(13, 3)), "10 cells above the centre");
        Assert.True(fog.IsExplored(Blue, new MapPosition(3, 13)), "10 cells left of the centre");
        Assert.True(fog.IsExplored(Blue, new MapPosition(23, 13)), "10 cells right of the centre");
        Assert.True(fog.IsExplored(Blue, new MapPosition(13, 23)), "10 cells below the centre");
        Assert.False(fog.IsExplored(Blue, new MapPosition(13, 2)));
        Assert.False(fog.IsExplored(Blue, new MapPosition(2, 13)));
        Assert.False(fog.IsExplored(Red, new MapPosition(13, 13)));
    }

    [Fact]
    public void Moving_PublishesOnlyNewlyRevealedTiles()
    {
        var session = Start(Create(WithHeroes(('A', 5, 5), ('B', 19, 11))), revealAll: false);
        var revealed = new List<TilesRevealed>();
        session.Events.Subscribe<TilesRevealed>(revealed.Add);

        session.Step(A, Direction.East);

        var reveal = Assert.Single(revealed);
        Assert.Equal(Blue, reveal.Player);
        Assert.NotEmpty(reveal.Positions);
        Assert.All(reveal.Positions, p =>
        {
            Assert.True(DistanceSquared(p, new MapPosition(5, 5)) > 30, $"{p} was already visible");
            Assert.True(DistanceSquared(p, new MapPosition(6, 5)) <= 30, $"{p} is out of scouting range");
        });

        static int DistanceSquared(MapPosition a, MapPosition b) => ((a.X - b.X) * (a.X - b.X)) + ((a.Y - b.Y) * (a.Y - b.Y));
    }

    private static readonly GameOptions Refog = new(FogMode.ShroudWithRefog, RefogMargin: 2);

    private static readonly string[] Corridor =
    [
        "............................",
        "............................",
        "A.........B.................",
        "............................",
        "............................",
    ];

    [Fact]
    public void Refog_EnemySeenWithinScoutingRadius_AndForgottenOnlyBeyondRefogDistance()
    {
        var session = Start(Create(Refog, Corridor), revealAll: false);
        var state = session.State;
        var enemy = state.GetHero(B);
        var sightChanges = new List<SightChanged>();
        session.Events.Subscribe<SightChanged>(e => { if (e.Player == Blue) sightChanges.Add(e); });

        Assert.False(state.CanSee(Blue, enemy)); // distance 10

        session.MoveTo(A, new MapPosition(5, 2));
        Assert.True(state.CanSee(Blue, enemy)); // distance 5 = scouting radius

        session.MoveTo(A, new MapPosition(3, 2));
        Assert.True(state.CanSee(Blue, enemy)); // distance 7 = radius + margin: still remembered

        session.Step(A, Direction.West);
        Assert.False(state.CanSee(Blue, enemy)); // distance 8: refogged
        Assert.True(state.Fog.IsExplored(Blue, enemy.Position)); // terrain stays revealed
        Assert.Contains(sightChanges, c => c.Left.Contains(enemy.Position));
        Assert.Equal(MinimapMarker.None, Minimap.Build(state, Blue, 0)[(2 * 28) + 10].Marker);
    }

    [Fact]
    public void PermanentReveal_EnemyStaysVisibleOnExploredTiles()
    {
        var session = Start(Create(Corridor), revealAll: false);
        var enemy = session.State.GetHero(B);
        var sightChanges = 0;
        session.Events.Subscribe<SightChanged>(_ => sightChanges++);

        session.MoveTo(A, new MapPosition(5, 2));
        session.MoveTo(A, new MapPosition(0, 2));

        Assert.True(session.State.CanSee(Blue, enemy));
        Assert.Equal(0, sightChanges);
    }

    [Fact]
    public void Refog_MovementStopsWhenAnEnemyComesIntoSight()
    {
        var session = Start(Create(Refog, "A......B....", "############"), revealAll: true);

        Assert.False(session.State.CanSee(Blue, session.State.GetHero(B)));
        Assert.NotNull(session.Movement.FindPath(A, new MapPosition(10, 0))); // planner doesn't know about B

        var outcome = session.MoveTo(A, new MapPosition(10, 0));

        // After 2 steps B is 5 tiles away = scouting radius: the hero halts.
        Assert.Equal(new MovementOutcome(2, MoveResult.EnemySpotted, Arrived: false), outcome);
        Assert.Null(session.Movement.FindPath(A, new MapPosition(10, 0))); // now seen, so it blocks the corridor
    }

    [Fact]
    public void Refog_BumpingIntoAnUnseenEnemyStartsAnAmbush()
    {
        var session = Start(Create(Refog, "AB..", "...."), revealAll: true);
        var attacker = session.State.GetHero(A);
        attacker.ScoutingRadius = 0; // blind: can't see the adjacent enemy
        session.State.Fog.UpdateSight(Blue, [(attacker.Position, 0)], margin: 0);
        BattleTriggered? battle = null;
        session.Events.Subscribe<BattleTriggered>(e => battle = e);

        var result = session.Step(A, Direction.East);

        Assert.Equal(MoveResult.BattleStarted, result);
        Assert.Equal(new BattleTriggered(A, B, IsAmbush: true), battle);
        Assert.Equal(new MapPosition(0, 0), attacker.Position);
    }

    // 30×3 strip: Blue starts at (0,1), Red at (29,1); objects sit around x = 10, out of both start sights.
    private static readonly string[] Strip =
    [
        new string('.', 30),
        "A" + new string('.', 28) + "B",
        new string('.', 30),
    ];

    /// <summary>Blue walks to x=5 (object in sight) and back home (out of sight), then hands the turn to Red, who knows the map.</summary>
    private static void BlueGlancesAndLeaves(GameSession session)
    {
        session.MoveTo(A, new MapPosition(5, 1));
        session.MoveTo(A, new MapPosition(0, 1));
        session.EndTurn();
        session.State.Fog.RevealAll(Red);
    }

    [Fact]
    public void Refog_OutOfSightMineShowsLastKnownOwner()
    {
        var state = Create(Refog, Strip);
        var mine = Add<Mine>(state, BuiltInMapObjects.MineId(ResourceType.Gold), 10, 0); // entrance (11,1)
        var session = Start(state, revealAll: false);
        Assert.Null(state.Memory.Get(Blue, mine.Id));

        BlueGlancesAndLeaves(session);
        Assert.NotNull(state.Memory.Get(Blue, mine.Id));

        state.GetHero(B).Position = new MapPosition(13, 2);
        session.MoveTo(B, mine.VisitPosition); // Red flags it while Blue can't see
        Assert.Equal(Red, mine.Owner);
        Assert.Null(state.Memory.Get(Blue, mine.Id)!.Owner); // Blue still sees it unflagged

        session.EndTurn();
        session.MoveTo(A, new MapPosition(5, 1));
        Assert.Equal(Red, state.Memory.Get(Blue, mine.Id)!.Owner); // updated once back in sight
    }

    [Fact]
    public void Refog_TakenPileIsRememberedUntilSeenAgain()
    {
        var state = Create(Refog, Strip);
        var pile = Add<ResourcePile>(state, BuiltInMapObjects.PileId(ResourceType.Gold), 10, 1);
        var session = Start(state, revealAll: false);

        BlueGlancesAndLeaves(session);
        state.GetHero(B).Position = new MapPosition(12, 1);
        session.MoveTo(B, pile.VisitPosition); // Red takes it unseen

        Assert.Empty(state.Objects);
        Assert.NotNull(state.Memory.Get(Blue, pile.Id));
        Assert.Equal(MinimapMarker.Object, Minimap.Build(state, Blue, 0)[(1 * 30) + 10].Marker);

        session.EndTurn();
        session.MoveTo(A, new MapPosition(5, 1));
        Assert.Null(state.Memory.Get(Blue, pile.Id));
    }

    [Theory]
    [InlineData(FogMode.PermanentReveal)]
    [InlineData(FogMode.ShroudWithRefog)]
    public void MemoryAfterEachStep_IsWhatAFullLookAroundWouldGive(FogMode mode)
    {
        // A hero step refreshes memory only on the tiles that came into sight; a full refresh afterwards must find nothing new.
        var state = Create(new GameOptions(mode, RefogMargin: 2), Strip);
        var mine = Add<Mine>(state, BuiltInMapObjects.MineId(ResourceType.Gold), 10, 0);
        var pile = Add<ResourcePile>(state, BuiltInMapObjects.PileId(ResourceType.Gold), 12, 2);
        Add<TreasureChest>(state, BuiltInMapObjects.TreasureChest, 24, 0);
        state.GetHero(B).Position = new MapPosition(20, 1);
        var session = Start(state, revealAll: false);

        void Walk(HeroId hero, int toX, int y)
        {
            var owner = state.GetHero(hero).Owner;
            for (var steps = 0; state.GetHero(hero).Position.X != toX; steps++)
            {
                Assert.True(steps < 30, $"{hero} stuck at {state.GetHero(hero).Position}");
                var from = state.GetHero(hero).Position;
                session.Step(hero, from.X < toX ? Direction.East : Direction.West);
                Assert.NotEqual(from, state.GetHero(hero).Position);
                foreach (var player in state.Players)
                {
                    Assert.Empty(state.Memory.Refresh(state, player.Id));
                }
            }

            Assert.Equal(y, state.GetHero(hero).Position.Y);
            Assert.True(state.Fog.IsInSight(owner, state.GetHero(hero).Position));
        }

        Walk(A, 8, 1); // the mine and the pile come into sight (the mine blocks the row further on)
        Assert.NotNull(state.Memory.Get(Blue, mine.Id));
        Assert.NotNull(state.Memory.Get(Blue, pile.Id));
        session.EndTurn();

        Walk(B, 14, 1);
        session.MoveTo(B, pile.VisitPosition); // with refog, the move stops when Blue's hero comes into sight
        session.MoveTo(B, pile.VisitPosition); // Red takes the pile in Blue's sight
        Assert.Null(state.FindObject(pile.Id));
        Assert.Null(state.Memory.Get(Blue, pile.Id));
        foreach (var player in state.Players)
        {
            Assert.Empty(state.Memory.Refresh(state, player.Id));
        }
    }

    [Fact]
    public void AGarrisonFlaggedInSight_IsSeenFlaggedAtOnce()
    {
        var state = Create(Refog, WithHeroes(('A', 2, 5), ('B', 12, 5)));
        var garrison = Add<MapGarrison>(state, BuiltInMapObjects.Garrison, 6, 4);
        var session = Start(state, revealAll: false);
        Assert.Null(state.Memory.Get(Blue, garrison.Id)!.Owner);
        session.EndTurn();

        session.MoveTo(B, garrison.VisitPosition); // empty, so the first hero in flags it

        Assert.Equal(Red, garrison.Owner);
        Assert.Equal(Red, state.Memory.Get(Blue, garrison.Id)!.Owner);
    }

    [Theory]
    [InlineData(BuiltInMapObjects.Garrison, false)]
    [InlineData(BuiltInMapObjects.Garrison, true)] // its troops beaten, not an empty one walked into
    [InlineData(BuiltInMapObjects.WaterWheel, false)]
    [InlineData(BuiltInMapObjects.Dwelling, false)]
    public void AnObjectTaken_RevealsTheGroundAroundIt_ToItsNewOwnerOnly(string definition, bool defended)
    {
        var state = Create(WithHeroes(('A', 8, 6), ('B', 19, 11)));
        var taken = Add<MapObject>(state, definition, 7, 3);
        if (taken is CreatureDwelling dwelling)
        {
            dwelling.Creature = BuiltInCreatures.Footman;
        }

        if (defended)
        {
            ((MapGarrison)taken).Troops.Set(0, new CreatureStack("neutral.wolf", 1));
        }

        // Alpha sees one tile far, less than what it takes, so what the object shows can be told from what the hero saw.
        var entrance = taken.VisitPosition;
        var alpha = state.GetHero(A);
        alpha.Position = entrance.Offset(0, 1);
        alpha.ScoutingRadius = 1;
        var session = Start(state, revealAll: false);
        var beyondTheHero = entrance.Offset(0, -2);
        Assert.False(state.Fog.IsExplored(Blue, beyondTheHero));
        var revealed = new List<TilesRevealed>();
        session.Events.Subscribe<TilesRevealed>(revealed.Add);

        session.MoveTo(A, entrance);
        if (defended)
        {
            session.AutoResolve();
        }

        Assert.Equal(Blue, ((IFlaggable)taken).Owner);
        var sight = ((IFlaggable)taken).ScoutingRadius;
        Assert.All(
            state.Map.Positions(0).Where(p => FogOfWar.IsWithinRadius(entrance, p, sight)),
            p => Assert.True(state.Fog.IsExplored(Blue, p), $"{p} is within {sight} of the entrance {entrance}"));
        Assert.False(state.Fog.IsExplored(Blue, entrance.Offset(0, -sight - 1)));
        Assert.Contains(revealed, r => r.Player == Blue && r.Positions.Contains(beyondTheHero));
        Assert.DoesNotContain(revealed, r => r.Player == Red);
        Assert.False(state.Fog.IsExplored(Red, entrance));
    }

    [Fact]
    public void Refog_AGarrisonTaken_WatchesForItsNewOwner_AndTheLoserSeesTheFlagFallButNoMore()
    {
        var state = Create(Refog, Strip);
        var garrison = Add<MapGarrison>(state, BuiltInMapObjects.Garrison, 14, 1); // entrance (15,1), out of both heroes' start sights
        garrison.Owner = Blue;
        var bravo = state.GetHero(B);
        bravo.Position = new MapPosition(20, 1);
        var session = Start(state, revealAll: false);
        session.EndTurn();
        var entrance = garrison.VisitPosition;
        Assert.True(state.Fog.IsInSight(Blue, entrance));

        session.MoveTo(B, entrance); // empty, so Red's hero flags it

        Assert.Equal(Red, garrison.Owner);
        Assert.Equal(Red, state.Memory.Get(Blue, garrison.Id)!.Owner); // Blue's routes no longer count on the pass (ADR-542)
        Assert.False(state.Fog.IsInSight(Blue, entrance));
        Assert.False(state.CanSee(Blue, bravo));
        Assert.True(state.Fog.IsExplored(Blue, entrance));

        session.EndTurn();
        session.EndTurn();
        session.MoveTo(B, new MapPosition(25, 1)); // its hero gone, the garrison alone watches the pass
        Assert.True(state.Fog.IsInSight(Red, entrance));
        foreach (var player in state.Players)
        {
            Assert.Empty(state.Memory.Refresh(state, player.Id));
        }
    }

    [Fact]
    public void Refog_ADefeatedPlayersGarrison_GoesNeutral_AndWatchesForNobody()
    {
        var state = Create(Refog, Strip);
        var garrison = Add<MapGarrison>(state, BuiltInMapObjects.Garrison, 14, 1);
        garrison.Owner = Red;
        state.Setup.SetRules(new ScenarioRules([], [ScenarioCondition.TimeLimit(2, Red)]));
        var session = Start(state, revealAll: false);
        Assert.True(state.Fog.IsInSight(Red, garrison.VisitPosition));

        for (var i = 0; i < 4; i++)
        {
            session.EndTurn();
        }

        Assert.True(state.GetPlayer(Red).IsDefeated);
        Assert.Null(garrison.Owner);
        Assert.Null(state.Memory.Get(Red, garrison.Id)!.Owner);
        Assert.False(state.Fog.IsInSight(Red, garrison.VisitPosition));
        Assert.False(state.Fog.IsExplored(Blue, garrison.VisitPosition));
    }

    [Theory]
    [InlineData("duel", FogMode.ShroudWithRefog, 1UL)]
    [InlineData("duel", FogMode.PermanentReveal, 2UL)]
    [InlineData("ffa-4", FogMode.ShroudWithRefog, 3UL)]
    public void InAComputerGame_MemoryAfterEachTurn_IsWhatAFullLookAroundWouldGive(string template, FogMode fog, ulong seed)
    {
        // Object events re-read only their object and sight changes only the tiles that came into sight (ADR-440): after every turn of a
        // whole game a full look around must find nothing new, and each remembered object is found on its cells.
        var found = BuiltInTemplates.Find(template)!;
        var setups = Enumerable.Range(0, found.MaxPlayers).Select(slot => new PlayerSetup(slot, $"P{slot}", IsHuman: false, PlayerSetup.RandomTown)).ToList();
        var (state, _) = MapGenerator.Build(found, 72, seed, setups, new GameOptions(FogMode: fog, Seed: seed, RefogMargin: 2));
        var session = new GameSession(state);
        var ai = new AdventureAi(session, controlHumanSlots: true);
        session.Start();
        var forgotten = 0;
        session.Events.Subscribe<KnownObjectsChanged>(e => forgotten += e.Objects.Count(id => state.Memory.Get(e.Player, id) is null));
        while (!state.IsOver && state.Date.AbsoluteDay <= 14)
        {
            Assert.Equal(1, ai.PlayTurns(limit: 1));
            foreach (var player in state.Players.Where(p => state.HasPlayer(p.Id)))
            {
                Assert.Empty(state.Memory.Refresh(state, player.Id));
                Assert.DoesNotContain(state.Memory.Of(player.Id), k => state.FindObject(k.Id) is null && k.Cells().Any(c => state.Fog.IsInSight(player.Id, c)));
                var bodies = state.Memory.Of(player.Id).SelectMany(k => k.Cells().Select(cell => (cell, k.Id))).ToLookup(c => c.cell, c => c.Id);
                foreach (var cell in bodies)
                {
                    Assert.Contains(state.Memory.At(player.Id, cell.Key)!.Id, cell);
                }
            }
        }

        Assert.True(forgotten > 0, "no remembered object was seen gone");
    }

    [Fact]
    public void Minimap_HidesUnexploredTilesAndMarksHeroes()
    {
        var session = Start(Create(WithHeroes(('A', 0, 0), ('B', 19, 11))), revealAll: false);

        var cells = Minimap.Build(session.State, Blue, level: 0);

        Assert.Equal(new MinimapCell(true, TerrainType.Grass, MinimapMarker.Hero, Blue), cells[0]);
        Assert.False(cells[(11 * 20) + 19].Explored);
        Assert.True(Minimap.Build(session.State, null, 0)[(11 * 20) + 19] is { Explored: true, Marker: MinimapMarker.Hero });
    }
}
