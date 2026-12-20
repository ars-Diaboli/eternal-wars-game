using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Info;
using EternalWars.Core.Domain.Towns;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.UI.Hud;
using Godot;

namespace EternalWars.Godot.UI.Widgets;

/// <summary>A stack's place in an <see cref="ArmyBar"/>: the army (the screen's key: a hero id, a town army) and its slot.</summary>
public sealed record ArmySlot(object Army, int Slot);

/// <summary>The army across from a bar's (ADR-407): its key, the arrow pointing to it from the bar, and its name in the tooltips ("Mara").</summary>
public sealed record OtherArmy(object Army, string Arrow, string Name);

/// <summary>
/// A command a stack's gesture or button would send, with why it cannot be done now (the button greys with it) and a note for the status
/// line once it is done (the stacks that stayed, read from the plan before sending: a LAN client gets no outcome back).
/// </summary>
public sealed record ArmyOffer(GameCommand Command, string? Refusal = null, string? Note = null);

/// <summary>
/// What the army bars of one screen do (ADR-294), given by the screen: the commands for a move, an upgrade and the heroes' swap, the
/// information sheet of a stack, and how commands run. With <see cref="State"/> and <see cref="ArmyOf"/> the bars also make the quick
/// arrangements (ADR-407, <see cref="Arrange"/>) and dismiss stacks (<see cref="Dismiss"/>); with <see cref="Other"/> they send stacks across.
/// The bars of one group drag and pick between each other; a stack picked by a click is the group's, so a click on another bar's slot moves it
/// there (the keyboard's and the controller's way, beside dragging), and the group's <see cref="ArmyActionStrip"/> acts on it.
/// </summary>
public sealed class ArmyBarGroup
{
    /// <summary>The command that moves <c>count</c> creatures (null: the whole stack) from one slot to another, or null when it does nothing.</summary>
    public required Func<ArmySlot, ArmySlot, int?, GameCommand?> Move { get; init; }

    /// <summary>Runs commands in order, stopping at the first refused one (whose reason the screen shows); whether all were taken.</summary>
    public required Func<IReadOnlyList<GameCommand>, bool> Run { get; init; }

    /// <summary>The stack's information sheet (the "Detailed tooltips" setting given), opened by a double click and a right click.</summary>
    public required Func<ArmySlot, bool, InfoSheet?> Info { get; init; }

    /// <summary>The game the armies are in, for the arrangements and the dismissal; null when the screen has neither.</summary>
    public Func<GameState>? State { get; init; }

    /// <summary>The army a bar's key names for the commands (ADR-407), or null when there is none now (no visiting hero).</summary>
    public Func<object, ArmyRef?>? ArmyOf { get; init; }

    /// <summary>The army across from the one a key names, which a stack is sent to (the hover badge, Alt + drag); null for none.</summary>
    public Func<object, OtherArmy?>? Other { get; init; }

    /// <summary>Whether stacks can be dismissed here (not in an exchange, whose open question refuses it).</summary>
    public bool Dismisses { get; init; } = true;

    /// <summary>Why stacks are not dismissed here, written on the status line when Delete is pressed on a picked stack; null says nothing.</summary>
    public string? NoDismissal { get; init; }

    /// <summary>Writes a line on the screen's status line: a refusal the bars found before sending, or what an arrangement left behind.</summary>
    public Action<string>? Status { get; init; }

    /// <summary>Both armies after a split across rows. A null destination means the automatic receiving slot.</summary>
    public Func<ArmySlot, ArmySlot?, int, string>? SplitPreview { get; init; }
    public Action? SplitClosed { get; init; }

    /// <summary>A stack the town can upgrade: the command and the badge's tooltip with the price; null for none.</summary>
    public Func<ArmySlot, (GameCommand Command, string Tooltip)?>? Upgrade { get; init; }

    /// <summary>A hero's portrait dragged onto the other bar: the command that swaps or moves the heroes, or null when it cannot.</summary>
    public Func<object, object, GameCommand?>? MoveHero { get; init; }

