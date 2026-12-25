using EternalWars.Core.Domain.Decisions;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Domain.Localisation;

namespace EternalWars.Core.Domain.Commands;

/// <summary>The refusals that services and their previews check the same way.</summary>
internal static class CommandGuard
{
    /// <summary>The refusal while a question waits for its answer.</summary>
    internal static KeyedLine DecisionPending { get; } = KeyedLine.Of("refusal.decision-first");

    /// <summary>Refuses the command with <paramref name="refusal"/> when a rule gave one; does nothing for null.</summary>
    internal static void Refuse(KeyedLine? refusal)
    {
        if (refusal is not null)
        {
            throw new CommandRefusedException(refusal);
        }
    }

    /// <summary>
    /// <see cref="DecisionPending"/> while a question waits, unless <paramref name="allowed"/> lets this one through (an open exchange lets
    /// its own heroes and town keep trading); null when nothing waits.
    /// </summary>
    internal static KeyedLine? WhilePending(GameState state, Func<PendingDecision, bool>? allowed = null) =>
        state.PendingDecision is { } pending && !(allowed?.Invoke(pending) ?? false) ? DecisionPending : null;

    /// <summary>Refuses with <see cref="DecisionPending"/> while a question waits, unless <paramref name="allowed"/> lets it through.</summary>
    internal static void NothingPending(GameState state, Func<PendingDecision, bool>? allowed = null) => Refuse(WhilePending(state, allowed));
}
