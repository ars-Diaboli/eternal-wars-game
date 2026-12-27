using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Info;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Events;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.Shared.Events;
using EternalWars.Godot.UI.Widgets;
using Godot;

namespace EternalWars.Godot.UI.Hud.HeroScreen;

/// <summary>
/// The new hero screen's war machines (ADR-407): one slot per machine a hero can own (ADR-056: its town's offensive machine, the healing tent and
/// the ammo cart). Only Exchange marks empty slots with a dim silver image and a dashed edge. Hover or focus names the
/// machine and its availability (ADR-699). On the exchange screen (<see cref="Across"/>) an owned machine the other hero lacks has a hover
/// badge that gives it across (<see cref="GiveWarMachineCommand"/>). Both screens place the cart below the tent, beside the offensive machine.
/// </summary>
internal sealed class WarMachineSlotsSection(IHeroSectionHost panel, int slotSize)
    : HeroSection(panel)
{
    public HBoxContainer Row { get; } = new HBoxContainer().WithCellGap();

    /// <summary>The exchange's other hero and the arrow pointing to it; null (the hero screen): no badges.</summary>
    public Func<(Hero Other, string Arrow)?>? Across { get; set; }

    protected override Node Anchor => Row;

    public override void Show(Hero hero)
    {
        Row.ClearChildren(detach: true);
        var state = State;
        var town = ProgressionService.TownOf(state, hero);
        var tint = SlotOverlay.SelectionColour(state, hero.Owner);
        var across = Across?.Invoke();
        // Keep the siege caption out of the gap between the tent and cart.
        var support = new VBoxContainer().WithCellGap();
        support.AddChild(Slot(WarMachineSlot.Tent));
        support.AddChild(Slot(WarMachineSlot.Cart));
        Row.AddChild(support);
        Row.AddChild(Slot(WarMachineSlot.Offensive));

        Control Slot(WarMachineSlot slot)
        {
            var machine = WarMachines.Definition(WarMachines.KindOf(slot, town));
            var owned = hero.WarMachines.Contains(slot);
            var siegeOnly = owned && slot == WarMachineSlot.Offensive && !WarMachines.FieldsOffensive(hero.SkillLevelOf(BuiltInSkills.Ballistics));
            var availability = !owned ? Texts.Line("hero.machine-missing") : siegeOnly ? Texts.Line("hero.machine-siege") : Texts.Line("hero.machine-ready");
            var hint = siegeOnly ? Texts.Line("hero.machine-field") : !owned ? Texts.Line("hero.machine-buy") : "";
            var detail = hint.Length > 0 ? $"{availability} · {hint}" : availability;
            var iconSize = slotSize switch
            {
                ArtifactTile.CompactSize => ArtifactTile.CompactIconSize,
                ArtifactTile.CompactHeroSize => ArtifactTile.CompactHeroIconSize,
                _ => slotSize - 8,
            };
            var frame = new Button
            {
                ThemeTypeVariation = UiTheme.SlotButton,
                CustomMinimumSize = UiSizes.Square(slotSize),
                SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter,
                SizeFlagsVertical = Control.SizeFlags.ShrinkBegin,
                IconAlignment = HorizontalAlignment.Center,
                Icon = owned ? HeroIcons.Machine(state, hero, slot, iconSize) : null,
                AccessibilityName = $"{Texts.Shown(machine.Name)} · {availability}",
                TooltipText = detail,
            };
            frame.SetMeta(AutoInput.LabelMeta, owned ? machine.Name : frame.AccessibilityName);
            frame.SetMeta(UiIcons.StatusLabelMeta, machine.Name);
            frame.AddThemeColorOverride(UiTheme.SelectionColor, tint);
            if (!owned && Across is not null)
            {
                frame.Icon = HeroIcons.EmptyMachineSlot(state, hero, slot, iconSize);
                MarkEmpty(frame, tint);
            }

            if (frame.Icon is null && (owned || Across is not null))
            {
                frame.Text = ArtifactLook.Initials(Texts.Shown(machine.Name));
            }

            frame.WithInfo(_ => new InfoSheet(machine.Name, detail,
            [
                Texts.Line("smith.stats", ("attack", machine.Attack), ("defense", machine.Defense)),
                Texts.Line("smith.health", ("min", machine.MinDamage), ("max", machine.MaxDamage), ("health", machine.Health)),
            ]));
            frame.Pressed += () => InfoWindowExtensions.Inspect(frame);
            if (owned && across is { } other && !other.Other.WarMachines.Contains(slot))
            {
                Badge(frame, hero, slot, other.Other, other.Arrow);
            }

            if (siegeOnly)
            {
                var column = new VBoxContainer();
                column.AddThemeConstantOverride("separation", 0);
                column.AddChild(frame);
                var status = new Label { Text = availability, HorizontalAlignment = HorizontalAlignment.Center, Modulate = UiTheme.TextCaution };
                status.AddThemeFontSizeOverride("font_size", UiFonts.CompactBodySize);
                column.AddChild(status);
                return column;
            }

            frame.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
            return frame;
        }
    }

    /// <summary>Replace the recessed frame so the dashed edge remains the only border, even with keyboard focus.</summary>
    private static void MarkEmpty(Button frame, Color tint)
    {
        var blank = UiTheme.SharedBox(UiTheme.Face, Colors.Transparent, 2, 0);
        foreach (var state in new[] { "normal", "hover", "pressed", "hover_pressed" })
        {
            frame.AddThemeStyleboxOverride(state, blank);
            frame.AddThemeColorOverride($"icon_{state}_color", UiTheme.DimmedMissing);
        }

        frame.AddThemeStyleboxOverride("focus", UiTheme.SharedBox(Colors.Transparent, Colors.Transparent, 0, 0));
        frame.AddThemeColorOverride("icon_focus_color", UiTheme.DimmedMissing);
        frame.Draw += () =>
        {
            var focused = frame.HasFocus(ignoreHiddenFocus: true);
            var colour = focused ? tint : frame.IsHovered() ? UiTheme.RimBright : UiTheme.Rim;
            var thickness = focused ? BevelFrame.HighlightWidth : 1f;
            var a = Vector2.One * 1.5f;
            var b = frame.Size - a;
            var topRight = new Vector2(b.X, a.Y);
            var bottomLeft = new Vector2(a.X, b.Y);
            frame.DrawDashedLine(a, topRight, colour, thickness, 4);
            frame.DrawDashedLine(topRight, b, colour, thickness, 4);
            frame.DrawDashedLine(b, bottomLeft, colour, thickness, 4);
            frame.DrawDashedLine(bottomLeft, a, colour, thickness, 4);
        };
    }

    /// <summary>Bought at a blacksmith, given in an exchange, lost in battle.</summary>
    protected override void Subscribe(RefreshScheduler refresh, IEventSubscriber events) =>
        OnArtifacts(refresh, events).On<HeroLeveledUp>(events).On<PandorasBoxOpened>(events)
            .On<WarMachineBought>(events)
            .On<WarMachineGiven>(events)
            .On<WarMachineLost>(events);

    /// <summary>The hover badge giving the machine of <paramref name="slot"/> to <paramref name="other"/>, in sight while the pointer is over the slot.</summary>
    private void Badge(Button frame, Hero hero, WarMachineSlot slot, Hero other, string arrow)
    {
        var (from, to) = (hero.Id, other.Id);
        var badge = SlotOverlay.Badge(arrow, Texts.Line("exchange.give-machine", ("hero", other.Name)), UiTheme.TextComplete);
        badge.GuiInput += e =>
        {
            if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
            {
                badge.AcceptEvent();
                Run(new GiveWarMachineCommand(State.CurrentPlayer.Id, from, slot, to));
            }
        };
        var corner = SlotOverlay.Place(badge, Control.LayoutPreset.TopLeft, 3);
        corner.Visible = false;
        frame.AddChild(corner);
        frame.MouseEntered += () => corner.Visible = true;
        frame.MouseExited += () => corner.Visible = SlotOverlay.Hovered(frame);
        badge.MouseExited += () => corner.Visible = SlotOverlay.Hovered(frame);
    }
}
