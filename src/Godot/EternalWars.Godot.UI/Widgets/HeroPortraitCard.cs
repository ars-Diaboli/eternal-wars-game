using System.Globalization;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Godot.Shared.Map;
using EternalWars.Godot.UI.Hud;
using Godot;

namespace EternalWars.Godot.UI.Widgets;

/// <summary>
/// A hero's portrait card (ADR-407) for the hero and exchange screens: the portrait framed in the owner's colour (the lettered placeholder while
/// it has none); the four primary stats as icon and number; three thin bars with their numbers, experience gold, mana blue and movement left
/// today green, as on the map's hero card (ADR-309); morale, luck and scouting with signed values; and, while level-ups wait, a line with Open.
/// Each number's tooltip lists where it comes from (<see cref="HeroStatSources"/>). The hero screen's card is large; the exchange screen's
/// (<c>compact</c>) is a smaller portrait with the name, the stats in one row and the bars beside it; it has no Open, as the exchange is the
/// question that waits, and <see cref="Mirror"/> puts its portrait on the right for the exchange's right-hand hero.
/// </summary>
public partial class HeroPortraitCard : BoxContainer
{
    private const int LargePortrait = 160;
    private const int SmallPortrait = 84;

    private readonly bool _compact;
    private readonly PanelContainer _frame = new();
    private readonly TextureRect _portrait = new()
    {
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
        MouseFilter = MouseFilterEnum.Pass,
    };

    private readonly Label? _name; // the compact card's: the hero screen's title names the hero
    private readonly BoxContainer _stats = new();
    private readonly GridContainer _bars = new() { Columns = 3 };
    private readonly HFlowContainer _spirits = new();
    private readonly HBoxContainer _levelUps = new();
    private readonly Label _levelUpText = new();
    private readonly Button _open = new Button { Text = "Open", TooltipText = "Choose the skills of the levels gained" }.WithIcon(UiIcon.LevelUpOpen, keepText: true);
    private HeroId? _hero;

    /// <param name="compact">The exchange screen's smaller card; else the hero screen's.</param>
    public HeroPortraitCard(bool compact = false)
    {
        _compact = compact;
        Vertical = !compact;
        AddThemeConstantOverride("separation", UiSpacing.Gap);
        var side = compact ? SmallPortrait : LargePortrait;
        _portrait.CustomMinimumSize = new Vector2(side, side);
        _frame.AddChild(_portrait);
        _frame.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        _frame.SizeFlagsVertical = SizeFlags.ShrinkBegin;

        _stats.Vertical = !compact; // a column beside the large portrait, a row in the compact card
        _stats.AddThemeConstantOverride("separation", compact ? UiSpacing.Gap : UiSpacing.Cell);
        _spirits.AddThemeConstantOverride("h_separation", UiSpacing.Gap);

        _bars.AddThemeConstantOverride("h_separation", UiSpacing.Gap);
        _open.Pressed += () =>
        {
            if (_hero is { } hero)
            {
                LevelUpRequested?.Invoke(hero);
            }
        };
        _levelUps.AddChild(_levelUpText);
        _open.Visible = !compact;
        _levelUps.AddChild(_open);

        if (compact)
        {
            // [portrait] name / stats / bars / morale, luck, scouting
            var lines = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
            lines.AddThemeConstantOverride("separation", UiSpacing.Cell);
            _name = new Label { ClipText = true };
            _name.AddThemeFontSizeOverride("font_size", UiFonts.EmphasisSize);
            lines.AddChild(_name);
            lines.AddChild(_stats);
            lines.AddChild(_bars);
            lines.AddChild(_spirits);
            lines.AddChild(_levelUps);
            AddChild(_frame);
            AddChild(lines);
        }
        else
        {
            // [portrait] beside the stats in a column; the bars, morale, luck and scouting, and the level-ups under them.
            var top = new HBoxContainer();
            top.AddThemeConstantOverride("separation", UiSpacing.Gap);
            top.AddChild(_frame);
            _stats.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            top.AddChild(_stats);
            AddChild(top);
            AddChild(_bars);
            AddChild(_spirits);
            AddChild(_levelUps);
        }
    }

    /// <summary>The compact card's portrait on the right and its name right-aligned, facing the card on the left (the exchange's other hero).</summary>
    public void Mirror()
    {
        MoveChild(_frame, -1);
        _name?.HorizontalAlignment = HorizontalAlignment.Right;
    }

    /// <summary>Open was pressed on the level-ups line: the screen asks the hero's level-up question.</summary>
    public event Action<HeroId>? LevelUpRequested;

    /// <summary>The hero shown, or null before the first <see cref="Show"/>.</summary>
    public HeroId? Hero => _hero;

    /// <summary>Shows <paramref name="hero"/> as it stands in <paramref name="state"/>.</summary>
    public void Show(GameState state, Hero hero)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(hero);
        _hero = hero.Id;
        var side = _compact ? SmallPortrait : LargePortrait;
        _portrait.Texture = HeroIcons.PortraitOrPlaceholder(hero.PortraitHero, hero.Name, side);
        _portrait.TooltipText = hero.Name;
        var colour = Palette.ForPlayer(state, hero.Owner);
        _frame.AddThemeStyleboxOverride("panel", UiFrames.Themed(BevelKind.Slot, 3, tint: colour, flat: UiTheme.Box(UiTheme.Face, colour, 3, 3)));
        if (_name is not null)
        {
            _name.Text = $"{hero.Name}, {hero.Class} {hero.Level}";
        }

