using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Objects;

namespace EternalWars.Core.Domain.MapEvents.Actions;

/// <summary>
/// The last step of a quest stage's completion (EVT-5): the quest object moves on, rivals' open entries become failed history, and the completer's
/// log shows the next proposal or the finished quest. A Quest Guard leaves the map when its last stage is done.
/// </summary>
internal sealed class AdvanceQuestHandler : MapEventActionHandler<MapEventService.AdvanceQuestAction>
{
    public override bool IsReward => false;

    public override bool RequiresHero => true;

    protected override bool Apply(MapEventActionContext context, MapEventService.AdvanceQuestAction action)
    {
        if (context.Hero is { } hero && context.Run.Player is { } completer)
        {
            Advance(context, action, hero, completer);
        }

        return true;
    }

    private static void Advance(MapEventActionContext context, MapEventService.AdvanceQuestAction advance, Hero hero, PlayerId completer)
    {
        var (run, events) = (context.Run, context.Events);
        if (context.State.FindObject(advance.Site) is not QuestSite site || site.Stage != advance.Stage)
        {
            return;
        }

        site.Stage++;
        events.Publish(new QuestStageCompleted(site.Id, run.Event.Name, advance.Stage, hero.Id, completer));
        foreach (var player in context.Data.FailOpenQuestEntries(site.Id, completer))
        {
            events.Publish(new QuestLogChanged(player));
            events.Publish(new QuestLost(site.Id, run.Event.Name, player, completer));
        }

        if (site.Stage < run.Event.Stages.Count)
        {
            context.WriteLog(completer, new QuestLogEntry(site.Id, run.Event.Name, site.Stage, Done: false));
            run.Frames.Push(new MapEventFrame([new MessageAction(run.Event.Stages[site.Stage].Proposal)]));
            return;
        }

        context.WriteLog(completer, new QuestLogEntry(site.Id, run.Event.Name, advance.Stage, Done: true));
        if (site.Kind == MapObjectKind.QuestGuard)
        {
            context.RemoveObject(site);
        }
    }

    protected override string Line(MapEventService.AdvanceQuestAction action, GameState? state) =>
        Texts.Line("event.do.advance-quest", ("quest", action.Site.Value), ("stage", action.Stage + 1));
}