    /// <summary>A click on a hero's portrait opens its screen (the town screen's); null: the portrait is only dragged.</summary>
    public Action<HeroId>? OpenHero { get; set; }

    /// <summary>The stack picked by a click, if any.</summary>
    public ArmySlot? Picked
    {
        get;
        set
        {
            field = value;
            PickChanged?.Invoke();
        }
    }

    /// <summary>The picked stack changed: the bars show it.</summary>
    public event Action? PickChanged;

    /// <summary>A bar of the group showed its army again: the action strip reads the picked stack anew.</summary>
    public event Action? Shown;

    /// <summary>Whether the bars make the quick arrangements.</summary>
    public bool Arranges => State is not null && ArmyOf is not null;

    internal void NotifyShown() => Shown?.Invoke();

    /// <summary>
    /// <paramref name="arrangement"/> of the stack at <paramref name="at"/> (<paramref name="count"/>: how many <see cref="ArmyArrangement.SendStack"/>
    /// sends), toward <see cref="Other"/> for the arrangements between two armies; its refusal and note come from
    /// <see cref="ArmyArrangementPreview"/>. Null when the screen has no arrangements, or no other army for one between two.
    /// </summary>
    public ArmyOffer? Arrange(ArmySlot at, ArmyArrangement arrangement, int? count = null)
    {
        if (State?.Invoke() is not { } state || ArmyOf?.Invoke(at.Army) is not { } army)
        {
            return null;
        }

        ArmyRef? other = null;
        if (arrangement is ArmyArrangement.SendStack or ArmyArrangement.SendKind or ArmyArrangement.GiveAll or ArmyArrangement.Swap)
        {
            if (Other?.Invoke(at.Army) is not { } across || ArmyOf(across.Army) is not { } theirs)
            {
                return null;
            }

            other = theirs;
        }

        var player = state.CurrentPlayer.Id;
        var plan = ArmyArrangementPreview.Of(state, player, army, at.Slot, arrangement, other, count);
        return new ArmyOffer(new ArrangeArmyCommand(player, army, at.Slot, arrangement, other, count), plan.Refusal, plan.StayedNote);
    }

    /// <summary>Dismissing the stack at <paramref name="at"/> for good (ADR-296), with <see cref="StackDismissal"/>'s refusal; null where stacks are not dismissed.</summary>
    public ArmyOffer? Dismiss(ArmySlot at)
    {
        if (!Dismisses || State?.Invoke() is not { } state || ArmyOf?.Invoke(at.Army) is not { } army)
        {
            return null;
        }

        var player = state.CurrentPlayer.Id;
        if (army.Town is { } townId)
        {
            if (state.FindObject(townId) is not Town town)
            {
                return null;
            }

            if (army.Which == TownArmy.Garrison)
            {
                return new ArmyOffer(new DismissStackCommand(player, at.Slot, Town: town.Id), StackDismissal.Check(state, player, town, at.Slot));
            }

            return TownRules.VisitingHero(state, town) is { } visitor
                ? new ArmyOffer(new DismissStackCommand(player, at.Slot, Hero: visitor.Id), StackDismissal.Check(state, player, visitor, at.Slot))
                : null;
        }

        return state.FindHero(army.Hero!.Value) is { } hero
            ? new ArmyOffer(new DismissStackCommand(player, at.Slot, Hero: hero.Id), StackDismissal.Check(state, player, hero, at.Slot))
            : null;
    }

    /// <summary>The army a bar's key names now, or null.</summary>
    public Army? ArmyAt(object key)
    {
        if (State?.Invoke() is not { } state || ArmyOf?.Invoke(key) is not { } army)
        {
            return null;
        }

        if (army.Hero is { } hero)
        {
            return state.FindHero(hero)?.Army;
        }

        return state.FindObject(army.Town!.Value) is Town town
            ? army.Which == TownArmy.Garrison ? town.Garrison : TownRules.VisitingHero(state, town)?.Army
            : null;
    }

