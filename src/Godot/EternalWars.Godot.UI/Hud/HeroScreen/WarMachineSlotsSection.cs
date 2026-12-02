using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Settings;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Events;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.Shared.Events;
using EternalWars.Godot.UI.Widgets;
using Godot;

namespace EternalWars.Godot.UI.Hud.HeroScreen;

/// <summary>
/// The new hero screen's war machines (ADR-407): one slot per machine a hero can own (ADR-056: its town's offensive machine, the healing tent and
/// the ammo cart), each the machine's icon (its initials until drawn), dim and silver while the hero has none. On the exchange screen (<see cref="Across"/>)
/// an owned machine the other hero lacks has a hover badge that gives it across (<see cref="GiveWarMachineCommand"/>). The slots stand in a column
/// (<c>vertical</c>) on both screens; the hero screen shows owned machines in colour whatever the icons' look (<c>coloured</c>, ADR-461).
/// </summary>
internal sealed class WarMachineSlotsSection(IHeroSectionHost panel, bool vertical = false, bool coloured = false, int slotSize = ArtifactTile.DefaultSize)
    : HeroSection(panel)
{

    public BoxContainer Row { get; } = new BoxContainer { Vertical = vertical }.WithCellGap();

    /// <summary>The exchange's other hero and the arrow pointing to it; null (the hero screen): no badges.</summary>
    public Func<(Hero Other, string Arrow)?>? Across { get; set; }

    protected override Node Anchor => Row;

    public override void Show(Hero hero)
    {
        Row.ClearChildren();
        var state = State;
        var across = Across?.Invoke();
        foreach (var slot in Enum.GetValues<WarMachineSlot>())
        {
            var name = TownRules.WarMachineName(state, hero, slot);
            var owned = hero.WarMachines.Contains(slot);
            IconStyle? iconStyle = owned ? (coloured ? IconStyle.Coloured : null) : IconStyle.Aluminium;
            var frame = new PanelContainer
            {
                CustomMinimumSize = UiSizes.Square(slotSize),
                MouseFilter = Control.MouseFilterEnum.Stop,
                TooltipText = owned ? name : $"{name}: none" + (slot == WarMachineSlot.Offensive ? "" : " (a blacksmith sells one)"),
                Modulate = owned ? Colors.White : UiTheme.DimmedMissing,
            };
            frame.SetMeta(AutoInput.LabelMeta, owned ? name : $"{name}: —");
            frame.AddThemeStyleboxOverride("panel", UiFrames.Themed(BevelKind.Slot, 4, flat: UiTheme.Box(UiTheme.Face, UiTheme.Border, 4)));
            frame.AddChild(HeroIcons.Machine(state, hero, slot, slotSize - 8, iconStyle) is { } texture
                ? new TextureRect
                {
                    Texture = texture,
                    StretchMode = TextureRect.StretchModeEnum.KeepCentered,
                    MouseFilter = Control.MouseFilterEnum.Pass,
                }
                : new Label
                {
                    Text = ArtifactLook.Initials(name),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    MouseFilter = Control.MouseFilterEnum.Pass,
                });
            if (owned && across is { } other && !other.Other.WarMachines.Contains(slot))
            {
                Badge(frame, hero, slot, other.Other, other.Arrow);
            }

            Row.AddChild(frame);
        }
    }

    /// <summary>Bought at a blacksmith, given in an exchange, lost in battle.</summary>
    protected override void Subscribe(RefreshScheduler refresh, IEventSubscriber events) =>
        refresh.On<WarMachineBought>(events)
            .On<WarMachineGiven>(events)
            .On<WarMachineLost>(events);

    /// <summary>The hover badge giving the machine of <paramref name="slot"/> to <paramref name="other"/>, in sight while the pointer is over the slot.</summary>
    private void Badge(PanelContainer frame, Hero hero, WarMachineSlot slot, Hero other, string arrow)
    {
        var (from, to) = (hero.Id, other.Id);
        var badge = SlotOverlay.Badge(arrow, $"Give it to {other.Name}", UiTheme.TextComplete);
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
