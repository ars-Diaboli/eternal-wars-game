using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Decisions;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.UI.Hud.ExchangeScreen;
using EternalWars.Godot.UI.Widgets;
using Godot;

namespace EternalWars.Godot.UI.Hud;

public partial class ExchangeScreenPanel
{
    private readonly CheckBox _details = new() { Text = Texts.Key("exchange.cards") };
    private readonly Label _leftName = DirectionLabel(HorizontalAlignment.Left);
    private readonly Label _rightName = DirectionLabel(HorizontalAlignment.Right);
    private readonly Label _transferHeading = new() { HorizontalAlignment = HorizontalAlignment.Center };
    private readonly Button _reverse = new() { Text = Texts.Key("exchange.reverse") };
    private readonly List<(Button Button, Texture2D Right, Texture2D Left)> _directional = [];
    private readonly Label _allScope = new()
    {
        Text = Texts.Key("exchange.scope-all"), HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center, MouseFilter = MouseFilterEnum.Ignore,
    };
    private readonly Label _selected = new()
    {
        HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
        AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = UiSizes.Height(46),
        MaxLinesVisible = 2, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis, MouseFilter = MouseFilterEnum.Stop,
    };
    private readonly Button _splitAcross = new() { Text = Texts.Key("exchange.split") };
    private readonly Dictionary<Transfer, Button> _buttons = [];
    private bool _rightward = true;

    private ArtifactInHand? _draggedItem;
    private ArmySlot? _draggedStack;
    private ArtifactInHand? Item => _draggedStack is null ? _draggedItem ?? _left.Gear.Selection ?? _right.Gear.Selection : null;
    private ArmySlot? SelectedSlot => _draggedItem is null ? _draggedStack ?? _bars.Picked : null;

    private static Label DirectionLabel(HorizontalAlignment alignment) => new()
    {
        HorizontalAlignment = alignment, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
        MouseFilter = MouseFilterEnum.Stop, Modulate = UiTheme.TextHeroName,
    };

    private void FitPanels()
    {
        // Below this width the four transfer buttons, both inventories and both portrait cards no longer fit together.
        var compact = Size.X < 1600;
        _details.Visible = compact;
        _left.ShowDetails(compact, _details.ButtonPressed);
        _right.ShowDetails(compact, _details.ButtonPressed);
    }

