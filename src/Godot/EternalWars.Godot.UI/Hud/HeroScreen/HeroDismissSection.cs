using EternalWars.Core.Domain.Commands;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Localisation;
using EternalWars.Core.Domain.Objects;
using EternalWars.Core.Events;
using EternalWars.Godot.Shared.Events;
using EternalWars.Godot.UI.Widgets;
using Godot;

namespace EternalWars.Godot.UI.Hud.HeroScreen;

/// <summary>
/// Dismiss hero (HXS-10, ADR-407) sits apart from the stack commands and asks first, listing losses (<see cref="HeroDismissal.Question"/>).
/// when dismissing is refused it is greyed with the reason in its tooltip (<see cref="HeroDismissal.Check"/>). It has no key, on purpose, and
/// the question has Cancel focused, so Enter alone loses nothing. The hero gone, the screen closes (it follows <see cref="HeroDismissed"/>).
/// </summary>
internal sealed class HeroDismissSection : HeroSection
{
    private static string What => Texts.Line("hero.dismiss-info");

    public HeroDismissSection(IHeroSectionHost panel)
        : base(panel)
    {
        UiFrames.Bevel(Button, BevelKind.Button, padding: UiIcons.IconPadding);
        Button.Pressed += Ask;
    }

    public Button Button { get; } = new Button { Text = Texts.Key("hero.dismiss") }.WithIcon(UiIcon.DismissHero, keepText: true);

    protected override Node Anchor => Button;

    public override void Show(Hero hero)
    {
        Button.AddThemeColorOverride(UiTheme.SelectionColor, SlotOverlay.SelectionColour(State, hero.Owner));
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
            Panel.ShowStatus(reason.Text);
            return;
        }

        var id = hero.Id;
        var question = HeroDismissal.Question(State, hero);
        var body = new VBoxContainer();
        if (question.Losses.Count > 0)
        {
            body.AddChild(new Label { Text = Texts.Key("hero.dismiss-losses"), Modulate = UiTheme.TextCaution });
            var lines = ConfirmDialog.Lines([.. question.Losses]);
            var scroll = HeroScreenPanel.Scrolled("LostPossessions", lines);
            scroll.CustomMinimumSize = UiSizes.Size(UiSizes.MessageWidth, 1);
            lines.MinimumSizeChanged += () => scroll.CustomMinimumSize =
                UiSizes.Size(UiSizes.MessageWidth, Math.Min(320, lines.GetCombinedMinimumSize().Y));
            body.AddChild(scroll);
            body.AddChild(new HSeparator());
        }

        body.AddChild(ConfirmDialog.Lines(question.Outcome));
        ConfirmDialog.Open(Button, question.Title, body, Texts.Line("hero.dismiss-confirm"),
            () => Run(new DismissHeroCommand(player, id)), cancelFirst: true);
    }
}
