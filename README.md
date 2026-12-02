# Event Bus

Typed, zero-allocation event bus for Unity with compile-time separation between
publishers and listeners, read-only struct delivery, and safe pooled event data.

## Features

- Compile-time publisher and listener isolation via separate assemblies.
- Collision-free typed and void event keys with optional debug names.
- Fast O(1) dispatch without dictionary lookups or per-publish allocations.
- Zero-copy read-only struct payloads.
- Allocation-free stateful subscriptions.
- Scoped subscription management to prevent forgotten unsubscriptions.
- Pooled, read-only collection views with debug lifetime checks.
- Safe re-entrant publishing and mid-dispatch subscription changes with FIFO order.

## Requirements

| Component | Purpose |
| --- | --- |
| Unity 6000.3+ | version from `package.json` |
| External packages | none |

## Installation

Add the package to `Packages/manifest.json`:

```json
{
  "dependencies": {
    "com.egorlin.eventbus": "https://github.com/egorlin/com.egorlin.eventbus.git#2.0.0"
  }
}
```

## Assemblies

The package is split into four runtime assemblies so feature modules only see the
capabilities they own (for example, Gameplay references `.publisher`, UI references
`.listener`, and your composition root references `.bus`):

| Assembly | Contents | References |
| --- | --- | --- |
| `com.egorlin.eventbus` | `KeyEvent`, `KeyEvent<T>`, `EventCallback<T>`, `EventBuffer<T>`, `ReadOnlyEventList<T>`, `EventSubscription`, `SubscriptionBag` | *(none)* |
| `com.egorlin.eventbus.publisher` | `IEventBusPublisher` | `com.egorlin.eventbus` |
| `com.egorlin.eventbus.listener` | `IEventBusListener`, `SubscriptionScope`, `EventBusListenerExtensions` | `com.egorlin.eventbus` |
| `com.egorlin.eventbus.bus` | `EventBus` | `eventbus`, `publisher`, `listener` |
| `com.egorlin.eventbus.tests` | EditMode NUnit tests (`UNITY_INCLUDE_TESTS`) | all 4 runtime assemblies |

## Quick start

### 1. Define event keys

```csharp
using EgorLin.EventBus.Buffers;
using EgorLin.EventBus.Keys;

public readonly struct EventEnergyChanged
{
    public readonly float Progress;

    public EventEnergyChanged(float progress)
    {
        Progress = progress;
    }
}

public static class KeysEvents
{
    public static readonly KeyEvent OnCameraChanged = KeyEvent.Create("OnCameraChanged");
    public static readonly KeyEvent<EventEnergyChanged> OnEnergyChanged = KeyEvent<EventEnergyChanged>.Create("OnEnergyChanged");
    public static readonly KeyEvent<ReadOnlyEventList<int>> OnBatch = KeyEvent<ReadOnlyEventList<int>>.Create("OnBatch");
}
```

`debugName` is optional and only stored under `#if UNITY_EDITOR || DEBUG` for
`ToString()` diagnostics. Keys remain 4-byte structs in Release builds.

### 2. Wire the bus

```csharp
using EgorLin.EventBus.Bus;

var bus = new EventBus();
IEventBusPublisher publisher = bus;
IEventBusListener listener = bus;
```

Or bind `EventBus` as a singleton implementing `IEventBusPublisher` and
`IEventBusListener` in your DI container.

### 3. Publish events

```csharp
publisher.Publish(KeysEvents.OnCameraChanged);
publisher.Publish(KeysEvents.OnEnergyChanged, new EventEnergyChanged(0.5f));
```

Publishing an unsubscribed key (or an uninitialized `default` key) is a fast no-op.

### 4. Subscribe with `SubscriptionScope` (recommended)

`SubscriptionScope` wraps `IEventBusListener` and `SubscriptionBag` so you cannot
forget to track a subscription, and `Clear()` lets you reuse the same scope across
`OnStart()` / `OnStop()` cycles:

