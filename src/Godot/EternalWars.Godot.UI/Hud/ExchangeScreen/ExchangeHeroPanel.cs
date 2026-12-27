using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Info;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Events;
using EternalWars.Godot.UI.Hud.HeroScreen;
using EternalWars.Godot.UI.Widgets;
using Godot;

namespace EternalWars.Godot.UI.Hud.ExchangeScreen;

/// <summary>
/// One hero's side of the exchange screen (ADR-407), the mover's on the left, laid out as the hero screen (ADR-503) in its panels: the portrait
/// card (the crest beside the name, level and class; the portrait, stats, preferred creature, specialty and bars; the skills by whole groups), the
/// equipment (the paper doll with the war machines upright beside it, the relics to Join or Take apart and Take off all under it, then the
/// backpack) beside the transfer controls, and the army in the row below, beside the action strip. Its parts are the hero screen's sections (ADR-223) at
/// smaller sizes, each rebuilt alone on its own events. The right side mirrors the left (ADR-689).
/// </summary>
internal sealed class ExchangeHeroPanel : IHeroSectionHost
{
    private const int SkillIcon = 40;

    private readonly IExchangeScreenHost _screen;
    private readonly bool _left;
    private readonly HeroSection[] _sections;
    private readonly ArmyBarGroup _bars;
    private readonly Label _armyName = new();
    private readonly Label _outcome = new()
    {
        SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, HorizontalAlignment = HorizontalAlignment.Left,
        TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis, ClipText = true, MouseFilter = Control.MouseFilterEnum.Stop,
    };
    private Control _card = null!;
    private Control _equipment = null!;

    public ExchangeHeroPanel(IExchangeScreenHost screen, bool left, ArmyBarGroup bars, float width)
    {
        _screen = screen;
        _left = left;
        _bars = bars;
        Header = new HeroHeaderSection(this);
        var wide = width >= 1760;
        // Both slot types share the same square frame.
        const int tile = ArtifactTile.ExchangeSize;
        Card = new HeroCardSection(this, wide ? 112 : 88);
        Skills = new HeroSkillIconsSection(this, SkillIcon);
        Gear = new HeroGearSection(this, tile, scrollingBackpack: true, exchange: true) { Arrow = left ? "→" : "←" };
        if (width < 1600)
        {
            // Leave room for the enlarged war machines at 720p.
            Gear.Doll.MiscSlots.Columns = 2;
        }

        Machines = new WarMachineSlotsSection(this, tile);
        _sections = [Header, Card, Skills, Gear, Machines];
        Army = new ArmyBar(bars, Key) { CountFontSize = UiFonts.AmountSize, ShowsHero = false, FillWidth = true };

        Top = Layout(wide);
        ArmyFrame = HeroScreenPanel.Frame(Army, horizontal: UiSpacing.Gap);
        ArmyFrame.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
    }

    /// <summary>The key of this side's army in the screen's <see cref="ArmyBarGroup"/>.</summary>
    public string Key => _left ? "left" : "right";

    public HeroHeaderSection Header { get; }

    public HeroCardSection Card { get; }

    public HeroSkillIconsSection Skills { get; }

    public HeroGearSection Gear { get; }

    public WarMachineSlotsSection Machines { get; }

    public ArmyBar Army { get; }

    /// <summary>The side's card and equipment panels, beside the transfer controls.</summary>
    public Control Top { get; }

    /// <summary>The side's army panel, in the screen's lower row beside the action strip.</summary>
    public Control ArmyFrame { get; }

    /// <summary>This side's hero while the exchange shows: the mover on the left, the other hero on the right.</summary>
    public Hero? Shown => _screen.Exchange is { } exchange ? _screen.Session.State.FindHero(_left ? exchange.Hero : exchange.Other) : null;

    GameSession IHeroSectionHost.Session => _screen.Session;

    /// <summary>Pairs the two sides: picks, drags and badges cross between them, and the machines' badges give to the other hero.</summary>
    public void Pair(ExchangeHeroPanel other)
    {
        Gear.Partner = other.Gear;
        Machines.Across = () => other.Shown is { } hero ? (hero, _left ? "→" : "←") : null;
    }

    /// <summary>Subscribes the sections to their events; once, when the screen is built.</summary>
    public void Watch(IEventSubscriber events)
    {
        foreach (var section in _sections)
        {
            section.Watch(events);
        }
    }

