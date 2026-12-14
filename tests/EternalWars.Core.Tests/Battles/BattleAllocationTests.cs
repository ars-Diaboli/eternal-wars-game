using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Creatures;
using static EternalWars.Core.Domain.Battles.BattleSide;

namespace EternalWars.Core.Tests.Battles;

/// <summary>
/// The battle's hot paths allocate nothing once warm (guardrail G6, ADR-539): a reach the battle keeps, the threat the AI weighs every stack by, the
/// expected damage it scores every blow with, the moat test a siege's searches make on every step. The work reads statics, so the lambdas
/// themselves allocate nothing.
/// </summary>
public class BattleAllocationTests
{
    private static BattleState s_battle = null!;
    private static BattleUnit s_unit = null!;
    private static BattleUnit s_other = null!;
    private static CellRect s_rect;

    /// <summary>A field of walkers, flyers, shooters and casters (the Priest and the Inquisitor cast), with walls; or a siege, with its moat.</summary>
    private static TestBattle Field(bool siege)
    {
        var battle = TestBattle.Create(seed: 3, siege: siege ? new SiegeSpec(2, 8) : null);
        var right = battle.State.Width - 4;
        battle.Add(Attacker, BuiltInCreatures.Footman, 30, 1, 2);
        battle.Add(Attacker, BuiltInCreatures.Archer, 15, 1, 8);
        battle.Add(Attacker, "haven.griffin", 6, 1, 14);
        battle.Add(Attacker, "haven.priest", 8, 1, 19);
        battle.Add(Defender, "inferno.imp", 40, right, 3);
        battle.Add(Defender, "inferno.hell-hound", 8, right, 10);
        battle.Add(Defender, BuiltInCreatures.Archer, 15, right + 1, 18);
        battle.Add(Defender, "haven.inquisitor", 12, right, 14);
        if (!siege)
        {
            battle.AddObstacle(ObstacleClass.Wall, 12, 8);
            battle.AddObstacle(ObstacleClass.Wall, 15, 14);
        }

        battle.StartWith(battle.State.Units[0]);
        return battle;
    }

    [Theory]
    [InlineData(false, 0)]
    [InlineData(false, 2)]
    [InlineData(true, 0)]
    [InlineData(true, 2)]
    public void Reachable_ThatHitsTheKeptSearch_AllocatesNothing(bool siege, int unit)
    {
        s_battle = Field(siege).State;
        s_unit = s_battle.Units[unit];

        Assert.Equal(0, Allocations.Of(static () => _ = BattleGrid.Reachable(s_battle, s_unit)));
    }

    [Theory]
    [InlineData(0)] // a footman: no casts
    [InlineData(3)] // a priest: shots and casts left
    [InlineData(7)] // an inquisitor: two spells' casts left
    [InlineData(1)] // an archer: shots
    public void Threat_OfAStack_AllocatesNothing(int unit)
    {
        s_battle = Field(siege: false).State;
        s_unit = s_battle.Units[unit];

        Assert.Equal(0, Allocations.Of(static () => _ = BattleAi.Threat(s_battle, s_unit)));
    }

    [Fact]
    public void TargetScore_OfABlowAndAShot_AllocatesNothing()
    {
        s_battle = Field(siege: false).State;
        (s_unit, s_other) = (s_battle.Units[1], s_battle.Units[4]);

        Assert.Equal(0, Allocations.Of(static () =>
        {
            _ = BattleAi.TargetScore(s_battle, s_unit, s_other, isRanged: true, 1, BattleAiLevel.Latest, 1000);
            _ = BattleAi.TargetScore(s_battle, s_unit, s_other, isRanged: false, 0, BattleAiLevel.Latest, 1000);
        }));
    }

    [Fact]
    public void InMoat_AllocatesNothing()
    {
        s_battle = Field(siege: true).State;
        s_rect = new CellRect(new CellPosition(20, 10), 2);

        Assert.Equal(0, Allocations.Of(static () => _ = s_battle.Siege!.InMoat(s_rect)));
    }

    [Fact]
    public void HasCreatureSpellAndCreatureSpell_AgreeWithTheSpellList_ForEveryCreature()
    {
        var battle = TestBattle.Create();
        foreach (var creature in CreatureCatalog.Default.All)
        {
            var unit = battle.Add(Attacker, creature, 3, 0, 0);
            for (var cast = 0; cast < 3; cast++)
            {
                var spells = BattleMagic.CreatureSpells(battle.State, unit);
                Assert.Equal(spells.Count > 0, BattleMagic.HasCreatureSpell(battle.State, unit));
                Assert.Equal((spells is [var first, ..] ? first : null)?.Spell, BattleMagic.CreatureSpell(battle.State, unit)?.Spell);
                foreach (var id in unit.CastsLeft.Keys)
                {
                    Assert.Equal(spells.FirstOrDefault(k => k.Spell.Id.Value == id)?.Spell, BattleMagic.CreatureSpell(battle.State, unit, id)?.Spell);
                }

                // Use a cast of the first spell, so the next check sees one fewer.
                if (spells.Count > 0)
                {
                    unit.MutableCastsLeft[spells[0].Spell.Id.Value]--;
                }
            }
        }
    }
}
