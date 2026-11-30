using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Events;
using EternalWars.Godot.Shared.Events;
using EternalWars.Godot.UI.Widgets;
using Godot;

namespace EternalWars.Godot.UI.Hud.HeroScreen;

/// <summary>
/// Dismiss hero (HXS-10, ADR-407), set apart in the title row: it asks first and says what is lost (<see cref="HeroDismissal.Question"/>);
/// when dismissing is refused it is greyed with the reason in its tooltip (<see cref="HeroDismissal.Check"/>). It has no key, on purpose, and
/// the question has Cancel focused, so Enter alone loses nothing. The hero gone, the screen closes (it follows <see cref="HeroDismissed"/>).
/// </summary>
internal sealed class HeroDismissSection : HeroSection
{
    private const string What = "Dismiss hero: the hero leaves for good with its army, war machines and artifacts, after a question (no key)";

    public HeroDismissSection(IHeroSectionHost panel)
        : base(panel) => Button.Pressed += Ask;

    public Button Button { get; } = new Button { Text = "Dismiss hero" }.WithIcon(UiIcon.DismissHero, keepText: true);

    protected override Node Anchor => Button;

    public override void Show(Hero hero)
    {
        var reason = HeroDismissal.Check(State, State.CurrentPlayer.Id, hero);
        Button.Disabled = reason is not null;
        Button.TooltipText = reason is null ? What : $"{What}\n{reason}";
    }

    /// <summary>
    /// What the checks read besides the hero (the screen shows every part again when the turn passes or a hero leaves): a question waiting, a
    /// hero hired or a town won or lost (the last hero), and the artifacts (the Grail, an artifact the map's conditions name).
    /// </summary>
    protected override void Subscribe(RefreshScheduler refresh, IEventSubscriber events) =>
        OnArtifacts(refresh, events)
            .On<DecisionRequested>(events)
            .On<DecisionResolved>(events)
            .On<HeroHired>(events)
            .On<ObjectOwnerChanged>(events, e => e.Kind == MapObjectKind.Town);

    private void Ask()
    {
        if (Shown is not { } hero)
        {
            return;
        }

        var player = State.CurrentPlayer.Id;
        if (HeroDismissal.Check(State, player, hero) is { } reason)
        {
            Show(hero); // greyed now
            Panel.ShowStatus(reason);
            return;
        }

        var id = hero.Id;
        ConfirmDialog.Open(Button, "Dismiss hero", ConfirmDialog.Lines(HeroDismissal.Question(State, hero)), "Dismiss",
            () => Run(new DismissHeroCommand(player, id)), cancelFirst: true);
    }
}
