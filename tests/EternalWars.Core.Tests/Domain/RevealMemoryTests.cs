using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Magic;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Pathfinding;
using EternalWars.Core.Domain.Visibility;
using EternalWars.Core.Events;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Domain;

/// <summary>
/// What a reveal shows, the player has seen at that moment: under refog an Observatory, a Cartographer or View Terrain explores ground without
/// putting it in sight, and the objects on it are remembered as they are then, so the player's routes (planned over the memory, ADR-542) go round
/// them; what changes there afterwards stays unseen until it is in sight or shown again.
/// </summary>
public class RevealMemoryTests
{
    private static readonly GameOptions Refog = new(FogMode.ShroudWithRefog, RefogMargin: 0);

    /// <summary>Behind the monster and the wall, inside the Observatory's reach.</summary>
    private static readonly MapPosition Target = new(22, 4);

    private sealed record World(GameSession Session, MonsterGuard Monster, Scenery Wall, MapObject Revealer)
    {
        public GameState State => Session.State;
    }

    /// <summary>
    /// A 40×9 field: Blue's A at (3, 2) below the revealer's entrance (3, 1); a monster at (16, 1) guarding rows 0–2 and a wall on (16, 3..5), both
    /// beyond A's sight (5) and within the Observatory's reach (20); Red's B, five Seraphs, in the far corner. Red has scouted everything before.
    /// </summary>
    private static World Field(GameOptions options, string revealer, bool rock = false)
    {
        var rows = Enumerable.Repeat(new string('.', 40), 9).Select(r => r.ToCharArray()).ToArray();
        rows[2][3] = 'A';
        rows[8][36] = 'B';
        if (rock) rows[1][12] = '#';
        var state = Create(options, [.. rows.Select(r => new string(r))]);
        var site = Add<MapObject>(state, revealer, 2, 0);
        var monster = Add<MonsterGuard>(state, BuiltInMapObjects.Monster, 16, 1);
        (monster.Creature, monster.Count, monster.Disposition, monster.NeverFlees) = (BuiltInCreatures.Footman, 1, GuardDisposition.Savage, true);
        var wall = Add<Scenery>(state, "scenery.wall.v3", 16, 3);
        state.GetHero(B).Army.Set(0, new CreatureStack(BuiltInCreatures.Seraph, 5));
        var hero = state.GetHero(A);
        hero.HasSpellBook = true;
        hero.Knowledge = 10;
        hero.Learn(AdventureMagic.ViewTerrain);
        state.Fog.RevealAll(Red);
        var session = Start(state, revealAll: false);
        state.GetPlayer(Blue).Resources = new ResourceSet(Gold: 50_000);
        foreach (var mapObject in state.Objects)
        {
            state.Memory.Set(Red, KnownObject.Of(mapObject)); // Red scouted the land before (ADR-542)
        }

        Assert.Null(state.Memory.Get(Blue, monster.Id));
        Assert.Null(state.Memory.Get(Blue, wall.Id));
        return new World(session, monster, wall, site);
    }

    [Theory]
    [InlineData(BuiltInMapObjects.Observatory, false)]
    [InlineData(BuiltInMapObjects.SurfaceCartographer, true)]
    public void OnlyThePurchasedMapShowsTheMonsterBehindRock(string revealer, bool shown)
    {
        var world = Field(Refog, revealer, rock: true);
        Reveal(world);
        Assert.True(world.State.Fog.IsExplored(Blue, new MapPosition(12, 1)));
        Assert.Equal(shown, world.State.Fog.IsExplored(Blue, new MapPosition(16, 1)));
        Assert.Equal(shown, world.State.Memory.Get(Blue, world.Monster.Id) is not null);
    }

    /// <summary>A visits the revealer (buying the Cartographer's map).</summary>
    private static void Reveal(World world)
    {
        world.Session.Step(A, Direction.North);
        if (world.Revealer is Cartographer)
        {
            world.Session.Execute(new AnswerCartographerCommand(Blue, Buy: true)).ThrowIfRejected();
        }
    }

