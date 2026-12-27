using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Decisions;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Info;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Presentation;
using EternalWars.Core.Domain.Towns;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.Shared.Events;
using EternalWars.Godot.UI.Books;
using EternalWars.Godot.UI.Hud.ExchangeScreen;
using EternalWars.Godot.UI.Hud.HeroScreen;
using EternalWars.Godot.UI.Widgets;
using Godot;

namespace EternalWars.Godot.UI.Hud;

/// <summary>
/// The exchange screen for a <see cref="HeroExchangeDecision"/> (ADR-153, ADR-407), on one page that scrolls only when the window is too small for it
/// (ADR-460):
/// <list type="bullet">
/// <item>two mirrored hero sides (<see cref="ExchangeHeroPanel"/>), the mover on the left, each laid out as the hero screen (ADR-503): the portrait
/// card with the skills, the paper doll with the war machines and the backpack, and in the row below them its army;</item>
/// <item>a reversible direction, the selected transfer and separate bulk and swap actions, with both results beside the army names;</item>
/// <item>between the two armies the army's action strip, which acts on the stack picked on either side;</item>
/// <item>in the title row Undo (HXS-5), which puts both heroes back as they were when the exchange opened
/// (<see cref="RevertExchangeCommand"/>), greyed until something has changed.</item>
/// </list>
/// Stacks move as on the town screen (ADR-294): a drag, a click then a slot, the quick arrangements, the hover badge (Shift: how many) and Alt +
/// drag send them across. Artifacts move by drag, by a click then a place on either hero, or by their hover badge (worn where the other hero's slot
/// is free, Shift: carried); a war machine by its hover badge. The keys are <see cref="ExchangeScreenKeys"/>': Escape drops what is picked, else
/// ends the exchange (<see cref="CompleteExchangeCommand"/>), as the close button does; Space and Ctrl + Space swap; → and ← with Alt, Shift or
/// Ctrl give; Ctrl + Z reverts. Space is the swap here, so Enter presses the focused button. Tab walks the focus through the page (<see cref="FocusOrder"/>), the
/// arrows to the nearest control. The keys stay off while a question is open, a text field has the focus or a window covers the screen. A right click on a stack, an
/// artifact or a skill opens its information window (ADR-154).
/// </summary>
public partial class ExchangeScreenPanel : PanelContainer, IExchangeScreenHost
{
    /// <summary>Each transfer key, what it does and its way (right: from the left-hand hero to the right-hand one).</summary>
    private static readonly (ExchangeKey Key, Transfer Move, bool Right)[] Keys =
    [
        (ExchangeKey.SwapArmies, Transfer.SwapArmies, true),
        (ExchangeKey.SwapWorn, Transfer.SwapWorn, true),
        (ExchangeKey.GiveArmyRight, Transfer.GiveArmy, true),
        (ExchangeKey.GiveArmyLeft, Transfer.GiveArmy, false),
        (ExchangeKey.GiveArtifactsRight, Transfer.GiveArtifacts, true),
        (ExchangeKey.GiveArtifactsLeft, Transfer.GiveArtifacts, false),
        (ExchangeKey.GiveAllRight, Transfer.GiveAll, true),
        (ExchangeKey.GiveAllLeft, Transfer.GiveAll, false),
    ];

    private readonly VBoxContainer _page = new();
    private readonly Label _title = new() { ThemeTypeVariation = UiTheme.TitleLabel };

    private readonly Button _revert = new Button { Text = Texts.Key("exchange.undo") }.WithIcon(UiIcon.Undo, keepText: true);
    private GameSession _session = null!;
    private ArmyBarGroup _bars = null!;
    private ExchangeHeroPanel _left = null!;
    private ArmyActionStrip _strip = null!;
    private readonly SpellBookView _book = new();
    private Button? _bookOwner;
    private ExchangeHeroPanel _right = null!;
    private HeroExchangeDecision? _exchange;
    private object? _shownDecision; // the question the screen was last refreshed with
    private ArrivingQuestion _arriving = null!; // the heroes meet once the mover has walked there (ADR-754)

    /// <summary>What a transfer button does, from the left-hand hero to the right-hand one or back (swaps have one button).</summary>
    private enum Transfer
    {
        Selected,
        SendKind,
        GiveAll,
        GiveArmy,
        SwapArmies,
        GiveMachines,
        GiveArtifacts,
        SwapWorn,
    }

    /// <summary>Whether a window covers the screen (the game menu, F10): its keys and focus are left alone.</summary>
    public Func<bool>? IsCovered { get; set; }

