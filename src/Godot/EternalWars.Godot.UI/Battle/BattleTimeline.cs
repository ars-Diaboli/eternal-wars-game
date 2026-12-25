using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Info;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.UI.Hud;
using EternalWars.Godot.UI.Widgets;
using Godot;

namespace EternalWars.Godot.UI.Battle;

/// <summary>
/// The battle's timeline (ADR-314) in a bevelled panel: the active stack first with a bright rim, then the stacks still to act, a bronze
/// divider and the waiting stacks dimmed. Each entry is square if the whole order fits, otherwise 2:3 (ADR-657), as tall as
/// the panel, the stack's portrait filling it (the defender's mirrored to face its enemy, its name while it has none), the count in the corner,
/// rimmed in its side's colour. As many entries as fit the panel's width. The pointer over an
/// entry names the stack on the status bar and raises <see cref="Hovered"/> (the HUD shows it in the stack panel and lights it on the field); a
/// right click opens its information window.
/// </summary>
public partial class BattleTimeline : PanelContainer
{
    /// <summary>An entry's least height (the army strip's slot); it grows to the panel's height.</summary>
    public const int EntrySize = ArmyStrip.SlotSize;

    /// <summary>The size the portraits are loaded at.</summary>
    private const int PictureSize = 128;

    private const int DividerWidth = 6;

    private const string DividerName = "Divider";

    /// <summary>The divider's rim: bronze (the frames' accent where no faction gives one).</summary>
    private static readonly Color Bronze = UiFrames.Accent(null);

    private int? _hovered;

    /// <summary>The battle and the entries shown now (<see cref="Build"/>).</summary>
    private BattleState? _shownBattle;

    private List<EntryLook> _shown = [];

    /// <summary>The order asked for in this frame and not built yet, or null.</summary>
    private (BattleState Battle, List<EntryLook> Looks)? _wanted;
    private readonly HBoxContainer _row = new() { MouseFilter = MouseFilterEnum.Ignore, Alignment = BoxContainer.AlignmentMode.Begin };

    /// <summary>
    /// The row's holder: a plain control whose least width is none, so the entries never widen the panel past the room the layout gives it;
    /// <see cref="Fit"/> hides those that do not fit.
    /// </summary>
    private readonly Control _clip = new() { ClipContents = true, MouseFilter = MouseFilterEnum.Ignore, CustomMinimumSize = new Vector2(0, EntrySize) };

    public BattleTimeline()
    {
        Name = "Timeline";
        ClipContents = true;
        MouseFilter = MouseFilterEnum.Ignore;
        AddThemeStyleboxOverride("panel", UiFrames.Themed(BevelKind.Panel, UiSpacing.Padding, opacity: null));
        _row.AddThemeConstantOverride("separation", UiSpacing.Cell);
        _clip.AddChild(_row);
        _row.SetAnchorsAndOffsetsPreset(LayoutPreset.LeftWide);
        AddChild(_clip);
        _clip.Resized += Fit;
    }

    /// <summary>The pointer came over an entry (its stack's id), or left it (null).</summary>
    public event Action<int?>? Hovered;

    /// <summary>The entries shown, in order (for the smoke checks): "Swordsmen ×7", the waiting ones with "(waiting)".</summary>
    public IEnumerable<string> Shown => _row.GetChildren().OfType<Control>().Where(c => c.Visible && c.HasMeta(UiIcons.StatusLabelMeta))
        .Select(c => c.GetMeta(UiIcons.StatusLabelMeta).AsString());

    /// <summary>Shows <paramref name="battle"/>'s order: the active stack, the queue, then the waiting stacks; <paramref name="color"/> gives a side's colour.</summary>
    public void Show(BattleState battle, Func<BattleSide, Color> color)
    {
        var looks = Looks(battle, color);
        (BattleState? lastBattle, List<EntryLook> last) = _wanted is var (wantedBattle, wanted) ? (wantedBattle, wanted) : (_shownBattle, _shown);
        if (!ReferenceEquals(battle, lastBattle) || !looks.SequenceEqual(last))
        {
            if (_wanted is null)
            {
                Callable.From(Build).CallDeferred();
            }

            _wanted = (battle, looks);
        }

        Visible = looks.Count > 0;
        Fit();
    }

    /// <summary>What each entry shows, in order: the active stack, the queue, then the waiting stacks.</summary>
    private static List<EntryLook> Looks(BattleState battle, Func<BattleSide, Color> color)
    {
        var looks = new List<EntryLook>();
        if (battle.ActiveUnit is { IsAlive: true } active)
        {
            looks.Add(Look(active, color(active.Side), isActive: true, waiting: false));
        }

        foreach (var id in battle.Queue)
        {
            if (battle.GetUnit(id) is { IsAlive: true } unit && unit != battle.ActiveUnit)
            {
                looks.Add(Look(unit, color(unit.Side), isActive: false, waiting: false));
            }
        }

        foreach (var id in battle.Waiting)
        {
            if (battle.GetUnit(id) is { IsAlive: true } unit && unit != battle.ActiveUnit)
            {
                looks.Add(Look(unit, color(unit.Side), isActive: false, waiting: true));
            }
        }

        return looks;
    }

    private static EntryLook Look(BattleUnit unit, Color side, bool isActive, bool waiting) =>
        new(unit.Id, unit.Creature.Name, unit.Count, unit.Side, side, isActive, waiting ? Texts.Line("battle.timeline.waiting") : null, CreatureIcons.Of(unit, PictureSize));

