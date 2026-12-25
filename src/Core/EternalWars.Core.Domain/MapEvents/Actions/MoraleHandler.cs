using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Localisation;

namespace EternalWars.Core.Domain.MapEvents.Actions;

/// <summary>Morale or luck for the hero until its next battle, each at most <see cref="MapEventService.MaxMoraleOrLuck"/> either way.</summary>
internal sealed class MoraleHandler : HeroActionHandler<MoraleAction>
{
    protected override void ApplyTo(MapEventActionContext context, Hero hero, MoraleAction action)
    {
        context.GrantForNextBattle(
            hero,
            $"event:{MapEventService.EventOf(context.Run).Name}",
            Math.Clamp(action.Morale, -MapEventService.MaxMoraleOrLuck, MapEventService.MaxMoraleOrLuck),
            Math.Clamp(action.Luck, -MapEventService.MaxMoraleOrLuck, MapEventService.MaxMoraleOrLuck));
    }

    protected override KeyedLine Describe(GameState state, MoraleAction action) => (action.Morale, action.Luck) switch
    {
        (0, 0) => KeyedLine.Written(""),
        (_, 0) => KeyedLine.Of("event.gain.morale", ("morale", Signed(action.Morale))),
        (0, _) => KeyedLine.Of("event.gain.luck", ("luck", Signed(action.Luck))),
        _ => KeyedLine.Of("event.gain.morale-and-luck", ("morale", Signed(action.Morale)), ("luck", Signed(action.Luck))),
    };

    protected override string Line(MoraleAction action, GameState? state) =>
        Texts.Line("event.do.morale", ("morale", $"{action.Morale:+0;−0;0}"), ("luck", $"{action.Luck:+0;−0;0}"));

    protected override EventWorth Worth(IMapEventValuer valuer, MoraleAction action) =>
        valuer.Hero is null ? EventWorth.Nothing : EventWorth.Gain(150 * (Math.Clamp(action.Morale, -3, 3) + Math.Clamp(action.Luck, -3, 3)));
}
