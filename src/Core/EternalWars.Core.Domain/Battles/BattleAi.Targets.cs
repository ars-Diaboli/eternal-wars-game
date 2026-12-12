using EternalWars.Core.Domain.Battles.Spells;
using EternalWars.Core.Domain.Creatures;

namespace EternalWars.Core.Domain.Battles;

/// <summary>The battle AI's targets: what a stack, a shot and a blow are worth to it, and where it stands to strike (ADR-188).</summary>
internal static partial class BattleAi
{
    /// <summary>A shooter that can shoot now, or a caster with casts left, counts this much more as a threat, in percent (ADR-187, proposal).</summary>
    public const int ActiveThreatPercent = 125;

    /// <summary>A shooter that can shoot fires at the target worth most (<see cref="TargetScore"/>; of equals, the lowest id).</summary>
    private static bool TryShoot(Turn turn)
    {
        var (battle, unit) = (turn.Battle, turn.Unit);
        if (!BattleGrid.CanShootNow(battle, unit))
        {
            return false;
        }

        (BattleUnit? Target, long Score) shot = (null, 0);
        foreach (var enemy in turn.Enemies)
        {
            if (BattleGrid.CanShoot(battle, unit, enemy, out var penalty)
                && TargetScore(battle, unit, enemy, isRanged: true, penalty, turn.Level, turn.BiggestThreat) is var score && Beats(score, enemy, shot))
            {
                shot = (enemy, score);
            }
        }

        return shot.Target is not null && turn.Engine.Shoot(shot.Target.Id) is null;
    }

    /// <summary>
    /// The unit strikes the reachable target worth most (<see cref="TargetScore"/>; of equals, the lowest id) from <see cref="BestStand"/>. From
    /// <see cref="BattleAiLevel.AvoidRetaliation"/> on (ADR-188 d) an own stack still to act that hits the target without being hit back goes first.
    /// </summary>
    private static bool TryMelee(Turn turn)
    {
        var (battle, unit, level) = (turn.Battle, turn.Unit, turn.Level);
        var reach = BattleGrid.Reachable(battle, unit);
        (BattleUnit? Target, long Score, IReadOnlyList<CellPosition> Positions) melee = (null, 0, []);
        foreach (var enemy in turn.Enemies)
        {
            if (BattleGrid.AttackPositions(reach, unit, enemy) is { Count: > 0 } positions
                && TargetScore(battle, unit, enemy, isRanged: false, 0, level, turn.BiggestThreat) is var score && Beats(score, enemy, (melee.Target, melee.Score)))
            {
                melee = (enemy, score, positions);
            }
        }

        if (melee.Target is null)
        {
            return false;
        }

        if (level >= BattleAiLevel.AvoidRetaliation && WaitsForAFreeHit(battle, unit, melee.Target) && turn.Engine.Wait() is null)
        {
            return true;
        }

        return turn.Engine.Attack(melee.Target.Id, BestStand(battle, unit, melee.Positions, level)) is null;
    }

    /// <summary>Whether a target worth <paramref name="score"/> beats the best so far: worth more, or as much with a lower id (none yet: any).</summary>
    private static bool Beats(long score, BattleUnit target, (BattleUnit? Target, long Score) best) =>
        best.Target is null || score > best.Score || (score == best.Score && target.Id < best.Target.Id);

    /// <summary>The creature value of the hit points the unit's blow or shot is expected to take off the target.</summary>
    internal static long Score(BattleState battle, BattleUnit unit, BattleUnit target, bool isRanged, int penalty = 0)
    {
        var damage = Math.Min(DamageCalculator.Expected(battle, unit, target, isRanged, penalty), target.TotalHealth);
        return (long)damage * target.Creature.FightValue / target.Creature.Health;
    }

