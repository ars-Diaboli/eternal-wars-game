using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;

namespace EternalWars.Core.Domain.MapEvents.Actions;

/// <summary>
/// The end of the game for the event's player (ADR-242): noted for the game flow, which ends the game or defeats the player once the command is
/// settled; the event stops here. Without a player (a neutral town's event) nothing happens.
/// </summary>
internal sealed class EndGameHandler : MapEventActionHandler<EndGameAction>
{
    public override bool IsReward => false;

    protected override bool Apply(MapEventActionContext context, EndGameAction action)
    {
        if (context.Run.Player is { } player)
        {
            context.State.ScriptedEnd = new ScriptedEnd(player, action.Won, action.Text);
        }

        return false;
    }

    protected override string Line(EndGameAction action, GameState? state) =>
        action.Text.Length == 0 ? Texts.Line(action.Won ? Texts.Key("event.do.win") : Texts.Key("event.do.lose"))
        : Texts.Line(action.Won ? Texts.Key("event.do.win-text") : Texts.Key("event.do.lose-text"), ("text", MapEventText.Short(action.Text)));

    protected override EventWorth Worth(IMapEventValuer valuer, EndGameAction action) => EventWorth.Stop;
}
