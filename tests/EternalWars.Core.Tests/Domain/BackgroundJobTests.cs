using EternalWars.Core.Domain.Editing;
using EternalWars.Core.Domain.Game;
using EternalWars.Core.Generation;

namespace EternalWars.Core.Tests.Domain;

/// <summary>
/// The result inbox of the screens' background work (ADR-540): one request at a time, its outcome taken on the main thread, a request
/// given up dropped when it arrives, a failure handed back as it was. The work is run by hand where the order matters, so nothing here
/// depends on timing; the random maps made on a task are the maps made in place.
/// </summary>
public sealed class BackgroundJobTests
{
    /// <summary>A start that keeps the work for the test to run.</summary>
    private sealed class HandStart
    {
        public List<Action> Kept { get; } = [];

        public void Keep(Action work) => Kept.Add(work);
    }

    [Fact]
    public void TheOutcome_WaitsInTheInbox_UntilTaken()
    {
        var hand = new HandStart();
        var job = new BackgroundJob<int>(hand.Keep);

        Assert.True(job.Start(() => 42));
        Assert.True(job.Running);
        Assert.False(job.TryTake(out _)); // not run yet

        hand.Kept[0]();
        Assert.True(job.Running); // arrived, not taken
        Assert.True(job.TryTake(out var outcome));
        Assert.Equal(new JobOutcome<int>(42, null), outcome);
        Assert.False(job.Running);
        Assert.False(job.TryTake(out _));
    }

    [Fact]
    public void ASecondStart_WhileOneRuns_IsRefused()
    {
        var hand = new HandStart();
        var job = new BackgroundJob<string>(hand.Keep);
        job.Start(() => "first");

        Assert.False(job.Start(() => "second"));
        Assert.Single(hand.Kept);
        hand.Kept[0]();
        Assert.False(job.Start(() => "third")); // arrived but not taken: still the request's
        Assert.True(job.TryTake(out var outcome));
        Assert.Equal("first", outcome.Result);
        Assert.True(job.Start(() => "fourth"));
    }

    [Fact]
    public void ARequestGivenUp_IsDropped_EvenWhenItArrivesAfterTheNextOne()
    {
        var hand = new HandStart();
        var job = new BackgroundJob<string>(hand.Keep);
        job.Start(() => "given up");
        job.Cancel();
        Assert.False(job.Running);
        job.Start(() => "wanted");

        hand.Kept[1]();
        hand.Kept[0](); // the one given up comes last
        Assert.True(job.TryTake(out var outcome));
        Assert.Equal("wanted", outcome.Result);
        Assert.False(job.TryTake(out _));
    }

    [Fact]
    public void AnOutcome_ArrivedBeforeTheCancel_IsDroppedToo()
    {
        var hand = new HandStart();
        var job = new BackgroundJob<int>(hand.Keep);
        job.Start(() => 1);
        hand.Kept[0]();

        job.Cancel();
        Assert.False(job.Running);
        Assert.False(job.TryTake(out _));
    }

    [Fact]
    public void AFailure_ComesBack_AsTheExceptionItWas()
    {
        var hand = new HandStart();
        var job = new BackgroundJob<int>(hand.Keep);
        var thrown = new ArgumentException("Start slot 3 has no player.");
        job.Start(() => throw thrown);

        hand.Kept[0](); // nothing escapes the work
        Assert.True(job.TryTake(out var outcome));
        Assert.Same(thrown, outcome.Failure);
        Assert.False(job.Running);
    }

    /// <summary>Started from a thread of its own, as an app's main thread is, the work runs on the pool and not on that thread.</summary>
    [Fact]
    public async Task ByDefault_TheWorkRunsOnTheThreadPool()
    {
        var job = new BackgroundJob<(int Thread, bool Pooled)>();
        var caller = 0;
        var starter = new Thread(() =>
        {
            caller = Environment.CurrentManagedThreadId;
            job.Start(() => (Environment.CurrentManagedThreadId, Thread.CurrentThread.IsThreadPoolThread));
        });
        starter.Start();
        starter.Join();

        var outcome = await Taken(job);
        Assert.Null(outcome.Failure);
        Assert.True(outcome.Result.Pooled);
        Assert.NotEqual(caller, outcome.Result.Thread);
    }

    /// <summary>
    /// The generator's maps do not depend on the thread they are made on, nor on another being made beside them: a random map made on a task
    /// (two at once here) is the map made in place, by its digest.
    /// </summary>
    [Fact]
    public async Task ARandomMap_MadeOnATask_IsTheMapMadeInPlace()
    {
        var template = TemplateEditorSession.Blank();
        var inPlace = GameStateDigest.Compute(EditorMapGenerator.Generate(template, 72, 7).Scenario);
        var first = new BackgroundJob<EditorMap>();
        var second = new BackgroundJob<EditorMap>();
        first.Start(() => EditorMapGenerator.Generate(template, 72, 7));
        second.Start(() => EditorMapGenerator.Generate(template, 72, 7));

        foreach (var job in new[] { first, second })
        {
            var outcome = await Taken(job);
            Assert.Null(outcome.Failure);
            Assert.Equal(inPlace, GameStateDigest.Compute(outcome.Result!.Scenario));
        }
    }

    /// <summary>The outcome of a job run on the thread pool, read as a frame would read it; fails after a minute.</summary>
    private static async Task<JobOutcome<T>> Taken<T>(BackgroundJob<T> job)
    {
        var until = DateTime.UtcNow.AddMinutes(1);
        JobOutcome<T> outcome;
        while (!job.TryTake(out outcome))
        {
            Assert.True(DateTime.UtcNow < until, "The job's outcome never arrived.");
            await Task.Delay(10, TestContext.Current.CancellationToken);
        }

        return outcome;
    }
}
