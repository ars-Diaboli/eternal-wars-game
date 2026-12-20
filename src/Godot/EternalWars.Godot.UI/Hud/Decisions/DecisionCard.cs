using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Decisions;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;
using Godot;

namespace EternalWars.Godot.UI.Hud.Decisions;

/// <summary>One view-local selection. Only confirmation submits a choice to the pending decision (ADR-687).</summary>
internal sealed class DecisionCard(GameSession session, AdventureCard view, HBoxContainer answers, Action<GameCommand> answer, Action hide)
{
    private readonly List<string> _effects = [];
    private readonly Label _selected = new()
    {
        SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, AutowrapMode = TextServer.AutowrapMode.WordSmart,
        MaxLinesVisible = 2, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
    };
    private readonly Button _confirm = new Button { Text = Texts.Key("card.confirm") }.WithIcon(UiIcon.Confirm, keepText: true);
    private GameCommand? _selection;
    private ButtonGroup? _group;

    public GameSession Session => session;
    public GameState State => session.State;
    public PlayerId Player => State.CurrentPlayer.Id;
    public string Prompt { set => view.Prompt.Text = value; }
    public HBoxContainer Answers => answers;
    public Button? Closer { get; set; }
    public HBoxContainer Footer { get; } = new();

    public void Bind()
    {
        Footer.AddChild(_selected);
        Footer.AddChild(_confirm);
        _confirm.Pressed += () =>
        {
            if (_selection is { } command)
            {
                Answer(command);
            }
        };
    }

    public void Reset(PendingDecision? pending)
    {
        _effects.Clear();
        _selection = null;
        Closer = null;
        _selected.Text = Texts.Key("card.select");
        _confirm.Disabled = true;
        var choosing = pending is not (null or BattleDecision or HeroExchangeDecision or MapEventArmyDecision or MapEventDecision { IsQuestion: false });
        _group = choosing ? new ButtonGroup() : null;
        Footer.Visible = choosing;
        var header = pending switch
        {
            BattleDecision or null => "",
            MapEventDecision { IsQuestion: false } => Texts.Key("card.acknowledge"),
            _ => Texts.Key("card.choice"),
        };
        var hero = pending is null or BattleDecision ? "" : State.FindHero(pending.Hero)?.Name ?? "";
        view.Present(header, hero, pending is null ? null : QuestionPictures.Of(State, pending));
        Prompt = "";
    }

    public void Effect(string line)
    {
        _effects.Add(line);
        view.Consequences(string.Join('\n', _effects));
    }

    public Button Button(string text, GameCommand command, bool disabled = false, string? effect = null)
    {
        var button = new Button { Text = text, Disabled = disabled };
        if (effect is not null)
        {
            Effect(Texts.Line("card.option", ("answer", text), ("effect", effect)));
        }

        if (_group is not null)
        {
            button.ToggleMode = true;
            button.ButtonGroup = _group;
            button.Pressed += () =>
            {
                _selection = command;
                _selected.Text = Texts.Line("card.chosen", ("answer", text));
                _confirm.Disabled = false;
            };
        }
        else
        {
            if (text == DecisionText.Ok)
            {
                button.WithIcon(UiIcon.Confirm, keepText: true);
            }

            button.Pressed += () => Answer(command);
        }

        answers.AddChild(button);
        return button;
    }

    public void Answer(GameCommand command) => answer(command);

    public void Hide() => hide();
}