    /// <summary>Names stay on their heroes' sides. The transfer arrow and the actions with a direction turn together (ADR-697).</summary>
    private Control TransferPanel()
    {
        var box = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        box.AddThemeConstantOverride("separation", UiSpacing.Gap);
        _leftName.AddThemeFontSizeOverride("font_size", UiFonts.EmphasisSize);
        _rightName.AddThemeFontSizeOverride("font_size", UiFonts.EmphasisSize);
        _reverse.Pressed += () =>
        {
            _rightward = !_rightward;
            ClearSelection();
            ShowStatus("");
        };
        var direction = new VBoxContainer();
        direction.AddThemeConstantOverride("separation", UiSpacing.Cell);
        direction.AddChild(_leftName);
        direction.AddChild(IconButton(_reverse, UiIcon.ReverseDirection));
        _reverse.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        direction.AddChild(_rightName);
        box.AddChild(direction);

        _splitAcross.Pressed += SplitAcross;
        _selected.MouseEntered += () => _selected.TooltipText = _selected.GetLineCount() > _selected.MaxLinesVisible ? _selected.Text : ""; // only cut off (ADR-757)
        AddGroup(_selected, Actions(
            MoveButton(Transfer.Selected, Texts.Key("exchange.selected"), UiIcon.TransferSelected),
            IconButton(_splitAcross, UiIcon.SplitSend)));
        AddGroup(_transferHeading, Actions(
            MoveButton(Transfer.GiveArmy, Texts.Key("exchange.army"), UiIcon.TransferArmy),
            MoveButton(Transfer.GiveArtifacts, Texts.Key("exchange.artifacts"), UiIcon.TransferArtifacts),
            MoveButton(Transfer.GiveMachines, Texts.Key("exchange.machines"), UiIcon.TransferMachines),
            MoveButton(Transfer.GiveAll, Texts.Key("exchange.all"))));
        AddGroup(new Label { HorizontalAlignment = HorizontalAlignment.Center }.Rewritten(h => h.Text = Texts.Line("exchange.swap") + " ⇄"), Actions(
            MoveButton(Transfer.SwapArmies, Texts.Key("exchange.swap-army"), UiIcon.SwapArmies),
            MoveButton(Transfer.SwapWorn, Texts.Key("exchange.swap-gear"), UiIcon.SwapGear)));
        return HeroScreenPanel.Frame(box, horizontal: UiSpacing.PanelEnd);

        static GridContainer Actions(params Button[] buttons)
        {
            var grid = new GridContainer { Columns = 2, SizeFlagsHorizontal = SizeFlags.ShrinkCenter };
            grid.AddThemeConstantOverride("h_separation", UiSpacing.Cell);
            grid.AddThemeConstantOverride("v_separation", UiSpacing.Cell);
            foreach (var button in buttons)
            {
                grid.AddChild(button);
            }

            return grid;
        }

        void AddGroup(Label heading, GridContainer actions)
        {
            var group = new VBoxContainer();
            group.AddThemeConstantOverride("separation", UiSpacing.Gap);
            group.AddChild(heading);
            group.AddChild(actions);
            box.AddChild(group);
        }

        Button MoveButton(Transfer move, string text, UiIcon? icon = null)
        {
            var button = new Button { Text = text };
            button.Pressed += () => Act(move, _rightward);
            WatchMove(button, move);
            _buttons.Add(move, button);
            if (icon is { } symbol)
            {
                return IconButton(button, symbol);
            }

            // The heading supplies “Transfer”. Keep the full action name for the status bar, accessibility and input.
            button.WithoutText();
            button.CustomMinimumSize = UiSizes.Square(UiIcons.WindowSize + 2 * UiIcons.IconPadding);
            UiFrames.Bevel(button, BevelKind.Button, padding: UiIcons.IconPadding);
            button.AddChild(_allScope);
            _allScope.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            return button;
        }
    }

    private Button IconButton(Button button, UiIcon icon)
    {
        button.WithIcon(icon);
        UiFrames.Bevel(button, BevelKind.Button, padding: UiIcons.IconPadding);
        if (icon is (UiIcon.ReverseDirection or UiIcon.TransferSelected or UiIcon.SplitSend) && button.Icon is { } right
            && CommandIcons.Facing(icon, UiIcons.WindowSize, "←") is { } left)
        {
            _directional.Add((button, right, left));
        }

        return button;
    }

    private void WatchMove(Button button, Transfer move)
    {
        button.MouseEntered += () => Preview(move);
        button.FocusEntered += () => Preview(move);
        button.MouseExited += () => Preview(Transfer.Selected);
        button.FocusExited += () => Preview(Transfer.Selected);
    }

    private void SelectionChanged()
    {
        if (Item is { } item)
        {
            _rightward = item.Hero == _left.Shown?.Id;
            _bars.Picked = null;
        }
        else
        {
            RefreshTransfers();
        }
    }

    private void ClearSelection()
    {
        _left.Gear.Unpick();
        _right.Gear.Unpick();
        _bars.Picked = null;
    }

    private void SplitAcross()
    {
        if (_bars.Picked is { } at && _bars.ArmyAt(at.Army)?[at.Slot] is { } stack && Across(at.Army) is { } other)
        {
            _bars.OpenSend(this, at, stack.Count, _session.State.Creatures.Get(stack.Creature).Name, other.Name);
        }
    }