    /// <summary>The HUD displays the picking instructions, refusals and move results once on the status bar (ADR-204, ADR-694).</summary>
    public Action<string>? Announce { get; set; }

    GameSession IExchangeScreenHost.Session => _session;

    HeroExchangeDecision? IExchangeScreenHost.Exchange =>
        Visible && _exchange is { } shown && _session.State.PendingDecision is HeroExchangeDecision now && now.Equals(shown) ? now : null;

    public void Bind(GameSession session, Action<Action>? afterWalk = null)
    {
        _session = session;
        _arriving = new ArrivingQuestion(() => session.State.PendingDecision, afterWalk);
        _bars = new ArmyBarGroup
        {
            Move = (from, to, count) => MoveCommand(from, to, count),
            Run = RunAll,
            Info = (at, detailed) => _bars.ArmyAt(at.Army)?[at.Slot] is { } stack
                ? InfoSheets.Creature(_session.State, stack.Creature, detailed, InfoSheets.Known(stack))
                : null,
            State = () => _session.State,
            ArmyOf = key => HeroOf(key) is { } hero ? ArmyOf(hero) : null,
            Other = key => Across(key),
            Dismisses = false, // the exchange's question refuses it, and a revert would bring the stack back
            NoDismissal = Texts.Key("exchange.screen.no-dismissal"),
            Status = ShowStatus,
            SplitPreview = PreviewSplit,
            SplitClosed = RefreshTransfers,
        };
        var width = IsInsideTree() ? GetViewportRect().Size.X : 1280;
        _left = new ExchangeHeroPanel(this, left: true, _bars, width);
        _right = new ExchangeHeroPanel(this, left: false, _bars, width);
        _bars.PickChanged += () =>
        {
            if (_bars.Picked is not null)
            {
                _rightward = Equals(_bars.Picked.Army, _left.Key);
                _left.Gear.Unpick(); // a stack picked drops the artifact picked
                _right.Gear.Unpick();
            }

            RefreshTransfers();
        };
        _left.Gear.PickChanged += SelectionChanged;
        _right.Gear.PickChanged += SelectionChanged;
        _left.Pair(_right);
        _right.Pair(_left);
        WatchTargets(_left);
        WatchTargets(_right);

        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        OffsetBottom = -StatusBar.Height; // the status bar stays in sight below (ADR-204)
        OffsetTop = ResourceTopBar.Height; // and the top bar above (ADR-309)
        this.UseOpaqueBackground(UiSpacing.Padding);
        _page.AddThemeConstantOverride("separation", UiSpacing.Gap);
        this.AddScrollingPage(_page); // scrolls only when the window is too small for it (ADR-460)
        _page.AddChild(TitleRow());
        var columns = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        columns.AddThemeConstantOverride("separation", UiSpacing.Gap);
        columns.AddChild(_left.Top); // each side its own panels, as the hero screen's (ADR-503)
        columns.AddChild(TransferPanel());
        columns.AddChild(_right.Top);
        _page.AddChild(columns);
        _page.AddChild(ArmyRow());
        AddChild(_book);
        _book.CloseRequested += CloseBook;
        _left.Gear.BookButton.Pressed += () => OpenBook(_left);
        _right.Gear.BookButton.Pressed += () => OpenBook(_right);
        _strip.KeysAllowed = () => !_book.Visible;
        Resized += FitPanels;
        FitPanels();
        Visible = false;

        _left.Watch(session.Events);
        _right.Watch(session.Events);
        this.SubscribeWhileInTree<DecisionRequested>(session.Events, _ => Refresh());
        this.SubscribeWhileInTree<DecisionResolved>(session.Events, _ => Refresh());
        // A question resolved in another person's command of a simultaneous day (a defeat) is seen once the game is back in the shown turn (ADR-366).
        this.SubscribeWhileInTree<CommandExecuted>(session.Events, _ =>
        {
            if (!ReferenceEquals(_session.State.PendingDecision, _shownDecision))
            {
                Refresh();
            }
        });
        // The armies and the available transfers follow every move.
        new RefreshScheduler(this, RefreshMoves)
            .On<ArmyChanged>(session.Events)
            .On<GarrisonChanged>(session.Events) // a garrison hero's army in a town's exchange (HXS-6)
            .On<WarMachineGiven>(session.Events)
            .On<HeroArtifactsChanged>(session.Events);
        // A revert announces the armies and the artifacts, not the machines: both panels are shown anew (their machines and cards too).
        new RefreshScheduler(this, Refresh).On<ExchangeReverted>(session.Events);
        this.SubscribeWhileInTree<RelicReady>(session.Events, e =>
            ShowStatus(Texts.Line("exchange.screen.pieces-worn", ("relic", _session.State.Artifacts.Get(e.Relic).Name))));
        Refresh();
    }

