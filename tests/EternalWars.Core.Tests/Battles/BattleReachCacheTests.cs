using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Magic;
using static EternalWars.Core.Domain.Battles.BattleSide;

namespace EternalWars.Core.Tests.Battles;

/// <summary>
/// A unit's reach (and the AI's approach steps) is kept beside its battle and handed out again until something the search reads changes: whatever
/// happens, it is what a fresh search gives (a copy of the battle has nothing kept, so it searches afresh, unless it is a look-ahead's copy sharing
/// its battle's searches).
/// </summary>
public class BattleReachCacheTests
{
    /// <summary>What a fresh search on a copy of the battle gives for the unit: every placement and its length, in order.</summary>
    private static List<KeyValuePair<CellPosition, int>> Fresh(BattleState battle, BattleUnit unit)
    {
        var copy = battle.Copy();
        return [.. BattleGrid.Reachable(copy, copy.GetUnit(unit.Id))];
    }

    /// <summary>Every living unit's reach, paths and attack placements agree with a fresh search's, and asking again hands out the same reach.</summary>
    private static void CheckEveryUnit(BattleState battle)
    {
        var copy = battle.Copy();
        foreach (var unit in battle.Units.Where(u => u.IsAlive))
        {
            var reach = BattleGrid.Reachable(battle, unit);
            var again = copy.GetUnit(unit.Id);
            Assert.Same(reach, BattleGrid.Reachable(battle, unit));
            Assert.Equal([.. BattleGrid.Reachable(copy, again)], [.. reach]);
            foreach (var to in reach.Keys.Where((_, i) => i % 7 == 0))
            {
                Assert.Equal(BattleGrid.Path(copy, again, to), BattleGrid.Path(battle, unit, to));
            }

            foreach (var enemy in battle.Units.Where(u => u.IsAlive && u.Side != unit.Side))
            {
                Assert.Equal(BattleGrid.AttackPositions(copy, again, copy.GetUnit(enemy.Id)), BattleGrid.AttackPositions(reach, unit, enemy));
            }
        }
    }

    /// <summary>Every attacker's approach steps to the living defenders agree with a fresh search's, and asking again hands out the same steps.</summary>
    private static void CheckApproaches(BattleState battle)
    {
        var foes = battle.LivingUnitsOf(Defender).ToList();
        foreach (var unit in battle.LivingUnitsOf(Attacker).Where(u => !u.MovesFreely))
        {
            var steps = BattleGrid.ApproachSteps(battle, unit, foes);
            Assert.Same(steps, BattleGrid.ApproachSteps(battle, unit, foes));
            Assert.Equal(FreshApproach(battle, unit, foes), [.. steps]);
        }
    }

    /// <summary>What a fresh search on a copy of the battle gives for the unit's approach steps to the targets.</summary>
    private static List<KeyValuePair<CellPosition, int>> FreshApproach(BattleState battle, BattleUnit unit, IEnumerable<BattleUnit> targets)
    {
        var copy = battle.Copy();
        return [.. BattleGrid.ApproachSteps(copy, copy.GetUnit(unit.Id), targets.Select(t => copy.GetUnit(t.Id)))];
    }

    private static KnownSpell Known(string id) => new(SpellCatalog.Default.Get(id), 1, SpellCatalog.Default.Get(id).Mana);

    [Theory]
    [InlineData(1, false)]
    [InlineData(2, false)]
    [InlineData(3, true)]
    [InlineData(4, true)]
    public void TheKeptReach_IsAFreshSearchsAfterEveryAction_ThroughABattle(ulong seed, bool siege)
    {
        var battle = TestBattle.Create(seed: seed, siege: siege ? new SiegeSpec(2, 8) : null);
        var right = battle.State.Width - 4;
        var first = battle.Add(Attacker, BuiltInCreatures.Footman, 30, 1, 2);
        battle.Add(Attacker, BuiltInCreatures.Archer, 15, 1, 8);
        battle.Add(Attacker, "haven.griffin", 6, 1, 14);
        battle.Add(Attacker, "inferno.hell-hound", 8, 1, 19);
        battle.Add(Defender, "inferno.imp", 40, right, 3);
        battle.Add(Defender, "inferno.hell-hound", 8, right, 10);
        battle.Add(Defender, BuiltInCreatures.Archer, 15, right + 1, 18);
        if (!siege)
        {
            battle.AddObstacle(ObstacleClass.Wall, 12, 8);
            battle.AddObstacle(ObstacleClass.Wall, 15, 14);
        }

        battle.StartWith(first);

        var actions = 0;
        while (battle.State.Winner is null && battle.State.ActiveUnit is not null && actions++ < 400)
        {
            CheckEveryUnit(battle.State);
            BattleAi.Act(battle.State, battle.Engine, BattleAiLevel.Latest);
        }

        Assert.True(actions > 20, $"only {actions} actions");
    }

