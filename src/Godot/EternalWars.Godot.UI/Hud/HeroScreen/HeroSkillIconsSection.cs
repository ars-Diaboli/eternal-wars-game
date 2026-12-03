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
/// The hero card's secondary skills (ADR-407, ADR-463): each group the hero has as a whole row of its three skills (<see cref="HeroSkillTable"/>),
/// each an icon with its level as pips, a level an artifact adds in another colour, and its name; a skill not learned yet is half visible, as an
/// empty artifact place is. The group's points ("Offense 4/10") and the full text are in the tooltip and the information window (a right click).
/// The specialty is the portrait card's (ADR-461).
/// </summary>
internal sealed class HeroSkillIconsSection(IHeroSectionHost panel) : HeroSection(panel)
{
    private const int IconSize = 40;

    private const int CellHeight = IconSize + 8 + 2 + 9;

    /// <summary>The table's least height: three groups; more scroll.</summary>
    internal const int TableHeight = 3 * CellHeight + 2 * UiSpacing.Row;

    public GridContainer Rows { get; } = new() { Columns = 3 };

    protected override Node Anchor => Rows;

    public override void Show(Hero hero)
    {
        Rows.ClearChildren(detach: true);
        Rows.AddThemeConstantOverride("h_separation", UiSpacing.Cell);
        Rows.AddThemeConstantOverride("v_separation", UiSpacing.Row);
        foreach (var row in HeroSkillTable.Of(hero))
        {
            foreach (var cell in row.Skills)
            {
                Rows.AddChild(Cell(hero, row, cell));
            }
        }
    }

    private static Control Cell(Hero hero, SkillGroupRow row, SkillCell cell)
    {
        var skill = cell.Skill;
        var icon = Tile(hero, skill);
        var box = new HBoxContainer
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            TooltipText = (cell.Known ? icon.TooltipText : $"{skill.Name}: not learned\n{skill.Description}") + $"\n{row.Group.Name} {row.Points}/{SkillGroup.Points}",
            MouseFilter = Control.MouseFilterEnum.Stop,
            Modulate = cell.Known ? Colors.White : UiTheme.DimmedDisabled,
        };
        box.SetMeta(AutoInput.LabelMeta, skill.Name);
        box.AddThemeConstantOverride("separation", UiSpacing.Cell);
        box.AddChild(icon);
        var name = new Label
        {
            Text = skill.Name,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        name.AddThemeFontSizeOverride("font_size", UiFonts.SmallSize);
        box.AddChild(name);
        return box.WithInfo(detailed => InfoSheets.Skill(skill.Id, cell.Level, detailed, hero, cell.Learned));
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
