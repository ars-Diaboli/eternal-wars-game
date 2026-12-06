using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Events;

namespace EternalWars.Core.Domain.Battles;

/// <summary>
/// One stack against another, fought to the end: the measure of a creature's worth (ADR-507). Two bare sides (no hero stats, skills or
/// spells, no native terrain) on grass, both played by the battle AI that never retreats, unheard and outside any game; each fight has a seed
/// of its own, so the results depend only on the creature table, the stacks and the seeds.
/// </summary>
public static class StackDuel
{
    /// <summary>The side that won, or null when neither did.</summary>
    public static BattleSide? Fight(CreatureCatalog creatures, CreatureStack attacker, CreatureStack defender, ulong seed)
    {
        ArgumentNullException.ThrowIfNull(creatures);
        ArgumentNullException.ThrowIfNull(attacker);
        ArgumentNullException.ThrowIfNull(defender);
        var unheard = new EventBus();
        var battle = new BattleState(Side(BattleSide.Attacker), Side(BattleSide.Defender), Map.TerrainType.Grass, new MapPosition(1, 0), isAmbush: false,
            new GameRandom(seed))
        {
            Creatures = creatures,
            Width = BattleState.DefaultWidth,
        };
        BattleSetup.Deploy(battle, [Spec(attacker)], [Spec(defender)]);
        new BattleEngine(battle, unheard).StartFighting();
        BattleFlow.PlayComputer(battle, unheard, (BattleAiLevel.Latest, BattleAiLevel.Latest), mayRetreat: false);
        return battle.Winner;

        BattleStackSpec Spec(CreatureStack stack) => new(creatures.Get(stack.Creature), stack.Count, 0);

        static BattleParticipant Side(BattleSide side) =>
            new(side, new PlayerId((int)side), new HeroId((int)side + 1), null, 0, 0, Heroes.SkillLevel.None, IsComputer: true);
    }

    /// <summary>The share of <paramref name="seeds"/> fights that <paramref name="a"/> wins against <paramref name="b"/>, attacking in every other one.</summary>
    public static double WinShare(CreatureCatalog creatures, CreatureStack a, CreatureStack b, int seeds)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(seeds, 1);
        var wins = 0;
        for (var seed = 0; seed < seeds; seed++)
        {
            var attacks = seed % 2 == 0;
            var winner = attacks ? Fight(creatures, a, b, Seed(seed)) : Fight(creatures, b, a, Seed(seed));
            wins += winner == (attacks ? BattleSide.Attacker : BattleSide.Defender) ? 1 : 0;
        }

        return (double)wins / seeds;
    }

    /// <summary>
    /// How many <paramref name="weak"/> creatures win half their fights against <paramref name="strongCount"/> <paramref name="strong"/> ones,
    /// interpolated between the two counts on either side of half; at most <paramref name="most"/>.
    /// </summary>
    public static double EvenCount(CreatureCatalog creatures, CreatureId weak, CreatureId strong, int strongCount, int seeds, int most = 1000)
    {
        var opponent = new CreatureStack(strong, strongCount);
        double Share(int count) => WinShare(creatures, new CreatureStack(weak, count), opponent, seeds);

        var (low, high) = (1, most);
        if (Share(low) >= 0.5)
        {
            return low;
        }

        if (Share(high) < 0.5)
        {
            return high;
        }

        while (high - low > 1)
        {
            var middle = (low + high) / 2;
            (low, high) = Share(middle) >= 0.5 ? (low, middle) : (middle, high);
        }

        var (below, above) = (Share(low), Share(high));
        return low + Math.Clamp((0.5 - below) / (above - below), 0, 1);
    }

    private static ulong Seed(int index) => ((ulong)index * 7919) + 13;
}