    [Fact]
    public void TheReach_IsSearchedAgain_WhenWhatItReadsChanges()
    {
        var battle = TestBattle.Create(
            siege: new SiegeSpec(1, 5),
            attackerCaster: new BattleCaster(5, 1, [Known("nature.thornwall"), Known("nature.entangle"), Known("arcana.haste")], null, 200));
        var state = battle.State;
        var walker = battle.Add(Attacker, BuiltInCreatures.Footman, 20, 8, 10);
        var friend = battle.Add(Attacker, BuiltInCreatures.Archer, 10, 2, 3);
        var foe = battle.Add(Defender, "inferno.imp", 30, 12, 9);
        battle.StartWith(walker);
        var kept = BattleGrid.Reachable(state, walker);

        void Changed(string what)
        {
            var reach = BattleGrid.Reachable(state, walker);
            Assert.True(!ReferenceEquals(kept, reach), $"{what}: the kept reach was handed out");
            Assert.Equal(Fresh(state, walker), [.. reach]);
            Assert.Same(reach, BattleGrid.Reachable(state, walker));
            kept = reach;
        }

        Assert.Same(kept, BattleGrid.Reachable(state, walker));

        friend.Position = new CellPosition(8, 13);
        Changed("another unit moved next to it");

        Assert.Null(battle.Engine.Cast(Attacker, "nature.thornwall", null, new CellPosition(10, 6)));
        Changed("a blocking zone");
        NextRound(battle);

        Assert.Null(battle.Engine.Cast(Attacker, "arcana.haste", walker.Id, null));
        Changed("Haste");
        NextRound(battle);

        walker.MutableSpells.Clear();
        Changed("Haste gone");

        var foeReach = BattleGrid.Reachable(state, foe);
        Assert.Null(battle.Engine.Cast(Attacker, "nature.entangle", foe.Id, null));
        var held = BattleGrid.Reachable(state, foe);
        Assert.NotSame(foeReach, held);
        Assert.Equal(Fresh(state, foe), [.. held]);
        Assert.Single(held); // held where it stands

        state.Siege!.Structures.First(s => s.Kind == SiegeStructureKind.Wall).Health = 0;
        Changed("a wall section fell");

        foe.Count = 0;
        Changed("a stack died");

        battle.AddObstacle(ObstacleClass.Wall, 7, 11);
        Changed("an obstacle");

        walker.Position = new CellPosition(5, 16);
        Changed("it moved");
    }

    [Theory]
    [InlineData(5, false)]
    [InlineData(6, true)]
    public void TheKeptReach_IsAFreshSearchs_WhenBothHeroesLookAhead_ThroughABattle(ulong seed, bool siege)
    {
        // Both heroes weigh their casts on copies of the battle that share its searches (ADR-188 e): what the copies kept is still what a fresh
        // search gives, in the battle and in every look-ahead after.
        BattleCaster Caster() => new(3, 1, [Known("arcana.magic-arrow"), Known("chaos.fireball"), Known("light.bless"), Known("arcana.slow")], null, 60);
        var battle = TestBattle.Create(seed: seed, siege: siege ? new SiegeSpec(2, 8) : null, attackerCaster: Caster(), defenderCaster: Caster());
        var right = battle.State.Width - 4;
        var first = battle.Add(Attacker, BuiltInCreatures.Footman, 30, 1, 2);
        battle.Add(Attacker, BuiltInCreatures.Archer, 15, 1, 8);
        battle.Add(Attacker, "haven.griffin", 6, 1, 14);
        battle.Add(Attacker, "inferno.hell-hound", 8, 1, 19);
        battle.Add(Defender, "inferno.imp", 40, right, 3);
        battle.Add(Defender, "inferno.hell-hound", 8, right, 10);
        battle.Add(Defender, BuiltInCreatures.Archer, 15, right + 1, 18);
        if (!siege)
        {
            battle.AddObstacle(ObstacleClass.Wall, 12, 8);
        }

        battle.StartWith(first);

        var actions = 0;
        while (battle.State.Winner is null && battle.State.ActiveUnit is not null && actions++ < 400)
        {
            CheckEveryUnit(battle.State);
            CheckApproaches(battle.State);
            BattleAi.Act(battle.State, battle.Engine, BattleAiLevel.Latest);
        }

        Assert.True(actions > 10, $"only {actions} actions");
        Assert.NotEmpty(battle.Events.OfType<BattleSpellCast>());
    }

