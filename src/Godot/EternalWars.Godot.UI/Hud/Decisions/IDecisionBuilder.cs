using EternalWars.Core.Domain.Decisions;

namespace EternalWars.Godot.UI.Hud.Decisions;

/// <summary>Fills the question card for one kind of <see cref="PendingDecision"/> (ADR-453): its prompt and answers, the words from <see cref="DecisionText"/>.</summary>
internal interface IDecisionBuilder
{
    /// <summary>The kind of question this builder fills the card for.</summary>
    Type Decision { get; }

    void Build(DecisionCard card, PendingDecision decision);

    /// <summary>Another question (or none) is shown: what this builder kept of its last one goes.</summary>
    void Forget();
}

/// <summary>A builder for the questions of type <typeparamref name="T"/>.</summary>
internal abstract class DecisionBuilder<T> : IDecisionBuilder
    where T : PendingDecision
{
    public Type Decision => typeof(T);

    public void Build(DecisionCard card, PendingDecision decision) => Build(card, (T)decision);

    public virtual void Forget()
    {
    }

    protected abstract void Build(DecisionCard card, T decision);
}

/// <summary>The builders by the type of question they fill the card for.</summary>
internal static class DecisionBuilders
{
    public static IReadOnlyDictionary<Type, IDecisionBuilder> Create(Func<Core.Domain.Common.PlayerId, bool> playsHere, Core.Domain.Game.GameSession session) =>
        new IDecisionBuilder[]
        {
            new TreasureChestBuilder(), new CartographerBuilder(), new DepositBuilder(), new SphinxBuilder(), new PandorasBoxBuilder(),
            new WitchHutBuilder(), new TownGateBuilder(), new TrainingBuilder(), new GuardEncounterBuilder(), new LevelUpBuilder(),
            new MapEventBuilder(), new MapEventArmyBuilder(), new HeroExchangeBuilder(), new BattleBuilder(session, playsHere),
        }.ToDictionary(b => b.Decision);
}