        Clear(_stats);
        _stats.AddChild(Stat(state, hero, HeroStat.Attack, HeroStatIcon.Attack, "Attack", hero.TotalAttack.ToString(CultureInfo.InvariantCulture)));
        _stats.AddChild(Stat(state, hero, HeroStat.Defense, HeroStatIcon.Defense, "Defense", hero.TotalDefense.ToString(CultureInfo.InvariantCulture)));
        _stats.AddChild(Stat(state, hero, HeroStat.SpellPower, HeroStatIcon.SpellPower, "Spell Power", hero.TotalSpellPower.ToString(CultureInfo.InvariantCulture)));
        _stats.AddChild(Stat(state, hero, HeroStat.Knowledge, HeroStatIcon.Knowledge, "Knowledge", hero.TotalKnowledge.ToString(CultureInfo.InvariantCulture)));
        Clear(_bars);
        var experience = HeroCard.ExperienceOf(hero);
        Bar("XP", GaugeBar.Experience, experience, Number(hero.Experience),
            hero.PendingLevelUps > 0 ? $"Experience {Number(hero.Experience)}: level-ups wait"
            : ExperienceTable.For(hero.Level + 1) <= ExperienceTable.For(hero.Level) ? $"Experience {Number(hero.Experience)}: the highest level"
            : $"Experience {Number(hero.Experience)}: {Number(experience.Max - experience.Value)} to level {hero.Level + 1}");
        Bar("Mana", GaugeBar.Mana, new Gauge(hero.Mana, hero.MaxMana), $"{hero.Mana}/{hero.MaxMana}", $"Mana {hero.Mana} of {hero.MaxMana}");
        Bar("Move", GaugeBar.Movement, new Gauge(hero.MovementPoints, hero.MaxMovementPoints), $"{Number(hero.MovementPoints)}/{Number(hero.MaxMovementPoints)}",
            $"Movement left today {Number(hero.MovementPoints)} of {Number(hero.MaxMovementPoints)}\n{Sources(state, hero, HeroStat.Movement, "A day's movement")}");

        Clear(_spirits);
        _spirits.AddChild(Stat(state, hero, HeroStat.Morale, HeroStatIcon.Morale, "Morale", HeroCard.Signed(hero.TotalMorale)));
        _spirits.AddChild(Stat(state, hero, HeroStat.Luck, HeroStatIcon.Luck, "Luck", HeroCard.Signed(hero.TotalLuck)));
        // Scouting with the Scouting skill's icon (it has no stat icon of its own); the word where the icon is missing.
        var radius = new Label { Text = hero.ScoutingRadius.ToString(CultureInfo.InvariantCulture), VerticalAlignment = VerticalAlignment.Center };
        var scouting = HeroIcons.Skill(ScoutingIcon, HeroIcons.StatSize) is null
            ? new Label { Text = $"Scouting {hero.ScoutingRadius}" }
            : HeroIcons.WithSkillIcon(ScoutingIcon, radius, HeroIcons.StatSize);
        scouting.MouseFilter = MouseFilterEnum.Pass;
        scouting.TooltipText = Sources(state, hero, HeroStat.Scouting, "Scouting");
        _spirits.AddChild(scouting);

        _levelUps.Visible = hero.PendingLevelUps > 0;
        _levelUpText.Text = hero.PendingLevelUps == 1 ? "A level-up waits" : $"{hero.PendingLevelUps} level-ups wait";
    }

    /// <summary>The Scouting skill, whose icon stands for the scouting radius.</summary>
    private const string ScoutingIcon = "pathfinding.scouting";

    /// <summary>A stat's icon and number, its tooltip the stat's sources.</summary>
    private static Control Stat(GameState state, Hero hero, HeroStat stat, HeroStatIcon icon, string name, string value)
    {
        var badge = HeroIcons.StatBadge(icon, name, value);
        badge.MouseFilter = MouseFilterEnum.Pass;
        badge.TooltipText = Sources(state, hero, stat, name);
        return badge;
    }

    /// <summary>"Attack 12" then a line per source: "2 Base", "+3 Levels and visits", "+2 Helm of …".</summary>
    private static string Sources(GameState state, Hero hero, HeroStat stat, string name)
    {
        var lines = HeroStatSources.Of(state, hero, stat);
        var text = new List<string> { $"{name} {HeroStatSources.Total(lines).ToString(CultureInfo.InvariantCulture)}" };
        text.AddRange(lines.Select((line, i) => $"{(i == 0 ? line.Amount.ToString(CultureInfo.InvariantCulture) : HeroCard.Signed(line.Amount))} {line.Source}"));
        return string.Join('\n', text);
    }

    /// <summary>A bar's row: its name, the bar lying, filled from the left, and its number.</summary>
    private void Bar(string name, Color colour, Gauge gauge, string number, string tooltip)
    {
        var caption = new Label { Text = name, ThemeTypeVariation = UiTheme.QuietLabel, MouseFilter = MouseFilterEnum.Pass, TooltipText = tooltip };
        var bar = new GaugeBar
        {
            Colour = colour,
            Upright = false,
            Gauge = gauge,
            CustomMinimumSize = UiSizes.Size(_compact ? 90 : 140, 8),
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
            MouseFilter = MouseFilterEnum.Pass,
            TooltipText = tooltip,
        };
        var value = new Label { Text = number, MouseFilter = MouseFilterEnum.Pass, TooltipText = tooltip };
        _bars.AddChild(caption);
        _bars.AddChild(bar);
        _bars.AddChild(value);
    }

    /// <summary>A number with a thin space between thousands: "41 200".</summary>
    private static string Number(int value) => value.ToString("#,0", CultureInfo.InvariantCulture).Replace(",", " ", StringComparison.Ordinal);

    private static void Clear(Node node)
    {
        foreach (var child in node.GetChildren())
        {
            node.RemoveChild(child);
            child.QueueFree();
        }
    }
}
