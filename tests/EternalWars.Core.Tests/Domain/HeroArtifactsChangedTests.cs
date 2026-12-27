using EternalWars.Core.Data.Maps;
using EternalWars.Core.Data.Records;
using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Artifacts;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Decisions;
using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.MapEvents;
using EternalWars.Core.Domain.MapEvents.Actions;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Events;
using static EternalWars.Core.Tests.Domain.ObjectVisitWorld;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Domain;

/// <summary>
/// Every way a hero's artifacts change publishes one <see cref="HeroArtifactsChanged"/> per hero changed, after the events that say how, and the
/// hero's <see cref="Hero.Bonus"/> follows by itself: nothing refreshes it by hand.
/// </summary>
public sealed class HeroArtifactsChangedTests
{
    private const string Magi = "ring-of-the-magi";
    private static readonly ArtifactId[] MagiPieces = ["ring-of-conjuring", "collar-of-conjuring", "cape-of-conjuring"];
    private static readonly ArtifactId[] FullBackpack = [.. Enumerable.Repeat(new ArtifactId("iron-band"), ArtifactSlots.BackpackSize)];
    private static readonly ArtifactId Minor = ArtifactCatalog.Default.OfTier(ArtifactTier.Minor).OrderBy(a => a.Id).First().Id;

    private static Hero Outfit(GameState state, HeroId id, ArtifactId[]? worn = null, ArtifactId[]? backpack = null)
    {
        var hero = state.GetHero(id);
        hero.Artifacts.ReplaceWith(worn ?? [], backpack ?? [], state.Artifacts);
        return hero;
    }

    /// <summary>A and C of Blue met: their exchange is open.</summary>
    private static GameSession Meeting(Action<GameState> outfit)
    {
        var state = Create("AC.B");
        outfit(state);
        var session = Start(state);
        session.Step(A, Direction.East);
        Assert.IsType<HeroExchangeDecision>(state.PendingDecision);
        return session;
    }

    private static GameSession Alone(ArtifactId[]? worn = null, ArtifactId[]? backpack = null)
    {
        var state = Create("A..B");
        Outfit(state, A, worn, backpack);
        return Start(state);
    }

    private static void Run(GameSession session, GameCommand command) => session.Execute(command).ThrowIfRejected();

    private static void MapEvent(GameSession session, ArtifactAction action)
    {
        var hero = session.State.GetHero(A);
        var run = new MapEventRun(new MapEventDefinition("test", MapEventKind.Player, [action]), Blue, hero.Id, null, null, startOfTurn: false);
        MapEventActionHandlers.For(action).Apply(new MapEventActionContext(session.MapEvents, run, hero, null), action);
    }

