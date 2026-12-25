using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.MapEvents.Actions;

namespace EternalWars.Core.Domain.MapEvents;

/// <summary>Offers, never a simulation. Do not evaluate variables, peek inside branches or draw an amount (ADR-687).</summary>
internal static class EventPreview
{
    public static string Answer(GameState state, EventAnswer answer, bool hasHero, bool hasTown)
    {
        var (cost, reward, stopped) = Effects(state, answer.Actions, hasHero, hasTown);
        var lines = new List<string>();
        if (cost.Length > 0)
        {
            lines.Add(cost);
        }

        if (reward.Length > 0)
        {
            lines.Add(reward);
        }

        if (hasHero && !stopped && answer.Actions.OfType<MapEventService.AdvanceQuestAction>().Any())
        {
            lines.Add(Texts.Line("quests.advance"));
        }

        return string.Join("  ·  ", lines);
    }

    public static (string Cost, string Reward, bool Stopped) Effects(
        GameState state, IReadOnlyList<EventAction> actions, bool hasHero, bool hasTown)
    {
        var costs = new List<string>();
        var rewards = new List<string>();
        var stopped = false;
        foreach (var action in actions.SelectMany(a => a is MessageAction m ? m.Rewards : new[] { a }))
        {
            if (action is StopAction)
            {
                stopped = true;
                break;
            }

            var text = PublicEffect(state, action, hasHero, hasTown);
            if (string.IsNullOrEmpty(text))
            {
                continue;
            }

            var taken = action is ArtifactAction { Take: true } or WarMachineAction { Take: true }
                or ResourceAction { Amount: NumberExpr { Value: < 0 } } or CreaturesAction { Count: NumberExpr { Value: < 0 } }
                or ManaAction { Amount: NumberExpr { Value: < 0 } } or MovementAction { Amount: NumberExpr { Value: < 0 } };
            (taken ? costs : rewards).Add(text);
            if (action is EndGameAction)
            {
                stopped = true;
                break;
            }
        }

        return (string.Join(", ", costs), string.Join(", ", rewards), stopped);
    }

    private static string? PublicEffect(GameState state, EventAction action, bool hasHero, bool hasTown)
    {
        var handler = MapEventActionHandlers.For(action);
        if ((!hasHero && handler.RequiresHero) || (!hasTown && action is BuildAction or AvailableCreaturesAction)
            || (!hasHero && !hasTown && action is CreaturesAction or GiveHeroAction { X: null } or GiveHeroAction { Y: null }))
        {
            return null;
        }

        if (handler.Expressions(action).Any(e => e is not NumberExpr))
        {
            return Texts.Line("quests.variable");
        }

        return action switch
        {
            BattleAction => Texts.Line("quests.battle"),
            RevealAction => Texts.Line("quests.reveal"),
            EndGameAction end => Texts.Line(end.Won ? "quests.win" : "quests.lose"),
            QuestionAction or IfAction or RepeatAction or WhileAction or RunEventAction => Texts.Line("quests.conditional"),
            GiveHeroAction or BuildAction or AvailableCreaturesAction => handler.Line(action, state),
            _ => handler.Describe(state, action)?.Text,
        };
    }
}