    /// <summary>
    /// Sends an offer: its refusal goes to the status line instead (the pick stays), else the pick is dropped and the note follows once the
    /// command is taken.
    /// </summary>
    public void Send(ArmyOffer? offer)
    {
        if (offer is null)
        {
            return;
        }

        if (offer.Refusal is { } refusal)
        {
            Status?.Invoke($"Refused: {refusal}"); // the stack stays picked, to try something else with it
            return;
        }

        Picked = null;
        if (Run([offer.Command]) && offer.Note is { } note)
        {
            Status?.Invoke(note);
        }
    }

    /// <summary>
    /// The split dialog for the <paramref name="count"/> creatures at <paramref name="from"/> moving to <paramref name="to"/> (ADR-407): the slider,
    /// a typed number, and the quick buttons 1, Half, All but one and, where the bars arrange, Even (the spread, instead of the move).
    /// </summary>
    internal void OpenSplit(Node anchor, ArmySlot from, ArmySlot to, int count, string name)
    {
        var quick = new List<SliderQuick>
        {
            new("1", "Split off one creature", Value: 1),
            new("Half", $"Split off {count / 2}", Value: count / 2),
            new("All but one", "Leave one creature behind", Value: count - 1),
        };
        if (Arrange(from, ArmyArrangement.Spread) is { } spread)
        {
            quick.Add(new SliderQuick("Even", spread.Refusal ?? "Spread the stack evenly over the army's free slots (Alt + click)", Act: () => Send(spread))
            {
                Enabled = spread.Refusal is null,
            });
        }

        string Describe(int n) => !Equals(from.Army, to.Army) && SplitPreview is { } preview
            ? preview(from, to, n) : $"{count - n} · {n}";
        var dialog = SliderDialog.Open(anchor, new SliderRequest($"Split {count} {name}", 1, count - 1, count / 2, "Split", Describe: Describe)
        {
            Quick = quick,
        }, n =>
        {
            Picked = null;
            if (Move(from, to, n) is { } command)
            {
                Run([command]);
            }
        });
        if (SplitClosed is { } closed)
        {
            dialog.TreeExiting += closed;
        }
    }

    /// <summary>How many of the stack at <paramref name="at"/> go across (Shift + the hover badge), then <see cref="ArmyArrangement.SendStack"/>.</summary>
    internal void OpenSend(Node anchor, ArmySlot at, int count, string name, string to)
    {
        // A hero's last stack keeps one creature: the slider stops short of the whole stack when the core would refuse it; when even one
        // fewer is refused (the receiver full, a question waiting), the reason goes to the status line and no dialog opens.
        var most = count;
        if (Arrange(at, ArmyArrangement.SendStack, count)?.Refusal is { } whole)
        {
            if (count < 2 || Arrange(at, ArmyArrangement.SendStack, count - 1)?.Refusal is not null)
            {
                Status?.Invoke($"Refused: {whole}");
                return;
            }

            most = count - 1;
        }

        var half = Math.Max(1, count / 2);
        var dialog = SliderDialog.Open(anchor, new SliderRequest($"Send {name} to {to}", 1, most, most, "Send",
            Describe: n => SplitPreview?.Invoke(at, null, n) ?? $"{count - n} · {n}")
        {
            Quick =
            [
                new SliderQuick("1", "Send one creature", Value: 1),
                new SliderQuick("Half", $"Send {half}", Value: half),
                new SliderQuick("All but one", "Keep one creature", Value: Math.Max(1, count - 1)),
            ],
        }, n => Send(Arrange(at, ArmyArrangement.SendStack, n)));
        if (SplitClosed is { } closed)
        {
            dialog.TreeExiting += closed;
        }
    }
}

