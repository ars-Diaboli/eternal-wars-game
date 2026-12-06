using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Info;
using EternalWars.Core.Events;
using EternalWars.Godot.Shared.Controls;
using EternalWars.Godot.Shared.Events;
using EternalWars.Godot.UI.Books;
using EternalWars.Godot.UI.Widgets;
using Godot;

namespace EternalWars.Godot.UI.Hud.HeroScreen;

/// <summary>
/// The hero card's secondary skills (ADR-407, ADR-463): each group the hero has as a whole row of its three skills (<see cref="HeroSkillTable"/>),
/// each a large icon with its level as a Roman numeral on the spell book's gilded rank badge at its corner (ADR-502; brighter when an artifact
/// adds to it), the icons packed close without names; a skill not learned yet is half visible, as an empty artifact place is. The name, the group's points ("Offense 4/10") and the full text are in the tooltip and the
/// information window (a right click).
/// The specialty is the portrait card's (ADR-461).
/// </summary>
internal sealed class HeroSkillIconsSection(IHeroSectionHost panel, int iconSize = HeroSkillIconsSection.IconSize) : HeroSection(panel)
{
    private const int IconSize = 80;

    /// <summary>The table's least height: three groups; more scroll.</summary>
    internal int TableHeight => (3 * (iconSize + 8)) + (2 * UiSpacing.Cell);

    public GridContainer Rows { get; } = new() { Columns = 3 };

    protected override Node Anchor => Rows;

    public override void Show(Hero hero)
    {
        Rows.ClearChildren(detach: true);
        Rows.AddThemeConstantOverride("h_separation", UiSpacing.Cell);
        Rows.AddThemeConstantOverride("v_separation", UiSpacing.Cell);
        foreach (var row in HeroSkillTable.Of(hero))
        {
            foreach (var cell in row.Skills)
            {
                Rows.AddChild(Cell(hero, row, cell, iconSize));
            }
        }
    }

    /// <summary>A skill of a group's row as a tile (also the tavern's sheet, ADR-500).</summary>
    internal static Control Cell(Hero hero, SkillGroupRow row, SkillCell cell, int iconSize = IconSize)
    {
        var skill = cell.Skill;
        var icon = Tile(hero, skill, iconSize);
        // The tile alone (its name only in the tooltip): the group's points join its tooltip, a skill not learned yet is dimmed.
        icon.TooltipText = (cell.Known ? icon.TooltipText : $"{skill.Name}: not learned\n{skill.Description}") + $"\n{row.Group.Name} {row.Points}/{SkillGroup.Points}";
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
        var tile = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Stop, CustomMinimumSize = new Vector2(iconSize + 8, iconSize + 8) };
        tile.TooltipText = $"{skill.Name}: {level} of {skill.MaxLevel}" + (added > 0 ? $" (learned {learned}, +{added} from artifacts)" : "") + $"\n{skill.Description}";
        tile.SetMeta(AutoInput.LabelMeta, skill.Name);

        tile.AddThemeStyleboxOverride("panel", UiFrames.Themed(BevelKind.Slot, 4, flat: UiTheme.Box(UiTheme.Face, UiTheme.Border, 4)));
        tile.AddChild(HeroIcons.Skill(id, iconSize) is { } texture
            ? new TextureRect { Texture = texture, StretchMode = TextureRect.StretchModeEnum.KeepCentered, MouseFilter = Control.MouseFilterEnum.Pass }
            : new Label
            {
                Text = ArtifactLook.Initials(skill.Name), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
                MouseFilter = Control.MouseFilterEnum.Pass,
            });
        if (level > SkillLevel.None)
        {
            tile.AddChild(new SkillLevelBadge((int)level, added > 0, Math.Clamp(iconSize * 0.2f, 9f, 17f)));
        }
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