    [Fact]
    public void ACopySharingTheSearches_IsHandedTheBattlesReach_UntilItsFieldChanges()
    {
        var battle = TestBattle.Create();
        var walker = battle.Add(Attacker, BuiltInCreatures.Footman, 20, 4, 10);
        var friend = battle.Add(Attacker, BuiltInCreatures.Archer, 10, 2, 3);
        battle.Add(Defender, "inferno.imp", 30, 20, 9);
        battle.StartWith(walker);
        var kept = BattleGrid.Reachable(battle.State, walker);

        var copy = battle.State.Copy();
        BattleGrid.ShareSearches(battle.State, copy);
        var copied = copy.GetUnit(walker.Id);
        Assert.Same(kept, BattleGrid.Reachable(copy, copied));

        copy.GetUnit(friend.Id).Position = new CellPosition(6, 11);
        var moved = BattleGrid.Reachable(copy, copied);
        Assert.NotSame(kept, moved);
        Assert.Equal(Fresh(copy, copied), [.. moved]);
        Assert.Same(kept, BattleGrid.Reachable(battle.State, walker)); // the battle's field has not changed

        friend.Position = new CellPosition(6, 11);
        Assert.Same(moved, BattleGrid.Reachable(battle.State, walker)); // and now it is the copy's
    }

    [Fact]
    public void ApproachSteps_AreKept_AndFoundAgainWhenWhatTheyReadChanges()
    {
        var battle = TestBattle.Create(
            siege: new SiegeSpec(1, 5),
            attackerCaster: new BattleCaster(5, 1, [Known("nature.thornwall")], null, 200));
        var state = battle.State;
        var walker = battle.Add(Attacker, BuiltInCreatures.Footman, 20, 8, 10);
        var foe = battle.Add(Defender, "inferno.imp", 30, 30, 9);
        battle.Add(Defender, BuiltInCreatures.Archer, 10, 32, 3);
        battle.StartWith(walker);
        List<BattleUnit> Foes() => [.. state.LivingUnitsOf(Defender)];
        var kept = BattleGrid.ApproachSteps(state, walker, Foes());

        void Changed(string what)
        {
            var steps = BattleGrid.ApproachSteps(state, walker, Foes());
            Assert.True(!ReferenceEquals(kept, steps), $"{what}: the kept steps were handed out");
            Assert.Equal(FreshApproach(state, walker, Foes()), [.. steps]);
            Assert.Same(steps, BattleGrid.ApproachSteps(state, walker, Foes()));
            kept = steps;
        }

        Assert.Same(kept, BattleGrid.ApproachSteps(state, walker, Foes()));
        Assert.Equal(FreshApproach(state, walker, Foes()), [.. kept]);

        walker.Position = new CellPosition(6, 14);
        Assert.Same(kept, BattleGrid.ApproachSteps(state, walker, Foes())); // units do not block the way, so where it stands is not read

        foe.Position = new CellPosition(29, 12);
        Changed("a target moved");

        state.Siege!.Structures.First(s => s.Kind == SiegeStructureKind.Wall).Health = 0;
        Changed("a wall section fell");

        battle.AddObstacle(ObstacleClass.Wall, 12, 11);
        Changed("an obstacle");

        Assert.Null(battle.Engine.Cast(Attacker, "nature.thornwall", null, new CellPosition(10, 13)));
        Changed("a blocking zone");

        walker.Position = new CellPosition(5, 4);
        Changed("it moved, with a zone that blocks it on the field");

        Assert.NotSame(kept, BattleGrid.ApproachSteps(state, walker, [foe]));
        Assert.Equal(FreshApproach(state, walker, [foe]), [.. BattleGrid.ApproachSteps(state, walker, [foe])]);
    }

    [Fact]
    public void FreePlacements_AgreesWithIsFree_OnEveryPlacement()
    {
        var battle = TestBattle.Create(siege: new SiegeSpec(2, 8));
        var griffin = battle.Add(Attacker, "haven.griffin", 5, 4, 4);
        battle.Add(Attacker, BuiltInCreatures.Footman, 5, 6, 4);
        battle.Add(Defender, "inferno.imp", 5, 30, 10);
        battle.AddObstacle(ObstacleClass.Wall, 10, 10);

        var free = BattleGrid.FreePlacements(battle.State, griffin);

        for (var y = -1; y <= BattleState.Height; y++)
        {
            for (var x = -1; x <= battle.State.Width; x++)
            {
                var at = new CellPosition(x, y);
                Assert.Equal(BattleGrid.IsFree(battle.State, griffin, at), free(at));
            }
        }
    }

    /// <summary>Every stack still to act this round defends, so the next round starts (a side's hero casts once a round).</summary>
    private static void NextRound(TestBattle battle)
    {
        var round = battle.State.Round;
        while (battle.State.Round == round && battle.State.ActiveUnit is not null)
        {
            Assert.Null(battle.Engine.Defend());
        }
    }
}
