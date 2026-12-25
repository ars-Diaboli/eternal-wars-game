using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Magic;

namespace EternalWars.Core.Domain.Battles.Spells;

/// <summary>A curse on enemy stacks (<see cref="EnchantHandler"/>), including the spells that take control of a stack (ADR-150, ADR-152).</summary>
internal sealed class CurseHandler : EnchantHandler
{
    public override SpellEffectKind Kind => SpellEffectKind.Curse;

    public override bool IsHostile(SpellEffect effect) => true;

    /// <summary>
    /// A <c>controlled</c> spell with a health limit (ADR-150) refuses a stack with more total health; a <c>split</c> one (ADR-152) takes the
    /// creatures within the limit instead, so it needs at least one of them and room for the part it splits off.
    /// </summary>
    public override KeyedLine? AimRefusal(CastContext cast, BattleUnit unit)
    {
        var (battle, side, known, effect) = (cast.Battle, cast.Side, cast.Known, cast.Effect);
        if (effect.Split && unit.TotalHealth > BattleMagic.HealthLimit(battle, side, known, cast.CreaturePower))
        {
            if (BattleMagic.SplitCount(battle, side, known, unit, cast.CreaturePower) < 1)
            {
                return KeyedLine.Of("refusal.cast.too-strong-stack", ("creature", unit.Creature.Name), ("spell", known.Spell.Name),
                    ("health", BattleMagic.HealthLimit(battle, side, known, cast.CreaturePower)));
            }

            if (BattleMagic.PlacementNear(battle, unit, unit.Creature) is null)
            {
                return KeyedLine.Of("refusal.cast.no-room-to-split", ("creature", unit.Creature.Name));
            }
        }
        else if (effect.HealthLimit > 0 && unit.TotalHealth > BattleMagic.HealthLimit(battle, side, known, cast.CreaturePower))
        {
            return KeyedLine.Of("refusal.cast.too-strong", ("creature", unit.Creature.Name), ("spell", known.Spell.Name),
                ("health", BattleMagic.HealthLimit(battle, side, known, cast.CreaturePower)));
        }

        return null;
    }
}
