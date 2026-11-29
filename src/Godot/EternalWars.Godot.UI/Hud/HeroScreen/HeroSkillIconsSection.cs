using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Info;
using EternalWars.Core.Events;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.Shared.Events;
using EternalWars.Godot.UI.Widgets;
using Godot;

namespace EternalWars.Godot.UI.Hud.HeroScreen;

/// <summary>
/// The new hero screen's skills tab (ADR-407): per group its points ("Might 4/10") and its skills as icons, each with its level as pips, a level an
/// artifact adds in another colour; the full text in the tooltip and the information window (a right click). The specialty follows, with its
/// skill's, spell's or resource's icon.
/// </summary>
internal sealed class HeroSkillIconsSection(IHeroSectionHost panel) : HeroSection(panel)
{
    private const int IconSize = 40;

    public VBoxContainer Rows { get; } = new();

    protected override Node Anchor => Rows;

    public override void Show(Hero hero)
    {
        Rows.ClearChildren();
        Rows.AddThemeConstantOverride("separation", UiSpacing.Row);
        var any = false;
        foreach (var group in BuiltInSkills.Groups)
        {
            // Skills the hero learned, plus ones an artifact adds.
            var skills = BuiltInSkills.SkillsOf(group.Id).Where(s => hero.SkillLevelOf(s.Id) > SkillLevel.None).ToList();
            if (skills.Count == 0)
            {
                continue;
            }

            any = true;
            var points = skills.Sum(s => (int)hero.Skills.Level(s.Id));
            Rows.AddChild(new Label { Text = $"{group.Name} {points}/{SkillGroup.Points}", ThemeTypeVariation = UiTheme.QuietLabel });
            var row = new HFlowContainer();
            row.AddThemeConstantOverride("h_separation", UiSpacing.Gap);
            row.AddThemeConstantOverride("v_separation", UiSpacing.Cell);
            foreach (var skill in skills)
            {
                row.AddChild(Tile(hero, skill));
            }

            Rows.AddChild(row);
        }

        if (!any)
        {
            Rows.AddChild(new Label { Text = "No skills yet.", ThemeTypeVariation = UiTheme.QuietLabel });
        }

        Rows.AddChild(new Label { Text = "Specialty", ThemeTypeVariation = UiTheme.QuietLabel });
        Rows.AddChild(Specialty(hero));
    }

    /// <summary>A level-up or a box teaches skills; artifacts add to them.</summary>
    protected override void Subscribe(RefreshScheduler refresh, IEventSubscriber events) =>
        OnArtifacts(refresh, events)
            .On<HeroLeveledUp>(events)
            .On<PandorasBoxOpened>(events);

    /// <summary>A skill's icon (its initials until drawn) in a slot frame of <paramref name="iconSize"/>, its pips under it.</summary>
    internal static Control Tile(Hero hero, SkillDefinition skill, int iconSize = IconSize)
    {
        var id = skill.Id;
        var level = hero.SkillLevelOf(id);
        var learned = hero.Skills.Level(id);
        var added = (int)level - (int)learned;
        var tile = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Stop };
        tile.AddThemeConstantOverride("separation", 2);
        tile.TooltipText = $"{skill.Name}: {level} of {skill.MaxLevel}" + (added > 0 ? $" (learned {learned}, +{added} from artifacts)" : "") + $"\n{skill.Description}";
        tile.SetMeta(AutoInput.LabelMeta, skill.Name);

        var frame = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Pass, CustomMinimumSize = new Vector2(iconSize + 8, iconSize + 8) };
        frame.AddThemeStyleboxOverride("panel", UiFrames.Themed(BevelKind.Slot, 4, flat: UiTheme.Box(UiTheme.Face, UiTheme.Border, 4)));
        frame.AddChild(HeroIcons.Skill(id, iconSize) is { } texture
            ? new TextureRect { Texture = texture, StretchMode = TextureRect.StretchModeEnum.KeepCentered, MouseFilter = Control.MouseFilterEnum.Pass }
            : new Label
            {
                Text = ArtifactLook.Initials(skill.Name), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
                MouseFilter = Control.MouseFilterEnum.Pass,
            });
        tile.AddChild(frame);
        tile.AddChild(new SkillPips((int)learned, added, (int)skill.MaxLevel) { SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter });
        return tile.WithInfo(detailed => InfoSheets.Skill(id, level, detailed, hero, learned));
    }

    /// <summary>The specialty's icon (its skill's, spell's or resource's) and what it does.</summary>
    private Control Specialty(Hero hero)
    {
        var row = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Stop };
        row.AddThemeConstantOverride("separation", UiSpacing.Gap);
        if (hero.Specialty is not { } specialty)
        {
            row.AddChild(new Label { Text = "None" });
            return row;
        }

        if (SpecialtyIcon(specialty, HeroIcons.SkillSize) is { } icon)
        {
            row.AddChild(new TextureRect
            {
                Texture = icon,
                StretchMode = TextureRect.StretchModeEnum.KeepCentered,
                CustomMinimumSize = new Vector2(HeroIcons.SkillSize, HeroIcons.SkillSize),
                MouseFilter = Control.MouseFilterEnum.Pass,
            });
        }

        var text = specialty.Describe(State.Spells);
        row.AddChild(new Label
        {
            Text = text,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = Control.MouseFilterEnum.Pass,
        });
        row.TooltipText = $"Specialty: {text}";
        return row;
    }

    /// <summary>The specialty's icon: its skill's, spell's or resource's; null for a creature's or one without art.</summary>
    internal static Texture2D? SpecialtyIcon(HeroSpecialty specialty, int size) => specialty.Kind switch
    {
        SpecialtyKind.Skill => HeroIcons.Skill(specialty.Target, size),
        SpecialtyKind.Spell => SpellIcons.Get(specialty.Target, size),
        _ => Enum.TryParse<Core.Domain.Economy.ResourceType>(specialty.Target, ignoreCase: true, out var resource)
            ? ResourceIcons.Get(resource, size)
            : null,
    };
}

/// <summary>A skill's level as pips: the learned levels bright, the levels artifacts add warm, the rest up to the skill's highest as rings.</summary>
internal sealed partial class SkillPips : Control
{
    private const float Radius = 3.5f;
    private const float Step = 10f;
    private readonly int _learned;
    private readonly int _added;
    private readonly int _max;

    public SkillPips(int learned, int added, int max)
    {
        _learned = learned;
        _added = added;
        _max = Math.Max(max, learned + added);
        MouseFilter = MouseFilterEnum.Pass;
        CustomMinimumSize = new Vector2(_max * Step, 2 * Radius + 2);
    }

    public override void _Draw()
    {
        for (var i = 0; i < _max; i++)
        {
            var centre = new Vector2(Step / 2 + i * Step, Size.Y / 2);
            if (i < _learned + _added)
            {
                DrawCircle(centre, Radius + 1, Colors.Black);
                DrawCircle(centre, Radius, i < _learned ? UiTheme.RimBright : UiTheme.TextCaution);
            }
            else
            {
                DrawArc(centre, Radius, 0, Mathf.Tau, 12, UiTheme.RimDim, 1.2f, antialiased: true);
            }
        }
    }
}
