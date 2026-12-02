using System;
using System.Collections.Generic;
using EgorLin.EventBus.Buffers;
using EgorLin.EventBus.Keys;
using EgorLin.EventBus.Subscriptions;
using NUnit.Framework;

namespace EgorLin.EventBus.Tests
{
    [TestFixture]
    public class EventBusTests
    {
        private readonly struct LargePayload
        {
            public readonly int Id;
            public readonly long Timestamp;
            public readonly ReadOnlyEventList<int> Items;

            public LargePayload(int id, long timestamp, ReadOnlyEventList<int> items)
            {
                Id = id;
                Timestamp = timestamp;
                Items = items;
            }
        }

        private sealed class CounterState
        {
            public int VoidCount;
            public int TypedSum;
        }

        [Test]
        public void PublishAndSubscribe_VoidAndLargeStructWithBuffer_Works()
        {
            var bus = new EventBus.Bus.EventBus();
            var voidKey = KeyEvent.Create("BasicVoid");
            var typedKey = KeyEvent<LargePayload>.Create("BasicTyped");

            var voidCount = 0;
            var receivedId = 0;
            var receivedItemSum = 0;

            using var subVoid = bus.Subscribe(voidKey, () => voidCount++);
            using var subTyped = bus.Subscribe(typedKey, (in LargePayload payload) =>
            {
                receivedId = payload.Id;
                foreach (ref readonly var item in payload.Items)
                {
                    receivedItemSum += item;
                }
            });

            bus.Publish(voidKey);
            Assert.AreEqual(1, voidCount);

            using (var buffer = EventBuffer<int>.Rent())
            {
                buffer.Add(10);
                buffer.Add(20);
                buffer.Add(30);

                bus.Publish(typedKey, new LargePayload(7, 12345L, buffer.AsReadOnly()));
            }

            Assert.AreEqual(7, receivedId);
            Assert.AreEqual(60, receivedItemSum);
        }

        [Test]
        public void StatefulSubscribe_InvokesWithExactStateAndUnsubscribes()
        {
            var bus = new EventBus.Bus.EventBus();
            var voidKey = KeyEvent.Create("StatefulVoid");
            var typedKey = KeyEvent<int>.Create("StatefulTyped");
            var state = new CounterState();

            var subVoid = bus.Subscribe(voidKey, state, static s => s.VoidCount++);
            var subTyped = bus.Subscribe(typedKey, state, static (CounterState s, in int value) => s.TypedSum += value);

            bus.Publish(voidKey);
            bus.Publish(typedKey, 15);
            Assert.AreEqual(1, state.VoidCount);
            Assert.AreEqual(15, state.TypedSum);

            subVoid.Dispose();
            subTyped.Dispose();

            bus.Publish(voidKey);
            bus.Publish(typedKey, 20);
            Assert.AreEqual(1, state.VoidCount);
            Assert.AreEqual(15, state.TypedSum);
        }

        [Test]
        public void MultipleListeners_InvokeInFifoOrder_AndPreserveOrderOnRemoval()
        {
            var bus = new EventBus.Bus.EventBus();
            var key = KeyEvent<int>.Create("Fifo");
            var order = new List<int>();

            var sub1 = bus.Subscribe(key, (in int _) => order.Add(1));
            var sub2 = bus.Subscribe(key, (in int _) => order.Add(2));
            var sub3 = bus.Subscribe(key, (in int _) => order.Add(3));

            bus.Publish(key, 0);
            Assert.AreEqual(new[] { 1, 2, 3 }, order.ToArray());

            sub2.Dispose();
            order.Clear();

            bus.Publish(key, 0);
            Assert.AreEqual(new[] { 1, 3 }, order.ToArray());

            sub1.Dispose();
            sub3.Dispose();
        }

        [Test]
        public void DuplicateSubscriptions_InvokeTwice_AndDisposeIndependently()
        {
            var bus = new EventBus.Bus.EventBus();
            var key = KeyEvent.Create("Duplicate");
            var hits = 0;
            Action callback = () => hits++;

            var sub1 = bus.Subscribe(key, callback);
            var sub2 = bus.Subscribe(key, callback);

            bus.Publish(key);
            Assert.AreEqual(2, hits);

            sub1.Dispose();
            bus.Publish(key);
            Assert.AreEqual(3, hits);

            sub2.Dispose();
            bus.Publish(key);
            Assert.AreEqual(3, hits);
        }

        [Test]
        public void Regression_UnsubscribeAllThenPublishThenResubscribe_DoesNotThrow()
        {
            var bus = new EventBus.Bus.EventBus();
            var voidKey = KeyEvent.Create("RegEmptyVoid");
            var typedKey = KeyEvent<int>.Create("RegEmptyTyped");

            var subVoid = bus.Subscribe(voidKey, () => { });
            var subTyped = bus.Subscribe(typedKey, (in int _) => { });

            subVoid.Dispose();
            subTyped.Dispose();

            bus.Publish(voidKey);
            bus.Publish(typedKey, 1);

            var voidHits = 0;
            var typedHits = 0;

            using var subVoid2 = bus.Subscribe(voidKey, () => voidHits++);
            using var subTyped2 = bus.Subscribe(typedKey, (in int v) => typedHits += v);

            bus.Publish(voidKey);
            bus.Publish(typedKey, 5);

            Assert.AreEqual(1, voidHits);
            Assert.AreEqual(5, typedHits);
        }

