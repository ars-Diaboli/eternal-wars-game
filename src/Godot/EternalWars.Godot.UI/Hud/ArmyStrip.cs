using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Godot.UI.Widgets;
using Godot;

namespace EternalWars.Godot.UI.Hud;

/// <summary>
/// The selected hero's army at the bottom, beside its card (ADR-309): always <see cref="Army.SlotCount"/> slots, empty ones dim. A stack shows
/// the creature's portrait and count in a square slot, or a 2:3 slot on narrow screens (ADR-653).
/// Its name goes to the status bar on hover. A click on a stack opens the hero screen, a right click
/// the creature's information window. The HUD hides it while no own hero is selected. Unlike the screens' <see cref="Widgets.ArmyBar"/> it
/// moves nothing.
/// </summary>
public partial class ArmyStrip : HBoxContainer
{
    /// <summary>A slot's least height. It grows to the height of the strip.</summary>
    public const int SlotSize = 56;

    /// <summary>The size a creature's picture is loaded at.</summary>
    internal const int PictureSize = 128;

    /// <summary>The picture's inset from the slot's edge, inside its rim.</summary>
    private const int Inset = 2;

    private readonly Button[] _slots = new Button[Army.SlotCount];
    private readonly TextureRect[] _pictures = new TextureRect[Army.SlotCount];
    private readonly Label[] _counts = new Label[Army.SlotCount];
    private HeroId? _hero;
    private bool _opens;
    private IReadOnlyList<CreatureStack?> _stacks = [];

    public ArmyStrip()
    {
        Name = "ArmyStrip";
        AddThemeConstantOverride("separation", UiSpacing.Cell);
        for (var i = 0; i < _slots.Length; i++)
        {
            var slot = i;
            var button = new Button
            {
                ThemeTypeVariation = UiTheme.SlotButton, CustomMinimumSize = CompactSlot(SlotSize), FocusMode = FocusModeEnum.None,
                SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.Fill,
            };
            var picture = new TextureRect
            {
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
                MouseFilter = MouseFilterEnum.Ignore,
            };
            var count = new Label
            {
                HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom, MouseFilter = MouseFilterEnum.Ignore,
            };
            count.AddThemeFontSizeOverride("font_size", UiFonts.EmphasisSize);
            count.AddThemeConstantOverride("outline_size", 4);
            count.AddThemeColorOverride("font_outline_color", Colors.Black);
            button.AddChild(picture);
            button.AddChild(count); // over the picture
            UiFrames.Bevel(button, BevelKind.Slot); // sunk into the bottom row's panel (ADR-310)
            picture.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect, LayoutPresetMode.KeepSize, Inset);
            count.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            count.OffsetRight = count.OffsetBottom = -3;
            button.Pressed += () =>
            {
                if (_opens && _hero is { } hero && slot < _stacks.Count && _stacks[slot] is not null)
                {
                    HeroScreenRequested?.Invoke(hero);
                }
            };
            button.GuiInput += e =>
            {
                if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right } click && _hero is { } hero
                    && slot < _stacks.Count && _stacks[slot] is not null)
                {
                    StackInfoRequested?.Invoke(hero, slot, click.GlobalPosition);
                    button.AcceptEvent();
                }
            };
            _slots[i] = button;
            _pictures[i] = picture;
            _counts[i] = count;
            AddChild(button);
        }

        Resized += () =>
        {
            foreach (var slot in _slots)
            {
                slot.CustomMinimumSize = CompactSlot(Math.Max(SlotSize, Size.Y));
            }
        };
    }

    /// <summary>Keep the minimum compact even when the layout gives the buttons room to expand.</summary>
    private static Vector2 CompactSlot(float height) => new(MathF.Round(height * 2 / 3), height);

    /// <summary>Use squares only when the entire framed strip fits beside the other controls (ADR-653).</summary>
    internal static float WidthFor(CutPart frame, float rowHeight, float room)
    {
        var padding = frame.FramePadding;
        var squareWidth = padding.X + Army.SlotCount * (rowHeight - padding.Y) + (Army.SlotCount - 1) * UiSpacing.Cell;
        return room >= squareWidth ? squareWidth : Math.Clamp(room, 0, frame.FullWidth);
    }

    /// <summary>A stack was clicked: the hero screen.</summary>
    public event Action<HeroId>? HeroScreenRequested;

    /// <summary>A stack was right-clicked: its information window, at the pointer.</summary>
    public event Action<HeroId, int, Vector2>? StackInfoRequested;

    /// <summary>The slots, for the smoke checks.</summary>
    public IReadOnlyList<Button> Slots => _slots;

    /// <summary>
    /// Shows <paramref name="card"/>'s army; <paramref name="refusal"/> (the replay viewer, another player's turn) keeps the clicks from
    /// opening the hero screen, while a right click still opens the information window.
    /// </summary>
    public void Show(GameState state, HeroCard card, string? refusal)
    {
        _hero = card.Hero;
        _opens = refusal is null;
        _stacks = card.Slots;
        for (var i = 0; i < _slots.Length; i++)
        {
            var button = _slots[i];
            var stack = i < card.Slots.Count ? card.Slots[i] : null;
            var count = _counts[i];
            if (stack is null)
            {
                _pictures[i].Texture = null;
                count.Text = "";
                button.Modulate = UiTheme.Dimmed;
                button.SetMeta(UiIcons.StatusLabelMeta, "Empty slot");
                button.TooltipText = "";
                continue;
            }

            var name = state.Creatures.Get(stack.Creature).Name;
            _pictures[i].Texture = CreatureIcons.Get(stack.Creature.Value, PictureSize);
            count.Text = stack.Count.ToString(System.Globalization.CultureInfo.InvariantCulture);
            button.Modulate = Colors.White;
            button.SetMeta(UiIcons.StatusLabelMeta, $"{stack.Count} {name}");
            button.TooltipText = refusal is null ? "Click: hero screen · right click: information" : $"{refusal} · right click: information";
        }
    }
}