    [Theory]
    [InlineData(BuiltInMapObjects.Observatory)]
    [InlineData(BuiltInMapObjects.SurfaceCartographer)]
    public void UnderRefog_ARevealsObjects_AreRemembered_AndTheRouteGoesRoundThem(string revealer)
    {
        var world = Field(Refog, revealer);
        var state = world.State;
        var told = new List<KnownObjectsChanged>();
        world.Session.Events.Subscribe<KnownObjectsChanged>(e => { if (e.Player == Blue) told.Add(e); });

        Reveal(world);

        Assert.True(state.Fog.IsExplored(Blue, world.Monster.Position));
        Assert.False(state.Fog.IsInSight(Blue, world.Monster.Position));
        Assert.Equal(world.Monster.Position, state.Memory.Get(Blue, world.Monster.Id)?.Position);
        Assert.Equal(1, state.Memory.Get(Blue, world.Monster.Id)?.LastSeenDay);
        Assert.Equal(world.Wall.Position, state.Memory.Get(Blue, world.Wall.Id)?.Position);
        Assert.Contains(told, e => e.Objects.Contains(world.Monster.Id) && e.Objects.Contains(world.Wall.Id));
        AssertRoundThem(world, world.Session.Movement.FindPath(A, Target));
    }

    [Fact]
    public void UnderRefog_AMonsterBeatenOnRevealedGround_StaysRemembered_UntilItsPlaceIsInSight()
    {
        var world = Field(Refog, BuiltInMapObjects.Observatory);
        Reveal(world);
        var before = Steps(world.Session.Movement.FindPath(A, Target));

        Beaten(world);

        Assert.NotNull(world.State.Memory.Get(Blue, world.Monster.Id));
        Assert.Equal(before, Steps(world.Session.Movement.FindPath(A, Target)));

        NextTurnOf(world.Session, Blue);
        Walk(world.Session, A, new MapPosition(11, 1)); // the monster's place in sight

        Assert.Null(world.State.Memory.Get(Blue, world.Monster.Id));
    }

    [Fact]
    public void UnderRefog_AMonsterBeatenOnRevealedGround_IsForgotten_WhenAnotherRevealShowsItsPlace()
    {
        var world = Field(Refog, BuiltInMapObjects.Observatory);
        Reveal(world);
        Beaten(world);
        NextTurnOf(world.Session, Blue);
        Walk(world.Session, A, new MapPosition(6, 1)); // sight to x 11: the monster's place still out of it
        Assert.NotNull(world.State.Memory.Get(Blue, world.Monster.Id));

        world.Session.Execute(new CastAdventureSpellCommand(Blue, A, AdventureMagic.ViewTerrain, null)).ThrowIfRejected(); // radius 12

        Assert.False(world.State.Fog.IsInSight(Blue, world.Monster.Position));
        Assert.Null(world.State.Memory.Get(Blue, world.Monster.Id));
        Assert.Equal(world.State.Date.AbsoluteDay, world.State.Memory.Get(Blue, world.Wall.Id)?.LastSeenDay);
    }

    [Fact]
    public void UnderPermanentReveal_ARevealsObjects_AreRememberedLive()
    {
        var world = Field(GameOptions.Default, BuiltInMapObjects.Observatory);

        Reveal(world);
        AssertRoundThem(world, world.Session.Movement.FindPath(A, Target));
        Beaten(world);

        Assert.Null(world.State.Memory.Get(Blue, world.Monster.Id)); // explored is in sight: the memory follows the live map
    }

    private static void AssertRoundThem(World world, HeroPath? route)
    {
        Assert.NotNull(route);
        Assert.Equal(Target, route.Destination);
        var wall = world.Wall.OccupiedCells().Select(c => c.Position).ToHashSet();
        Assert.DoesNotContain(route.Steps, s => wall.Contains(s.Position) || world.State.IsGuarded(s.Position));
    }

    /// <summary>Red's B beats the monster on its turn, out of Blue's sight under refog.</summary>
    private static void Beaten(World world)
    {
        NextTurnOf(world.Session, Red);
        world.State.GetHero(B).MovementPoints = 10_000;
        world.Session.MoveTo(B, world.Monster.Position);
        world.Session.AutoResolve();
        world.Session.TakeLevelUps();
        Assert.Null(world.State.FindObject(world.Monster.Id));
        Assert.True(world.State.Options.FogMode != FogMode.ShroudWithRefog || !world.State.CanSee(Blue, world.State.GetHero(B)), "Blue saw the fight");
    }

    private static string Steps(HeroPath? path) =>
        path is null ? "none" : string.Join(" ", path.Steps.Select(s => $"{s.Position.X},{s.Position.Y}/{s.TotalCost}/{s.Day}"));

    private static void Walk(GameSession session, HeroId hero, MapPosition to)
    {
        session.State.GetHero(hero).MovementPoints = 10_000;
        Assert.True(session.MoveTo(hero, to).Arrived);
    }

    private static void NextTurnOf(GameSession session, PlayerId player)
    {
        do
        {
            session.EndTurn();
        }
        while (session.State.CurrentPlayer.Id != player);
    }
}
