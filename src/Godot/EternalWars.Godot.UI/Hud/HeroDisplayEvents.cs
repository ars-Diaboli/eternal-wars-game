using EternalWars.Core.Domain.Events;
using EternalWars.Core.Events;
using EternalWars.Godot.Shared.Events;

namespace EternalWars.Godot.UI.Hud;

/// <summary>
/// The events that change how the listed player's heroes show on the adventure map's HUD: the hero list's entries (portrait, movement and
/// mana bars, hover card) and the selected hero's card and army strip. Both views refresh on this one set, once for a burst of them.
/// </summary>
internal static class HeroDisplayEvents
{
    /// <summary>Requests a refresh of <paramref name="refresh"/> on each event that changes a hero's display.</summary>
    public static RefreshScheduler OnHeroDisplay(this RefreshScheduler refresh, IEventSubscriber events) =>
        refresh.On<TurnStarted>(events)
            .On<HeroMoved>(events)
            .On<HeroMovementRestored>(events)
            .On<HeroMovementGained>(events) // Stables, Rally Flag
            .On<HoleDug>(events) // digging takes the day's movement
            .On<SphinxAnswered>(events) // a wrong answer too
            .On<HeroDefeated>(events)
            .On<HeroDismissed>(events)
            .On<HeroHired>(events)
            .On<HeroFreed>(events) // a freed prisoner joins the list
            .On<ArmyChanged>(events)
            .On<HeroManaSpent>(events)
            .On<HeroManaRestored>(events)
            .On<AdventureSpellCast>(events)
            .On<HeroLeveledUp>(events)
            .On<HeroExperienceGained>(events)
            .On<HeroPrimaryStatRaised>(events) // Knowledge raises the mana's maximum
            .On<HeroStatusGained>(events) // a temple's morale, a fountain's luck
            .On<HeroStatusesExpired>(events)
            .On<WitchHutSkillLearned>(events) // Leadership, Luck
            .On<MapEventSkillGained>(events)
            .On<LessonTaken>(events)
            .On<HeroArtifactsChanged>(events)
            .On<ArtifactEquipped>(events)
            .On<ArtifactUnequipped>(events)
            .On<ArtifactGained>(events)
            .On<ArtifactLost>(events)
            .On<RelicAssembled>(events)
            .On<RelicTakenApart>(events);
}