    /// <summary>Each path: a game set up, then what changes the artifacts (only its events are heard).</summary>
    private static (GameSession Session, Action Act) Case(string path)
    {
        GameSession session;
        switch (path)
        {
            case "pickup":
            {
                var state = Create("A.B");
                Add<ArtifactPickup>(state, BuiltInMapObjects.ArtifactId(ArtifactTier.Minor), 1, 0).Artifact = "rusted-blade";
                session = Start(state);
                return (session, () => session.MoveTo(A, new MapPosition(1, 0)));
            }

            case "pickup, backpack full":
            {
                var state = Create("A.B");
                Add<ArtifactPickup>(state, BuiltInMapObjects.ArtifactId(ArtifactTier.Minor), 1, 0).Artifact = "rusted-blade";
                Outfit(state, A, backpack: FullBackpack);
                session = Start(state);
                return (session, () => session.MoveTo(A, new MapPosition(1, 0)));
            }

            case "equip":
                session = Alone(backpack: ["centaurs-ax"]);
                return (session, () => Run(session, new EquipArtifactCommand(Blue, A, "centaurs-ax")));
            case "equip, swapping the worn one":
                session = Alone(worn: ["rusted-blade"], backpack: ["centaurs-ax"]);
                return (session, () => Run(session, new EquipArtifactCommand(Blue, A, "centaurs-ax")));
            case "unequip":
                session = Alone(worn: ["centaurs-ax"]);
                return (session, () => Run(session, new UnequipArtifactCommand(Blue, A, "centaurs-ax")));
            case "unequip all":
                session = Alone(worn: ["centaurs-ax", "iron-band", "scholars-cap"]);
                return (session, () => Run(session, new UnequipAllCommand(Blue, A)));
            case "assemble a relic":
                session = Alone(worn: MagiPieces);
                return (session, () => Run(session, new AssembleRelicCommand(Blue, A, Magi)));
            case "take a worn relic apart":
                session = Alone(worn: [Magi]);
                return (session, () => Run(session, new TakeRelicApartCommand(Blue, A, Magi)));
            case "take a carried relic apart":
                session = Alone(backpack: [Magi]);
                return (session, () => Run(session, new TakeRelicApartCommand(Blue, A, Magi)));
            case "give a carried one":
                session = Meeting(state => Outfit(state, A, backpack: ["iron-band"]));
                return (session, () => Run(session, new GiveArtifactCommand(Blue, A, "iron-band", C)));
            case "give a worn one to wear":
                session = Meeting(state =>
                {
                    Outfit(state, A, worn: ["centaurs-ax"]);
                    Outfit(state, C, worn: ["rusted-blade"]);
                });
                return (session, () => Run(session, new GiveArtifactCommand(Blue, A, "centaurs-ax", C, Worn: true, Wear: true)));
            case "give all":
                session = Meeting(state =>
                {
                    Outfit(state, A, worn: ["centaurs-ax", "scholars-cap", "iron-band"], backpack: ["pilgrims-boots"]);
                    Outfit(state, C, worn: ["rusted-blade"]);
                });
                return (session, () => Run(session, new TransferArtifactsCommand(Blue, A, C, ArtifactTransfer.All)));
            case "give the backpack":
                session = Meeting(state => Outfit(state, A, backpack: ["pilgrims-boots", "iron-band"]));
                return (session, () => Run(session, new TransferArtifactsCommand(Blue, A, C, ArtifactTransfer.Backpack)));
            case "swap the worn sets":
                session = Meeting(state =>
                {
                    Outfit(state, A, worn: MagiPieces[..2]);
                    Outfit(state, C, worn: ["centaurs-ax", MagiPieces[2]]);
                });
                return (session, () => Run(session, new TransferArtifactsCommand(Blue, A, C, ArtifactTransfer.SwapWorn)));
            case "revert an exchange":
                session = Meeting(state => Outfit(state, A, worn: ["centaurs-ax"], backpack: ["iron-band"]));
                Run(session, new TransferArtifactsCommand(Blue, A, C, ArtifactTransfer.All));
                return (session, () => Run(session, new RevertExchangeCommand(Blue)));
            case "loot":
            {
                var state = Create("A.B");
                state.GetHero(A).Army.Set(0, new CreatureStack(BuiltInCreatures.Champion, 10));
                Outfit(state, B, worn: ["centaurs-ax", Magi], backpack: ["iron-band"]);
                session = Start(state);
                return (session, () =>
                {
                    session.MoveTo(A, new MapPosition(2, 0));
                    session.AutoResolve();
                });
            }

            case "loot, none fits":
            {
                var state = Create("A.B");
                state.GetHero(A).Army.Set(0, new CreatureStack(BuiltInCreatures.Champion, 10));
                Outfit(state, A, backpack: FullBackpack);
                Outfit(state, B, backpack: ["rusted-blade"]);
                session = Start(state);
                return (session, () =>
                {
                    session.MoveTo(A, new MapPosition(2, 0));
                    session.AutoResolve();
                });
            }

            case "sacrifice at an altar":
            {
                (session, var altar) = World<SacrificialAltar>(BuiltInMapObjects.SacrificialAltar, (state, _) =>
                {
                    state.GetHero(A).PreferredCreature = "haven.footman";
                    state.GetHero(A).Artifacts.AddToBackpack(Minor);
                });
                session.Step(A, Direction.North);
                var visited = session;
                return (session, () => Run(visited, new SacrificeArtifactCommand(Blue, altar.Id, Minor)));
            }

            case "buy from a merchant":
            {
                (session, var merchant) = World<ArtifactMerchant>(BuiltInMapObjects.ArtifactMerchant);
                session.Step(A, Direction.North);
                var visited = session;
                return (session, () => Run(visited, new BuyArtifactCommand(Blue, merchant.Id, 0)));
            }

            case "open a Pandora's Box of two artifacts":
            {
                var state = Create(".........", ".........", "...A.....", ".........", "C.......B");
                var box = Add<PandorasBox>(state, BuiltInMapObjects.PandorasBox, 3, 1);
                box.Contents = new BoxContents { Artifacts = ["centaurs-ax", "iron-band"] };
                session = Start(state);
                session.Step(A, Direction.North);
                var visited = session;
                return (session, () => Run(visited, new AnswerPandorasBoxCommand(Blue, Open: true)));
            }

            case "plunder Dragon City":
            {
                var state = Create("........", "........", "........", "...A....", ".......B");
                state.GetHero(A).Army.Set(0, new CreatureStack("dragon-utopia.black-dragon", 80));
                Add<CreatureBank>(state, BuiltInMapObjects.DragonCity, 2, 0);
                session = Start(state);
                return (session, () =>
                {
                    session.Step(A, Direction.North);
                    session.AutoResolve();
                });
            }

            case "a map event gives one":
                session = Alone();
                return (session, () => MapEvent(session, new ArtifactAction("centaurs-ax")));
            case "a map event takes one":
                session = Alone(worn: ["centaurs-ax"], backpack: ["centaurs-ax"]);
                return (session, () => MapEvent(session, new ArtifactAction("centaurs-ax", Take: true)));
            case "found (a chest, a sphinx, the Grail)":
                session = Alone();
                return (session, () => session.Artifacts.Grant(session.State.GetHero(A), "iron-band", ArtifactSource.Found));
            case "taken away (the Grail's building)":
                session = Alone(backpack: ["iron-band"]);
                return (session, () => session.Artifacts.Remove(session.State.GetHero(A), "iron-band"));
            default:
                throw new ArgumentOutOfRangeException(nameof(path), path, null);
        }
    }

