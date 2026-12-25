using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;

namespace EternalWars.Core.Domain.MapEvents.Actions;

/// <summary>A resource for the player, or taken from it down to 0.</summary>
internal sealed class ResourceHandler : MapEventActionHandler<ResourceAction>
{
    protected override bool Apply(MapEventActionContext context, ResourceAction action)
    {
        if (context.Run.Player is { } player)
        {
            Give(context, player, action.Resource, context.Evaluate(action.Amount));
        }

        return true;
    }

    protected override EventAction Fix(MapEventActionContext context, ResourceAction action) =>
        action with { Amount = new NumberExpr(context.Evaluate(action.Amount)) };

    protected override KeyedLine Describe(GameState state, ResourceAction action) =>
        KeyedLine.Of("event.gain.resource", ("amount", Signed(Amount(action.Amount))), ("resource", action.Resource));

    private static void Give(MapEventActionContext context, PlayerId player, ResourceType resource, int amount)
    {
        if (amount > 0)
        {
            context.GrantResources(player, ResourceSet.Of(resource, amount));
        }
        else if (Math.Min(-amount, context.State.GetPlayer(player).Resources[resource]) is > 0 and var taken)
        {
            context.SetResources(player, context.State.GetPlayer(player).Resources - ResourceSet.Of(resource, taken));
        }
    }

    protected override IEnumerable<EventExpr> Expressions(ResourceAction action) => [action.Amount];

    protected override string Line(ResourceAction action, GameState? state) =>
        Gain(action.Amount, Texts.Key("event.do.give"), Texts.Key("event.do.take"), ("what", action.Resource));

    /// <summary>What is taken counts only down to what the player has.</summary>
    protected override EventWorth Worth(IMapEventValuer valuer, ResourceAction action)
    {
        if (valuer.Scope.Player is not { } player)
        {
            return EventWorth.Nothing;
        }

        var amount = valuer.Average(action.Amount);
        var gold = AI.AiContext.GoldValue(action.Resource, 1);
        return EventWorth.Gain(amount >= 0 ? amount * gold : -Math.Min(-amount, valuer.State.GetPlayer(player).Resources[action.Resource]) * gold);
    }
}
