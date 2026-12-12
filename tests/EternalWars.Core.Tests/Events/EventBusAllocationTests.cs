using EternalWars.Core.Events;

namespace EternalWars.Core.Tests.Events;

/// <summary>
/// Publishing a made event to subscribed handlers allocates nothing once warm (guardrail G6, ADR-539), also right after a subscription is added
/// or removed: each event type's handlers are kept, and a subscription change mends the kept lists it touches instead of dropping them all.
/// </summary>
public class EventBusAllocationTests
{
    private static readonly Ping Made = new(1);
    private static EventBus s_bus = null!;
    private static int s_heard;

    private sealed record Ping(int Value) : IEvent;

    private sealed record Pong(int Value) : IEvent;

    private static void Heard(Ping e) => s_heard += e.Value;

    private static void HeardAny(IEvent e) => s_heard++;

    private static void Ignore(Pong e)
    {
    }

    /// <summary>The bytes one publish of <see cref="Made"/> allocates (the bus has published it before).</summary>
    private static long OnePublish()
    {
        var before = GC.GetAllocatedBytesForCurrentThread();
        s_bus.Publish(Made);
        return GC.GetAllocatedBytesForCurrentThread() - before;
    }

    private static void Subscribed()
    {
        s_bus = new EventBus();
        s_bus.Subscribe<Ping>(Heard);
        s_bus.Subscribe<IEvent>(HeardAny);
        s_bus.Subscribe<Pong>(Ignore);
    }

    [Fact]
    public void Publish_ToSubscribedHandlers_AllocatesNothing()
    {
        Subscribed();

        Assert.Equal(0, Allocations.Of(static () => s_bus.Publish(Made)));
    }

    [Fact]
    public void Publish_RightAfterAnUnrelatedSubscribe_AllocatesNothing()
    {
        Subscribed();
        Allocations.Of(static () => s_bus.Publish(Made));
        s_bus.Subscribe<Pong>(Ignore);

        Assert.Equal(0, OnePublish());
    }

    [Fact]
    public void Publish_RightAfterSubscribingAndUnsubscribingItsOwnHandlers_AllocatesNothing()
    {
        Subscribed();
        Allocations.Of(static () => s_bus.Publish(Made));
        var added = s_bus.Subscribe<Ping>(Heard);
        Assert.Equal(0, OnePublish());

        added.Dispose();

        Assert.Equal(0, OnePublish());
    }
}
