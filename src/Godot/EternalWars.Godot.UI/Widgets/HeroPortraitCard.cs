using System.Globalization;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Info;
using EternalWars.Godot.Shared.Map;
using EternalWars.Godot.UI.Hud;
using Godot;

namespace EternalWars.Godot.UI.Widgets;

/// <summary>
/// A hero's portrait card (ADR-407) for the hero and exchange screens. Each number's tooltip lists where it comes from (<see cref="HeroStatSources"/>).
/// <list type="bullet">
/// <item>The hero screen's card (ADR-461): the portrait framed in the owner's colour (the lettered placeholder while it has none), beside it the
/// four primary stats as icons in a row with their values under them, and morale, luck and scouting in a second row. The preferred creature and
/// specialty tiles sit side by side below the portrait. Under them are the experience, mana and movement bars, each after its icon with its numbers inside it
/// ("0/1000"); and, while level-ups wait, a line with Open.</item>
/// <item>The exchange screen's (<c>compact</c>): a smaller portrait with the name, the stats in one row (icon and number), the same bars and morale,
/// luck and scouting; it has no Open, as the exchange is the question that waits, and <see cref="Mirror"/> puts its portrait on the right for the
/// exchange's right-hand hero.</item>
/// </list>
/// </summary>
public partial class HeroPortraitCard : BoxContainer
{
    private const int LargePortrait = 160;
    private const int SmallPortrait = 84;
    private const int LargeStatIcon = 36;
    private const int BarIcon = 24;
    private const int CreatureSize = 64;

    /// <summary>The Scouting skill, whose icon stands for the scouting radius.</summary>
    private const string ScoutingIcon = "pathfinding.scouting";

    private readonly bool _compact;
    private readonly PanelContainer _frame = new();
    private readonly TextureRect _portrait = new()
    {
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
        MouseFilter = MouseFilterEnum.Pass,
    };

    private readonly Label? _name; // the compact card's: the hero screen's title names the hero
    private readonly HBoxContainer? _beside; // the preferred creature and specialty side by side below the portrait
    private readonly BoxContainer _stats = new();
    private readonly BoxContainer _spirits = new();
    private readonly GridContainer _bars = new() { Columns = 2 };
    private readonly HBoxContainer _levelUps = new();
    private readonly Label _levelUpText = new();
    private readonly Button _open = new Button { Text = "Open", TooltipText = "Choose the skills of the levels gained" }.WithIcon(UiIcon.LevelUpOpen, keepText: true);
    private HeroId? _hero;

    internal VBoxContainer? Header { get; }

