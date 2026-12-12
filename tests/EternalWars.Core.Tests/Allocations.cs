namespace EternalWars.Core.Tests;

/// <summary>What a piece of work allocates on this thread once it is warm (guardrail G6 of the fourth code review).</summary>
internal static class Allocations
{
    /// <summary>The bytes <paramref name="work"/> allocates on its last run, after <paramref name="warmups"/> runs to fill caches and pools.</summary>
    public static long Of(Action work, int warmups = 3)
    {
        for (var i = 0; i < warmups; i++)
        {
            work();
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        work();
        return GC.GetAllocatedBytesForCurrentThread() - before;
    }
}