    /// <summary>
    /// The transfer keys and the focus keys, ahead of the GUI: an arrow with a modifier would move the focus and Space would press the focused
    /// button. A focus outside the screen comes to its first control.
    /// </summary>
    private void OpenBook(ExchangeHeroPanel side)
    {
        if (side.Shown is not { HasSpellBook: true } hero)
        {
            return;
        }

        _bookOwner = side.Gear.BookButton;
        _bookOwner.ReleaseFocus();
        _book.Show(HeroSpellBook.Of(_session.State, hero, null));
    }

    private void CloseBook()
    {
        _book.Close();
        _bookOwner?.GrabFocus();
        _bookOwner = null;
    }

    public override void _Input(InputEvent @event)
    {
        if (!KeysOn())
        {
            return;
        }

        if (_book.Visible)
        {
            if (ExchangeScreenKeys.Pressed(@event, ExchangeKey.Back))
            {
                CloseBook();
                GetViewport().SetInputAsHandled();
            }
            else if (@event is InputEventKey { Pressed: true, Keycode: Key.Left or Key.Right } keyEvent)
            {
                _book.TurnPage(keyEvent.Keycode == Key.Left ? -1 : 1);
                GetViewport().SetInputAsHandled();
            }
            else if (FocusOrder.IsFocusKey(@event) && FocusOrder.Enter(_book, ChainFocus(), @event))
            {
                GetViewport().SetInputAsHandled();
            }

            return;
        }

        if (ExchangeScreenKeys.Pressed(@event, ExchangeKey.Revert))
        {
            Revert();
            GetViewport().SetInputAsHandled();
            return;
        }

        foreach (var (key, move, right) in Keys)
        {
            if (ExchangeScreenKeys.Pressed(@event, key))
            {
                Act(move, right);
                GetViewport().SetInputAsHandled();
                return;
            }
        }

        if (FocusOrder.IsFocusKey(@event) && FocusOrder.Enter(this, ChainFocus(), @event))
        {
            GetViewport().SetInputAsHandled();
        }
    }