    /// <param name="compact">The exchange screen's smaller card; else the hero screen's.</param>
    public HeroPortraitCard(bool compact = false)
    {
        _compact = compact;
        Vertical = !compact;
        AddThemeConstantOverride("separation", UiSpacing.Gap);
        var side = compact ? SmallPortrait : LargePortrait;
        _portrait.CustomMinimumSize = UiSizes.Square(side);
        _frame.AddChild(_portrait);
        _frame.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        _frame.SizeFlagsVertical = SizeFlags.ShrinkBegin;

        _stats.AddThemeConstantOverride("separation", compact ? UiSpacing.Gap : UiSpacing.Cell);
        _spirits.AddThemeConstantOverride("separation", compact ? UiSpacing.Gap : UiSpacing.Cell);
        _bars.AddThemeConstantOverride("h_separation", UiSpacing.Gap);
        _bars.AddThemeConstantOverride("v_separation", UiSpacing.Cell);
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
            var top = new HBoxContainer();
            top.AddThemeConstantOverride("separation", UiSpacing.Gap);
            var portraitColumn = new VBoxContainer();
            portraitColumn.AddThemeConstantOverride("separation", UiSpacing.Gap);
            portraitColumn.AddChild(_frame);
            _beside = new HBoxContainer();
            _beside.AddThemeConstantOverride("separation", UiSpacing.Cell);
            portraitColumn.AddChild(_beside);
            top.AddChild(portraitColumn);

            var details = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
            details.AddThemeConstantOverride("separation", UiSpacing.Gap);
            Header = new VBoxContainer();
            Header.AddThemeConstantOverride("separation", UiSpacing.Cell);
            details.AddChild(Header);
            details.AddChild(_stats);
            details.AddChild(_spirits);
            top.AddChild(details);
            AddChild(top);

            AddChild(_bars);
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

        if (_beside is not null)
        {
            ShowBeside(state, hero);
        }

        Clear(_stats);
        _stats.AddChild(Stat(state, hero, HeroStat.Attack, HeroStatIcon.Attack, "Attack", hero.TotalAttack.ToString(CultureInfo.InvariantCulture)));
        _stats.AddChild(Stat(state, hero, HeroStat.Defense, HeroStatIcon.Defense, "Defense", hero.TotalDefense.ToString(CultureInfo.InvariantCulture)));
        _stats.AddChild(Stat(state, hero, HeroStat.SpellPower, HeroStatIcon.SpellPower, "Spell Power", hero.TotalSpellPower.ToString(CultureInfo.InvariantCulture)));
        _stats.AddChild(Stat(state, hero, HeroStat.Knowledge, HeroStatIcon.Knowledge, "Knowledge", hero.TotalKnowledge.ToString(CultureInfo.InvariantCulture)));

        Clear(_bars);
        var next = HeroCard.ExperienceToNext(hero);
        Bar(HeroStatIcon.Experience, "XP", GaugeBar.Experience, next ?? new Gauge(1, 1),
            next is { } gauge ? $"{Number(gauge.Value)}/{Number(gauge.Max)}" : Number(hero.Experience),
            hero.PendingLevelUps > 0 ? $"Experience {Number(hero.Experience)}: level-ups wait"
            : next is { } to ? $"Experience {Number(hero.Experience)}: {Number(to.Max - to.Value)} to level {hero.Level + 1}"
            : $"Experience {Number(hero.Experience)}: the highest level");
        Bar(HeroStatIcon.Mana, "Mana", GaugeBar.Mana, new Gauge(hero.Mana, hero.MaxMana), $"{hero.Mana}/{hero.MaxMana}", $"Mana {hero.Mana} of {hero.MaxMana}");
        Bar(HeroStatIcon.Movement, "Move", GaugeBar.Movement, new Gauge(hero.MovementPoints, hero.MaxMovementPoints),
            $"{Number(hero.MovementPoints)}/{Number(hero.MaxMovementPoints)}",
            $"Movement left today {Number(hero.MovementPoints)} of {Number(hero.MaxMovementPoints)}\n{Sources(state, hero, HeroStat.Movement, "A day's movement")}");

        Clear(_spirits);
        _spirits.AddChild(Stat(state, hero, HeroStat.Morale, HeroStatIcon.Morale, "Morale", HeroCard.Signed(hero.TotalMorale)));
        _spirits.AddChild(Stat(state, hero, HeroStat.Luck, HeroStatIcon.Luck, "Luck", HeroCard.Signed(hero.TotalLuck)));
        _spirits.AddChild(Scouting(state, hero));

        _levelUps.Visible = hero.PendingLevelUps > 0;
        _levelUpText.Text = hero.PendingLevelUps == 1 ? "A level-up waits" : $"{hero.PendingLevelUps} level-ups wait";
    }

    /// <summary>
    /// Shows the preferred creature and specialty side by side, with descriptions in the status bar and right-click windows.
    /// </summary>
    private void ShowBeside(GameState state, Hero hero)
    {
        var tiles = _beside!;
        Clear(tiles);
        if (HeroCard.Preferred(state, hero) is { } preferred)
        {
            var name = state.Creatures.Get(preferred.Creature).Name;
            var icon = CreatureIcons.Get(preferred.Creature.Value, CreatureSize);
            var tile = PortraitTile(icon, preferred.Text);
            tile.SetMeta(Shared.Controls.AutoInput.LabelMeta, $"Preferred {name}");
            if (icon is null)
            {
                tile.AddChild(new Label
                {
                    Text = name, AutowrapMode = TextServer.AutowrapMode.WordSmart, HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center, MouseFilter = MouseFilterEnum.Pass,
                });
            }

            var creature = preferred.Creature;
            tiles.AddChild(tile.WithInfo(detailed => InfoSheets.Creature(state, creature, detailed)));
        }

        if (hero.Specialty is { } specialty)
        {
            var text = specialty.Describe(state.Spells);
            var icon = HeroIcons.Specialty(specialty, CreatureSize) ?? UiIcons.Get(UiIcon.Help, CreatureSize);
            var tile = PortraitTile(icon, "");
            tile.SetMeta(UiIcons.StatusLabelMeta, "Specialty");
            tile.SetMeta(UiIcons.StatusDetailMeta, text);
            tile.SetMeta(Shared.Controls.AutoInput.LabelMeta, "Specialty");
            tiles.AddChild(tile.WithInfo(_ => new InfoSheet(hero.Name, "Specialty", [text])));
        }

        tiles.Visible = tiles.GetChildCount() > 0;
    }

    private static PanelContainer PortraitTile(Texture2D? icon, string tooltip)
    {
        var tile = new PanelContainer
        {
            CustomMinimumSize = UiSizes.Square(CreatureSize + 8),
            MouseFilter = MouseFilterEnum.Stop,
            TooltipText = tooltip,
        };
        tile.AddThemeStyleboxOverride("panel", UiFrames.Themed(BevelKind.Slot, 4, flat: UiTheme.Box(UiTheme.Face, UiTheme.Border, 4)));
        if (icon is not null)
        {
            tile.AddChild(new TextureRect
            {
                Texture = icon,
                StretchMode = TextureRect.StretchModeEnum.KeepCentered,
                MouseFilter = MouseFilterEnum.Pass,
            });
        }

        return tile;
    }

    /// <summary>
    /// A stat's icon and number, its tooltip the stat's sources: on the hero screen's card the icon above the number (ADR-461), on the compact
    /// card the number after it.
    /// </summary>
    private Control Stat(GameState state, Hero hero, HeroStat stat, HeroStatIcon icon, string name, string value)
    {
        var tooltip = Sources(state, hero, stat, name);
        if (_compact)
        {
            var badge = HeroIcons.StatBadge(icon, name, value);
            badge.MouseFilter = MouseFilterEnum.Pass;
            badge.TooltipText = tooltip;
            return badge;
        }

        return Upright(HeroIcons.Stat(icon, LargeStatIcon), name, value, tooltip);
    }

    /// <summary>The scouting radius with the Scouting skill's icon (it has no stat icon of its own); the word where the icon is missing.</summary>
    private Control Scouting(GameState state, Hero hero)
    {
        var value = hero.ScoutingRadius.ToString(CultureInfo.InvariantCulture);
        var tooltip = Sources(state, hero, HeroStat.Scouting, "Scouting");
        if (!_compact)
        {
            return Upright(HeroIcons.Skill(ScoutingIcon, LargeStatIcon), "Scouting", value, tooltip);
        }

        var radius = new Label { Text = value, VerticalAlignment = VerticalAlignment.Center };
        var scouting = HeroIcons.Skill(ScoutingIcon, HeroIcons.StatSize) is null
            ? new Label { Text = $"Scouting {value}" }
            : HeroIcons.WithSkillIcon(ScoutingIcon, radius, HeroIcons.StatSize);
        scouting.MouseFilter = MouseFilterEnum.Pass;
        scouting.TooltipText = tooltip;
        return scouting;
    }

    /// <summary>The hero screen's stat: its icon (the name where it is missing) over its value, both centred, sharing the row's width.</summary>
    private static Control Upright(Texture2D? icon, string name, string value, string tooltip)
    {
        var column = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Stop, TooltipText = tooltip };
        column.AddThemeConstantOverride("separation", 2);
        column.SetMeta(Shared.Controls.AutoInput.LabelMeta, name);
        column.AddChild(icon is null
            ? new Label { Text = name, HorizontalAlignment = HorizontalAlignment.Center, ThemeTypeVariation = UiTheme.QuietLabel, MouseFilter = MouseFilterEnum.Pass }
            : new TextureRect
            {
                Texture = icon,
                StretchMode = TextureRect.StretchModeEnum.KeepCentered,
                CustomMinimumSize = UiSizes.Square(LargeStatIcon),
                MouseFilter = MouseFilterEnum.Pass,
            });
        var number = new Label { Text = value, HorizontalAlignment = HorizontalAlignment.Center, MouseFilter = MouseFilterEnum.Pass };
        number.AddThemeFontSizeOverride("font_size", UiFonts.EmphasisSize);
        column.AddChild(number);
        return column;
    }

