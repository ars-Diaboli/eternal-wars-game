using System.Globalization;
using System.Text.RegularExpressions;
using EternalWars.Core.Domain.Creatures;
using EternalWars.Core.Domain.Economy;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Info;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Towns;
using EternalWars.Godot.Shared.Controls;
using Godot;

namespace EternalWars.Godot.UI.Widgets;

/// <summary>
/// A creature line as a card (ADR-294): the portrait, the name with a base / upgraded toggle (when the line has an upgrade), the numbers with
/// their icons, the abilities as badges whose tooltips say what they do, and, in a town, the creatures waiting, the growth a week and the cost of
/// one (<see cref="CostLabel"/>, the lack marked). The toggle only changes what the card shows; recruiting is the window's. Without its portrait
/// it stands beside the creature's large picture (the recruitment window, ADR-516), which follows the toggle through <see cref="UpgradedChanged"/>.
/// </summary>
public partial class CreatureCard : PanelContainer
{
    /// <summary>A card's width in the recruitment window.</summary>
    public const int Width = 260;

    private const int PortraitSize = 96;

    private const int StatIconSize = 20;

    private readonly GameState _state;
    private readonly CreatureDefinition _line;
    private readonly Town? _town;
    private readonly ResourceSet? _treasury;
    private readonly bool _portrait;
    private readonly bool _tier;
    private readonly VBoxContainer _body = new();

    /// <param name="state">The game, for the creature table and the town's rules.</param>
    /// <param name="line">The line's base creature.</param>
    /// <param name="town">The town the card is in (waiting, growth, cost after the governor), or null for a neutral card.</param>
    /// <param name="treasury">The player's resources, to mark what the cost lacks.</param>
    /// <param name="upgraded">Whether the card first shows the upgraded creature.</param>
    /// <param name="portrait">Whether the card shows the portrait beside the name; not when a larger picture stands beside the card.</param>
    /// <param name="tier">Whether the card shows the tier under the name; not when the lines are listed in tier order beside it.</param>
    public CreatureCard(GameState state, CreatureDefinition line, Town? town = null, ResourceSet? treasury = null, bool upgraded = false, bool portrait = true,
        bool tier = true)
    {
        (_state, _line, _town, _treasury, _portrait, _tier) = (state, line, town, treasury, portrait, tier);
        ThemeTypeVariation = UiTheme.TilePanel;
        CustomMinimumSize = new Vector2(Width, 0);
        AddChild(_body);
        ShowCreature(upgraded);
    }

    /// <summary>Raised when the toggle switches between the base and the upgraded creature, with whether it shows the upgraded one now.</summary>
    public event Action<bool>? UpgradedChanged;

    /// <summary>Whether the card shows the upgraded creature.</summary>
    public bool Upgraded { get; private set; }

    /// <summary>The creature the card shows now.</summary>
    public CreatureDefinition Shown => Upgraded && _line.UpgradesTo is { } up ? _state.Creatures.Get(up) : _line;

