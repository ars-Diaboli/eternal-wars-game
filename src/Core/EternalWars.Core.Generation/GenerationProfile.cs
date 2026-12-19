using EternalWars.Core.Domain.Common;

namespace EternalWars.Core.Generation;

/// <summary>
/// How long each stage of the generator took, for every attempt made while <see cref="Collect"/> runs (<c>sim generate --profile</c>, ADR-521).
/// The attempts of <see cref="MapGenerator.GenerateBest"/> that run side by side report here too; the times are this machine's and an
/// attempt beside others is slower than one alone. Nothing is timed outside <see cref="Collect"/>.
/// </summary>
public sealed class GenerationProfile
{
    private static readonly AsyncLocal<GenerationProfile?> Collecting = new();
    private readonly Lock _gate = new();
    private readonly List<StageTime> _stages = [];

    /// <summary>One stage of one attempt, in the order the stages ran, with the problems the attempt met in it.</summary>
    public sealed record StageTime(ulong AttemptSeed, string Stage, TimeSpan Time, IReadOnlyList<string> Problems);

    /// <summary>Every stage timed so far, each attempt's in their order.</summary>
    public IReadOnlyList<StageTime> Stages
    {
        get
        {
            lock (_gate)
            {
                return [.. _stages];
            }
        }
    }

    /// <summary>Runs <paramref name="generate"/> and returns the stages of every map generated inside it.</summary>
    public static GenerationProfile Collect(Action generate)
    {
        ArgumentNullException.ThrowIfNull(generate);
        var profile = new GenerationProfile();
        profile.Measure(generate);
        return profile;
    }

    /// <summary>Collect into a profile whose stage snapshots can be read while generation runs.</summary>
    public void Measure(Action generate)
    {
        var previous = Collecting.Value;
        Collecting.Value = this;
        try
        {
            generate();
        }
        finally
        {
            Collecting.Value = previous;
        }
    }

    /// <summary>The clock of one attempt, or null when nothing collects.</summary>
    internal static Clock? Start(ulong attemptSeed) => Collecting.Value is { } profile ? new Clock(profile, attemptSeed) : null;

    /// <summary>
    /// Times the stages of one attempt: each <see cref="Stage"/> call ends the stage that ran since the last one, and takes the problems the
    /// map listed since then.
    /// </summary>
    internal sealed class Clock(GenerationProfile profile, ulong attemptSeed)
    {
        private long _mark = WorkClock.Now();
        private int _problems;

        public void Stage(string name, GeneratedMap? map = null)
        {
            var now = WorkClock.Now();
            var problems = map is null ? [] : map.Problems.Skip(_problems).ToList();
            _problems += problems.Count;
            lock (profile._gate)
            {
                profile._stages.Add(new StageTime(attemptSeed, name, WorkClock.Between(_mark, now), problems));
            }

            _mark = now;
        }
    }
}
