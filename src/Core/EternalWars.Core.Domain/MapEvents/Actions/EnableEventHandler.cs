using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;

namespace EternalWars.Core.Domain.MapEvents.Actions;

/// <summary>Enable or disable an event; no event named is the one the run is in.</summary>
internal sealed class EnableEventHandler : MapEventActionHandler<EnableEventAction>
{
    public override bool IsReward => false;

    protected override bool Apply(MapEventActionContext context, EnableEventAction action)
    {
        var name = action.Event ?? MapEventService.EventOf(context.Run).Name;
        if (context.Data.IsEnabled(name) != action.Enabled)
        {
            context.Data.SetEnabled(name, action.Enabled);
            context.Events.Publish(new MapEventEnabledChanged(name, action.Enabled));
        }

        return true;
    }

    protected override string Line(EnableEventAction action, GameState? state) =>
        action.Event is null ? Texts.Line(action.Enabled ? Texts.Key("event.do.enable-this") : Texts.Key("event.do.disable-this"))
        : Texts.Line(action.Enabled ? Texts.Key("event.do.enable") : Texts.Key("event.do.disable"), ("event", action.Event));
}