/// <summary>
/// An army in a row (ADR-294): a hero's portrait (an empty frame without a hero) and seven slots with the creature's portrait and the count.
/// Dragging a stack onto a slot moves it, merges it with the same creature or swaps it with another; Shift + drag asks how many to split off
/// (<see cref="SliderDialog"/>); Ctrl + drag moves one creature; a double click or a right click opens the creature's information. Where the
/// group arranges (ADR-407): Ctrl + click splits off one, Alt + click spreads the stack over the empty slots, Ctrl + Alt + click makes singles,
/// Shift + Alt + click gathers the creature's stacks. Where the group has another army: a hovered stack shows an arrow badge that sends it
/// across (Shift: how many), and Alt + drag onto the other row sends every stack of the creature. A stack the town can upgrade carries an arrow
/// badge with the price in its tooltip. A click picks a stack and a click on another slot moves it there (Shift: split, Ctrl: one), so the
/// keyboard and the controller do all of it too, with the <see cref="ArmyActionStrip"/>. Dragging the hero's portrait onto the other bar of
/// the group swaps or moves the heroes. Used by the town, hero and exchange screens; what each move does is the screen's (<see cref="ArmyBarGroup"/>).
/// </summary>
public partial class ArmyBar : HBoxContainer
{
    /// <summary>A slot's size: the creature's portrait with its count.</summary>
    public static readonly Vector2 SlotSize = new(72, 72);

    private const int PortraitSize = 60;

    /// <summary>The creatures' portraits in slots that grow (<see cref="FillWidth"/>): loaded large, so they stay sharp.</summary>
    private const int LargePortraitSize = 160;

    private readonly ArmyBarGroup _group;
    private readonly object _army;
    private readonly Button _hero = new() { ThemeTypeVariation = UiTheme.SlotButton, CustomMinimumSize = SlotSize, ClipContents = true };
    private readonly VSeparator _heroSeparator = new();
    private bool _fillWidth;
    private string? _heroName;
    private HeroId? _heroId;
    private readonly Button[] _slots = new Button[Army.SlotCount];
    private readonly Control?[] _sendBadges = new Control?[Army.SlotCount];
    private Army? _shown;
    private GameState? _state;

    /// <param name="group">The screen's bars, with what their moves do.</param>
    /// <param name="army">The army this bar shows, as the screen names it in an <see cref="ArmySlot"/>.</param>
    public ArmyBar(ArmyBarGroup group, object army)
    {
        _group = group;
        _army = army;
        this.WithCellGap();
        // The hero's frame: a portrait's, raised where the slots beside it are sunk in (ADR-310).
        foreach (var state in new[] { "normal", "hover", "pressed", "hover_pressed", "disabled" })
        {
            var lit = state is "hover" or "hover_pressed";
            _hero.AddThemeStyleboxOverride(state, UiFrames.Themed(BevelKind.Button, 2,
                flat: UiTheme.Box(UiTheme.ButtonFace.Lightened(0.04f), lit ? UiTheme.BorderBright : UiTheme.Border, 2, 2)));
        }

        AddChild(_hero);
        _hero.Pressed += () =>
        {
            if (_heroId is { } id && OpensHero && _group.OpenHero is { } open)
            {
                _group.Picked = null;
                open(id);
            }
        };
        _hero.SetDragForwarding(Callable.From<Vector2, Variant>(_ => HeroDrag()), Callable.From<Vector2, Variant, bool>(CanDropHero),
            Callable.From<Vector2, Variant>(DropHero));
        AddChild(_heroSeparator);
        for (var slot = 0; slot < Army.SlotCount; slot++)
        {
            var at = new ArmySlot(army, slot);
            var index = slot;
            var button = new Button { ThemeTypeVariation = UiTheme.SlotButton, CustomMinimumSize = SlotSize, ToggleMode = true, ClipText = true };
            button.SetDragForwarding(
                Callable.From<Vector2, Variant>(_ => StackDrag(at)),
                Callable.From<Vector2, Variant, bool>((_, data) => data.Obj is StackDragPayload held && held.Group == _group && held.From != at),
                Callable.From<Vector2, Variant>((_, data) => Drop(data, at)));
            button.Pressed += () => Click(at);
            button.GuiInput += e => SlotInput(e, at);
            button.WithFocusInfo(detailed => _shown?[index] is null ? null : _group.Info(at, detailed)); // the controller's Y (ADR-460)
            button.MouseEntered += () => ShowSendBadge(index, true);
            button.MouseExited += () => ShowSendBadge(index, false);
            button.Resized += () => KeepSquare(button);
            _slots[slot] = button;
            AddChild(button);
        }
    }

