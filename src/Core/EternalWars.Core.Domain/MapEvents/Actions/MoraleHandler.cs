using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;

namespace EternalWars.Core.Domain.MapEvents.Actions;

/// <summary>Morale or luck for the hero until its next battle, each at most <see cref="MapEventService.MaxMoraleOrLuck"/> either way.</summary>
internal sealed class MoraleHandler : HeroActionHandler<MoraleAction>
{
    protected override void ApplyTo(MapEventActionContext context, Hero hero, MoraleAction action)
    {
        context.Service.Progression.GrantForNextBattle(
            hero,
            $"event:{MapEventService.EventOf(context.Run).Name}",
            Math.Clamp(action.Morale, -MapEventService.MaxMoraleOrLuck, MapEventService.MaxMoraleOrLuck),
            Math.Clamp(action.Luck, -MapEventService.MaxMoraleOrLuck, MapEventService.MaxMoraleOrLuck));
    }

    protected override string Describe(GameState state, MoraleAction action) =>
        string.Join(", ", new[] { action.Morale != 0 ? $"{Signed(action.Morale)} morale" : null, action.Luck != 0 ? $"{Signed(action.Luck)} luck" : null }.OfType<string>());

    protected override string Line(MoraleAction action, GameState? state) =>
        $"Morale {action.Morale:+0;−0;0}, luck {action.Luck:+0;−0;0} until the next battle";

    protected override EventWorth Worth(IMapEventValuer valuer, MoraleAction action) =>
        valuer.Hero is null ? EventWorth.Nothing : EventWorth.Gain(150 * (Math.Clamp(action.Morale, -3, 3) + Math.Clamp(action.Luck, -3, 3)));
}
