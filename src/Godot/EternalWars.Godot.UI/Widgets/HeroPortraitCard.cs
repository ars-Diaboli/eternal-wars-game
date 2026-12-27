using System.Globalization;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Info;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Godot.Shared.Map;
using EternalWars.Godot.UI.Hud;
using Godot;

namespace EternalWars.Godot.UI.Widgets;

/// <summary>
/// A hero's portrait card (ADR-407, ADR-461) for the hero screen, the exchange screen (a smaller portrait, ADR-503) and the tavern's sheet
/// (ADR-500): the portrait framed in the owner's colour (the lettered placeholder while it has none), beside it the four primary stats as icons
/// in a row with their values under them, and morale, luck and scouting in a second row. On the hero screen the crest, preferred creature
/// and specialty sit below the portrait. Under them are the experience, mana and movement bars, each after its icon with its numbers
/// inside it ("0/1000"); and, while level-ups wait, a line with Open (none on the exchange screen, as the exchange is the question that waits).
/// Each number's tooltip lists where it comes from (<see cref="HeroStatSources"/>).
/// The tavern's prospect card (ADR-508) has no portrait (the offers show it), no morale, luck or scouting and no bars: under the stats the
/// experience, mana and movement as icons over their numbers, with its traits placed separately by the Tavern.
/// </summary>
public partial class HeroPortraitCard : BoxContainer
{
    private const int LargePortrait = 160;
    private const int LargeStatIcon = 36;
    private const int HeroSpiritIcon = 32;
    private const int BarIcon = 24;
    private const int CreatureSize = 64;

    private readonly int _side; // the portrait's side
    private readonly bool _prospect; // the tavern's card: no portrait, the gauges as stats (ADR-508)
    private readonly int _tileIcon; // the preferred creature's and specialty's icons, two tiles as wide as the portrait
    private readonly PanelContainer _frame = new();
    private readonly TextureRect _portrait = new()
    {
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
        MouseFilter = MouseFilterEnum.Pass,
    };

    private readonly HBoxContainer _beside = new(); // the preferred creature and specialty side by side below the portrait
    private readonly BoxContainer _stats = new();
    private readonly BoxContainer _spirits = new();
    private readonly int _spiritSize;
    private readonly GridContainer _bars = new() { Columns = 2 };
    private readonly HBoxContainer _levelUps = new();
    private readonly Label _levelUpText = new();
    private readonly Button _open = new Button { Text = Texts.Key("widget.hero-portrait-card.open") }.WithIcon(UiIcon.LevelUpOpen, keepText: true);
    private HeroId? _hero;

    internal VBoxContainer Header { get; } = new();
    internal HBoxContainer? TraitRow { get; }