    /// <summary>
    /// How much a stack matters (ADR-188): its Fight Value × its count, raised by <see cref="ActiveThreatPercent"/> while it can shoot unhindered
    /// or still has casts (ADR-187).
    /// </summary>
    internal static long Threat(BattleState battle, BattleUnit unit)
    {
        var threat = StackValue(unit);
        return BattleGrid.CanShootNow(battle, unit) || BattleMagic.HasCreatureSpell(battle, unit) ? threat * ActiveThreatPercent / 100 : threat;
    }

    /// <summary>
    /// What a shot or blow at <paramref name="target"/> is worth to the AI. <see cref="BattleAiLevel.Greedy"/>: <see cref="Score"/>.
    /// <see cref="BattleAiLevel.FocusFire"/> (ADR-188 a): that worth counts up to twice, by the target's threat against the biggest one, so the
    /// stacks focus on the biggest threat; a blow expected to destroy the stack adds its whole threat, so stacks it can kill are finished off.
    /// </summary>
    internal static long TargetScore(BattleState battle, BattleUnit unit, BattleUnit target, bool isRanged, int penalty, BattleAiLevel level, long biggestThreat)
    {
        if (level < BattleAiLevel.FocusFire)
        {
            return Score(battle, unit, target, isRanged, penalty);
        }

        var expected = DamageCalculator.Expected(battle, unit, target, isRanged, penalty);
        var worth = Worth(target, expected);
        var threat = Threat(battle, target);
        var focus = worth + (worth * threat / Math.Max(1, biggestThreat));
        var score = expected > 0 && expected >= target.TotalHealth ? focus + threat : focus;
        if (level >= BattleAiLevel.AvoidRetaliation)
        {
            score -= RetaliationLoss(battle, unit, target, isRanged, expected);
        }

        if (level >= BattleAiLevel.ProtectShooters && !isRanged && BattleGrid.CanShootNow(battle, target) && expected < target.TotalHealth)
        {
            score += threat * BlockPercent / 100; // a shooter it stands next to cannot shoot
        }

        return score;
    }

    /// <summary>A blow at an enemy shooter that can shoot counts this much of its threat more, in percent: its shots stopped (ADR-188 b, proposal).</summary>
    public const int BlockPercent = 25;

    /// <summary>
    /// The creature value the unit is expected to lose to the target's retaliation (ADR-188 d): none when it does not hit back by the engine's rule
    /// (<see cref="Retaliation"/>) or is destroyed, else the blow of the creatures left after <paramref name="expected"/> damage (all of them before a
    /// first strike), halved for a blinded or terrified stack as the engine halves it (ADR-123).
    /// </summary>
    internal static long RetaliationLoss(BattleState battle, BattleUnit unit, BattleUnit target, bool isRanged, int expected)
    {
        var penalty = 0;
        var hitsBack = isRanged ? Retaliation.ShootsBack(battle, target, unit, out penalty) : Retaliation.StrikesBack(target, unit);
        if (!hitsBack)
        {
            return 0;
        }

        var first = !isRanged && Retaliation.AnswersFirst(target, unit);
        var left = first ? target.TotalHealth : target.TotalHealth - expected;
        if (left <= 0)
        {
            return 0;
        }

        var survivors = (left + target.Creature.Health - 1) / target.Creature.Health;
        var damage = (long)DamageCalculator.Expected(battle, target, unit, isRanged, penalty) * survivors / Math.Max(1, target.Count);
        if (target.Has(Magic.SpellStatus.Blind | Magic.SpellStatus.NoAttack))
        {
            damage = Math.Max(1, damage / 2);
        }

        return Worth(unit, (int)Math.Min(int.MaxValue, damage));
    }

