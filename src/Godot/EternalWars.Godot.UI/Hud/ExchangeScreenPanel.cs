using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Artifacts;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Decisions;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Info;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Towns;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.Shared.Events;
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
/// <item>the spine between them, a column of buttons in bands, each giving from one hero to the other in one command or swapping: everything,
/// the whole army (one creature of the weakest stack stays, HXS-3), the war machines, every artifact (HXS-4), the armies swapped, the worn sets
/// swapped. A button the rules would refuse now is greyed (<see cref="ArmyArrangementPreview"/>, <see cref="ExchangeTransferPreview"/>), and its
/// name, key and reason show on the status bar;</item>
/// <item>between the two armies the army's action strip, which acts on the stack picked on either side;</item>
/// <item>in the title row the screen's status line and Revert (HXS-5), which puts both heroes back as they were when the exchange opened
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
    /// <summary>Each spine key, what it does and its way (right: from the left-hand hero to the right-hand one).</summary>
    private static readonly (ExchangeKey Key, SpineMove Move, bool Right)[] Keys =
    [
        (ExchangeKey.SwapArmies, SpineMove.SwapArmies, true),
        (ExchangeKey.SwapWorn, SpineMove.SwapWorn, true),
        (ExchangeKey.GiveArmyRight, SpineMove.GiveArmy, true),
        (ExchangeKey.GiveArmyLeft, SpineMove.GiveArmy, false),
        (ExchangeKey.GiveArtifactsRight, SpineMove.GiveArtifacts, true),
        (ExchangeKey.GiveArtifactsLeft, SpineMove.GiveArtifacts, false),
        (ExchangeKey.GiveAllRight, SpineMove.GiveAll, true),
        (ExchangeKey.GiveAllLeft, SpineMove.GiveAll, false),
    ];

    /// <summary>The width of an action strip button ("Send all →" with its icon), three to a row between the armies.</summary>
    private const float StripButtonWidth = 108;

    private readonly VBoxContainer _page = new();
    private readonly Label _title = new() { ThemeTypeVariation = UiTheme.TitleLabel };
    private readonly Label _status = new()
    {
        AutowrapMode = TextServer.AutowrapMode.WordSmart, SizeFlagsHorizontal = SizeFlags.ExpandFill, ThemeTypeVariation = UiTheme.QuietLabel,
    };

    private readonly List<(Button Button, Label Caption, SpineMove Move, bool Right)> _spine = [];
    private readonly Button _revert = new Button { Text = "Revert" }.WithIcon(UiIcon.Undo, keepText: true);
    private GameSession _session = null!;
    private ArmyBarGroup _bars = null!;
    private ExchangeHeroPanel _left = null!;
    private ArmyActionStrip _strip = null!;
    private ExchangeHeroPanel _right = null!;
    private HeroExchangeDecision? _exchange;
    private object? _shownDecision; // the question the screen was last refreshed with

    /// <summary>What a spine button does, from the left-hand hero to the right-hand one or back (swaps have one button).</summary>
    private enum SpineMove
    {
        GiveAll,
        GiveArmy,
        SwapArmies,
        GiveMachines,
        GiveArtifacts,
        SwapWorn,
    }

    /// <summary>Whether a window covers the screen (the game menu, F10): its keys and focus are left alone.</summary>
    public Func<bool>? IsCovered { get; set; }

    /// <summary>Repeats a refusal or note on the status bar (ADR-204), where the screen's own line may be out of the eye's way; the HUD sets it.</summary>
    public Action<string>? Announce { get; set; }

    GameSession IExchangeScreenHost.Session => _session;

    HeroExchangeDecision? IExchangeScreenHost.Exchange =>
        Visible && _exchange is { } shown && _session.State.PendingDecision is HeroExchangeDecision now && now.Equals(shown) ? now : null;

    public void Bind(GameSession session)
    {
        _session = session;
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
            NoDismissal = "No stack is dismissed during an exchange: end it first.",
            Status = ShowStatus,
        };
        _bars.PickChanged += () =>
        {
            if (_bars.Picked is not null)
            {
                _left.Gear.Unpick(); // a stack picked drops the artifact picked
                _right.Gear.Unpick();
            }
        };
        _left = new ExchangeHeroPanel(this, left: true, _bars);
        _right = new ExchangeHeroPanel(this, left: false, _bars);
        _left.Pair(_right);
        _right.Pair(_left);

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
        columns.AddChild(Spine());
        columns.AddChild(_right.Top);
        _page.AddChild(columns);
        _page.AddChild(ArmyRow());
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
        // The armies and the spine's greyed buttons follow every move.
        new RefreshScheduler(this, RefreshMoves)
            .On<ArmyChanged>(session.Events)
            .On<GarrisonChanged>(session.Events) // a garrison hero's army in a town's exchange (HXS-6)
            .On<WarMachineGiven>(session.Events)
            .On<HeroArtifactsChanged>(session.Events);
        // A revert announces the armies and the artifacts, not the machines: both panels are shown anew (their machines and cards too).
        new RefreshScheduler(this, Refresh).On<ExchangeReverted>(session.Events);
        this.SubscribeWhileInTree<RelicReady>(session.Events, e =>
            ShowStatus($"All pieces of {_session.State.Artifacts.Get(e.Relic).Name} are worn: press Join to assemble it."));
        Refresh();
    }

    /// <summary>
    /// The spine's keys and the focus keys, ahead of the GUI: an arrow with a modifier would move the focus and Space would press the focused
    /// button. A focus outside the screen comes to its first control.
    /// </summary>
    public override void _Input(InputEvent @event)
    {
        if (!KeysOn())
        {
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
            var dragged = ArtifactDrag.Dragged(GetViewport());
            _left.Gear.DragChanged(dragged);
            _right.Gear.DragChanged(dragged);
        }
        else if (what == NotificationDragEnd)
        {
            _left.Gear.DragChanged(null);
            _right.Gear.DragChanged(null);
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
                ShowStatus($"Refused: {result.Error}");
                return false;
            }
        }

        return true;
    }

    public void ShowStatus(string text)
    {
        _status.Text = text;
        if (Visible)
        {
            Announce?.Invoke(text); // a cleared line clears the bar too, so no picking hint or refusal outlives its moment; a hidden screen keeps off it
        }
    }

    /// <summary>The screen's keys act: it shows, uncovered, with no question open and no text field (the LAN chat line) holding the focus.</summary>
    private bool KeysOn() =>
        Visible && !ConfirmDialog.AnyOpen && IsCovered?.Invoke() != true && GetViewport().GuiGetFocusOwner() is not (LineEdit or TextEdit);

    /// <summary>
    /// The focus order: the controls that take the focus in tree order, the title row (Revert, close), then the left-hand panels, the spine and
    /// the right-hand panels, whose mirrored parts are added right to left so the order runs as the eye does, then the left army, the action strip
    /// and the right army.
    /// </summary>
    private List<Control> ChainFocus()
    {
        var chain = FocusOrder.Focusable(_page).Where(c => c is not BaseButton { Disabled: true }).ToList();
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

        _left.Gear.Unpick();
        _right.Gear.Unpick();
        _bars.Picked = null;
        if (RunAll([new RevertExchangeCommand(_session.State.CurrentPlayer.Id)]))
        {
            ShowStatus("Both heroes are back as they were.");
        }
    }

    /// <summary>Why Revert would be refused now (the service's rule: something has changed since the exchange opened), or null.</summary>
    private string? RevertRefusal() =>
        ((IExchangeScreenHost)this).Exchange is not { } exchange ? "No hero exchange is open."
        : exchange.Opened.Count == 0 || !exchange.HasChanged(_session.State) ? "Nothing has changed since the exchange opened."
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
        if (_session.State.PendingDecision is not HeroExchangeDecision exchange)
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
            ? $"Exchange in {place.Name}: {mover.Name} and {other.Name}"
            : $"Exchange: {mover.Name} and {other.Name}";
        _left.Show(mover);
        _right.Show(other);
        RefreshSpine();
        ChainFocus();
    }

    /// <summary>After a move: the two army rows (a town's exchange moves the garrison) and the spine.</summary>
    private void RefreshMoves()
    {
        if (_left.Shown is { } mover && _right.Shown is { } other)
        {
            _left.ShowArmy(mover);
            _right.ShowArmy(other);
            RefreshSpine();
        }
    }

    // The spine --------------------------------------------------------------------------------------------------

    /// <summary>The bands: everything, the army, the war machines, the artifacts; → gives right, ← left, ⇄ swaps.</summary>
    private VBoxContainer Spine()
    {
        var spine = new VBoxContainer { CustomMinimumSize = UiSizes.Width(76), Alignment = BoxContainer.AlignmentMode.Center };
        spine.AddThemeConstantOverride("separation", UiSpacing.Cell);
        Band(spine, Texts.Key("exchange.all"), (SpineMove.GiveAll, true), (SpineMove.GiveAll, false));
        Band(spine, Texts.Key("exchange.army"), (SpineMove.GiveArmy, true), (SpineMove.SwapArmies, true), (SpineMove.GiveArmy, false));
        Band(spine, Texts.Key("exchange.machines"), (SpineMove.GiveMachines, true), (SpineMove.GiveMachines, false));
        Band(spine, Texts.Key("exchange.artifacts"), (SpineMove.GiveArtifacts, true), (SpineMove.SwapWorn, true), (SpineMove.GiveArtifacts, false));
        return spine;
    }

    private void Band(VBoxContainer spine, string name, params (SpineMove Move, bool Right)[] moves)
    {
        if (spine.GetChildCount() > 0)
        {
            spine.AddChild(UiSpacing.Space(UiSpacing.Section));
        }

        spine.AddChild(new Label { Text = name, ThemeTypeVariation = UiTheme.QuietLabel, HorizontalAlignment = HorizontalAlignment.Center });
        foreach (var (move, right) in moves.OrderBy(m => m.Right))
        {
            var button = new Button
            {
                CustomMinimumSize = UiSizes.Size(0, 38),
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
            };
            var caption = new Label
            {
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
                MouseFilter = MouseFilterEnum.Ignore, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
            };
            caption.AddThemeFontSizeOverride("font_size", UiFonts.CompactBodySize);
            button.AddChild(caption);
            caption.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            var label = Label(move, right);
            button.SetMeta(UiIcons.StatusLabelMeta, KeyOf(move, right) is { } key ? $"{label} ({ExchangeScreenKeys.KeyName(key)})" : label);
            button.SetMeta(AutoInput.LabelMeta, label);
            button.Pressed += () => Act(move, right);
            void Preview()
            {
                if (Plan(move, right) is { } preview)
                {
                    ShowStatus(preview.Refusal ?? $"{preview.What} {preview.Note}".TrimEnd());
                }
            }

            button.MouseEntered += Preview;
            button.FocusEntered += Preview;
            _spine.Add((button, caption, move, right));
            spine.AddChild(button);
        }
    }

    private static ExchangeKey? KeyOf(SpineMove move, bool right)
    {
        foreach (var (key, keyMove, keyRight) in Keys)
        {
            if (keyMove == move && keyRight == right)
            {
                return key;
            }
        }

        return null;
    }

    private static string Label(SpineMove move, bool right) => move switch
    {
        SpineMove.SwapArmies => "Swap the armies",
        SpineMove.SwapWorn => "Swap the worn artifacts",
        SpineMove.GiveAll => $"Give everything {(right ? "right" : "left")}",
        SpineMove.GiveArmy => $"Give the whole army {(right ? "right" : "left")}",
        SpineMove.GiveMachines => $"Give the war machines {(right ? "right" : "left")}",
        _ => $"Give every artifact {(right ? "right" : "left")}",
    };

    /// <summary>Each spine button greyed with the rules' refusal, else saying what it does.</summary>
    private void RefreshSpine()
    {
        foreach (var (button, caption, move, right) in _spine)
        {
            var plan = Plan(move, right);
            button.Disabled = plan is not { Refusal: null };
            var target = right ? _right.Shown : _left.Shown;
            caption.Modulate = button.Disabled ? UiTheme.DimmedDisabled : Colors.White;
            caption.Text = move is SpineMove.SwapArmies or SpineMove.SwapWorn
                ? Texts.Key("exchange.swap")
                : Texts.Line("exchange.to", ("hero", target?.Name));
            button.TooltipText = plan?.Refusal ?? plan?.What ?? "";
        }

        var revert = RevertRefusal();
        _revert.Disabled = revert is not null;
        _revert.TooltipText = revert ?? "Put both heroes back as they were when the exchange opened: armies, war machines and artifacts.";
    }

    /// <summary>A spine button or key: what it does, or its refusal on the status line.</summary>
    private void Act(SpineMove move, bool right)
    {
        if (Plan(move, right) is not { } plan)
        {
            return;
        }

        if (plan.Refusal is { } refusal)
        {
            ShowStatus(refusal);
            return;
        }

        _left.Gear.Unpick();
        _right.Gear.Unpick();
        _bars.Picked = null;
        if (RunAll(plan.Commands) && plan.Note is { } note)
        {
            ShowStatus(note);
        }
    }

    /// <summary>
    /// What a spine move would send now, from the left-hand hero to the right-hand one (<paramref name="right"/>) or back: the commands, what they
    /// do, or why the rules would refuse them, and the note of the stacks that stay for want of room. Null while no exchange shows.
    /// </summary>
    private SpinePlan? Plan(SpineMove move, bool right)
    {
        if (_left.Shown is not { } leftHero || _right.Shown is not { } rightHero || ArmyOf(leftHero) is not { } leftArmy
            || ArmyOf(rightHero) is not { } rightArmy)
        {
            return null;
        }

        var state = _session.State;
        var player = state.CurrentPlayer.Id;
        var (from, to, fromArmy, toArmy) = right ? (leftHero, rightHero, leftArmy, rightArmy) : (rightHero, leftHero, rightArmy, leftArmy);
        switch (move)
        {
            case SpineMove.GiveArmy:
                var given = ArmyArrangementPreview.Of(state, player, fromArmy, 0, ArmyArrangement.GiveAll, toArmy);
                return new SpinePlan([new ArrangeArmyCommand(player, fromArmy, 0, ArmyArrangement.GiveAll, toArmy)],
                    $"{from.Name} gives {to.Name} the whole army"
                    + (fromArmy is { Town: not null, Which: TownArmy.Garrison } ? "." : "; one creature of the weakest stack stays (HXS-3)."),
                    given.Refusal, given.StayedNote);
            case SpineMove.SwapArmies:
                var swapped = ArmyArrangementPreview.Of(state, player, leftArmy, 0, ArmyArrangement.Swap, rightArmy);
                return new SpinePlan([new ArrangeArmyCommand(player, leftArmy, 0, ArmyArrangement.Swap, rightArmy)],
                    $"{leftHero.Name} and {rightHero.Name} trade armies, slot for slot.", swapped.Refusal, null);
            case SpineMove.GiveMachines:
                return new SpinePlan([new GiveWarMachinesCommand(player, from.Id, to.Id)], $"{from.Name} gives {to.Name} every war machine it lacks.",
                    ExchangeTransferPreview.Machines(state, player, from.Id, to.Id), null);
            case SpineMove.GiveArtifacts:
                return new SpinePlan([new TransferArtifactsCommand(player, from.Id, to.Id, ArtifactTransfer.All)],
                    $"{from.Name} gives {to.Name} every artifact: worn where the slot is free, the rest carried.",
                    ExchangeTransferPreview.Artifacts(state, player, from.Id, to.Id, ArtifactTransfer.All), null);
            case SpineMove.SwapWorn:
                return new SpinePlan([new TransferArtifactsCommand(player, leftHero.Id, rightHero.Id, ArtifactTransfer.SwapWorn)],
                    $"{leftHero.Name} and {rightHero.Name} trade what they wear; the backpacks stay.",
                    ExchangeTransferPreview.Artifacts(state, player, leftHero.Id, rightHero.Id, ArtifactTransfer.SwapWorn), null);
            default:
                // Everything: each part the rules would take, in one go; refused only when no part would be. The note says what stayed: the
                // stacks without room, and each part left out with its reason.
                var parts = new[] { Plan(SpineMove.GiveArmy, right), Plan(SpineMove.GiveMachines, right), Plan(SpineMove.GiveArtifacts, right) }
                    .OfType<SpinePlan>().ToList();
                var taken = parts.Where(p => p.Refusal is null).ToList();
                var stayed = taken.Select(p => p.Note).Concat(parts.Select(p => p.Refusal)).OfType<string>().ToList();
                return new SpinePlan([.. taken.SelectMany(p => p.Commands)],
                    $"{from.Name} gives {to.Name} the army, the war machines and every artifact, as far as each can go.",
                    taken.Count == 0 ? string.Join('\n', parts.Select(p => p.Refusal)) : null,
                    stayed.Count == 0 ? null : string.Join(' ', stayed));
        }
    }

    // Layout -----------------------------------------------------------------------------------------------------

    /// <summary>
    /// The title with the two heroes' names, the status line, Revert, then the close button, which ends the exchange: one line, so the page keeps
    /// its height for the panels.
    /// </summary>
    private HBoxContainer TitleRow()
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", UiSpacing.Section);
        row.AddChild(_title);
        _status.VerticalAlignment = VerticalAlignment.Center;
        _status.HorizontalAlignment = HorizontalAlignment.Right;
        row.AddChild(_status);
        _revert.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        _revert.SetMeta(UiIcons.StatusLabelMeta, ExchangeScreenKeys.Hint(ExchangeKey.Revert));
        _revert.Pressed += Revert;
        row.AddChild(_revert);
        var close = new Button { Text = Texts.Key("exchange.done") };
        close.Pressed += Close;
        close.SetMeta(UiIcons.StatusLabelMeta, $"End the exchange ({ExchangeScreenKeys.KeyName(ExchangeKey.Back)})");
        row.AddChild(close);
        return row;
    }

    /// <summary>The two armies with the action strip between them in three columns; it acts on the stack picked on either side.</summary>
    private HBoxContainer ArmyRow()
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", UiSpacing.Gap);
        _strip = new ArmyActionStrip(_bars) { SizeFlagsVertical = SizeFlags.ShrinkCenter, Alignment = FlowContainer.AlignmentMode.Center };
        _strip.InColumns(3, StripButtonWidth);
        row.AddChild(_left.ArmyFrame);
        row.AddChild(_strip);
        row.AddChild(_right.ArmyFrame);
        return row;
    }

    /// <summary>A spine move's commands, what it does, why it would be refused (null: it would not), and the note of the stacks that stay.</summary>
    private sealed record SpinePlan(IReadOnlyList<GameCommand> Commands, string What, string? Refusal, string? Note);
}