    /// <param name="portrait">The portrait's side (the exchange screen's card is smaller); null: the hero screen's.</param>
    /// <param name="opensLevelUps">Whether waiting level-ups show Open (not on the exchange screen).</param>
    /// <param name="prospect">The tavern's card (ADR-508): no portrait, the experience, mana and movement as stats, with separate trait tiles.</param>
    /// <param name="traitRow">Optional destination for a prospect's creature, specialty and spell.</param>
    public HeroPortraitCard(int? portrait = null, bool opensLevelUps = true, bool prospect = false, Control? traitRow = null)
    {
        Vertical = true;
        AddThemeConstantOverride("separation", UiSpacing.Gap);
        _prospect = prospect;
        var side = _side = portrait ?? LargePortrait;
        _tileIcon = prospect || side >= LargePortrait ? CreatureSize : Math.Max(24, ((side - UiSpacing.Cell) / 2) - 8);
        _portrait.CustomMinimumSize = UiSizes.Square(side);
        _frame.AddChild(_portrait);
        _frame.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        _frame.SizeFlagsVertical = SizeFlags.ShrinkBegin;

        _stats.AddThemeConstantOverride("separation", UiSpacing.Cell);
        var heroScreen = !prospect && portrait is null;
        _spiritSize = heroScreen ? HeroSpiritIcon : LargeStatIcon;
        _spirits.AddThemeConstantOverride("separation", UiSpacing.Cell);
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
        _open.Visible = opensLevelUps;
        _levelUps.AddChild(_open);
        _beside.AddThemeConstantOverride("separation", UiSpacing.Cell);
        Header.AddThemeConstantOverride("separation", UiSpacing.Cell);

        if (prospect)
        {
            // The header, the stats, the gauges as stats, then the preferred creature and specialty; no portrait, bars or level-ups. Close
            // together, so the tavern's sheet fits its window (ADR-512).
            AddThemeConstantOverride("separation", UiSpacing.Cell);
            AddChild(Header);
            AddChild(_stats);
            AddChild(_spirits);
            (traitRow ?? this).AddChild(_beside);

            // The parts a prospect never shows stay the card's own, hidden: a node that never enters the tree is never freed.
            var unshown = new Control { Visible = false, MouseFilter = MouseFilterEnum.Ignore };
            unshown.AddChild(_frame);
            unshown.AddChild(_bars);
            unshown.AddChild(_levelUps);
            AddChild(unshown);
            return;
        }

        var top = new HBoxContainer();
        top.AddThemeConstantOverride("separation", UiSpacing.Gap);
        var details = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        details.AddThemeConstantOverride("separation", side >= LargePortrait ? UiSpacing.Cell : UiSpacing.Gap);
        details.AddChild(Header);
        details.AddChild(_stats);
        if (heroScreen)
        {
            top.AddChild(_frame);
            details.Alignment = AlignmentMode.Center;
            top.AddChild(details);
            AddChild(top);

            var lower = new HBoxContainer().WithCellGap();
            TraitRow = new HBoxContainer().WithCellGap();
            TraitRow.AddChild(_beside);
            lower.AddChild(TraitRow);
            _spirits.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            _spirits.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            lower.AddChild(_spirits);
            AddChild(lower);
        }
        else
        {
            var portraitColumn = new VBoxContainer();
            portraitColumn.AddThemeConstantOverride("separation", UiSpacing.Gap);
            portraitColumn.AddChild(_frame);
            portraitColumn.AddChild(_beside);
            top.AddChild(portraitColumn);
            details.AddChild(_spirits);
            top.AddChild(details);
            AddChild(top);
        }

        AddChild(_bars);
        AddChild(_levelUps);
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
        if (!_prospect)
        {
            _portrait.Texture = HeroIcons.PortraitOrPlaceholder(hero.PortraitHero, hero.Name, _side);
            var colour = Palette.ForPlayer(state, hero.Owner);
            _frame.AddThemeStyleboxOverride("panel", UiFrames.SharedFrame(BevelKind.Slot, 3, tint: colour, flat: UiTheme.SharedBox(UiTheme.Face, colour, 3, 3)));
        }

        ShowBeside(state, hero);

        Clear(_stats);
        _stats.AddChild(Stat(state, hero, HeroStat.Attack, HeroStatIcon.Attack, Texts.Line("stat.attack"), hero.TotalAttack.ToString(CultureInfo.InvariantCulture)));
        _stats.AddChild(Stat(state, hero, HeroStat.Defense, HeroStatIcon.Defense, Texts.Line("stat.defense"),
            hero.TotalDefense.ToString(CultureInfo.InvariantCulture)));
        _stats.AddChild(Stat(state, hero, HeroStat.SpellPower, HeroStatIcon.SpellPower, Texts.Line("stat.spell-power"),
            hero.TotalSpellPower.ToString(CultureInfo.InvariantCulture)));
        _stats.AddChild(Stat(state, hero, HeroStat.Knowledge, HeroStatIcon.Knowledge, Texts.Line("stat.knowledge"),
            hero.TotalKnowledge.ToString(CultureInfo.InvariantCulture)));

        Clear(_bars);
        Clear(_spirits);
        var next = HeroCard.ExperienceToNext(hero);
        ShowGauge(HeroStatIcon.Experience, Texts.Line("widget.hero-portrait-card.xp"), GaugeBar.Experience, next ?? new Gauge(1, 1),
            next is { } gauge ? $"{Number(gauge.Value)}/{Number(gauge.Max)}" : Number(hero.Experience),
            hero.PendingLevelUps > 0 ? Texts.Line("widget.hero-portrait-card.experience-waiting", ("experience", Number(hero.Experience)))
            : next is { } to ? Texts.Line("widget.hero-portrait-card.experience", ("needed", Number(to.Max - to.Value)), ("level", hero.Level + 1))
            : Texts.Line("widget.hero-portrait-card.experience-full"));
        ShowGauge(HeroStatIcon.Mana, Texts.Line("stat.mana"), GaugeBar.Mana, new Gauge(hero.Mana, hero.MaxMana), $"{hero.Mana}/{hero.MaxMana}",
            Texts.Line("stat.mana"));
        ShowGauge(HeroStatIcon.Movement, Texts.Line("widget.hero-portrait-card.move"), GaugeBar.Movement, new Gauge(hero.MovementPoints, hero.MaxMovementPoints),
            $"{Number(hero.MovementPoints)}/{Number(hero.MaxMovementPoints)}",
            Texts.Line("widget.hero-portrait-card.movement-tip", ("sources", EachSource(HeroStatSources.Of(state, hero, HeroStat.Movement)))));

        if (!_prospect)
        {
            _spirits.AddChild(Stat(state, hero, HeroStat.Morale, HeroStatIcon.Morale, Texts.Line("stat.morale"), HeroCard.Signed(hero.TotalMorale), _spiritSize));
            _spirits.AddChild(Stat(state, hero, HeroStat.Luck, HeroStatIcon.Luck, Texts.Line("stat.luck"), HeroCard.Signed(hero.TotalLuck), _spiritSize));
            _spirits.AddChild(Stat(state, hero, HeroStat.Scouting, HeroStatIcon.Scouting, Texts.Line("widget.hero-portrait-card.scouting"),
                hero.ScoutingRadius.ToString(CultureInfo.InvariantCulture), _spiritSize));
        }

        _levelUps.Visible = hero.PendingLevelUps > 0;
        _levelUpText.Text = Texts.Plural("widget.hero-portrait-card.level-ups", hero.PendingLevelUps);
    }

