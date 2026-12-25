using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Decisions;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Info;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Godot.Shared.Controls;
using Godot;

namespace EternalWars.Godot.UI.Hud.Decisions;

/// <summary>
/// A map event's message (its reward lines, given once read) or question (EVT-4 f), or its dialogue (ADR-242): one line at a time, "Next" shows
/// the next line here, "OK" on the last answers the event so it goes on. A new dialogue starts at its first line.
/// </summary>
internal sealed class MapEventBuilder : DecisionBuilder<MapEventDecision>
{
    /// <summary>The dialogue being read and the line shown.</summary>
    private MapEventDecision? _dialogue;
    private int _line;

    public override void Forget() => _dialogue = null;

    protected override void Build(DecisionCard card, MapEventDecision message)
    {
        if (message.Dialogue.Count > 0)
        {
            ShowDialogue(card, message);
            return;
        }

        _dialogue = null;
        card.Prompt = DecisionText.MapEventWords(message);
        foreach (var line in message.Lines)
        {
            card.Effect(line.Text);
        }

        if (message.IsQuestion)
        {
            var effects = AdventureReport.AnswerEffects(card.State, card.Player);
            var answers = DecisionText.MapEventAnswers(message);
            for (var i = 0; i < answers.Count; i++)
            {
                var effect = effects.ElementAtOrDefault(i) ?? Texts.Line("card.unknown");
                card.Button(answers[i], new AnswerMapEventCommand(card.Player, i),
                    effect: effect.Length == 0 ? Texts.Line("card.unchanged") : effect);
            }
        }
        else
        {
            card.Button(DecisionText.Ok, new AnswerMapEventCommand(card.Player, 0));
        }
    }

    private void ShowDialogue(DecisionCard card, MapEventDecision dialogue)
    {
        if (!Equals(dialogue, _dialogue))
        {
            (_dialogue, _line) = (dialogue, 0);
        }

        card.Prompt = DecisionText.DialogueLine(dialogue, _line);
        if (_line < dialogue.Dialogue.Count - 1)
        {
            var next = new Button { Text = DecisionText.Next }.WithIcon(UiIcon.ArrowRight, keepText: true);
            next.Pressed += () =>
            {
                _line++;
                card.Answers.ClearChildren();
                ShowDialogue(card, dialogue);
            };
            card.Answers.AddChild(next);
            next.CallDeferred(Control.MethodName.GrabFocus);
        }
        else
        {
            card.Button(DecisionText.Ok, new AnswerMapEventCommand(card.Player, 0)).CallDeferred(Control.MethodName.GrabFocus);
        }
    }
}

/// <summary>A map event gave a full army more creatures (EVT-4 e): tick the stacks to keep, one to seven; the rest stay behind.</summary>
internal sealed class MapEventArmyBuilder : DecisionBuilder<MapEventArmyDecision>
{
    protected override void Build(DecisionCard card, MapEventArmyDecision army)
    {
        var player = card.Player;
        card.Prompt = DecisionText.ArmyChoice(card.State, army);
        card.Effect(Texts.Line("card.army"));
        var ticks = army.Stacks.Select((stack, i) => new CheckBox
        {
            Text = DecisionText.Stack(card.State, stack),
            ButtonPressed = i < Core.Domain.Armies.Army.SlotCount,
        }.WithInfo(detailed => card.State.Creatures.Contains(stack.Creature)
            ? InfoSheets.Creature(card.State, stack.Creature, detailed, InfoSheets.Known(stack))
            : null)).ToList();
        var keep = new Button { Text = DecisionText.Keep };
        void Check() => keep.Disabled = ticks.Count(t => t.ButtonPressed) is < 1 or > Core.Domain.Armies.Army.SlotCount;
        foreach (var tick in ticks)
        {
            tick.Toggled += _ => Check();
            card.Answers.AddChild(tick);
        }

        keep.Pressed += () => card.Answer(new ChooseEventArmyCommand(player, [.. ticks.Select((t, i) => (t, i)).Where(x => x.t.ButtonPressed).Select(x => x.i)]));
        card.Answers.AddChild(keep);
        card.Closer = keep;
        Check();
    }
}

/// <summary>Two heroes meet: the exchange screen answers it, the card stays hidden.</summary>
internal sealed class HeroExchangeBuilder : DecisionBuilder<HeroExchangeDecision>
{
    protected override void Build(DecisionCard card, HeroExchangeDecision decision) => card.Hide();
}
