using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Creatures;

namespace EternalWars.Core.Tests.Battles;

/// <summary>
/// A creature's worth is measured by stacks fighting to the end (ADR-507, <see cref="StackDuel"/>): bare sides, no retreat, the results
/// fixed by the table, the stacks and the seeds.
/// </summary>
public class StackDuelTests
{
    private static readonly CreatureCatalog Creatures = CreatureCatalog.Default;

    [Fact]
    public void AHordeBeatsOneStrongCreature_AFewLose()
    {
        var griffin = new CreatureStack(BuiltInCreatures.Griffin, 1);

        Assert.Equal(1.0, StackDuel.WinShare(Creatures, new CreatureStack(BuiltInCreatures.Footman, 60), griffin, seeds: 4));
        Assert.Equal(0.0, StackDuel.WinShare(Creatures, new CreatureStack(BuiltInCreatures.Footman, 1), griffin, seeds: 4));
    }

    [Fact]
    public void TheEvenCount_LiesBetweenAFewAndAHorde_AndIsTheSameEveryTime()
    {
        var count = StackDuel.EvenCount(Creatures, BuiltInCreatures.Footman, BuiltInCreatures.Griffin, strongCount: 1, seeds: 4);

        Assert.InRange(count, 2, 60);
        Assert.Equal(count, StackDuel.EvenCount(Creatures, BuiltInCreatures.Footman, BuiltInCreatures.Griffin, strongCount: 1, seeds: 4));
    }

    [Fact]
    public void NobodyRetreats_TheFightEndsWithAWinner()
    {
        var winner = StackDuel.Fight(Creatures, new CreatureStack(BuiltInCreatures.Footman, 2), new CreatureStack(BuiltInCreatures.Seraph, 1), seed: 1);

        Assert.Equal(BattleSide.Defender, winner);
    }
}
