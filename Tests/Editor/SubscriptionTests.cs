using System;
using EgorLin.EventBus.Bus;
using EgorLin.EventBus.Keys;
using EgorLin.EventBus.Subscriptions;
using NUnit.Framework;

namespace EgorLin.EventBus.Tests
{
    [TestFixture]
    public class SubscriptionTests
    {
        private sealed class StateTarget
        {
            public int VoidHits;
            public int TypedHits;
        }

        [Test]
        public void DefaultEventSubscription_IsInvalidAndSafeToDispose()
        {
            EventSubscription sub = default;
            Assert.IsFalse(sub.IsValid);
            Assert.DoesNotThrow(() => sub.Dispose());
        }

        [Test]
        public void EventSubscription_DoubleDispose_DoesNotAffectOtherListeners()
        {
            var bus = new EventBus.Bus.EventBus();
            var key = KeyEvent.Create("DoubleDispose");
            var hits = 0;

            var sub1 = bus.Subscribe(key, () => { });
            var sub2 = bus.Subscribe(key, () => hits++);

            Assert.IsTrue(sub1.IsValid);
            Assert.IsTrue(sub2.IsValid);

            sub1.Dispose();
            sub1.Dispose();

            bus.Publish(key);
            Assert.AreEqual(1, hits);

            sub2.Dispose();
            bus.Publish(key);
            Assert.AreEqual(1, hits);
        }

        [Test]
        public void EventSubscription_Equality_Works()
        {
            var bus = new EventBus.Bus.EventBus();
            var key = KeyEvent.Create("SubEquality");

            var sub1 = bus.Subscribe(key, () => { });
            var sub1Copy = sub1;
            var sub2 = bus.Subscribe(key, () => { });

            Assert.IsTrue(sub1.Equals(sub1Copy));
            Assert.IsTrue(sub1.Equals((object)sub1Copy));
            Assert.IsTrue(sub1 == sub1Copy);
            Assert.IsFalse(sub1 != sub1Copy);
            Assert.AreEqual(sub1.GetHashCode(), sub1Copy.GetHashCode());

            Assert.IsFalse(sub1.Equals(sub2));
            Assert.IsTrue(sub1 != sub2);

            sub1.Dispose();
            sub2.Dispose();
        }

        [Test]
        public void SubscriptionBag_AddClearDispose_BehavesCorrectly()
        {
            var bus = new EventBus.Bus.EventBus();
            var key = KeyEvent.Create("BagTest");
            var hits = 0;

            var bag = new SubscriptionBag();
            bag.Add(default);
            Assert.AreEqual(0, bag.Count);

            bus.Subscribe(key, () => hits++).AddTo(bag);
            bus.Subscribe(key, () => hits++).AddTo(bag);
            Assert.AreEqual(2, bag.Count);

            bus.Publish(key);
            Assert.AreEqual(2, hits);

            bag.Clear();
            Assert.AreEqual(0, bag.Count);
            Assert.IsFalse(bag.IsDisposed);

            bus.Publish(key);
            Assert.AreEqual(2, hits);

            // Reusable after Clear()
            bus.Subscribe(key, () => hits += 10).AddTo(bag);
            bus.Publish(key);
            Assert.AreEqual(12, hits);

            bag.Dispose();
            Assert.IsTrue(bag.IsDisposed);
            Assert.DoesNotThrow(() => bag.Dispose());

            bus.Publish(key);
            Assert.AreEqual(12, hits);

            Assert.Throws<ObjectDisposedException>(() => bag.Add(bus.Subscribe(key, () => { })));
            Assert.Throws<ArgumentNullException>(() => default(EventSubscription).AddTo(null));
        }

        [Test]
        public void SubscriptionScope_AllOverloadsAndLifecycle_WorkCorrectly()
        {
            var bus = new EventBus.Bus.EventBus();
            IEventBusListener listener = bus;

            var voidKey = KeyEvent.Create("ScopeVoid");
            var typedKey = KeyEvent<int>.Create("ScopeTyped");

            var state = new StateTarget();
            var directVoidHits = 0;
            var directTypedSum = 0;

            var scope = listener.CreateScope();
            scope.Subscribe(voidKey, () => directVoidHits++);
            scope.Subscribe(voidKey, state, static s => s.VoidHits++);
            scope.Subscribe(typedKey, (in int v) => directTypedSum += v);
            scope.Subscribe(typedKey, state, static (StateTarget s, in int v) => s.TypedHits += v);
            scope.Add(listener.Subscribe(voidKey, () => directVoidHits += 10));

            Assert.AreEqual(5, scope.Count);

            bus.Publish(voidKey);
            bus.Publish(typedKey, 7);

            Assert.AreEqual(11, directVoidHits);
            Assert.AreEqual(1, state.VoidHits);
            Assert.AreEqual(7, directTypedSum);
            Assert.AreEqual(7, state.TypedHits);

            // Clear unsubscribes all and stays reusable
            scope.Clear();
            Assert.AreEqual(0, scope.Count);

            bus.Publish(voidKey);
            bus.Publish(typedKey, 5);
            Assert.AreEqual(11, directVoidHits);
            Assert.AreEqual(7, directTypedSum);

            scope.Subscribe(voidKey, () => directVoidHits += 100);
            bus.Publish(voidKey);
            Assert.AreEqual(111, directVoidHits);

            scope.Dispose();
            Assert.IsTrue(scope.IsDisposed);
            Assert.DoesNotThrow(() => scope.Dispose());

            bus.Publish(voidKey);
            Assert.AreEqual(111, directVoidHits);

            Assert.Throws<ObjectDisposedException>(() => scope.Subscribe(voidKey, () => { }));
            Assert.Throws<ObjectDisposedException>(() => scope.Subscribe(voidKey, state, static _ => { }));
            Assert.Throws<ObjectDisposedException>(() => scope.Subscribe(typedKey, (in int _) => { }));
            Assert.Throws<ObjectDisposedException>(() => scope.Subscribe(typedKey, state, static (StateTarget _, in int _) => { }));
            Assert.Throws<ObjectDisposedException>(() => scope.Add(default));
        }
    }
}
