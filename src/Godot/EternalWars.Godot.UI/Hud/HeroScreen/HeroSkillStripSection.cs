using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Events;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.Shared.Events;
using EternalWars.Godot.UI.Widgets;
using Godot;

namespace EternalWars.Godot.UI.Hud.HeroScreen;

/// <summary>
/// The exchange screen's skills (ADR-407): every skill the hero has as a small icon with its pips, its text in the tooltip and the information
/// window (a right click), then the specialty's icon with its text in the tooltip, so a creature or artifact specialty shows who should get what.
/// </summary>
internal sealed class HeroSkillStripSection(IHeroSectionHost panel) : HeroSection(panel)
{
    private const int IconSize = 28;

    public HFlowContainer Row { get; } = new();

    protected override Node Anchor => Row;

    public override void Show(Hero hero)
    {
        Row.ClearChildren();
        Row.AddThemeConstantOverride("h_separation", UiSpacing.Cell);
        Row.AddThemeConstantOverride("v_separation", UiSpacing.Cell);
        Row.AddChild(Specialty(hero));
        var skills = BuiltInSkills.Groups.SelectMany(g => BuiltInSkills.SkillsOf(g.Id)).Where(s => hero.SkillLevelOf(s.Id) > SkillLevel.None).ToList();
        foreach (var skill in skills)
        {
            Row.AddChild(HeroSkillIconsSection.Tile(hero, skill, IconSize));
        }

        if (skills.Count == 0)
        {
            Row.AddChild(new Label { Text = "No skills", ThemeTypeVariation = UiTheme.QuietLabel, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter });
        }
    }

    /// <summary>A level-up or a box teaches skills; artifacts add to them.</summary>
    protected override void Subscribe(RefreshScheduler refresh, IEventSubscriber events) =>
        OnArtifacts(refresh, events)
            .On<HeroLeveledUp>(events)
            .On<PandorasBoxOpened>(events);

    /// <summary>The specialty's icon in a slot frame (its initials until drawn, "—" without one), its text in the tooltip.</summary>
    private Control Specialty(Hero hero)
    {
        var frame = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Stop, CustomMinimumSize = new Vector2(IconSize + 8, IconSize + 8) };
        frame.AddThemeStyleboxOverride("panel", UiFrames.Themed(BevelKind.Slot, 4, tint: UiTheme.TextCaution,
            flat: UiTheme.Box(UiTheme.Face, UiTheme.TextCaution, 4)));
        var text = hero.Specialty?.Describe(State.Spells) ?? "None";
        frame.TooltipText = $"Specialty: {text}";
        frame.SetMeta(AutoInput.LabelMeta, "Specialty");
        frame.AddChild(hero.Specialty is { } specialty && HeroSkillIconsSection.SpecialtyIcon(specialty, IconSize) is { } icon
            ? new TextureRect { Texture = icon, StretchMode = TextureRect.StretchModeEnum.KeepCentered, MouseFilter = Control.MouseFilterEnum.Pass }
            : new Label
            {
                Text = hero.Specialty is null ? "—" : ArtifactLook.Initials(text),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                MouseFilter = Control.MouseFilterEnum.Pass,
            });
        return frame;
    }
}
