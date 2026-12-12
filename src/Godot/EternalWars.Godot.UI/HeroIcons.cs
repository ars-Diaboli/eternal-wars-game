using System.Collections.Generic;
using EternalWars.Core.Domain.Battles;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Settings;
using Godot;
using EternalWars.Godot.Shared.Art;

namespace EternalWars.Godot.UI;

/// <summary>A hero value with its own icon (<see cref="Shared.Art.IconLibrary"/>).</summary>
public enum HeroStatIcon
{
    Attack,
    Defense,
    SpellPower,
    Knowledge,
    Mana,
    Experience,
    Movement,
    Morale,
    Luck,
}

/// <summary>The battle stack panel's numbers and its native-terrain mark (ADR-314; icon-prompts.md, "Stats"), beside the hero stats' icons.</summary>
public enum StackStatIcon
{
    Damage,
    Health,
    Speed,
    Initiative,
    Shots,
    NativeTerrain,
}

/// <summary>
/// The hero's painted icons, found by name among the UI icons (<see cref="Shared.Art.IconLibrary"/>, ADR-421): one per skill (named by the skill
/// id, <c>offense.melee.png</c>), one per stat, one per war machine; and the heroes' portraits in
/// <c>res://shared/textures/ui/heroes/</c>. Scaled once per size and cached, like <see cref="UiIcons"/>; a missing file gives
/// null, and callers show the text alone (skills without art yet).
/// </summary>
public static class HeroIcons
{
    /// <summary>The icon size in a skill row of the hero screen.</summary>
    public const int SkillSize = 32;

    /// <summary>The icon size before a stat's value.</summary>
    public const int StatSize = 28;

    private const string PortraitFolder = "res://shared/textures/ui/heroes/";
    private static readonly Dictionary<(string, int), Texture2D?> Cache = [];

    /// <summary>
    /// The painted portrait of the hero <paramref name="heroId"/> (<c>icon_hero_haven.aldric.png</c>, <see cref="Hero.PortraitHero"/>) at
    /// <paramref name="size"/> pixels, or null if it has none yet.
    /// </summary>
    public static Texture2D? Portrait(HeroTypeId? heroId, int size) => heroId is not { Value.Length: > 0 } id ? null : Load($"{PortraitFolder}icon_hero_{id.Value}.png", size);

    /// <summary>The hero's portrait, or the lettered placeholder of <paramref name="name"/> while it has none (ADR-245).</summary>
    public static Texture2D PortraitOrPlaceholder(HeroTypeId? heroId, string name, int size) =>
        Portrait(heroId, size) ?? Editor.Shell.PlaceholderIcons.Of(name, size);

    /// <summary>The icon of the skill <paramref name="skillId"/>, or null if it has none yet.</summary>
    public static Texture2D? Skill(SkillId skillId, int size = SkillSize) => Load(IconLibrary.Path(skillId.Value), size);

    /// <summary>The icon of <paramref name="stat"/>, or null if its file is missing.</summary>
    public static Texture2D? Stat(HeroStatIcon stat, int size = StatSize) => Load(IconLibrary.Path(FileName(stat)), size);

    /// <summary>The icon of the stack panel's <paramref name="stat"/>, or null if its file is missing (the panel shows the number's short name).</summary>
    public static Texture2D? Stat(StackStatIcon stat, int size = StatSize) => Load(IconLibrary.Path(FileName(stat)), size);

    /// <summary>
    /// The icon of the hero or creature number the UI names <paramref name="name"/> ("Attack", "Spell Power", "Damage", "Initiative"), or null
    /// for a name without one or a missing file.
    /// </summary>
    public static Texture2D? Stat(string name, int size = StatSize) => name switch
    {
        "Attack" => Stat(HeroStatIcon.Attack, size),
        "Defense" => Stat(HeroStatIcon.Defense, size),
        "Spell Power" or "Power" => Stat(HeroStatIcon.SpellPower, size),
        "Knowledge" => Stat(HeroStatIcon.Knowledge, size),
        "Mana" => Stat(HeroStatIcon.Mana, size),
        "Morale" => Stat(HeroStatIcon.Morale, size),
        "Luck" => Stat(HeroStatIcon.Luck, size),
        "Damage" => Stat(StackStatIcon.Damage, size),
        "Health" => Stat(StackStatIcon.Health, size),
        "Speed" => Stat(StackStatIcon.Speed, size),
        "Initiative" => Stat(StackStatIcon.Initiative, size),
        "Shots" => Stat(StackStatIcon.Shots, size),
        _ => null,
    };

    /// <summary>A part of a stat line: a name <see cref="Stat(string, int)"/> knows, a space and a number ("Damage 2–3", "Morale +1").</summary>
    private static readonly System.Text.RegularExpressions.Regex StatPart =
        new(@"^(Spell Power|Attack|Defense|Knowledge|Mana|Morale|Luck|Damage|Health|Speed|Initiative|Shots) ([-+−0-9∞].*)$");

