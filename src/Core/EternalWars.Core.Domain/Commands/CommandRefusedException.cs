namespace EternalWars.Core.Domain.Commands;

/// <summary>
/// A rule refuses the command: the reason a player reads. <see cref="Game.GameSession.Execute"/> turns it into a rejected
/// <see cref="CommandResult"/> and logs nothing, so a service throws it only before it changes the state. Any other exception out of a command is
/// a bug and is not taken for a refusal.
/// </summary>
public sealed class CommandRefusedException(string reason, bool changesNothing = false) : InvalidOperationException(reason)
{
    /// <summary>
    /// The command was sound and would have changed nothing (ADR-525). A build before that decision took such a command and logged it, so a
    /// record of that time passes over the refusal when it is replayed (<see cref="CommandResult.ChangesNothing"/>).
    /// </summary>
    public bool ChangesNothing { get; } = changesNothing;
}
