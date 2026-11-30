using EternalWars.Core.Domain.Common;

namespace EternalWars.Core.Domain.Game;

/// <summary>
/// The open turn of a simultaneous day a command or a turn's start runs in (ADR-366, ADR-451), from <see cref="TurnSlots.Act"/> until disposed:
/// meanwhile <see cref="GameState.CurrentPlayer"/>, <see cref="GameState.Battle"/> and <see cref="GameState.PendingDecision"/> are that turn's.
/// The default scope changes nothing. The turn order (<see cref="GameState.CurrentPlayerIndex"/>) is never touched.
/// </summary>
internal readonly struct ActingTurn : IDisposable
{
    private readonly TurnSlots? _slots;
    private readonly PlayerId? _before;

    internal ActingTurn(TurnSlots slots, PlayerId? before)
    {
        _slots = slots;
        _before = before;
    }

    public void Dispose() => _slots?.Restore(_before);
}
