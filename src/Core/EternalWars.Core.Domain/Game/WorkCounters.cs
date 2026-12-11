using EternalWars.Core.Domain.Common;

namespace EternalWars.Core.Domain.Game;

/// <summary>
/// Work the turn does besides path searches and battle estimates, counted for <c>sim game --profile</c>: the adventure AI's target lists (each a
/// walk over every object, and the targets it gave), the full refreshes of a player's object memory (each a walk over every object), the
/// caravans' route searches (each a flood of the tiles within the caravan's reach, or of a whole level for one on its way), the AI's searches
/// for ground to explore (each a flood of open ground, and the tiles it looked at), the lists of visible enemy heroes it made, the day's
/// reach of an enemy hero it worked out, and the rounds of its towns. The counts are the same on every run of a seed and are pinned by a
/// test (ADR-521); the times are this machine's. Per thread, so a game on one thread counts only its own.
/// </summary>
/// <param name="TargetLists">Times the AI listed a hero's targets.</param>
/// <param name="Targets">The targets those lists gave.</param>
/// <param name="MemoryRefreshes">Full refreshes of a player's object memory.</param>
/// <param name="CaravanSearches">Caravan route searches.</param>
/// <param name="Explorations">Times the AI searched for ground to explore.</param>
/// <param name="ExploreTiles">The tiles those searches looked at.</param>
/// <param name="ThreatLists">Times the AI listed the enemy heroes a player sees.</param>
/// <param name="EnemyReaches">Times it worked out where an enemy hero can go in a day.</param>
/// <param name="TownRounds">Times it ran a player's towns.</param>
/// <param name="ExploreTime">The time in those searches, their route costs included.</param>
/// <param name="ReachTime">The time working out enemy reaches.</param>
/// <param name="TownTime">The time running towns.</param>
public readonly record struct WorkCounters(
    long TargetLists, long Targets, long MemoryRefreshes, long CaravanSearches, long Explorations = 0, long ExploreTiles = 0, long ThreatLists = 0,
    long EnemyReaches = 0, long TownRounds = 0, TimeSpan ExploreTime = default, TimeSpan ReachTime = default, TimeSpan TownTime = default)
{
    [ThreadStatic]
    private static long _targetLists, _targets, _memoryRefreshes, _caravanSearches, _explorations, _exploreTiles, _threatLists, _enemyReaches, _townRounds;

    [ThreadStatic]
    private static TimeSpan _exploreTime, _reachTime, _townTime;

    /// <summary>The work this thread has done so far.</summary>
    public static WorkCounters Current => new(
        _targetLists, _targets, _memoryRefreshes, _caravanSearches, _explorations, _exploreTiles, _threatLists, _enemyReaches, _townRounds, _exploreTime, _reachTime, _townTime);

    /// <summary>The counts on one line, without the times: what a test pins.</summary>
    public string Counts =>
        $"target lists {TargetLists}, targets {Targets}, memory refreshes {MemoryRefreshes}, caravan searches {CaravanSearches}, explorations {Explorations}, "
        + $"explore tiles {ExploreTiles}, threat lists {ThreatLists}, enemy reaches {EnemyReaches}, town rounds {TownRounds}";

    internal static void TargetList() => _targetLists++;

    internal static void Target() => _targets++;

    internal static void MemoryRefresh() => _memoryRefreshes++;

    internal static void CaravanSearch() => _caravanSearches++;

    /// <summary>A search for ground to explore that looked at <paramref name="tiles"/> tiles, begun at the stopwatch timestamp <paramref name="started"/>.</summary>
    internal static void Exploration(int tiles, long started)
    {
        _explorations++;
        _exploreTiles += tiles;
        _exploreTime += WorkClock.Since(started);
    }

    internal static void ThreatList() => _threatLists++;

    internal static void EnemyReach(long started)
    {
        _enemyReaches++;
        _reachTime += WorkClock.Since(started);
    }

    internal static void TownRound(long started)
    {
        _townRounds++;
        _townTime += WorkClock.Since(started);
    }

    public static WorkCounters operator +(WorkCounters a, WorkCounters b) => new(
        a.TargetLists + b.TargetLists, a.Targets + b.Targets, a.MemoryRefreshes + b.MemoryRefreshes, a.CaravanSearches + b.CaravanSearches,
        a.Explorations + b.Explorations, a.ExploreTiles + b.ExploreTiles, a.ThreatLists + b.ThreatLists, a.EnemyReaches + b.EnemyReaches,
        a.TownRounds + b.TownRounds, a.ExploreTime + b.ExploreTime, a.ReachTime + b.ReachTime, a.TownTime + b.TownTime);

    public static WorkCounters operator -(WorkCounters a, WorkCounters b) => new(
        a.TargetLists - b.TargetLists, a.Targets - b.Targets, a.MemoryRefreshes - b.MemoryRefreshes, a.CaravanSearches - b.CaravanSearches,
        a.Explorations - b.Explorations, a.ExploreTiles - b.ExploreTiles, a.ThreatLists - b.ThreatLists, a.EnemyReaches - b.EnemyReaches,
        a.TownRounds - b.TownRounds, a.ExploreTime - b.ExploreTime, a.ReachTime - b.ReachTime, a.TownTime - b.TownTime);
}
