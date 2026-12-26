# Event system (custom pub/sub)

All state changes are announced through `EternalWars.Core.Events`: a small, dependency-free, deterministic
publish/subscribe layer.

## Building blocks

| Type | Role |
|---|---|
| `IEvent` | marker for all events |
| `IEventHandler<in T>` | `void Handle(T @event)` |
| `IEventPublisher` | `Publish<T>(T)`: what Domain services depend on |
| `IEventSubscriber` | `IDisposable Subscribe<T>(IEventHandler<T>)`: what views and handlers depend on |
| `IEventBus` / `EventBus` | both; only composition roots (`GameSession`, `MapEditorSession`, app `Main`) see it |
| `subscriber.Subscribe<T>(Action<T>)` | delegate shortcut (`EventSubscriberExtensions`) |
| `SubscriptionGroup` | disposes many subscriptions at once |
| `node.SubscribeWhileInTree<T>(events, handler)` | Godot.Shared; subscribed while the node is in the tree (from now, or when it enters), disposed when it leaves, subscribed again if it comes back; subscribe on a node that goes away with what the handler keeps alive, not on a root that never leaves |

## Semantics (guaranteed, covered by `EventBusTests` and `EventBusAllocationTests`)

| Rule | Why |
|---|---|
| **Synchronous**: handlers run inside `Publish`, on the caller's thread. | Turn-based; deterministic. |
| **Subscription order**: handlers run in the order they subscribed. | Determinism; predictable UI layering. |
| **Polymorphic**: a handler for `T` receives every event assignable to `T`; `Subscribe<IEvent>` sees all. | Logging, debug panels. |
| **Breadth-first re-entrancy**: events published by a handler are queued until the current event has reached *all* handlers. | Every listener sees `A` before anything caused by `A`. |
| **(Un)subscribe during dispatch** takes effect from the next event; a handler disposed mid-dispatch is skipped. | Views can unsubscribe themselves. |
| **Dispatch goes on, then throws**: a throwing handler stops neither the event's other handlers nor the queued events; once the queue is empty the outermost `Publish` throws: one exception as thrown (its stack kept), several as one `AggregateException` in the order they were thrown (a handler that publishes on another bus and gets its `AggregateException` adds that bus's failures one by one, so several failing count as if they were its own). The bus works on afterwards. A handler throws after the state changed: an undo step whose view throws is done though the history does not count it. | The state has already changed: dropping reactions would leave views and services (memory, visibility) out of step with it, while the bug still surfaces. |
| **Not thread-safe.** | Single-threaded simulation ([architecture §5](architecture.md#5-threading-model)). |
| **No priorities**, on purpose. | If two handlers must be ordered, make one publish a follow-up event. |
| **A publish allocates nothing** once an event type has been published: its handlers are kept, and a subscription added or removed mends the kept lists it belongs in (a new array, never a changed one) instead of dropping them (ADR-539, `EventBusAllocationTests`). | Events are published on every step of a battle and every hero move. |

## Conventions
- Events are **facts in the past tense** (`HeroMoved`, `DayStarted`). Requests are commands (`GameCommand`, via
  `GameSession.Execute`), never events.
- Events are **immutable `sealed record`s** carrying ids and values, not mutable domain objects (read-only lists of
  values are fine).
- Carry enough for a view to update without querying state when practical (`ResourcesChanged` has `Previous` and
  `Current`).
- **Publish after mutating**: when a handler runs, `GameState` already reflects the event.
- **Events tell, they never ask**: a rule that needs another service to change state calls it (a narrow interface such as
  `IFogRevealer`) and then publishes its own event; nothing relies on a handler to make an event come true (ADR-214).
- **Every event declares who may learn of it** with `[SeenBy(Audience.…)]` (ADR-202): `Everyone`, `Owner` (the player its `Player` /
  `Owner` property names), `Witnesses` (the players who see a hero it names, or naming none an object it names), `BattleSides`,
  `Special` (decided in `PlayerViewFeed.ShowsSpecial`) or `Nobody` (map-script internals, editor events). A LAN host passes an event
  to a client only when the client's player is in its audience; an event without the attribute reaches no client, and
  `EventAudienceTests` fails for it.
- **Core handlers use the event's data, not current state** (`VisibilityService` reveals around `HeroMoved.To`, not
  the hero's position): with breadth-first queuing the state may have moved on by the time they run.
- Core handlers (`VisibilityService`) are subscribed **before** any view, so their follow-ups (`TilesRevealed`) are
  queued before views react to the original event. `GameSession.Events` is a bus of its own for everyone outside the rules (views,
  tools, a LAN host), fed by the rules' bus after every rule has heard each event; `GameSession.Unheard()` leaves those subscribers
  out for a while (the replay viewer's jumps, ADR-234) while the rules still hear everything. What a view throws while a command runs
  (or the game starts) never reaches the rules (ADR-524): the other views still hear every event, the rules finish the command, `Execute`
  logs it and settles the game, then throws what the views threw (one as itself, several as one `AggregateException`); a view's
  `CommandRefusedException` is not a refusal. Outside a command (a LAN client's updates from its host) a view's failure is one more
  failure of the rules' bus, thrown once its publish is done.
- A nested `Execute` during start, command execution or view dispatch returns a rejection. A rule refusing after publishing an event throws an invariant failure. Views schedule follow-up input after dispatch.
- **A view hears its own turn's battle and question** (ADR-366): on a simultaneous day each open turn has its own battle and question, and
  a command's events are published while the game is in that command's turn. A view that shows a battle or a question hears only its own
  turn's: `BattleView3D` the events while `GameState.SlotPlayer` is the turn whose battle it opened, the HUD's question panels while
  `GameSession.InShownTurn`; the map's events are everyone's.
- Animation gating (delaying presentation until an animation ends) belongs in a Tier 2 queue (as in `BattleView3D`),
  never in the core bus. On the adventure map a window or line that answers a move's event waits in `MapViewContext.AfterPlayback`
  until the hero has walked there (ADR-754). A person's walk needs no queue for the rest: `HeroWalks` runs each step in the rules only when
  the hero gets to it (ADR-761).

## Where events live
- Game and editor events: `src/Core/EternalWars.Core.Domain/Events/*Events.cs`, one file per area (Turn, GameFlow,
  Economy, Hero, Army, Artifact, Magic, MapObject, Town, Battle, Visibility, Decision, Editor). Template editor:
  `TemplateChanged` in `Core.Generation/TemplateEditorSession.cs`.
- Every event has an XML doc comment saying when it fires and what precedes or follows it; **write one for each new
  event**, with the ADR id. To find the publisher, search for `new EventName(`.

## Ordering guarantees views rely on

| Sequence | Order |
|---|---|
| Any accepted command | its events … → `CommandExecuted` last (command already in `CommandLog`; autosave hooks here) |
| Map object visit | `MapObjectVisited` first, then the outcome events (or `DecisionRequested`) |
| Choice needed | `DecisionRequested` … `DecisionResolved`, then the answer's effects; a decision they open (a level-up, a battle) is requested after it. A refused answer publishes nothing. A battle's `DecisionResolved(BattleDecision)` comes after `BattleEnded` and its map consequences |
| Battle end | `BattleEnded` → survivors' `ArmyChanged` → `UndeadRaised` → experience / level-up → `DecisionResolved` |
| Governor beaten or dismissed | `GovernorChanged` of the town it governed → its `HeroDefeated` or `HeroDismissed` |
| Garrison hero beaten | `HeroDefeated` with its `Town` → the town's `ObjectOwnerChanged` |
| Player eliminated | its `HeroDefeated`, then an `ObjectOwnerChanged` for each thing it owned (its towns, mines, dwellings, providers, garrisons, kind by kind) → `PlayerDefeated` |
| Object replaced in place (same id) | `MapObjectChanged`, then its owner event (e.g. `DepositBought` → `MapObjectChanged` → `ObjectOwnerChanged`) |
| Object gone | `MapObjectRemoved` before the event that explains it (`HeroFreed`, `BorderGuardPassed`, ...) |
| Garrison / army | `GarrisonChanged` and `ArmyChanged` always carry all seven slots |
| A hero's artifacts | the events that say how (`ArtifactGained`, `ArtifactEquipped`, `ArtifactLost`, `RelicAssembled`, ...), then one `HeroArtifactsChanged` per hero changed, whoever changed them: views of a hero's artifacts refresh on it alone |
| Fog | `KnownObjectsChanged`: views re-read `GameState.Memory`; a null entry means "no longer there". An event that changes a remembered part of an object (its owner, definition or `ObjectLook`, ADR-541) is one `VisibilityService` handles, so whoever sees the object reads it again |

## Example

```csharp
// Core service: validate, mutate, publish.
hero.Position = target;
hero.MovementPoints -= cost;
events.Publish(new HeroMoved(hero.Id, from, target, hero.MovementPoints));

// Godot view: subscription dropped automatically when the node leaves the tree.
this.SubscribeWhileInTree<HeroMoved>(session.Events, e =>
{
    if (e.Hero == hero.Id)
        CreateTween().TweenProperty(this, "position", MapSpace.ToWorld(e.To), 0.15f);
});

// Core rules reacting to other rules: the service lists its own subscriptions; GameSession calls SubscribeTo before any view subscribes.
public sealed class VisibilityService(GameState state, IEventPublisher events)
    : IEventHandler<GameStarted>, IEventHandler<HeroMoved>, ...
{
    internal void SubscribeTo(IEventSubscriber bus)
    {
        bus.Subscribe<GameStarted>(this);
        bus.Subscribe<HeroMoved>(this); // ... in a fixed order: it is the order handlers of one event run in
    }

    public void Handle(HeroMoved e) => RevealAround(state.GetHero(e.Hero), e.To); // publishes TilesRevealed
}
```