    /// <summary>
    /// A line of numbers in words, its parts three spaces apart ("Attack 3   Defense 2   Damage 1–2", as the information sheets write them),
    /// with each stat's name shown as its icon before the value (ADR-435; the name as the tooltip) and the other parts in words; null when
    /// no part has an icon, and the caller keeps the line as it is.
    /// </summary>
    public static Control? StatLine(string line, int size = StatSize)
    {
        var parts = line.Split("   ", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(p => (Text: p, Match: StatPart.Match(p)))
            .Select(p => (p.Text, Name: p.Match.Success ? p.Match.Groups[1].Value : null, Value: p.Match.Success ? p.Match.Groups[2].Value : null,
                Icon: p.Match.Success ? Stat(p.Match.Groups[1].Value, size) : null))
            .ToList();
        if (parts.All(p => p.Icon is null))
        {
            return null;
        }

        var flow = new HFlowContainer();
        flow.AddThemeConstantOverride("h_separation", UiSpacing.Gap * 2);
        foreach (var part in parts)
        {
            if (part.Icon is null)
            {
                flow.AddChild(new Label { Text = part.Text, VerticalAlignment = VerticalAlignment.Center });
                continue;
            }

            var badge = new HBoxContainer { TooltipText = part.Name, MouseFilter = Control.MouseFilterEnum.Pass };
            badge.AddThemeConstantOverride("separation", UiSpacing.Cell);
            badge.AddChild(new TextureRect
            {
                Texture = part.Icon,
                StretchMode = TextureRect.StretchModeEnum.KeepCentered,
                CustomMinimumSize = new Vector2(size, size),
                MouseFilter = Control.MouseFilterEnum.Pass,
            });
            badge.AddChild(new Label { Text = part.Value, VerticalAlignment = VerticalAlignment.Center, MouseFilter = Control.MouseFilterEnum.Pass });
            flow.AddChild(badge);
        }

        return flow;
    }

    /// <summary>
    /// The icon of the war machine <paramref name="kind"/> in colour, whatever the icons' look (ADR-553: a machine is shown coloured wherever it
    /// appears), or null if it has none yet (the cannon, the glaivethrower).
    /// </summary>
    public static Texture2D? Machine(WarMachineKind kind, int size = SkillSize) => Machine(kind, size, IconStyle.Coloured);

    public static Texture2D? Machine(WarMachineKind kind, int size, IconStyle style) => Load(IconLibrary.Path(MachineFile(kind), style), size);

    /// <summary>
    /// The icon of the machine <paramref name="hero"/> has, or would buy, in <paramref name="slot"/> (its town's offensive machine), in colour
    /// (ADR-553) unless <paramref name="style"/> says otherwise.
    /// </summary>
    public static Texture2D? Machine(GameState state, Hero hero, WarMachineSlot slot, int size = SkillSize, IconStyle style = IconStyle.Coloured) =>
        Machine(WarMachines.KindOf(slot, ProgressionService.TownOf(state, hero)), size, style);

    /// <summary>
    /// The silver (aluminium) picture of <paramref name="slot"/>'s machine, which only draws the slot while <paramref name="hero"/> has no machine
    /// there (ADR-553); null if it has none yet.
    /// </summary>
    public static Texture2D? EmptyMachineSlot(GameState state, Hero hero, WarMachineSlot slot, int size = SkillSize) =>
        Machine(state, hero, slot, size, IconStyle.Aluminium);

    /// <summary>
    /// The icon of <paramref name="stat"/> in <paramref name="style"/> when given, else in the icons' look; null if its file is missing.
    /// </summary>
    public static Texture2D? Stat(HeroStatIcon stat, int size, IconStyle? style) =>
        Load(style is { } look ? IconLibrary.Path(FileName(stat), look) : IconLibrary.Path(FileName(stat)), size);

    /// <summary>The specialty's icon: its skill's, spell's or resource's; null for one without art.</summary>
    public static Texture2D? Specialty(HeroSpecialty specialty, int size) => specialty.Kind switch
    {
        SpecialtyKind.Skill => Skill(specialty.Target, size),
        SpecialtyKind.Spell => SpellIcons.Get(specialty.Target, size),
        _ => Enum.TryParse<Core.Domain.Economy.ResourceType>(specialty.Target, ignoreCase: true, out var resource)
            ? ResourceIcons.Get(resource, size)
            : null,
    };

    /// <summary>Shows the icon of the machine in <paramref name="slot"/> on the button, before its text.</summary>
    public static T WithMachineIcon<T>(this T button, GameState state, Hero hero, WarMachineSlot slot) where T : Button
    {
        if (Machine(state, hero, slot, UiIcons.ButtonSize + 6) is { } texture)
        {
            button.Icon = texture;
        }

        return button;
    }

    /// <summary>The icon of a primary stat.</summary>
    public static HeroStatIcon Of(PrimaryStat stat) => stat switch
    {
        PrimaryStat.Attack => HeroStatIcon.Attack,
        PrimaryStat.Defense => HeroStatIcon.Defense,
        PrimaryStat.SpellPower => HeroStatIcon.SpellPower,
        _ => HeroStatIcon.Knowledge,
    };

    /// <summary>
    /// <paramref name="value"/> after <paramref name="stat"/>'s icon, with <paramref name="name"/> as the tooltip; "name value" in text when
    /// the icon is missing.
    /// </summary>
    public static Control StatBadge(HeroStatIcon stat, string name, string value)
    {
        if (Stat(stat) is not { } texture)
        {
            return new Label { Text = $"{name} {value}" };
        }

        var row = new HBoxContainer { TooltipText = name, MouseFilter = Control.MouseFilterEnum.Pass };
        row.AddThemeConstantOverride("separation", UiSpacing.Cell);
        row.AddChild(new TextureRect
        {
            Texture = texture,
            MouseFilter = Control.MouseFilterEnum.Pass,
            StretchMode = TextureRect.StretchModeEnum.KeepCentered,
            CustomMinimumSize = new Vector2(StatSize, StatSize),
        });
        row.AddChild(new Label { Text = value, VerticalAlignment = VerticalAlignment.Center, MouseFilter = Control.MouseFilterEnum.Pass });
        return row;
    }

    /// <summary>
    /// A badge <see cref="StatBadge"/> made for <paramref name="stat"/>, showing <paramref name="value"/> now, its icon in the icons' style
    /// of the moment (ADR-421).
    /// </summary>
    public static void SetStatBadge(Control badge, HeroStatIcon stat, string name, string value)
    {
        ArgumentNullException.ThrowIfNull(badge);
        if (badge is Label text)
        {
            text.Text = $"{name} {value}";
            return;
        }

        if (Stat(stat) is { } texture)
        {
            badge.GetChild<TextureRect>(0).Texture = texture;
        }

        badge.GetChild<Label>(1).Text = value;
    }

    /// <summary><paramref name="control"/> after the skill's icon in a row; the control alone if the skill has no icon.</summary>
    public static Control WithSkillIcon(SkillId skillId, Control control, int size = SkillSize)
    {
        if (Skill(skillId, size) is not { } texture)
        {
            return control;
        }

        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", UiSpacing.Gap);
        row.AddChild(new TextureRect
        {
            Texture = texture,
            StretchMode = TextureRect.StretchModeEnum.KeepCentered,
            CustomMinimumSize = new Vector2(size, size),
            SizeFlagsVertical = Control.SizeFlags.ShrinkBegin,
        });
        row.AddChild(control);
        return row;
    }

    /// <summary>Shows the skill's icon on the button, before its text.</summary>
    public static T WithSkillIcon<T>(this T button, SkillId skillId) where T : Button
    {
        if (Skill(skillId, UiIcons.ButtonSize + 6) is { } texture)
        {
            button.Icon = texture;
        }

        return button;
    }

    /// <summary>Shows the primary stat's icon on the button, before its text.</summary>
    public static T WithStatIcon<T>(this T button, PrimaryStat stat) where T : Button
    {
        if (Stat(Of(stat), UiIcons.ButtonSize + 6) is { } texture)
        {
            button.Icon = texture;
        }

        return button;
    }

    private static Texture2D? Load(string? path, int size)
    {
        if (path is null)
        {
            return null;
        }

        if (Cache.TryGetValue((path, size), out var cached))
        {
            return cached;
        }

        var texture = UiIcons.LoadScaled(path, size);
        Cache[(path, size)] = texture;
        return texture;
    }

    private static string MachineFile(WarMachineKind kind) => kind switch
    {
        WarMachineKind.Ballista => "ballista",
        WarMachineKind.Cannon => "cannon",
        WarMachineKind.Catapult => "catapult",
        WarMachineKind.Glaivethrower => "glaivethrower",
        WarMachineKind.HealingTent => "healing_tent",
        WarMachineKind.AmmoCart => "ammo_cart",
        _ => "",
    };

    private static string FileName(HeroStatIcon stat) => stat switch
    {
        HeroStatIcon.Attack => "attack",
        HeroStatIcon.Defense => "defense",
        HeroStatIcon.SpellPower => "spell_power",
        HeroStatIcon.Knowledge => "knowledge",
        HeroStatIcon.Mana => "mana",
        HeroStatIcon.Experience => "experience",
        HeroStatIcon.Movement => "movement",
        HeroStatIcon.Morale => "morale",
        HeroStatIcon.Luck => "luck",
        _ => "",
    };

    private static string FileName(StackStatIcon stat) => stat switch
    {
        StackStatIcon.Damage => "damage",
        StackStatIcon.Health => "health",
        StackStatIcon.Speed => "speed",
        StackStatIcon.Initiative => "initiative",
        StackStatIcon.Shots => "shots",
        StackStatIcon.NativeTerrain => "native_terrain",
        _ => "",
    };
}