    private void ShowCreature(bool upgraded)
    {
        Upgraded = upgraded && _line.UpgradesTo is not null;
        _body.ClearChildren();
        var creature = Shown;

        var top = new HBoxContainer();
        if (_portrait)
        {
            top.AddChild(new TextureRect
            {
                Texture = CreatureIcons.Get(creature.Id.Value, PortraitSize),
                CustomMinimumSize = new Vector2(PortraitSize, PortraitSize),
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            });
        }

        var title = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        title.AddChild(new Label { Text = creature.Name, ThemeTypeVariation = UiTheme.HeadingLabel, AutowrapMode = TextServer.AutowrapMode.WordSmart });
        if (_tier)
        {
            title.AddChild(new Label { Text = Texts.Line("widget.creature-card.tier", ("tier", N(creature.Tier))), ThemeTypeVariation = UiTheme.QuietLabel });
        }

        if (_line.UpgradesTo is { } upgrade)
        {
            var toggle = new HBoxContainer();
            var group = new ButtonGroup();
            var basic = new Button { Text = Texts.Key("widget.creature-card.base"), ToggleMode = true, ButtonGroup = group, ButtonPressed = !Upgraded,
                TooltipText = _line.Name };
            var upgradedButton = new Button { Text = Texts.Key("widget.creature-card.upgraded"), ToggleMode = true, ButtonGroup = group,
                ButtonPressed = Upgraded, TooltipText = _state.Creatures.Get(upgrade).Name };
            var colour = SlotOverlay.SelectionColour(_state, _town?.Owner);
            basic.AddThemeColorOverride(UiTheme.SelectionColor, colour);
            upgradedButton.AddThemeColorOverride(UiTheme.SelectionColor, colour);
            if (CreatureIcons.Get(_line.Id.Value, UiIcons.WindowSize) is { } baseIcon &&
                CreatureIcons.Get(upgrade.Value, UiIcons.WindowSize) is { } upgradeIcon)
            {
                basic.WithIcon(baseIcon, UiIcons.WindowSize);
                upgradedButton.WithIcon(upgradeIcon, UiIcons.WindowSize);
            }

            basic.Pressed += () => Toggle(false);
            upgradedButton.Pressed += () => Toggle(true);
            toggle.AddChild(basic);
            toggle.AddChild(upgradedButton);
            title.AddChild(toggle);
        }

        top.AddChild(title);
        _body.AddChild(top);

        var stats = new GridContainer { Columns = 4 };
        AddStat(stats, HeroIcons.Stat(HeroStatIcon.Attack, StatIconSize), Texts.Key("stat.attack"), N(creature.Attack));
        AddStat(stats, HeroIcons.Stat(HeroStatIcon.Defense, StatIconSize), Texts.Key("stat.defense"), N(creature.Defense));
        AddStat(stats, HeroIcons.Stat(StackStatIcon.Damage, StatIconSize), Texts.Key("stat.damage"), $"{N(creature.MinDamage)}–{N(creature.MaxDamage)}");
        AddStat(stats, HeroIcons.Stat(StackStatIcon.Health, StatIconSize), Texts.Key("stat.health"), N(creature.Health));
        AddStat(stats, HeroIcons.Stat(StackStatIcon.Speed, StatIconSize), Texts.Key("stat.speed"), N(creature.Speed));
        AddStat(stats, HeroIcons.Stat(StackStatIcon.Initiative, StatIconSize), Texts.Key("stat.initiative"), N(creature.Initiative));
        if (creature.IsRanged)
        {
            AddStat(stats, HeroIcons.Stat(StackStatIcon.Shots, StatIconSize), Texts.Key("stat.shots"), N(creature.Shots));
        }

        _body.AddChild(stats);
        if (creature.Capabilities.Count > 0)
        {
            var abilities = new HFlowContainer();
            foreach (var capability in creature.Capabilities)
            {
                var badge = new PanelContainer { ThemeTypeVariation = UiTheme.TilePanel, TooltipText = InfoSheets.Capability(capability, _state.Spells), MouseFilter = MouseFilterEnum.Pass };
                badge.AddChild(new Label { Text = capability.Kind.Name(), MouseFilter = MouseFilterEnum.Ignore });
                abilities.AddChild(badge);
            }

            _body.AddChild(abilities);
        }

        if (_town is { } town)
        {
            var offer = RecruitmentOffer.InTown(_state, town, creature);
            _body.AddChild(new HSeparator());
            var stock = new Label { Text = RecruitControls.Stock(offer), TooltipText = Texts.Key("recruit.forecast") };
            stock.AddThemeFontSizeOverride("font_size", UiFonts.AmountSize);
            _body.AddChild(stock);
            var cost = new HBoxContainer();
            cost.AddChild(new Label { Text = Texts.Key("widget.creature-card.each"), ThemeTypeVariation = UiTheme.QuietLabel });
            cost.AddChild(new CostLabel(offer.Each, _treasury, fontSize: UiFonts.AmountSize));
            _body.AddChild(cost);
        }
        else
        {
            _body.AddChild(new CostLabel(creature.Cost, _treasury, " " + Texts.Line("town.cost-each")));
        }
    }

    private void Toggle(bool upgraded)
    {
        if (Upgraded == upgraded)
        {
            return;
        }

        ShowCreature(upgraded);
        UpgradedChanged?.Invoke(Upgraded);
    }

    /// <summary>The number after its icon (ADR-435), its name as the tooltip; the name in words while the icon's file is missing.</summary>
    private static void AddStat(GridContainer grid, Texture2D? icon, string name, string value)
    {
        if (icon is { } texture)
        {
            grid.AddChild(new TextureRect { Texture = texture, TooltipText = name, StretchMode = TextureRect.StretchModeEnum.KeepCentered, MouseFilter = MouseFilterEnum.Pass });
        }
        else
        {
            grid.AddChild(new Label { Text = name, ThemeTypeVariation = UiTheme.QuietLabel });
        }

        grid.AddChild(new Label { Text = value });
    }

    private static string N(int value) => value.ToString(CultureInfo.InvariantCulture);
}
