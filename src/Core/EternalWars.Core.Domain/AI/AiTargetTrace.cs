namespace EternalWars.Core.Domain.AI;

/// <summary>
/// A debugging trace of the adventure AI's target lists (<c>sim game --targets</c>): when a sink is set on a thread, every list the AI makes there
/// for a hero is written to it line by line, a heading and then each target as it was made (its tile, the object or hero there, its value and who
/// has to be beaten), in the order made. Per thread, so a game on one thread writes only its own. Nothing in the game reads it.
/// </summary>
public static class AiTargetTrace
{
    [ThreadStatic]
    private static Action<string>? _sink;

    /// <summary>Where this thread's target lists are written, or null (the default) for none.</summary>
    public static Action<string>? Sink
    {
        get => _sink;
        set => _sink = value;
    }
}