    private ExchangePlan? Plan(ExchangePreview preview, Transfer move) => move switch
    {
        Transfer.GiveArmy => preview.Troops(ArmyArrangement.GiveAll),
        Transfer.SwapArmies => preview.Troops(ArmyArrangement.Swap),
        Transfer.GiveMachines => preview.Machines(),
        Transfer.GiveArtifacts => preview.Artifacts(),
        Transfer.SwapWorn => preview.Artifacts(swapWorn: true),
        Transfer.GiveAll => preview.All(),
        Transfer.SendKind => SelectedSlot is { } stack ? preview.Troops(ArmyArrangement.SendKind, stack.Slot) : null,
        _ when Item is { } item => preview.Item(item.Id, item.Worn),
        _ when SelectedSlot is { } at => preview.Troops(ArmyArrangement.SendStack, at.Slot),
        _ => null,
    };

    private void Act(Transfer move, bool right)
    {
        if (((IExchangeScreenHost)this).Exchange is not { } exchange ||
            Plan(new ExchangePreview(_session.State, exchange, right), move) is not { } plan)
        {
            return;
        }

        if (plan.Refusal is { } refusal)
        {
            ShowStatus(refusal);
            return;
        }

        if (move is not (Transfer.SwapArmies or Transfer.SwapWorn))
        {
            _rightward = right;
        }

        ClearSelection();
        if (RunAll(plan.Commands) && plan.Note is { } note)
        {
            ShowStatus(note);
        }
    }

    private void RefreshTransfers()
    {
        if (((IExchangeScreenHost)this).Exchange is not { } exchange)
        {
            return;
        }

        var state = _session.State;
        var preview = new ExchangePreview(state, exchange, _rightward);
        var sender = state.GetHero(preview.From.Hero).Name;
        var receiver = state.GetHero(preview.To.Hero).Name;
        _leftName.Text = _rightward ? sender : receiver;
        _rightName.Text = _rightward ? receiver : sender;
        _transferHeading.Text = Texts.Line("exchange.transfer") + (_rightward ? " →" : " ←");
        foreach (var (directional, right, left) in _directional)
        {
            directional.Icon = _rightward ? right : left;
        }

        var stack = SelectedSlot is { } picked ? preview.From.Army[picked.Slot] : null;
        _selected.Text = Item is { } item ? Texts.Shown(state.Artifacts.Get(item.Id).Name)
            : stack is not null ? $"{stack.Count} {Texts.Shown(state.Creatures.Get(stack.Creature).Name)}" : Texts.Key("exchange.pick");
        _selected.Modulate = Item is null && stack is null ? UiTheme.TextQuiet : UiTheme.Accent;
        foreach (var (move, button) in _buttons)
        {
            var plan = Plan(preview, move);
            var reason = plan is null ? Texts.Line("exchange.pick") : plan.Refusal;
            button.Disabled = reason is not null;
            var key = Keys.FirstOrDefault(k => k.Move == move && (k.Right == _rightward || move is Transfer.SwapArmies or Transfer.SwapWorn));
            var shortcut = key == default ? "" : $" ({ExchangeScreenKeys.KeyName(key.Key)})";
            // Only the rule the button's name leaves open (ADR-757), then what the plan could not move.
            var rule = move switch
            {
                Transfer.SwapWorn => Texts.Line("exchange.hint-swap-gear"),
                Transfer.GiveArmy when preview.From.Garrison is null => Texts.Line("exchange.hint-army", ("hero", sender)),
                Transfer.GiveMachines => Texts.Line("exchange.hint-machines", ("hero", receiver)),
                _ => null,
            };
            button.TooltipText = reason ?? string.Join('\n', new[] { rule, plan?.Note }.OfType<string>());
            button.SetMeta(UiIcons.StatusLabelMeta, Texts.Shown(button.AccessibilityName) + shortcut);
        }

        _allScope.Modulate = _buttons[Transfer.GiveAll].Disabled ? UiTheme.Dimmed : Colors.White;
        var selected = _buttons[Transfer.Selected];
        _splitAcross.Disabled = selected.Disabled || stack is not { Count: > 1 };
        _splitAcross.TooltipText = _splitAcross.Disabled ? Texts.Key("exchange.split-disabled") : Texts.Key("exchange.hint-split");
        var undo = RevertRefusal();
        _revert.Disabled = undo is not null;
        _revert.TooltipText = undo ?? "";
        Preview(Transfer.Selected);
    }

