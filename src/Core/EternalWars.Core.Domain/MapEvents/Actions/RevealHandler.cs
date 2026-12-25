using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;

namespace EternalWars.Core.Domain.MapEvents.Actions;

/// <summary>Reveals a circle of the map to the player (EVT-4 c); the run's place moves there.</summary>
internal sealed class RevealHandler : MapEventActionHandler<RevealAction>
{
    protected override bool Apply(MapEventActionContext context, RevealAction action)
    {
        var run = context.Run;
        if (run.Player is { } viewer)
        {
            run.Place = new MapPosition(action.X, action.Y, action.Level);
            context.RevealArea(viewer, run.Place.Value, action.Radius);
            context.Events.Publish(new AreaRevealed(viewer, run.Place.Value, action.Radius));
        }

        return true;
    }

    protected override MapPosition? Place(RevealAction action) => new MapPosition(action.X, action.Y, action.Level);

    protected override string Line(RevealAction action, GameState? state) =>
        action.Level > 0
            ? Texts.Line("event.do.reveal-level", ("radius", action.Radius), ("x", action.X), ("y", action.Y), ("level", action.Level + 1))
            : Texts.Line("event.do.reveal", ("radius", action.Radius), ("x", action.X), ("y", action.Y));

    protected override EventWorth Worth(IMapEventValuer valuer, RevealAction action) =>
        valuer.Scope.Player is null ? EventWorth.Nothing : EventWorth.Gain(100);
}
