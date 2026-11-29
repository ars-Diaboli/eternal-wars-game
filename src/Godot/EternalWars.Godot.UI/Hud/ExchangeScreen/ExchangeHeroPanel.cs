using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Common;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Events;
using EternalWars.Godot.UI.Hud.HeroScreen;
using EternalWars.Godot.UI.Widgets;
using Godot;

namespace EternalWars.Godot.UI.Hud.ExchangeScreen;

/// <summary>
/// One hero's panel on the exchange screen (ADR-407), the mover's on the left: the compact portrait card (the stats, movement and mana), the skills
/// as small icons after the specialty's, the army row, the war machines, the paper doll with its relics and the backpack, laid out as on the hero
/// screen. Its parts are the hero screen's sections (ADR-223), each rebuilt alone on its own events, over this side's hero; the right-hand panel
/// is the left one mirrored, so the two dolls face each other by the spine.
/// </summary>
internal sealed class ExchangeHeroPanel : IHeroSectionHost
{
    private const int GearTile = 48;

    private readonly IExchangeScreenHost _screen;
    private readonly bool _left;
    private readonly HeroSection[] _sections;
    private readonly ArmyBarGroup _bars;

    public ExchangeHeroPanel(IExchangeScreenHost screen, bool left, ArmyBarGroup bars)
    {
        _screen = screen;
        _left = left;
        _bars = bars;
        Card = new HeroCardSection(this, compact: true);
        Skills = new HeroSkillStripSection(this);
        Gear = new HeroGearSection(this, GearTile) { Arrow = left ? "→" : "←" };
        Machines = new WarMachineSlotsSection(this, vertical: true);
        _sections = [Card, Skills, Gear, Machines];
        Army = new ArmyBar(bars, Key);
        Panel = Layout();
    }

    /// <summary>The key of this side's army in the screen's <see cref="ArmyBarGroup"/>.</summary>
    public string Key => _left ? "left" : "right";

    public HeroCardSection Card { get; }

    public HeroSkillStripSection Skills { get; }

    public HeroGearSection Gear { get; }

    public WarMachineSlotsSection Machines { get; }

    public ArmyBar Army { get; }

    /// <summary>The side's panel, the screen frames it.</summary>
    public Control Panel { get; }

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

    public void ShowArmy(Hero hero) => Army.Show(_screen.Session.State, _bars.ArmyAt(Key) ?? hero.Army, hero.Name);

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

    private static Label Heading(string text) => new() { Text = text, ThemeTypeVariation = UiTheme.QuietLabel };

    /// <summary>[card | skills], the army, [machines | relics | doll], the backpack; the right-hand side mirrored.</summary>
    private VBoxContainer Layout()
    {
        var side = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        side.AddThemeConstantOverride("separation", UiSpacing.Gap);

        var top = new HBoxContainer();
        top.AddThemeConstantOverride("separation", UiSpacing.Section);
        Card.Card.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        var skills = new VBoxContainer { CustomMinimumSize = new Vector2(280, 0) };
        skills.AddThemeConstantOverride("separation", UiSpacing.Cell);
        skills.AddChild(Heading("Specialty and skills"));
        skills.AddChild(Skills.Row);
        Ordered(top, Card.Card, skills);
        if (!_left)
        {
            Card.Card.Mirror();
            Skills.Row.Alignment = FlowContainer.AlignmentMode.End;
        }

        side.AddChild(top);

        var army = new VBoxContainer();
        army.AddThemeConstantOverride("separation", UiSpacing.Cell);
        army.AddChild(Heading("Army"));
        Army.SizeFlagsHorizontal = _left ? Control.SizeFlags.ShrinkBegin : Control.SizeFlags.ShrinkEnd;
        army.AddChild(Army);
        side.AddChild(army);

        var middle = new HBoxContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        middle.AddThemeConstantOverride("separation", UiSpacing.Section);
        var machines = new VBoxContainer();
        machines.AddThemeConstantOverride("separation", UiSpacing.Cell);
        machines.AddChild(Heading("Machines"));
        machines.AddChild(Machines.Row);
        // The relics and sets beside the figure, by its misc row, then Take off all (a scout stripped to give everything).
        var relics = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, Alignment = BoxContainer.AlignmentMode.End };
        relics.AddThemeConstantOverride("separation", UiSpacing.Cell);
        Gear.Relics.AddThemeConstantOverride("separation", UiSpacing.Cell);
        relics.AddChild(Gear.Relics);
        Gear.TakeOffAll.SizeFlagsHorizontal = _left ? Control.SizeFlags.ShrinkEnd : Control.SizeFlags.ShrinkBegin;
        relics.AddChild(Gear.TakeOffAll);
        Gear.Doll.SizeFlagsVertical = Control.SizeFlags.ShrinkBegin;
        Ordered(middle, machines, relics, Gear.Doll);
        side.AddChild(middle);

        Gear.Backpack.SizeFlagsHorizontal = _left ? Control.SizeFlags.ShrinkBegin : Control.SizeFlags.ShrinkEnd;
        side.AddChild(Gear.Backpack);
        return side;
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