    /// <summary>A specific drop can displace an artifact or swap two stacks. Leaving the target restores the quick transfer preview.</summary>
    private void WatchTargets(ExchangeHeroPanel side)
    {
        foreach (var (place, tile) in side.Gear.Doll.Places)
        {
            Watch(tile, () =>
            {
                if (Item is { } item && item.Hero != side.Shown?.Id && side.Gear.DollTakes(item, place))
                {
                    Preview(Transfer.Selected, ontoDoll: true);
                }
            });
        }

        Watch(side.Gear.Backpack, () =>
        {
            if (Item is { } item && item.Hero != side.Shown?.Id)
            {
                Preview(Transfer.Selected, ontoDoll: false);
            }
        });
        for (var i = 0; i < side.Army.Slots.Count; i++)
        {
            var target = i;
            Watch(side.Army.Slots[i], () =>
            {
                if (SelectedSlot is { } at && !Equals(at.Army, side.Key))
                {
                    Preview(Transfer.Selected, target: target);
                }
            });
        }

        void Watch(Control control, Action enter)
        {
            control.MouseEntered += enter;
            control.FocusEntered += enter;
            control.MouseExited += Restore;
            control.FocusExited += Restore;
        }

        void Restore()
        {
            if ((Item is not null || SelectedSlot is not null) && !ConfirmDialog.AnyOpen)
            {
                Preview(Transfer.Selected);
            }
        }
    }

    private string PreviewSplit(ArmySlot at, ArmySlot? target, int count)
    {
        if (((IExchangeScreenHost)this).Exchange is not { } exchange)
        {
            return "";
        }

        var state = _session.State;
        var right = Equals(at.Army, _left.Key);
        var preview = new ExchangePreview(state, exchange, right);
        var plan = target is null ? preview.Troops(ArmyArrangement.SendStack, at.Slot, count) : preview.Drop(at.Slot, target.Slot, count);
        if (plan.Refusal is { } refusal)
        {
            (right ? _left : _right).ShowOutcome(refusal, preview: false);
            (right ? _right : _left).ShowOutcome(Texts.Line("exchange.no-change"), preview: false);
            return refusal;
        }

        var creature = preview.From.Army[at.Slot]!.Creature;
        var sender = plan.From.TroopCount(creature);
        var receiver = plan.To.TroopCount(creature);
        var name = Texts.Shown(state.Creatures.Get(creature).Name);
        (right ? _left : _right).ShowOutcome($"{name}   {preview.From.TroopCount(creature)} → {sender}", preview: true);
        (right ? _right : _left).ShowOutcome($"{name}   {preview.To.TroopCount(creature)} → {receiver}", preview: true);
        return $"{Texts.Shown(state.GetHero(plan.From.Hero).Name)} {sender}   ·   {Texts.Shown(state.GetHero(plan.To.Hero).Name)} {receiver}";
    }

    private void Preview(Transfer move, int? target = null, bool? ontoDoll = null)
    {
        if (((IExchangeScreenHost)this).Exchange is not { } exchange)
        {
            return;
        }

        var preview = new ExchangePreview(_session.State, exchange, _rightward);
        var plan = target is { } slot && SelectedSlot is { } at ? DropPreview(preview, at, slot)
            : ontoDoll is not null && Item is { } item ? preview.Item(item.Id, item.Worn, ontoDoll)
            : Plan(preview, move);
        var source = _rightward ? _left : _right;
        var receiver = _rightward ? _right : _left;
        if (plan is null || plan.Refusal is not null)
        {
            source.ShowOutcome(plan?.Refusal ?? Summary(preview.From), preview: false);
            receiver.ShowOutcome(plan is null ? Summary(preview.To) : Texts.Line("exchange.no-change"), preview: false);
            return;
        }

        source.ShowOutcome(Outcome(preview.From, plan.From, move), preview: true);
        receiver.ShowOutcome(Outcome(preview.To, plan.To, move), preview: true);
    }

