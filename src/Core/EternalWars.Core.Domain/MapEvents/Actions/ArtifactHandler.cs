using EternalWars.Core.Domain.Artifacts;
using EternalWars.Core.Domain.Events;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Heroes;
using EternalWars.Core.Domain.Localisation;

namespace EternalWars.Core.Domain.MapEvents.Actions;

/// <summary>Gives an artifact to the hero, or takes one it wears (first) or carries.</summary>
internal sealed class ArtifactHandler : HeroActionHandler<ArtifactAction>
{
    protected override void ApplyTo(MapEventActionContext context, Hero hero, ArtifactAction action)
    {
        if (!action.Take)
        {
            context.GiveArtifact(hero, action.Artifact);
        }
        else
        {
            context.TakeArtifact(hero, action.Artifact); // publishes the loss
        }
    }

    protected override KeyedLine Describe(GameState state, ArtifactAction action) =>
        KeyedLine.Of(action.Take ? Texts.Key("event.gain.artifact-taken") : Texts.Key("event.gain.artifact"), ("artifact", NameOf(action, state)));

    protected override string Line(ArtifactAction action, GameState? state) =>
        Texts.Line(action.Take ? Texts.Key("event.do.take-artifact") : Texts.Key("event.do.give-artifact"), ("artifact", NameOf(action, state)));

    private static string NameOf(ArtifactAction action, GameState? state) =>
        state is not null && state.Artifacts.TryGet(action.Artifact, out var artifact) ? artifact.Name : action.Artifact.Value;

    /// <summary>Given, if the backpack has room; taken, if the hero has it.</summary>
    protected override EventWorth Worth(IMapEventValuer valuer, ArtifactAction action) => valuer.Hero switch
    {
        null => EventWorth.Nothing,
        { Artifacts.BackpackFull: false } when !action.Take => EventWorth.Gain(valuer.ArtifactWorth(action.Artifact)),
        { } hero when action.Take && (hero.Artifacts.IsWorn(action.Artifact) || hero.Artifacts.Backpack.Contains(action.Artifact)) =>
            EventWorth.Gain(-valuer.ArtifactWorth(action.Artifact)),
        _ => EventWorth.Nothing,
    };
}
