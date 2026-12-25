using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Localisation;

namespace EternalWars.Core.Domain.MapEvents.Actions;

/// <summary>Experience for the hero (gains only).</summary>
internal sealed class ExperienceHandler : HeroActionHandler<ExperienceAction>
{
    protected override void ApplyTo(MapEventActionContext context, Hero hero, ExperienceAction action)
    {
        if (context.Evaluate(action.Amount) is > 0 and var gained)
        {
            context.GrantExperience(hero, gained);
        }
    }

    protected override EventAction Fix(MapEventActionContext context, ExperienceAction action) =>
        action with { Amount = new NumberExpr(context.Evaluate(action.Amount)) };

    protected override KeyedLine Describe(GameState state, ExperienceAction action) =>
        KeyedLine.Of("event.gain.experience", ("amount", Signed(Amount(action.Amount))));

    protected override IEnumerable<EventExpr> Expressions(ExperienceAction action) => [action.Amount];

    protected override string Line(ExperienceAction action, GameState? state) => Texts.Line("event.do.experience", ("amount", Expr(action.Amount)));

    protected override EventWorth Worth(IMapEventValuer valuer, ExperienceAction action) =>
        valuer.Hero is null ? EventWorth.Nothing : EventWorth.Gain(Math.Max(0, valuer.Average(action.Amount)));
}