    /// <summary>Shows every part for the hero, and its army as the group sees it (a garrison hero's is its town's garrison, HXS-6).</summary>
    public void Show(Hero hero)
    {
        foreach (var section in _sections)
        {
            section.Show(hero);
        }

        ShowArmy(hero);
    }

    public void ShowArmy(Hero hero)
    {
        var state = _screen.Session.State;
        _armyName.Text = state.GarrisonOf(hero.Id) is null ? hero.Name : Texts.Line("exchange.garrison", ("hero", hero.Name));
        Army.Show(state, _bars.ArmyAt(Key) ?? hero.Army, hero);
    }

    public void ShowOutcome(string text, bool preview)
    {
        _outcome.Text = _outcome.TooltipText = text;
        _outcome.Modulate = preview ? UiTheme.TextCaution : UiTheme.TextQuiet;
    }

    public void ShowDetails(bool compact, bool details)
    {
        _card.SizeFlagsHorizontal = compact ? Control.SizeFlags.ExpandFill : Control.SizeFlags.Fill;
        _card.Visible = !compact || details;
        _equipment.Visible = !compact || !details;
    }

    void IHeroSectionHost.Run(GameCommand command) => _screen.RunAll([command]);

    bool IHeroSectionHost.RunAll(IReadOnlyList<GameCommand> commands) => _screen.RunAll(commands);

    void IHeroSectionHost.ShowStatus(string text) => _screen.ShowStatus(text);

    // The exchange's sections cast no adventure spell and reopen no window: these are the hero screen's.
    void IHeroSectionHost.ArmAdventureSpell(HeroId hero, string spell)
    {
    }

    void IHeroSectionHost.ReopenLedger(HeroId hero)
    {
    }

    void IHeroSectionHost.ReopenEavesdrop(HeroId hero, MapObjectId town)
    {
    }

    /// <summary>[card | equipment], as the hero screen's panels; the right-hand side mirrored.</summary>
    private HBoxContainer Layout(bool wide)
    {
        var top = new HBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        top.AddThemeConstantOverride("separation", UiSpacing.Gap);

        // The portrait card: the crest beside the name and, under it, the level and class (ADR-481), then the skills' table under the bars.
        Card.Card.Header!.AddChild(Header.Build(compact: true));
        Skills.AddTo(Card.Card, 2); // let the list grow into spare space without pushing the armies below a 720p window
        _card = HeroScreenPanel.Frame(Card.Card, horizontal: UiSpacing.Gap);
        _card.CustomMinimumSize = UiSizes.Width((wide ? 300 : 260) + (2 * UiSpacing.Gap));

        var gear = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        gear.AddThemeConstantOverride("separation", UiSpacing.Cell);
        var equipment = Gear.Equipment(Machines.Row);
        equipment.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        gear.AddChild(equipment);
        // Leave space between the sort controls and the receiving backpack's outline.
        Gear.Backpack.AddThemeConstantOverride("separation", UiSpacing.Gap);
        gear.AddChild(Gear.Backpack);
        _equipment = HeroScreenPanel.Frame(gear, horizontal: UiSpacing.Gap);
        _equipment.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        Ordered(top, _card, _equipment);
        return top;
    }

    /// <summary>The hero and current transfer preview in the exchange title bar.</summary>
    public Control TitleGroup()
    {
        var heading = new HBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        heading.AddThemeConstantOverride("separation", UiSpacing.Gap);
        _armyName.Modulate = UiTheme.TextHeroName;
        _armyName.AddThemeFontSizeOverride("font_size", UiFonts.EmphasisSize);
        heading.AddChild(_armyName);
        heading.AddChild(_outcome);
        return heading;
    }

    /// <summary>Adds the parts outside in: left to right on the left-hand side, right to left on the other.</summary>
    private void Ordered(Container row, params Control[] parts)
    {
        foreach (var part in _left ? parts : Enumerable.Reverse(parts))
        {
            row.AddChild(part);
        }
    }
}

/// <summary>What an <see cref="ExchangeHeroPanel"/> needs from the exchange screen.</summary>
internal interface IExchangeScreenHost
{
    GameSession Session { get; }

    /// <summary>The exchange the screen shows, while it is the question that waits; else null.</summary>
    Core.Domain.Decisions.HeroExchangeDecision? Exchange { get; }

    /// <summary>Runs the commands in order, stopping at the first refused one, whose reason the status line shows; whether all were taken.</summary>
    bool RunAll(IReadOnlyList<GameCommand> commands);

    void ShowStatus(string text);
}
