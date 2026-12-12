using EternalWars.Core.Events;

namespace EternalWars.Core.Tests.Events;

public class EventBusTests
{
    private sealed record Ping(int Value) : IEvent;

    private sealed record Pong(int Value) : IEvent;

    [Fact]
    public void Publish_DeliversToMatchingSubscribersInSubscriptionOrder()
    {
        var bus = new EventBus();
        var log = new List<string>();
        bus.Subscribe<Ping>(e => log.Add($"a{e.Value}"));
        bus.Subscribe<Pong>(e => log.Add($"pong{e.Value}"));
        bus.Subscribe<Ping>(e => log.Add($"b{e.Value}"));

        bus.Publish(new Ping(1));

        Assert.Equal(["a1", "b1"], log);
    }

    [Fact]
    public void Subscribe_ToIEvent_ReceivesEverything()
    {
        var bus = new EventBus();
        var received = new List<IEvent>();
        bus.Subscribe<IEvent>(received.Add);

        bus.Publish(new Ping(1));
        bus.Publish(new Pong(2));

        Assert.Equal([new Ping(1), new Pong(2)], received);
    }

    [Fact]
    public void DisposingSubscription_StopsDelivery()
    {
        var bus = new EventBus();
        var count = 0;
        var subscription = bus.Subscribe<Ping>(_ => count++);

        bus.Publish(new Ping(1));
        subscription.Dispose();
        subscription.Dispose();
        bus.Publish(new Ping(2));

        Assert.Equal(1, count);
    }

    [Fact]
    public void EventsPublishedDuringDispatch_AreQueuedBreadthFirst()
    {
        var bus = new EventBus();
        var log = new List<string>();
        bus.Subscribe<Ping>(e =>
        {
            log.Add("first handler");
            bus.Publish(new Pong(e.Value));
        });
        bus.Subscribe<Ping>(_ => log.Add("second handler"));
        bus.Subscribe<Pong>(_ => log.Add("pong"));

        bus.Publish(new Ping(1));

        Assert.Equal(["first handler", "second handler", "pong"], log);
    }

    [Fact]
    public void UnsubscribingDuringDispatch_SkipsLaterHandlerForSameEvent()
    {
        var bus = new EventBus();
        var secondCalled = false;
        IDisposable? second = null;
        bus.Subscribe<Ping>(_ => second!.Dispose());
        second = bus.Subscribe<Ping>(_ => secondCalled = true);

        bus.Publish(new Ping(1));

        Assert.False(secondCalled);
    }

    [Fact]
    public void AThrowingHandler_StopsNeitherTheEventsOtherHandlers_NorTheQueuedEvents_AndItsExceptionReachesThePublisher()
    {
        var bus = new EventBus();
        var log = new List<string>();
        bus.Subscribe<Ping>(_ =>
        {
            log.Add("first");
            bus.Publish(new Pong(1));
            throw new InvalidOperationException("boom");
        });
        bus.Subscribe<Ping>(_ => log.Add("second"));
        bus.Subscribe<Pong>(e => log.Add($"pong{e.Value}"));

        var e = Assert.Throws<InvalidOperationException>(() => bus.Publish(new Ping(1)));

        Assert.Equal("boom", e.Message);
        Assert.Contains(nameof(AThrowingHandler_StopsNeitherTheEventsOtherHandlers_NorTheQueuedEvents_AndItsExceptionReachesThePublisher), e.StackTrace);
        Assert.Equal(["first", "second", "pong1"], log);
    }

    [Fact]
    public void AHandlerThrowingOnAQueuedEvent_LetsTheRestOfTheQueueRun_AndThrowsAtTheOutermostPublish()
    {
        var bus = new EventBus();
        var log = new List<string>();
        var returned = false;
        bus.Subscribe<Ping>(_ =>
        {
            bus.Publish(new Pong(1)); // queued: nothing throws here
            bus.Publish(new Pong(2));
            returned = true;
        });
        bus.Subscribe<Pong>(e =>
        {
            log.Add($"pong{e.Value}");
            if (e.Value == 1)
            {
                throw new InvalidOperationException("boom");
            }
        });

        Assert.Throws<InvalidOperationException>(() => bus.Publish(new Ping(1)));

        Assert.True(returned);
        Assert.Equal(["pong1", "pong2"], log);
    }

    [Fact]
    public void SeveralThrowingHandlers_ThrowOneAggregate_InTheOrderTheyThrew()
    {
        var bus = new EventBus();
        bus.Subscribe<Ping>(_ =>
        {
            bus.Publish(new Pong(1));
            throw new InvalidOperationException("ping");
        });
        bus.Subscribe<Pong>(_ => throw new ArgumentException("pong"));

        var e = Assert.Throws<AggregateException>(() => bus.Publish(new Ping(1)));

        Assert.Collection(
            e.InnerExceptions,
            first => Assert.Equal("ping", Assert.IsType<InvalidOperationException>(first).Message),
            second => Assert.Equal("pong", Assert.IsType<ArgumentException>(second).Message));
    }

