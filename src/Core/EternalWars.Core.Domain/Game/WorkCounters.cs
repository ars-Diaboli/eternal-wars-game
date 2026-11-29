namespace EternalWars.Core.Domain.Game;

/// <summary>
/// Work the turn does besides path searches and battle estimates, counted for <c>sim game --profile</c>: the adventure AI's target lists (each a
/// walk over every object, and the targets it gave), the full refreshes of a player's object memory (each a walk over every object) and the
/// caravans' route searches (each a flood of the tiles within the caravan's reach, or of a whole level for one on its way). Per thread, so a
/// game on one thread counts only its own.
/// </summary>
/// <param name="TargetLists">Times the AI listed a hero's targets.</param>
/// <param name="Targets">The targets those lists gave.</param>
/// <param name="MemoryRefreshes">Full refreshes of a player's object memory.</param>
/// <param name="CaravanSearches">Caravan route searches.</param>
public readonly record struct WorkCounters(long TargetLists, long Targets, long MemoryRefreshes, long CaravanSearches)
{
    [ThreadStatic]
    private static long _targetLists, _targets, _memoryRefreshes, _caravanSearches;

    /// <summary>The work this thread has done so far.</summary>
    public static WorkCounters Current => new(_targetLists, _targets, _memoryRefreshes, _caravanSearches);

    internal static void TargetList() => _targetLists++;

    internal static void Target() => _targets++;

    internal static void MemoryRefresh() => _memoryRefreshes++;

    internal static void CaravanSearch() => _caravanSearches++;

    public static WorkCounters operator +(WorkCounters a, WorkCounters b) =>
        new(a.TargetLists + b.TargetLists, a.Targets + b.Targets, a.MemoryRefreshes + b.MemoryRefreshes, a.CaravanSearches + b.CaravanSearches);

    public static WorkCounters operator -(WorkCounters a, WorkCounters b) =>
        new(a.TargetLists - b.TargetLists, a.Targets - b.Targets, a.MemoryRefreshes - b.MemoryRefreshes, a.CaravanSearches - b.CaravanSearches);
}
