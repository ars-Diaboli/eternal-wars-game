using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Godot.UI.Hud;
using Godot;

namespace EternalWars.Godot.UI.Widgets;

/// <summary>Click, drag and drop gestures for stacks and hero portraits across the bars of one group.</summary>
public partial class ArmyBar
{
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
            label.AddChild(new Label { Text = $"{stack.Count} {Texts.Shown(_state.Creatures.Get(stack.Creature).Name)}" });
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
