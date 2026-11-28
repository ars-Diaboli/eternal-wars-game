using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Events;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.Shared.Events;
using EternalWars.Godot.UI.Widgets;
using Godot;

namespace EternalWars.Godot.UI.Hud.HeroScreen;

/// <summary>
/// The new hero screen's war machines (ADR-407): one slot per machine a hero can own (ADR-056: its town's offensive machine, the healing tent and
/// the ammo cart), each the machine's icon (its initials until drawn), dim while the hero has none.
/// </summary>
internal sealed class WarMachineSlotsSection(IHeroSectionHost panel) : HeroSection(panel)
{
    private const int SlotSize = ArtifactTile.DefaultSize;

    public HBoxContainer Row { get; } = new();

    protected override Node Anchor => Row;

    public override void Show(Hero hero)
    {
        Row.ClearChildren();
        Row.AddThemeConstantOverride("separation", UiSpacing.Cell);
        var state = State;
        foreach (var slot in Enum.GetValues<WarMachineSlot>())
        {
            var name = TownRules.WarMachineName(state, hero, slot);
            var owned = hero.WarMachines.Contains(slot);
            var frame = new PanelContainer
            {
                CustomMinimumSize = new Vector2(SlotSize, SlotSize),
                MouseFilter = Control.MouseFilterEnum.Stop,
                TooltipText = owned ? name : $"{name}: none" + (slot == WarMachineSlot.Offensive ? "" : " (a blacksmith sells one)"),
                Modulate = owned ? Colors.White : new Color(1, 1, 1, 0.4f),
            };
            frame.SetMeta(AutoInput.LabelMeta, owned ? name : $"{name}: —");
            frame.AddThemeStyleboxOverride("panel", UiFrames.Themed(BevelKind.Slot, 4, flat: UiTheme.Box(UiTheme.Face, UiTheme.Border, 4)));
            frame.AddChild(HeroIcons.Machine(state, hero, slot, SlotSize - 8) is { } texture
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
            Row.AddChild(frame);
        }
    }

    /// <summary>Bought at a blacksmith, given in an exchange, lost in battle.</summary>
    protected override void Subscribe(RefreshScheduler refresh, IEventSubscriber events) =>
        refresh.On<WarMachineBought>(events)
            .On<WarMachineGiven>(events)
            .On<WarMachineLost>(events);
}
