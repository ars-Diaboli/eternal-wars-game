using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Events;
using EternalWars.Godot.Shared.Events;
using EternalWars.Godot.UI.Widgets;
using Godot;

namespace EternalWars.Godot.UI.Hud.HeroScreen;

/// <summary>
/// The hero screen's portrait card (ADR-407): the portrait in the owner's colour, the four stats, the experience, mana and movement bars, morale,
/// luck and scouting, each number's sources in its tooltip (<see cref="HeroStatSources"/>), and the line of waiting level-ups. The exchange screen
/// shows it with a smaller <c>portrait</c> (ADR-503).
/// </summary>
internal sealed class HeroCardSection(IHeroSectionHost panel, int? portrait = null) : HeroSection(panel)
{
    public HeroPortraitCard Card { get; } = new(portrait, opensLevelUps: portrait is null); // the exchange (a smaller portrait) opens no level-up

    protected override Node Anchor => Card;

    public override void Show(Hero hero) => Card.Show(State, hero);

    /// <summary>The hero's state and artifacts (the stats and their sources), the army (movement, morale) and the stats raised on the map.</summary>
    protected override void Subscribe(RefreshScheduler refresh, IEventSubscriber events) =>
        OnHeroState(OnArtifacts(refresh, events), events)
            .On<ArmyChanged>(events)
            .On<HeroPrimaryStatRaised>(events);
}