    /// <summary>
    /// Shows the preferred creature and specialty side by side, with descriptions in the status bar and right-click windows.
    /// </summary>
    private void ShowBeside(GameState state, Hero hero)
    {
        var tiles = _beside;
        Clear(tiles);
        if (HeroCard.Preferred(state, hero) is { } preferred)
        {
            var name = state.Creatures.Get(preferred.Creature).Name;
            var icon = CreatureIcons.Get(preferred.Creature.Value, _tileIcon);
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
            var icon = HeroIcons.Specialty(specialty, _tileIcon) ?? UiIcons.Get(UiIcon.Help, _tileIcon);
            var tile = PortraitTile(icon, "");
            tile.SetMeta(UiIcons.StatusLabelMeta, Texts.Key("widget.hero-portrait-card.specialty"));
            tile.SetMeta(UiIcons.StatusDetailMeta, text);
            tile.SetMeta(Shared.Controls.AutoInput.LabelMeta, "Specialty");
            tiles.AddChild(tile.WithInfo(_ => new InfoSheet(hero.Name, Texts.Line("widget.hero-portrait-card.specialty"), [text])));
        }

        if (_prospect && StartingSpell(state, hero) is var (id, rank))
        {
            // The tavern's card (ADR-508): the spell the hero's book starts with, beside the specialty.
            var spell = state.Spells.Get(id);
            var tile = PortraitTile(SpellIcons.Get(id, _tileIcon), Texts.Line("widget.hero-portrait-card.starting-spell", ("spell", spell.Name)));
            tile.SetMeta(Shared.Controls.AutoInput.LabelMeta, spell.Name);
            if (SpellIcons.Get(id, _tileIcon) is null)
            {
                tile.AddChild(new Label
                {
                    Text = spell.Name, AutowrapMode = TextServer.AutowrapMode.WordSmart, HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center, MouseFilter = MouseFilterEnum.Pass,
                });
            }

            tiles.AddChild(tile.WithInfo(detailed => InfoSheets.Spell(state, id, rank, detailed, hero)));
        }

        tiles.Visible = tiles.GetChildCount() > 0;
    }

