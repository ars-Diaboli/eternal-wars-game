using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Info;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Events;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.Shared.Events;
using EternalWars.Godot.UI.Books;
using EternalWars.Godot.UI.Widgets;
using Godot;

namespace EternalWars.Godot.UI.Hud.HeroScreen;

/// <summary>
/// The hero card's secondary skills (ADR-407, ADR-463): one or two groups of three per row (<see cref="HeroSkillTable"/>),
/// each a large icon with its level as a Roman numeral on the spell book's gilded rank badge at its corner (ADR-502; brighter when an artifact
/// adds to it). A skill not learned yet is dimmed. The heading over the rows stays as it is; focus and hover name a skill and its level on the
/// status bar, with what it does. Its highest level, the group's points and what artifacts add are in the information window (ADR-755, ADR-757).
/// The specialty is the portrait card's (ADR-461).
/// </summary>
internal sealed class HeroSkillIconsSection(IHeroSectionHost panel, int iconSize = HeroSkillIconsSection.IconSize, bool paired = false) : HeroSection(panel)
{
    private const int IconSize = 80;

    private readonly Label _heading = new() { ThemeTypeVariation = UiTheme.QuietLabel, ClipText = true };

    public GridContainer Rows { get; } = new() { Columns = paired ? 2 : 3 };

    protected override Node Anchor => Rows;

    public void AddTo(Container card, int groups)
    {
        card.AddChild(_heading);
        var scroll = HeroScreenPanel.Scrolled("SecondarySkills", Rows);
        if (paired)
        {
            Rows.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
        }

        Rows.AddThemeConstantOverride("h_separation", paired ? UiSpacing.Gap : UiSpacing.Cell);
        Rows.AddThemeConstantOverride("v_separation", UiSpacing.Cell);
        scroll.CustomMinimumSize = UiSizes.Height(groups * (iconSize + 8) + (groups - 1) * UiSpacing.Cell);
        scroll.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        card.AddChild(scroll);
    }

    public override void Show(Hero hero)
    {
        Rows.ClearChildren(detach: true);
        var rows = HeroSkillTable.Of(hero);
        _heading.Text = rows.Count == 0 ? Texts.Key("hero.no-skills") : Texts.Key("hero.skills");
        foreach (var row in rows)
        {
            Container group = Rows;
            if (paired)
            {
                group = new HBoxContainer().WithCellGap();
                Rows.AddChild(group);
            }

            foreach (var cell in row.Skills)
            {
                group.AddChild(Cell(hero, cell, iconSize));
            }
        }
    }

    /// <summary>A skill of a group's row as a tile (also the tavern's sheet, ADR-500).</summary>
    internal static Control Cell(Hero hero, SkillCell cell, int iconSize = IconSize)
    {
        var icon = Tile(hero, cell.Skill, iconSize);
        icon.Modulate = cell.Known ? Colors.White : UiTheme.DimmedDisabled;
        return icon;
    }

    /// <summary>A level-up or a box teaches skills; artifacts add to them.</summary>
    protected override void Subscribe(RefreshScheduler refresh, IEventSubscriber events) =>
        OnArtifacts(refresh, events)
            .On<HeroLeveledUp>(events)
            .On<PandorasBoxOpened>(events);

    /// <summary>A skill's icon (its initials until drawn) in a slot frame of <paramref name="iconSize"/>, its level on a badge at the lower right corner.</summary>
    internal static Control Tile(Hero hero, SkillDefinition skill, int iconSize = IconSize)
    {
        var id = skill.Id;
        var level = hero.SkillLevelOf(id);
        var learned = hero.Skills.Level(id);
        var added = (int)level - (int)learned;
        var tile = new Button
        {
            CustomMinimumSize = UiSizes.Square(iconSize + 8), ThemeTypeVariation = UiTheme.SlotButton,
            Icon = HeroIcons.Skill(id, iconSize), IconAlignment = HorizontalAlignment.Center,
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
        };
        tile.TooltipText = skill.Description;
        var label = $"{Texts.Shown(skill.Name)} · {(level > SkillLevel.None ? level.Name() : Texts.Line("hero.not-learned"))}";
        tile.SetMeta(UiIcons.StatusLabelMeta, label);
        tile.AccessibilityName = label;
        tile.SetMeta(AutoInput.LabelMeta, skill.Name);

        if (tile.Icon is null)
        {
            tile.Text = ArtifactLook.Initials(Texts.Shown(skill.Name));
        }
        if (level > SkillLevel.None)
        {
            var badge = new SkillLevelBadge((int)level, added > 0, Math.Clamp(iconSize * 0.2f, 9f, 17f));
            tile.AddChild(badge);
            badge.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        }
        tile.Pressed += () => InfoWindowExtensions.Inspect(tile);
        return tile.WithInfo(detailed => InfoSheets.Skill(id, level, detailed, hero, learned));
    }
}

/// <summary>
/// A skill's level over its tile (ADR-502): the spell book's rank badge with the level's numeral (I … IV) inside the tile's lower right corner, the
/// numeral warm when an artifact adds to the level, as the spell book shows a spell's rank.
/// </summary>
internal sealed partial class SkillLevelBadge : Control
{
    private readonly int _level;
    private readonly bool _raised;
    private readonly float _radius;

    public SkillLevelBadge(int level, bool raised, float radius)
    {
        _level = level;
        _raised = raised;
        _radius = radius;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    // Wholly inside the tile (its art reaches 22/17 of the radius from the centre; the tile's 4 px frame takes 2 of it), so the next tile in the
    // row, drawn after it, does not cover its right half.
    public override void _Draw() =>
        SpellCell.DrawRankBadge(this, Size - (Vector2.One * ((_radius * 22 / 17) - 2)), _level, disabled: false,
            _raised ? UiTheme.TextCaution : SpellBookArt.Gold.Lightened(_level >= 3 ? 0.25f : 0f), _radius);
}
