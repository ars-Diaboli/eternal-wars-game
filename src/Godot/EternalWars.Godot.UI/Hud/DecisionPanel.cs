using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Decisions;
using EternalWars.Core.Domain.Info;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.Shared.Events;
using EternalWars.Godot.UI.Hud.Decisions;
using Godot;

namespace EternalWars.Godot.UI.Hud;

/// <summary>
/// The question card (ADR-309) for pending decisions: chest reward, guard offers, map event messages, questions and full armies, the battle
/// width and quick combat. A picture of the kind of question on top (<see cref="QuestionPictures"/>), the question, then one button per
/// answer; more than <see cref="MaxButtons"/> answers (a town gate's towns) are a scrolling list of rows. Each kind of question has its builder
/// (<see cref="IDecisionBuilder"/>), its words from <see cref="DecisionText"/> (ADR-453). Answers are commands; the card hides itself when the
/// decision is resolved. A right click on the question opens the information window of what it is about, on a skill, a town or a stack to
/// choose that one's (ADR-154).
/// </summary>
public partial class DecisionPanel : PanelContainer
{
    /// <summary>The most answers shown as a row of buttons; more are a list.</summary>
    public const int MaxButtons = 4;

    /// <summary>The picture's size on the card (the files are 1024 × 576).</summary>
    public static readonly Vector2 PictureSize = new(480, 270);

    /// <summary>Where the question pictures are, <c>q_&lt;id&gt;.png</c>.</summary>
    private const string PictureFolder = "res://shared/textures/ui/questions/";

    /// <summary>The list's tallest before it scrolls.</summary>
    private const float ListHeight = 240;

    private readonly Label _prompt = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart };
    private readonly HBoxContainer _buttons = new() { Alignment = BoxContainer.AlignmentMode.End }; // along the bottom, at the right (ADR-204)
    private readonly VBoxContainer _list = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill };
    private readonly ScrollContainer _listScroll = new() { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, Visible = false };
    private readonly PanelContainer _picture = new() { Name = "Picture", CustomMinimumSize = Vector2.Zero };
    private string? _pictureId;
    private GameSession _session = null!;
    private object? _shownDecision; // the question the panel was last refreshed with
    private Func<Core.Domain.Common.PlayerId, bool> _playsHere = null!;
    public event Action<GameCommand>? HintSkipped;

    private Func<bool> _showHints = () => true;
    private DecisionCard _card = null!;

    /// <summary>The builder of each kind of question (ADR-453).</summary>
    private IReadOnlyDictionary<Type, IDecisionBuilder> _builders = null!;

    /// <summary>
    /// <paramref name="playsHere"/> says whose questions are asked at this screen (ADR-192): every human's by default; a battle's stays shown, its
    /// buttons are the battle's own. <paramref name="showHints"/> says whether a map event's hint is shown (ADR-474); the input controller acknowledges hidden hints.
    /// </summary>
    public void Bind(GameSession session, Func<Core.Domain.Common.PlayerId, bool>? playsHere = null, Func<bool>? showHints = null)
    {
        _session = session;
        _playsHere = playsHere ?? (player => session.State.GetPlayer(player).IsHuman);
        _showHints = showHints ?? (() => true);
        _card = new DecisionCard(session, _prompt, _buttons, Answer, () => Visible = false);
        _builders = DecisionBuilders.Create(_playsHere, session);
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", UiSpacing.Gap);
        AddChild(box);
        _picture.AddThemeStyleboxOverride("panel", UiTheme.Box(QuestionSlate, Colors.Transparent, 0, borderWidth: 0));
        _picture.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        box.AddChild(_picture);
        box.AddChild(_prompt.WithInfo(detailed => _session.State.PendingDecision is { } decision
            ? InfoSheets.Decision(_session.State, _session.State.CurrentPlayer.Id, decision, detailed)
            : null));
        _list.AddThemeConstantOverride("separation", UiSpacing.Cell);
        _listScroll.AddChild(_list);
        box.AddChild(_listScroll);
        box.AddChild(_buttons);
        Visible = false;

        // Once for a burst (a round's start, a question and its battle), at the end of the frame. An event of another person's command of a
        // simultaneous day asks for none: its battle and question are theirs (ADR-366).
        var refresh = new RefreshScheduler(this, Refresh);
        void InShownTurn()
        {
            if (_session.InShownTurn)
            {
                refresh.Request();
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
        _card.Closer = null;

        var state = _session.State;
        Visible = state.PendingDecision is BattleDecision || (state.PendingDecision is not null && _playsHere(state.CurrentPlayer.Id));
        var builder = state.PendingDecision is { } decision && _builders.TryGetValue(decision.GetType(), out var found) ? found : null;
        foreach (var other in _builders.Values.Where(b => b != builder))
        {
            other.Forget();
        }

        builder?.Build(_card, state.PendingDecision!);
        ShowPicture(state.PendingDecision is { } pending ? QuestionPictures.Of(state, pending) : null);
        ListLongAnswers();
    }

    /// <summary>The card's slate, which the pictures' faded edges meet (RGB 28, 31, 38).</summary>
    private static readonly Color QuestionSlate = new(28 / 255f, 31 / 255f, 38 / 255f);

    /// <summary>
    /// The picture of the kind of question, <paramref name="id"/>'s file; until the file exists, a low slate box with the picture's name. No
    /// picture (null): the card has none.
    /// </summary>
    private void ShowPicture(string? id)
    {
        _picture.Visible = id is not null;
        if (id == _pictureId)
        {
            return;
        }

        _pictureId = id;
        _picture.ClearChildren(detach: true);
        if (id is null)
        {
            return;
        }

        var path = PictureFolder + id + ".png";
        if (ResourceLoader.Exists(path) && ResourceLoader.Load<Texture2D>(path) is { } texture)
        {
            _picture.AddChild(new TextureRect
            {
                Texture = texture, CustomMinimumSize = PictureSize, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, MouseFilter = MouseFilterEnum.Ignore,
            });
            return;
        }

        // A placeholder until the question pictures are painted (step 5 of the HUD plan): low, so the card does not stand empty.
        var name = id.StartsWith("q_", StringComparison.Ordinal) ? id[2..] : id;
        _picture.AddChild(new Label
        {
            Text = char.ToUpperInvariant(name[0]) + name[1..].Replace('-', ' '), ThemeTypeVariation = UiTheme.QuietLabel,
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
            CustomMinimumSize = new Vector2(PictureSize.X, 72), MouseFilter = MouseFilterEnum.Ignore,
        });
    }

    /// <summary>More than <see cref="MaxButtons"/> answers: they move into the scrolling list, one row each, the text at the left; the
    /// answer that declines or confirms (Leave, Stay, Keep) stays a button below it.</summary>
    private void ListLongAnswers()
    {
        var answers = _buttons.GetChildren().OfType<Control>().ToList();
        _listScroll.Visible = answers.Count > MaxButtons;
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
            }

            _list.AddChild(answer);
        }

        _listScroll.CustomMinimumSize = new Vector2(0, Math.Min(ListHeight, _list.GetCombinedMinimumSize().Y));
    }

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