    [Fact]
    public void ABusWhoseHandlerPublishesOnAnotherBus_CountsThatBussFailuresOneByOne()
    {
        // The session's views hear the rules' events on a bus of their own, through a handler of the rules' bus.
        var views = new EventBus();
        views.Subscribe<Ping>(_ => throw new InvalidOperationException("first view"));
        views.Subscribe<Ping>(_ => throw new InvalidOperationException("second view"));
        var rules = new EventBus();
        rules.Subscribe<Ping>(views.Publish);

        var both = Assert.Throws<AggregateException>(() => rules.Publish(new Ping(1)));
        Assert.Equal(["first view", "second view"], both.InnerExceptions.Select(e => e.Message));
        Assert.All(both.InnerExceptions, e => Assert.IsType<InvalidOperationException>(e));

        var one = new EventBus();
        one.Subscribe<Ping>(_ => throw new KeyNotFoundException("only view"));
        var outer = new EventBus();
        outer.Subscribe<Ping>(one.Publish);
        Assert.Equal("only view", Assert.Throws<KeyNotFoundException>(() => outer.Publish(new Ping(1))).Message);
    }

    [Fact]
    public void TheBus_DeliversAgain_AfterAHandlerThrew()
    {
        var bus = new EventBus();
        var fails = true;
        var pongs = new List<int>();
        bus.Subscribe<Ping>(_ =>
        {
            bus.Publish(new Pong(0));
            if (fails)
            {
                throw new InvalidOperationException("boom");
            }
        });
        bus.Subscribe<Pong>(e => pongs.Add(e.Value));
        Assert.Throws<InvalidOperationException>(() => bus.Publish(new Ping(1)));

        fails = false;
        bus.Publish(new Pong(2));
        bus.Publish(new Ping(3));

        Assert.Equal([0, 2, 0], pongs);
    }

    [Fact]
    public void SubscriptionGroup_DisposesAllSubscriptions()
    {
        var bus = new EventBus();
        var count = 0;
        var group = new SubscriptionGroup();
        group.Add(bus.Subscribe<Ping>(_ => count++));
        group.Add(bus.Subscribe<IEvent>(_ => count++));

        group.Dispose();
        bus.Publish(new Ping(1));

        Assert.Equal(0, count);
    }

    [Fact]
    public void HandlersOfAnEventType_AreWorkedOutAgain_AfterEachSubscriptionChange()
    {
        var bus = new EventBus();
        var log = new List<string>();
        bus.Subscribe<Ping>(e => log.Add($"a{e.Value}"));
        bus.Publish(new Ping(1));

        var b = bus.Subscribe<IEvent>(e => log.Add($"b{e}"));
        bus.Publish(new Ping(2));
        bus.Publish(new Pong(3));

        b.Dispose();
        bus.Publish(new Ping(4));
        bus.Publish(new Pong(5));

        Assert.Equal(["a1", "a2", $"b{new Ping(2)}", $"b{new Pong(3)}", "a4"], log);
    }

    [Fact]
    public void KeptHandlers_StayInSubscriptionOrder_ThroughEverySubscriptionChange()
    {
        var bus = new EventBus();
        var log = new List<string>();
        var a = bus.Subscribe<Ping>(e => log.Add("a"));
        bus.Subscribe<Pong>(e => log.Add("pong"));
        bus.Publish(new Ping(1));
        bus.Publish(new Pong(1));

        var b = bus.Subscribe<IEvent>(e => log.Add("b"));
        bus.Subscribe<Ping>(e => log.Add("c"));
        bus.Publish(new Ping(2));
        bus.Publish(new Pong(2));
        a.Dispose();
        a.Dispose();
        bus.Publish(new Ping(3));
        b.Dispose();
        bus.Subscribe<IEvent>(e => log.Add("d"));
        bus.Publish(new Ping(4));
        bus.Publish(new Pong(4));

        Assert.Equal(["a", "pong", "a", "b", "c", "pong", "b", "b", "c", "c", "d", "pong", "d"], log);
    }

    [Fact]
    public void UnsubscribingAnotherHandlerAndSubscribingDuringDispatch_LeaveTheEventsOtherHandlersAsTheyWere()
    {
        var bus = new EventBus();
        var log = new List<string>();
        IDisposable? later = null;
        bus.Subscribe<Ping>(e =>
        {
            log.Add($"a{e.Value}");
            if (e.Value == 1)
            {
                later!.Dispose();
                bus.Subscribe<Ping>(n => log.Add($"new{n.Value}"));
            }
        });
        bus.Subscribe<Ping>(e => log.Add($"b{e.Value}"));
        later = bus.Subscribe<Ping>(e => log.Add($"c{e.Value}"));
        bus.Publish(new Ping(0));

        bus.Publish(new Ping(1));
        bus.Publish(new Ping(2));

        Assert.Equal(["a0", "b0", "c0", "a1", "b1", "a2", "b2", "new2"], log);
    }

    [Fact]
    public void SubscribingDuringDispatch_AppliesFromTheNextEvent()
    {
        var bus = new EventBus();
        var log = new List<string>();
        bus.Subscribe<Ping>(e =>
        {
            log.Add($"a{e.Value}");
            if (e.Value == 1)
            {
                bus.Subscribe<Ping>(late => log.Add($"late{late.Value}"));
                bus.Publish(new Ping(2)); // queued: dispatched after Ping 1, with the new handler
            }
        });

        bus.Publish(new Ping(1));

        Assert.Equal(["a1", "a2", "late2"], log);
    }
}
