using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Decisions;
using EternalWars.Core.Domain.Game;
using EternalWars.Godot.Shared.Controls;
using Godot;

namespace EternalWars.Godot.UI.Hud.Decisions;

/// <summary>
/// The question card's parts that a <see cref="IDecisionBuilder"/> fills (ADR-453): the prompt, the row of answers and the answer that declines
/// or confirms. The card lays the answers out (a long list scrolls) and sends them.
/// </summary>
internal sealed class DecisionCard(GameSession session, Label prompt, HBoxContainer answers, Action<GameCommand> answer, Action hide)
{
    public GameSession Session => session;

    public GameState State => session.State;

    /// <summary>Whose question it is: the player whose turn it is.</summary>
    public PlayerId Player => session.State.CurrentPlayer.Id;

    /// <summary>The question's words, from <see cref="DecisionText"/>.</summary>
    public string Prompt
    {
        set => prompt.Text = value;
    }

    /// <summary>The row the answers go in.</summary>
    public HBoxContainer Answers => answers;

    /// <summary>The answer that declines or confirms (Leave, Stay, Keep): it stays a button under a long list.</summary>
    public Button? Closer { get; set; }

    /// <summary>An answer button that sends <paramref name="command"/>; OK and Accept carry the confirm icon.</summary>
    public Button Button(string text, GameCommand command, bool disabled = false)
    {
        var button = new Button { Text = text, Disabled = disabled };
        if (text is DecisionText.Ok or DecisionText.Accept)
        {
            button.WithIcon(UiIcon.Confirm, keepText: true);
        }

        button.Pressed += () => Answer(command);
        answers.AddChild(button);
        return button;
    }

    /// <summary>Answers the question shown (not one that came after it in the same frame).</summary>
    public void Answer(GameCommand command) => answer(command);

    /// <summary>The card stays hidden for this question (a screen of its own answers it, or nothing may be told).</summary>
    public void Hide() => hide();
}