    /// <summary>
    /// Whether the unit waits for an own stack still to act this round that hits <paramref name="target"/> without being hit back (ADR-188 d):
    /// the target would hit back, the unit has not waited this round, and such a stack can shoot it or reach it now. Never for a blinded target:
    /// any hit wakes it (ADR-123), so the free hit first would turn the half return blow this unit meets now into a whole one.
    /// </summary>
    private static bool WaitsForAFreeHit(BattleState battle, BattleUnit unit, BattleUnit target)
    {
        if (battle.WaitedThisRound.Contains(unit.Id) || target.Has(Magic.SpellStatus.Blind) || RetaliationLoss(battle, unit, target, isRanged: false, 0) == 0)
        {
            return false;
        }

        for (var i = 0; i < battle.Queue.Count; i++)
        {
            var u = battle.GetUnit(battle.Queue[i]);
            if (u.IsAlive && u.Side == unit.Side && !u.IsMachine
                && ((BattleGrid.CanShootNow(battle, u) && BattleGrid.CanShoot(battle, u, target, out _) && RetaliationLoss(battle, u, target, isRanged: true, 0) == 0)
                    || (u.Creature.Has(CapabilityKind.NoEnemyRetaliation) && BattleGrid.AttackPositions(battle, u, target).Count > 0)))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Where the unit stands to strike (ADR-188 b): from <see cref="BattleAiLevel.ProtectShooters"/> on, the placement next to the enemy shooters
    /// that can shoot with the most threat (they cannot while it stands there), else the first.
    /// </summary>
    private static CellPosition BestStand(BattleState battle, BattleUnit unit, IReadOnlyList<CellPosition> positions, BattleAiLevel level)
    {
        if (level < BattleAiLevel.ProtectShooters || positions.Count == 1)
        {
            return positions[0];
        }

        // Each shooter's threat is worked out once; the first placement blocking the most threat wins.
        var shooters = t_shooters ??= [];
        shooters.Clear();
        for (var i = 0; i < battle.Units.Count; i++)
        {
            if (battle.Units[i] is var enemy && enemy.IsAlive && enemy.Side == unit.Side.Opponent() && BattleGrid.CanShootNow(battle, enemy))
            {
                shooters.Add((enemy.Rect, Threat(battle, enemy)));
            }
        }

        var (best, most) = (positions[0], -1L);
        for (var i = 0; i < positions.Count; i++)
        {
            var (position, blocked) = (positions[i], 0L);
            foreach (var (rect, threat) in shooters)
            {
                blocked += unit.RectAt(position).IsAdjacentTo(rect) ? threat : 0;
            }

            if (blocked > most)
            {
                (best, most) = (position, blocked);
            }
        }

        return best;
    }

    /// <summary>
    /// Where a spell may be aimed: each enemy stack for a hostile stack spell, each own stack for a friendly one (and each own stack destroyed in the
    /// battle for a revive that brings them back), every stack for one aimed at either side; the centre of each enemy stack for an area; nowhere for
    /// a side or the field.
    /// </summary>
    internal static IEnumerable<(int? Target, CellPosition? Cell)> Aims(BattleState battle, BattleSide side, Magic.SpellEffect effect) => effect.Reach switch
    {
        Magic.SpellReach.Stack when SpellEffectHandlers.For(effect.Kind) is var handler => battle.Units
            .Where(u => handler.EitherSide(effect) || (u.Side != side) == handler.IsHostile(effect))
            .Where(u => u.IsAlive || BattleMagic.IsFallen(battle, side, effect, u))
            .OrderBy(u => u.Id).Select(u => ((int?)u.Id, (CellPosition?)null)),
        Magic.SpellReach.Area => battle.LivingUnitsOf(side.Opponent()).OrderBy(u => u.Id)
            .Select(u => ((int?)null, (CellPosition?)new CellPosition(u.Position.X + (u.Width / 2), u.Position.Y + (u.Height / 2)))),
        _ => [(null, null)],
    };

    /// <summary>The enemy shooters <see cref="BestStand"/> weighs, with their threat, reused on each thread.</summary>
    [ThreadStatic]
    private static List<(CellRect Rect, long Threat)>? t_shooters;
}
