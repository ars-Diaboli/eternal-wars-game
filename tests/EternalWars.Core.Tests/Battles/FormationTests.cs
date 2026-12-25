using EternalWars.Core.Data.Maps;
using EternalWars.Core.Data.Records;
using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Events;
using static EternalWars.Core.Tests.TestWorld;

namespace EternalWars.Core.Tests.Battles;

/// <summary>A hero's army formation (ADR-462): set on the hero screen, read when a battle deploys the army.</summary>
public class FormationTests
{
    [Fact]
    public void AHeroStartsLoose_AndItsOwnerSetsItTight_WithAnEventForTheView()
    {
        var session = Start(Create("A.B"));
        var changed = new List<HeroFormationChanged>();
        session.Events.Subscribe<HeroFormationChanged>(changed.Add);
        Assert.Equal(ArmyFormation.Loose, session.State.GetHero(A).Formation);

        session.Execute(new SetFormationCommand(Blue, A, ArmyFormation.Tight)).ThrowIfRejected();

        Assert.Equal(ArmyFormation.Tight, session.State.GetHero(A).Formation);
        Assert.Equal(new HeroFormationChanged(A, Blue, ArmyFormation.Tight), Assert.Single(changed));
    }

    [Fact]
    public void TheSameFormationAgain_AnUnknownOne_OrAnotherPlayersHero_IsRefused()
    {
        var session = Start(Create("A.B"));

        Assert.Contains("already stands loose", session.Execute(new SetFormationCommand(Blue, A, ArmyFormation.Loose)).Error);
        Assert.False(session.Execute(new SetFormationCommand(Blue, A, (ArmyFormation)7)).IsAccepted);
        Assert.False(session.Execute(new SetFormationCommand(Blue, B, ArmyFormation.Tight)).IsAccepted); // Red's hero
        Assert.Equal(ArmyFormation.Loose, session.State.GetHero(A).Formation);
    }

    [Fact]
    public void Loose_SpreadsAColumnOverTheHeight_Tight_PacksItACellApartInTheMiddle()
    {
        var loose = Attackers(ArmyFormation.Loose);
        var tight = Attackers(ArmyFormation.Tight);

        // Three small (2 × 2) stacks: 6 cells of 24, loose with 18 / 4 = 4 cells between them, from the top.
        Assert.Equal([4, 10, 16], loose.Select(u => u.Position.Y));
        // Tight: 6 cells and 2 gaps = 8 cells, centred: (24 − 8) / 2 = 8.
        Assert.Equal([8, 11, 14], tight.Select(u => u.Position.Y));
        Assert.All(loose.Concat(tight), u => Assert.Equal(0, u.Position.X)); // the same column at the edge
    }

    [Fact]
    public void FormationPreview_PreservesSlotOrderAndFootprintsAcrossColumns()
    {
        var catalog = Create("A.B").Creatures;
        var creature = catalog.Get(BuiltInCreatures.Footman);
        var stacks = Enumerable.Range(0, 7).Select(i => new BattleStackSpec(creature, 10, i)).ToList();
        stacks.Insert(0, BattleStackSpec.Of(WarMachineKind.AmmoCart));
        var first = BattleSetup.FormationPositions(stacks, ArmyFormation.Loose).ToList();
        Assert.Equal(Enumerable.Range(0, 7), first.Select(p => p.Stack.SourceSlot));
        Assert.All(first, p => Assert.Equal(0, p.Position.X));
        Assert.Empty(BattleSetup.FormationPositions([], ArmyFormation.Tight));

        var large = catalog.All.First(c => c.Size.Cells() == 4);
        var second = BattleSetup.FormationPositions(stacks.Select(s => s with { Creature = large }), ArmyFormation.Tight).ToList();
        Assert.Equal([0, 0, 0, 0, 0, 5, 5], second.Select(p => p.Position.X));
        Assert.Equal([0, 5, 10, 15, 20, 7, 12], second.Select(p => p.Position.Y));
    }

    [Fact]
    public void TheFormation_IsTheAttackingHeros_TheDefendingHeroKeepsItsOwn()
    {
        var state = Create("AB");
        state.GetHero(A).Formation = ArmyFormation.Tight;
        var session = Start(state);

        session.Step(A, Direction.East);
        var battle = session.State.Battle!;

        Assert.Equal(ArmyFormation.Tight, battle.Attacker.Formation);
        Assert.Equal(ArmyFormation.Loose, battle.Defender.Formation);
    }

    [Fact]
    public void ASavedGame_ReplaysTheFormation()
    {
        var state = Create("A.B", "...");
        var initial = MapConverter.ToDocument(state);
        var session = Start(state, revealAll: false);
        session.Execute(new SetFormationCommand(Blue, A, ArmyFormation.Tight)).ThrowIfRejected();

        var replayed = GameReplay.Replay(GameRecordSerializer.Deserialize(GameRecordSerializer.Serialize(GameReplay.Record(initial, session, "x"))));

        Assert.Equal(ArmyFormation.Tight, replayed.State.GetHero(A).Formation);
    }

    [Fact]
    public void TheFormations_HaveANameAndWhatTheyDo()
    {
        Assert.Equal(["Loose", "Tight"], Enum.GetValues<ArmyFormation>().Select(f => Texts.Line(Formations.NameKey(f))));
        Assert.All(Enum.GetValues<ArmyFormation>(), f => Assert.Contains("battle starts", Formations.Describe(f)));
    }

    /// <summary>Hero A's three small stacks deployed in <paramref name="formation"/>, top to bottom.</summary>
    private static List<BattleUnit> Attackers(ArmyFormation formation)
    {
        var state = Create("AB");
        var hero = state.GetHero(A);
        hero.Formation = formation;
        hero.Army.Set(0, new CreatureStack(BuiltInCreatures.Footman, 10));
        hero.Army.Set(1, new CreatureStack(BuiltInCreatures.Archer, 10));
        hero.Army.Set(2, new CreatureStack(BuiltInCreatures.Footman, 5));
        var session = Start(state);
        session.Step(A, Direction.East);
        return session.State.Battle!.Units.Where(u => u.Side == BattleSide.Attacker).OrderBy(u => u.Position.Y).ToList();
    }
}
