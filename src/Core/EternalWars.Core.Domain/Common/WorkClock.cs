using System.Diagnostics;

namespace EternalWars.Core.Domain.Common;

/// <summary>
/// The one clock the rules and the generator read (ADR-521): how long their own work took, for a profile (<c>WorkCounters</c>, the path
/// finder's and the battle estimator's counters, the generator's stages), never for a decision. <c>Stopwatch</c> and the other
/// clocks are banned in these projects (RS0030), so the time is read here or not at all.
/// </summary>
public static class WorkClock
{
#pragma warning disable RS0030 // the one place the clock is read: time spent, for profiles only
    /// <summary>A mark to measure from.</summary>
    public static long Now() => Stopwatch.GetTimestamp();

    /// <summary>The time since a mark.</summary>
    public static TimeSpan Since(long mark) => Stopwatch.GetElapsedTime(mark);

    /// <summary>The time between two marks.</summary>
    public static TimeSpan Between(long from, long to) => Stopwatch.GetElapsedTime(from, to);
#pragma warning restore RS0030
}