```csharp
using EgorLin.EventBus.Bus;

public sealed class EnergyPresenter
{
    private readonly SubscriptionScope _subscriptions;

    public EnergyPresenter(IEventBusListener listener)
    {
        _subscriptions = listener.CreateScope();
    }

    public void OnStart()
    {
        // Zero-allocation stateful overloads (static lambdas + this)
        _subscriptions.Subscribe(KeysEvents.OnCameraChanged, this, static self => self.HandleCamera());
        _subscriptions.Subscribe(KeysEvents.OnEnergyChanged, this, static (EnergyPresenter self, in EventEnergyChanged data) => self.HandleEnergy(in data));

        // Direct overloads are also supported
        _subscriptions.Subscribe(KeysEvents.OnCameraChanged, HandleCamera);
    }

    public void OnStop()
    {
        _subscriptions.Clear();
    }

    private void HandleCamera() { }
    private void HandleEnergy(in EventEnergyChanged data) { }
}
```

### 5. Standalone `EventSubscription` and `SubscriptionBag`

```csharp
using EgorLin.EventBus.Subscriptions;

// Single subscription (16-byte readonly struct, zero heap allocation)
using EventSubscription sub = listener.Subscribe(KeysEvents.OnCameraChanged, HandleCamera);

// Manual bag
using var bag = new SubscriptionBag();
listener.Subscribe(KeysEvents.OnCameraChanged, HandleCamera).AddTo(bag);
bag.Clear(); // unsubscribes all and stays reusable until Dispose()
```

Double-`Dispose()` and `default(EventSubscription).Dispose()` are safe no-ops.

## Passing collections safely

Use `EventBuffer<T>` on the publisher side and `ReadOnlyEventList<T>` inside
event structs so listeners cannot mutate the collection or silently read stale
pooled memory.

### Pooled one-shot publish

```csharp
using var buffer = EventBuffer<int>.Rent();
buffer.Add(10);
buffer.Add(20);

publisher.Publish(KeysEvents.OnBatch, buffer.AsReadOnly());
```

### Reusable per-frame buffer

```csharp
private readonly EventBuffer<int> _updates = new(64);

public void Update()
{
    _updates.Clear();
    _updates.Add(1);
    _updates.Add(2);

    publisher.Publish(KeysEvents.OnBatch, _updates.AsReadOnly());
}
```

### Reading in listeners

```csharp
private void HandleBatch(in ReadOnlyEventList<int> items)
{
    for (var i = 0; i < items.Count; i++)
    {
        ref readonly var item = ref items[i];
    }

    foreach (ref readonly var item in items)
    {
        // zero-alloc struct enumerator
    }
}
```

If a listener needs to retain items past the callback, copy explicitly with
`items.ToArray()` or `items.CopyTo(list)`. Under `#if UNITY_EDITOR || DEBUG`,
reading a `ReadOnlyEventList<T>` after its backing `EventBuffer<T>` was modified,
cleared, or disposed throws `InvalidOperationException`.

## Behavior, threading, and diagnostics

- **Order & mutation:** Listeners run in FIFO subscription order. Re-entrant
  `Publish` on the same key is supported. Listeners removed during `Publish` are
  skipped if not yet invoked and compacted when the outermost `Publish` unwinds;
  listeners added during `Publish` run starting on the next `Publish`.
- **Threading:** `EventBus`, `SubscriptionScope`, `SubscriptionBag`, and
  `EventBuffer<T>` are designed for Unity's main thread (not thread-safe).
  `KeyEvent.Create` / `KeyEvent<T>.Create` ID generation is thread-safe.
- **Teardown & diagnostics:** `EventBus.Clear()` / `EventBus.Dispose()` removes
  all listeners (safe even mid-`Publish`). Under `#if UNITY_EDITOR || DEBUG`,
  `bus.GetListenerCount(key)` and `bus.TotalListenerCount` report live counts.
