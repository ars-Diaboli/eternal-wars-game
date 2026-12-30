using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Cursors;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Info;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Domain.Pathfinding;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Domain.Turns;
using EternalWars.Core.Domain.Visibility;
using static EternalWars.Core.Tests.TestWorld;
using RouteEnd = EternalWars.Core.Domain.Cursors.RouteEnd;

namespace EternalWars.Core.Tests.Domain;

/// <summary>
/// The fog hides what changes out of sight: whatever the world does where Blue cannot see, every answer the adventure map gets from the core
/// about a tile out of Blue's sight stays as it was (the cursor, the route's end mark, the information window, the hover card and status
/// line, the route and its days), and so does what the map draws of every object Blue remembers (its caption, a monster's figure, its flag).
/// Blue's hero A walks past a monster, a pile, a mine, a deposit, a dwelling and a town and back, so it remembers them under the fog; then Red's hero B changes the world there, out of Blue's sight, in each way the rules allow.
/// </summary>
public class FogInvarianceTests
{
    /// <summary>Where Blue's hero comes back to: every cell from x 16 on is out of its sight.</summary>
    private static readonly MapPosition Home = new(8, 8);

    /// <summary>A tile Blue remembers as empty ground.</summary>
    private static readonly MapPosition Empty = new(20, 10);

    /// <summary>What Blue is told before any change: every world <see cref="Remembered"/> builds is the same, so it is worked out once.</summary>
    private static readonly Lazy<Told> Before = new(() =>
    {
        var world = Remembered();
        var hidden = Hidden(world.State);
        var routes = Routes(world.Session, hidden);
        return new Told(hidden, routes, Answers(world.State, routes), RouteAnswers(world.State, routes), Shown(world.State));
    });

    private sealed record World(GameSession Session, MonsterGuard Monster, ResourcePile Pile, Mine Mine, Deposit Deposit, CreatureDwelling Dwelling, Town Town)
    {
        public GameState State => Session.State;
    }

    /// <summary>The cells out of Blue's sight, A's routes to them, what the core says about them, and what the map draws of what Blue remembers.</summary>
    private sealed record Told(
        List<MapPosition> Hidden, Dictionary<MapPosition, HeroPath?> Routes, List<string> Answers, List<string> RouteAnswers, List<string> Shown);

    /// <summary>
    /// Day 1 A walks east along row 8 and sees everything, day 2 it walks home; Red's turn on day 7 (A rested, so its movement is a whole day's
    /// as it will be on day 8) is where each change starts.
    /// </summary>
    private static World Remembered()
    {
        var rows = Enumerable.Repeat(new string('.', 40), 17).Select(r => r.ToCharArray()).ToArray();
        rows[Home.Y][Home.X] = 'A';
        rows[15][17] = 'B';
        var state = Create(new GameOptions(FogMode.ShroudWithRefog, RefogMargin: 2), [.. rows.Select(r => new string(r))]);
        state.GetHero(B).Army.Set(0, new CreatureStack(BuiltInCreatures.Seraph, 5));
        state.GetPlayer(Red).Resources = new ResourceSet(Gold: 5000, Ore: 10);
        var monster = Add<MonsterGuard>(state, BuiltInMapObjects.Monster, 17, 4);
        (monster.Creature, monster.Count, monster.Disposition, monster.NeverFlees) = (BuiltInCreatures.Footman, 1, GuardDisposition.Savage, true);
        var pile = Add<ResourcePile>(state, BuiltInMapObjects.PileId(ResourceType.Gold), 18, 12);
        var mine = Add<Mine>(state, BuiltInMapObjects.MineId(ResourceType.Gold), 20, 3);
        var deposit = Add<Deposit>(state, DepositRules.Id(ResourceType.Crystal), 24, 11);
        var dwelling = AddDwelling(state, BuiltInCreatures.Footman, 16, 9);
        var town = AddTown(state, TownIds.Haven, 25, 1);
        state.Fog.RevealAll(Red); // Red's routes go anywhere; what it has in sight is still its heroes' and towns'
        var session = Start(state, revealAll: false);
        foreach (var mapObject in state.Objects)
        {
            state.Memory.Set(Red, KnownObject.Of(mapObject)); // Red scouted the land before: its routes know the objects (ADR-542)
        }

        while (state.GetHero(A).Position.X < 22)
        {
            Assert.Equal(MoveResult.Moved, session.Step(A, Direction.East)); // a route goes only over explored ground
        }

        session.EndTurn();
        session.EndTurn();
        Assert.True(session.MoveTo(A, Home).Arrived);
        while (state.Date.AbsoluteDay < 7 || state.CurrentPlayer.Id != Red)
        {
            session.EndTurn();
        }

        foreach (var mapObject in new MapObject[] { monster, pile, mine, deposit, dwelling, town })
        {
            Assert.NotNull(state.Memory.Get(Blue, mapObject.Id));
            Assert.DoesNotContain(mapObject.OccupiedCells(), c => state.Fog.IsInSight(Blue, c.Position));
        }

        return new World(session, monster, pile, mine, deposit, dwelling, town);
    }