        [Test]
        public void Regression_ReentrantPublishOnSameKey_PreservesAllListeners()
        {
            var bus = new EventBus.Bus.EventBus();
            var voidKey = KeyEvent.Create("ReentrantVoid");
            var typedKey = KeyEvent<int>.Create("ReentrantTyped");

            var voidCalls = 0;
            var didRecurseVoid = false;

            using var v1 = bus.Subscribe(voidKey, () =>
            {
                voidCalls++;
                if (!didRecurseVoid)
                {
                    didRecurseVoid = true;
                    bus.Publish(voidKey);
                }
            });
            using var v2 = bus.Subscribe(voidKey, () => voidCalls++);

            bus.Publish(voidKey);
            Assert.AreEqual(4, voidCalls);

            // Both listeners must still be active on subsequent publish
            bus.Publish(voidKey);
            Assert.AreEqual(6, voidCalls);

            var typedCalls = 0;
            var didRecurseTyped = false;

            using var t1 = bus.Subscribe(typedKey, (in int v) =>
            {
                typedCalls += v;
                if (!didRecurseTyped)
                {
                    didRecurseTyped = true;
                    bus.Publish(typedKey, 10);
                }
            });
            using var t2 = bus.Subscribe(typedKey, (in int v) => typedCalls += v);

            bus.Publish(typedKey, 1);
            Assert.AreEqual(22, typedCalls);

            bus.Publish(typedKey, 1);
            Assert.AreEqual(24, typedCalls);
        }

        [Test]
        public void MutateDuringPublish_RemoveSubsequentAndAddNew_BehavesSafely()
        {
            var bus = new EventBus.Bus.EventBus();
            var key = KeyEvent.Create("MutateDuringPublish");

            var log = new List<string>();
            EventSubscription sub2 = default;
            EventSubscription sub3 = default;

            var sub1 = bus.Subscribe(key, () =>
            {
                log.Add("1");
                sub2.Dispose();
                sub3 = bus.Subscribe(key, () => log.Add("3"));
            });
            sub2 = bus.Subscribe(key, () => log.Add("2"));

            bus.Publish(key);
            Assert.AreEqual(new[] { "1" }, log.ToArray());

            log.Clear();
            bus.Publish(key);
            Assert.AreEqual(new[] { "1", "3" }, log.ToArray());

            sub1.Dispose();
            sub3.Dispose();
        }

        [Test]
        public void ClearDuringPublish_StopsRemainingAndAllowsFutureSubscriptions()
        {
            var bus = new EventBus.Bus.EventBus();
            var key = KeyEvent.Create("ClearMidPublish");
            var secondCalled = false;

            bus.Subscribe(key, () => bus.Clear());
            bus.Subscribe(key, () => secondCalled = true);

            bus.Publish(key);
            Assert.IsFalse(secondCalled);

            var afterHits = 0;
            using var subAfter = bus.Subscribe(key, () => afterHits++);
            bus.Publish(key);
            Assert.AreEqual(1, afterHits);
        }

        [Test]
        public void Guards_InvalidKeysAndNullCallbacks_ThrowWithoutLeaking()
        {
            var bus = new EventBus.Bus.EventBus();
            KeyEvent invalidVoid = default;
            KeyEvent<int> invalidTyped = default;

            Assert.Throws<ArgumentException>(() => bus.Subscribe(invalidVoid, () => { }));
            Assert.Throws<ArgumentException>(() => bus.Subscribe(invalidTyped, (in int _) => { }));
            Assert.DoesNotThrow(() => bus.Publish(invalidVoid));
            Assert.DoesNotThrow(() => bus.Publish(invalidTyped, 42));

            var validVoid = KeyEvent.Create("GuardVoid");
            var validTyped = KeyEvent<int>.Create("GuardTyped");

            Assert.Throws<ArgumentNullException>(() => bus.Subscribe(validVoid, (Action)null));
            Assert.Throws<ArgumentNullException>(() => bus.Subscribe(validVoid, new CounterState(), (Action<CounterState>)null));
            Assert.Throws<ArgumentNullException>(() => bus.Subscribe(validTyped, (EventCallback<int>)null));
            Assert.Throws<ArgumentNullException>(() => bus.Subscribe(validTyped, new CounterState(), (EventCallback<CounterState, int>)null));

#if UNITY_EDITOR || DEBUG
            Assert.AreEqual(0, bus.TotalListenerCount);
#endif
        }

        [Test]
        public void ClearAndDispose_RemoveAllListeners()
        {
            var bus = new EventBus.Bus.EventBus();
            var voidKey = KeyEvent.Create("ClearVoid");
            var typedKey = KeyEvent<int>.Create("ClearTyped");
            var hits = 0;

            bus.Subscribe(voidKey, () => hits++);
            bus.Subscribe(typedKey, (in int v) => hits += v);

#if UNITY_EDITOR || DEBUG
            Assert.AreEqual(1, bus.GetListenerCount(voidKey));
            Assert.AreEqual(1, bus.GetListenerCount(typedKey));
            Assert.AreEqual(2, bus.TotalListenerCount);
#endif

            bus.Clear();

#if UNITY_EDITOR || DEBUG
            Assert.AreEqual(0, bus.GetListenerCount(voidKey));
            Assert.AreEqual(0, bus.GetListenerCount(typedKey));
            Assert.AreEqual(0, bus.TotalListenerCount);
#endif

            bus.Publish(voidKey);
            bus.Publish(typedKey, 10);
            Assert.AreEqual(0, hits);

            bus.Subscribe(voidKey, () => hits++);
            bus.Dispose();
            bus.Publish(voidKey);
            Assert.AreEqual(0, hits);
        }
    }
}
