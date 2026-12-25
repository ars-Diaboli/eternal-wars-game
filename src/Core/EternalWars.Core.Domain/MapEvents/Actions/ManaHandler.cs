using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Localisation;

namespace EternalWars.Core.Domain.MapEvents.Actions;

/// <summary>Changes the hero's mana: up to twice its maximum, down to 0.</summary>
internal sealed class ManaHandler : HeroActionHandler<ManaAction>
{
    protected override void ApplyTo(MapEventActionContext context, Hero hero, ManaAction action)
    {
        var amount = context.Evaluate(action.Amount);
        var before = hero.Mana;
        if (amount > 0)
        {
            context.GainMana(hero, amount);
        }
        else if (amount < 0 && before > 0)
        {
            hero.Mana = before + amount;
            context.Events.Publish(new HeroManaSpent(hero.Id, before - hero.Mana, hero.Mana, hero.MaxMana));
        }
    }

    protected override EventAction Fix(MapEventActionContext context, ManaAction action) =>
        action with { Amount = new NumberExpr(context.Evaluate(action.Amount)) };

    protected override KeyedLine Describe(GameState state, ManaAction action) => KeyedLine.Of("event.gain.mana", ("amount", Signed(Amount(action.Amount))));

    protected override IEnumerable<EventExpr> Expressions(ManaAction action) => [action.Amount];

    protected override string Line(ManaAction action, GameState? state) => Gain(action.Amount, Texts.Key("event.do.give-mana"), Texts.Key("event.do.take-mana"));

    protected override EventWorth Worth(IMapEventValuer valuer, ManaAction action) =>
        valuer.Hero is { } hero ? EventWorth.Gain(2 * Math.Max(-hero.Mana, valuer.Average(action.Amount))) : EventWorth.Nothing;
}
