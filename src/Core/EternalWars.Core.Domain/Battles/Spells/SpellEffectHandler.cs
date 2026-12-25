using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Magic;

namespace EternalWars.Core.Domain.Battles.Spells;

/// <summary>The defaults of a <see cref="ISpellEffectHandler"/>: no checks of its own, machines and Stasis keep it off, the AI's usual aims.</summary>
internal abstract class SpellEffectHandler : ISpellEffectHandler
{
    public abstract SpellEffectKind Kind { get; }

    public virtual bool HitsMachines => false;

    public virtual bool PassesStasis => false;

    public virtual bool CreatureCastsWhenIdle => false;

    public virtual bool IsHostile(SpellEffect effect) => false;

    public virtual bool EitherSide(SpellEffect effect) => false;

    public virtual SpellSecondAim SecondAim(SpellEffect effect) => SpellSecondAim.None;

    public virtual KeyedLine? CastRefusal(CastContext cast) => null;

    public virtual KeyedLine? AimRefusal(CastContext cast, BattleUnit unit) => null;

    public virtual KeyedLine? AffectedRefusal(CastContext cast, BattleUnit unit) => null;

    public virtual KeyedLine? SecondRefusal(CastContext cast, BattleUnit unit) => null;

    public virtual (int Id, long Worth)? ChooseSecond(BattleState battle, BattleSide side, KnownSpell known, int? target) => null;

    public virtual bool SpreadsTo(BattleUnit unit) => true;

    public abstract void Apply(CastContext cast, BattleSpellResolver resolver);

    public abstract long Value(CastContext cast);

    public virtual IEnumerable<(int? Target, CellPosition? Cell)> Aims(BattleState battle, BattleSide side, SpellEffect effect) =>
        BattleAiCasting.Aims(battle, side, effect);
}
