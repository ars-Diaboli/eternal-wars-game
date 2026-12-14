using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Battles.Spells;
using EternalWars.Core.Events;

namespace EternalWars.Core.Domain.Battles;

/// <summary>Creature and lasting spell values shared by battle decisions and spell scoring.</summary>
internal static class BattleValuation
{
    /// <summary>What a buff or curse is worth a round, in percent of the stack's creature value (ADR-123, proposal).</summary>
    public const int EnchantPercentPerRound = 4;

    /// <summary>The same for a spell that takes a stack's turns away or makes it act at random (Blind, Stasis, Confusion, Frenzy; proposal).</summary>
    public const int ControlPercentPerRound = 10;

    /// <summary>The same for a spell that makes the stack fight for the caster (Hypnotize, Puppet Master; ADR-150, proposal): its turns lost and won.</summary>
    public const int TakenPercentPerRound = 20;

    /// <summary>The most rounds a lasting spell is counted for (a spell for the battle counts this many).</summary>
    public const int MaxValuedRounds = 5;

    /// <summary>A stack's creature value.</summary>
    internal static long StackValue(BattleUnit unit) => (long)unit.Count * unit.Creature.FightValue;

    /// <summary>The creature value of the hit points (up to the stack's health) a blow or spell takes off or gives back.</summary>
    internal static long Worth(BattleUnit unit, int damage) => (long)Math.Min(damage, unit.TotalHealth) * unit.Creature.FightValue / unit.Creature.Health;

    /// <summary>
    /// How well <paramref name="side"/> stands (ADR-188 e): the creature value of the health of its stacks less the enemy's (copies left out; a
    /// beaten side's count for nothing, its army is lost), plus what the lasting spells on them are still worth, at the usual share a round for
    /// the rounds or turns they have left, for the side that cast them and against the other.
    /// </summary>
    internal static long Standing(BattleState battle, BattleSide side)
    {
        long standing = 0;
        foreach (var unit in battle.LivingUnits.Where(u => !u.IsCopy && (battle.Winner is not { } winner || u.Side == winner)))
        {
            standing += (unit.Side == side ? 1 : -1) * Worth(unit, unit.TotalHealth);
            foreach (var spell in unit.Spells.Where(s => !s.IsMartyr && !s.Modifiers.IsEmpty))
            {
                var left = Math.Min(MaxValuedRounds, spell.TurnsLeft ?? (spell.UntilRound - battle.Round + 1));
                if (left <= 0)
                {
                    continue;
                }

                var m = spell.Modifiers;
                var percent = m.Has(Magic.SpellStatus.Controlled) ? TakenPercentPerRound
                    : m.Has(Magic.SpellStatus.Blind | Magic.SpellStatus.Stasis | Magic.SpellStatus.Confused | Magic.SpellStatus.Frenzied) ? ControlPercentPerRound
                    : EnchantPercentPerRound;
                standing += (spell.Caster == side ? 1 : -1) * StackValue(unit) * percent * left / 100;
            }
        }

        return standing;
    }
}