    /// <summary>The bar's army key.</summary>
    public object ArmyKey => _army;

    /// <summary>
    /// Whether the row starts with the hero's portrait (the town and exchange screens, where it is dragged to swap the heroes); the hero screen's
    /// row has none, its portrait being the screen's (ADR-461).
    /// </summary>
    public bool ShowsHero
    {
        get => _hero.Visible;
        set
        {
            _hero.Visible = value;
            _heroSeparator.Visible = value;
        }
    }

    /// <summary>
    /// The slots share the row's width and stay square, the creatures' portraits filling them (the hero screen's army, ADR-461); else each slot
    /// is <see cref="SlotSize"/>. Set it before the first <see cref="Show"/>.
    /// </summary>
    public bool FillWidth
    {
        get => _fillWidth;
        set
        {
            _fillWidth = value;
            foreach (var slot in _slots)
            {
                slot.SizeFlagsHorizontal = value ? SizeFlags.ExpandFill : SizeFlags.Fill;
                KeepSquare(slot);
            }
        }
    }

    /// <summary>
    /// Only shows the army (the tavern's offer): no stack is picked or dragged, the slots keep only their information. Set it before the first
    /// <see cref="Show"/>.
    /// </summary>
    public bool ReadOnly
    {
        get;
        set
        {
            field = value;
            foreach (var slot in _slots)
            {
                slot.ToggleMode = !value;
            }
        }
    }

    /// <summary>Whether a click on the hero's portrait opens its screen through the group's <see cref="ArmyBarGroup.OpenHero"/> (not a garrison hero's).</summary>
    public bool OpensHero { get; set; } = true;

    /// <summary>The portraits' size: larger in growing slots.</summary>
    private int SlotPortraitSize => _fillWidth ? LargePortraitSize : PortraitSize;

    /// <summary>The slot buttons, for a window's focus order.</summary>
    public IReadOnlyList<Button> Slots => _slots;

    /// <summary>The hero's frame, for a window's focus order.</summary>
    public Button HeroFrame => _hero;

    public override void _ExitTree() => _group.PickChanged -= ShowPicked;

    /// <summary>
    /// Shows <paramref name="army"/> (null: an empty, inactive row: no visiting hero) led by <paramref name="hero"/>, its portrait in the frame
    /// (null: the frame shows a dimmed hero icon).
    /// </summary>
    public void Show(GameState state, Army? army, Hero? hero)
    {
        _state = state;
        _shown = army;
        _heroName = hero?.Name;
        _heroId = hero?.Id;
        _hero.ClearChildren();
        var picture = hero is null
            ? UiIcons.Get(UiIcon.Hero, PortraitSize) ?? HeroIcons.PortraitOrPlaceholder(null, "?", PortraitSize)
            : HeroIcons.PortraitOrPlaceholder(hero.PortraitHero, hero.Name, PortraitSize);
        _hero.AddChild(SlotOverlay.Place(new TextureRect
        {
            Texture = picture,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = MouseFilterEnum.Ignore,
            Modulate = hero is null ? UiTheme.DimmedPlaceholder : Colors.White,
        }, LayoutPreset.FullRect, inset: hero is null ? 14 : 3));

        // The scripts name the frame by its label ("Hero Orrin").
        _hero.TooltipText = hero is null ? "No hero"
            : OpensHero && _group.OpenHero is not null ? $"{hero.Name}: click to open the hero screen; drag onto the other row to swap the heroes"
            : $"{hero.Name}: drag onto the other row to swap the heroes";
        _hero.SetMeta(AutoInput.LabelMeta, hero is null ? "No hero" : $"Hero {hero.Name}");
        for (var slot = 0; slot < Army.SlotCount; slot++)
        {
            ShowSlot(_slots[slot], new ArmySlot(_army, slot), army?[slot]);
        }

        ShowPicked();
        _group.NotifyShown();
    }