    private ExchangePlan DropPreview(ExchangePreview preview, ArmySlot at, int target)
    {
        if (_draggedStack is not null && Input.IsKeyPressed(Key.Alt))
        {
            return preview.Troops(ArmyArrangement.SendKind, at.Slot);
        }

        var count = preview.From.Army[at.Slot]?.Count ?? 0;
        return preview.Drop(at.Slot, target, Input.IsKeyPressed(Key.Ctrl) ? 1 : Input.IsKeyPressed(Key.Shift) && count > 1 ? count / 2 : null);
    }

    private static string Summary(ExchangeSide side) =>
        Texts.Line("exchange.summary", ("troops", side.TroopCount()), ("worn", side.Worn.Count), ("pack", side.Backpack.Count), ("machines", side.Machines.Count));

    private string Outcome(ExchangeSide before, ExchangeSide after, Transfer move)
    {
        if (move is Transfer.Selected or Transfer.SendKind && SelectedSlot is { } at && _bars.ArmyAt(at.Army)?[at.Slot] is { } stack)
        {
            foreach (var (old, next) in before.Army.Zip(after.Army))
            {
                if (old is not null && next is not null && old.Creature != next.Creature)
                {
                    string Name(CreatureStack s) => $"{s.Count} {Texts.Shown(_session.State.Creatures.Get(s.Creature).Name)}";
                    return $"{Name(old)} → {Name(next)}";
                }
            }

            return $"{Texts.Shown(_session.State.Creatures.Get(stack.Creature).Name)}   {before.TroopCount(stack.Creature)} → {after.TroopCount(stack.Creature)}";
        }

        if (move == Transfer.Selected && Item is { } item && after.Worn.Count == before.Worn.Count &&
            after.Backpack.Count > before.Backpack.Count && after.Backpack[^1] != item.Id)
        {
            return Texts.Line("exchange.displaced", ("item", _session.State.Artifacts.Get(item.Id).Name),
                ("previous", _session.State.Artifacts.Get(after.Backpack[^1]).Name));
        }

        if (move == Transfer.SwapWorn)
        {
            var items = after.Worn.Count == 0 ? Texts.Line("exchange.nothing")
                : string.Join(", ", after.Worn.Select(id => Texts.Shown(_session.State.Artifacts.Get(id).Name)));
            return Texts.Line("exchange.will-wear", ("items", items));
        }

        if (move == Transfer.SwapArmies)
        {
            var troops = after.Army.All(s => s is null) ? Texts.Line("exchange.no-troops")
                : string.Join(", ", after.Army.OfType<CreatureStack>().Select(s => $"{s.Count} {Texts.Shown(_session.State.Creatures.Get(s.Creature).Name)}"));
            return Texts.Line("exchange.will-lead", ("troops", troops));
        }

        var changes = new List<string>();
        Add(Texts.Line("exchange.troops"), before.TroopCount(), after.TroopCount());
        Add(Texts.Line("exchange.worn"), before.Worn.Count, after.Worn.Count);
        Add(Texts.Line("exchange.pack"), before.Backpack.Count, after.Backpack.Count);
        Add(Texts.Line("exchange.machine-count"), before.Machines.Count, after.Machines.Count);
        return string.Join("   ·   ", changes);

        void Add(string name, long old, long next)
        {
            if (old != next)
            {
                changes.Add($"{name} {old} → {next}");
            }
        }
    }
}
