using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Turns;
using EternalWars.Core.Generation;
using Godot;

namespace EternalWars.Godot.UI.Editor.Template;

/// <summary>The template editor's buttons and the icons of its zone types, connection kinds, guards, monster strengths and symmetries.</summary>
internal static class TemplateEditorControls
{
    /// <summary>A button; <paramref name="icon"/> stands before its text ("Save" shows only its icon).</summary>
    public static void Button(Container parent, string text, Action pressed, UiIcon? icon = null)
    {
        var button = new Button { Text = text };
        if (text == Texts.Key("common.save"))
        {
            button.WithIcon(UiIcon.Save);
        }
        else if (icon is { } shown)
        {
            button.WithIcon(shown, keepText: true);
        }

        button.Pressed += pressed;
        parent.AddChild(button);
    }

    /// <summary>A button with a tooltip, returned so it can be disabled.</summary>
    public static Button ToolButton(Container parent, string text, string tooltip, Action pressed)
    {
        var button = new Button { Text = text, TooltipText = tooltip };
        button.Pressed += pressed;
        parent.AddChild(button);
        return button;
    }

    /// <summary>"1 zone", "3 zones".</summary>
    public static string Zones(int count) => Texts.Plural("template.zones", count);

    public static UiIcon ZoneIcon(ZoneType type) => type switch
    {
        ZoneType.PlayerStart => UiIcon.ZoneStart,
        ZoneType.AiStart => UiIcon.ZoneAiStart,
        ZoneType.Treasure => UiIcon.ZoneTreasure,
        _ => UiIcon.ZoneJunction,
    };

    public static UiIcon KindIcon(ConnectionKind kind) => kind switch
    {
        ConnectionKind.Wide => UiIcon.ConnectionWide,
        ConnectionKind.Gate => UiIcon.ConnectionGate,
        ConnectionKind.Portal => UiIcon.ConnectionPortal,
        _ => UiIcon.ConnectionNormal,
    };

    public static UiIcon? GuardIcon(ConnectionGuard guard) => guard switch
    {
        ConnectionGuard.Monsters => UiIcon.ToolMonster,
        ConnectionGuard.Garrison => UiIcon.GuardGarrison,
        ConnectionGuard.BorderGuard => UiIcon.GuardBorder,
        ConnectionGuard.BorderGate => UiIcon.GuardBorderGate,
        _ => null,
    };

    public static UiIcon StrengthIcon(MonsterStrength strength) => strength switch
    {
        MonsterStrength.None => UiIcon.StrengthNone,
        MonsterStrength.Weak => UiIcon.StrengthWeak,
        MonsterStrength.Average => UiIcon.StrengthAverage,
        _ => UiIcon.StrengthStrong,
    };

    public static UiIcon? SymmetryIcon(TemplateSymmetry symmetry) => symmetry switch
    {
        TemplateSymmetry.Vertical => UiIcon.MirrorVertical,
        TemplateSymmetry.Horizontal => UiIcon.MirrorHorizontal,
        TemplateSymmetry.Diagonal => UiIcon.MirrorDiagonal,
        _ => null,
    };
}