    /// <summary>A growing slot as tall as it is wide (its width is the row's share; its height never changes that).</summary>
    private void KeepSquare(Button slot)
    {
        if (!_fillWidth)
        {
            return;
        }

        var height = Math.Max(SlotSize.Y, Mathf.Floor(slot.Size.X));
        if (!Mathf.IsEqualApprox(slot.CustomMinimumSize.Y, height))
        {
            slot.CustomMinimumSize = new Vector2(SlotSize.X, height);
        }
    }

    private void ShowSlot(Button button, ArmySlot at, CreatureStack? stack)
    {
        button.ClearChildren();
        _sendBadges[at.Slot] = null;
        button.Disabled = _shown is null;
        button.Text = "";
        button.Icon = null;
        button.TooltipText = "";
        if (stack is null || _state is null)
        {
            button.SetMeta(AutoInput.LabelMeta, "—");
            return;
        }

        var name = _state.Creatures.Get(stack.Creature).Name;
        var other = _group.Other?.Invoke(_army);
        button.SetMeta(AutoInput.LabelMeta, $"{stack.Count}\n{name}"); // the scripts' label, as the slots always had
        button.TooltipText = $"{stack.Count} {name}\n{Gestures(name, other)}";
        if (CreatureIcons.Get(stack.Creature.Value, SlotPortraitSize) is { } portrait)
        {
            button.Icon = portrait;
            button.IconAlignment = HorizontalAlignment.Center;
            button.ExpandIcon = true;
        }
        else
        {
            button.AddChild(SlotOverlay.Place(new Label
            {
                Text = name,
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
            }, LayoutPreset.FullRect));
        }

        var count = new Label { Text = stack.Count.ToString(System.Globalization.CultureInfo.InvariantCulture), HorizontalAlignment = HorizontalAlignment.Right };
        if (UiFonts.BodyBold is { } bold)
        {
            count.AddThemeFontOverride("font", bold);
        }

        SlotOverlay.Outline(count);
        button.AddChild(SlotOverlay.Place(count, LayoutPreset.BottomRight));

        if (_group.Upgrade?.Invoke(at) is { } upgrade)
        {
            var badge = SlotOverlay.Badge("▲", upgrade.Tooltip, UiTheme.TextComplete);
            badge.GuiInput += e =>
            {
                if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
                {
                    badge.AcceptEvent();
                    _group.Picked = null;
                    _group.Run([upgrade.Command]);
                }
            };
            button.AddChild(SlotOverlay.Place(badge, LayoutPreset.TopRight));
        }

        if (other is not null && _group.Arranges)
        {
            // Sends the whole stack across; Shift asks how many (ADR-407). Shown while the slot is hovered.
            var send = SlotOverlay.Badge(other.Arrow, $"Send {stack.Count} {name} to {other.Name}\nShift+click: how many", UiTheme.TextComplete);
            send.GuiInput += e =>
            {
                if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } click)
                {
                    send.AcceptEvent();
                    _group.Picked = null;
                    if (click.ShiftPressed && stack.Count > 1)
                    {
                        _group.OpenSend(this, at, stack.Count, name, other.Name);
                    }
                    else
                    {
                        _group.Send(_group.Arrange(at, ArmyArrangement.SendStack));
                    }
                }
            };
            send.MouseExited += () => ShowSendBadge(at.Slot, false);
            var holder = SlotOverlay.Place(send, LayoutPreset.TopLeft);
            holder.Visible = SlotOverlay.Hovered(button); // re-shown under the mouse
            _sendBadges[at.Slot] = holder;
            button.AddChild(holder);
            var index = at.Slot;
            Callable.From(() => ShowSendBadge(index, false)).CallDeferred(); // again once a bar shown before it joined the tree is in it
        }
    }

    /// <summary>The gestures the slot takes here, for its tooltip.</summary>
    private string Gestures(string name, OtherArmy? other)
    {
        if (ReadOnly)
        {
            return "Right or double click: information";
        }

        var lines = new List<string> { "Drag: move · Shift+drag: split · Ctrl+drag: one creature" };
        if (_group.Arranges)
        {
            lines.Add("Ctrl+click: split off one · Alt+click: spread");
            lines.Add("Ctrl+Alt+click: singles · Shift+Alt+click: gather");
            if (other is not null)
            {
                lines.Add($"Alt+drag onto {other.Name}'s row: send every {name}");
            }
        }

        lines.Add("Right or double click: information");
        return string.Join('\n', lines);
    }

    /// <summary>The send badge of a slot follows the mouse: shown on entering, hidden once the mouse is off the slot (its badge is inside it).</summary>
    private void ShowSendBadge(int slot, bool entering)
    {
        if (_sendBadges[slot] is not { } badge || !IsInstanceValid(badge))
        {
            return;
        }

        badge.Visible = entering || SlotOverlay.Hovered(_slots[slot]);
    }

    private void ShowPicked()
    {
        for (var slot = 0; slot < Army.SlotCount; slot++)
        {
            _slots[slot].SetPressedNoSignal(_group.Picked == new ArmySlot(_army, slot));
        }
    }

    /// <summary>
    /// A click: with Alt or Ctrl alone, an arrangement of this stack (ADR-407); else picks the stack, or moves the picked one here (Shift: asks
    /// how many, Ctrl: one creature).
    /// </summary>
    private void Click(ArmySlot at)
    {
        if (ReadOnly)
        {
            return;
        }

        var (alt, ctrl, shift) = (Input.IsKeyPressed(Key.Alt), Input.IsKeyPressed(Key.Ctrl), Input.IsKeyPressed(Key.Shift));
        if (alt || (ctrl && _group.Picked is null))
        {
            _group.Picked = null;
            if (_shown?[at.Slot] is not null)
            {
                var arrangement = (alt, ctrl, shift) switch
                {
                    (true, true, _) => ArmyArrangement.Singles,
                    (true, _, true) => ArmyArrangement.Gather,
                    (true, _, _) => ArmyArrangement.Spread,
                    _ => ArmyArrangement.SplitOne,
                };
                _group.Send(_group.Arrange(at, arrangement));
            }

            return;
        }

        if (_group.Picked is not { } from)
        {
            _group.Picked = _shown?[at.Slot] is not null ? at : null;
            return;
        }

        _group.Picked = null;
        if (from != at)
        {
            MoveFrom(from, at, shift, oneOnly: ctrl);
        }
    }

    private void SlotInput(InputEvent @event, ArmySlot at)
    {
        if (@event is not InputEventMouseButton { Pressed: true } mouse || _shown?[at.Slot] is null)
        {
            return;
        }

        if ((mouse.ButtonIndex == MouseButton.Left && mouse.DoubleClick) || mouse.ButtonIndex == MouseButton.Right)
        {
            if (InfoWindow.Current is { } window && _group.Info(at, window.Detailed) is { } sheet)
            {
                _group.Picked = null;
                window.OpenBeside(sheet, _slots[at.Slot]);
                _slots[at.Slot].AcceptEvent();
            }
        }
    }

    private Variant StackDrag(ArmySlot at)
    {
        if (ReadOnly || _shown?[at.Slot] is not { } stack || _state is null)
        {
            return default;
        }

        _group.Picked = null;
        var preview = new TextureRect
        {
            Texture = CreatureIcons.Get(stack.Creature.Value, PortraitSize),
            Modulate = UiTheme.DragPreview,
            Position = new Vector2(-PortraitSize / 2f, -PortraitSize / 2f),
            CustomMinimumSize = new Vector2(PortraitSize, PortraitSize),
        };
        if (preview.Texture is null)
        {
            var label = new PanelContainer { Position = new Vector2(12, 12) };
            label.AddChild(new Label { Text = $"{stack.Count} {_state.Creatures.Get(stack.Creature).Name}" });
            _slots[at.Slot].SetDragPreview(label);
        }
        else
        {
            _slots[at.Slot].SetDragPreview(preview);
        }

        return Variant.From(new StackDragPayload { Group = _group, From = at });
    }

    private void Drop(Variant data, ArmySlot at)
    {
        if (data.Obj is not StackDragPayload held || held.Group != _group || held.From is not { } from)
        {
            return;
        }

        // Alt + drag onto the other army's row sends every stack of the creature (ADR-407).
        if (Input.IsKeyPressed(Key.Alt) && !from.Army.Equals(at.Army) && _group.Other?.Invoke(from.Army)?.Army.Equals(at.Army) == true
            && _group.Arrange(from, ArmyArrangement.SendKind) is { } sendKind)
        {
            _group.Send(sendKind);
            return;
        }

        MoveFrom(from, at, Input.IsKeyPressed(Key.Shift), oneOnly: Input.IsKeyPressed(Key.Ctrl));
    }

    /// <summary>Moves the stack at <paramref name="from"/> here: the whole of it, one creature, or as many as the split dialog says.</summary>
    private void MoveFrom(ArmySlot from, ArmySlot at, bool split, bool oneOnly)
    {
        if (StackAt(from) is not { } source)
        {
            return;
        }

        if (oneOnly)
        {
            Run(_group.Move(from, at, 1));
            return;
        }

        if (split && source.Count > 1 && _state is not null)
        {
            _group.OpenSplit(this, from, at, source.Count, _state.Creatures.Get(source.Creature).Name);
            return;
        }

        Run(_group.Move(from, at, null));
    }

    /// <summary>The stack at a slot of this group: this bar's, or another bar's of the same group.</summary>
    private CreatureStack? StackAt(ArmySlot at) =>
        at.Army.Equals(_army) ? _shown?[at.Slot] : Bars().FirstOrDefault(b => b._army.Equals(at.Army))?._shown?[at.Slot];

    /// <summary>The bars of this group on the screen: its siblings in the window.</summary>
    private IEnumerable<ArmyBar> Bars() =>
        GetTree().GetNodesInGroup(GroupName).OfType<ArmyBar>().Where(b => b._group == _group);

    private const string GroupName = "army_bars";

    public override void _EnterTree()
    {
        AddToGroup(GroupName);
        _group.PickChanged += ShowPicked; // while in the tree only: the group outlives the bar
        ShowPicked();
    }

    private void Run(GameCommand? command)
    {
        if (command is not null)
        {
            _group.Run([command]);
        }
    }

    private Variant HeroDrag()
    {
        if (_heroName is null || _group.MoveHero is null)
        {
            return default;
        }

        var label = new PanelContainer { Position = new Vector2(12, 12) };
        label.AddChild(new Label { Text = _heroName });
        _hero.SetDragPreview(label);
        return Variant.From(new HeroDragPayload { Group = _group, From = _army });
    }

    private bool CanDropHero(Vector2 _, Variant data) =>
        data.Obj is HeroDragPayload held && held.Group == _group && !held.From!.Equals(_army) && _group.MoveHero?.Invoke(held.From, _army) is not null;

    private void DropHero(Vector2 _, Variant data)
    {
        if (data.Obj is HeroDragPayload held && held.Group == _group)
        {
            Run(_group.MoveHero?.Invoke(held.From!, _army));
        }
    }
}

/// <summary>What Godot carries while a stack is dragged.</summary>
internal sealed partial class StackDragPayload : RefCounted
{
    public ArmyBarGroup? Group { get; init; }

    public ArmySlot? From { get; init; }
}

/// <summary>What Godot carries while a hero's portrait is dragged.</summary>
internal sealed partial class HeroDragPayload : RefCounted
{
    public ArmyBarGroup? Group { get; init; }

    public object? From { get; init; }
}
