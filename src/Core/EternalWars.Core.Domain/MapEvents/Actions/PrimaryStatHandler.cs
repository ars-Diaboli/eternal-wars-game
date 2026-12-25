using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Localisation;

namespace EternalWars.Core.Domain.MapEvents.Actions;

/// <summary>A primary stat of the hero (gains only).</summary>
internal sealed class PrimaryStatHandler : HeroActionHandler<PrimaryStatAction>
{
    protected override void ApplyTo(MapEventActionContext context, Hero hero, PrimaryStatAction action)
    {
        if (context.Evaluate(action.Amount) is > 0 and var raised)
        {
            context.RaiseStat(hero, action.Stat, raised);
        }
    }

    protected override EventAction Fix(MapEventActionContext context, PrimaryStatAction action) =>
        action with { Amount = new NumberExpr(context.Evaluate(action.Amount)) };

    protected override KeyedLine Describe(GameState state, PrimaryStatAction action) =>
        KeyedLine.Of("event.gain.stat", ("amount", Signed(Amount(action.Amount))), ("stat", action.Stat));

    protected override IEnumerable<EventExpr> Expressions(PrimaryStatAction action) => [action.Amount];

    protected override string Line(PrimaryStatAction action, GameState? state) => Texts.Line("event.do.give", ("amount", Expr(action.Amount)), ("what", action.Stat));

    protected override EventWorth Worth(IMapEventValuer valuer, PrimaryStatAction action) =>
        valuer.Hero is null ? EventWorth.Nothing : EventWorth.Gain(750 * Math.Max(0, valuer.Average(action.Amount)));
}