    /// <summary>
    /// The entries made anew for the order last asked for, at the end of the frame (before it is drawn). The battle view's idle comes after
    /// every step it shows, many times in the frame of an action, a computer's turn or quick combat, often with the same order: the timeline
    /// is built once a frame, and only when what it shows changed (ADR-544).
    /// </summary>
    private void Build()
    {
        if (!IsInstanceValid(this) || !IsInsideTree())
        {
            _wanted = null; // the deferred call outlives a timeline freed or taken out of the tree in its frame
            return;
        }

        if (_wanted is not var (battle, looks))
        {
            return;
        }

        _wanted = null;
        if (ReferenceEquals(battle, _shownBattle) && looks.SequenceEqual(_shown))
        {
            return; // asked for another order and back again within the frame
        }

        _shownBattle = battle;
        _shown = looks;
        _row.ClearChildren(detach: true);
        if (_hovered is not null)
        {
            _hovered = null;
            Hovered?.Invoke(null); // the entry under the pointer is gone
        }

        var divided = false;
        foreach (var look in looks)
        {
            if (look.Waiting is not null && !divided)
            {
                divided = true;
                // A groove of the bevel shader's (ADR-310) with a bronze rim.
                var divider = new PanelContainer
                {
                    Name = DividerName,
                    SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore,
                };
                UiFrames.Bevel(divider, BevelKind.Slot, padding: 0).Tint(Bronze, 0.8f);
                _row.AddChild(divider);
            }

            _row.AddChild(Entry(battle, look));
        }

        Fit();
    }

    /// <summary>Try the entire order as squares before compacting it and hiding any trailing entries that still do not fit.</summary>
    private void Fit()
    {
        var room = _clip.Size.X;
        var height = Math.Max(EntrySize, _clip.Size.Y);
        var children = _row.GetChildCount();
        // Include hidden stacks and the optional waiting divider so resizing cannot change the fit calculation.
        var squareWidth = _shown.Count * height + (children - _shown.Count) * DividerWidth + (children - 1) * UiSpacing.Cell;
        var slotWidth = squareWidth <= room ? height : MathF.Round(height * 2 / 3);
        var used = 0f;
        Control? last = null;
        foreach (var child in _row.GetChildren().OfType<Control>())
        {
            var size = new Vector2(child.Name == DividerName ? DividerWidth : slotWidth, height);
            child.CustomMinimumSize = size;
            var width = size.X + (used > 0 ? UiSpacing.Cell : 0);
            child.Visible = room <= 0 || used + width <= room; // not placed yet: all, until the first placing
            used += width;
            last = child.Visible ? child : last;
        }

        if (last is { Name: var name } && name == DividerName)
        {
            last.Visible = false;
        }
    }

    private Control Entry(BattleState battle, EntryLook look)
    {
        var (isActive, waiting, side) = (look.Active, look.Waiting is not null, look.Colour);
        var entry = new PanelContainer
        {
            ClipContents = true,
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
            MouseFilter = MouseFilterEnum.Stop,
            Modulate = waiting ? UiTheme.DimmedInactive : Colors.White,
        };
        var frame = UiFrames.Bevel(entry, BevelKind.Slot, padding: 2);
        frame.Tint(side, 0.55f);
        if (isActive)
        {
            // Neutral stacks keep their side colour at rest and use the shared accent while acting.
            frame.SelectedTint = battle.Participant(look.Side).Owner is null ? UiTheme.BorderBright : side;
            frame.Selected = true;
        }

        var label = $"{look.Name} ×{look.Count}{(waiting ? " " + look.Waiting : string.Empty)}";
        entry.SetMeta(UiIcons.StatusLabelMeta, label);
        entry.TooltipText = isActive ? Texts.Key("battle.timeline.acts-now") : waiting ? Texts.Key("battle.timeline.waits-acts-end-round")
            : Texts.Key("battle.timeline.acts-later-round");
        var portrait = look.Portrait;
        if (portrait is not null)
        {
            entry.AddChild(new TextureRect
            {
                Texture = portrait,
                FlipH = look.Side == BattleSide.Defender, // the portrait faces right, like the attacker
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered, // filling the slot, as on the army strip
                MouseFilter = MouseFilterEnum.Ignore,
            });
        }

        var count = new Label
        {
            Text = portrait is null ? $"{look.Name}\n{look.Count}" : look.Count.ToString(System.Globalization.CultureInfo.InvariantCulture),
            HorizontalAlignment = portrait is null ? HorizontalAlignment.Center : HorizontalAlignment.Right,
            VerticalAlignment = portrait is null ? VerticalAlignment.Center : VerticalAlignment.Bottom,
            ClipText = true,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        if (portrait is not null)
        {
            count.AddThemeFontSizeOverride("font_size", UiFonts.EmphasisSize); // the army strip's
        }

        count.AddThemeConstantOverride("outline_size", 4);
        count.AddThemeColorOverride("font_outline_color", Colors.Black);
        entry.AddChild(count);

        var id = look.Unit;
        entry.MouseEntered += () => Hovered?.Invoke(_hovered = id);
        entry.MouseExited += () =>
        {
            if (_hovered == id)
            {
                Hovered?.Invoke(_hovered = null);
            }
        };
        entry.WithInfo(detailed => battle.FindUnit(id) is { IsAlive: true } shown ? InfoSheets.BattleStack(battle, shown, detailed) : null);
        return entry;
    }

    /// <summary>
    /// What an entry shows: its stack, the name and count, the side (its colour, the portrait's facing), its place in the round (a waiting
    /// stack's in words, so that a new language is a new look), the portrait.
    /// </summary>
    private readonly record struct EntryLook(int Unit, string Name, int Count, BattleSide Side, Color Colour, bool Active, string? Waiting, Texture2D? Portrait);
}
