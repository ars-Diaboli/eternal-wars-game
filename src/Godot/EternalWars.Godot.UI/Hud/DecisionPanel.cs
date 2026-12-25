using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Decisions;
using EternalWars.Core.Domain.Info;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.Shared.Events;
using EternalWars.Godot.UI.Hud.Decisions;
using EternalWars.Godot.UI.Widgets;
using Godot;

namespace EternalWars.Godot.UI.Hud;

/// <summary>
/// The question card (ADR-309) for pending decisions: chest reward, guard offers, map event messages, questions and full armies, the battle
/// width and quick combat. A picture of the kind of question on top (<see cref="QuestionPictures"/>), the question, then one button per
/// answer. Choices with individual outcomes and long lists of answers use full-width rows. Each kind of question has its builder
/// (<see cref="IDecisionBuilder"/>), its words from <see cref="DecisionText"/> (ADR-453). Answers are commands; the card opens once the hero has
/// walked to what asks (ADR-754) and hides itself when the decision is resolved. A right click on the question opens the information window of what it is about, on a skill, a town or a stack to
/// choose that one's (ADR-154).
/// </summary>
public partial class DecisionPanel : PanelContainer
{
    /// <summary>The most answers shown as a row of buttons; more are a list.</summary>
    public const int MaxButtons = 4;