    public static TheoryData<string> Paths =>
    [
        "pickup", "pickup, backpack full", "equip", "equip, swapping the worn one", "unequip", "unequip all", "assemble a relic",
        "take a worn relic apart", "take a carried relic apart", "give a carried one", "give a worn one to wear", "give all", "give the backpack",
        "swap the worn sets", "revert an exchange", "loot", "loot, none fits", "sacrifice at an altar", "buy from a merchant",
        "open a Pandora's Box of two artifacts", "plunder Dragon City", "a map event gives one", "a map event takes one",
        "found (a chest, a sphinx, the Grail)", "taken away (the Grail's building)",
    ];

    /// <summary>The heroes whose artifacts a path changes; the others none.</summary>
    private static readonly Dictionary<string, HeroId[]> Changed = new()
    {
        ["pickup, backpack full"] = [],
        ["loot, none fits"] = [],
        ["give a carried one"] = [A, C],
        ["give a worn one to wear"] = [A, C],
        ["give all"] = [A, C],
        ["give the backpack"] = [A, C],
        ["swap the worn sets"] = [A, C],
        ["revert an exchange"] = [A, C],
    };

    [Theory]
    [MemberData(nameof(Paths))]
    public void EveryChange_PublishesHeroArtifactsChangedOncePerHero_AfterItsOwnEvents_AndTheBonusFollows(string path)
    {
        var (session, act) = Case(path);
        var state = session.State;
        var before = Dolls(state);
        var heard = new List<IEvent>();
        using (session.Events.Subscribe<IEvent>(heard.Add))
        {
            act();
        }

        var after = Dolls(state);
        var changed = before.Where(b => after.TryGetValue(b.Key, out var now) && now != b.Value).Select(b => b.Key).Order().ToList();
        Assert.Equal(Changed.GetValueOrDefault(path, [A]).Select(h => h.Value).Order(), changed);

        var announced = heard.OfType<HeroArtifactsChanged>().Select(e => e.Hero.Value).ToList();
        Assert.Equal(changed, announced.Order()); // once for each hero changed, none for the others
        foreach (var hero in announced)
        {
            var at = heard.FindIndex(e => e is HeroArtifactsChanged c && c.Hero.Value == hero);
            Assert.DoesNotContain(heard.Skip(at + 1), e => Names(e).Contains(hero)); // after everything that says how
        }

        foreach (var hero in state.Heroes)
        {
            Assert.Equal(Fresh(state, hero), Picture(hero.Bonus));
        }
    }

    private static Dictionary<int, string> Dolls(GameState state) =>
        state.Heroes.Concat(state.GarrisonHeroes).ToDictionary(h => h.Id.Value, h => h.Artifacts.ToString());

    /// <summary>The heroes an event about artifacts names.</summary>
    private static IEnumerable<int> Names(IEvent e) => e switch
    {
        ArtifactGained g => [g.Hero.Value],
        ArtifactEquipped q => [q.Hero.Value],
        ArtifactUnequipped u => [u.Hero.Value],
        ArtifactGiven g => [g.From.Value, g.To.Value],
        ArtifactLost l => [l.Hero.Value],
        RelicAssembled r => [r.Hero.Value],
        RelicTakenApart r => [r.Hero.Value],
        _ => [],
    };

    /// <summary>What the bonus should be now, worked out from scratch.</summary>
    private static string Fresh(GameState state, Hero hero) =>
        Picture(ArtifactBonuses.Compute(state.Artifacts, hero.Artifacts) with { HomeTown = ProgressionService.TownOf(state, hero) });

    private static string Picture(ArtifactBonuses bonus) => $"{bonus.Describe()} | home {bonus.HomeTown}";

    // The editor ------------------------------------------------------------------------------------------------