    /// <summary>The controller's buttons (ADR-304) go where the keys go.</summary>
    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is InputEventJoypadButton)
        {
            _UnhandledKeyInput(@event);
        }
    }

    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (_book.Visible)
        {
            return;
        }

        if (KeysOn() && ExchangeScreenKeys.Pressed(@event, ExchangeKey.Back))
        {
            Back();
            GetViewport().SetInputAsHandled();
        }
        else if (KeysOn() && HeroScreenKeys.Pressed(@event, HeroKey.ActionMenu))
        {
            OpenActions();
            GetViewport().SetInputAsHandled();
        }
    }

    /// <summary>
    /// The Menu key, the controller's X (ADR-460): the focused stack's actions (the action strip's, sending across among them) or the focused
    /// artifact's (put on or take off, give to the other hero, information) as a list under it.
    /// </summary>
    private void OpenActions()
    {
        var focused = GetViewport().GuiGetFocusOwner();
        foreach (var side in new[] { _left, _right })
        {
            if (focused is Button slot && side.Army.Slots.ToList().IndexOf(slot) is var index and >= 0)
            {
                ActionMenu.Open(slot, _strip.Actions(new ArmySlot(side.Army.ArmyKey, index)));
                return;
            }

            if (focused is ArtifactTile tile && side.Gear.Actions(tile) is { Count: > 0 } actions)
            {
                ActionMenu.Open(tile, actions);
                return;
            }
        }
    }

    public override void _Notification(int what)
    {
        // While an artifact is dragged the places of both heroes that take it are marked (the drag data is set before the notification).
        if (what == NotificationDragBegin && Visible)
        {
            var viewport = GetViewport();
            _draggedItem = ArtifactDrag.Dragged(viewport);
            _draggedStack = viewport.GuiGetDragData().Obj is StackDragPayload stack && stack.Group == _bars ? stack.From : null;
            _left.Gear.DragChanged(_draggedItem);
            _right.Gear.DragChanged(_draggedItem);
            if (_draggedItem is not null || _draggedStack is not null)
            {
                _rightward = _draggedItem is { } item ? item.Hero == _left.Shown?.Id : Equals(_draggedStack?.Army, _left.Key);
                RefreshTransfers();
            }
        }
        else if (what == NotificationDragEnd && (_draggedItem is not null || _draggedStack is not null))
        {
            _draggedItem = null;
            _draggedStack = null;
            _left.Gear.DragChanged(null);
            _right.Gear.DragChanged(null);
            if (_bars.Picked is not null || Item is not null)
            {
                _rightward = Item is { } item ? item.Hero == _left.Shown?.Id : Equals(_bars.Picked?.Army, _left.Key);
            }

            if (SliderDialog.Current is null) // Shift + drop already opened a split preview. SplitClosed restores the headings.
            {
                RefreshTransfers();
            }
        }
    }

    public bool RunAll(IReadOnlyList<GameCommand> commands)
    {
        ShowStatus("");
        foreach (var command in commands)
        {
            var result = _session.Execute(command);
            if (!result.IsAccepted)
            {
                ShowStatus(Texts.Line("common.refused", ("reason", result.Error)));
                return false;
            }
        }

        return true;
    }

    public void ShowStatus(string text)
    {
        if (Visible)
        {
            Announce?.Invoke(text); // a cleared line clears the bar too, so no picking hint or refusal outlives its moment; a hidden screen keeps off it
        }
    }

    /// <summary>The screen's keys act: it shows, uncovered, with no question open and no text field (the LAN chat line) holding the focus.</summary>
    private bool KeysOn() =>
        Visible && !ConfirmDialog.AnyOpen && IsCovered?.Invoke() != true && GetViewport().GuiGetFocusOwner() is not (LineEdit or TextEdit);

    /// <summary>
    /// The focus order: the controls that take the focus in tree order, the title row (Undo, Done), then the left-hand panels, the transfer controls and
    /// the right-hand panels, whose mirrored parts are added right to left so the order runs as the eye does, then the left army, the action strip
    /// and the right army.
    /// </summary>
    private List<Control> ChainFocus()
    {
        var chain = FocusOrder.Focusable(_book.Visible ? _book : _page).Where(c => c is not BaseButton { Disabled: true }).ToList();
        FocusOrder.Chain(chain);
        return chain;
    }

    /// <summary>Escape: drops what is picked (an artifact, then a stack), else ends the exchange.</summary>
    private void Back()
    {
        var unpicked = _left.Gear.Unpick() | _right.Gear.Unpick();
        if (unpicked)
        {
            ShowStatus("");
        }
        else if (_bars.Picked is not null)
        {
            _bars.Picked = null;
        }
        else
        {
            Close();
        }
    }

    private void Close() => RunAll([new CompleteExchangeCommand(_session.State.CurrentPlayer.Id)]);

    /// <summary>Revert (HXS-5): both heroes back as they were when the exchange opened, or why not on the status line.</summary>
    private void Revert()
    {
        if (RevertRefusal() is { } refusal)
        {
            ShowStatus(refusal);
            return;
        }

        ClearSelection();
        if (RunAll([new RevertExchangeCommand(_session.State.CurrentPlayer.Id)]))
        {
            ShowStatus(Texts.Line("exchange.restored"));
        }
    }

    /// <summary>Why Revert would be refused now (the service's rule: something has changed since the exchange opened), or null.</summary>
    private string? RevertRefusal() =>
        ((IExchangeScreenHost)this).Exchange is not { } exchange ? Texts.Line("exchange.closed")
        : exchange.Opened.Count == 0 || !exchange.HasChanged(_session.State) ? Texts.Line("exchange.unchanged")
        : null;

    /// <summary>The hero of a side's key ("left": the mover, "right": the other).</summary>
    private Hero? HeroOf(object key) => (key as string == _left.Key ? _left : _right).Shown;

    /// <summary>The army a side's hero trades: its own, or in a town's exchange (HXS-6) the town's garrison or visiting hero's.</summary>
    private ArmyRef? ArmyOf(Hero hero) =>
        ((IExchangeScreenHost)this).Exchange is not { } exchange ? null
        : exchange.Town is { } town ? ArmyRef.OfTown(town, _session.State.GarrisonOf(hero.Id) is not null ? TownArmy.Garrison : TownArmy.VisitingHero)
        : ArmyRef.OfHero(hero.Id);

    /// <summary>
    /// A stack moved between the panels or within one: between two heroes on the map <see cref="MoveStackCommand"/>; in a town's exchange (HXS-6)
    /// <see cref="MoveTownStackCommand"/> between the garrison (the garrison hero's army, ADR-112) and the visiting hero.
    /// </summary>
    private GameCommand? MoveCommand(ArmySlot from, ArmySlot to, int? count)
    {
        if (HeroOf(from.Army) is not { } source || HeroOf(to.Army) is not { } target)
        {
            return null;
        }

        var player = _session.State.CurrentPlayer.Id;
        return ArmyOf(source) is { Town: { } town } sourceArmy && ArmyOf(target) is { } targetArmy
            ? new MoveTownStackCommand(player, town, sourceArmy.Which, from.Slot, targetArmy.Which, to.Slot, count)
            : new MoveStackCommand(player, source.Id, from.Slot, target.Id, to.Slot, count);
    }

    /// <summary>The other side's army, with the arrow pointing to it from this side.</summary>
    private OtherArmy? Across(object key)
    {
        var right = key as string == _right.Key;
        return (right ? _left : _right).Shown is { } other ? new OtherArmy((right ? _left : _right).Key, right ? "←" : "→", other.Name) : null;
    }

    private void Refresh()
    {
        // Another person's command of a simultaneous day: its battle and question are theirs, this screen keeps the one it shows (ADR-366).
        if (!_session.InShownTurn)
        {
            return;
        }

        _shownDecision = _session.State.PendingDecision;
        if (_book.Visible && !Equals(_shownDecision, _exchange))
        {
            CloseBook();
        }
        if (!_arriving.Reached(Refresh) || _session.State.PendingDecision is not HeroExchangeDecision exchange)
        {
            Visible = false;
            _exchange = null;
            _bars.Picked = null;
            _left.Gear.Reset();
            _right.Gear.Reset();
            ShowStatus("");
            return;
        }

        if (!exchange.Equals(_exchange))
        {
            _rightward = true;
            _details.SetPressedNoSignal(false);
            FitPanels();
            // A new exchange: nothing picked, the backpacks unfiltered, and a focus left on the map behind the screen dropped.
            _bars.Picked = null;
            _left.Gear.Reset();
            _right.Gear.Reset();
            ShowStatus("");
            if (IsInsideTree() && GetViewport().GuiGetFocusOwner() is { } owner && !IsAncestorOf(owner))
            {
                owner.ReleaseFocus();
            }
        }

        _exchange = exchange;
        Visible = true;
        if (_left.Shown is not { } mover || _right.Shown is not { } other)
        {
            return;
        }

        _title.Text = exchange.Town is { } town && _session.State.FindObject(town) is { } place
            ? Texts.Line("exchange.title-town", ("town", place.Name))
            : Texts.Key("exchange.title");
        _left.Show(mover);
        _right.Show(other);
        RefreshTransfers();
        ChainFocus();
    }

    /// <summary>After a move: the two army rows (a town's exchange moves the garrison) and the transfers.</summary>
    private void RefreshMoves()
    {
        if (_left.Shown is { } mover && _right.Shown is { } other)
        {
            _left.ShowArmy(mover);
            _right.ShowArmy(other);
            RefreshTransfers();
        }
    }

    // Layout -----------------------------------------------------------------------------------------------------

    /// <summary>
    /// The title, Undo, then Done, which ends the exchange: one line, so the page keeps
    /// its height for the panels.
    /// </summary>
    private HBoxContainer TitleRow()
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", UiSpacing.Gap);
        if (OS.IsDebugBuild())
        {
            row.AddChild(new Control { CustomMinimumSize = UiSizes.Width(64) }); // leave the live frame rate clear
        }

        row.AddChild(_title);
        row.AddChild(new VSeparator());
        row.AddChild(_left.TitleGroup());
        row.AddChild(new VSeparator());
        row.AddChild(_right.TitleGroup());
        _details.Toggled += _ => FitPanels();
        row.AddChild(_details);
        _revert.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        _revert.Rewritten(b => b.SetMeta(UiIcons.StatusLabelMeta, ExchangeScreenKeys.Hint(ExchangeKey.Revert)));
        _revert.Pressed += Revert;
        row.AddChild(_revert);
        var close = new Button { Text = Texts.Key("exchange.done") };
        close.Pressed += Close;
        close.Rewritten(b => b.SetMeta(UiIcons.StatusLabelMeta, Texts.Line("exchange.screen.end", ("key", ExchangeScreenKeys.KeyName(ExchangeKey.Back)))));
        row.AddChild(close);
        return row;
    }

    /// <summary>The shared strip between the armies acts on the stack picked on either side.</summary>
    private HBoxContainer ArmyRow()
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", UiSpacing.Gap);
        _strip = new ArmyActionStrip(_bars, separateTransfer: true, columns: 3) { SizeFlagsVertical = SizeFlags.ShrinkCenter };
        WatchMove(_strip.SendKind, Transfer.SendKind);
        row.AddChild(_left.ArmyFrame);
        row.AddChild(_strip);
        row.AddChild(_right.ArmyFrame);
        return row;
    }
}
