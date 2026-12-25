using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Localisation;

namespace EternalWars.Core.Domain.MapEvents.Actions;

/// <summary>Changes the hero's movement points for today, down to 0.</summary>
internal sealed class MovementHandler : HeroActionHandler<MovementAction>
{
    protected override void ApplyTo(MapEventActionContext context, Hero hero, MovementAction action)
    {
        if (context.Evaluate(action.Amount) is not 0 and var points)
        {
            var before = hero.MovementPoints;
            hero.MovementPoints = Math.Max(0, before + points);
            context.Events.Publish(new HeroMovementGained(hero.Id, hero.MovementPoints - before, hero.MovementPoints));
        }
    }

    protected override EventAction Fix(MapEventActionContext context, MovementAction action) =>
        action with { Amount = new NumberExpr(context.Evaluate(action.Amount)) };

    protected override KeyedLine Describe(GameState state, MovementAction action) =>
        KeyedLine.Of("event.gain.movement", ("amount", Signed(Amount(action.Amount))));

    protected override IEnumerable<EventExpr> Expressions(MovementAction action) => [action.Amount];

    protected override string Line(MovementAction action, GameState? state) => Gain(action.Amount, Texts.Key("event.do.give-movement"), Texts.Key("event.do.take-movement"));

    protected override EventWorth Worth(IMapEventValuer valuer, MovementAction action) =>
        valuer.Hero is { } hero ? EventWorth.Gain(Math.Max(-hero.MovementPoints, valuer.Average(action.Amount))) : EventWorth.Nothing;
}