    /// <summary>The changes Red makes out of Blue's sight, by name, each a list of steps: after each step Blue is told what it was before.</summary>
    private static Action<World>[] Changes(string change) => change switch
    {
        "monster beaten" => [w => Fight(w, w.Monster.Position)],
        "pile taken" => [w =>
        {
            Assert.Equal(MoveResult.CollectedFromAdjacent, w.Session.MoveTo(B, w.Pile.Position).StopReason);
            Assert.Null(w.State.FindObject(w.Pile.Id));
        }],
        "deposit bought, a mine now" =>
        [
            w =>
            {
                w.Session.MoveTo(B, w.Deposit.VisitPosition);
                w.Session.Execute(new AnswerDepositCommand(Red, Buy: true)).ThrowIfRejected();
                Assert.IsType<Mine>(w.State.GetObject(w.Deposit.Id));
            },
        ],
        "mine flagged" => [w => Assert.True(w.Session.Visit(B, w.Mine).StopReason == MoveResult.CollectedFromAdjacent && w.Mine.Owner == Red)],
        "dwelling flagged" => [FlagDwelling],
        "town taken" => [w => Assert.True(w.Session.MoveTo(B, w.Town.VisitPosition).Arrived && w.Town.Owner == Red)],
        "hero comes and goes" =>
        [
            w => Assert.True(w.Session.MoveTo(B, Empty).Arrived),
            w => Assert.True(w.Session.MoveTo(B, new MapPosition(30, 14)).Arrived),
        ],
        "monster appears" =>
        [
            w =>
            {
                var before = w.State.Objects.Count;
                w.State.NextWeekEvent = new WeekEvent(WeekEventKind.MonthOfCreature, BuiltInCreatures.Wolf);
                w.Session.EndTurn(); // day 8, a new week: a month of the Wolf spawns a stack beside one of the objects
                Assert.Equal(before + 1, w.State.Objects.Count);
            },
        ],
        _ => throw new ArgumentOutOfRangeException(nameof(change), change, null),
    };

    private static void FlagDwelling(World world)
    {
        Assert.Equal(MoveResult.CollectedFromAdjacent, world.Session.Visit(B, world.Dwelling).StopReason);
        Assert.Equal(Red, world.Dwelling.Owner);
        Assert.Null(world.State.HeroAt(world.Dwelling.VisitPosition));
    }

    private static void Fight(World world, MapPosition target)
    {
        world.Session.MoveTo(B, target);
        world.Session.AutoResolve();
        world.Session.TakeLevelUps();
        Assert.Null(world.State.FindObject(world.Monster.Id));
    }

    [Theory]
    [Trait("Category", "Guard")]
    [InlineData("monster beaten")]
    [InlineData("pile taken")]
    [InlineData("deposit bought, a mine now")]
    [InlineData("mine flagged")]
    [InlineData("dwelling flagged")]
    [InlineData("town taken")]
    [InlineData("hero comes and goes")]
    [InlineData("monster appears")]
    public void OutOfSight_TheCursorTheEndMarkTheWindowAndTheHoverCard_StayAsTheyWere(string change)
    {
        var world = Remembered();
        Assert.Equal(Before.Value.Hidden, Hidden(world.State));

        foreach (var step in Changes(change))
        {
            step(world);
            AssertUnseen(world);
            AssertSame(Before.Value.Answers, Answers(world.State, Before.Value.Routes));
        }
    }

