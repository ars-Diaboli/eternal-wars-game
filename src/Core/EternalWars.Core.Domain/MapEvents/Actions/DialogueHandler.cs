using EternalWars.Core.Domain.Decisions;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;

namespace EternalWars.Core.Domain.MapEvents.Actions;

/// <summary>A dialogue (ADR-242): a person reads its lines, each speaker named (a roster hero by its name); anyone else goes on at once.</summary>
internal sealed class DialogueHandler : MapEventActionHandler<DialogueAction>
{
    public override bool IsReward => false;

    protected override bool Apply(MapEventActionContext context, DialogueAction action)
    {
        var (run, state) = (context.Run, context.State);
        if (action.Lines.Count > 0 && run.Player is { } player && state.GetPlayer(player).IsHuman)
        {
            var lines = action.Lines.Select(l => l with { Speaker = SpeakerName(state, l.Speaker) }).ToList();
            context.Ask(new MapEventDecision(context.CurrentHero?.Id ?? MapEventDecision.NoHero, MapEventService.EventOf(run).Name, lines[0].Text, [], [])
            {
                Dialogue = lines,
            });
        }

        return true;
    }

    /// <summary>A roster hero's name for its id; any other speaker as written.</summary>
    internal static string SpeakerName(GameState? state, string speaker) =>
        state is not null && state.HeroRoster.Contains(speaker) ? state.HeroRoster.Get(speaker).Name : speaker;

    protected override string Line(DialogueAction action, GameState? state) => action.Lines switch
    {
        [] => Texts.Line("event.do.dialogue-empty"),
        [var only] => Texts.Line("event.do.dialogue", ("line", Said(state, only))),
        [var first, ..] => Texts.Plural("event.do.dialogue-lines", action.Lines.Count, ("line", Said(state, first))),
    };

    private static string Said(GameState? state, DialogueLine line) =>
        string.IsNullOrWhiteSpace(line.Speaker)
            ? $"\"{MapEventText.Short(line.Text)}\""
            : $"{SpeakerName(state, line.Speaker)}: \"{MapEventText.Short(line.Text)}\"";
}
