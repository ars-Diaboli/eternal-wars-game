using EternalWars.Core.Domain.Armies;
using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Info;
using EternalWars.Core.Domain.Towns;
using EternalWars.Core.Events;
using EternalWars.Godot.Shared.Events;
using EternalWars.Godot.UI.Hud.TownScreen;
using EternalWars.Godot.UI.Widgets;
using Godot;

namespace EternalWars.Godot.UI.Hud.HeroScreen;

/// <summary>
/// The hero's army as an <see cref="ArmyBar"/> (ADR-294): drag to move, merge or swap (Shift: split, Ctrl: one), the quick arrangements by click
/// (ADR-407), and an <see cref="ArmyActionStrip"/> that acts on the picked stack, dismissing it too. The screen places the two. A hero visiting an
/// own town has the town screen's upgrade badge on each stack the town can upgrade (HXS-11).
/// </summary>
internal sealed class HeroArmySection : HeroSection
{
    public HeroArmySection(IHeroSectionHost panel)
        : base(panel)
    {
        Bars = new ArmyBarGroup
        {
            Move = (from, to, count) => Panel.Shown is { } hero
                ? new MoveStackCommand(Panel.Session.State.CurrentPlayer.Id, hero.Id, from.Slot, hero.Id, to.Slot, count)
                : null,
            Run = panel.RunAll,
            Info = (at, detailed) => Panel.Shown?.Army[at.Slot] is { } stack
                ? InfoSheets.Creature(Panel.Session.State, stack.Creature, detailed, InfoSheets.Known(stack))
                : null,
            State = () => Panel.Session.State,
            ArmyOf = _ => Panel.Shown is { } hero ? ArmyRef.OfHero(hero.Id) : null,
            Status = panel.ShowStatus,
            Upgrade = at => Panel.Shown is { } hero && VisitedTown(Panel.Session.State, hero) is { } town
                ? TownArmiesSection.UpgradeBadge(Panel.Session.State, town, TownArmy.VisitingHero, at.Slot)
                : null,
        };
        Bar = new ArmyBar(Bars, "hero") { CountFontSize = UiFonts.AmountSize };
        Strip = new ArmyActionStrip(Bars);
    }

    /// <summary>The bar's group: the stack picked by a click.</summary>
    public ArmyBarGroup Bars { get; }

    public ArmyBar Bar { get; }

    /// <summary>The buttons acting on the picked stack.</summary>
    public ArmyActionStrip Strip { get; }

    protected override Node Anchor => Bar;

    public override void Show(Hero hero) => Bar.Show(State, hero.Army, hero);

    /// <summary>The stacks, and the upgrade badges' prices and buildings.</summary>
    protected override void Subscribe(RefreshScheduler refresh, IEventSubscriber events) =>
        refresh.On<ArmyChanged>(events).On<StackUpgraded>(events).On<ResourcesChanged>(events).On<TownBuilt>(events);

    /// <summary>The own town whose entrance the hero stands on, or null.</summary>
    private static Town? VisitedTown(GameState state, Hero hero) =>
        state.ObjectsOf<Town>().FirstOrDefault(t => TownRules.VisitingHero(state, t)?.Id == hero.Id);
}