    [Fact]
    public void TheEditorsArtifacts_PublishTheEventOnEachStep_AndTheBonusFollowsUndo()
    {
        var editor = TestEditor.World("A..B");
        var hero = editor.Scenario.GetHero(A);
        var heard = new List<HeroArtifactsChanged>();
        using var _ = editor.Events.Subscribe<HeroArtifactsChanged>(heard.Add);

        Assert.Equal(EditResult.Ok, editor.Heroes.SetArtifacts(A, ["centaurs-ax"], []));
        Assert.Equal(hero.Attack + 2, hero.TotalAttack);
        Assert.True(editor.Undo());
        Assert.Equal(hero.Attack, hero.TotalAttack);
        Assert.Equal([new HeroArtifactsChanged(A), new HeroArtifactsChanged(A)], heard);
    }

    // The bonus without a refresh -----------------------------------------------------------------------------

    [Fact]
    public void TheBonus_FollowsAChangeMadeStraightOnTheArtifacts_AndIsKeptWhileNothingChanges()
    {
        var state = Create("A..B");
        var hero = state.GetHero(A);
        var none = hero.Bonus;
        Assert.Same(none, hero.Bonus); // kept: worked out once

        hero.Artifacts.Wear(state.Artifacts.Get("centaurs-ax"));
        Assert.Equal(hero.Attack + 2, hero.TotalAttack);
        var worn = hero.Bonus;
        Assert.Same(worn, hero.Bonus);

        hero.Artifacts.AddToBackpack("iron-band"); // carried: the same sums, worked out again
        Assert.Equal(2, hero.Bonus.Attack);
        hero.Artifacts.RemoveWorn("centaurs-ax");
        Assert.Equal(hero.Attack, hero.TotalAttack);
        hero.Artifacts.ReplaceWith(MagiPieces, [], state.Artifacts);
        Assert.Equal(Fresh(state, hero), Picture(hero.Bonus)); // the set's bonus too
        Assert.False(hero.Artifacts.RemoveFromBackpack("iron-band")); // nothing changed: the kept one stays
    }

    [Fact]
    public void AHeroCreatedWithArtifacts_HasItsBonusAtOnce_AndItsGamesOwnTownOnceTakenIn()
    {
        var roster = HeroCatalog.Default.Standard.First(h => h.Town.Value.Length > 0);
        var hero = Hero.Create(new HeroId(7), Blue, new MapPosition(1, 0), null, roster, new HeroSetup { Artifacts = ["centaurs-ax"] }, ArtifactCatalog.Default);

        Assert.Equal(hero.Attack + 2, hero.TotalAttack);
        Assert.Null(hero.Bonus.HomeTown); // no game, no roster to look the town up in

        var state = Create("A..B");
        state.AddHero(hero);
        Assert.Equal(roster.Town, hero.Bonus.HomeTown);
        Assert.Equal(hero.Attack + 2, hero.TotalAttack);
    }

    [Fact]
    public void ANewIdentity_GivesTheBonusItsNewOwnTown()
    {
        var state = Create("A..B");
        var hero = state.GetHero(A);
        Assert.Null(hero.Bonus.HomeTown);

        hero.PreferredCreature = "necropolis.skeleton";
        Assert.Equal("necropolis", hero.Bonus.HomeTown);

        var roster = state.HeroRoster.Standard.First(h => h.Town.Value.Length > 0 && h.Town != "necropolis");
        hero.Definition = roster.Id;
        Assert.Equal(roster.Town, hero.Bonus.HomeTown);
    }

    [Fact]
    public void ALoadedGame_HasEveryHerosBonus()
    {
        var state = Create("A.C.B");
        Outfit(state, A, worn: MagiPieces, backpack: ["iron-band"]);
        Outfit(state, C, worn: ["centaurs-ax"]);
        var initial = MapConverter.ToDocument(state);
        var session = Start(state);
        session.Execute(new UnequipArtifactCommand(Blue, C, "centaurs-ax")).ThrowIfRejected();
        session.Execute(new EquipArtifactCommand(Blue, A, "iron-band")).ThrowIfRejected();
        var folder = Path.Combine(Path.GetTempPath(), "ew-bonus-" + Guid.NewGuid().ToString("N"));
        try
        {
            var (loaded, _) = GameSaves.Load(GameSaves.Save(folder, "Bonus", initial, session));

            foreach (var hero in loaded.State.Heroes)
            {
                Assert.Equal(Fresh(loaded.State, hero), Picture(hero.Bonus));
                Assert.Equal(Picture(session.State.GetHero(hero.Id).Bonus), Picture(hero.Bonus));
            }

            Assert.Equal(state.GetHero(A).TotalSpellPower, loaded.State.GetHero(A).TotalSpellPower);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}
