using System.Globalization;
using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Info;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Godot.UI.Hud;
using EternalWars.Godot.UI.Widgets;
using Godot;

namespace EternalWars.Godot.UI.Battle;

/// <summary>Both armies use the same columns, including an explicit zero for an untouched army (ADR-684).</summary>
public static class BattleLossRow
{
    private const int PortraitSize = 48;
    private const int ArmyWidth = 184;
    private const int CountWidth = 88;

    public static Control Header() => Row(new Label { Text = Texts.Key("battle.report.army") },
        new Label { Text = Texts.Key("battle.report.losses") }, Texts.Key("battle.report.total"));

    public static Control Losses(GameState state, SideLosses side)
    {
        var army = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        army.AddChild(new Label
        {
            Text = side.Side == BattleSide.Attacker ? Texts.Key("battle.report.attacker") : Texts.Key("battle.report.defender"),
            ThemeTypeVariation = UiTheme.QuietLabel,
        });
        army.AddChild(new Label { Text = side.Name, AutowrapMode = TextServer.AutowrapMode.WordSmart });
        return Row(army, Portraits(state, side.Lost.Select(c => (c.Creature, c.Lost))),
            side.TotalLost.ToString(CultureInfo.InvariantCulture));
    }

    public static Control Raised(GameState state, IReadOnlyList<RaisedUndead> raised) =>
        Row(new Label { Text = Texts.Key("battle.report.raised") }, Portraits(state, raised.Select(c => (c.Creature, c.Count))), "");

    private static HBoxContainer Row(Control army, Control stacks, string total)
    {
        var row = new HBoxContainer();
        army.CustomMinimumSize = UiSizes.Width(ArmyWidth);
        row.AddChild(army);
        stacks.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        row.AddChild(stacks);
        row.AddChild(new Label { Text = total, CustomMinimumSize = UiSizes.Width(CountWidth), HorizontalAlignment = HorizontalAlignment.Right });
        return row;
    }

    private static Control Portraits(GameState state, IEnumerable<(CreatureId Id, int Count)> creatures)
    {
        var row = new HFlowContainer { SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        foreach (var (id, count) in creatures)
        {
            var known = state.Creatures.TryGet(id, out var creature);
            var name = known || WarMachines.TryGet(id.Value, out creature) ? Texts.Shown(creature.Name) : id.Value;
            var slot = Portrait(id.Value, name, count);
            if (known)
            {
                slot.WithInfo(detailed => InfoSheets.Creature(state, id, detailed));
            }
            row.AddChild(slot);
        }

        if (row.GetChildCount() == 0)
        {
            row.AddChild(new Label { Text = Texts.Key("battle.report.no-losses"), ThemeTypeVariation = UiTheme.QuietLabel });
        }

        return row;
    }

    private static Control Portrait(string id, string name, int count)
    {
        var slot = new PanelContainer { CustomMinimumSize = UiSizes.Square(PortraitSize), MouseFilter = Control.MouseFilterEnum.Pass };
        slot.AddThemeStyleboxOverride("panel", UiFrames.Themed(BevelKind.Slot, 2));
        slot.SetMeta(UiIcons.StatusLabelMeta, $"{name} ×{count.ToString(CultureInfo.InvariantCulture)}");
        var portrait = CreatureIcons.Get(id, PortraitSize);
        if (portrait is not null)
        {
            slot.AddChild(new TextureRect
            {
                Texture = portrait, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, MouseFilter = Control.MouseFilterEnum.Ignore,
            });
        }

        var label = new Label
        {
            Text = portrait is null ? $"{name}\n{count.ToString(CultureInfo.InvariantCulture)}" : count.ToString(CultureInfo.InvariantCulture),
            HorizontalAlignment = portrait is null ? HorizontalAlignment.Center : HorizontalAlignment.Right,
            VerticalAlignment = portrait is null ? VerticalAlignment.Center : VerticalAlignment.Bottom,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        label.AddThemeConstantOverride("outline_size", 4);
        label.AddThemeColorOverride("font_outline_color", Colors.Black);
        slot.AddChild(label);
        return slot;
    }
}