    private readonly AdventureCard _view = new();
    private readonly HBoxContainer _buttons = new() { Alignment = BoxContainer.AlignmentMode.End }; // along the bottom, at the right (ADR-204)
    private readonly VBoxContainer _list = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill };
    private readonly ScrollContainer _listScroll = new() { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, Visible = false };
    private GameSession _session = null!;
    private object? _shownDecision; // the question the panel was last refreshed with
    private Func<Core.Domain.Common.PlayerId, bool> _playsHere = null!;
    public event Action<GameCommand>? HintSkipped;

    private Func<bool> _showHints = () => true;
    private ArrivingQuestion _arriving = null!;
    private RefreshScheduler _refresh = null!;
    private DecisionCard _card = null!;

    /// <summary>The builder of each kind of question (ADR-453).</summary>
    private IReadOnlyDictionary<Type, IDecisionBuilder> _builders = null!;

    /// <summary>Whether a question of this screen's player waits for a hero still walking to it (ADR-754).</summary>
    public bool IsWaiting => _arriving.IsAhead && _playsHere(_session.State.CurrentPlayer.Id);

    /// <summary>The card was brought up to date: it may show, hide or wait now.</summary>
    public event Action? Refreshed;

    /// <summary>
    /// <paramref name="playsHere"/> says whose questions are asked at this screen (ADR-192): every human's by default; a battle's stays shown, its
    /// buttons are the battle's own. <paramref name="showHints"/> says whether a map event's hint is shown (ADR-474); the input controller acknowledges hidden hints.
    /// <paramref name="afterWalk"/> runs an action once the heroes' steps have played (ADR-754); none where no walk is shown.
    /// </summary>
    public void Bind(GameSession session, Func<Core.Domain.Common.PlayerId, bool>? playsHere = null, Func<bool>? showHints = null,
        Action<Action>? afterWalk = null)
    {
        _session = session;
        _playsHere = playsHere ?? (player => session.State.GetPlayer(player).IsHuman);
        _showHints = showHints ?? (() => true);
        _arriving = new ArrivingQuestion(() => session.State.PendingDecision, afterWalk);
        _card = new DecisionCard(session, _view, _buttons, Answer, Hide);
        _builders = DecisionBuilders.Create(_playsHere, session);
        AddChild(_view);
        _view.Bind(passive: false);
        _view.Prompt.WithInfo(detailed => _session.State.PendingDecision is { } decision
            ? InfoSheets.Decision(_session.State, _session.State.CurrentPlayer.Id, decision, detailed)
            : null);
        _list.AddThemeConstantOverride("separation", UiSpacing.Row);
        _list.MinimumSizeChanged += FitList;
        _listScroll.FollowFocus = true;
        _listScroll.AddChild(_list);
        _view.AddChild(_listScroll);
        _view.AddChild(_buttons);
        _card.Bind();
        _view.AddChild(_card.Footer);
        Visible = false;

        // Once for a burst (a round's start, a question and its battle), at the end of the frame. An event of another person's command of a
        // simultaneous day asks for none: its battle and question are theirs (ADR-366).
        _refresh = new RefreshScheduler(this, Refresh);
        void InShownTurn()
        {
            if (_session.InShownTurn)
            {
                _refresh.Request();
            }
        }

        this.SubscribeWhileInTree<DecisionRequested>(session.Events, _ => InShownTurn());
        this.SubscribeWhileInTree<BattleStarted>(session.Events, _ => InShownTurn());
        this.SubscribeWhileInTree<BattleRoundStarted>(session.Events, _ => InShownTurn());
        this.SubscribeWhileInTree<DecisionResolved>(session.Events, _ => InShownTurn());
        // A question resolved in another person's command of a simultaneous day (a defeat) is seen once the game is back in the shown turn (ADR-366).
        this.SubscribeWhileInTree<CommandExecuted>(session.Events, _ =>
        {
            if (!ReferenceEquals(_session.State.PendingDecision, _shownDecision))
            {
                InShownTurn();
            }
        });
        Refresh(); // a loaded game may already be waiting for an answer
    }

    private void Refresh()
    {
        // Another person's command of a simultaneous day: its battle and question are theirs, this screen keeps the one it shows (ADR-366).
        if (!_session.InShownTurn)
        {
            return;
        }

        _shownDecision = _session.State.PendingDecision;
        if (_shownDecision is MapEventDecision { Hint: true } && !_showHints() && _playsHere(_session.State.CurrentPlayer.Id))
        {
            Visible = false;
            HintSkipped?.Invoke(new AnswerMapEventCommand(_session.State.CurrentPlayer.Id, 0)); // the hints are off: read unseen (ADR-474)
            return;
        }

        _buttons.ClearChildren(detach: true);
        _list.ClearChildren(detach: true);

        var state = _session.State;
        Visible = _arriving.Reached(_refresh.Request)
            && (state.PendingDecision is BattleDecision || (state.PendingDecision is not null && _playsHere(state.CurrentPlayer.Id)));
        var builder = state.PendingDecision is { } decision && _builders.TryGetValue(decision.GetType(), out var found) ? found : null;
        foreach (var other in _builders.Values.Where(b => b != builder))
        {
            other.Forget();
        }

        if (Visible && builder is not null)
        {
            _card.Reset(state.PendingDecision);
            builder.Build(_card, state.PendingDecision!);
            ArrangeAnswers();
            if (_card.Footer.Visible)
            {
                var choices = FocusOrder.Focusable(_view).OfType<BaseButton>().Where(b => !b.Disabled).ToList();
                FocusOrder.Chain(choices);
                if (IsVisibleInTree() && GetViewport().GuiGetFocusOwner() is not (LineEdit or TextEdit))
                {
                    choices.FirstOrDefault()?.GrabFocus(hideFocus: true);
                }
            }
        }

        Refreshed?.Invoke();
    }

    /// <summary>Outcomes fill the card's width. Other answers that fit share a row. Leave, Stay and Keep stay below a scrolling list.</summary>
    private void ArrangeAnswers()
    {
        var answers = _buttons.GetChildren().OfType<Control>().ToList();
        _buttons.Visible = answers.Count > 0;
        _listScroll.Visible = _card.HasOutcomeRows || answers.Count > MaxButtons || _buttons.GetCombinedMinimumSize().X > UiSizes.MessageWidth;
        _view.LimitBody(_listScroll.Visible ? 112 : 218);
        if (!_listScroll.Visible)
        {
            return;
        }

        foreach (var answer in answers.Where(a => a != _card.Closer))
        {
            _buttons.RemoveChild(answer);
            answer.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            if (answer is Button row)
            {
                row.Alignment = HorizontalAlignment.Left;
                row.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            }

            _list.AddChild(answer);
        }

        _buttons.Visible = _card.Closer is not null;
        if (_card.Closer is { } closer && _card.HasOutcomeRows)
        {
            closer.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        }

        FitList();
        _listScroll.ScrollVertical = 0;
    }

    private void FitList() => _listScroll.CustomMinimumSize = UiSizes.Height(Math.Min(148, _list.GetCombinedMinimumSize().Y));

    /// <summary>
    /// Answers the question shown: the buttons are rebuilt at the end of the frame, so a second press in the frame its question went (a
    /// double click, a key repeat) must not answer the next one.
    /// </summary>
    private void Answer(GameCommand command)
    {
        if (ReferenceEquals(_session.State.PendingDecision, _shownDecision))
        {
            _session.Execute(command);
        }
    }
}