    [Theory]
    [Trait("Category", "Guard")]
    [InlineData("monster beaten")]
    [InlineData("pile taken")]
    [InlineData("deposit bought, a mine now")]
    [InlineData("mine flagged")]
    [InlineData("dwelling flagged")]
    [InlineData("town taken")]
    [InlineData("hero comes and goes")]
    [InlineData("monster appears")]
    public void OutOfSight_TheRoutesAndTheirDays_StayAsTheyWere(string change)
    {
        var world = Remembered();

        foreach (var step in Changes(change))
        {
            step(world);
            AssertSame(Before.Value.RouteAnswers, RouteAnswers(world.State, Routes(world.Session, Before.Value.Hidden)));
        }
    }

    [Theory]
    [Trait("Category", "Guard")]
    [InlineData("monster beaten")]
    [InlineData("pile taken")]
    [InlineData("deposit bought, a mine now")]
    [InlineData("mine flagged")]
    [InlineData("dwelling flagged")]
    [InlineData("town taken")]
    [InlineData("hero comes and goes")]
    [InlineData("monster appears")]
    public void OutOfSight_WhatTheMapDrawsOfARememberedObject_StaysAsItWas(string change)
    {
        // The map view draws a remembered object from its KnownObject alone (ADR-541): its caption, a monster's figure, its flag.
        var world = Remembered();
        Assert.Equal(Before.Value.Shown, Shown(world.State));

        foreach (var step in Changes(change))
        {
            step(world);
            AssertUnseen(world);
            AssertSame(Before.Value.Shown, Shown(world.State));
        }
    }

    [Fact]
    public void WhatTheMapDraws_ShowsTheChanges_OnceBlueSeesThemAgain()
    {
        var world = Remembered();
        Assert.Contains($"{world.Monster.Id} caption Footman figure {BuiltInCreatures.Footman} flag -", Before.Value.Shown);
        Fight(world, world.Monster.Position);
        NextTurnOf(world, Red);
        FlagDwelling(world);
        NextTurnOf(world, Red);
        Assert.True(world.Session.MoveTo(B, world.Town.VisitPosition).Arrived && world.Town.Owner == Red);
        Assert.Equal(Before.Value.Shown, Shown(world.State));

        NextTurnOf(world, Blue);
        Assert.True(world.Session.MoveTo(A, new MapPosition(22, 8)).Arrived);
        var shown = Shown(world.State);
        Assert.DoesNotContain(shown, line => line.StartsWith($"{world.Monster.Id} ", StringComparison.Ordinal)); // beaten: gone from Blue's map
        Assert.Contains($"{world.Dwelling.Id} caption Footman dwelling figure - flag {Red}", shown);
        Assert.Contains($"{world.Town.Id} caption {world.Town.Name} figure - flag {Red}", shown);
    }

    [Fact]
    [Trait("Category", "Guard")]
    public void ABeatenMonster_StillShowsAttack_AndATakenPile_APickUp()
    {
        var world = Remembered();
        var toMonster = Before.Value.Routes[world.Monster.Position]!;
        var toPile = Before.Value.Routes[world.Pile.Position]!;

        Fight(world, world.Monster.Position);
        world.Session.MoveTo(B, world.Pile.Position);

        Assert.Null(world.State.FindObject(world.Pile.Id));
        Assert.Equal(GameCursor.Attack, AdventureCursors.For(world.State, Blue, A, world.Monster.Position, toMonster, spellAimed: false).Cursor);
        Assert.Equal(RouteEnd.Attack, AdventureCursors.RouteEndOf(world.State, Blue, toMonster));
        Assert.Equal(RouteEnd.PickUp, AdventureCursors.RouteEndOf(world.State, Blue, toPile));
    }

    /// <summary>Ends turns until <paramref name="player"/>'s next one.</summary>
    private static void NextTurnOf(World world, PlayerId player)
    {
        do
        {
            world.Session.EndTurn();
        }
        while (world.State.CurrentPlayer.Id != player);
    }

