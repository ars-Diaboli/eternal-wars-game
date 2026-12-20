using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Decisions;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.Shared.Map;
using EternalWars.Godot.UI.Widgets;
using Godot;

namespace EternalWars.Godot.UI.Hud.Decisions;

/// <summary>One view-local selection. Press an outcome to select it, then confirm to submit it (ADR-687, ADR-699).</summary>
internal sealed class DecisionCard(GameSession session, AdventureCard view, HBoxContainer answers, Action<GameCommand> answer, Action hide)
{
    private readonly List<string> _effects = [];
    private readonly Button _confirm = new Button().WithIcon(UiIcon.Confirm, keepText: true);
    private GameCommand? _selection;
    private ButtonGroup? _group;

    public GameSession Session => session;
    public GameState State => session.State;
    public PlayerId Player => State.CurrentPlayer.Id;
    public string Prompt { set => view.Prompt.Text = value; }
    public HBoxContainer Answers => answers;
    public Button? Closer { get; set; }
    public bool HasOutcomeRows { get; private set; }
    public HBoxContainer Footer { get; } = new() { Alignment = BoxContainer.AlignmentMode.End };

    public void Bind()
    {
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
        HasOutcomeRows = false;
        _selection = null;
        Closer = null;
        _confirm.Text = Texts.Key("card.confirm");
        _confirm.AccessibilityDescription = Texts.Line("card.select");
        _confirm.Disabled = true;
        var choosing = pending is not (null or BattleDecision or HeroExchangeDecision or MapEventArmyDecision or MapEventDecision { IsQuestion: false });
        _group = choosing ? new ButtonGroup { AllowUnpress = false } : null;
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
        if (_group is not null)
        {
            button.ToggleMode = true;
            button.ButtonGroup = _group;
            button.AddThemeColorOverride(UiTheme.SelectionColor, Palette.ForPlayer(State, Player));
            if (!string.IsNullOrEmpty(effect))
            {
                HasOutcomeRows = true;
                ShowOutcome(button, text, effect);
            }

            button.Pressed += () =>
            {
                _selection = command;
                _confirm.AccessibilityDescription = text;
                _confirm.Text = Texts.Line("card.chosen", ("answer", text));
                if (_confirm.GetCombinedMinimumSize().X > UiSizes.MessageWidth || text.Contains('\n'))
                {
                    // A long scenario answer wraps on its selected row. Keep the footer within the card.
                    _confirm.Text = Texts.Key("card.confirm");
                }

                if (_confirm.Disabled)
                {
                    _confirm.Disabled = false;
                    FocusOrder.Chain(FocusOrder.Focusable(view));
                }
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

    /// <summary>The whole row is one button. Its two captions wrap independently, including user-authored event text.</summary>
    private static void ShowOutcome(Button button, string text, string effect)
    {
        button.Text = "";
        button.SetMeta(AutoInput.LabelMeta, text);
        button.AccessibilityName = Texts.Line("card.option", ("answer", text), ("effect", effect));
        var row = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        var tick = new Label
        {
            CustomMinimumSize = UiSizes.Width(UiIcons.ButtonSize), MouseFilter = Control.MouseFilterEnum.Ignore,
            VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center,
        };
        button.Toggled += selected => tick.Text = selected ? "✓" : "";
        row.AddChild(tick);
        row.AddChild(Caption(text));
        var result = Caption(effect);
        result.SizeFlagsStretchRatio = 2;
        result.HorizontalAlignment = HorizontalAlignment.Right;
        result.AddThemeColorOverride("font_color", UiTheme.HighContrast ? Colors.White : UiTheme.Accent);
        row.AddChild(result);
        button.AddChild(row);
        row.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect, Control.LayoutPresetMode.KeepSize, UiSpacing.Padding);
        void Fit() => button.CustomMinimumSize = UiSizes.Height(row.GetCombinedMinimumSize().Y + (2 * UiSpacing.Padding));
        row.MinimumSizeChanged += Fit;
        Fit();

        static Label Caption(string value) => new()
        {
            Text = value, MouseFilter = Control.MouseFilterEnum.Ignore, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            VerticalAlignment = VerticalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart,
        };
    }

    public void Answer(GameCommand command) => answer(command);

    public void Hide() => hide();
}
