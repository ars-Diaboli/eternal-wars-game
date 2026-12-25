using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Localisation;

namespace EternalWars.Core.Domain.MapEvents.Actions;

/// <summary>Gives or takes one of the hero's war machines (ADR-056).</summary>
internal sealed class WarMachineHandler : HeroActionHandler<WarMachineAction>
{
    protected override void ApplyTo(MapEventActionContext context, Hero hero, WarMachineAction action)
    {
        if (!action.Take && hero.AddWarMachine(action.Slot))
        {
            context.Events.Publish(new MapEventWarMachineGained(hero.Id, action.Slot));
        }
        else if (action.Take && hero.RemoveWarMachine(action.Slot))
        {
            context.Events.Publish(new WarMachineLost(hero.Id, action.Slot));
        }
    }

    protected override KeyedLine Describe(GameState state, WarMachineAction action) =>
        KeyedLine.Of(action.Take ? Texts.Key("event.gain.machine-taken") : Texts.Key("event.gain.machine"), ("machine", action.Slot));

    protected override string Line(WarMachineAction action, GameState? state) =>
        Texts.Line(action.Take ? Texts.Key("event.do.take-machine") : Texts.Key("event.do.give-machine"), ("machine", action.Slot));

    protected override EventWorth Worth(IMapEventValuer valuer, WarMachineAction action) =>
        valuer.Hero is not { } hero ? EventWorth.Nothing
        : hero.WarMachines.Contains(action.Slot) == action.Take ? EventWorth.Gain(action.Take ? -300 : 300)
        : EventWorth.Nothing;
}