    /// <summary>The cells of the map out of Blue's sight now.</summary>
    private static List<MapPosition> Hidden(GameState state) =>
    [
        .. Enumerable.Range(0, state.Map.Height)
            .SelectMany(y => Enumerable.Range(0, state.Map.Width).Select(x => new MapPosition(x, y)))
            .Where(cell => !state.Fog.IsInSight(Blue, cell)),
    ];

    /// <summary>The route A's player would be shown to each cell, as the front-end finds it.</summary>
    private static Dictionary<MapPosition, HeroPath?> Routes(GameSession session, IEnumerable<MapPosition> cells) =>
        cells.ToDictionary(cell => cell, cell => session.Movement.FindPath(A, cell));

    /// <summary>What the core tells Blue about each cell, with A chosen and its route there as it was found (null: none).</summary>
    private static List<string> Answers(GameState state, IReadOnlyDictionary<MapPosition, HeroPath?> routes)
    {
        var told = new List<string>();
        foreach (var (cell, route) in routes)
        {
            told.Add($"{cell} cursor {AdventureCursors.For(state, Blue, A, cell, route, spellAimed: false)}");
            told.Add($"{cell} pointer {AdventureCursors.For(state, Blue, null, cell, null, spellAimed: false)}");
            told.Add($"{cell} route end {(route is null ? "-" : AdventureCursors.RouteEndOf(state, Blue, route).ToString())}");
            told.Add($"{cell} window {Text(InfoSheets.MapCell(state, Blue, cell, detailed: false))}");
            told.Add($"{cell} detailed window {Text(InfoSheets.MapCell(state, Blue, cell, detailed: true))}");
            told.Add($"{cell} hover {(MapDescriptions.At(state, Blue, cell) is { } d ? $"{d.Name} | {d.Holder} | {d.Status}" : "-")}");
        }

        return told;
    }

    /// <summary>Each cell's route (every step's cell, cost so far and day), the status line's words for it, and the cursor it gives.</summary>
    private static List<string> RouteAnswers(GameState state, IReadOnlyDictionary<MapPosition, HeroPath?> routes) =>
    [
        .. routes.Select(r => r.Value is not { } route
            ? $"{r.Key} no route; cursor {AdventureCursors.For(state, Blue, A, r.Key, null, spellAimed: false)}"
            : $"{r.Key} {string.Join(" ", route.Steps.Select(s => $"{s.Position.X},{s.Position.Y}/{s.TotalCost}/{s.Day}"))}; {MoveOutcomeText.Route(route)}; "
                + $"cursor {AdventureCursors.For(state, Blue, A, r.Key, route, spellAimed: false)}"),
    ];

    /// <summary>What the map draws of each object Blue remembers, as the map view reads it: its caption, a monster's figure, its flag (ADR-541).</summary>
    private static List<string> Shown(GameState state) =>
    [
        .. state.Memory.Of(Blue).OrderBy(k => k.Id.Value).Select(k =>
            $"{k.Id} caption {MapCaptions.Of(k, state.Creatures) ?? "-"} figure "
            + $"{(k.Definition.Kind == MapObjectKind.Monster && k.Look.Creature is { } figure ? figure.Value : "-")} flag {k.Owner?.ToString() ?? "-"}"),
    ];

    private static string Text(InfoSheet? sheet) => sheet is null ? "-" : $"{sheet.Title} | {sheet.Kind} | {string.Join(" / ", sheet.Lines)}";

    private static void AssertUnseen(World world) =>
        Assert.True(world.State.MapHero(B) is not { } hero || !world.State.CanSee(Blue, hero), "Red's hero came into Blue's sight");

    /// <summary>The answers are the same, or the first few that differ are named.</summary>
    private static void AssertSame(List<string> before, List<string> after)
    {
        var changed = before.Zip(after).Where(p => p.First != p.Second).Take(6).Select(p => $"was: {p.First}\nnow: {p.Second}").ToList();
        Assert.True(changed.Count == 0 && before.Count == after.Count, string.Join("\n", changed));
    }
}