    /// <summary>
    /// The spell a spell-book hero starts with (ADR-511): its roster entry's first spell when it knows it, else (a returning hero) the first it
    /// knows; null without a spell book or spells.
    /// </summary>
    private static (SpellId Id, int Rank)? StartingSpell(GameState state, Hero hero)
    {
        if (!hero.HasSpellBook || hero.Spells.Count == 0)
        {
            return null;
        }

        var first = hero.Definition is { } definition && state.HeroRoster.Contains(definition) ? state.HeroRoster.Get(definition).FirstSpell : null;
        var id = first is { } own && hero.Spells.ContainsKey(own) ? own : hero.Spells.Keys.OrderBy(s => s.Value, StringComparer.Ordinal).First();
        return (id, hero.Spells[id]);
    }

    private PanelContainer PortraitTile(Texture2D? icon, string tooltip)
    {
        var tile = new PanelContainer
        {
            CustomMinimumSize = UiSizes.Square(_tileIcon + 8),
            SizeFlagsHorizontal = _prospect ? SizeFlags.ShrinkBegin : SizeFlags.ExpandFill, // the two tiles together as wide as the portrait above them
            MouseFilter = MouseFilterEnum.Stop,
            TooltipText = tooltip,
        };
        tile.AddThemeStyleboxOverride("panel", UiFrames.SharedFrame(BevelKind.Slot, 4, flat: UiTheme.SharedBox(UiTheme.Face, UiTheme.Border, 4)));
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

    /// <summary>A stat's icon above its number (ADR-461), its tooltip the stat's sources.</summary>
    private Control Stat(GameState state, Hero hero, HeroStat stat, HeroStatIcon icon, string name, string value, int size = LargeStatIcon) =>
        Upright(HeroIcons.Stat(icon, size), name, value, Sources(state, hero, stat, name), size);

    /// <summary>The hero screen's stat: its icon (the name where it is missing) over its value, both centred, sharing the row's width.</summary>
    private Control Upright(Texture2D? icon, string name, string value, string tooltip, int size = LargeStatIcon)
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
                CustomMinimumSize = UiSizes.Square(size),
                MouseFilter = MouseFilterEnum.Pass,
            });
        var number = new Label { Text = value, HorizontalAlignment = HorizontalAlignment.Center, MouseFilter = MouseFilterEnum.Pass };
        number.AddThemeFontSizeOverride("font_size", _prospect || _side >= LargePortrait ? UiFonts.HeadingSize : UiFonts.EmphasisSize);
        column.AddChild(number);
        return column;
    }

    /// <summary>"Attack 12" then a line per source: "2 Base", "+3 Levels and visits", "+2 Helm of …".</summary>
    private static string Sources(GameState state, Hero hero, HeroStat stat, string name)
    {
        var lines = HeroStatSources.Of(state, hero, stat);
        return $"{name} {HeroStatSources.Total(lines).ToString(CultureInfo.InvariantCulture)}\n{EachSource(lines)}";
    }

    /// <summary>A line per source: "2 Base", "+3 Levels and visits".</summary>
    private static string EachSource(IReadOnlyList<StatSource> lines) => string.Join('\n',
        lines.Select((line, i) => $"{(i == 0 ? line.Amount.ToString(CultureInfo.InvariantCulture) : HeroCard.Signed(line.Amount))} {line.Source}"));

    /// <summary>The experience, mana or movement: a bar on the hero screen, the tavern's card a stat's icon over its numbers (ADR-508).</summary>
    private void ShowGauge(HeroStatIcon icon, string name, Color colour, Gauge gauge, string number, string tooltip)
    {
        if (_prospect)
        {
            _spirits.AddChild(Upright(HeroIcons.Stat(icon, LargeStatIcon), name, number, tooltip));
        }
        else
        {
            Bar(icon, name, colour, gauge, number, tooltip);
        }
    }

    /// <summary>
    /// A bar's row (ADR-461): its icon (its short name where the icon is missing), then the bar lying, filled from the left, with its numbers
    /// inside it ("0/1000").
    /// </summary>
    private void Bar(HeroStatIcon icon, string name, Color colour, Gauge gauge, string number, string tooltip)
    {
        const int size = BarIcon;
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
            CustomMinimumSize = UiSizes.Size(140, 26),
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
        if (_side >= LargePortrait)
        {
            value.AddThemeFontSizeOverride("font_size", UiFonts.AmountSize);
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