    /// <summary>"Attack 12" then a line per source: "2 Base", "+3 Levels and visits", "+2 Helm of …".</summary>
    private static string Sources(GameState state, Hero hero, HeroStat stat, string name)
    {
        var lines = HeroStatSources.Of(state, hero, stat);
        var text = new List<string> { $"{name} {HeroStatSources.Total(lines).ToString(CultureInfo.InvariantCulture)}" };
        text.AddRange(lines.Select((line, i) => $"{(i == 0 ? line.Amount.ToString(CultureInfo.InvariantCulture) : HeroCard.Signed(line.Amount))} {line.Source}"));
        return string.Join('\n', text);
    }

    /// <summary>
    /// A bar's row (ADR-461): its icon (its short name where the icon is missing), then the bar lying, filled from the left, with its numbers
    /// inside it ("0/1000").
    /// </summary>
    private void Bar(HeroStatIcon icon, string name, Color colour, Gauge gauge, string number, string tooltip)
    {
        var size = _compact ? HeroIcons.StatSize - 6 : BarIcon;
        _bars.AddChild(HeroIcons.Stat(icon, size) is { } texture
            ? new TextureRect
            {
                Texture = texture,
                StretchMode = TextureRect.StretchModeEnum.KeepCentered,
                CustomMinimumSize = UiSizes.Square(size),
                MouseFilter = MouseFilterEnum.Pass,
                TooltipText = tooltip,
            }
            : new Label { Text = name, ThemeTypeVariation = UiTheme.QuietLabel, MouseFilter = MouseFilterEnum.Pass, TooltipText = tooltip });

        // The bar and its numbers stacked in one box: the numbers centred over the fill, outlined so they read on it.
        var box = new MarginContainer
        {
            CustomMinimumSize = UiSizes.Size(_compact ? 90 : 140, _compact ? 18 : 26),
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
            MouseFilter = MouseFilterEnum.Pass,
            TooltipText = tooltip,
        };
        box.AddChild(new GaugeBar { Colour = colour, Upright = false, Gauge = gauge, MouseFilter = MouseFilterEnum.Ignore });
        var value = new Label
        {
            Text = number,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        if (_compact)
        {
            value.AddThemeFontSizeOverride("font_size", UiFonts.SmallSize);
        }

        SlotOverlay.Outline(value);
        box.AddChild(value);
        _bars.AddChild(box);
    }

    /// <summary>A number with a thin space between thousands: "41 200".</summary>
    private static string Number(int value) => value.ToString("#,0", CultureInfo.InvariantCulture).Replace(",", " ", StringComparison.Ordinal);

    private static void Clear(Node node)
    {
        foreach (var child in node.GetChildren())
        {
            node.RemoveChild(child);
            child.QueueFree();
        }
    }
}
